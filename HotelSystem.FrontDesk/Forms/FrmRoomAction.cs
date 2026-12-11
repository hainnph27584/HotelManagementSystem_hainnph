using System.Diagnostics;
using System.Text;
using HotelSystem.FrontDesk.Services;
using HotelSystem.Shared.DTOs.Bookings;
using HotelSystem.Shared.DTOs.FrontDesk;
using HotelSystem.Shared.DTOs.Rooms;
using HotelSystem.Shared.Enums;

namespace HotelSystem.FrontDesk.Forms;

public class FrmRoomAction : Form
{
    private readonly FrontDeskApiClient _apiClient = new();
    private readonly RoomDto _room;
    private readonly BookingResponseDto _booking;

    private ComboBox _cboServices = null!;
    private NumericUpDown _nudQty = null!;
    private ListBox _lstAddedServices = null!;
    private Label _lblServiceTabTotal = null!;

    private Label _lblCostSummary = null!;
    private NumericUpDown _nudExtraFee = null!;
    private ComboBox _cboPaymentMethod = null!;
    private decimal _localServiceTotal = 0m;

    public FrmRoomAction(RoomDto room, BookingResponseDto booking)
    {
        _room = room;
        _booking = booking;
        InitializeUI();
        Load += async (_, _) => {
            await LoadServicesAsync();
            await LoadSavedServicesAsync();
        };
    }

    private void InitializeUI()
    {
        Text = $"Thao tác phòng {_room.RoomNumber} - Đơn {_booking.BookingCode}";
        Size = new Size(560, 480);
        StartPosition = FormStartPosition.CenterParent;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        Font = new Font("Segoe UI", 10F);

        var lblHeader = new Label
        {
            Text = $"Mã đơn: {_booking.BookingCode}   |   Khách: {_booking.CustomerName}\n" +
                   $"Nhận: {_booking.CheckInDate:dd/MM/yyyy HH:mm}   |   Trả: {_booking.CheckOutDate:dd/MM/yyyy HH:mm}",
            Dock = DockStyle.Top,
            Height = 52,
            Padding = new Padding(14, 8, 14, 4),
            BackColor = Color.FromArgb(240, 244, 248)
        };

        var tabControl = new TabControl
        {
            Dock = DockStyle.Fill,
            Padding = new Point(12, 6)
        };

        // Tab 1: Dịch vụ phát sinh
        var tabServices = new TabPage("Dịch vụ phát sinh") { Padding = new Padding(14) };

        _cboServices = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(16, 20), Width = 250 };
        _nudQty = new NumericUpDown { Minimum = 1, Maximum = 100, Value = 1, Location = new Point(278, 20), Width = 65 };
        var btnAddService = new Button
        {
            Text = "Thêm dịch vụ",
            BackColor = Color.FromArgb(13, 110, 253),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            FlatAppearance = { BorderSize = 0 },
            Location = new Point(355, 18),
            Size = new Size(145, 32),
            Cursor = Cursors.Hand
        };
        btnAddService.Click += BtnAddService_Click;

        _lstAddedServices = new ListBox { Location = new Point(16, 65), Size = new Size(484, 215) };
        _lblServiceTabTotal = new Label
        {
            Text = "Tổng dịch vụ đã thêm: 0đ",
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            ForeColor = Color.FromArgb(13, 110, 253),
            Location = new Point(16, 295),
            AutoSize = true
        };

        tabServices.Controls.AddRange(new Control[] { _cboServices, _nudQty, btnAddService, _lstAddedServices, _lblServiceTabTotal });

        // Tab 2: Thanh toán & Check-out
        var tabCheckOut = new TabPage("Thanh toán & Check-out") { Padding = new Padding(14) };

        _lblCostSummary = new Label
        {
            Location = new Point(16, 16),
            Size = new Size(484, 115),
            Font = new Font("Segoe UI", 10F),
            BackColor = Color.FromArgb(248, 249, 250),
            BorderStyle = BorderStyle.FixedSingle,
            Padding = new Padding(10)
        };

