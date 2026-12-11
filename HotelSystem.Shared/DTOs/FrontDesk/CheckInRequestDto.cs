using System.ComponentModel.DataAnnotations;

namespace HotelSystem.Shared.DTOs.FrontDesk;

public class CheckInRequestDto
{
    public int? BookingId { get; set; }

    [Required(ErrorMessage = "Họ tên khách không được để trống.")]
    [MaxLength(100)]
    public string GuestFullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Số điện thoại không được để trống.")]
    [MaxLength(15)]
    public string GuestPhone { get; set; } = string.Empty;

    [Required(ErrorMessage = "Số CCCD/Passport không được để trống.")]
    [MaxLength(20)]
    public string GuestIdentityCard { get; set; } = string.Empty;

    public List<int> RoomIds { get; set; } = new();

    public DateTime? CheckOutDate { get; set; }
}
