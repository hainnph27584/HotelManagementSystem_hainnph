using HotelSystem.API.Data;
using HotelSystem.API.Models.Entities;
using HotelSystem.Shared.DTOs.Admin;
using HotelSystem.Shared.DTOs.Common;
using HotelSystem.Shared.DTOs.FrontDesk;
using HotelSystem.Shared.DTOs.Rooms;
using HotelSystem.Shared.Enums;
using Microsoft.EntityFrameworkCore;

namespace HotelSystem.API.Services;

public class AdminService : IAdminService
{
    private readonly HotelDbContext _context;

    public AdminService(HotelDbContext context)
    {
        _context = context;
    }

    public async Task<AdminDashboardDto> GetDashboardAsync()
    {
        var now = DateTime.Now;
        var monthStart = new DateTime(now.Year, now.Month, 1);

        var totalRevenueThisMonth = await _context.Invoices
            .AsNoTracking()
            .Where(i => i.PaymentStatus == PaymentStatus.FullyPaid && i.IssuedAt >= monthStart)
            .SumAsync(i => (decimal?)(i.FinalAmountDue + i.DepositPaid)) ?? 0m;

        var totalBookingsThisMonth = await _context.Bookings
            .AsNoTracking()
            .CountAsync(b => b.CreatedAt >= monthStart && b.Status != BookingStatus.Cancelled);

        var totalActiveRooms = await _context.Rooms
            .AsNoTracking()
            .CountAsync(r => r.CurrentStatus != RoomStatus.Maintenance);

        var occupiedRooms = await _context.Rooms
            .AsNoTracking()
            .CountAsync(r => r.CurrentStatus == RoomStatus.Occupied);

        var occupancyRate = totalActiveRooms > 0
            ? Math.Round((double)occupiedRooms / totalActiveRooms * 100, 1)
            : 0;

        var activeGuestsCount = await _context.Bookings
            .AsNoTracking()
            .CountAsync(b => b.Status == BookingStatus.CheckedIn);

        var sixMonthsAgo = new DateTime(now.Year, now.Month, 1).AddMonths(-5);
        var invoices = await _context.Invoices
            .AsNoTracking()
            .Where(i => i.PaymentStatus == PaymentStatus.FullyPaid && i.IssuedAt >= sixMonthsAgo)
            .Select(i => new { i.IssuedAt, Amount = i.FinalAmountDue + i.DepositPaid })
            .ToListAsync();

        var monthlyChart = new List<MonthlyRevenuePointDto>();
        for (int i = 5; i >= 0; i--)
        {
            var target = now.AddMonths(-i);
            var rev = invoices
                .Where(x => x.IssuedAt.Year == target.Year && x.IssuedAt.Month == target.Month)
                .Sum(x => x.Amount);
            monthlyChart.Add(new MonthlyRevenuePointDto
            {
                MonthLabel = $"T{target.Month}/{target.Year}",
                Revenue = rev
            });
        }

        var roomTypeDistribution = await _context.BookingDetails
            .AsNoTracking()
            .Where(bd => bd.Booking.Status != BookingStatus.Cancelled)
            .GroupBy(bd => bd.RoomType.TypeName)
            .Select(g => new RoomTypeDistributionDto
            {
                TypeName = g.Key,
                BookingCount = g.Count()
            })
            .ToListAsync();

        return new AdminDashboardDto
        {
            TotalRevenueThisMonth = totalRevenueThisMonth,
            TotalBookingsThisMonth = totalBookingsThisMonth,
            OccupancyRatePercent = occupancyRate,
            ActiveGuestsCount = activeGuestsCount,
            MonthlyRevenueChart = monthlyChart,
            RoomTypeDistribution = roomTypeDistribution
        };
    }

    public async Task<PagedResult<RoomTypeDetailDto>> GetPagedRoomTypesAsync(string? keyword = null, int pageIndex = 1, int pageSize = 10)
    {
        pageIndex = Math.Max(1, pageIndex);
        pageSize = Math.Max(1, pageSize);

        var query = _context.RoomTypes.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim().ToLower();
            query = query.Where(rt => rt.TypeName.ToLower().Contains(kw));
        }

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderBy(rt => rt.RoomTypeId)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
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

