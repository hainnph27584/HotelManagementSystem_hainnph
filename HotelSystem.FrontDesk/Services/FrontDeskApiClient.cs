using HotelSystem.Shared.DTOs.Auth;
using HotelSystem.Shared.DTOs.Bookings;
using HotelSystem.Shared.DTOs.FrontDesk;
using HotelSystem.Shared.DTOs.Rooms;
using HotelSystem.Shared.Enums;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;

namespace HotelSystem.FrontDesk.Services;

public class FrontDeskApiClient
{
    private static readonly HttpClient _httpClient;

    static FrontDeskApiClient()
    {
        var handler = new HttpClientHandler
        {
            ServerCertificateCustomValidationCallback = (_, _, _, _) => true
        };
        _httpClient = new HttpClient(handler)
        {
            BaseAddress = new Uri(UserSession.ApiBaseUrl)
        };
    }

    private static void AttachToken()
    {
        if (!string.IsNullOrWhiteSpace(UserSession.JwtToken))
        {
            _httpClient.DefaultRequestHeaders.Authorization =
                new AuthenticationHeaderValue("Bearer", UserSession.JwtToken);
        }
        else
        {
            _httpClient.DefaultRequestHeaders.Authorization = null;
        }
    }

    public async Task<(AuthResponseDto? Data, string? Error)> LoginAsync(string email, string password)
    {
        var payload = new LoginRequestDto { Email = email, Password = password };
        var content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");
        var response = await _httpClient.PostAsync("api/auth/login", content);
        var json = await response.Content.ReadAsStringAsync();

        if (response.IsSuccessStatusCode)
        {
            return (JsonConvert.DeserializeObject<AuthResponseDto>(json), null);
        }

        return (null, ExtractError(json) ?? "Đăng nhập thất bại.");
    }

    public async Task<List<RoomDto>> GetAllRoomsAsync()
    {
        AttachToken();
        var response = await _httpClient.GetAsync("api/rooms");
        if (!response.IsSuccessStatusCode) return new List<RoomDto>();
        var json = await response.Content.ReadAsStringAsync();
        return JsonConvert.DeserializeObject<List<RoomDto>>(json) ?? new List<RoomDto>();
    }

    public async Task<List<BookingResponseDto>> GetActiveBookingsAsync(string? keyword = null)
    {
        AttachToken();
        var url = string.IsNullOrWhiteSpace(keyword)
            ? "api/frontdesk/bookings/active"
            : $"api/frontdesk/bookings/active?keyword={Uri.EscapeDataString(keyword.Trim())}";
        var response = await _httpClient.GetAsync(url);
        if (!response.IsSuccessStatusCode) return new List<BookingResponseDto>();
        var json = await response.Content.ReadAsStringAsync();
        return JsonConvert.DeserializeObject<List<BookingResponseDto>>(json) ?? new List<BookingResponseDto>();
    }

    public async Task<(BookingResponseDto? Data, string? Error)> CheckInAsync(CheckInRequestDto request)
    {
        AttachToken();
        var content = new StringContent(JsonConvert.SerializeObject(request), Encoding.UTF8, "application/json");
        var response = await _httpClient.PostAsync("api/frontdesk/check-in", content);
        var json = await response.Content.ReadAsStringAsync();
        if (response.IsSuccessStatusCode)
        {
            return (JsonConvert.DeserializeObject<BookingResponseDto>(json), null);
        }
        return (null, ExtractError(json) ?? "Check-in thất bại.");
    }

    public async Task<(bool Success, string? Error)> AddServiceAsync(AddBookingServiceRequestDto request)
    {
        AttachToken();
        var content = new StringContent(JsonConvert.SerializeObject(request), Encoding.UTF8, "application/json");
        var response = await _httpClient.PostAsync("api/frontdesk/services", content);
        if (response.IsSuccessStatusCode) return (true, null);
        var json = await response.Content.ReadAsStringAsync();
        return (false, ExtractError(json) ?? "Thêm dịch vụ thất bại.");
    }

    public async Task<(InvoiceResponseDto? Data, string? Error)> CheckOutAsync(CheckOutRequestDto request)
    {
        AttachToken();
        var content = new StringContent(JsonConvert.SerializeObject(request), Encoding.UTF8, "application/json");
        var response = await _httpClient.PostAsync("api/frontdesk/check-out", content);
        var json = await response.Content.ReadAsStringAsync();
        if (response.IsSuccessStatusCode)
        {
            return (JsonConvert.DeserializeObject<InvoiceResponseDto>(json), null);
        }
        return (null, ExtractError(json) ?? "Check-out thất bại.");
    }

    public async Task<(RoomDto? Data, string? Error)> UpdateRoomStatusAsync(int roomId, RoomStatus status)
    {
        AttachToken();
        var payload = new UpdateRoomStatusDto { Status = status };
        var content = new StringContent(JsonConvert.SerializeObject(payload), Encoding.UTF8, "application/json");
        var response = await _httpClient.PatchAsync($"api/frontdesk/rooms/{roomId}/status", content);
        var json = await response.Content.ReadAsStringAsync();
        if (response.IsSuccessStatusCode)
        {
            return (JsonConvert.DeserializeObject<RoomDto>(json), null);
        }
        return (null, ExtractError(json) ?? "Cập nhật trạng thái thất bại.");
    }

    public async Task<List<ServiceDto>> GetServicesAsync()
    {
        AttachToken();
        var response = await _httpClient.GetAsync("api/frontdesk/services");
        if (!response.IsSuccessStatusCode) return new List<ServiceDto>();
        var json = await response.Content.ReadAsStringAsync();
        return JsonConvert.DeserializeObject<List<ServiceDto>>(json) ?? new List<ServiceDto>();
    }

    private static string? ExtractError(string json)
    {
        try
        {
            var obj = JObject.Parse(json);
            return obj["message"]?.ToString();
        }
        catch
        {
            return null;
        }
    }
    public async Task<List<BookingServiceItemDto>> GetBookingServicesAsync(int bookingId)
    {
        var response = await _httpClient.GetAsync($"api/frontdesk/bookings/{bookingId}/services");

        if (!response.IsSuccessStatusCode)
        {
            var err = await response.Content.ReadAsStringAsync();
            MessageBox.Show($"Lỗi tải dịch vụ (HTTP {(int)response.StatusCode}): {err}");
            return new List<BookingServiceItemDto>();
        }

        return await response.Content.ReadFromJsonAsync<List<BookingServiceItemDto>>()
               ?? new List<BookingServiceItemDto>();
    }
}
