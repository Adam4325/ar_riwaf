using AlRiwaf.Upj.Services;

namespace AlRiwaf.Upj.Forms;

public sealed class LoginForm : Form
{
    private readonly TextBox _txtUser = new();
    private readonly TextBox _txtPass = new();

    public LoginForm()
    {
        Text = "Login — Aplikasi Laporan UPJ";
        StartPosition = FormStartPosition.CenterScreen;
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;
        MinimizeBox = false;
        ClientSize = new Size(420, 260);
        Font = new Font("Segoe UI", 10F);

        var title = new Label
        {
            Text = "Aplikasi Laporan UPJ",
            Font = new Font("Segoe UI Semibold", 16F),
            AutoSize = true,
            Location = new Point(24, 20)
        };
        var sub = new Label
        {
            Text = "Laporan Infak — masuk untuk melanjutkan",
            AutoSize = true,
            ForeColor = Color.DimGray,
            Location = new Point(26, 56)
        };

        var lblUser = new Label { Text = "Username", Location = new Point(26, 100), AutoSize = true };
        _txtUser.Location = new Point(26, 122);
        _txtUser.Width = 360;
        _txtUser.Text = "admin";

        var lblPass = new Label { Text = "Password", Location = new Point(26, 158), AutoSize = true };
        _txtPass.Location = new Point(26, 180);
        _txtPass.Width = 360;
        _txtPass.UseSystemPasswordChar = true;
        _txtPass.Text = "Admin@123";

        var btn = new Button
        {
            Text = "Masuk",
            Location = new Point(286, 215),
            Size = new Size(100, 32),
            BackColor = Color.FromArgb(15, 118, 110),
            ForeColor = Color.White,
            FlatStyle = FlatStyle.Flat
        };
        btn.FlatAppearance.BorderSize = 0;
        btn.Click += (_, _) => DoLogin();
        AcceptButton = btn;

        Controls.AddRange([title, sub, lblUser, _txtUser, lblPass, _txtPass, btn]);
    }

    private void DoLogin()
    {
        var user = AuthService.Login(_txtUser.Text, _txtPass.Text);
        if (user is null)
        {
            MessageBox.Show("Username atau password salah.", "Login gagal",
                MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }

        AppSession.UserId = user.Id;
        AppSession.Username = user.Username;
        AppSession.Nama = user.Nama;
        DialogResult = DialogResult.OK;
        Close();
    }
}
