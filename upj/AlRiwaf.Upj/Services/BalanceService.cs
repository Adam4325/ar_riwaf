using AlRiwaf.Upj.Data;
using AlRiwaf.Upj.Models;

namespace AlRiwaf.Upj.Services;

public static class BalanceService
{
    public static BalanceSummary GetSummary(DateTime from, DateTime to)
    {
        var fromStr = from.Date.ToString("yyyy-MM-dd");
        var toStr = to.Date.ToString("yyyy-MM-dd");

        using var conn = Database.Open();

        decimal SumIncomeBefore(string beforeExclusive)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COALESCE(SUM(Jumlah),0) FROM Pemasukan WHERE Tanggal < $d;";
            cmd.Parameters.AddWithValue("$d", beforeExclusive);
            return Convert.ToDecimal(cmd.ExecuteScalar());
        }

        decimal SumExpenseBefore(string beforeExclusive)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COALESCE(SUM(Jumlah),0) FROM Pengeluaran WHERE Tanggal < $d;";
            cmd.Parameters.AddWithValue("$d", beforeExclusive);
            return Convert.ToDecimal(cmd.ExecuteScalar());
        }

        decimal SumIncomeRange(string f, string t)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COALESCE(SUM(Jumlah),0) FROM Pemasukan WHERE Tanggal >= $f AND Tanggal <= $t;";
            cmd.Parameters.AddWithValue("$f", f);
            cmd.Parameters.AddWithValue("$t", t);
            return Convert.ToDecimal(cmd.ExecuteScalar());
        }

        decimal SumExpenseRange(string f, string t)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COALESCE(SUM(Jumlah),0) FROM Pengeluaran WHERE Tanggal >= $f AND Tanggal <= $t;";
            cmd.Parameters.AddWithValue("$f", f);
            cmd.Parameters.AddWithValue("$t", t);
            return Convert.ToDecimal(cmd.ExecuteScalar());
        }

        decimal SumAll(string table)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = $"SELECT COALESCE(SUM(Jumlah),0) FROM {table};";
            return Convert.ToDecimal(cmd.ExecuteScalar());
        }

        var incomeBefore = SumIncomeBefore(fromStr);
        var expenseBefore = SumExpenseBefore(fromStr);

        return new BalanceSummary
        {
            TotalPemasukanAll = SumAll("Pemasukan"),
            TotalPengeluaranAll = SumAll("Pengeluaran"),
            SaldoAwalPeriode = incomeBefore - expenseBefore,
            PemasukanPeriode = SumIncomeRange(fromStr, toStr),
            PengeluaranPeriode = SumExpenseRange(fromStr, toStr)
        };
    }

    /// <summary>
    /// Sisa saldo yang boleh dipakai untuk pengeluaran baru/edit.
    /// Saat edit, jumlah lama dikembalikan dulu ke sisa.
    /// </summary>
    public static decimal GetAvailableForExpense(int? excludePengeluaranId = null)
    {
        using var conn = Database.Open();

        decimal SumAll(string table)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = $"SELECT COALESCE(SUM(Jumlah),0) FROM {table};";
            return Convert.ToDecimal(cmd.ExecuteScalar());
        }

        var pemasukan = SumAll("Pemasukan");
        var pengeluaran = SumAll("Pengeluaran");

        if (excludePengeluaranId is int id)
        {
            using var cmd = conn.CreateCommand();
            cmd.CommandText = "SELECT COALESCE(Jumlah,0) FROM Pengeluaran WHERE Id = $id;";
            cmd.Parameters.AddWithValue("$id", id);
            var old = Convert.ToDecimal(cmd.ExecuteScalar() ?? 0);
            pengeluaran -= old;
        }

        return pemasukan - pengeluaran;
    }
}
