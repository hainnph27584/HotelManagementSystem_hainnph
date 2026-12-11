using HotelSystem.API.Services;
using HotelSystem.Shared.DTOs.Rooms;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelSystem.API.Controllers;

[ApiController]
public class RoomsController : ControllerBase
{
    private readonly IRoomService _roomService;

    public RoomsController(IRoomService roomService)
    {
        _roomService = roomService;
    }

    [AllowAnonymous]
    [HttpGet("api/rooms/search")]
    public async Task<IActionResult> SearchAvailableRoomTypes([FromQuery] RoomSearchRequestDto request)
    {
        try
        {
            var result = await _roomService.SearchAvailableRoomTypesAsync(request);
            return Ok(result);
        }
        catch (ArgumentException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [AllowAnonymous]
    [HttpGet("api/room-types")]
    public async Task<IActionResult> GetAllRoomTypes()
    {
        var result = await _roomService.GetAllRoomTypesAsync();
        return Ok(result);
    }

    [AllowAnonymous]
    [HttpGet("api/room-types/{id:int}")]
    public async Task<IActionResult> GetRoomTypeById(int id)
    {
        var result = await _roomService.GetRoomTypeByIdAsync(id);
        if (result is null)
        {
            return NotFound(new { message = "Không tìm thấy hạng phòng." });
        }

        return Ok(result);
    }

    [Authorize(Roles = "Receptionist,Admin")]
    [HttpGet("api/rooms")]
    public async Task<IActionResult> GetAllRooms()
    {
        var result = await _roomService.GetAllRoomsAsync();
        return Ok(result);
    }
}