        return new PagedResult<RoomTypeDetailDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageIndex = pageIndex,
            PageSize = pageSize
        };
    }

    public async Task<int> CreateRoomTypeAsync(UpsertRoomTypeDto dto)
    {
        var entity = new RoomType
        {
            TypeName = dto.TypeName.Trim(),
            Description = dto.Description?.Trim(),
            BasePrice = dto.BasePrice,
            MaxAdults = dto.MaxAdults,
            MaxChildren = dto.MaxChildren,
            AreaSqm = dto.AreaSqm,
            Amenities = dto.Amenities?.Trim(),
            ImageUrl = dto.ImageUrl?.Trim()
        };
        _context.RoomTypes.Add(entity);
        await _context.SaveChangesAsync();
        return entity.RoomTypeId;
    }

    public async Task UpdateRoomTypeAsync(int id, UpsertRoomTypeDto dto)
    {
        var entity = await _context.RoomTypes.FindAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy hạng phòng.");
        entity.TypeName = dto.TypeName.Trim();
        entity.Description = dto.Description?.Trim();
        entity.BasePrice = dto.BasePrice;
        entity.MaxAdults = dto.MaxAdults;
        entity.MaxChildren = dto.MaxChildren;
        entity.AreaSqm = dto.AreaSqm;
        entity.Amenities = dto.Amenities?.Trim();
        entity.ImageUrl = dto.ImageUrl?.Trim();
        await _context.SaveChangesAsync();
    }

    public async Task DeleteRoomTypeAsync(int id)
    {
        var entity = await _context.RoomTypes.FindAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy hạng phòng.");
        _context.RoomTypes.Remove(entity);
        await _context.SaveChangesAsync();
    }

    public async Task<PagedResult<RoomDto>> GetPagedRoomsAsync(string? keyword = null, int? floor = null, int? roomTypeId = null, RoomStatus? status = null, int pageIndex = 1, int pageSize = 10)
    {
        pageIndex = Math.Max(1, pageIndex);
        pageSize = Math.Max(1, pageSize);

        var query = _context.Rooms.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim().ToLower();
            query = query.Where(r => r.RoomNumber.ToLower().Contains(kw));
        }
        if (floor.HasValue) query = query.Where(r => r.Floor == floor.Value);
        if (roomTypeId.HasValue) query = query.Where(r => r.RoomTypeId == roomTypeId.Value);
        if (status.HasValue) query = query.Where(r => r.CurrentStatus == status.Value);

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderBy(r => r.Floor).ThenBy(r => r.RoomNumber)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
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

        return new PagedResult<RoomDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageIndex = pageIndex,
            PageSize = pageSize
        };
    }

    public async Task<int> CreateRoomAsync(UpsertRoomDto dto)
    {
        var entity = new Room
        {
            RoomNumber = dto.RoomNumber.Trim(),
            Floor = dto.Floor,
            RoomTypeId = dto.RoomTypeId,
            CurrentStatus = dto.CurrentStatus
        };
        _context.Rooms.Add(entity);
        await _context.SaveChangesAsync();
        return entity.RoomId;
    }

    public async Task UpdateRoomAsync(int id, UpsertRoomDto dto)
    {
        var entity = await _context.Rooms.FindAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy phòng.");
        entity.RoomNumber = dto.RoomNumber.Trim();
        entity.Floor = dto.Floor;
        entity.RoomTypeId = dto.RoomTypeId;
        entity.CurrentStatus = dto.CurrentStatus;
        await _context.SaveChangesAsync();
    }

    public async Task DeleteRoomAsync(int id)
    {
        var entity = await _context.Rooms.FindAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy phòng.");
        _context.Rooms.Remove(entity);
        await _context.SaveChangesAsync();
    }

    public async Task<PagedResult<ServiceDto>> GetPagedServicesAsync(string? keyword = null, int pageIndex = 1, int pageSize = 10)
    {
        pageIndex = Math.Max(1, pageIndex);
        pageSize = Math.Max(1, pageSize);

        var query = _context.Services.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim().ToLower();
            query = query.Where(s => s.ServiceName.ToLower().Contains(kw));
        }

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderBy(s => s.ServiceId)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Select(s => new ServiceDto
            {
                ServiceId = s.ServiceId,
                ServiceName = s.ServiceName,
                UnitPrice = s.UnitPrice,
                Unit = s.Unit,
                IsActive = s.IsActive
            })
            .ToListAsync();

        return new PagedResult<ServiceDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageIndex = pageIndex,
            PageSize = pageSize
        };
    }

    public async Task<int> CreateServiceAsync(UpsertServiceDto dto)
    {
        var entity = new Service
        {
            ServiceName = dto.ServiceName.Trim(),
            UnitPrice = dto.UnitPrice,
            Unit = dto.Unit?.Trim(),
            IsActive = dto.IsActive
        };
        _context.Services.Add(entity);
        await _context.SaveChangesAsync();
        return entity.ServiceId;
    }

    public async Task UpdateServiceAsync(int id, UpsertServiceDto dto)
    {
        var entity = await _context.Services.FindAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy dịch vụ.");
        entity.ServiceName = dto.ServiceName.Trim();
        entity.UnitPrice = dto.UnitPrice;
        entity.Unit = dto.Unit?.Trim();
        entity.IsActive = dto.IsActive;
        await _context.SaveChangesAsync();
    }

    public async Task DeleteServiceAsync(int id)
    {
        var entity = await _context.Services.FindAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy dịch vụ.");
        _context.Services.Remove(entity);
        await _context.SaveChangesAsync();
    }

    public async Task<PagedResult<PromotionDto>> GetPromotionsAsync(string? keyword = null, int pageIndex = 1, int pageSize = 10)
    {
        pageIndex = Math.Max(1, pageIndex);
        pageSize = Math.Max(1, pageSize);

        var query = _context.Promotions.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var kw = keyword.Trim().ToLower();
            query = query.Where(p => p.Code.ToLower().Contains(kw));
        }

        var totalCount = await query.CountAsync();
        var items = await query
            .OrderByDescending(p => p.PromotionId)
            .Skip((pageIndex - 1) * pageSize)
            .Take(pageSize)
            .Select(p => new PromotionDto
            {
                PromotionId = p.PromotionId,
                Code = p.Code,
                DiscountPercent = p.DiscountPercent,
                MaxDiscountAmount = p.MaxDiscountAmount,
                MinOrderValue = p.MinOrderValue,
                StartDate = p.StartDate,
                EndDate = p.EndDate,
                UsageLimit = p.UsageLimit,
                UsedCount = p.UsedCount
            })
            .ToListAsync();

        return new PagedResult<PromotionDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageIndex = pageIndex,
            PageSize = pageSize
        };
    }

    public async Task<int> CreatePromotionAsync(CreatePromotionDto dto)
    {
        var entity = new Promotion
        {
            Code = dto.Code.Trim().ToUpperInvariant(),
            DiscountPercent = dto.DiscountPercent,
            MaxDiscountAmount = dto.MaxDiscountAmount,
            MinOrderValue = dto.MinOrderValue,
            StartDate = dto.StartDate,
            EndDate = dto.EndDate,
            UsageLimit = dto.UsageLimit,
            UsedCount = 0
        };
        _context.Promotions.Add(entity);
        await _context.SaveChangesAsync();
        return entity.PromotionId;
    }

    public async Task DeletePromotionAsync(int id)
    {
        var entity = await _context.Promotions.FindAsync(id)
            ?? throw new KeyNotFoundException("Không tìm thấy mã khuyến mãi.");
        _context.Promotions.Remove(entity);
        await _context.SaveChangesAsync();
    }
}
