using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using HotelSystem.Shared.DTOs.Admin;
using HotelSystem.Shared.DTOs.Auth;
using HotelSystem.Shared.DTOs.Bookings;
using HotelSystem.Shared.DTOs.Common;
using HotelSystem.Shared.DTOs.FrontDesk;
using HotelSystem.Shared.DTOs.Rooms;
using HotelSystem.Shared.Enums;

namespace HotelSystem.Tests;

public class HotelApiIntegrationTests : IClassFixture<CustomWebApplicationFactory>
{
    private readonly CustomWebApplicationFactory _factory;

    public HotelApiIntegrationTests(CustomWebApplicationFactory factory)
    {
        _factory = factory;
    }

    private async Task<string> LoginAsAsync(HttpClient client, string email, string password = "123456")
    {
        var res = await client.PostAsJsonAsync("/api/auth/login", new LoginRequestDto
        {
            Email = email,
            Password = password
        });
        res.EnsureSuccessStatusCode();
        var auth = await res.Content.ReadFromJsonAsync<AuthResponseDto>();
        return auth!.Token;
    }

    [Fact]
    public async Task Test1_LoginAndJwtRbac_CustomerForbiddenOnAdmin_AdminAllowed()
    {
        var client = _factory.CreateClient();

        var customerToken = await LoginAsAsync(client, "khach@hotel.com");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var customerRes = await client.GetAsync("/api/admin/dashboard");
        Assert.Equal(HttpStatusCode.Forbidden, customerRes.StatusCode);

        var adminToken = await LoginAsAsync(client, "admin@hotel.com");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);
        var adminRes = await client.GetAsync("/api/admin/dashboard");
        Assert.Equal(HttpStatusCode.OK, adminRes.StatusCode);
    }

    [Fact]
    public async Task Test2_SearchAvailableRooms_WithPaginationAndOverlapCheck()
    {
        var client = _factory.CreateClient();
        var checkIn = DateTime.Today.AddDays(30).ToString("O");
        var checkOut = DateTime.Today.AddDays(32).ToString("O");

        var res = await client.GetAsync($"/api/rooms/search?CheckInDate={Uri.EscapeDataString(checkIn)}&CheckOutDate={Uri.EscapeDataString(checkOut)}&Adults=1&PageIndex=1&PageSize=2");
        res.EnsureSuccessStatusCode();

        var paged = await res.Content.ReadFromJsonAsync<PagedResult<RoomTypeAvailabilityDto>>();
        Assert.NotNull(paged);
        Assert.Equal(2, paged!.Items.Count);
        Assert.True(paged.TotalCount >= 2);
        Assert.All(paged.Items, item => Assert.True(item.AvailableRoomCount > 0));
    }

    [Fact]
    public async Task Test3_WebBooking_WithPromotionCode_AndConfirmDeposit()
    {
        var client = _factory.CreateClient();
        var token = await LoginAsAsync(client, "khach@hotel.com");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var createRes = await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequestDto
        {
            CheckInDate = DateTime.Today.AddDays(40),
            CheckOutDate = DateTime.Today.AddDays(42),
            Adults = 1,
            Children = 0,
            PromotionCode = "WELCOME2026",
            Items = new List<BookingItemRequestDto> { new() { RoomTypeId = 1, Quantity = 1 } }
        });
        createRes.EnsureSuccessStatusCode();

        var booking = await createRes.Content.ReadFromJsonAsync<BookingResponseDto>();
        Assert.NotNull(booking);
        Assert.Equal("Pending", booking!.Status);
        Assert.True(booking.DiscountAmount > 0);
        Assert.True(booking.DepositAmount > 0);

        var confirmRes = await client.PostAsync($"/api/bookings/{booking.BookingId}/confirm-deposit", null);
        confirmRes.EnsureSuccessStatusCode();

        var confirmed = await confirmRes.Content.ReadFromJsonAsync<BookingResponseDto>();
        Assert.Equal("Confirmed", confirmed!.Status);
    }

    [Fact]
    public async Task Test4_FrontDesk_CheckIn_AddService_CheckOut_Flow()
    {
        var client = _factory.CreateClient();
        var customerToken = await LoginAsAsync(client, "khach@hotel.com");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);

        var createRes = await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequestDto
        {
            CheckInDate = DateTime.Today.AddDays(50),
            CheckOutDate = DateTime.Today.AddDays(52),
            Adults = 1,
            Items = new List<BookingItemRequestDto> { new() { RoomTypeId = 2, Quantity = 1 } }
        });
        var booking = await createRes.Content.ReadFromJsonAsync<BookingResponseDto>();
        await client.PostAsync($"/api/bookings/{booking!.BookingId}/confirm-deposit", null);

        var staffToken = await LoginAsAsync(client, "letan@hotel.com");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", staffToken);

        var checkInRes = await client.PostAsJsonAsync("/api/frontdesk/check-in", new CheckInRequestDto
        {
            BookingId = booking.BookingId,
            GuestFullName = "Nguyễn Văn Khách",
            GuestPhone = "0901000003",
            GuestIdentityCard = "079099001234"
        });
        checkInRes.EnsureSuccessStatusCode();
        var checkedIn = await checkInRes.Content.ReadFromJsonAsync<BookingResponseDto>();
        Assert.Equal("CheckedIn", checkedIn!.Status);

        var rooms = await client.GetFromJsonAsync<List<RoomDto>>("/api/rooms");
        var assignedRoom = rooms!.First(r => r.RoomNumber == checkedIn.Rooms[0].RoomNumber);
        Assert.Equal("Occupied", assignedRoom.CurrentStatus);

        var addSvcRes = await client.PostAsJsonAsync("/api/frontdesk/services", new AddBookingServiceRequestDto
        {
            BookingId = booking.BookingId,
            RoomId = assignedRoom.RoomId,
            ServiceId = 1,
            Quantity = 2
        });
        addSvcRes.EnsureSuccessStatusCode();

        var checkOutRes = await client.PostAsJsonAsync("/api/frontdesk/check-out", new CheckOutRequestDto
        {
            BookingId = booking.BookingId,
            ExtraFee = 50000m,
            PaymentMethod = PaymentMethod.Cash
        });
        checkOutRes.EnsureSuccessStatusCode();
        var invoice = await checkOutRes.Content.ReadFromJsonAsync<InvoiceResponseDto>();
        Assert.Equal("FullyPaid", invoice!.PaymentStatus);
        Assert.True(invoice.TotalServiceCharge > 0);

        var roomsAfter = await client.GetFromJsonAsync<List<RoomDto>>("/api/rooms");
        var roomAfter = roomsAfter!.First(r => r.RoomId == assignedRoom.RoomId);
        Assert.Equal("Cleaning", roomAfter.CurrentStatus);
    }

    [Fact]
    public async Task Test5_BlockWalkIn_WhenRoomIsCleaningOrMaintenance()
    {
        var client = _factory.CreateClient();
        var staffToken = await LoginAsAsync(client, "letan@hotel.com");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", staffToken);

        var rooms = await client.GetFromJsonAsync<List<RoomDto>>("/api/rooms");
        var targetRoom = rooms!.First(r => r.RoomNumber == "P102");

        await client.PatchAsJsonAsync($"/api/frontdesk/rooms/{targetRoom.RoomId}/status", new UpdateRoomStatusDto
        {
            Status = RoomStatus.Cleaning
        });

        var walkInRes = await client.PostAsJsonAsync("/api/frontdesk/check-in", new CheckInRequestDto
        {
            GuestFullName = "Khách Walk-in",
            GuestPhone = "0909999999",
            GuestIdentityCard = "079099009999",
            RoomIds = new List<int> { targetRoom.RoomId },
            CheckOutDate = DateTime.Now.AddDays(1)
        });
        Assert.Equal(HttpStatusCode.BadRequest, walkInRes.StatusCode);

        // Restore room to Available
        await client.PatchAsJsonAsync($"/api/frontdesk/rooms/{targetRoom.RoomId}/status", new UpdateRoomStatusDto
        {
            Status = RoomStatus.Available
        });
    }

    [Fact]
    public async Task Test6_Review_AllowedOnceWhenCompleted_BlockedSecondTime()
    {
        var client = _factory.CreateClient();
        var customerToken = await LoginAsAsync(client, "khach@hotel.com");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);

        var createRes = await client.PostAsJsonAsync("/api/bookings", new CreateBookingRequestDto
        {
            CheckInDate = DateTime.Today.AddDays(60),
            CheckOutDate = DateTime.Today.AddDays(61),
            Adults = 1,
            Items = new List<BookingItemRequestDto> { new() { RoomTypeId = 2, Quantity = 1 } }
        });
        var booking = await createRes.Content.ReadFromJsonAsync<BookingResponseDto>();
        await client.PostAsync($"/api/bookings/{booking!.BookingId}/confirm-deposit", null);

        var staffToken = await LoginAsAsync(client, "letan@hotel.com");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", staffToken);

        await client.PostAsJsonAsync("/api/frontdesk/check-in", new CheckInRequestDto
        {
            BookingId = booking.BookingId,
            GuestFullName = "Nguyễn Văn Khách",
            GuestPhone = "0901000003",
            GuestIdentityCard = "079099001234"
        });
        await client.PostAsJsonAsync("/api/frontdesk/check-out", new CheckOutRequestDto
        {
            BookingId = booking.BookingId,
            ExtraFee = 0,
            PaymentMethod = PaymentMethod.Cash
        });

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", customerToken);
        var review1 = await client.PostAsJsonAsync($"/api/bookings/{booking.BookingId}/review", new CreateReviewRequestDto
        {
            BookingId = booking.BookingId,
            Rating = 5,
            Comment = "Tuyệt vời!"
        });
        Assert.Equal(HttpStatusCode.OK, review1.StatusCode);

        var review2 = await client.PostAsJsonAsync($"/api/bookings/{booking.BookingId}/review", new CreateReviewRequestDto
        {
            BookingId = booking.BookingId,
            Rating = 4,
            Comment = "Đánh giá lại"
        });
        Assert.Equal(HttpStatusCode.BadRequest, review2.StatusCode);
    }

    [Fact]
    public async Task Test7_Admin_CreateRoom_And_GetDashboard()
    {
        var client = _factory.CreateClient();
        var adminToken = await LoginAsAsync(client, "admin@hotel.com");
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", adminToken);

        var createRoomRes = await client.PostAsJsonAsync("/api/admin/rooms", new UpsertRoomDto
        {
            RoomNumber = "P401",
            Floor = 4,
            RoomTypeId = 1,
            CurrentStatus = RoomStatus.Available
        });
        createRoomRes.EnsureSuccessStatusCode();

        var dashRes = await client.GetAsync("/api/admin/dashboard");
        dashRes.EnsureSuccessStatusCode();
        var dashboard = await dashRes.Content.ReadFromJsonAsync<AdminDashboardDto>();
        Assert.NotNull(dashboard);
        Assert.Equal(6, dashboard!.MonthlyRevenueChart.Count);
    }
}
