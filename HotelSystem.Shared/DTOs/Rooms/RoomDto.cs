namespace HotelSystem.Shared.DTOs.Rooms;

public class RoomDto
{
    public int RoomId { get; set; }
    public string RoomNumber { get; set; } = string.Empty;
    public int Floor { get; set; }
    public int RoomTypeId { get; set; }
    public string TypeName { get; set; } = string.Empty;
    public decimal BasePrice { get; set; }
    public string CurrentStatus { get; set; } = string.Empty;
}
