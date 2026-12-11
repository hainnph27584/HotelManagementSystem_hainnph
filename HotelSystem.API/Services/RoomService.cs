using HotelSystem.API.Data;
using HotelSystem.Shared.DTOs.Common;
using HotelSystem.Shared.DTOs.Rooms;
using HotelSystem.Shared.Enums;
using Microsoft.EntityFrameworkCore;

namespace HotelSystem.API.Services;

public class RoomService : IRoomService
{
    private readonly HotelDbContext _context;

    public RoomService(HotelDbContext context)
    {
        _context = context;
    }

    public async Task<PagedResult<RoomTypeAvailabilityDto>> SearchAvailableRoomTypesAsync(RoomSearchRequestDto request)
    {
        if (request.CheckOutDate <= request.CheckInDate)
        {
            throw new ArgumentException("Ngày trả phòng phải sau ngày nhận phòng.");
        }

        if (request.Adults < 1)
        {
            throw new ArgumentException("Số người lớn phải lớn hơn hoặc bằng 1.");
        }

        var pageIndex = Math.Max(1, request.PageIndex);
        var pageSize = Math.Max(1, request.PageSize);
        var totalNights = Math.Max(1, (int)Math.Ceiling((request.CheckOutDate - request.CheckInDate).TotalDays));
        var now = DateTime.Now;

        var roomTypesQuery = _context.RoomTypes
            .AsNoTracking()
            .Where(rt => rt.MaxAdults >= request.Adults
                      && (rt.MaxAdults + rt.MaxChildren) >= (request.Adults + request.Children));

        if (request.RoomTypeId.HasValue)
        {
            roomTypesQuery = roomTypesQuery.Where(rt => rt.RoomTypeId == request.RoomTypeId.Value);
        }

        if (!string.IsNullOrWhiteSpace(request.Keyword))
        {
            var kw = request.Keyword.Trim().ToLower();
            roomTypesQuery = roomTypesQuery.Where(rt =>
                rt.TypeName.ToLower().Contains(kw) ||
                (rt.Description != null && rt.Description.ToLower().Contains(kw)) ||
                (rt.Amenities != null && rt.Amenities.ToLower().Contains(kw)));
        }

        if (request.MinPrice.HasValue)
        {
            roomTypesQuery = roomTypesQuery.Where(rt => rt.BasePrice >= request.MinPrice.Value);
        }

        if (request.MaxPrice.HasValue)
        {
            roomTypesQuery = roomTypesQuery.Where(rt => rt.BasePrice <= request.MaxPrice.Value);
        }

        roomTypesQuery = request.SortBy switch
        {
            "price_asc" => roomTypesQuery.OrderBy(rt => rt.BasePrice),
            "price_desc" => roomTypesQuery.OrderByDescending(rt => rt.BasePrice),
            _ => roomTypesQuery.OrderBy(rt => rt.RoomTypeId)
        };

        var totalCount = await roomTypesQuery.CountAsync();

        var roomTypes = await roomTypesQuery
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Select(rt => new
            {
                rt.RoomTypeId,
                rt.TypeName,
                rt.Description,
                rt.BasePrice,
                rt.MaxAdults,
                rt.MaxChildren,
                rt.AreaSqm,
                rt.Amenities,
                rt.ImageUrl,
                ActiveRoomCount = rt.Rooms.Count(r => r.CurrentStatus != RoomStatus.Maintenance)
            })
            .ToListAsync();

        var overlappingBookedCounts = await _context.BookingDetails
            .AsNoTracking()
            .Where(bd => bd.Booking.CheckInDate < request.CheckOutDate
                      && bd.Booking.CheckOutDate > request.CheckInDate
                      && (bd.Booking.Status == BookingStatus.Confirmed
                          || bd.Booking.Status == BookingStatus.CheckedIn
                          || (bd.Booking.Status == BookingStatus.Pending && bd.Booking.LockedUntil > now)))
            .GroupBy(bd => bd.RoomTypeId)
            .Select(g => new { RoomTypeId = g.Key, BookedCount = g.Count() })
            .ToDictionaryAsync(x => x.RoomTypeId, x => x.BookedCount);

        var items = roomTypes.Select(rt =>
        {
            var bookedCount = overlappingBookedCounts.GetValueOrDefault(rt.RoomTypeId, 0);
            var availableCount = Math.Max(0, rt.ActiveRoomCount - bookedCount);

            return new RoomTypeAvailabilityDto
            {
                RoomTypeId = rt.RoomTypeId,
                TypeName = rt.TypeName,
                Description = rt.Description,
                BasePrice = rt.BasePrice,
                MaxAdults = rt.MaxAdults,
                MaxChildren = rt.MaxChildren,
                AreaSqm = rt.AreaSqm,
                Amenities = rt.Amenities,
                ImageUrl = rt.ImageUrl,
                AvailableRoomCount = availableCount,
                TotalNights = totalNights,
                EstimatedTotalPrice = rt.BasePrice * totalNights
            };
        }).ToList();

        return new PagedResult<RoomTypeAvailabilityDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageIndex = pageIndex,
            PageSize = pageSize
        };
    }

    public async Task<List<RoomTypeDetailDto>> GetAllRoomTypesAsync()
    {
        return await _context.RoomTypes
            .AsNoTracking()
            .Select(rt => new RoomTypeDetailDto
            {
                RoomTypeId = rt.RoomTypeId,
                TypeName = rt.TypeName,
                Description = rt.Description,
                BasePrice = rt.BasePrice,
                MaxAdults = rt.MaxAdults,
                MaxChildren = rt.MaxChildren,
                AreaSqm = rt.AreaSqm,
                Amenities = rt.Amenities,
                ImageUrl = rt.ImageUrl
            })
            .ToListAsync();
    }

    public async Task<RoomTypeDetailDto?> GetRoomTypeByIdAsync(int id)
    {
        var roomType = await _context.RoomTypes
            .AsNoTracking()
            .Where(rt => rt.RoomTypeId == id)
            .Select(rt => new RoomTypeDetailDto
            {
                RoomTypeId = rt.RoomTypeId,
                TypeName = rt.TypeName,
                Description = rt.Description,
                BasePrice = rt.BasePrice,
                MaxAdults = rt.MaxAdults,
                MaxChildren = rt.MaxChildren,
                AreaSqm = rt.AreaSqm,
                Amenities = rt.Amenities,
                ImageUrl = rt.ImageUrl
            })
            .FirstOrDefaultAsync();

        if (roomType is null)
        {
            return null;
        }

        roomType.Reviews = await _context.Reviews
            .AsNoTracking()
            .Where(r => r.Booking.BookingDetails.Any(bd => bd.RoomTypeId == id))
            .OrderByDescending(r => r.CreatedAt)
            .Select(r => new RoomTypeReviewDto
            {
                ReviewId = r.ReviewId,
                CustomerName = r.Customer.FullName,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt
            })
            .ToListAsync();

        return roomType;
    }

    public async Task<List<RoomDto>> GetAllRoomsAsync()
    {
        return await _context.Rooms
            .AsNoTracking()
            .OrderBy(r => r.Floor)
            .ThenBy(r => r.RoomNumber)
            .Select(r => new RoomDto
            {
                RoomId = r.RoomId,
                RoomNumber = r.RoomNumber,
                Floor = r.Floor,
                RoomTypeId = r.RoomTypeId,
                TypeName = r.RoomType.TypeName,
                BasePrice = r.RoomType.BasePrice,
                CurrentStatus = r.CurrentStatus.ToString()
            })
            .ToListAsync();
    }
}
