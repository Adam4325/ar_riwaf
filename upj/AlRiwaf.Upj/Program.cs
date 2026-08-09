using AlRiwaf.Upj.Data;
using AlRiwaf.Upj.Forms;

namespace AlRiwaf.Upj;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.SetHighDpiMode(HighDpiMode.SystemAware);

        try
        {
            Database.Initialize();
        }
        catch (Exception ex)
        {
            MessageBox.Show("Gagal inisialisasi database:\n" + ex.Message, "Error",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        using (var login = new LoginForm())
        {
            if (login.ShowDialog() != DialogResult.OK)
                return;
        }

        Application.Run(new MainForm());
    }
}
