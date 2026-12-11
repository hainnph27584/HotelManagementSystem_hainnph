using System.Data;
using HotelSystem.API.Data;
using HotelSystem.API.Models.Entities;
using HotelSystem.Shared.DTOs.Bookings;
using HotelSystem.Shared.DTOs.Common;
using HotelSystem.Shared.Enums;
using Microsoft.EntityFrameworkCore;

namespace HotelSystem.API.Services;

public class BookingService : IBookingService
{
    private readonly HotelDbContext _context;

    public BookingService(HotelDbContext context)
    {
        _context = context;
    }

    public async Task<BookingResponseDto> CreateBookingAsync(CreateBookingRequestDto request, int? userId, bool isWalkIn)
    {
        if (request.CheckOutDate <= request.CheckInDate)
        {
            throw new ArgumentException("Ngày trả phòng phải sau ngày nhận phòng.");
        }

        if (request.Items is null || request.Items.Count == 0)
        {
            throw new ArgumentException("Vui lòng chọn ít nhất 1 hạng phòng.");
        }

        var nowUtc = DateTime.UtcNow;
        var totalNights = Math.Max(1, (int)Math.Ceiling((request.CheckOutDate - request.CheckInDate).TotalDays));

        await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        try
        {
            // Resolve guest info from logged-in user if not explicitly provided
            string guestName = request.GuestFullName?.Trim() ?? string.Empty;
            string guestPhone = request.GuestPhone?.Trim() ?? string.Empty;
            string? guestIdentityCard = request.GuestIdentityCard?.Trim();

            if (userId.HasValue)
            {
                var user = await _context.Users.FindAsync(userId.Value);
                if (user is not null)
                {
                    if (string.IsNullOrWhiteSpace(guestName)) guestName = user.FullName;
                    if (string.IsNullOrWhiteSpace(guestPhone)) guestPhone = user.PhoneNumber;
                    if (string.IsNullOrWhiteSpace(guestIdentityCard)) guestIdentityCard = user.IdentityCard;
                }
            }

            if (string.IsNullOrWhiteSpace(guestName) || string.IsNullOrWhiteSpace(guestPhone))
            {
                throw new ArgumentException("Vui lòng cung cấp họ tên và số điện thoại khách nhận phòng.");
            }

            // Find all RoomIds currently occupied/reserved in the requested date range
            var busyRoomIds = await _context.BookingDetails
                .Where(bd => bd.RoomId.HasValue
                          && bd.Booking.CheckInDate < request.CheckOutDate
                          && bd.Booking.CheckOutDate > request.CheckInDate
                          && (bd.Booking.Status == BookingStatus.Confirmed
                              || bd.Booking.Status == BookingStatus.CheckedIn
                              || (bd.Booking.Status == BookingStatus.Pending && bd.Booking.LockedUntil > nowUtc)))
                .Select(bd => bd.RoomId!.Value)
                .Distinct()
                .ToListAsync();

            var bookingDetails = new List<BookingDetail>();
            decimal rawTotalAmount = 0m;

            foreach (var item in request.Items)
            {
                var roomType = await _context.RoomTypes.FindAsync(item.RoomTypeId)
                    ?? throw new InvalidOperationException($"Không tìm thấy hạng phòng ID {item.RoomTypeId}.");

                var availableRooms = await _context.Rooms
                    .Where(r => r.RoomTypeId == item.RoomTypeId
                             && r.CurrentStatus != RoomStatus.Maintenance
                             && !busyRoomIds.Contains(r.RoomId))
                    .OrderBy(r => r.RoomNumber)
                    .Take(item.Quantity)
                    .ToListAsync();

                if (availableRooms.Count < item.Quantity)
                {
                    throw new InvalidOperationException(
                        $"Hạng phòng '{roomType.TypeName}' chỉ còn {availableRooms.Count} phòng trống, không đủ {item.Quantity} phòng yêu cầu.");
                }

                foreach (var room in availableRooms)
                {
                    busyRoomIds.Add(room.RoomId);
                    bookingDetails.Add(new BookingDetail
                    {
                        RoomTypeId = roomType.RoomTypeId,
                        RoomId = room.RoomId,
                        PricePerNight = roomType.BasePrice,
                        RoomType = roomType,
                        Room = room
                    });
                    rawTotalAmount += roomType.BasePrice * totalNights;
                }
            }

            decimal discountAmount = 0m;
            int? promotionId = null;

            if (!string.IsNullOrWhiteSpace(request.PromotionCode))
            {
                var codeNormalized = request.PromotionCode.Trim().ToUpperInvariant();
                var promotion = await _context.Promotions
                    .FirstOrDefaultAsync(p => p.Code.ToUpper() == codeNormalized)
                    ?? throw new InvalidOperationException("Mã khuyến mãi không tồn tại.");

                var nowLocal = DateTime.Now;
                if (nowLocal < promotion.StartDate || nowLocal > promotion.EndDate)
                {
                    throw new InvalidOperationException("Mã khuyến mãi đã hết hạn hoặc chưa đến thời gian áp dụng.");
                }

                if (promotion.UsedCount >= promotion.UsageLimit)
                {
                    throw new InvalidOperationException("Mã khuyến mãi đã hết lượt sử dụng.");
                }

                if (promotion.MinOrderValue.HasValue && rawTotalAmount < promotion.MinOrderValue.Value)
                {
                    throw new InvalidOperationException($"Đơn hàng tối thiểu {promotion.MinOrderValue.Value:N0}đ để áp dụng mã này.");
                }

                discountAmount = Math.Round(rawTotalAmount * (promotion.DiscountPercent ?? 0) / 100m, 2);
                if (promotion.MaxDiscountAmount.HasValue && discountAmount > promotion.MaxDiscountAmount.Value)
                {
                    discountAmount = promotion.MaxDiscountAmount.Value;
                }
                if (discountAmount > rawTotalAmount)
                {
                    discountAmount = rawTotalAmount;
                }

                promotion.UsedCount += 1;
                promotionId = promotion.PromotionId;
            }

            var totalRoomAmount = rawTotalAmount - discountAmount;
            var depositAmount = isWalkIn ? 0m : Math.Round(totalRoomAmount * 0.30m, 2);

            string bookingCode;
            do
            {
                bookingCode = $"BK{nowUtc:yyyyMMdd}{Random.Shared.Next(1000, 9999)}";
            } while (await _context.Bookings.AnyAsync(b => b.BookingCode == bookingCode));

            var booking = new Booking
            {
                BookingCode = bookingCode,
                CustomerId = isWalkIn ? null : userId,
                GuestName = guestName,
                GuestPhone = guestPhone,
                GuestIdentityCard = guestIdentityCard,
                CheckInDate = request.CheckInDate,
                CheckOutDate = request.CheckOutDate,
                PromotionId = promotionId,
                TotalRoomAmount = totalRoomAmount,
                DepositAmount = depositAmount,
                Status = isWalkIn ? BookingStatus.Confirmed : BookingStatus.Pending,
                LockedUntil = isWalkIn ? null : nowUtc.AddMinutes(15),
                BookingSource = isWalkIn ? BookingSource.WalkIn : BookingSource.Web,
                CreatedAt = nowUtc,
                BookingDetails = bookingDetails
            };

            _context.Bookings.Add(booking);
            await _context.SaveChangesAsync();
            await transaction.CommitAsync();

            return MapToResponseDto(booking, discountAmount);
        }
        catch
        {
            await transaction.RollbackAsync();
            throw;
        }
    }

