using HotelSystem.API.Data;
using HotelSystem.API.Hubs;
using HotelSystem.Shared.Enums;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace HotelSystem.API.BackgroundServices;

public class BookingExpirationWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IHubContext<HotelHub> _hubContext;
    private readonly ILogger<BookingExpirationWorker> _logger;

    public BookingExpirationWorker(
        IServiceScopeFactory scopeFactory,
        IHubContext<HotelHub> hubContext,
        ILogger<BookingExpirationWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _hubContext = hubContext;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await CancelExpiredBookingsAsync(stoppingToken);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi chạy BookingExpirationWorker.");
            }

            await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
        }
    }

    private async Task CancelExpiredBookingsAsync(CancellationToken cancellationToken)
    {
        using var scope = _scopeFactory.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<HotelDbContext>();

        var cutoffTime = DateTime.UtcNow.AddMinutes(-15);

        var expiredBookings = await context.Bookings
            .Include(b => b.Promotion)
            .Where(b => b.Status == BookingStatus.Pending && b.CreatedAt <= cutoffTime)
            .ToListAsync(cancellationToken);

        if (expiredBookings.Count == 0)
        {
            return;
        }

        foreach (var booking in expiredBookings)
        {
            booking.Status = BookingStatus.Cancelled;
            booking.LockedUntil = null;

            if (booking.Promotion is not null && booking.Promotion.UsedCount > 0)
            {
                booking.Promotion.UsedCount -= 1;
            }
        }

        await context.SaveChangesAsync(cancellationToken);
        await _hubContext.Clients.All.SendAsync("DataChanged", "Updated", cancellationToken);
        _logger.LogInformation("Đã tự động hủy {Count} đơn đặt phòng quá hạn 15 phút.", expiredBookings.Count);
    }
}
