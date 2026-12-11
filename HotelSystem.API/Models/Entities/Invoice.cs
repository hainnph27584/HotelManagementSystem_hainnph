using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using HotelSystem.Shared.Enums;

namespace HotelSystem.API.Models.Entities;

public class Invoice
{
    [Key]
    public int InvoiceId { get; set; }

    [Required]
    public int BookingId { get; set; }

    [Required]
    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalRoomCharge { get; set; }

    [Column(TypeName = "decimal(18,2)")]
    public decimal TotalServiceCharge { get; set; } = 0;

    [Column(TypeName = "decimal(18,2)")]
    public decimal ExtraFee { get; set; } = 0;

    [Column(TypeName = "decimal(18,2)")]
    public decimal DiscountAmount { get; set; } = 0;

    [Column(TypeName = "decimal(18,2)")]
    public decimal DepositPaid { get; set; } = 0;

    [Required]
    [Column(TypeName = "decimal(18,2)")]
    public decimal FinalAmountDue { get; set; }

    public PaymentMethod? PaymentMethod { get; set; }

    public PaymentStatus? PaymentStatus { get; set; }

    [Required]
    public int IssuedBy { get; set; }

    public DateTime IssuedAt { get; set; } = DateTime.Now;

    // Navigation properties
    [ForeignKey(nameof(BookingId))]
    public Booking Booking { get; set; } = null!;

    [ForeignKey(nameof(IssuedBy))]
    public User IssuedByUser { get; set; } = null!;
}