        tabCheckOut.Controls.Add(new Label { Text = "Phụ thu phát sinh (VNĐ):", Location = new Point(16, 152), AutoSize = true });
        _nudExtraFee = new NumericUpDown
        {
            Minimum = 0,
            Maximum = 100000000,
            Increment = 50000,
            ThousandsSeparator = true,
            Location = new Point(210, 149),
            Width = 200
        };
        _nudExtraFee.ValueChanged += (_, _) => UpdateCostSummary();

        tabCheckOut.Controls.Add(new Label { Text = "Phương thức thanh toán:", Location = new Point(16, 195), AutoSize = true });
        _cboPaymentMethod = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Location = new Point(210, 192), Width = 200 };
        _cboPaymentMethod.Items.AddRange(Enum.GetNames<PaymentMethod>());
        _cboPaymentMethod.SelectedIndex = 0;

        var btnCheckOut = new Button
        {
            Text = "XÁC NHẬN CHECK-OUT",
            BackColor = Color.FromArgb(220, 53, 69),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat,
            FlatAppearance = { BorderSize = 0 },
            Font = new Font("Segoe UI", 11F, FontStyle.Bold),
            Location = new Point(16, 255),
            Size = new Size(484, 46),
            Cursor = Cursors.Hand
        };
        btnCheckOut.Click += BtnCheckOut_Click;

        tabCheckOut.Controls.AddRange(new Control[] { _lblCostSummary, _nudExtraFee, _cboPaymentMethod, btnCheckOut });

        tabControl.TabPages.Add(tabServices);
        tabControl.TabPages.Add(tabCheckOut);

        Controls.Add(tabControl);
        Controls.Add(lblHeader);

        UpdateCostSummary();
    }

    private void UpdateCostSummary()
    {
        var extra = _nudExtraFee?.Value ?? 0m;
        var due = Math.Max(0m, _booking.TotalRoomAmount + _localServiceTotal + extra - _booking.DepositAmount);
        _lblCostSummary.Text =
            $"Tiền phòng: {_booking.TotalRoomAmount:N0}đ\n" +
            $"Tổng dịch vụ vừa thêm: {_localServiceTotal:N0}đ\n" +
            $"Tiền cọc đã trừ: -{_booking.DepositAmount:N0}đ\n" +
            $"Số tiền dự kiến thu thêm: {due:N0}đ";
    }

    private async Task LoadServicesAsync()
    {
        var services = await _apiClient.GetServicesAsync();
        foreach (var s in services)
        {
            _cboServices.Items.Add(new ServiceOption(s));
        }
        if (_cboServices.Items.Count > 0)
        {
            _cboServices.SelectedIndex = 0;
        }
    }
    private async Task LoadSavedServicesAsync()
    {
        var savedServices = await _apiClient.GetBookingServicesAsync(_booking.BookingId);

        _lstAddedServices.Items.Clear();
        _localServiceTotal = 0m;

        foreach (var item in savedServices)
        {
            _lstAddedServices.Items.Add($"{item.ServiceName} x{item.Quantity} = {item.TotalPrice:N0}đ");
            _localServiceTotal += item.TotalPrice;
        }

        _lblServiceTabTotal.Text = $"Tổng dịch vụ đã thêm: {_localServiceTotal:N0}đ";
        UpdateCostSummary();
    }
    private async void BtnAddService_Click(object? sender, EventArgs e)
    {
        if (_cboServices.SelectedItem is not ServiceOption option) return;
        int qty = (int)_nudQty.Value;

        var (success, error) = await _apiClient.AddServiceAsync(new AddBookingServiceRequestDto
        {
            BookingId = _booking.BookingId,
            RoomId = _room.RoomId,
            ServiceId = option.Service.ServiceId,
            Quantity = qty
        });

        if (!success)
        {
            MessageBox.Show(error ?? "Không thể thêm dịch vụ.", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        var subTotal = option.Service.UnitPrice * qty;
        _localServiceTotal += subTotal;
        _lstAddedServices.Items.Add($"{option.Service.ServiceName} x{qty} = {subTotal:N0}đ");
        _lblServiceTabTotal.Text = $"Tổng dịch vụ đã thêm: {_localServiceTotal:N0}đ";
        UpdateCostSummary();
    }

    private async void BtnCheckOut_Click(object? sender, EventArgs e)
    {
        if (!Enum.TryParse<PaymentMethod>(_cboPaymentMethod.SelectedItem?.ToString(), out var method))
        {
            method = PaymentMethod.Cash;
        }

        var (invoice, error) = await _apiClient.CheckOutAsync(new CheckOutRequestDto
        {
            BookingId = _booking.BookingId,
            ExtraFee = _nudExtraFee.Value,
            PaymentMethod = method
        });

        if (invoice is null)
        {
            MessageBox.Show(error ?? "Check-out thất bại.", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        MessageBox.Show(
            $"Check-out thành công!\n" +
            $"Mã đơn: {invoice.BookingCode}\n" +
            $"Tiền phòng: {invoice.TotalRoomCharge:N0}đ\n" +
            $"Tiền dịch vụ: {invoice.TotalServiceCharge:N0}đ\n" +
            $"Phụ thu: {invoice.ExtraFee:N0}đ\n" +
            $"Giảm giá: -{invoice.DiscountAmount:N0}đ\n" +
            $"Đã cọc: -{invoice.DepositPaid:N0}đ\n" +
            $"THỰC THU: {invoice.FinalAmountDue:N0}đ",
            "Hóa đơn thanh toán", MessageBoxButtons.OK, MessageBoxIcon.Information);

        PrintHtmlReceipt(invoice);
        DialogResult = DialogResult.OK;
        Close();
    }

    private static void PrintHtmlReceipt(InvoiceResponseDto invoice)
    {
        var sb = new StringBuilder();
        sb.AppendLine("<!DOCTYPE html><html lang='vi'><head><meta charset='utf-8'><title>Hóa đơn " + invoice.BookingCode + "</title>");
        sb.AppendLine("<style>body{font-family:Segoe UI,sans-serif;max-width:600px;margin:30px auto;padding:20px;border:1px solid #ddd;}h2{text-align:center;}table{width:100%;border-collapse:collapse;margin-top:15px;}th,td{border-bottom:1px solid #eee;padding:8px;text-align:left;}.right{text-align:right;}</style></head><body>");
        sb.AppendLine($"<h2>GRAND HORIZON HOTEL</h2><p><strong>Hóa đơn:</strong> #{invoice.InvoiceId} | <strong>Mã đơn:</strong> {invoice.BookingCode}</p>");
        sb.AppendLine($"<p><strong>Khách hàng:</strong> {invoice.CustomerName} | <strong>Ngày xuất:</strong> {invoice.IssuedAt:dd/MM/yyyy HH:mm}</p>");
        sb.AppendLine("<table><tr><th>Khoản mục</th><th class='right'>Số tiền</th></tr>");
        sb.AppendLine($"<tr><td>Tiền phòng</td><td class='right'>{invoice.TotalRoomCharge:N0}đ</td></tr>");
        sb.AppendLine($"<tr><td>Tiền dịch vụ</td><td class='right'>{invoice.TotalServiceCharge:N0}đ</td></tr>");
        sb.AppendLine($"<tr><td>Phụ thu</td><td class='right'>{invoice.ExtraFee:N0}đ</td></tr>");
        sb.AppendLine($"<tr><td>Giảm giá</td><td class='right'>-{invoice.DiscountAmount:N0}đ</td></tr>");
        sb.AppendLine($"<tr><td>Đã cọc</td><td class='right'>-{invoice.DepositPaid:N0}đ</td></tr>");
        sb.AppendLine($"<tr><th>TỔNG THANH TOÁN ({invoice.PaymentMethod})</th><th class='right'>{invoice.FinalAmountDue:N0}đ</th></tr></table>");
        sb.AppendLine("<script>window.print();</script></body></html>");

        var filePath = Path.Combine(Path.GetTempPath(), $"Invoice_{invoice.BookingCode}.html");
        File.WriteAllText(filePath, sb.ToString(), Encoding.UTF8);
        Process.Start(new ProcessStartInfo(filePath) { UseShellExecute = true });
    }

    private sealed class ServiceOption
    {
        public ServiceDto Service { get; }
        public ServiceOption(ServiceDto service) => Service = service;
        public override string ToString() => $"{Service.ServiceName} ({Service.UnitPrice:N0}đ/{Service.Unit})";
    }
}
