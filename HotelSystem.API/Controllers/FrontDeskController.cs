using System.Security.Claims;
using HotelSystem.API.Hubs;
using HotelSystem.API.Services;
using HotelSystem.Shared.DTOs.FrontDesk;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.SignalR;

namespace HotelSystem.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Receptionist,Admin")]
public class FrontDeskController : ControllerBase
{
    private readonly IFrontDeskService _frontDeskService;
    private readonly IHubContext<HotelHub> _hubContext;

    public FrontDeskController(IFrontDeskService frontDeskService, IHubContext<HotelHub> hubContext)
    {
        _frontDeskService = frontDeskService;
        _hubContext = hubContext;
    }

    [HttpPost("check-in")]
    public async Task<IActionResult> CheckIn([FromBody] CheckInRequestDto request)
    {
        try
        {
            var result = await _frontDeskService.CheckInAsync(request);
            await _hubContext.Clients.All.SendAsync("DataChanged", "Updated");
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("services")]
    public async Task<IActionResult> AddServiceToBooking([FromBody] AddBookingServiceRequestDto request)
    {
        try
        {
            await _frontDeskService.AddServiceToBookingAsync(request);
            return Ok(new { message = "Đã thêm dịch vụ vào đơn đặt phòng." });
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPost("check-out")]
    public async Task<IActionResult> CheckOut([FromBody] CheckOutRequestDto request)
    {
        try
        {
            var userIdRaw = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? User.FindFirstValue("UserId");
            if (!int.TryParse(userIdRaw, out var issuedByUserId))
            {
                return Unauthorized();
            }

            var result = await _frontDeskService.CheckOutAsync(request, issuedByUserId);
            await _hubContext.Clients.All.SendAsync("DataChanged", "Updated");
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
        catch (InvalidOperationException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPatch("rooms/{roomId:int}/status")]
    public async Task<IActionResult> UpdateRoomStatus(int roomId, [FromBody] UpdateRoomStatusDto request)
    {
        try
        {
            var result = await _frontDeskService.UpdateRoomStatusAsync(roomId, request.Status);
            await _hubContext.Clients.All.SendAsync("DataChanged", "Updated");
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            return NotFound(new { message = ex.Message });
        }
    }

    [HttpGet("active-bookings")]
    [HttpGet("bookings/active")]
    public async Task<IActionResult> GetActiveBookings([FromQuery] string? keyword = null)
    {
        var result = await _frontDeskService.GetActiveBookingsAsync(keyword);
        return Ok(result);
    }

    [HttpGet("services")]
    public async Task<IActionResult> GetActiveServices()
    {
        var result = await _frontDeskService.GetActiveServicesAsync();
        return Ok(result);
    }
    [HttpGet("bookings/{bookingId}/services")]
    public async Task<IActionResult> GetBookingServices(int bookingId)
    {
        var result = await _frontDeskService.GetBookingServicesAsync(bookingId);
        return Ok(result);
    }
}
