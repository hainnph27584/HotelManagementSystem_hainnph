using System.ComponentModel.DataAnnotations;

namespace HotelSystem.Shared.DTOs.Bookings;

public class CreateReviewRequestDto
{
    public int BookingId { get; set; }

    [Required]
    [Range(1, 5, ErrorMessage = "Đánh giá phải từ 1 đến 5 sao.")]
    public int Rating { get; set; }

    [MaxLength(1000, ErrorMessage = "Nhận xét tối đa 1000 ký tự.")]
    public string? Comment { get; set; }
}
