using System.Media;
using HotelSystem.FrontDesk.Controls;
using HotelSystem.FrontDesk.Services;
using HotelSystem.Shared.DTOs.Bookings;
using HotelSystem.Shared.DTOs.Rooms;
using HotelSystem.Shared.Enums;
using Microsoft.AspNetCore.SignalR.Client;

namespace HotelSystem.FrontDesk.Forms;

public class FrmMain : Form
{
    private readonly FrontDeskApiClient _apiClient = new();
    private HubConnection? _hubConnection;
    private List<RoomDto> _allRooms = new();
    private List<BookingResponseDto> _activeBookings = new();

    private Panel _pnlSidebar = null!;
    private Label _lblUser = null!;
    private ComboBox _cboFloor = null!;
    private ComboBox _cboStatus = null!;
    private Button _btnRefresh = null!;
    private Button _btnWalkIn = null!;
    private Button _btnLogout = null!;
    private FlowLayoutPanel _flpRooms = null!;
    private Label _lblStatusCounts = null!;
    private DataGridView _dgvBookings = null!;
    private TextBox _txtSearchBooking = null!;
    private Button _btnCheckInBooking = null!;

    public FrmMain()
    {
        InitializeUI();
        Load += async (_, _) =>
        {
            await LoadDataAsync();
            await InitializeSignalRAsync();
        };
        FormClosing += async (_, _) =>
        {
            if (_hubConnection is not null)
            {
                await _hubConnection.DisposeAsync();
            }
        };
    }

    private async Task InitializeSignalRAsync()
    {
        try
        {
            _hubConnection = new HubConnectionBuilder()
                .WithUrl($"{UserSession.ApiBaseUrl}/hubs/hotel", options =>
                {
                    options.HttpMessageHandlerFactory = _ => new HttpClientHandler
                    {
                        ServerCertificateCustomValidationCallback = (_, _, _, _) => true
                    };
                })
                .WithAutomaticReconnect()
                .Build();

            _hubConnection.On<string>("DataChanged", _ =>
            {
                if (IsHandleCreated && !IsDisposed)
                {
                    BeginInvoke(async () =>
                    {
                        SystemSounds.Asterisk.Play();
                        await LoadDataAsync();
                    });
                }
            });

            await _hubConnection.StartAsync();
        }
        catch
        {
            // Ignore SignalR connection failures if API hub is unavailable
        }
    }

    private void InitializeUI()
    {
        DoubleBuffered = true;
        Text = "Grand Horizon - Sơ đồ phòng Quầy Lễ Tân";
        WindowState = FormWindowState.Maximized;
        StartPosition = FormStartPosition.CenterScreen;
        Font = new Font("Segoe UI", 10F);
        BackColor = Color.FromArgb(245, 247, 250);

        // Sidebar
        _pnlSidebar = new Panel
        {
            Dock = DockStyle.Left,
            Width = 260,
            BackColor = Color.FromArgb(33, 37, 41),
            Padding = new Padding(16)
        };

        var lblBrand = new Label
        {
            Text = "GRAND HORIZON\nFRONT DESK",
            ForeColor = Color.FromArgb(255, 193, 7),
            Font = new Font("Segoe UI", 14F, FontStyle.Bold),
            Location = new Point(16, 20),
            Size = new Size(228, 55)
        };

        _lblUser = new Label
        {
            Text = $"Lễ tân: {UserSession.FullName}\n({UserSession.Role})",
            ForeColor = Color.White,
            Font = new Font("Segoe UI", 9.5F),
            Location = new Point(16, 85),
            Size = new Size(228, 45)
        };

        var lblFloor = new Label { Text = "Lọc theo tầng:", ForeColor = Color.LightGray, Location = new Point(16, 150), AutoSize = true };
        _cboFloor = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(16, 175), Width = 228 };
        _cboFloor.Items.AddRange(new object[] { "Tất cả", "Tầng 1", "Tầng 2", "Tầng 3" });
        _cboFloor.SelectedIndex = 0;
        _cboFloor.SelectedIndexChanged += (_, _) => RenderRooms();

