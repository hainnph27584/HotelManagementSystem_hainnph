using HotelSystem.Shared.DTOs.Admin;
using HotelSystem.Shared.DTOs.Common;
using HotelSystem.Shared.DTOs.FrontDesk;
using HotelSystem.Shared.DTOs.Rooms;
using HotelSystem.Shared.Enums;

namespace HotelSystem.API.Services;

public interface IAdminService
{
    Task<AdminDashboardDto> GetDashboardAsync();

    // RoomTypes
    Task<PagedResult<RoomTypeDetailDto>> GetPagedRoomTypesAsync(string? keyword = null, int pageIndex = 1, int pageSize = 10);
    Task<int> CreateRoomTypeAsync(UpsertRoomTypeDto dto);
    Task UpdateRoomTypeAsync(int id, UpsertRoomTypeDto dto);
    Task DeleteRoomTypeAsync(int id);

    // Rooms
    Task<PagedResult<RoomDto>> GetPagedRoomsAsync(string? keyword = null, int? floor = null, int? roomTypeId = null, RoomStatus? status = null, int pageIndex = 1, int pageSize = 10);
    Task<int> CreateRoomAsync(UpsertRoomDto dto);
    Task UpdateRoomAsync(int id, UpsertRoomDto dto);
    Task DeleteRoomAsync(int id);

    // Services
    Task<PagedResult<ServiceDto>> GetPagedServicesAsync(string? keyword = null, int pageIndex = 1, int pageSize = 10);
    Task<int> CreateServiceAsync(UpsertServiceDto dto);
    Task UpdateServiceAsync(int id, UpsertServiceDto dto);
    Task DeleteServiceAsync(int id);

    // Promotions
    Task<PagedResult<PromotionDto>> GetPromotionsAsync(string? keyword = null, int pageIndex = 1, int pageSize = 10);
    Task<int> CreatePromotionAsync(CreatePromotionDto dto);
    Task DeletePromotionAsync(int id);
}
