using HotelSystem.Shared.DTOs.Bookings;
using HotelSystem.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HotelSystem.Web.Controllers;

[Authorize]
public class BookingController : Controller
{
    private readonly HotelApiClient _apiClient;

    public BookingController(HotelApiClient apiClient)
    {
        _apiClient = apiClient;
    }

    [HttpGet]
    public async Task<IActionResult> Create(int roomTypeId, DateTime? checkInDate, DateTime? checkOutDate, int adults = 1, int children = 0)
    {
        var checkIn = checkInDate ?? DateTime.Today;
        var checkOut = checkOutDate ?? checkIn.AddDays(1);
        if (checkOut <= checkIn) checkOut = checkIn.AddDays(1);

        var roomType = await _apiClient.GetRoomTypeDetailAsync(roomTypeId);
        if (roomType is null)
        {
            return NotFound();
        }

        ViewBag.RoomType = roomType;
        var model = new CreateBookingRequestDto
        {
            CheckInDate = checkIn,
            CheckOutDate = checkOut,
            Adults = adults,
            Children = children,
            Items = new List<BookingItemRequestDto>
            {
                new() { RoomTypeId = roomTypeId, Quantity = 1 }
            }
        };

        return View(model);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateBookingRequestDto model)
    {
        var roomTypeId = model.Items.FirstOrDefault()?.RoomTypeId ?? 0;
        var roomType = await _apiClient.GetRoomTypeDetailAsync(roomTypeId);
        ViewBag.RoomType = roomType;

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        var (data, error) = await _apiClient.CreateBookingAsync(model);
        if (data is null)
        {
            ModelState.AddModelError(string.Empty, error ?? "Không thể tạo đơn đặt phòng.");
            return View(model);
        }

        return RedirectToAction(nameof(Payment), new { id = data.BookingId });
    }

    [HttpGet]
    public async Task<IActionResult> Payment(int id)
    {
        var booking = await _apiClient.GetBookingDetailAsync(id);
        if (booking is null)
        {
            return NotFound();
        }

        return View(booking);
    }

    [HttpPost]
    public async Task<IActionResult> ConfirmDeposit(int id)
    {
        var (data, error) = await _apiClient.ConfirmDepositAsync(id);
        if (data is null)
        {
            TempData["Error"] = error ?? "Xác nhận thanh toán thất bại.";
            return RedirectToAction(nameof(Payment), new { id });
        }

        TempData["Success"] = $"Đã xác nhận thanh toán cọc cho đơn {data.BookingCode}!";
        return RedirectToAction(nameof(MyBookings));
    }

    [HttpGet]
    public async Task<IActionResult> MyBookings(string? keyword = null, string? status = null, int pageIndex = 1)
    {
        ViewBag.Keyword = keyword;
        ViewBag.Status = status;
        var bookings = await _apiClient.GetMyBookingsAsync(keyword, status, pageIndex, 10);
        return View(bookings);
    }

    [HttpPost]
    public async Task<IActionResult> Cancel(int id)
    {
        var (success, error) = await _apiClient.CancelBookingAsync(id);
        if (success)
        {
            TempData["Success"] = "Đã hủy đơn đặt phòng thành công.";
        }
        else
        {
            TempData["Error"] = error ?? "Không thể hủy đơn đặt phòng.";
        }

        return RedirectToAction(nameof(MyBookings));
    }

    [HttpPost]
    public async Task<IActionResult> SubmitReview(CreateReviewRequestDto request)
    {
        var (success, error) = await _apiClient.SubmitReviewAsync(request.BookingId, request);
        if (success)
        {
            TempData["Success"] = "Cảm ơn bạn đã gửi đánh giá!";
        }
        else
        {
            TempData["Error"] = error ?? "Không thể gửi đánh giá.";
        }

        return RedirectToAction(nameof(MyBookings));
    }
}
