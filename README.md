# Hệ thống Quản lý & Đặt phòng Khách sạn (Hotel Booking & Front Desk System)

Hệ thống quản lý khách sạn toàn diện được xây dựng trên nền tảng **.NET 10.0** theo kiến trúc **Centralized Backend API (1 Trung tâm dữ liệu — 3 Giao diện chuyên biệt)** kết hợp **SQL Server** và **Entity Framework Core**.

---

## 1. Kiến trúc Solution (4 Projects)

```text
HotelManagementSystem.slnx
├── HotelSystem.Shared       # Class Library: DTOs, Enums dùng chung giữa API, Web và WinForms
├── HotelSystem.API          # ASP.NET Core Web API: Business Logic, EF Core, JWT Auth, BackgroundService
├── HotelSystem.Web          # ASP.NET Core MVC + Bootstrap 5 + Chart.js: Cổng Khách hàng & Khu vực /Admin
└── HotelSystem.FrontDesk    # C# WinForms (.NET 10): Ứng dụng Quầy Lễ tân kết nối API
```

---

## 2. Cơ sở dữ liệu (10 Bảng SQL Server)

1. `Users`: Tài khoản Khách hàng (`Customer`), Lễ tân (`Receptionist`), Quản trị (`Admin`).
2. `RoomTypes`: Hạng phòng (Standard Single, Deluxe Double, Executive Suite, VIP Family Suite).
3. `Rooms`: Phòng vật lý cụ thể (`P101`–`P305`) với trạng thái (`Available`, `Occupied`, `Cleaning`, `Maintenance`).
4. `Promotions`: Mã khuyến mãi theo %, giới hạn lượt dùng và thời gian hiệu lực.
5. `Bookings`: Đơn đặt phòng (hỗ trợ cả kênh `Web` và `WalkIn`).
6. `BookingDetails`: Chi tiết phòng được gán và chốt giá `PricePerNight` tại thời điểm đặt.
7. `Services`: Danh mục dịch vụ khách sạn (Nước suối, Giặt ủi, Thuê xe máy, Ăn sáng...).
8. `BookingServices`: Dịch vụ phát sinh theo từng phòng trong quá trình lưu trú.
9. `Invoices`: Hóa đơn thanh toán khi Check-out (`Cash`, `BankTransfer`, `VNPay`, `Card`).
10. `Reviews`: Đánh giá 1–5 sao của khách hàng sau khi hoàn tất lưu trú (`Completed`).

---

## 3. Tính năng kỹ thuật nổi bật

- **JWT Bearer Authentication & RBAC**: Phân quyền chặt chẽ theo vai trò (`Customer`, `Receptionist`, `Admin`), mật khẩu mã hóa bằng **BCrypt**.
- **Overlap Check chống trùng lịch**: Tìm phòng trống theo khoảng ngày `[CheckInDate, CheckOutDate)` loại trừ phòng `Maintenance` và các đơn `Confirmed`, `CheckedIn`, `Pending` còn hạn giữ chỗ.
- **Transaction `IsolationLevel.Serializable`**: Ngăn chặn **Race Condition / Double Booking** khi nhiều khách đặt cùng 1 phòng tại cùng thời điểm.
- **BackgroundService (`BookingExpirationWorker`)**: Tự động quét mỗi 1 phút để hủy các đơn `Pending` quá 15 phút chưa thanh toán cọc và hoàn lại lượt dùng mã khuyến mãi.
- **Thanh toán cọc VietQR**: Tự động sinh mã QR chuyển khoản theo số tiền cọc 30% và mã đơn `BookingCode`, kèm đồng hồ đếm ngược 15 phút.
- **WinForms Front Desk**: Sơ đồ phòng trực quan đổi màu theo trạng thái, Check-in đặt trước & Walk-in, thêm dịch vụ phòng, Check-out xuất hóa đơn HTML in trực tiếp.
- **Admin Dashboard**: Thống kê KPI và biểu đồ trực quan với **Chart.js** + CRUD Hạng phòng, Phòng, Dịch vụ, Khuyến mãi.

---

## 4. Hướng dẫn cài đặt & Chạy dự án

1. **Cấu hình Database**: Kiểm tra chuỗi kết nối `DefaultConnection` trong `HotelSystem.API/appsettings.json`.
2. **Cập nhật Database**:
   ```bash
   dotnet ef database update --project HotelSystem.API
   ```
3. **Chạy hệ thống**:
   - Chạy `HotelSystem.API` (mặc định `https://localhost:7212`) — `DbSeeder` sẽ tự động nạp dữ liệu mẫu.
   - Chạy `HotelSystem.Web` để truy cập giao diện Khách hàng & Admin.
   - Chạy `HotelSystem.FrontDesk` để mở ứng dụng Quầy Lễ tân.

---

## 5. Tài khoản mẫu (Mật khẩu chung: `123456`)

| Vai trò | Email | Mật khẩu |
| :--- | :--- | :--- |
| **Admin** | `admin@hotel.com` | `123456` |
| **Receptionist (Lễ tân)** | `letan@hotel.com` | `123456` |
| **Customer (Khách hàng)** | `khach@hotel.com` | `123456` |
