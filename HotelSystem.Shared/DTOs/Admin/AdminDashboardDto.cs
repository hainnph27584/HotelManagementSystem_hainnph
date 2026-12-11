namespace HotelSystem.Shared.DTOs.Admin;

public class MonthlyRevenuePointDto
{
    public string MonthLabel { get; set; } = string.Empty;
    public decimal Revenue { get; set; }
}

public class RoomTypeDistributionDto
{
    public string TypeName { get; set; } = string.Empty;
    public int BookingCount { get; set; }
}

public class AdminDashboardDto
{
    public decimal TotalRevenueThisMonth { get; set; }
    public int TotalBookingsThisMonth { get; set; }
    public double OccupancyRatePercent { get; set; }
    public int ActiveGuestsCount { get; set; }
    public List<MonthlyRevenuePointDto> MonthlyRevenueChart { get; set; } = new();
    public List<RoomTypeDistributionDto> RoomTypeDistribution { get; set; } = new();
}
