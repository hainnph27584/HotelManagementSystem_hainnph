using System.ComponentModel.DataAnnotations;

namespace HotelSystem.Shared.DTOs.Bookings;

public class BookingItemRequestDto
{
    [Required]
    public int RoomTypeId { get; set; }

    [Range(1, 20, ErrorMessage = "Số lượng phòng phải từ 1 đến 20.")]
    public int Quantity { get; set; } = 1;
}

public class CreateBookingRequestDto
{
    [Required]
    public DateTime CheckInDate { get; set; }

    [Required]
    public DateTime CheckOutDate { get; set; }

    [Range(1, 20)]
    public int Adults { get; set; } = 1;

    [Range(0, 20)]
    public int Children { get; set; } = 0;

    [MaxLength(500)]
    public string? SpecialRequests { get; set; }

    [MaxLength(20)]
    public string? PromotionCode { get; set; }

    [MaxLength(100)]
    public string? GuestFullName { get; set; }

    [MaxLength(15)]
    public string? GuestPhone { get; set; }

    [MaxLength(20)]
    public string? GuestIdentityCard { get; set; }

    [Required]
    [MinLength(1, ErrorMessage = "Vui lòng chọn ít nhất 1 hạng phòng.")]
    public List<BookingItemRequestDto> Items { get; set; } = new();
}
