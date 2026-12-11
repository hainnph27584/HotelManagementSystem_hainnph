using System.ComponentModel.DataAnnotations;
using HotelSystem.Shared.Enums;

namespace HotelSystem.Shared.DTOs.FrontDesk;

public class CheckOutRequestDto
{
    [Required]
    public int BookingId { get; set; }

    [Range(0, double.MaxValue)]
    public decimal ExtraFee { get; set; } = 0;

    [Required]
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;

    [MaxLength(500)]
    public string? Note { get; set; }
}
