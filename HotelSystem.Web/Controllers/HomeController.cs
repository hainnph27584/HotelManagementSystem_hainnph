using System.Diagnostics;
using HotelSystem.Shared.DTOs.Rooms;
using HotelSystem.Web.Models;
using HotelSystem.Web.Services;
using Microsoft.AspNetCore.Mvc;

namespace HotelSystem.Web.Controllers;

public class HomeController : Controller
{
    private readonly HotelApiClient _apiClient;

    public HomeController(HotelApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    public async Task<IActionResult> Index([FromQuery] RoomSearchRequestDto? search)
    {
        var request = search ?? new RoomSearchRequestDto();
        if (request.CheckInDate == default)
        {
            request.CheckInDate = DateTime.Today;
        }
        if (request.CheckOutDate == default || request.CheckOutDate <= request.CheckInDate)
        {
            request.CheckOutDate = request.CheckInDate.AddDays(1);
        }
        if (request.Adults < 1)
        {
            request.Adults = 1;
        }

        var availableRooms = await _apiClient.SearchRoomsAsync(request);
        ViewBag.SearchRequest = request;

        return View(availableRooms);
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
