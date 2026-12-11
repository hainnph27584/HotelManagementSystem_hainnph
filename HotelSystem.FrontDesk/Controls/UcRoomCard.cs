using HotelSystem.Shared.DTOs.Rooms;

namespace HotelSystem.FrontDesk.Controls;

public class UcRoomCard : UserControl
{
    private readonly Panel _pnlIndicator;
    private readonly Label _lblRoomNumber;
    private readonly Label _lblTypeName;
    private readonly Label _lblPrice;
    private readonly Label _lblStatus;

    public RoomDto RoomData { get; private set; } = null!;
    public event EventHandler<RoomDto>? RoomClicked;

    public UcRoomCard()
    {
        Size = new Size(210, 130);
        Margin = new Padding(10);
        BackColor = Color.White;
        Cursor = Cursors.Hand;
        Font = new Font("Segoe UI", 9.5F);
        DoubleBuffered = true;

        _pnlIndicator = new Panel
        {
            Dock = DockStyle.Left,
            Width = 6,
            BackColor = ColorTranslator.FromHtml("#10B981")
        };

        _lblRoomNumber = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 15F, FontStyle.Bold),
            ForeColor = ColorTranslator.FromHtml("#0F172A"),
            Location = new Point(18, 12)
        };

        _lblTypeName = new Label
        {
            AutoSize = false,
            Size = new Size(180, 22),
            Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
            ForeColor = ColorTranslator.FromHtml("#475569"),
            Location = new Point(18, 46)
        };

        _lblPrice = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 9F),
            ForeColor = ColorTranslator.FromHtml("#D97706"),
            Location = new Point(18, 72)
        };

        _lblStatus = new Label
        {
            AutoSize = true,
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
            Location = new Point(18, 98)
        };

        Controls.AddRange(new Control[] { _pnlIndicator, _lblRoomNumber, _lblTypeName, _lblPrice, _lblStatus });

        WireEvents(this);
        foreach (Control c in Controls)
        {
            WireEvents(c);
        }
    }

    private void WireEvents(Control ctrl)
    {
        ctrl.Click += OnCardClick;
        ctrl.MouseEnter += (_, _) => BackColor = ColorTranslator.FromHtml("#F1F5F9");
        ctrl.MouseLeave += (_, _) =>
        {
            if (!ClientRectangle.Contains(PointToClient(Cursor.Position)))
            {
                BackColor = Color.White;
            }
        };
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var pen = new Pen(ColorTranslator.FromHtml("#E2E8F0"), 1);
        e.Graphics.DrawRectangle(pen, 0, 0, Width - 1, Height - 1);
    }

    public void Bind(RoomDto room)
    {
        RoomData = room;
        _lblRoomNumber.Text = room.RoomNumber;
        _lblTypeName.Text = room.TypeName;
        _lblPrice.Text = $"{room.BasePrice:N0}đ / đêm";
        _lblStatus.Text = $"● {room.CurrentStatus}";

        var statusColor = room.CurrentStatus switch
        {
            "Available" => ColorTranslator.FromHtml("#10B981"),
            "Occupied" => ColorTranslator.FromHtml("#EF4444"),
            "Cleaning" => ColorTranslator.FromHtml("#F59E0B"),
            "Maintenance" => ColorTranslator.FromHtml("#64748B"),
            _ => ColorTranslator.FromHtml("#64748B")
        };

        _pnlIndicator.BackColor = statusColor;
        _lblStatus.ForeColor = statusColor;
    }

    private void OnCardClick(object? sender, EventArgs e)
    {
        if (RoomData is not null)
        {
            RoomClicked?.Invoke(this, RoomData);
        }
    }
}
