using HotelSystem.API.Data;
using HotelSystem.API.Models.Entities;
using HotelSystem.Shared.DTOs.Bookings;
using HotelSystem.Shared.DTOs.FrontDesk;
using HotelSystem.Shared.DTOs.Rooms;
using HotelSystem.Shared.Enums;
using Microsoft.EntityFrameworkCore;

namespace HotelSystem.API.Services;

public class FrontDeskService : IFrontDeskService
{
    private readonly HotelDbContext _context;

    public FrontDeskService(HotelDbContext context)
    {
        _context = context;
    }

    public async Task<BookingResponseDto> CheckInAsync(CheckInRequestDto request)
    {
        var now = DateTime.Now;

        if (request.BookingId.HasValue)
        {
            var booking = await _context.Bookings
                .Include(b => b.BookingDetails)
                    .ThenInclude(bd => bd.Room)
                .Include(b => b.BookingDetails)
                    .ThenInclude(bd => bd.RoomType)
                .FirstOrDefaultAsync(b => b.BookingId == request.BookingId.Value)
                ?? throw new KeyNotFoundException("Không tìm thấy đơn đặt phòng.");

            if (booking.Status != BookingStatus.Confirmed)
            {
                throw new InvalidOperationException("Chỉ có thể Check-in cho đơn đang ở trạng thái Confirmed.");
            }

            foreach (var detail in booking.BookingDetails)
            {
                if (detail.Room is null)
                {
                    throw new InvalidOperationException("Đơn đặt phòng chưa được gán số phòng cụ thể.");
                }

                if (detail.Room.CurrentStatus == RoomStatus.Cleaning)
                {
                    throw new InvalidOperationException($"Phòng {detail.Room.RoomNumber} đang dọn dẹp, chưa thể Check-in.");
                }

                if (detail.Room.CurrentStatus != RoomStatus.Available)
                {
                    throw new InvalidOperationException($"Phòng {detail.Room.RoomNumber} hiện không ở trạng thái Available.");
                }

                detail.Room.CurrentStatus = RoomStatus.Occupied;
            }

            booking.GuestName = request.GuestFullName.Trim();
            booking.GuestPhone = request.GuestPhone.Trim();
            booking.GuestIdentityCard = request.GuestIdentityCard.Trim();
            booking.ActualCheckIn = now;
            booking.Status = BookingStatus.CheckedIn;

            await _context.SaveChangesAsync();
            return MapToBookingResponse(booking);
        }
        else
        {
            if (request.RoomIds is null || request.RoomIds.Count == 0)
            {
                throw new ArgumentException("Vui lòng chọn ít nhất 1 phòng để Check-in Walk-in.");
            }

            if (!request.CheckOutDate.HasValue || request.CheckOutDate.Value <= now)
            {
                throw new ArgumentException("Ngày trả phòng dự kiến phải lớn hơn thời điểm hiện tại.");
            }

            var checkOutDate = request.CheckOutDate.Value;
            var rooms = await _context.Rooms
                .Include(r => r.RoomType)
                .Where(r => request.RoomIds.Contains(r.RoomId))
                .ToListAsync();

            if (rooms.Count != request.RoomIds.Distinct().Count())
            {
                throw new InvalidOperationException("Một hoặc nhiều phòng được chọn không tồn tại.");
            }

            foreach (var room in rooms)
            {
                if (room.CurrentStatus != RoomStatus.Available)
                {
                    throw new InvalidOperationException($"Phòng {room.RoomNumber} hiện không trống (trạng thái: {room.CurrentStatus}).");
                }
            }

            var nowUtc = DateTime.UtcNow;
            var hasOverlap = await _context.BookingDetails
                .AnyAsync(bd => bd.RoomId.HasValue
                             && request.RoomIds.Contains(bd.RoomId.Value)
                             && bd.Booking.CheckInDate < checkOutDate
                             && bd.Booking.CheckOutDate > now
                             && (bd.Booking.Status == BookingStatus.Confirmed
                                 || bd.Booking.Status == BookingStatus.CheckedIn
                                 || (bd.Booking.Status == BookingStatus.Pending && bd.Booking.LockedUntil > nowUtc)));

            if (hasOverlap)
            {
                throw new InvalidOperationException("Một hoặc nhiều phòng đã có lịch đặt trước trong khoảng thời gian này.");
            }

            var totalNights = Math.Max(1, (int)Math.Ceiling((checkOutDate - now).TotalDays));
            var details = new List<BookingDetail>();
            decimal totalRoomAmount = 0m;

            foreach (var room in rooms)
            {
                room.CurrentStatus = RoomStatus.Occupied;
                details.Add(new BookingDetail
                {
                    RoomTypeId = room.RoomTypeId,
                    RoomId = room.RoomId,
                    PricePerNight = room.RoomType.BasePrice,
                    Room = room,
                    RoomType = room.RoomType
                });
                totalRoomAmount += room.RoomType.BasePrice * totalNights;
            }

            string bookingCode;
            do
            {
                bookingCode = $"BK{now:yyyyMMdd}{Random.Shared.Next(1000, 9999)}";
            } while (await _context.Bookings.AnyAsync(b => b.BookingCode == bookingCode));

            var walkInBooking = new Booking
            {
                BookingCode = bookingCode,
                CustomerId = null,
                GuestName = request.GuestFullName.Trim(),
                GuestPhone = request.GuestPhone.Trim(),
                GuestIdentityCard = request.GuestIdentityCard.Trim(),
                CheckInDate = now,
                CheckOutDate = checkOutDate,
                ActualCheckIn = now,
                TotalRoomAmount = totalRoomAmount,
                DepositAmount = 0m,
                Status = BookingStatus.CheckedIn,
                BookingSource = BookingSource.WalkIn,
                CreatedAt = nowUtc,
                BookingDetails = details
            };

            _context.Bookings.Add(walkInBooking);
            await _context.SaveChangesAsync();

            return MapToBookingResponse(walkInBooking);
        }
    }

