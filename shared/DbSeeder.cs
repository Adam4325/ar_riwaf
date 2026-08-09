using AlRiwaf.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace AlRiwaf.Data;

public static class DbSeeder
{
    public static async Task SeedAsync(AppDbContext db)
    {
        if (await db.Users.AnyAsync())
            return;

        var now = DateTimeOffset.UtcNow;

        db.Users.AddRange(
            new User
            {
                Username = "admin",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Admin@123"),
                NamaLengkap = "Administrator",
                LevelAkses = AccessLevels.Edit,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new User
            {
                Username = "viewer",
                PasswordHash = BCrypt.Net.BCrypt.HashPassword("Viewer@123"),
                NamaLengkap = "Viewer Only",
                LevelAkses = AccessLevels.View,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            });

        db.SiteSettings.Add(new SiteSetting
        {
            NamaMasjid = "Jami Royyuf",
            Tagline = "Masjid Jami Ciomas Hills",
            Alamat = "Ciomas Hills, Bogor",
            Telepon = "+62 812-3456-7890",
            LogoFile = null,
            DeskripsiFooter = "Wadah silaturahmi, pusat keagamaan, dan pemberdayaan sosial ekonomi umat islam. Memakmurkan dan dimakmurkan oleh jamaah.",
            LayananPengurus = "Menerima Konsultasi Syariah, Bimbingan Zakat, Mualaf, serta Pengurusan Jenazah 24 Jam.",
            CopyrightText = "© 2026 DKM Jami Royyuf · Masjid Jami Ciomas Hills. Seluruh Hak Cipta Dilindungi.",
            KotaShalat = "Bogor",
            NegaraShalat = "Indonesia",
            SeoTitle = "Jami Royyuf - Masjid Jami Ciomas Hills | Portal Resmi",
            SeoDescription = "Portal resmi Jami Royyuf (Masjid Jami Ciomas Hills): jadwal shalat, berita, donasi, dan informasi kegiatan jamaah.",
            SeoKeywords = "masjid, jami royyuf, ciomas hills, jadwal shalat, donasi, portal masjid",
            UpdatedAt = now
        });

        db.HeroSections.Add(new HeroSection
        {
            BadgeText = "Portal Resmi Kemakmuran Masjid",
            TeksArab = "بِسْمِ اللَّهِ الرَّحْمَٰنِ الرَّحِيمِ",
            Judul = "Pusat Peradaban, Ibadah & Pembinaan Umat",
            Deskripsi = "Membangun generasi Islami yang bertakwa, berilmu, dan peduli sesama melalui berbagai agenda keumatan yang transparan dan modern.",
            Cta1Teks = "Lihat Waktu Shalat",
            Cta1Url = "#jadwal",
            Cta2Teks = "Salurkan Infaq",
            Cta2Url = "#donasi",
            BackgroundFile = null,
            IsActive = true,
            Urutan = 1
        });

        db.Programs.AddRange(
            new ProgramItem
            {
                Kategori = "Subuh Rutin",
                Judul = "Kajian Tematik Kitab Riyadhus Shalihin",
                Deskripsi = "Penjelasan hadits-hadits keutamaan amal bersama narasumber berpengalaman setiap akhir pekan.",
                IconFile = "kajian.png",
                Jadwal = "Setiap Sabtu Ba'da Subuh",
                Lokasi = "Utama",
                Urutan = 1,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new ProgramItem
            {
                Kategori = "Pendidikan Anak",
                Judul = "TPA / TPQ Tahsin & Tahfidz",
                Deskripsi = "Pembinaan membaca Al-Qur'an sesuai tajwid dan hafalan surah pendek untuk anak-anak jamaah.",
                IconFile = "tpa.png",
                Jadwal = "Senin - Kamis (16:00 WIB)",
                Lokasi = "Lantai 2",
                Urutan = 2,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new ProgramItem
            {
                Kategori = "Sosial Umat",
                Judul = "Jumat Berkah & Dhuafa",
                Deskripsi = "Penyaluran makanan siap saji dan paket sembako bulanan bagi warga yang membutuhkan.",
                IconFile = "sosial.png",
                Jadwal = "Setiap Hari Jumat",
                Lokasi = "Halaman",
                Urutan = 3,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            });

        db.LaporanKas.Add(new LaporanKas
        {
            PeriodeBulan = DateTime.UtcNow.Month,
            PeriodeTahun = DateTime.UtcNow.Year,
            TotalMasuk = 48500000,
            TotalKeluar = 18200000,
            Saldo = 30300000,
            KetMasuk = "Termasuk Infaq Jumat & Donasi Online",
            KetKeluar = "Listrik, Kebersihan & Program Sosial",
            KetSaldo = "Tersimpan Rapi di Bank BSI",
            IsPublished = true,
            CreatedAt = now,
            UpdatedAt = now
        });

        var today = DateOnly.FromDateTime(DateTime.Today);
        db.KasDetails.AddRange(
            new KasDetail
            {
                Tipe = KasTipe.Masuk,
                Nama = "Infaq Jumat",
                Tanggal = today.AddDays(-14),
                Total = 12500000,
                Note = "Kotak infaq jumat minggu 1-2",
                IsPublished = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new KasDetail
            {
                Tipe = KasTipe.Masuk,
                Nama = "Donasi Online",
                Tanggal = today.AddDays(-7),
                Total = 36000000,
                Note = "Transfer BSI & Mandiri",
                IsPublished = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new KasDetail
            {
                Tipe = KasTipe.Keluar,
                Nama = "Listrik & Air",
                Tanggal = today.AddDays(-10),
                Total = 4200000,
                Note = "Tagihan PLN & PDAM",
                IsPublished = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new KasDetail
            {
                Tipe = KasTipe.Keluar,
                Nama = "Program Sosial Jumat Berkah",
                Tanggal = today.AddDays(-3),
                Total = 14000000,
                Note = "Paket sembako & konsumsi",
                IsPublished = true,
                CreatedAt = now,
                UpdatedAt = now
            });

        db.RekeningDonasi.AddRange(
            new RekeningDonasi
            {
                NamaBank = "Bank Syariah Indonesia (BSI)",
                NoRekening = "7123456789",
                AtasNama = "DKM Masjid Al-Ikhlas",
                Urutan = 1,
                IsActive = true
            },
            new RekeningDonasi
            {
                NamaBank = "Bank Mandiri",
                NoRekening = "1230098765432",
                AtasNama = "Yayasan Masjid Al-Ikhlas",
                Urutan = 2,
                IsActive = true
            });

        db.DonasiSettings.Add(new DonasiSetting
        {
            Judul = "Salurkan Infaq & Sedekah Terbaik Anda",
            Deskripsi = "\"Siapa yang membangun masjid karena Allah, maka Allah akan membangun baginya rumah di surga.\" (HR. Bukhari & Muslim)",
            QrisFile = "qris.png",
            UpdatedAt = now
        });

        db.Berita.AddRange(
            new Berita
            {
                Judul = "Kajian Subuh Rutin Dibuka untuk Umum",
                Ringkasan = "Jamaah diundang mengikuti kajian tematik setiap Sabtu ba'da Subuh di masjid utama.",
                Isi = "DKM mengundang seluruh jamaah untuk menghadiri kajian tematik Kitab Riyadhus Shalihin yang digelar setiap Sabtu ba'da Subuh. Acara bersifat terbuka untuk umum dan dilanjutkan dengan sesi tanya jawab.\n\nMari ramaikan masjid dengan menuntut ilmu dan mempererat silaturahmi.",
                IsPublished = true,
                CreatedAt = now.AddDays(-2),
                UpdatedAt = now.AddDays(-2)
            },
            new Berita
            {
                Judul = "Laporan Kas Bulanan Telah Dipublikasikan",
                Ringkasan = "Transparansi keuangan masjid kembali diperbarui untuk periode bulan berjalan.",
                Isi = "Pengurus telah mempublikasikan ringkasan laporan kas operasional bulan ini di portal resmi. Jamaah dapat melihat total pemasukan, pengeluaran, dan saldo akhir melalui menu Laporan Kas.\n\nKami mengucapkan terima kasih atas kepercayaan dan dukungan para donatur.",
                IsPublished = true,
                CreatedAt = now.AddDays(-1),
                UpdatedAt = now.AddDays(-1)
            },
            new Berita
            {
                Judul = "Program Jumat Berkah Kembali Digelar",
                Ringkasan = "Penyaluran makanan dan paket sembako untuk warga sekitar masjid.",
                Isi = "Program sosial Jumat Berkah & Dhuafa kembali dilaksanakan. Relawan DKM menyalurkan makanan siap saji dan paket sembako kepada warga yang membutuhkan di sekitar lingkungan masjid.\n\nBagi yang ingin berpartisipasi dapat menghubungi pengurus atau menyalurkan infaq melalui rekening resmi.",
                IsPublished = true,
                CreatedAt = now,
                UpdatedAt = now
            });

        db.Menus.AddRange(
            new Menu { Judul = "Beranda", Url = "/#beranda", Tipe = MenuTypes.Public, Urutan = 1, IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Menu { Judul = "Jadwal Shalat", Url = "/#jadwal", Tipe = MenuTypes.Public, Urutan = 2, IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Menu { Judul = "Program & Kajian", Url = "/#kegiatan", Tipe = MenuTypes.Public, Urutan = 3, IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Menu { Judul = "Laporan Kas", Url = "/#keuangan", Tipe = MenuTypes.Public, Urutan = 4, IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Menu { Judul = "Portal", Url = "/Portal", Tipe = MenuTypes.Public, Urutan = 5, IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Menu { Judul = "Kepengurusan", Url = "/#kepengurusan", Tipe = MenuTypes.Public, Urutan = 6, IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Menu { Judul = "Dashboard", Url = "/Admin", Tipe = MenuTypes.Admin, Urutan = 1, Icon = "home", IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Menu { Judul = "Mode Display TV", Url = "/display", Tipe = MenuTypes.Admin, Urutan = 2, Icon = "tv", IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Menu { Judul = "Pengaturan Situs", Url = "/Admin/SiteSettings", Tipe = MenuTypes.Admin, Urutan = 3, Icon = "settings", IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Menu { Judul = "Hero", Url = "/Admin/Hero", Tipe = MenuTypes.Admin, Urutan = 4, Icon = "image", IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Menu { Judul = "Program", Url = "/Admin/Programs", Tipe = MenuTypes.Admin, Urutan = 5, Icon = "calendar", IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Menu { Judul = "Portal Berita", Url = "/Admin/Berita", Tipe = MenuTypes.Admin, Urutan = 6, Icon = "news", IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Menu { Judul = "Laporan Kas", Url = "/Admin/LaporanKas", Tipe = MenuTypes.Admin, Urutan = 7, Icon = "cash", IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Menu { Judul = "Detail Kas", Url = "/Admin/KasDetail", Tipe = MenuTypes.Admin, Urutan = 8, Icon = "list", IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Menu { Judul = "Rekening Donasi", Url = "/Admin/Rekening", Tipe = MenuTypes.Admin, Urutan = 9, Icon = "bank", IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Menu { Judul = "Pengaturan Donasi", Url = "/Admin/Donasi", Tipe = MenuTypes.Admin, Urutan = 10, Icon = "heart", IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Menu { Judul = "Menu", Url = "/Admin/Menus", Tipe = MenuTypes.Admin, Urutan = 11, Icon = "menu", IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Menu { Judul = "Bazar Toko", Url = "/Admin/Shops", Tipe = MenuTypes.Admin, Urutan = 12, Icon = "shop", IsActive = true, CreatedAt = now, UpdatedAt = now },
            new Menu { Judul = "Pengguna", Url = "/Admin/Users", Tipe = MenuTypes.Admin, Urutan = 13, Icon = "users", IsActive = true, CreatedAt = now, UpdatedAt = now }
        );

        await db.SaveChangesAsync();
        await SeedBazarAsync(db);
    }

    /// <summary>Seed bazar sample + pastikan menu admin Bazar ada (aman untuk DB yang sudah ada).</summary>
    public static async Task SeedBazarAsync(AppDbContext db)
    {
        var now = DateTimeOffset.UtcNow;

        if (!await db.Menus.AnyAsync(m => m.Url == "/Admin/Shops"))
        {
            var maxUrutan = await db.Menus.Where(m => m.Tipe == MenuTypes.Admin).MaxAsync(m => (int?)m.Urutan) ?? 0;
            db.Menus.Add(new Menu
            {
                Judul = "Bazar Toko",
                Url = "/Admin/Shops",
                Tipe = MenuTypes.Admin,
                Urutan = maxUrutan + 1,
                Icon = "shop",
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            });
            await db.SaveChangesAsync();
        }

        if (await db.AppUsers.AnyAsync())
            return;

        var seller = new AppUser
        {
            Username = "penjual1",
            Email = "penjual1@alriwaf.local",
            EmailVerified = true,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Seller@123"),
            NamaLengkap = "Ahmad Penjual",
            Telepon = "081234567890",
            Role = AppUserRoles.Seller,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };
        var buyer = new AppUser
        {
            Username = "pembeli1",
            Email = "pembeli1@alriwaf.local",
            EmailVerified = true,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword("Buyer@123"),
            NamaLengkap = "Budi Pembeli",
            Telepon = "081298765432",
            Role = AppUserRoles.Buyer,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        };
        db.AppUsers.AddRange(seller, buyer);
        await db.SaveChangesAsync();

        var shop = new Shop
        {
            OwnerUserId = seller.Id,
            NamaToko = "Warung Berkah Al-Ikhlas",
            Deskripsi = "Sembako, makanan ringan, dan kebutuhan harian jamaah. COD sekitar masjid.",
            Alamat = "Jl. Kebayoran Baru No. 45, dekat Masjid Al-Ikhlas",
            Latitude = -6.2431,
            Longitude = 106.8025,
            Status = ShopStatuses.Approved,
            CreatedAt = now,
            UpdatedAt = now
        };
        db.Shops.Add(shop);
        await db.SaveChangesAsync();

        var products = new[]
        {
            new Product
            {
                ShopId = shop.Id,
                Nama = "Paket Sembako Hemat",
                Deskripsi = "Beras 5kg, minyak 1L, gula 1kg.",
                Harga = 125000,
                Stok = 20,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new Product
            {
                ShopId = shop.Id,
                Nama = "Air Mineral Galon",
                Deskripsi = "Galon isi ulang bersih.",
                Harga = 18000,
                Stok = 50,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            },
            new Product
            {
                ShopId = shop.Id,
                Nama = "Kurma Madinah 500g",
                Deskripsi = "Kurma premium untuk berbuka.",
                Harga = 65000,
                Stok = 30,
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            }
        };
        db.Products.AddRange(products);
        await db.SaveChangesAsync();

        foreach (var p in products)
        {
            db.StockMovements.Add(new StockMovement
            {
                ProductId = p.Id,
                ShopId = shop.Id,
                Tipe = StockMovementTypes.In,
                Qty = p.Stok,
                Note = "Stok awal seed",
                CreatedAt = now
            });
        }
        await db.SaveChangesAsync();
    }

    public static async Task SeedPpobAsync(AppDbContext db)
    {
        var now = DateTimeOffset.UtcNow;

        if (!await db.Menus.AnyAsync(m => m.Url == "/Admin/Ppob"))
        {
            var maxUrutan = await db.Menus.Where(m => m.Tipe == MenuTypes.Admin).MaxAsync(m => (int?)m.Urutan) ?? 0;
            db.Menus.Add(new Menu
            {
                Judul = "PPOB Token PLN",
                Url = "/Admin/Ppob",
                Tipe = MenuTypes.Admin,
                Urutan = maxUrutan + 1,
                Icon = "bolt",
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            });
            await db.SaveChangesAsync();
        }

        if (await db.PpobProducts.AnyAsync())
            return;

        // Stub SKU — ganti buyer_sku_code sesuai Digiflazz production
        var products = new[]
        {
            (20_000, "pln20", 20_500m, 22_000m),
            (50_000, "pln50", 50_500m, 52_500m),
            (100_000, "pln100", 100_500m, 103_000m),
            (200_000, "pln200", 200_500m, 204_000m),
            (500_000, "pln500", 500_500m, 505_000m),
        };

        foreach (var (nominal, sku, cost, sell) in products)
        {
            db.PpobProducts.Add(new PpobProduct
            {
                Category = PpobCategories.TokenPln,
                Brand = "PLN",
                BuyerSkuCode = sku,
                Name = $"Token PLN Rp{nominal:N0}",
                Nominal = nominal,
                CostPrice = cost,
                SellPrice = sell,
                Provider = PpobProviders.Stub,
                IsActive = true,
                UpdatedAt = now
            });
        }
        await db.SaveChangesAsync();
    }

    public static async Task SeedRideAsync(AppDbContext db)
    {
        var now = DateTimeOffset.UtcNow;

        if (!await db.Menus.AnyAsync(m => m.Url == "/Admin/Ride"))
        {
            var maxUrutan = await db.Menus.Where(m => m.Tipe == MenuTypes.Admin).MaxAsync(m => (int?)m.Urutan) ?? 0;
            db.Menus.Add(new Menu
            {
                Judul = "Ojek Driver & Tarif",
                Url = "/Admin/Ride",
                Tipe = MenuTypes.Admin,
                Urutan = maxUrutan + 1,
                Icon = "bike",
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            });
            await db.SaveChangesAsync();
        }

        if (!await db.Menus.AnyAsync(m => m.Url == "/Admin/Ride/Playback"))
        {
            var maxUrutan = await db.Menus.Where(m => m.Tipe == MenuTypes.Admin).MaxAsync(m => (int?)m.Urutan) ?? 0;
            db.Menus.Add(new Menu
            {
                Judul = "Playback Ojek",
                Url = "/Admin/Ride/Playback",
                Tipe = MenuTypes.Admin,
                Urutan = maxUrutan + 1,
                Icon = "map",
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            });
            await db.SaveChangesAsync();
        }

        if (!await db.RideFareRules.AnyAsync())
        {
            db.RideFareRules.Add(new RideFareRule
            {
                Name = "Default",
                BaseFare = 8000,
                PerKm = 3500,
                MinFare = 10000,
                MatchRadiusMinMeters = 200,
                MatchRadiusMaxMeters = 300,
                MatchRadiusMeters = 250,
                IsActive = true,
                UpdatedAt = now
            });
            await db.SaveChangesAsync();
        }

        // Driver seed untuk uji ojek (username penjual1) — dipakai DevAutoAssign
        var driverUser = await db.AppUsers.FirstOrDefaultAsync(u => u.Username == "penjual1");
        if (driverUser is not null && !await db.DriverProfiles.AnyAsync(d => d.AppUserId == driverUser.Id))
        {
            if (!await db.UserProfiles.AnyAsync(p => p.AppUserId == driverUser.Id))
            {
                db.UserProfiles.Add(new UserProfile
                {
                    AppUserId = driverUser.Id,
                    FotoProfilFile = null,
                    FotoKtpFile = "dev-ktp.png",
                    TanggalLahir = new DateOnly(1990, 5, 15),
                    AlamatKtp = "Jl. Kebayoran Baru, Jakarta Selatan",
                    JenisKelamin = JenisKelaminValues.LakiLaki,
                    ProfileCompletedAt = now,
                    UpdatedAt = now
                });
            }

            db.DriverProfiles.Add(new DriverProfile
            {
                AppUserId = driverUser.Id,
                Status = DriverStatuses.Approved,
                ApprovedAt = now,
                CreatedAt = now,
                UpdatedAt = now
            });
            db.DriverVehicles.Add(new DriverVehicle
            {
                AppUserId = driverUser.Id,
                Jenis = VehicleJenis.Motor,
                NomorPolisi = "B 1234 DEV",
                Merk = "Honda",
                Tipe = "Vario",
                Warna = "Hitam",
                Tahun = 2022,
                UpdatedAt = now
            });
            db.DriverPresences.Add(new DriverPresence
            {
                AppUserId = driverUser.Id,
                IsOnline = true,
                Latitude = -6.2431,
                Longitude = 106.8025,
                UpdatedAt = now
            });
            await db.SaveChangesAsync();
        }
    }

    public static async Task SeedJumatPetugasAsync(AppDbContext db)
    {
        var now = DateTimeOffset.UtcNow;
        if (!await db.Menus.AnyAsync(m => m.Url == "/Admin/JumatPetugas"))
        {
            var maxUrutan = await db.Menus.Where(m => m.Tipe == MenuTypes.Admin).MaxAsync(m => (int?)m.Urutan) ?? 0;
            db.Menus.Add(new Menu
            {
                Judul = "Petugas Jumat",
                Url = "/Admin/JumatPetugas",
                Tipe = MenuTypes.Admin,
                Urutan = maxUrutan + 1,
                Icon = "users",
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            });
            await db.SaveChangesAsync();
        }

        // Bulk jadwal imam Jumat: 14 Agu 2026 s/d akhir Des 2026
        // Bilal/Muadzin tetap; imam berputar.
        const string bilal = "Bpk Amit";
        const string muadzin = "Bpk Pupu";
        const string catatan = "Selamat menunaikan ibadah sholat jum'at";
        string[] imams =
        [
            "Bpk Adam Sumarna, S.Kom",
            "Azwar Anas",
            "Bpk H. Ade Anwar, S.Ag",
            "Bpk Malik Sudrajat, S.Pd.I",
            "Bpk Asep Suhendar, S.Pd.I",
            "Bpk Ustadz Makmur"
        ];

        var start = new DateOnly(2026, 8, 14);
        var end = new DateOnly(2026, 12, 25);
        var fridays = new List<DateOnly>();
        for (var d = start; d <= end; d = d.AddDays(1))
        {
            if (d.DayOfWeek == DayOfWeek.Friday)
                fridays.Add(d);
        }

        var existing = await db.JumatPetugas
            .Where(x => x.Tanggal >= start && x.Tanggal <= end)
            .ToDictionaryAsync(x => x.Tanggal);

        var changed = false;
        for (var i = 0; i < fridays.Count; i++)
        {
            var tgl = fridays[i];
            if (existing.ContainsKey(tgl))
                continue; // jangan timpa Catatan/Imam yang sudah diubah di Admin

            var imam = imams[i % imams.Length];
            db.JumatPetugas.Add(new JumatPetugas
            {
                Tanggal = tgl,
                Imam = imam,
                Bilal = bilal,
                Muadzin = muadzin,
                Catatan = catatan,
                CreatedAt = now,
                UpdatedAt = now
            });
            changed = true;
        }

        if (changed)
            await db.SaveChangesAsync();
    }

    public static async Task SeedKepengurusanMenuAsync(AppDbContext db)
    {
        var now = DateTimeOffset.UtcNow;
        if (await db.Menus.AnyAsync(m =>
                m.Tipe == MenuTypes.Public &&
                (m.Judul == "Kepengurusan" || m.Url.Contains("#kepengurusan"))))
            return;

        var portalUrutan = await db.Menus.AsNoTracking()
            .Where(m => m.Tipe == MenuTypes.Public && m.Url == "/Portal")
            .Select(m => (int?)m.Urutan)
            .FirstOrDefaultAsync() ?? 5;

        db.Menus.Add(new Menu
        {
            Judul = "Kepengurusan",
            Url = "/#kepengurusan",
            Tipe = MenuTypes.Public,
            Urutan = portalUrutan + 1,
            IsActive = true,
            CreatedAt = now,
            UpdatedAt = now
        });
        await db.SaveChangesAsync();
    }

    /// <summary>Isi default SEO jika kolom masih kosong (instalasi lama).</summary>
    public static async Task SeedSeoDefaultsAsync(AppDbContext db)
    {
        var setting = await db.SiteSettings.FirstOrDefaultAsync();
        if (setting is null) return;

        var changed = false;
        if (string.IsNullOrWhiteSpace(setting.SeoTitle))
        {
            setting.SeoTitle = string.IsNullOrWhiteSpace(setting.Tagline)
                ? setting.NamaMasjid
                : $"{setting.NamaMasjid} - {setting.Tagline} | Portal Resmi";
            changed = true;
        }
        if (string.IsNullOrWhiteSpace(setting.SeoDescription))
        {
            setting.SeoDescription = string.IsNullOrWhiteSpace(setting.DeskripsiFooter)
                ? $"Portal resmi {setting.NamaMasjid}: jadwal shalat, berita, dan informasi jamaah."
                : setting.DeskripsiFooter.Length > 160
                    ? setting.DeskripsiFooter[..157] + "…"
                    : setting.DeskripsiFooter;
            changed = true;
        }
        if (string.IsNullOrWhiteSpace(setting.SeoKeywords))
        {
            setting.SeoKeywords = $"masjid, {setting.NamaMasjid}, jadwal shalat, donasi, portal masjid";
            changed = true;
        }

        if (!changed) return;
        setting.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
    }

    /// <summary>Pastikan branding = Jami Royyuf / Masjid Jami Ciomas Hills.</summary>
    public static async Task SeedSiteBrandingAsync(AppDbContext db)
    {
        const string nama = "Jami Royyuf";
        const string tagline = "Masjid Jami Ciomas Hills";
        var now = DateTimeOffset.UtcNow;

        var setting = await db.SiteSettings.FirstOrDefaultAsync();
        if (setting is null)
        {
            db.SiteSettings.Add(new SiteSetting
            {
                NamaMasjid = nama,
                Tagline = tagline,
                Alamat = "Ciomas Hills, Bogor",
                Telepon = "",
                DeskripsiFooter = "Wadah silaturahmi, pusat keagamaan, dan pemberdayaan sosial ekonomi umat islam. Memakmurkan dan dimakmurkan oleh jamaah.",
                LayananPengurus = "Menerima Konsultasi Syariah, Bimbingan Zakat, Mualaf, serta Pengurusan Jenazah 24 Jam.",
                CopyrightText = "© 2026 DKM Jami Royyuf · Masjid Jami Ciomas Hills. Seluruh Hak Cipta Dilindungi.",
                KotaShalat = "Bogor",
                NegaraShalat = "Indonesia",
                SeoTitle = "Jami Royyuf - Masjid Jami Ciomas Hills | Portal Resmi",
                SeoDescription = "Portal resmi Jami Royyuf (Masjid Jami Ciomas Hills): jadwal shalat, berita, donasi, dan informasi kegiatan jamaah.",
                SeoKeywords = "masjid, jami royyuf, ciomas hills, jadwal shalat, donasi, portal masjid",
                UpdatedAt = now
            });
            await db.SaveChangesAsync();
            return;
        }

        var changed = false;

        if (!string.Equals(setting.NamaMasjid, nama, StringComparison.Ordinal)
            || setting.NamaMasjid.Contains("Arroyuf", StringComparison.OrdinalIgnoreCase))
        {
            setting.NamaMasjid = nama;
            changed = true;
        }
        if (!string.Equals(setting.Tagline, tagline, StringComparison.Ordinal))
        {
            setting.Tagline = tagline;
            changed = true;
        }
        if (string.IsNullOrWhiteSpace(setting.Alamat)
            || setting.Alamat.Contains("Kebayoran", StringComparison.OrdinalIgnoreCase)
            || setting.Alamat.Contains("Database belum", StringComparison.OrdinalIgnoreCase))
        {
            setting.Alamat = "Ciomas Hills, Bogor";
            changed = true;
        }
        if (string.Equals(setting.KotaShalat, "Jakarta", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(setting.KotaShalat))
        {
            setting.KotaShalat = "Bogor";
            changed = true;
        }

        if (setting.CopyrightText.Contains("Ikhlas", StringComparison.OrdinalIgnoreCase)
            || setting.CopyrightText.Contains("Arroyuf", StringComparison.OrdinalIgnoreCase)
            || string.IsNullOrWhiteSpace(setting.CopyrightText))
        {
            setting.CopyrightText = "© 2026 DKM Jami Royyuf · Masjid Jami Ciomas Hills. Seluruh Hak Cipta Dilindungi.";
            changed = true;
        }
        if (string.IsNullOrWhiteSpace(setting.SeoTitle)
            || setting.SeoTitle.Contains("IKHLAS", StringComparison.OrdinalIgnoreCase)
            || setting.SeoTitle.Contains("Arroyuf", StringComparison.OrdinalIgnoreCase)
            || !setting.SeoTitle.Contains("Ciomas", StringComparison.OrdinalIgnoreCase))
        {
            setting.SeoTitle = "Jami Royyuf - Masjid Jami Ciomas Hills | Portal Resmi";
            changed = true;
        }
        if (string.IsNullOrWhiteSpace(setting.SeoDescription)
            || setting.SeoDescription.Contains("Ikhlas", StringComparison.OrdinalIgnoreCase)
            || setting.SeoDescription.Contains("Arroyuf", StringComparison.OrdinalIgnoreCase)
            || !setting.SeoDescription.Contains("Ciomas", StringComparison.OrdinalIgnoreCase))
        {
            setting.SeoDescription = "Portal resmi Jami Royyuf (Masjid Jami Ciomas Hills): jadwal shalat, berita, donasi, dan informasi kegiatan jamaah.";
            changed = true;
        }
        if (string.IsNullOrWhiteSpace(setting.SeoKeywords)
            || setting.SeoKeywords.Contains("ikhlas", StringComparison.OrdinalIgnoreCase)
            || setting.SeoKeywords.Contains("arroyuf", StringComparison.OrdinalIgnoreCase)
            || setting.SeoKeywords.Contains("Arroyuf", StringComparison.OrdinalIgnoreCase)
            || !setting.SeoKeywords.Contains("ciomas", StringComparison.OrdinalIgnoreCase)
            || !setting.SeoKeywords.Contains("jami royyuf", StringComparison.OrdinalIgnoreCase))
        {
            setting.SeoKeywords = "masjid, jami royyuf, ciomas hills, jadwal shalat, donasi, portal masjid";
            changed = true;
        }

        if (!changed) return;
        setting.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
    }

    public static async Task SeedAdzanSoundsAsync(AppDbContext db)
    {
        var now = DateTimeOffset.UtcNow;

        if (!await db.Menus.AnyAsync(m => m.Url == "/Admin/AdzanSound"))
        {
            var maxUrutan = await db.Menus.Where(m => m.Tipe == MenuTypes.Admin).MaxAsync(m => (int?)m.Urutan) ?? 0;
            db.Menus.Add(new Menu
            {
                Judul = "Suara Adzan",
                Url = "/Admin/AdzanSound",
                Tipe = MenuTypes.Admin,
                Urutan = maxUrutan + 1,
                Icon = "volume",
                IsActive = true,
                CreatedAt = now,
                UpdatedAt = now
            });
            await db.SaveChangesAsync();
        }

        if (!await db.AdzanSounds.AnyAsync())
        {
            db.AdzanSounds.Add(new AdzanSound
            {
                Nama = "Alarm Adzan Default",
                SourcePath = "/sounds/alarm_adzan.mp3",
                IsEnabled = true,
                CreatedAt = now,
                UpdatedAt = now
            });
            await db.SaveChangesAsync();
        }
    }
}
