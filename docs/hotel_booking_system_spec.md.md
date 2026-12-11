# TÀI LIỆU THIẾT KẾ \& ĐẶC TẢ HỆ THỐNG QUẢN LÝ ĐẶT PHÒNG KHÁCH SẠN (HOTEL BOOKING \& FRONT DESK SYSTEM)

## 1\. Tổng quan Kiến trúc Hệ thống (System Architecture)

Hệ thống được thiết kế theo mô hình **Centralized Backend API (1 Trung tâm dữ liệu - 3 Giao diện chuyên biệt)** trên nền tảng hệ sinh thái **.NET (C#)** và **Microsoft SQL Server**. Mô hình này giúp đồng bộ dữ liệu thời gian thực giữa kênh đặt phòng trực tuyến (Web) và quầy lễ tân tại khách sạn (WinForms), đồng thời tối ưu hóa thời gian phát triển.

### 1.1. Cấu trúc Solution (.NET 10)

Bạn nên tổ chức thành **1 Solution duy nhất** gồm 4 Projects để dễ dàng tái sử dụng code (đặc biệt là các lớp DTOs và hằng số):

```text
HotelManagementSystem.sln
├── HotelSystem.Shared       (Class Library: Chứa DTOs, Enums, Constants dùng chung)
├── HotelSystem.API          (ASP.NET Core Web API: Xử lý toàn bộ nghiệp vụ, JWT Auth, EF Core)
├── HotelSystem.Web          (ASP.NET Core MVC + Bootstrap 5: Giao diện Khách hàng \& Khu vực /Admin)
└── HotelSystem.FrontDesk    (C# WinForms + ReaLTaiizor: App Quầy lễ tân gọi API từ HotelSystem.API)
```

### 1.2. Công nghệ sử dụng (Tech Stack)

* **Database:** Microsoft SQL Server (2019/2022).
* **Backend Core:** ASP.NET Core Web API (.NET 10), Entity Framework Core (Code-First hoặc Database-First), JWT Bearer Authentication.
* **Web Portal (Khách hàng \& Quản trị từ xa):** ASP.NET Core MVC (Razor Views) + Bootstrap 5 + jQuery/Ajax (Sử dụng Cookie Authentication kết hợp gọi API hoặc chia sẻ tầng Service).
* **Desktop App (Quầy lễ tân):** C# WinForms (.NET 10) + Thư viện giao diện **ReaLTaiizor** (hoặc Guna.UI2) + `HttpClient` / `RestSharp`.

\---

## 2\. Phân tích Cơ sở dữ liệu (SQL Server ERD)

Để tránh lỗi thiết kế phổ biến là gộp chung "Loại phòng" và "Số phòng cụ thể", hệ thống tách bạch rõ 2 thực thể này nhằm xử lý chính xác bài toán tìm phòng trống theo khoảng ngày và xếp phòng khi khách Check-in.

### 2.1. Danh sách các Thực thể \& Quan hệ bảng

#### 1\. `Users` (Người dùng hệ thống)

Lưu trữ thông tin đăng nhập và phân quyền cho cả 3 đối tượng: Khách hàng (`Customer`), Lễ tân (`Receptionist`), và Quản lý (`Admin`).

* `UserId` (INT, PK, Identity)
* `FullName` (NVARCHAR(100), Not Null)
* `Email` (VARCHAR(100), Unique, Not Null)
* `PasswordHash` (VARCHAR(255), Not Null)
* `PhoneNumber` (VARCHAR(15), Not Null)
* `IdentityCard` (VARCHAR(20), Null) — *Số CCCD/Passport (bắt buộc bổ sung khi Check-in)*
* `Role` (VARCHAR(20), Not Null) — *Giá trị: `Customer`, `Receptionist`, `Admin`*
* `IsActive` (BIT, Default 1)
* `CreatedAt` (DATETIME, Default `GETDATE()`)

#### 2\. `RoomTypes` (Hạng phòng / Loại phòng)

Đại diện cho sản phẩm hiển thị trên Web để khách đặt (VD: *Standard Single, Deluxe Double, VIP Suite*).

* `RoomTypeId` (INT, PK, Identity)
* `TypeName` (NVARCHAR(100), Not Null)
* `Description` (NVARCHAR(MAX))
* `BasePrice` (DECIMAL(18,2), Not Null) — *Giá niêm yết mỗi đêm*
* `MaxAdults` (INT, Not Null) — *Số người lớn tối đa*
* `MaxChildren` (INT, Not Null) — *Số trẻ em tối đa*
* `AreaSqm` (FLOAT) — *Diện tích phòng ($m^2$)*
* `Amenities` (NVARCHAR(500)) — *Chuỗi JSON hoặc phân cách dấu phẩy: Wifi, Bồn tắm, Ban công...*
* `ImageUrl` (VARCHAR(500))

#### 3\. `Rooms` (Phòng vật lý cụ thể)

Đại diện cho từng phòng thực tế tại khách sạn (VD: *P101, P102, P201*) để lễ tân quản lý trên WinForms.

* `RoomId` (INT, PK, Identity)
* `RoomNumber` (VARCHAR(10), Unique, Not Null) — *Số phòng*
* `Floor` (INT, Not Null) — *Tầng*
* `RoomTypeId` (INT, FK $\\rightarrow$ `RoomTypes.RoomTypeId`)
* `CurrentStatus` (VARCHAR(20), Not Null) — *Trạng thái vật lý hiện tại: `Available` (Trống sạch), `Occupied` (Đang có khách), `Cleaning` (Đang dọn dẹp), `Maintenance` (Bảo trì)*

#### 4\. `Promotions` (Mã khuyến mãi)

* `PromotionId` (INT, PK, Identity)
* `Code` (VARCHAR(20), Unique, Not Null)
* `DiscountPercent` (INT) — *Giảm theo % (VD: 15%)*
* `MaxDiscountAmount` (DECIMAL(18,2)) — *Giảm tối đa bao nhiêu tiền*
* `MinOrderValue` (DECIMAL(18,2)) — *Giá trị đơn tối thiểu để áp dụng*
* `StartDate` (DATETIME, Not Null)
* `EndDate` (DATETIME, Not Null)
* `UsageLimit` (INT, Not Null)
* `UsedCount` (INT, Default 0)

#### 5\. `Bookings` (Đơn đặt phòng)

Lưu thông tin tổng quát của một lần đặt phòng (có thể đặt trên Web hoặc khách vãng lai đặt tại quầy WinForms).

* `BookingId` (INT, PK, Identity)
* `BookingCode` (VARCHAR(20), Unique, Not Null) — *Mã tra cứu (VD: `BK2026121101`)*
* `CustomerId` (INT, FK $\\rightarrow$ `Users.UserId`, Nullable) — *Cho phép Null nếu khách vãng lai đặt nhanh tại quầy*
* `GuestName` (NVARCHAR(100), Not Null) — *Tên người nhận phòng thực tế*
* `GuestPhone` (VARCHAR(15), Not Null)
* `GuestIdentityCard` (VARCHAR(20), Null) — *Lễ tân nhập khi Check-in*
* `CheckInDate` (DATETIME, Not Null) — *Ngày giờ dự kiến nhận phòng (VD: 14:00)*
* `CheckOutDate` (DATETIME, Not Null) — *Ngày giờ dự kiến trả phòng (VD: 12:00)*
* `ActualCheckIn` (DATETIME, Null) — *Thời điểm thực tế lễ tân bấm Check-in*
* `ActualCheckOut` (DATETIME, Null) — *Thời điểm thực tế lễ tân bấm Check-out*
* `PromotionId` (INT, FK $\\rightarrow$ `Promotions.PromotionId`, Nullable)
* `TotalRoomAmount` (DECIMAL(18,2), Not Null) — *Tiền phòng sau giảm giá*
* `DepositAmount` (DECIMAL(18,2), Default 0) — *Tiền khách đã cọc online*
* `Status` (VARCHAR(20), Not Null) — *`Pending` (Chờ thanh toán/Giữ chỗ), `Confirmed` (Đã xác nhận), `CheckedIn` (Đang lưu trú), `Completed` (Đã hoàn tất), `Cancelled` (Đã hủy)*
* `LockedUntil` (DATETIME, Null) — *Thời hạn giữ phòng tạm thời (15 phút) khi khách đang thanh toán*
* `BookingSource` (VARCHAR(20), Not Null) — *`Web` hoặc `WalkIn` (Tại quầy)*
* `CreatedAt` (DATETIME, Default `GETDATE()`)

#### 6\. `BookingDetails` (Chi tiết phòng trong đơn)

Một đơn đặt phòng có thể đặt nhiều phòng cùng lúc.

* `BookingDetailId` (INT, PK, Identity)
* `BookingId` (INT, FK $\\rightarrow$ `Bookings.BookingId`)
* `RoomTypeId` (INT, FK $\\rightarrow$ `RoomTypes.RoomTypeId`) — *Khách đặt theo hạng phòng trên Web*
* `RoomId` (INT, FK $\\rightarrow$ `Rooms.RoomId`, Nullable) — *Lễ tân gán số phòng cụ thể (`P101`) khi Check-in (hoặc hệ thống tự gán)*
* `PricePerNight` (DECIMAL(18,2), Not Null) — *Chốt giá tại thời điểm đặt (tránh việc Admin sửa giá sau này làm sai lệch đơn cũ)*

#### 7\. `Services` (Danh mục dịch vụ khách sạn)

* `ServiceId` (INT, PK, Identity)
* `ServiceName` (NVARCHAR(100), Not Null) — *VD: Nước suối, Giặt ủi, Thuê xe máy, Phụ thu trả phòng muộn*
* `UnitPrice` (DECIMAL(18,2), Not Null)
* `Unit` (NVARCHAR(20)) — *Lon, Kg, Ngày, Giờ*
* `IsActive` (BIT, Default 1)

#### 8\. `BookingServices` (Dịch vụ phát sinh trong quá trình ở)

Lễ tân thao tác thêm trực tiếp trên app WinForms.

* `BookingServiceId` (INT, PK, Identity)
* `BookingId` (INT, FK $\\rightarrow$ `Bookings.BookingId`)
* `RoomId` (INT, FK $\\rightarrow$ `Rooms.RoomId`) — *Ghi nhận phòng nào gọi dịch vụ*
* `ServiceId` (INT, FK $\\rightarrow$ `Services.ServiceId`)
* `Quantity` (INT, Not Null)
* `PriceAtTime` (DECIMAL(18,2), Not Null)
* `CreatedAt` (DATETIME, Default `GETDATE()`)

#### 9\. `Invoices` (Hóa đơn \& Thanh toán)

* `InvoiceId` (INT, PK, Identity)
* `BookingId` (INT, FK $\\rightarrow$ `Bookings.BookingId`, Unique)
* `TotalRoomCharge` (DECIMAL(18,2), Not Null)
* `TotalServiceCharge` (DECIMAL(18,2), Default 0)
* `ExtraFee` (DECIMAL(18,2), Default 0) — *Phụ thu hư hỏng đồ đạc / check-out muộn*
* `DiscountAmount` (DECIMAL(18,2), Default 0)
* `DepositPaid` (DECIMAL(18,2), Default 0) — *Trừ đi số tiền đã cọc trên Web*
* `FinalAmountDue` (DECIMAL(18,2), Not Null) — *Số tiền thực tế khách phải thanh toán thêm tại quầy*
* `PaymentMethod` (VARCHAR(20)) — *`Cash`, `BankTransfer`, `VNPay`, `Card`*
* `PaymentStatus` (VARCHAR(20)) — *`Unpaid`, `DepositPaid`, `FullyPaid`*
* `IssuedBy` (INT, FK $\\rightarrow$ `Users.UserId`) — *Nhân viên lễ tân xuất hóa đơn*
* `IssuedAt` (DATETIME, Default `GETDATE()`)

#### 10\. `Reviews` (Đánh giá của khách hàng)

* `ReviewId` (INT, PK, Identity)
* `BookingId` (INT, FK $\\rightarrow$ `Bookings.BookingId`, Unique) — *Mỗi đơn hoàn thành chỉ được đánh giá 1 lần*
* `CustomerId` (INT, FK $\\rightarrow$ `Users.UserId`)
* `Rating` (INT, Check 1 to 5)
* `Comment` (NVARCHAR(1000))
* `CreatedAt` (DATETIME, Default `GETDATE()`)

\---

## 3\. Phân vai Chức năng \& Luồng Xử lý Nghiệp vụ (Business Flows)

### 3.1. Phân quyền theo nền tảng (Role-Based Access)

* **Web Khách hàng (`Customer` / Khách vãng lai):** Tìm kiếm phòng trống, xem chi tiết \& đánh giá, áp mã khuyến mãi, đặt phòng, thanh toán cọc trực tuyến (VNPay Sandbox / VietQR), quản lý lịch sử đơn (hủy đơn), viết đánh giá sau khi ở.
* **Web Admin (`Admin`):** CRUD Hạng phòng, Phòng vật lý, Dịch vụ, Mã khuyến mãi; quản lý tài khoản nhân viên lễ tân; xem Dashboard thống kê doanh thu (theo ngày/tháng), tỷ lệ lấp đầy phòng (Occupancy Rate) và danh sách đánh giá.
* **App WinForms Lễ tân (`Receptionist`):**

  * **Sơ đồ phòng trực quan (Room Map):** Hiển thị toàn bộ phòng phân màu theo trạng thái (`Trống`, `Sắp nhận phòng hôm nay`, `Đang có khách`, `Đang dọn dẹp`, `Bảo trì`).
  * **Check-in (Nhận phòng):** Tìm đơn đặt qua Mã đặt phòng / SĐT $\\rightarrow$ Kiểm tra CCCD $\\rightarrow$ Chọn số phòng cụ thể (nếu chưa gán) $\\rightarrow$ Chuyển trạng thái đơn sang `CheckedIn` và phòng sang `Occupied`.
  * **Đặt phòng tại quầy (Walk-in):** Tạo nhanh đơn cho khách đến trực tiếp không đặt qua Web.
  * **Quản lý dịch vụ tại phòng:** Thêm nước uống, giặt ủi vào phòng đang ở.
  * **Check-out \& Xuất hóa đơn:** Tính tổng tiền (Tiền phòng + Dịch vụ + Phụ thu - Tiền cọc) $\\rightarrow$ Xác nhận thu tiền $\\rightarrow$ Chuyển trạng thái đơn sang `Completed`, phòng sang `Cleaning` $\\rightarrow$ Xuất hóa đơn PDF/In nhiệt.

### 3.2. Thuật toán Tìm phòng trống (Core Logic)

Đây là truy vấn quan trọng nhất của hệ thống. Một hạng phòng (`RoomTypeId`) còn trống bao nhiêu phòng trong khoảng từ `ReqCheckIn` đến `ReqCheckOut` được tính bằng công thức:

$$\\text{Phòng trống} = (\\text{Tổng số phòng hoạt động của hạng đó}) - (\\text{Số phòng đã được giữ/đặt bị trùng lịch})$$

**Điều kiện phát hiện trùng lịch (Overlap Condition):**
Một đơn đặt phòng cũ (`Existing`) bị coi là trùng lịch với yêu cầu mới (`Req`) khi và chỉ khi:

```sql
Existing.CheckInDate < @ReqCheckOut 
AND Existing.CheckOutDate > @ReqCheckIn
AND (
    Existing.Status IN ('Confirmed', 'CheckedIn') 
    OR (Existing.Status = 'Pending' AND Existing.LockedUntil > GETDATE())
)
```

*(Lưu ý: Không tính các phòng đang có trạng thái `Maintenance` trong bảng `Rooms` vào tổng số phòng khả dụng).*

### 3.3. Luồng Đặt phòng \& Thanh toán trên Web

1. Khách chọn ngày Check-in, Check-out, số lượng phòng và bấm **"Đặt phòng"**.
2. Backend mở một **Database Transaction** (với mức cô lập `Serializable` hoặc dùng khóa `UPDLOCK`):

   * Kiểm tra lại lần cuối xem còn đủ phòng trống không.
   * Nếu đủ: Tạo bản ghi `Bookings` với `Status = 'Pending'`, `LockedUntil = DATEADD(MINUTE, 15, GETDATE())`.
   * Nếu áp dụng `PromotionCode`: Tăng `UsedCount` lên 1.
3. Chuyển hướng khách sang cổng thanh toán giả lập (VNPay Sandbox hoặc trang hiển thị mã VietQR kèm nút *"Xác nhận đã chuyển khoản"* để demo).
4. **Khi thanh toán thành công (Callback/Webhook):**

   * Cập nhật `Bookings.Status = 'Confirmed'`, `LockedUntil = NULL`, ghi nhận `DepositAmount`.
5. **Nếu quá 15 phút không thanh toán:**

   * Một Background Service (`IHostedService` trong ASP.NET Core) chạy định kỳ mỗi 1 phút sẽ quét các đơn `Pending` có `LockedUntil < GETDATE()`, tự động chuyển sang `Cancelled` và hoàn lại `UsedCount` cho mã giảm giá.

### 3.4. Luồng Tính tiền \& Hủy phòng

* **Công thức tính tiền phòng:**
$$\\text{Số đêm} = \\max(1, \\lceil \\text{CheckOutDate} - \\text{CheckInDate} \\rceil)$$
$$\\text{Tổng tiền phòng} = \\sum (\\text{PricePerNight} \\times \\text{Số đêm}) - \\text{DiscountAmount}$$
* **Chính sách hủy phòng trên Web:**

  * Hủy trước giờ Check-in $\\ge 48$ tiếng: Cho phép hủy tự động, đánh dấu hoàn cọc 100%.
  * Hủy trước giờ Check-in $< 48$ tiếng: Cho phép hủy nhưng mất tiền cọc.
  * Đơn đã ở trạng thái `CheckedIn` hoặc `Completed`: Khóa nút hủy trên Web.

\---

## 4\. Các Trường hợp Ngoại lệ (Edge Cases) Cần Xử lý Trước

Để dự án không bị lỗi logic khi bảo vệ đồ án hoặc phỏng vấn kỹ thuật, bạn cần xử lý triệt để 6 tình huống sau:

1. **Tranh chấp đặt phòng đồng thời (Race Condition / Double Booking):**

   * *Tình huống:* Chỉ còn 1 phòng VIP duy nhất. Khách A và Khách B cùng bấm nút "Đặt phòng" vào đúng cùng 1 giây.
   * *Giải pháp:* Bọc hàm tạo Booking trong `TransactionScope` hoặc khóa dòng dữ liệu trong SQL Server (`WITH (UPDLOCK, HOLDLOCK)`). Người đến sau mili-giây sẽ nhận thông báo *"Rất tiếc, phòng vừa được khách hàng khác giữ chỗ"* thay vì tạo ra 2 đơn cho 1 phòng.
2. **Lễ tân gán nhầm phòng đã có lịch đặt trước:**

   * *Tình huống:* Khách vãng lai (Walk-in) đến quầy thuê phòng 3 ngày, lễ tân nhìn sơ đồ thấy phòng `P202` hiện tại đang trống nên xếp vào, nhưng thực tế ngày mai đã có khách đặt trước phòng `P202` trên Web (khiến khách sạn bị thiếu phòng vào ngày mai).
   * *Giải pháp:* Khi lễ tân tạo đơn Walk-in trên WinForms, hệ thống **bắt buộc** gọi chung API kiểm tra phòng trống theo khoảng ngày với Web, không chỉ nhìn vào `CurrentStatus == Available` của thời điểm hiện tại.
3. **Khách Check-in sớm hoặc Check-out muộn:**

   * *Tình huống:* Quy định trả phòng là 12:00 trưa, nhưng 15:00 khách mới xuống quầy trả phòng.
   * *Giải pháp:* Trên WinForms màn hình Check-out, nếu `DateTime.Now > Booking.CheckOutDate`, hệ thống tự động gợi ý tính thêm phí phụ thu (VD: 30% giá phòng nếu muộn dưới 3 tiếng, 50% nếu muộn từ 3–6 tiếng) và cho phép lễ tân xác nhận cộng vào `ExtraFee` của hóa đơn.
4. **Dọn phòng chưa xong khi khách mới tới nhận phòng:**

   * *Tình huống:* Khách cũ vừa Check-out lúc 12:00, phòng chuyển sang trạng thái `Cleaning`. Khách mới đặt phòng đó tới lúc 13:30.
   * *Giải pháp:* Trên WinForms, lễ tân không thể bấm Check-in vào phòng đang có trạng thái `Cleaning` (hệ thống cảnh báo *"Phòng đang dọn dẹp"*). Lễ tân phải bấm nút *"Xác nhận đã dọn xong"* chuyển phòng về `Available` trước khi giao chìa khóa.
5. **Thay đổi giá phòng trong tương lai không làm hỏng đơn cũ:**

   * *Tình huống:* Khách đặt phòng từ tháng trước với giá 500.000đ/đêm. Hôm nay Admin tăng giá hạng phòng đó lên 700.000đ/đêm.
   * *Giải pháp:* Luôn lưu cột `PricePerNight` cố định vào bảng `BookingDetails` ngay tại thời điểm tạo đơn. Mọi tính toán hóa đơn về sau đều lấy từ `BookingDetails.PricePerNight`, tuyệt đối không join lại bảng `RoomTypes.BasePrice` để tính tiền đơn cũ.
6. **Xử lý ngày tháng không hợp lệ (Validation):**

   * *Tình huống:* Người dùng cố tình sửa URL hoặc gọi API truyền `CheckInDate` ở quá khứ, hoặc `CheckOutDate <= CheckInDate`.
   * *Giải pháp:* Kiểm tra ràng buộc cả ở giao diện (Client-side) lẫn trong API Controller (Server-side) bằng FluentValidation hoặc Data Annotations trước khi thực hiện truy vấn Database.

\---

## 5\. Lộ trình Triển khai Đề xuất (6 Tuần)

|Giai đoạn|Thời gian|Nội dung công việc chính|Kết quả đạt được|
|-|-|-|-|
|**Giai đoạn 1**|Tuần 1|Khởi tạo Solution 4 Projects, thiết kế Database SQL Server, viết EF Core Models \& Seed dữ liệu mẫu (15 phòng, 4 hạng phòng, các tài khoản mẫu).|Chạy được Database hoàn chỉnh trên SQL Server.|
|**Giai đoạn 2**|Tuần 2|Xây dựng `HotelSystem.API`: Phân quyền JWT, API tìm phòng trống, API tạo Booking kèm cơ chế khóa giữ chỗ 15 phút và Background Service nhả phòng quá hạn.|Test thành công toàn bộ luồng API qua Swagger / Postman.|
|**Giai đoạn 3**|Tuần 3–4|Xây dựng `HotelSystem.Web`: Tích hợp template Bootstrap 5 cho trang Khách hàng (Tìm kiếm, Đặt phòng, Thanh toán giả lập VietQR/VNPay, Lịch sử \& Đánh giá).|Hoàn thiện 100% luồng đặt phòng trực tuyến.|
|**Giai đoạn 4**|Tuần 5|Xây dựng `HotelSystem.FrontDesk` (WinForms): Thiết kế sơ đồ phòng trực quan bằng `FlowLayoutPanel`, làm luồng Check-in, đặt tại quầy, thêm dịch vụ và Check-out xuất hóa đơn PDF.|Demo được cảnh đặt trên Web $\\rightarrow$ WinForms tự cập nhật.|
|**Giai đoạn 5**|Tuần 6|Hoàn thiện khu vực `/Admin` trên Web (CRUD phòng, khuyến mãi, biểu đồ doanh thu Chart.js), viết `README.md` chi tiết và quay video demo đưa vào CV.|Dự án hoàn chỉnh sẵn sàng ứng tuyển.|



