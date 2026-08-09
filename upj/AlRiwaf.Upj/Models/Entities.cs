namespace AlRiwaf.Upj.Models;

public sealed class User
{
    public int Id { get; set; }
    public string Username { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Nama { get; set; } = "";
    public bool IsActive { get; set; } = true;
}

public sealed class Kelas
{
    public int Id { get; set; }
    public string NamaKelas { get; set; } = "";
    public bool IsActive { get; set; } = true;
}

public sealed class Coa
{
    public int Id { get; set; }
    public string Kode { get; set; } = "";
    public string Nama { get; set; } = "";
    public decimal Persen { get; set; }
    public bool IsActive { get; set; } = true;

    public string Display => $"{Kode} - {Nama} ({Persen:0.##}%)";
}

public sealed class Pemasukan
{
    public int Id { get; set; }
    public DateTime Tanggal { get; set; }
    public int KelasId { get; set; }
    public string NamaKelas { get; set; } = "";
    public decimal Jumlah { get; set; }
    public string? Keterangan { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public sealed class Pengeluaran
{
    public int Id { get; set; }
    public DateTime Tanggal { get; set; }
    public int CoaId { get; set; }
    public string NamaCoa { get; set; } = "";
    public string KodeCoa { get; set; } = "";
    public decimal Jumlah { get; set; }
    public string? Keterangan { get; set; }
    public string CreatedBy { get; set; } = "";
    public DateTime CreatedAt { get; set; }
}

public sealed class BalanceSummary
{
    public decimal TotalPemasukanAll { get; set; }
    public decimal TotalPengeluaranAll { get; set; }
    public decimal SaldoOnBook => TotalPemasukanAll - TotalPengeluaranAll;

    public decimal SaldoAwalPeriode { get; set; }
    public decimal PemasukanPeriode { get; set; }
    public decimal PengeluaranPeriode { get; set; }
    public decimal SaldoAkhirPeriode => SaldoAwalPeriode + PemasukanPeriode - PengeluaranPeriode;
}
