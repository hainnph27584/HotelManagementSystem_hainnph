using System.ComponentModel.DataAnnotations;
using HotelSystem.Shared.Enums;

namespace HotelSystem.Shared.DTOs.FrontDesk;

public class UpdateRoomStatusDto
{
    [Required]
    public RoomStatus Status { get; set; }
}
