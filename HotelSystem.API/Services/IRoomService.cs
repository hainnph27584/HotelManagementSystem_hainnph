using HotelSystem.Shared.DTOs.Common;
using HotelSystem.Shared.DTOs.Rooms;

namespace HotelSystem.API.Services;

public interface IRoomService
{
    Task<PagedResult<RoomTypeAvailabilityDto>> SearchAvailableRoomTypesAsync(RoomSearchRequestDto request);
    Task<List<RoomTypeDetailDto>> GetAllRoomTypesAsync();
    Task<RoomTypeDetailDto?> GetRoomTypeByIdAsync(int id);
    Task<List<RoomDto>> GetAllRoomsAsync();
}
