using HotelSystem.Shared.DTOs.Bookings;
using HotelSystem.Shared.DTOs.FrontDesk;
using HotelSystem.Shared.DTOs.Rooms;
using HotelSystem.Shared.Enums;

namespace HotelSystem.API.Services;

public interface IFrontDeskService
{
    Task<BookingResponseDto> CheckInAsync(CheckInRequestDto request);
    Task AddServiceToBookingAsync(AddBookingServiceRequestDto request);
    Task<InvoiceResponseDto> CheckOutAsync(CheckOutRequestDto request, int issuedByUserId);
    Task<RoomDto> UpdateRoomStatusAsync(int roomId, RoomStatus status);
    Task<List<BookingResponseDto>> GetActiveBookingsAsync(string? keyword = null);
    Task<List<ServiceDto>> GetActiveServicesAsync();
    Task<List<BookingServiceItemDto>> GetBookingServicesAsync(int bookingId);
}