    public async Task AddServiceToBookingAsync(AddBookingServiceRequestDto request)
    {
        var booking = await _context.Bookings
            .FirstOrDefaultAsync(b => b.BookingId == request.BookingId)
            ?? throw new KeyNotFoundException("Không tìm thấy đơn đặt phòng.");

        if (booking.Status != BookingStatus.CheckedIn)
        {
            throw new InvalidOperationException("Chỉ có thể thêm dịch vụ cho đơn đang ở trạng thái CheckedIn.");
        }

        var service = await _context.Services
            .FirstOrDefaultAsync(s => s.ServiceId == request.ServiceId && s.IsActive)
            ?? throw new InvalidOperationException("Dịch vụ không tồn tại hoặc đã ngừng cung cấp.");

        var roomExists = await _context.Rooms.AnyAsync(r => r.RoomId == request.RoomId);
        if (!roomExists)
        {
            throw new KeyNotFoundException("Không tìm thấy phòng.");
        }

        var bookingService = new Models.Entities.BookingService
        {
            BookingId = request.BookingId,
            RoomId = request.RoomId,
            ServiceId = request.ServiceId,
            Quantity = request.Quantity,
            PriceAtTime = service.UnitPrice,
            CreatedAt = DateTime.Now
        };

        _context.BookingServices.Add(bookingService);
        await _context.SaveChangesAsync();
    }

