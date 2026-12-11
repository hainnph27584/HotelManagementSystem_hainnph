namespace HotelSystem.Shared.DTOs.Rooms;

public class RoomTypeReviewDto
{
    public int ReviewId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public int Rating { get; set; }
    public string? Comment { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class RoomTypeDetailDto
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
    public List<RoomTypeReviewDto> Reviews { get; set; } = new();
}
