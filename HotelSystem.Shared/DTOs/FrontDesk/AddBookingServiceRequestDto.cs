using System.ComponentModel.DataAnnotations;

namespace HotelSystem.Shared.DTOs.FrontDesk;

public class AddBookingServiceRequestDto
{
    [Required]
    public int BookingId { get; set; }

    [Required]
    public int RoomId { get; set; }

    [Required]
    public int ServiceId { get; set; }

    [Range(1, 100, ErrorMessage = "Số lượng phải từ 1 đến 100.")]
    public int Quantity { get; set; } = 1;
}
