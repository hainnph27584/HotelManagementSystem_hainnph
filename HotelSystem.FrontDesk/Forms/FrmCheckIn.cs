using HotelSystem.FrontDesk.Services;
using HotelSystem.Shared.DTOs.Bookings;
using HotelSystem.Shared.DTOs.FrontDesk;
using HotelSystem.Shared.DTOs.Rooms;

namespace HotelSystem.FrontDesk.Forms;

public class FrmCheckIn : Form
{
    private readonly FrontDeskApiClient _apiClient = new();
    private readonly BookingResponseDto? _existingBooking;
    private readonly List<RoomDto>? _availableRooms;
    private readonly int? _preselectedRoomId;

    private TextBox _txtGuestName = null!;
    private TextBox _txtGuestPhone = null!;
    private TextBox _txtIdentityCard = null!;
    private DateTimePicker _dtpCheckOut = null!;
    private CheckedListBox _clbRooms = null!;
    private Button _btnConfirm = null!;

    // Mode 1: Check-in from Confirmed booking
    public FrmCheckIn(BookingResponseDto booking)
    {
        _existingBooking = booking;
        InitializeUI();
        _txtGuestName.Text = booking.CustomerName;
        _dtpCheckOut.Value = booking.CheckOutDate > DateTime.Now ? booking.CheckOutDate : DateTime.Now.AddDays(1);
        _dtpCheckOut.Enabled = false;
        _clbRooms.Enabled = false;
        foreach (var r in booking.Rooms)
        {
            _clbRooms.Items.Add($"{r.RoomNumber} - {r.TypeName}", true);
        }
    }

    // Mode 2: Walk-in Check-in
    public FrmCheckIn(List<RoomDto> availableRooms, int? preselectedRoomId = null)
    {
        _availableRooms = availableRooms;
        _preselectedRoomId = preselectedRoomId;
        InitializeUI();

        foreach (var room in availableRooms)
        {
            var isChecked = preselectedRoomId.HasValue && room.RoomId == preselectedRoomId.Value;
            _clbRooms.Items.Add(new RoomListItem(room), isChecked);
        }
    }

    private void InitializeUI()
    {
        Text = _existingBooking is not null
            ? $"Check-in Đơn {_existingBooking.BookingCode}"
            : "Check-in Khách Vãng Lai (Walk-in)";
        Size = new Size(460, 480);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Font = new Font("Segoe UI", 10F);

        var y = 20;
        Controls.Add(new Label { Text = "Họ tên khách:", Location = new Point(24, y), AutoSize = true });
        _txtGuestName = new TextBox { Location = new Point(24, y + 24), Width = 390 };
        Controls.Add(_txtGuestName);

        y += 62;
        Controls.Add(new Label { Text = "Số điện thoại:", Location = new Point(24, y), AutoSize = true });
        _txtGuestPhone = new TextBox { Location = new Point(24, y + 24), Width = 390 };
        Controls.Add(_txtGuestPhone);

        y += 62;
        Controls.Add(new Label { Text = "Số CCCD / Passport:", Location = new Point(24, y), AutoSize = true });
        _txtIdentityCard = new TextBox { Location = new Point(24, y + 24), Width = 390 };
        Controls.Add(_txtIdentityCard);

        y += 62;
        Controls.Add(new Label { Text = "Ngày trả phòng dự kiến:", Location = new Point(24, y), AutoSize = true });
        _dtpCheckOut = new DateTimePicker
        {
            Location = new Point(24, y + 24),
            Width = 390,
            Format = DateTimePickerFormat.Custom,
            CustomFormat = "dd/MM/yyyy HH:mm",
            Value = DateTime.Today.AddDays(1).AddHours(12)
        };
        Controls.Add(_dtpCheckOut);

        y += 62;
        Controls.Add(new Label { Text = "Chọn phòng nhận:", Location = new Point(24, y), AutoSize = true });
        _clbRooms = new CheckedListBox { Location = new Point(24, y + 24), Size = new Size(390, 95), CheckOnClick = true };
        Controls.Add(_clbRooms);

        _btnConfirm = new Button
        {
            Text = "XÁC NHẬN CHECK-IN",
            BackColor = Color.FromArgb(25, 135, 84),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            FlatAppearance = { BorderSize = 0 },
            Font = new Font("Segoe UI", 10.5F, FontStyle.Bold),
            Location = new Point(24, 385),
            Size = new Size(390, 42),
            Cursor = Cursors.Hand
        };
        _btnConfirm.Click += BtnConfirm_Click;
        Controls.Add(_btnConfirm);
    }

    private async void BtnConfirm_Click(object? sender, EventArgs e)
    {
        if (string.IsNullOrWhiteSpace(_txtGuestName.Text) ||
            string.IsNullOrWhiteSpace(_txtGuestPhone.Text) ||
            string.IsNullOrWhiteSpace(_txtIdentityCard.Text))
        {
            MessageBox.Show("Vui lòng nhập đầy đủ Họ tên, SĐT và CCCD.", "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var request = new CheckInRequestDto
        {
            BookingId = _existingBooking?.BookingId,
            GuestFullName = _txtGuestName.Text.Trim(),
            GuestPhone = _txtGuestPhone.Text.Trim(),
            GuestIdentityCard = _txtIdentityCard.Text.Trim()
        };

        if (_existingBooking is null)
        {
            var selectedIds = _clbRooms.CheckedItems
                .OfType<RoomListItem>()
                .Select(x => x.Room.RoomId)
                .ToList();

            if (selectedIds.Count == 0)
            {
                MessageBox.Show("Vui lòng chọn ít nhất 1 phòng.", "Thiếu thông tin", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            request.RoomIds = selectedIds;
            request.CheckOutDate = _dtpCheckOut.Value;
        }

        _btnConfirm.Enabled = false;
        try
        {
            var (data, error) = await _apiClient.CheckInAsync(request);
            if (data is null)
            {
                MessageBox.Show(error ?? "Check-in thất bại.", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            MessageBox.Show($"Check-in thành công cho đơn {data.BookingCode}!", "Thành công", MessageBoxButtons.OK, MessageBoxIcon.Information);
            DialogResult = DialogResult.OK;
            Close();
        }
        finally
        {
            _btnConfirm.Enabled = true;
        }
    }

    private sealed class RoomListItem
    {
        public RoomDto Room { get; }
        public RoomListItem(RoomDto room) => Room = room;
        public override string ToString() => $"{Room.RoomNumber} - {Room.TypeName} ({Room.BasePrice:N0}đ)";
    }
}
