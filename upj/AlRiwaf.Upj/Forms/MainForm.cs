namespace AlRiwaf.Upj.Forms;

public sealed class MainForm : Form
{
    private readonly Panel _content = new() { Dock = DockStyle.Fill, Padding = new Padding(12) };
    private Form? _current;

    public MainForm()
    {
        Text = "Aplikasi Laporan UPJ";
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        Font = new Font("Segoe UI", 10F);
        MinimumSize = new Size(1100, 700);

        var menu = new MenuStrip();
        var mFile = new ToolStripMenuItem("File");
        mFile.DropDownItems.Add("Keluar", null, (_, _) => Close());
        var mMaster = new ToolStripMenuItem("Master");
        mMaster.DropDownItems.Add("Kelas", null, (_, _) => ShowChild(new KelasForm()));
        mMaster.DropDownItems.Add("COA", null, (_, _) => ShowChild(new CoaForm()));
        var mTrx = new ToolStripMenuItem("Transaksi");
        mTrx.DropDownItems.Add("Pemasukan Infak", null, (_, _) => ShowChild(new PemasukanForm()));
        mTrx.DropDownItems.Add("Pengeluaran", null, (_, _) => ShowChild(new PengeluaranForm()));
        var mLap = new ToolStripMenuItem("Laporan");
        mLap.DropDownItems.Add("Dashboard", null, (_, _) => ShowChild(new DashboardForm()));
        mLap.DropDownItems.Add("Cetak Laporan Periode", null, (_, _) => ShowChild(new LaporanForm()));

        menu.Items.AddRange([mFile, mMaster, mTrx, mLap]);
        MainMenuStrip = menu;

        var side = new Panel
        {
            Dock = DockStyle.Left,
            Width = 220,
            BackColor = Color.FromArgb(15, 23, 42),
            Padding = new Padding(12)
        };

        var brand = new Label
        {
            Text = "Laporan UPJ",
            ForeColor = Color.White,
            Font = new Font("Segoe UI Semibold", 14F),
            AutoSize = true,
            Location = new Point(12, 16)
        };
        var userLbl = new Label
        {
            Text = $"Halo, {AppSession.Nama}",
            ForeColor = Color.FromArgb(148, 163, 184),
            AutoSize = true,
            Location = new Point(12, 48)
        };

        side.Controls.Add(brand);
        side.Controls.Add(userLbl);
        var y = 100;
        foreach (var (text, factory) in new (string, Func<Form>)[]
                 {
                     ("Dashboard", () => new DashboardForm()),
                     ("Pemasukan", () => new PemasukanForm()),
                     ("Pengeluaran", () => new PengeluaranForm()),
                     ("Master Kelas", () => new KelasForm()),
                     ("Master COA", () => new CoaForm()),
                     ("Cetak Laporan", () => new LaporanForm())
                 })
        {
            var b = new Button
            {
                Text = text,
                Location = new Point(12, y),
                Size = new Size(196, 40),
                FlatStyle = FlatStyle.Flat,
                ForeColor = Color.White,
                BackColor = Color.FromArgb(30, 41, 59),
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 0, 0)
            };
            b.FlatAppearance.BorderSize = 0;
            var f = factory;
            b.Click += (_, _) => ShowChild(f());
            side.Controls.Add(b);
            y += 48;
        }

        Controls.Add(_content);
        Controls.Add(side);
        Controls.Add(menu);

        ShowChild(new DashboardForm());
    }

    private void ShowChild(Form child)
    {
        if (_current is not null)
        {
            _content.Controls.Remove(_current);
            _current.Dispose();
        }

        _current = child;
        child.TopLevel = false;
        child.FormBorderStyle = FormBorderStyle.None;
        child.Dock = DockStyle.Fill;
        _content.Controls.Add(child);
        child.Show();
    }
}
