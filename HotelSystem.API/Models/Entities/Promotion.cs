using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace HotelSystem.API.Models.Entities;

public class Promotion
{
    [Key]
    public int PromotionId { get; set; }

    [Required]
    [MaxLength(20)]
    public string Code { get; set; } = string.Empty;

    public int? DiscountPercent { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? MaxDiscountAmount { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal? MinOrderValue { get; set; }

    [Required]
    public DateTime StartDate { get; set; }

    [Required]
    public DateTime EndDate { get; set; }

    [Required]
    public int UsageLimit { get; set; }

    public int UsedCount { get; set; } = 0;

    // Navigation properties
    public ICollection<Booking> Bookings { get; set; } = new List<Booking>();
}
