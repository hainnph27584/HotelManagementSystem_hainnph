namespace HotelSystem.Shared.DTOs.FrontDesk;

public class ServiceDto
{
    public int ServiceId { get; set; }
    public string ServiceName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public string? Unit { get; set; }
    public bool IsActive { get; set; }
}
