using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using HotelSystem.Shared.DTOs.Admin;
using HotelSystem.Shared.DTOs.Auth;
using HotelSystem.Shared.DTOs.Bookings;
using HotelSystem.Shared.DTOs.Common;
using HotelSystem.Shared.DTOs.FrontDesk;
using HotelSystem.Shared.DTOs.Rooms;

namespace HotelSystem.Web.Services;

public class HotelApiClient
{
    private readonly HttpClient _httpClient;
    private readonly IHttpContextAccessor _httpContextAccessor;

    public HotelApiClient(HttpClient httpClient, IHttpContextAccessor httpContextAccessor)
    {
        _httpClient = httpClient;
        _httpContextAccessor = httpContextAccessor;
    }

    private void AttachJwtToken()
    {
        var token = _httpContextAccessor.HttpContext?.User?.FindFirst("JwtToken")?.Value;
        if (!string.IsNullOrWhiteSpace(token))
        {
            _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        else
        {
            _httpClient.DefaultRequestHeaders.Authorization = null;
        }
    }

    public async Task<(AuthResponseDto? Data, string? Error)> LoginAsync(LoginRequestDto request)
    {
        var response = await _httpClient.PostAsJsonAsync("api/auth/login", request);
        if (response.IsSuccessStatusCode)
        {
            var data = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
            return (data, null);
        }

        var error = await ReadErrorMessageAsync(response);
        return (null, error ?? "Đăng nhập thất bại.");
    }

    public async Task<(AuthResponseDto? Data, string? Error)> RegisterAsync(RegisterRequestDto request)
    {
        var response = await _httpClient.PostAsJsonAsync("api/auth/register", request);
        if (response.IsSuccessStatusCode)
        {
            var data = await response.Content.ReadFromJsonAsync<AuthResponseDto>();
            return (data, null);
        }

        var error = await ReadErrorMessageAsync(response);
        return (null, error ?? "Đăng ký thất bại.");
    }

    public async Task<PagedResult<RoomTypeAvailabilityDto>> SearchRoomsAsync(RoomSearchRequestDto request)
    {
        AttachJwtToken();
        var query = $"api/rooms/search?CheckInDate={Uri.EscapeDataString(request.CheckInDate.ToString("O"))}" +
                    $"&CheckOutDate={Uri.EscapeDataString(request.CheckOutDate.ToString("O"))}" +
                    $"&Adults={request.Adults}&Children={request.Children}" +
                    $"&PageIndex={request.PageIndex}&PageSize={request.PageSize}";

        if (request.RoomTypeId.HasValue) query += $"&RoomTypeId={request.RoomTypeId.Value}";
        if (!string.IsNullOrWhiteSpace(request.Keyword)) query += $"&Keyword={Uri.EscapeDataString(request.Keyword)}";
        if (request.MinPrice.HasValue) query += $"&MinPrice={request.MinPrice.Value}";
        if (request.MaxPrice.HasValue) query += $"&MaxPrice={request.MaxPrice.Value}";
        if (!string.IsNullOrWhiteSpace(request.SortBy)) query += $"&SortBy={Uri.EscapeDataString(request.SortBy)}";

        var response = await _httpClient.GetAsync(query);
        if (!response.IsSuccessStatusCode)
        {
            return new PagedResult<RoomTypeAvailabilityDto>();
        }

        return await response.Content.ReadFromJsonAsync<PagedResult<RoomTypeAvailabilityDto>>()
               ?? new PagedResult<RoomTypeAvailabilityDto>();
    }

    public async Task<RoomTypeDetailDto?> GetRoomTypeDetailAsync(int id)
    {
        AttachJwtToken();
        var response = await _httpClient.GetAsync($"api/room-types/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<RoomTypeDetailDto>();
    }

    public async Task<(BookingResponseDto? Data, string? Error)> CreateBookingAsync(CreateBookingRequestDto request)
    {
        AttachJwtToken();
        var response = await _httpClient.PostAsJsonAsync("api/bookings", request);
        if (response.IsSuccessStatusCode)
        {
            var data = await response.Content.ReadFromJsonAsync<BookingResponseDto>();
            return (data, null);
        }

        var error = await ReadErrorMessageAsync(response);
        return (null, error ?? "Không thể tạo đơn đặt phòng.");
    }

    public async Task<PagedResult<BookingResponseDto>> GetMyBookingsAsync(
        string? keyword = null,
        string? status = null,
        int pageIndex = 1,
        int pageSize = 10)
    {
        AttachJwtToken();
        var query = $"api/bookings/my?pageIndex={pageIndex}&pageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(keyword)) query += $"&keyword={Uri.EscapeDataString(keyword)}";
        if (!string.IsNullOrWhiteSpace(status)) query += $"&status={Uri.EscapeDataString(status)}";

        var response = await _httpClient.GetAsync(query);
        if (!response.IsSuccessStatusCode)
        {
            return new PagedResult<BookingResponseDto>();
        }

        return await response.Content.ReadFromJsonAsync<PagedResult<BookingResponseDto>>()
               ?? new PagedResult<BookingResponseDto>();
    }

    public async Task<BookingResponseDto?> GetBookingDetailAsync(int id)
    {
        AttachJwtToken();
        var response = await _httpClient.GetAsync($"api/bookings/{id}");
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        return await response.Content.ReadFromJsonAsync<BookingResponseDto>();
    }

    public async Task<(BookingResponseDto? Data, string? Error)> ConfirmDepositAsync(int id)
    {
        AttachJwtToken();
        var response = await _httpClient.PostAsync($"api/bookings/{id}/confirm-deposit", null);
        if (response.IsSuccessStatusCode)
        {
            var data = await response.Content.ReadFromJsonAsync<BookingResponseDto>();
            return (data, null);
        }

        var error = await ReadErrorMessageAsync(response);
        return (null, error ?? "Không thể xác nhận thanh toán cọc.");
    }

    public async Task<(bool Success, string? Error)> CancelBookingAsync(int id)
    {
        AttachJwtToken();
        var response = await _httpClient.PutAsync($"api/bookings/{id}/cancel", null);
        if (response.IsSuccessStatusCode)
        {
            return (true, null);
        }

        var error = await ReadErrorMessageAsync(response);
        return (false, error ?? "Không thể hủy đơn đặt phòng.");
    }

    public async Task<(bool Success, string? Error)> SubmitReviewAsync(int bookingId, CreateReviewRequestDto request)
    {
        AttachJwtToken();
        var response = await _httpClient.PostAsJsonAsync($"api/bookings/{bookingId}/review", request);
        if (response.IsSuccessStatusCode)
        {
            return (true, null);
        }

        var error = await ReadErrorMessageAsync(response);
        return (false, error ?? "Không thể gửi đánh giá.");
    }

    // Admin APIs
    public async Task<AdminDashboardDto?> GetAdminDashboardAsync()
    {
        AttachJwtToken();
        var response = await _httpClient.GetAsync("api/admin/dashboard");
        if (!response.IsSuccessStatusCode) return null;
        return await response.Content.ReadFromJsonAsync<AdminDashboardDto>();
    }

    public async Task<PagedResult<RoomTypeDetailDto>> GetPagedRoomTypesAsync(string? keyword = null, int pageIndex = 1, int pageSize = 10)
    {
        AttachJwtToken();
        var query = $"api/admin/room-types?pageIndex={pageIndex}&pageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(keyword)) query += $"&keyword={Uri.EscapeDataString(keyword)}";
        var response = await _httpClient.GetAsync(query);
        if (!response.IsSuccessStatusCode) return new PagedResult<RoomTypeDetailDto>();
        return await response.Content.ReadFromJsonAsync<PagedResult<RoomTypeDetailDto>>() ?? new PagedResult<RoomTypeDetailDto>();
    }

    public async Task<List<RoomTypeDetailDto>> GetRoomTypesAsync()
    {
        AttachJwtToken();
        var response = await _httpClient.GetAsync("api/room-types");
        if (!response.IsSuccessStatusCode) return new List<RoomTypeDetailDto>();
        return await response.Content.ReadFromJsonAsync<List<RoomTypeDetailDto>>() ?? new List<RoomTypeDetailDto>();
    }

    public async Task<bool> CreateRoomTypeAsync(UpsertRoomTypeDto dto)
    {
        AttachJwtToken();
        var res = await _httpClient.PostAsJsonAsync("api/admin/room-types", dto);
        return res.IsSuccessStatusCode;
    }

    public async Task<bool> UpdateRoomTypeAsync(int id, UpsertRoomTypeDto dto)
    {
        AttachJwtToken();
        var res = await _httpClient.PutAsJsonAsync($"api/admin/room-types/{id}", dto);
        return res.IsSuccessStatusCode;
    }

    public async Task<bool> DeleteRoomTypeAsync(int id)
    {
        AttachJwtToken();
        var res = await _httpClient.DeleteAsync($"api/admin/room-types/{id}");
        return res.IsSuccessStatusCode;
    }

    public async Task<PagedResult<RoomDto>> GetPagedRoomsAsync(string? keyword = null, int? floor = null, int? roomTypeId = null, string? status = null, int pageIndex = 1, int pageSize = 10)
    {
        AttachJwtToken();
        var query = $"api/admin/rooms?pageIndex={pageIndex}&pageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(keyword)) query += $"&keyword={Uri.EscapeDataString(keyword)}";
        if (floor.HasValue) query += $"&floor={floor.Value}";
        if (roomTypeId.HasValue) query += $"&roomTypeId={roomTypeId.Value}";
        if (!string.IsNullOrWhiteSpace(status)) query += $"&status={Uri.EscapeDataString(status)}";
        var res = await _httpClient.GetAsync(query);
        if (!res.IsSuccessStatusCode) return new PagedResult<RoomDto>();
        return await res.Content.ReadFromJsonAsync<PagedResult<RoomDto>>() ?? new PagedResult<RoomDto>();
    }

    public async Task<List<RoomDto>> GetRoomsAsync()
    {
        AttachJwtToken();
        var res = await _httpClient.GetAsync("api/rooms");
        if (!res.IsSuccessStatusCode) return new List<RoomDto>();
        return await res.Content.ReadFromJsonAsync<List<RoomDto>>() ?? new List<RoomDto>();
    }

    public async Task<bool> CreateRoomAsync(UpsertRoomDto dto)
    {
        AttachJwtToken();
        var res = await _httpClient.PostAsJsonAsync("api/admin/rooms", dto);
        return res.IsSuccessStatusCode;
    }

    public async Task<bool> UpdateRoomAsync(int id, UpsertRoomDto dto)
    {
        AttachJwtToken();
        var res = await _httpClient.PutAsJsonAsync($"api/admin/rooms/{id}", dto);
        return res.IsSuccessStatusCode;
    }

    public async Task<bool> DeleteRoomAsync(int id)
    {
        AttachJwtToken();
        var res = await _httpClient.DeleteAsync($"api/admin/rooms/{id}");
        return res.IsSuccessStatusCode;
    }

    public async Task<PagedResult<ServiceDto>> GetPagedServicesAsync(string? keyword = null, int pageIndex = 1, int pageSize = 10)
    {
        AttachJwtToken();
        var query = $"api/admin/services?pageIndex={pageIndex}&pageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(keyword)) query += $"&keyword={Uri.EscapeDataString(keyword)}";
        var res = await _httpClient.GetAsync(query);
        if (!res.IsSuccessStatusCode) return new PagedResult<ServiceDto>();
        return await res.Content.ReadFromJsonAsync<PagedResult<ServiceDto>>() ?? new PagedResult<ServiceDto>();
    }

    public async Task<List<ServiceDto>> GetServicesAsync()
    {
        AttachJwtToken();
        var res = await _httpClient.GetAsync("api/frontdesk/services");
        if (!res.IsSuccessStatusCode) return new List<ServiceDto>();
        return await res.Content.ReadFromJsonAsync<List<ServiceDto>>() ?? new List<ServiceDto>();
    }

    public async Task<bool> CreateServiceAsync(UpsertServiceDto dto)
    {
        AttachJwtToken();
        var res = await _httpClient.PostAsJsonAsync("api/admin/services", dto);
        return res.IsSuccessStatusCode;
    }

    public async Task<bool> UpdateServiceAsync(int id, UpsertServiceDto dto)
    {
        AttachJwtToken();
        var res = await _httpClient.PutAsJsonAsync($"api/admin/services/{id}", dto);
        return res.IsSuccessStatusCode;
    }

    public async Task<bool> DeleteServiceAsync(int id)
    {
        AttachJwtToken();
        var res = await _httpClient.DeleteAsync($"api/admin/services/{id}");
        return res.IsSuccessStatusCode;
    }

    public async Task<PagedResult<PromotionDto>> GetPromotionsAsync(string? keyword = null, int pageIndex = 1, int pageSize = 10)
    {
        AttachJwtToken();
        var query = $"api/admin/promotions?pageIndex={pageIndex}&pageSize={pageSize}";
        if (!string.IsNullOrWhiteSpace(keyword)) query += $"&keyword={Uri.EscapeDataString(keyword)}";
        var res = await _httpClient.GetAsync(query);
        if (!res.IsSuccessStatusCode) return new PagedResult<PromotionDto>();
        return await res.Content.ReadFromJsonAsync<PagedResult<PromotionDto>>() ?? new PagedResult<PromotionDto>();
    }

    public async Task<bool> CreatePromotionAsync(CreatePromotionDto dto)
    {
        AttachJwtToken();
        var res = await _httpClient.PostAsJsonAsync("api/admin/promotions", dto);
        return res.IsSuccessStatusCode;
    }

    public async Task<bool> DeletePromotionAsync(int id)
    {
        AttachJwtToken();
        var res = await _httpClient.DeleteAsync($"api/admin/promotions/{id}");
        return res.IsSuccessStatusCode;
    }

    private static async Task<string?> ReadErrorMessageAsync(HttpResponseMessage response)
    {
        try
        {
            var json = await response.Content.ReadAsStringAsync();
            if (string.IsNullOrWhiteSpace(json)) return null;
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.TryGetProperty("message", out var msg))
            {
                return msg.GetString();
            }
        }
        catch
        {
            // Ignore parse errors
        }

        return null;
    }
}
