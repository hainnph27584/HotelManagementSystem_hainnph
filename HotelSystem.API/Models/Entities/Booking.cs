using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using HotelSystem.Shared.Enums;

namespace HotelSystem.API.Models.Entities;

public class Booking
{
    [Key]
    public int BookingId { get; set; }

    [Required]
    [MaxLength(20)]
    public string BookingCode { get; set; } = string.Empty;

    public int? CustomerId { get; set; }

    [Required]
    [MaxLength(100)]
    public string GuestName { get; set; } = string.Empty;

    [Required]
    [MaxLength(15)]
    public string GuestPhone { get; set; } = string.Empty;

    [MaxLength(20)]
    public string? GuestIdentityCard { get; set; }

    [Required]
    public DateTime CheckInDate { get; set; }

    [Required]
    public DateTime CheckOutDate { get; set; }

    public DateTime? ActualCheckIn { get; set; }

    public DateTime? ActualCheckOut { get; set; }

    public int? PromotionId { get; set; }

    [Required]
    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalRoomAmount { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal DepositAmount { get; set; } = 0;

    [Required]
    public BookingStatus Status { get; set; }

    public DateTime? LockedUntil { get; set; }

    [Required]
    public BookingSource BookingSource { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.Now;

    // Navigation properties
    [ForeignKey(nameof(CustomerId))]
    public User? Customer { get; set; }

    [ForeignKey(nameof(PromotionId))]
    public Promotion? Promotion { get; set; }

    public ICollection<BookingDetail> BookingDetails { get; set; } = new List<BookingDetail>();
    public ICollection<BookingService> BookingServices { get; set; } = new List<BookingService>();
    public Invoice? Invoice { get; set; }
    public Review? Review { get; set; }
}