        var lblStatus = new Label { Text = "Lọc theo trạng thái:", ForeColor = Color.LightGray, Location = new Point(16, 220), AutoSize = true };
        _cboStatus = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(16, 245), Width = 228 };
        _cboStatus.Items.AddRange(new object[] { "Tất cả", "Available", "Occupied", "Cleaning", "Maintenance" });
        _cboStatus.SelectedIndex = 0;
        _cboStatus.SelectedIndexChanged += (_, _) => RenderRooms();

        _btnRefresh = CreateSidebarButton("Làm mới dữ liệu", Color.FromArgb(13, 110, 253), 310);
        _btnRefresh.Click += async (_, _) => await LoadDataAsync();

        _btnWalkIn = CreateSidebarButton("Khách vãng lai (Walk-in)", Color.FromArgb(25, 135, 84), 365);
        _btnWalkIn.Click += async (_, _) => await OpenWalkInCheckInAsync(null);

        _btnLogout = CreateSidebarButton("Đăng xuất", Color.FromArgb(220, 53, 69), 420);
        _btnLogout.Click += (_, _) =>
        {
            UserSession.Clear();
            Close();
        };

        _pnlSidebar.Controls.AddRange(new Control[]
        {
            lblBrand, _lblUser, lblFloor, _cboFloor, lblStatus, _cboStatus,
            _btnRefresh, _btnWalkIn, _btnLogout
        });

        // Bottom Panel: Active Bookings Grid
        var pnlBottom = new Panel
        {
            Dock = DockStyle.Bottom,
            Height = 230,
            BackColor = Color.White,
            Padding = new Padding(15)
        };

        var pnlBottomHeader = new Panel { Dock = DockStyle.Top, Height = 40 };
        pnlBottomHeader.Controls.Add(new Label
        {
            Text = "Đơn đặt phòng sắp đến (Confirmed) & Đang lưu trú (CheckedIn)",
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            Dock = DockStyle.Left,
            AutoSize = true
        });

        _txtSearchBooking = new TextBox
        {
            PlaceholderText = "Tìm mã đơn, tên khách, SĐT...",
            Width = 240,
            Location = new Point(520, 6)
        };
        _txtSearchBooking.KeyDown += async (_, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                _activeBookings = await _apiClient.GetActiveBookingsAsync(_txtSearchBooking.Text);
                RenderBookingsGrid();
            }
        };
        pnlBottomHeader.Controls.Add(_txtSearchBooking);

        var btnSearchBooking = new Button
        {
            Text = "Tìm",
            BackColor = Color.FromArgb(13, 110, 253),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            FlatAppearance = { BorderSize = 0 },
            Location = new Point(768, 5),
            Size = new Size(65, 30),
            Cursor = Cursors.Hand
        };
        btnSearchBooking.Click += async (_, _) =>
        {
            _activeBookings = await _apiClient.GetActiveBookingsAsync(_txtSearchBooking.Text);
            RenderBookingsGrid();
        };
        pnlBottomHeader.Controls.Add(btnSearchBooking);

        _btnCheckInBooking = new Button
        {
            Text = "Check-in đơn đặt trước",
            BackColor = Color.FromArgb(25, 135, 84),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            FlatAppearance = { BorderSize = 0 },
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            Dock = DockStyle.Right,
            Width = 200,
            Cursor = Cursors.Hand
        };
        _btnCheckInBooking.Click += BtnCheckInBooking_Click;
        pnlBottomHeader.Controls.Add(_btnCheckInBooking);

        _dgvBookings = new DataGridView
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            AllowUserToAddRows = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.White,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            EnableHeadersVisualStyles = false,
            RowHeadersVisible = false
        };
        _dgvBookings.ColumnHeadersDefaultCellStyle.BackColor = ColorTranslator.FromHtml("#1E293B");
        _dgvBookings.ColumnHeadersDefaultCellStyle.ForeColor = Color.White;
        _dgvBookings.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        _dgvBookings.ColumnHeadersHeight = 36;

        pnlBottom.Controls.Add(_dgvBookings);
        pnlBottom.Controls.Add(pnlBottomHeader);

        // Status Counter Bar above Room Map
        var pnlStatusBar = new Panel
        {
            Dock = DockStyle.Top,
            Height = 46,
            BackColor = Color.White,
            Padding = new Padding(20, 10, 20, 10)
        };
        _lblStatusCounts = new Label
        {
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            ForeColor = ColorTranslator.FromHtml("#0F172A"),
            Text = "Đang tải trạng thái phòng..."
        };
        pnlStatusBar.Controls.Add(_lblStatusCounts);

        // Main Room Map
        _flpRooms = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            Padding = new Padding(20)
        };

        Controls.Add(_flpRooms);
        Controls.Add(pnlStatusBar);
        Controls.Add(pnlBottom);
        Controls.Add(_pnlSidebar);
    }

    private static Button CreateSidebarButton(string text, Color backColor, int top)
    {
        return new Button
        {
            Text = text,
            BackColor = backColor,
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            FlatAppearance = { BorderSize = 0 },
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            Location = new Point(16, top),
            Size = new Size(228, 42),
            Cursor = Cursors.Hand
        };
    }

    private async Task LoadDataAsync()
    {
        _allRooms = await _apiClient.GetAllRoomsAsync();
        _activeBookings = await _apiClient.GetActiveBookingsAsync(_txtSearchBooking?.Text);
        UpdateStatusCounts();
        RenderRooms();
        RenderBookingsGrid();
    }

    private void UpdateStatusCounts()
    {
        int avail = _allRooms.Count(r => r.CurrentStatus == "Available");
        int occ = _allRooms.Count(r => r.CurrentStatus == "Occupied");
        int clean = _allRooms.Count(r => r.CurrentStatus == "Cleaning");
        int maint = _allRooms.Count(r => r.CurrentStatus == "Maintenance");
        _lblStatusCounts.Text = $"Trống (Available): {avail}   |   Đang ở (Occupied): {occ}   |   Đang dọn (Cleaning): {clean}   |   Bảo trì (Maintenance): {maint}";
    }

    private void RenderRooms()
    {
        _flpRooms.SuspendLayout();
        _flpRooms.Controls.Clear();

        var filtered = _allRooms.AsEnumerable();

        if (_cboFloor.SelectedIndex > 0)
        {
            int floor = _cboFloor.SelectedIndex;
            filtered = filtered.Where(r => r.Floor == floor);
        }

        if (_cboStatus.SelectedIndex > 0)
        {
            string status = _cboStatus.SelectedItem?.ToString() ?? string.Empty;
            filtered = filtered.Where(r => r.CurrentStatus == status);
        }

        foreach (var room in filtered)
        {
            var card = new UcRoomCard();
            card.Bind(room);
            card.RoomClicked += async (_, selectedRoom) => await HandleRoomClickAsync(selectedRoom);
            _flpRooms.Controls.Add(card);
        }

        _flpRooms.ResumeLayout();
    }

    private void RenderBookingsGrid()
    {
        _dgvBookings.DataSource = _activeBookings.Select(b => new
        {
            b.BookingId,
            b.BookingCode,
            b.CustomerName,
            Rooms = string.Join(", ", b.Rooms.Select(r => r.RoomNumber)),
            CheckIn = b.CheckInDate.ToString("dd/MM/yyyy"),
            CheckOut = b.CheckOutDate.ToString("dd/MM/yyyy"),
            Total = b.TotalRoomAmount.ToString("N0") + "đ",
            b.Status
        }).ToList();
    }

    private async Task HandleRoomClickAsync(RoomDto room)
    {
        if (room.CurrentStatus == "Occupied")
        {
            var booking = _activeBookings.FirstOrDefault(b =>
                b.Status == "CheckedIn" && b.Rooms.Any(r => r.RoomNumber == room.RoomNumber));

            if (booking is null)
            {
                MessageBox.Show("Không tìm thấy đơn đang lưu trú cho phòng này.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            using var frmAction = new FrmRoomAction(room, booking);
            if (frmAction.ShowDialog() == DialogResult.OK)
            {
                await LoadDataAsync();
            }
        }
        else if (room.CurrentStatus == "Cleaning")
        {
            var confirm = MessageBox.Show(
                $"Phòng {room.RoomNumber} đã dọn dẹp xong và sẵn sàng đón khách?",
                "Xác nhận buồng phòng", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (confirm == DialogResult.Yes)
            {
                var (updated, error) = await _apiClient.UpdateRoomStatusAsync(room.RoomId, RoomStatus.Available);
                if (updated is null)
                {
                    MessageBox.Show(error ?? "Cập nhật thất bại.", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                await LoadDataAsync();
            }
        }
        else if (room.CurrentStatus == "Available")
        {
            var confirm = MessageBox.Show(
                $"Tạo đơn nhận phòng trực tiếp (Walk-in) cho phòng {room.RoomNumber}?",
                "Khách vãng lai", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

            if (confirm == DialogResult.Yes)
            {
                await OpenWalkInCheckInAsync(room.RoomId);
            }
        }
    }

    private async Task OpenWalkInCheckInAsync(int? preselectedRoomId)
    {
        var availableRooms = _allRooms.Where(r => r.CurrentStatus == "Available").ToList();
        if (availableRooms.Count == 0)
        {
            MessageBox.Show("Hiện không còn phòng trống (Available).", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }

        using var frmCheckIn = new FrmCheckIn(availableRooms, preselectedRoomId);
        if (frmCheckIn.ShowDialog() == DialogResult.OK)
        {
            await LoadDataAsync();
        }
    }

    private async void BtnCheckInBooking_Click(object? sender, EventArgs e)
    {
        if (_dgvBookings.CurrentRow is null)
        {
            MessageBox.Show("Vui lòng chọn 1 đơn đặt phòng trong bảng.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        var bookingId = (int)_dgvBookings.CurrentRow.Cells["BookingId"].Value;
        var booking = _activeBookings.FirstOrDefault(b => b.BookingId == bookingId);
        if (booking is null || booking.Status != "Confirmed")
        {
            MessageBox.Show("Chỉ có thể Check-in cho đơn đang ở trạng thái Confirmed.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        using var frmCheckIn = new FrmCheckIn(booking);
        if (frmCheckIn.ShowDialog() == DialogResult.OK)
        {
            await LoadDataAsync();
        }
    }
}