    public async Task<PagedResult<BookingResponseDto>> GetMyBookingsAsync(
        int userId,
        string? keyword = null,
        BookingStatus? status = null,
        int pageIndex = 1,
        int pageSize = 10)
    {
        pageIndex = Math.Max(1, pageIndex);
        pageSize = Math.Max(1, pageSize);

        var query = _context.Bookings
            .AsNoTracking()
            .Include(b => b.BookingDetails)
                .ThenInclude(bd => bd.Room)
            .Include(b => b.BookingDetails)
                .ThenInclude(bd => bd.RoomType)
            .Where(b => b.CustomerId == userId);

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim().ToLower();
            query = query.Where(b => b.BookingCode.ToLower().Contains(kw));
        }

        if (status.HasValue)
        {
            query = query.Where(b => b.Status == status.Value);
        }

        var totalCount = await query.CountAsync();
        var bookings = await query
            .OrderByDescending(b => b.CreatedAt)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new PagedResult<BookingResponseDto>
        {
            Items = bookings.Select(b => MapToResponseDto(b, 0m)).ToList(),
            TotalCount = totalCount,
            PageIndex = pageIndex,
            PageSize = pageSize
        };
    }

    public async Task<BookingResponseDto?> GetBookingByIdAsync(int bookingId, int? userId, string? role)
    {
        var booking = await _context.Bookings
            .AsNoTracking()
            .Include(b => b.BookingDetails)
                .ThenInclude(bd => bd.Room)
            .Include(b => b.BookingDetails)
                .ThenInclude(bd => bd.RoomType)
            .FirstOrDefaultAsync(b => b.BookingId == bookingId);

        if (booking is null) return null;

        if (!IsStaff(role) && booking.CustomerId != userId)
        {
            throw new UnauthorizedAccessException("Bạn không có quyền xem đơn đặt phòng này.");
        }

        return MapToResponseDto(booking, 0m);
    }

    public async Task<BookingResponseDto> ConfirmDepositAsync(int bookingId, int? userId, string? role)
    {
        var booking = await _context.Bookings
            .Include(b => b.BookingDetails)
                .ThenInclude(bd => bd.Room)
            .Include(b => b.BookingDetails)
                .ThenInclude(bd => bd.RoomType)
            .FirstOrDefaultAsync(b => b.BookingId == bookingId)
            ?? throw new KeyNotFoundException("Không tìm thấy đơn đặt phòng.");

        if (!IsStaff(role) && booking.CustomerId != userId)
        {
            throw new UnauthorizedAccessException("Bạn không có quyền thao tác đơn đặt phòng này.");
        }

        if (booking.Status != BookingStatus.Pending)
        {
            throw new InvalidOperationException("Chỉ có thể xác nhận thanh toán cọc cho đơn đang ở trạng thái Pending.");
        }

        booking.Status = BookingStatus.Confirmed;
        booking.LockedUntil = null;
        await _context.SaveChangesAsync();

        return MapToResponseDto(booking, 0m);
    }

    public async Task<BookingResponseDto> CancelBookingAsync(int bookingId, int? userId, string? role)
    {
        var booking = await _context.Bookings
            .Include(b => b.Promotion)
            .Include(b => b.BookingDetails)
                .ThenInclude(bd => bd.Room)
            .Include(b => b.BookingDetails)
                .ThenInclude(bd => bd.RoomType)
            .FirstOrDefaultAsync(b => b.BookingId == bookingId)
            ?? throw new KeyNotFoundException("Không tìm thấy đơn đặt phòng.");

        if (!IsStaff(role) && booking.CustomerId != userId)
        {
            throw new UnauthorizedAccessException("Bạn không có quyền hủy đơn đặt phòng này.");
        }

        if (booking.Status is BookingStatus.CheckedIn or BookingStatus.Completed)
        {
            throw new InvalidOperationException("Không thể hủy đơn đã nhận phòng hoặc đã hoàn tất.");
        }

        if (booking.Status == BookingStatus.Cancelled)
        {
            return MapToResponseDto(booking, 0m);
        }

        booking.Status = BookingStatus.Cancelled;
        booking.LockedUntil = null;

        if (booking.Promotion is not null && booking.Promotion.UsedCount > 0)
        {
            booking.Promotion.UsedCount -= 1;
        }

        await _context.SaveChangesAsync();

        return MapToResponseDto(booking, 0m);
    }

    public async Task AddReviewAsync(int bookingId, int userId, CreateReviewRequestDto request)
    {
        var booking = await _context.Bookings
            .Include(b => b.Review)
            .FirstOrDefaultAsync(b => b.BookingId == bookingId)
            ?? throw new KeyNotFoundException("Không tìm thấy đơn đặt phòng.");

        if (booking.CustomerId != userId)
        {
            throw new UnauthorizedAccessException("Bạn không có quyền đánh giá đơn đặt phòng này.");
        }

        if (booking.Status != BookingStatus.Completed)
        {
            throw new InvalidOperationException("Chỉ có thể đánh giá sau khi đơn đặt phòng đã hoàn tất (Completed).");
        }

        if (booking.Review is not null)
        {
            throw new InvalidOperationException("Đơn đặt phòng này đã được đánh giá trước đó.");
        }

        var review = new Review
        {
            BookingId = bookingId,
            CustomerId = userId,
            Rating = request.Rating,
            Comment = request.Comment?.Trim(),
            CreatedAt = DateTime.Now
        };

        _context.Reviews.Add(review);
        await _context.SaveChangesAsync();
    }

    private static bool IsStaff(string? role) =>
        role is nameof(UserRole.Admin) or nameof(UserRole.Receptionist);

    private static BookingResponseDto MapToResponseDto(Booking booking, decimal discountAmount)
    {
        var totalNights = Math.Max(1, (int)Math.Ceiling((booking.CheckOutDate - booking.CheckInDate).TotalDays));
        var rawTotal = booking.BookingDetails.Sum(bd => bd.PricePerNight * totalNights);
        var computedDiscount = discountAmount > 0 ? discountAmount : Math.Max(0m, rawTotal - booking.TotalRoomAmount);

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
            DiscountAmount = computedDiscount,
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
}
