using HotelSystem.Shared.DTOs.Admin;
using HotelSystem.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelSystem.Web.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class DashboardController : Controller
{
    private readonly HotelApiClient _apiClient;

    public DashboardController(HotelApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<IActionResult> Index()
    {
        var data = await _apiClient.GetAdminDashboardAsync() ?? new AdminDashboardDto();
        return View(data);
    }

    public async Task<IActionResult> RoomTypes(string? keyword = null, int pageIndex = 1)
    {
        ViewBag.Keyword = keyword;
        var list = await _apiClient.GetPagedRoomTypesAsync(keyword, pageIndex, 10);
        return View(list);
    }

    [HttpPost]
    public async Task<IActionResult> CreateRoomType(UpsertRoomTypeDto dto)
    {
        await _apiClient.CreateRoomTypeAsync(dto);
        return RedirectToAction(nameof(RoomTypes));
    }

    [HttpPost]
    public async Task<IActionResult> EditRoomType(int id, UpsertRoomTypeDto dto)
    {
        await _apiClient.UpdateRoomTypeAsync(id, dto);
        return RedirectToAction(nameof(RoomTypes));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteRoomType(int id)
    {
        await _apiClient.DeleteRoomTypeAsync(id);
        return RedirectToAction(nameof(RoomTypes));
    }

    public async Task<IActionResult> Rooms(string? keyword = null, int? floor = null, int? roomTypeId = null, string? status = null, int pageIndex = 1)
    {
        ViewBag.Keyword = keyword;
        ViewBag.Floor = floor;
        ViewBag.RoomTypeId = roomTypeId;
        ViewBag.Status = status;
        ViewBag.RoomTypes = await _apiClient.GetRoomTypesAsync();
        var list = await _apiClient.GetPagedRoomsAsync(keyword, floor, roomTypeId, status, pageIndex, 10);
        return View(list);
    }

    [HttpPost]
    public async Task<IActionResult> CreateRoom(UpsertRoomDto dto)
    {
        await _apiClient.CreateRoomAsync(dto);
        return RedirectToAction(nameof(Rooms));
    }

    [HttpPost]
    public async Task<IActionResult> EditRoom(int id, UpsertRoomDto dto)
    {
        await _apiClient.UpdateRoomAsync(id, dto);
        return RedirectToAction(nameof(Rooms));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteRoom(int id)
    {
        await _apiClient.DeleteRoomAsync(id);
        return RedirectToAction(nameof(Rooms));
    }

    public async Task<IActionResult> Services(string? keyword = null, int pageIndex = 1)
    {
        ViewBag.Keyword = keyword;
        var list = await _apiClient.GetPagedServicesAsync(keyword, pageIndex, 10);
        return View(list);
    }

    [HttpPost]
    public async Task<IActionResult> CreateService(UpsertServiceDto dto)
    {
        await _apiClient.CreateServiceAsync(dto);
        return RedirectToAction(nameof(Services));
    }

    [HttpPost]
    public async Task<IActionResult> EditService(int id, UpsertServiceDto dto)
    {
        await _apiClient.UpdateServiceAsync(id, dto);
        return RedirectToAction(nameof(Services));
    }

    [HttpPost]
    public async Task<IActionResult> DeleteService(int id)
    {
        await _apiClient.DeleteServiceAsync(id);
        return RedirectToAction(nameof(Services));
    }

    public async Task<IActionResult> Promotions(string? keyword = null, int pageIndex = 1)
    {
        ViewBag.Keyword = keyword;
        var list = await _apiClient.GetPromotionsAsync(keyword, pageIndex, 10);
        return View(list);
    }

    [HttpPost]
    public async Task<IActionResult> CreatePromotion(CreatePromotionDto dto)
    {
        await _apiClient.CreatePromotionAsync(dto);
        return RedirectToAction(nameof(Promotions));
    }

    [HttpPost]
    public async Task<IActionResult> DeletePromotion(int id)
    {
        await _apiClient.DeletePromotionAsync(id);
        return RedirectToAction(nameof(Promotions));
    }
}