    public async Task<InvoiceResponseDto> CheckOutAsync(CheckOutRequestDto request, int issuedByUserId)
    {
        await using var transaction = await _context.Database.BeginTransactionAsync();
        try
        {
            var booking = await _context.Bookings
                .Include(b => b.BookingDetails)
                    .ThenInclude(bd => bd.Room)
                .Include(b => b.BookingDetails)
                    .ThenInclude(bd => bd.RoomType)
                .Include(b => b.BookingServices)
                    .ThenInclude(bs => bs.Room)
                .Include(b => b.BookingServices)
                    .ThenInclude(bs => bs.Service)
                .FirstOrDefaultAsync(b => b.BookingId == request.BookingId)
                ?? throw new KeyNotFoundException("Không tìm thấy đơn đặt phòng.");

            if (booking.Status != BookingStatus.CheckedIn)
            {
                throw new InvalidOperationException("Chỉ có thể Check-out cho đơn đang ở trạng thái CheckedIn.");
            }

            var totalNights = Math.Max(1, (int)Math.Ceiling((booking.CheckOutDate - booking.CheckInDate).TotalDays));
            var rawRoomCharge = booking.BookingDetails.Sum(bd => bd.PricePerNight * totalNights);
            var discountAmount = Math.Max(0m, rawRoomCharge - booking.TotalRoomAmount);
            var totalServiceCharge = booking.BookingServices.Sum(bs => bs.Quantity * bs.PriceAtTime);
            var finalAmountDue = Math.Max(0m, booking.TotalRoomAmount + totalServiceCharge + request.ExtraFee - booking.DepositAmount);

            var now = DateTime.Now;
            var invoice = new Invoice
            {
                BookingId = booking.BookingId,
                TotalRoomCharge = rawRoomCharge,
                TotalServiceCharge = totalServiceCharge,
                ExtraFee = request.ExtraFee,
                DiscountAmount = discountAmount,
                DepositPaid = booking.DepositAmount,
                FinalAmountDue = finalAmountDue,
                PaymentMethod = request.PaymentMethod,
                PaymentStatus = PaymentStatus.FullyPaid,
                IssuedBy = issuedByUserId,
                IssuedAt = now
            };

            _context.Invoices.Add(invoice);

            booking.Status = BookingStatus.Completed;
            booking.ActualCheckOut = now;

            foreach (var detail in booking.BookingDetails)
            {
                if (detail.Room is not null)
                {
                    detail.Room.CurrentStatus = RoomStatus.Cleaning;
                }
            }

            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return new InvoiceResponseDto
            {
                InvoiceId = invoice.InvoiceId,
                BookingCode = booking.BookingCode,
                CustomerName = booking.GuestName,
                TotalRoomCharge = invoice.TotalRoomCharge,
                TotalServiceCharge = invoice.TotalServiceCharge,
                ExtraFee = invoice.ExtraFee,
                DiscountAmount = invoice.DiscountAmount,
                DepositPaid = invoice.DepositPaid,
                FinalAmountDue = invoice.FinalAmountDue,
                PaymentMethod = invoice.PaymentMethod.ToString() ?? string.Empty,
                PaymentStatus = invoice.PaymentStatus.ToString() ?? string.Empty,
                IssuedAt = invoice.IssuedAt,
                ServiceItems = booking.BookingServices.Select(bs => new InvoiceServiceItemDto
                {
                    RoomNumber = bs.Room?.RoomNumber ?? string.Empty,
                    ServiceName = bs.Service?.ServiceName ?? string.Empty,
                    Quantity = bs.Quantity,
                    PriceAtTime = bs.PriceAtTime
                }).ToList()
            };
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<RoomDto> UpdateRoomStatusAsync(int roomId, RoomStatus status)
    {
        var room = await _context.Rooms
            .Include(r => r.RoomType)
            .FirstOrDefaultAsync(r => r.RoomId == roomId)
            ?? throw new KeyNotFoundException("Không tìm thấy phòng.");

        room.CurrentStatus = status;
        await _context.SaveChangesAsync();

        return new RoomDto
        {
            RoomId = room.RoomId,
            RoomNumber = room.RoomNumber,
            Floor = room.Floor,
            RoomTypeId = room.RoomTypeId,
            TypeName = room.RoomType.TypeName,
            BasePrice = room.RoomType.BasePrice,
            CurrentStatus = room.CurrentStatus.ToString()
        };
    }

    public async Task<List<BookingResponseDto>> GetActiveBookingsAsync(string? keyword = null)
    {
        var query = _context.Bookings
            .AsNoTracking()
            .Include(b => b.BookingDetails)
                .ThenInclude(bd => bd.Room)
            .Include(b => b.BookingDetails)
                .ThenInclude(bd => bd.RoomType)
            .Where(b => b.Status == BookingStatus.Confirmed || b.Status == BookingStatus.CheckedIn);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim().ToLower();
            query = query.Where(b =>
                b.BookingCode.ToLower().Contains(kw) ||
                b.GuestName.ToLower().Contains(kw) ||
                b.GuestPhone.ToLower().Contains(kw));
        }

        var bookings = await query
            .OrderBy(b => b.CheckInDate)
            .ToListAsync();

        return bookings.Select(MapToBookingResponse).ToList();
    }

    public async Task<List<ServiceDto>> GetActiveServicesAsync()
    {
        return await _context.Services
            .AsNoTracking()
            .Where(s => s.IsActive)
            .OrderBy(s => s.ServiceName)
            .Select(s => new ServiceDto
            {
                ServiceId = s.ServiceId,
                ServiceName = s.ServiceName,
                UnitPrice = s.UnitPrice,
                Unit = s.Unit,
                IsActive = s.IsActive
            })
            .ToListAsync();
    }

    private static BookingResponseDto MapToBookingResponse(Booking booking)
    {
        var totalNights = Math.Max(1, (int)Math.Ceiling((booking.CheckOutDate - booking.CheckInDate).TotalDays));
        var rawTotal = booking.BookingDetails.Sum(bd => bd.PricePerNight * totalNights);

        return new BookingResponseDto
        {
            BookingId = booking.BookingId,
            BookingCode = booking.BookingCode,
            CustomerName = booking.GuestName,
            CheckInDate = booking.CheckInDate,
            CheckOutDate = booking.CheckOutDate,
            TotalNights = totalNights,
            TotalRoomAmount = booking.TotalRoomAmount,
            DepositAmount = booking.DepositAmount,
            DiscountAmount = Math.Max(0m, rawTotal - booking.TotalRoomAmount),
            Status = booking.Status.ToString(),
            BookingSource = booking.BookingSource.ToString(),
            CreatedAt = booking.CreatedAt,
            ExpiresAt = booking.LockedUntil,
            Rooms = booking.BookingDetails.Select(bd => new BookingRoomItemDto
            {
                RoomNumber = bd.Room?.RoomNumber ?? "Chưa gán",
                TypeName = bd.RoomType?.TypeName ?? string.Empty,
                PricePerNight = bd.PricePerNight
            }).ToList()
        };
    }
    public async Task<List<BookingServiceItemDto>> GetBookingServicesAsync(int bookingId)
    {
        var items = await _context.BookingServices
            .Include(bs => bs.Service)
            .Where(bs => bs.BookingId == bookingId)
            .Select(bs => new BookingServiceItemDto
            {
                Id = bs.BookingServiceId, // Đổi thành bs.Id nếu khóa chính của bạn tên là Id
                ServiceId = bs.ServiceId,
                ServiceName = bs.Service != null ? bs.Service.ServiceName : "Dịch vụ",
                Quantity = bs.Quantity,
                UnitPrice = bs.PriceAtTime,
                TotalPrice = bs.Quantity * bs.PriceAtTime
            })
            .ToListAsync();

        return items;
    }
}
