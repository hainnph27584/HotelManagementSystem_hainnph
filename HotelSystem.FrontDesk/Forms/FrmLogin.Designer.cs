namespace HotelSystem.FrontDesk.Forms;

partial class FrmLogin
{
    private System.ComponentModel.IContainer? components = null;
    private Panel pnlLeft = null!;
    private Panel pnlRight = null!;
    private Label lblBrand = null!;
    private Label lblBrandSub = null!;
    private Label lblTitle = null!;
    private Label lblSubtitle = null!;
    private Label lblEmail = null!;
    private TextBox txtEmail = null!;
    private Label lblPassword = null!;
    private TextBox txtPassword = null!;
    private Button btnLogin = null!;

    protected override void Dispose(bool disposing)
    {
        if (disposing && (components != null))
        {
            components.Dispose();
        }
        base.Dispose(disposing);
    }

    private void InitializeComponent()
    {
        pnlLeft = new Panel();
        pnlRight = new Panel();
        lblBrand = new Label();
        lblBrandSub = new Label();
        lblTitle = new Label();
        lblSubtitle = new Label();
        lblEmail = new Label();
        txtEmail = new TextBox();
        lblPassword = new Label();
        txtPassword = new TextBox();
        btnLogin = new Button();

        SuspendLayout();

        // Form
        BackColor = Color.White;
        ClientSize = new Size(760, 440);
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        Text = "Grand Horizon - Đăng nhập Lễ tân";
        Font = new Font("Segoe UI", 10F);

        // Left Navy Branding Panel
        pnlLeft.BackColor = ColorTranslator.FromHtml("#0F172A");
        pnlLeft.Dock = DockStyle.Left;
        pnlLeft.Width = 310;

        lblBrand.AutoSize = false;
        lblBrand.Font = new Font("Segoe UI", 22F, FontStyle.Bold);
        lblBrand.ForeColor = ColorTranslator.FromHtml("#D97706");
        lblBrand.Location = new Point(32, 130);
        lblBrand.Size = new Size(250, 80);
        lblBrand.Text = "GRAND\nHORIZON";

        lblBrandSub.AutoSize = false;
        lblBrandSub.Font = new Font("Segoe UI", 10.5F);
        lblBrandSub.ForeColor = Color.LightGray;
        lblBrandSub.Location = new Point(34, 220);
        lblBrandSub.Size = new Size(245, 60);
        lblBrandSub.Text = "Hệ thống Quản lý Quầy Lễ Tân & Điều phối Phòng";

        pnlLeft.Controls.AddRange(new Control[] { lblBrand, lblBrandSub });

        // Right White Form Panel
        pnlRight.BackColor = Color.White;
        pnlRight.Dock = DockStyle.Fill;

        lblTitle.AutoSize = true;
        lblTitle.Font = new Font("Segoe UI", 18F, FontStyle.Bold);
        lblTitle.ForeColor = ColorTranslator.FromHtml("#0F172A");
        lblTitle.Location = new Point(55, 55);
        lblTitle.Text = "Đăng nhập";

        lblSubtitle.AutoSize = true;
        lblSubtitle.Font = new Font("Segoe UI", 9.5F);
        lblSubtitle.ForeColor = Color.Gray;
        lblSubtitle.Location = new Point(57, 92);
        lblSubtitle.Text = "Vui lòng đăng nhập bằng tài khoản Lễ tân hoặc Quản lý";

        lblEmail.AutoSize = true;
        lblEmail.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        lblEmail.Location = new Point(57, 140);
        lblEmail.Text = "Email";

        txtEmail.BorderStyle = BorderStyle.FixedSingle;
        txtEmail.Font = new Font("Segoe UI", 11F);
        txtEmail.Location = new Point(57, 165);
        txtEmail.Size = new Size(336, 30);
        txtEmail.Text = "letan@hotel.com";

        lblPassword.AutoSize = true;
        lblPassword.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
        lblPassword.Location = new Point(57, 210);
        lblPassword.Text = "Mật khẩu";

        txtPassword.BorderStyle = BorderStyle.FixedSingle;
        txtPassword.Font = new Font("Segoe UI", 11F);
        txtPassword.Location = new Point(57, 235);
        txtPassword.Size = new Size(336, 30);
        txtPassword.UseSystemPasswordChar = true;
        txtPassword.Text = "123456";

        btnLogin.BackColor = ColorTranslator.FromHtml("#D97706");
        btnLogin.FlatAppearance.BorderSize = 0;
        btnLogin.FlatStyle = FlatStyle.Flat;
        btnLogin.Font = new Font("Segoe UI", 11F, FontStyle.Bold);
        btnLogin.ForeColor = Color.White;
        btnLogin.Location = new Point(57, 295);
        btnLogin.Size = new Size(336, 44);
        btnLogin.Text = "ĐĂNG NHẬP";
        btnLogin.Cursor = Cursors.Hand;
        btnLogin.Click += BtnLogin_Click;

        pnlRight.Controls.AddRange(new Control[]
        {
            lblTitle, lblSubtitle, lblEmail, txtEmail, lblPassword, txtPassword, btnLogin
        });

        Controls.Add(pnlRight);
        Controls.Add(pnlLeft);
        AcceptButton = btnLogin;
        ResumeLayout(false);
    }
}
