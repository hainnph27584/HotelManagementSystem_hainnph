using System.ComponentModel.DataAnnotations;
using HotelSystem.Shared.Enums;

namespace HotelSystem.Shared.DTOs.Admin;

public class UpsertRoomTypeDto
{
    [Required, MaxLength(100)]
    public string TypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    [Required]
    public decimal BasePrice { get; set; }
    [Required]
    public int MaxAdults { get; set; } = 2;
    [Required]
    public int MaxChildren { get; set; } = 1;
    public double? AreaSqm { get; set; }
    [MaxLength(500)]
    public string? Amenities { get; set; }
    [MaxLength(500)]
    public string? ImageUrl { get; set; }
}

public class UpsertRoomDto
{
    [Required, MaxLength(10)]
    public string RoomNumber { get; set; } = string.Empty;
    [Required]
    public int Floor { get; set; } = 1;
    [Required]
    public int RoomTypeId { get; set; }
    public RoomStatus CurrentStatus { get; set; } = RoomStatus.Available;
}

public class UpsertServiceDto
{
    [Required, MaxLength(100)]
    public string ServiceName { get; set; } = string.Empty;
    [Required]
    public decimal UnitPrice { get; set; }
    [MaxLength(20)]
    public string? Unit { get; set; }
    public bool IsActive { get; set; } = true;
}

public class PromotionDto
{
    public int PromotionId { get; set; }
    public string Code { get; set; } = string.Empty;
    public int? DiscountPercent { get; set; }
    public decimal? MaxDiscountAmount { get; set; }
    public decimal? MinOrderValue { get; set; }
    public DateTime StartDate { get; set; }
    public DateTime EndDate { get; set; }
    public int UsageLimit { get; set; }
    public int UsedCount { get; set; }
}

public class CreatePromotionDto
{
    [Required, MaxLength(20)]
    public string Code { get; set; } = string.Empty;
    [Range(1, 100)]
    public int DiscountPercent { get; set; } = 10;
    public decimal? MaxDiscountAmount { get; set; }
    public decimal? MinOrderValue { get; set; }
    [Required]
    public DateTime StartDate { get; set; } = DateTime.Today;
    [Required]
    public DateTime EndDate { get; set; } = DateTime.Today.AddMonths(1);
    [Range(1, 100000)]
    public int UsageLimit { get; set; } = 100;
}
