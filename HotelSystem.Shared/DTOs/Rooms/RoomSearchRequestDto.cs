namespace HotelSystem.Shared.DTOs.Rooms;

public class RoomSearchRequestDto
{
    public DateTime CheckInDate { get; set; }
    public DateTime CheckOutDate { get; set; }
    public int Adults { get; set; } = 1;
    public int Children { get; set; } = 0;
    public int? RoomTypeId { get; set; }
    public string? Keyword { get; set; }
    public decimal? MinPrice { get; set; }
    public decimal? MaxPrice { get; set; }
    public string? SortBy { get; set; }
    public int PageIndex { get; set; } = 1;
    public int PageSize { get; set; } = 6;
}
