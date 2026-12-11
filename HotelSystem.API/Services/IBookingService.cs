using HotelSystem.Shared.DTOs.Bookings;
using HotelSystem.Shared.DTOs.Common;
using HotelSystem.Shared.Enums;

namespace HotelSystem.API.Services;

public interface IBookingService
{
    Task<BookingResponseDto> CreateBookingAsync(CreateBookingRequestDto request, int? userId, bool isWalkIn);
    Task<PagedResult<BookingResponseDto>> GetMyBookingsAsync(int userId, string? keyword = null, BookingStatus? status = null, int pageIndex = 1, int pageSize = 10);
    Task<BookingResponseDto?> GetBookingByIdAsync(int bookingId, int? userId, string? role);
    Task<BookingResponseDto> ConfirmDepositAsync(int bookingId, int? userId, string? role);
    Task<BookingResponseDto> CancelBookingAsync(int bookingId, int? userId, string? role);
    Task AddReviewAsync(int bookingId, int userId, CreateReviewRequestDto request);
}
