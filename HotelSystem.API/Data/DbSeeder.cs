using HotelSystem.API.Models.Entities;
using HotelSystem.Shared.Enums;
using Microsoft.EntityFrameworkCore;

namespace HotelSystem.API.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(HotelDbContext context)
    {
        if (!await context.Users.AnyAsync())
        {
            var passwordHash = BCrypt.Net.BCrypt.HashPassword("123456");

            var users = new List<User>
            {
                new()
                {
                    FullName = "Quản trị viên",
                    Email = "admin@hotel.com",
                    PasswordHash = passwordHash,
                    PhoneNumber = "0901000001",
                    Role = UserRole.Admin,
                    IsActive = true
                },
                new()
                {
                    FullName = "Lễ tân ca sáng",
                    Email = "letan@hotel.com",
                    PasswordHash = passwordHash,
                    PhoneNumber = "0901000002",
                    Role = UserRole.Receptionist,
                    IsActive = true
                },
                new()
                {
                    FullName = "Nguyễn Văn Khách",
                    Email = "khach@hotel.com",
                    PasswordHash = passwordHash,
                    PhoneNumber = "0901000003",
                    IdentityCard = "079099001234",
                    Role = UserRole.Customer,
                    IsActive = true
                }
            };

            context.Users.AddRange(users);
            await context.SaveChangesAsync();
        }

        if (!await context.RoomTypes.AnyAsync())
        {
            var roomTypes = new List<RoomType>
            {
                new()
                {
                    TypeName = "Standard Single",
                    Description = "Phòng tiêu chuẩn giường đơn, phù hợp cho khách công tác.",
                    BasePrice = 500000m,
                    MaxAdults = 1,
                    MaxChildren = 1,
                    AreaSqm = 22,
                    Amenities = "Wifi, Điều hòa, TV, Bàn làm việc"
                },
                new()
                {
                    TypeName = "Deluxe Double",
                    Description = "Phòng cao cấp giường đôi rộng rãi, có cửa sổ view thành phố.",
                    BasePrice = 850000m,
                    MaxAdults = 2,
                    MaxChildren = 1,
                    AreaSqm = 30,
                    Amenities = "Wifi, Điều hòa, Smart TV, Tủ lạnh mini, Bồn tắm"
                },
                new()
                {
                    TypeName = "Executive Suite",
                    Description = "Phòng hạng sang với khu vực tiếp khách riêng biệt và ban công.",
                    BasePrice = 1500000m,
                    MaxAdults = 2,
                    MaxChildren = 2,
                    AreaSqm = 45,
                    Amenities = "Wifi, Điều hòa, Smart TV, Bồn tắm, Ban công, Máy pha cà phê"
                },
                new()
                {
                    TypeName = "VIP Family Suite",
                    Description = "Phòng gia đình 2 giường lớn, không gian sang trọng và tiện nghi đầy đủ.",
                    BasePrice = 2200000m,
                    MaxAdults = 4,
                    MaxChildren = 2,
                    AreaSqm = 65,
                    Amenities = "Wifi, Điều hòa, Smart TV, Bồn tắm Jacuzzi, Ban công, Phòng khách"
                }
            };

            context.RoomTypes.AddRange(roomTypes);
            await context.SaveChangesAsync();
        }

        if (!await context.Rooms.AnyAsync())
        {
            var roomTypes = await context.RoomTypes.OrderBy(rt => rt.RoomTypeId).ToListAsync();
            var standardId = roomTypes[0].RoomTypeId;
            var deluxeId = roomTypes[1].RoomTypeId;
            var executiveId = roomTypes[2].RoomTypeId;
            var vipId = roomTypes[3].RoomTypeId;

            var rooms = new List<Room>
            {
                // Tầng 1: P101 - P105
                new() { RoomNumber = "P101", Floor = 1, RoomTypeId = standardId, CurrentStatus = RoomStatus.Available },
                new() { RoomNumber = "P102", Floor = 1, RoomTypeId = standardId, CurrentStatus = RoomStatus.Available },
                new() { RoomNumber = "P103", Floor = 1, RoomTypeId = standardId, CurrentStatus = RoomStatus.Available },
                new() { RoomNumber = "P104", Floor = 1, RoomTypeId = deluxeId, CurrentStatus = RoomStatus.Available },
                new() { RoomNumber = "P105", Floor = 1, RoomTypeId = deluxeId, CurrentStatus = RoomStatus.Available },

                // Tầng 2: P201 - P205
                new() { RoomNumber = "P201", Floor = 2, RoomTypeId = deluxeId, CurrentStatus = RoomStatus.Available },
                new() { RoomNumber = "P202", Floor = 2, RoomTypeId = deluxeId, CurrentStatus = RoomStatus.Available },
                new() { RoomNumber = "P203", Floor = 2, RoomTypeId = deluxeId, CurrentStatus = RoomStatus.Available },
                new() { RoomNumber = "P204", Floor = 2, RoomTypeId = executiveId, CurrentStatus = RoomStatus.Available },
                new() { RoomNumber = "P205", Floor = 2, RoomTypeId = executiveId, CurrentStatus = RoomStatus.Available },

                // Tầng 3: P301 - P305
                new() { RoomNumber = "P301", Floor = 3, RoomTypeId = executiveId, CurrentStatus = RoomStatus.Available },
                new() { RoomNumber = "P302", Floor = 3, RoomTypeId = executiveId, CurrentStatus = RoomStatus.Available },
                new() { RoomNumber = "P303", Floor = 3, RoomTypeId = vipId, CurrentStatus = RoomStatus.Available },
                new() { RoomNumber = "P304", Floor = 3, RoomTypeId = vipId, CurrentStatus = RoomStatus.Available },
                new() { RoomNumber = "P305", Floor = 3, RoomTypeId = vipId, CurrentStatus = RoomStatus.Available }
            };

            context.Rooms.AddRange(rooms);
            await context.SaveChangesAsync();
        }

        if (!await context.Services.AnyAsync())
        {
            var services = new List<Service>
            {
                new() { ServiceName = "Nước suối", UnitPrice = 15000m, Unit = "Chai", IsActive = true },
                new() { ServiceName = "Giặt ủi", UnitPrice = 50000m, Unit = "Kg", IsActive = true },
                new() { ServiceName = "Thuê xe máy", UnitPrice = 150000m, Unit = "Ngày", IsActive = true },
                new() { ServiceName = "Ăn sáng Buffet", UnitPrice = 180000m, Unit = "Suất", IsActive = true },
                new() { ServiceName = "Phụ thu trả phòng muộn", UnitPrice = 200000m, Unit = "Giờ", IsActive = true }
            };

            context.Services.AddRange(services);
            await context.SaveChangesAsync();
        }

        if (!await context.Promotions.AnyAsync())
        {
            var promotion = new Promotion
            {
                Code = "WELCOME2026",
                DiscountPercent = 15,
                MaxDiscountAmount = 500000m,
                MinOrderValue = 500000m,
                StartDate = new DateTime(2026, 1, 1),
                EndDate = new DateTime(2026, 12, 31, 23, 59, 59),
                UsageLimit = 100,
                UsedCount = 0
            };

            context.Promotions.Add(promotion);
            await context.SaveChangesAsync();
        }
    }
}
