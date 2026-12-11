using System.Security.Claims;
using HotelSystem.API.Hubs;
using HotelSystem.API.Services;
using HotelSystem.Shared.DTOs.Bookings;
using HotelSystem.Shared.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace HotelSystem.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class BookingsController : ControllerBase
{
    private readonly IBookingService _bookingService;
    private readonly IHubContext<HotelHub> _hubContext;

    public BookingsController(IBookingService bookingService, IHubContext<HotelHub> hubContext)
    {
        _bookingService = bookingService;
        _hubContext = hubContext;
    }

    [HttpPost]
    public async Task<IActionResult> CreateBooking([FromBody] CreateBookingRequestDto request)
    {
        try
        {
            var userId = GetCurrentUserId();
            var role = User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("Role");
            var isWalkIn = role is nameof(UserRole.Receptionist) or nameof(UserRole.Admin);

            var result = await _bookingService.CreateBookingAsync(request, userId, isWalkIn);
            await _hubContext.Clients.All.SendAsync("DataChanged", "Updated");
            return CreatedAtAction(nameof(GetBookingById), new { id = result.BookingId }, result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return Conflict(new { message = ex.Message });
        }
    }

    [HttpGet("my")]
    public async Task<IActionResult> GetMyBookings(
        [FromQuery] string? keyword = null,
        [FromQuery] BookingStatus? status = null,
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 10)
    {
        var userId = GetCurrentUserId();
        if (!userId.HasValue)
        {
            return Unauthorized();
        }

        var result = await _bookingService.GetMyBookingsAsync(userId.Value, keyword, status, pageIndex, pageSize);
        return Ok(result);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetBookingById(int id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var role = User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("Role");

            var result = await _bookingService.GetBookingByIdAsync(id, userId, role);
            if (result is null)
            {
                return NotFound(new { message = "Không tìm thấy đơn đặt phòng." });
            }

            return Ok(result);
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
    }

    [HttpPost("{id:int}/confirm-deposit")]
    public async Task<IActionResult> ConfirmDeposit(int id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var role = User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("Role");

            var result = await _bookingService.ConfirmDepositAsync(id, userId, role);
            await _hubContext.Clients.All.SendAsync("DataChanged", "Updated");
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{id:int}/cancel")]
    public async Task<IActionResult> CancelBooking(int id)
    {
        try
        {
            var userId = GetCurrentUserId();
            var role = User.FindFirstValue(ClaimTypes.Role) ?? User.FindFirstValue("Role");

            var result = await _bookingService.CancelBookingAsync(id, userId, role);
            await _hubContext.Clients.All.SendAsync("DataChanged", "Updated");
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("{id:int}/review")]
    public async Task<IActionResult> AddReview(int id, [FromBody] CreateReviewRequestDto request)
    {
        try
        {
            var userId = GetCurrentUserId();
            if (!userId.HasValue)
            {
                return Unauthorized();
            }

            await _bookingService.AddReviewAsync(id, userId.Value, request);
            return Ok(new { message = "Cảm ơn bạn đã gửi đánh giá!" });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (UnauthorizedAccessException)
        {
            return Forbid();
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    private int? GetCurrentUserId()
    {
        var raw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("UserId");
        return int.TryParse(raw, out var id) ? id : null;
    }
}
