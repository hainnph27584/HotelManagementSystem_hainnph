using HotelSystem.FrontDesk.Services;

namespace HotelSystem.FrontDesk.Forms;

public partial class FrmLogin : Form
{
    private readonly FrontDeskApiClient _apiClient = new();

    public FrmLogin()
    {
        InitializeComponent();
    }

    private async void BtnLogin_Click(object? sender, EventArgs e)
    {
        var email = txtEmail.Text.Trim();
        var password = txtPassword.Text;

        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            MessageBox.Show("Vui lòng nhập đầy đủ Email và Mật khẩu.", "Thông báo", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        btnLogin.Enabled = false;
        btnLogin.Text = "Đang đăng nhập...";

        try
        {
            var (data, error) = await _apiClient.LoginAsync(email, password);
            if (data is null)
            {
                MessageBox.Show(error ?? "Đăng nhập thất bại.", "Lỗi", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }

            if (data.Role != "Receptionist" && data.Role != "Admin")
            {
                MessageBox.Show("Tài khoản không có quyền truy cập ứng dụng Lễ tân.", "Từ chối truy cập", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            UserSession.JwtToken = data.Token;
            UserSession.FullName = data.FullName;
            UserSession.Email = data.Email;
            UserSession.Role = data.Role;

            Hide();
            using var frmMain = new FrmMain();
            frmMain.ShowDialog();
            Close();
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Không thể kết nối đến máy chủ API: {ex.Message}", "Lỗi kết nối", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
        finally
        {
            btnLogin.Enabled = true;
            btnLogin.Text = "ĐĂNG NHẬP";
        }
    }
}
