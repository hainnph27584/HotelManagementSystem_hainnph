namespace HotelSystem.Shared.DTOs.Rooms;

public class RoomTypeAvailabilityDto
{
    public int RoomTypeId { get; set; }
    public string TypeName { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal BasePrice { get; set; }
    public int MaxAdults { get; set; }
    public int MaxChildren { get; set; }
    public double? AreaSqm { get; set; }
    public string? Amenities { get; set; }
    public string? ImageUrl { get; set; }
    public int AvailableRoomCount { get; set; }
    public int TotalNights { get; set; }
    public decimal EstimatedTotalPrice { get; set; }
}
