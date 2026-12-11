using HotelSystem.API.Services;
using HotelSystem.Shared.DTOs.Admin;
using HotelSystem.Shared.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelSystem.API.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin")]
public class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;

    public AdminController(IAdminService adminService)
    {
        _adminService = adminService;
    }

    [HttpGet("dashboard")]
    public async Task<IActionResult> GetDashboard()
    {
        return Ok(await _adminService.GetDashboardAsync());
    }

    // RoomTypes CRUD
    [HttpGet("room-types")]
    public async Task<IActionResult> GetRoomTypes([FromQuery] string? keyword = null, [FromQuery] int pageIndex = 1, [FromQuery] int pageSize = 10)
    {
        return Ok(await _adminService.GetPagedRoomTypesAsync(keyword, pageIndex, pageSize));
    }

    [HttpPost("room-types")]
    public async Task<IActionResult> CreateRoomType([FromBody] UpsertRoomTypeDto dto)
    {
        var id = await _adminService.CreateRoomTypeAsync(dto);
        return Ok(new { id });
    }

    [HttpPut("room-types/{id:int}")]
    public async Task<IActionResult> UpdateRoomType(int id, [FromBody] UpsertRoomTypeDto dto)
    {
        await _adminService.UpdateRoomTypeAsync(id, dto);
        return NoContent();
    }

    [HttpDelete("room-types/{id:int}")]
    public async Task<IActionResult> DeleteRoomType(int id)
    {
        await _adminService.DeleteRoomTypeAsync(id);
        return NoContent();
    }

    // Rooms CRUD
    [HttpGet("rooms")]
    public async Task<IActionResult> GetRooms(
        [FromQuery] string? keyword = null,
        [FromQuery] int? floor = null,
        [FromQuery] int? roomTypeId = null,
        [FromQuery] RoomStatus? status = null,
        [FromQuery] int pageIndex = 1,
        [FromQuery] int pageSize = 10)
    {
        return Ok(await _adminService.GetPagedRoomsAsync(keyword, floor, roomTypeId, status, pageIndex, pageSize));
    }

    [HttpPost("rooms")]
    public async Task<IActionResult> CreateRoom([FromBody] UpsertRoomDto dto)
    {
        var id = await _adminService.CreateRoomAsync(dto);
        return Ok(new { id });
    }

    [HttpPut("rooms/{id:int}")]
    public async Task<IActionResult> UpdateRoom(int id, [FromBody] UpsertRoomDto dto)
    {
        await _adminService.UpdateRoomAsync(id, dto);
        return NoContent();
    }

    [HttpDelete("rooms/{id:int}")]
    public async Task<IActionResult> DeleteRoom(int id)
    {
        await _adminService.DeleteRoomAsync(id);
        return NoContent();
    }

    // Services CRUD
    [HttpGet("services")]
    public async Task<IActionResult> GetServices([FromQuery] string? keyword = null, [FromQuery] int pageIndex = 1, [FromQuery] int pageSize = 10)
    {
        return Ok(await _adminService.GetPagedServicesAsync(keyword, pageIndex, pageSize));
    }

    [HttpPost("services")]
    public async Task<IActionResult> CreateService([FromBody] UpsertServiceDto dto)
    {
        var id = await _adminService.CreateServiceAsync(dto);
        return Ok(new { id });
    }

    [HttpPut("services/{id:int}")]
    public async Task<IActionResult> UpdateService(int id, [FromBody] UpsertServiceDto dto)
    {
        await _adminService.UpdateServiceAsync(id, dto);
        return NoContent();
    }

    [HttpDelete("services/{id:int}")]
    public async Task<IActionResult> DeleteService(int id)
    {
        await _adminService.DeleteServiceAsync(id);
        return NoContent();
    }

    // Promotions CRUD
    [HttpGet("promotions")]
    public async Task<IActionResult> GetPromotions([FromQuery] string? keyword = null, [FromQuery] int pageIndex = 1, [FromQuery] int pageSize = 10)
    {
        return Ok(await _adminService.GetPromotionsAsync(keyword, pageIndex, pageSize));
    }

    [HttpPost("promotions")]
    public async Task<IActionResult> CreatePromotion([FromBody] CreatePromotionDto dto)
    {
        var id = await _adminService.CreatePromotionAsync(dto);
        return Ok(new { id });
    }

    [HttpDelete("promotions/{id:int}")]
    public async Task<IActionResult> DeletePromotion(int id)
    {
        await _adminService.DeletePromotionAsync(id);
        return NoContent();
    }
}
