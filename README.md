# Al-RIWAF

Portal landing page masjid + Admin Dashboard + API untuk Flutter.

## Struktur

| Folder | Teknologi | Fungsi |
|--------|-----------|--------|
| `web/` | ASP.NET Core 9 MVC | Halaman depan + Dashboard Admin |
| `api/` | ASP.NET Core 9 Web API | REST API (JWT) untuk Android Flutter |
| `shared/` | Class library | Entities, EF Core, seed data |
| `android/` | Flutter (placeholder) | Aplikasi mobile — fase berikutnya |

## Database (PostgreSQL)

Portable PostgreSQL ada di `tools/pgsql` (karena installer resmi EDB diblokir di jaringan ini).

| Item | Nilai |
|------|--------|
| Host | `127.0.0.1` / `localhost` |
| Port | `5432` |
| Database | `alriwaf` |
| Username | `postgres` |
| Password | *(kosong)* — auth trust lokal |

```powershell
# Start / stop
.\tools\pgsql\start-postgres.ps1
.\tools\pgsql\stop-postgres.ps1
```

Connection string:

```
Host=127.0.0.1;Port=5432;Database=alriwaf;Username=postgres
```

**pgAdmin:** Host `127.0.0.1`, Port `5432`, User `postgres`, biarkan password kosong / centang Save password.

## Menjalankan

```bash
# Migrasi (opsional; otomatis saat startup)
dotnet ef database update --project shared --startup-project web

# Web
dotnet run --project web

# API
dotnet run --project api
```

- Web: `https://localhost:7xxx` (lihat launchSettings)
- API Swagger: `/swagger`
- Admin: `/Account/Login`

### Akun default

| Username | Password | Level |
|----------|----------|-------|
| admin | Admin@123 | Edit |
| viewer | Viewer@123 | View |

## Upload gambar

File disimpan di `web/wwwroot/uploads/{folder}/`, DB hanya menyimpan `file_name`.
