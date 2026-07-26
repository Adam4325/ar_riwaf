import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:intl/intl.dart';

import '../../core/api_client.dart';
import '../../core/format.dart';
import '../../core/theme.dart';
import 'home_favorites.dart';

final homeProvider = FutureProvider<Map<String, dynamic>>((ref) async {
  final res = await ref.watch(dioProvider).get('/api/public/home');
  return Map<String, dynamic>.from(res.data as Map);
});

final prayerProvider = FutureProvider.family<Map<String, String>, ({String city, String country})>((ref, loc) async {
  final dio = Dio(BaseOptions(connectTimeout: const Duration(seconds: 12)));
  final res = await dio.get(
    'https://api.aladhan.com/v1/timingsByCity',
    queryParameters: {
      'city': loc.city,
      'country': loc.country,
      'method': 20,
    },
  );
  final timings = Map<String, dynamic>.from(res.data['data']['timings'] as Map);
  String t(String key) => (timings[key]?.toString() ?? '--:--').split(' ').first;
  return {
    'Subuh': t('Fajr'),
    'Dzuhur': t('Dhuhr'),
    'Ashar': t('Asr'),
    'Maghrib': t('Maghrib'),
    'Isya': t('Isha'),
  };
});

class HomeScreen extends ConsumerStatefulWidget {
  const HomeScreen({super.key});

  @override
  ConsumerState<HomeScreen> createState() => _HomeScreenState();
}

class _HomeScreenState extends ConsumerState<HomeScreen> {
  final _scroll = ScrollController();
  final _donasiKey = GlobalKey();

  void _scrollToDonasi() {
    final ctx = _donasiKey.currentContext;
    if (ctx != null) {
      Scrollable.ensureVisible(ctx, duration: const Duration(milliseconds: 450), curve: Curves.easeOutCubic);
    }
  }

  @override
  void dispose() {
    _scroll.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final home = ref.watch(homeProvider);

    return home.when(
      loading: () => const Scaffold(
        backgroundColor: Color(0xFFF4F6F5),
        body: Center(
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              Text('AL-RIWAF', style: TextStyle(fontSize: 28, fontWeight: FontWeight.w800, color: AppColors.emerald)),
              SizedBox(height: 16),
              CircularProgressIndicator(color: AppColors.emerald),
              SizedBox(height: 12),
              Text('Memuat beranda…', style: TextStyle(color: AppColors.muted)),
            ],
          ),
        ),
      ),
      error: (e, _) => Scaffold(
        backgroundColor: const Color(0xFFF4F6F5),
        body: ListView(
          children: [
            const SizedBox(height: 100),
            const Text(
              'AL-RIWAF',
              textAlign: TextAlign.center,
              style: TextStyle(fontSize: 28, fontWeight: FontWeight.w800, color: AppColors.emerald),
            ),
            Padding(
              padding: const EdgeInsets.all(24),
              child: Text('Gagal memuat beranda.\n$e', textAlign: TextAlign.center),
            ),
            Center(
              child: FilledButton(
                onPressed: () => ref.invalidate(homeProvider),
                child: const Text('Coba lagi'),
              ),
            ),
          ],
        ),
      ),
      data: (data) {
        final setting = data['setting'] as Map<String, dynamic>? ?? {};
        final programs = (data['programs'] as List?) ?? [];
        final kas = data['laporanKas'] as Map<String, dynamic>?;
        final donasi = data['donasi'] as Map<String, dynamic>?;
        final rekening = (data['rekening'] as List?) ?? [];

        final nama = setting['namaMasjid']?.toString() ?? 'AL-RIWAF';
        final tagline = setting['tagline']?.toString() ?? 'Masjid';
        final city = setting['kotaShalat']?.toString() ?? 'Jakarta';
        final country = setting['negaraShalat']?.toString() ?? 'Indonesia';

        return RefreshIndicator(
          color: AppColors.emerald,
          onRefresh: () async {
            ref.invalidate(homeProvider);
            ref.invalidate(prayerProvider((city: city, country: country)));
          },
          child: CustomScrollView(
            controller: _scroll,
            physics: const AlwaysScrollableScrollPhysics(),
            slivers: [
              SliverToBoxAdapter(
                child: _HomeHero(
                  nama: nama,
                  tagline: tagline,
                  onCta1: () => _scroll.animateTo(280, duration: const Duration(milliseconds: 400), curve: Curves.easeOut),
                  onCta2: _scrollToDonasi,
                ),
              ),
              SliverToBoxAdapter(
                child: Padding(
                  padding: const EdgeInsets.fromLTRB(16, 20, 16, 8),
                  child: _PrayerBlock(
                    city: city,
                    country: country,
                    prayerAsync: ref.watch(prayerProvider((city: city, country: country))),
                  ),
                ),
              ),
              SliverToBoxAdapter(
                child: Padding(
                  padding: const EdgeInsets.fromLTRB(16, 12, 16, 8),
                  child: _QuickActions(
                    onPortal: () => context.push('/portal'),
                    onKas: () => context.push('/kas'),
                    onBazar: () => context.go('/bazar'),
                    onRide: () => context.push('/ojek'),
                    onMore: () => context.pushNamed('more'),
                  ),
                ),
              ),
              const SliverToBoxAdapter(
                child: Padding(
                  padding: EdgeInsets.fromLTRB(16, 8, 16, 8),
                  child: HomeFavoritesSection(),
                ),
              ),
              SliverToBoxAdapter(child: _ProgramsSection(programs: programs)),
              SliverToBoxAdapter(child: _KasSection(kas: kas, onDetail: () => context.push('/kas'))),
              SliverToBoxAdapter(
                child: KeyedSubtree(
                  key: _donasiKey,
                  child: _DonasiSection(donasi: donasi, rekening: rekening),
                ),
              ),
              const SliverToBoxAdapter(child: SizedBox(height: 110)),
            ],
          ),
        );
      },
    );
  }
}

class _HomeHero extends StatelessWidget {
  const _HomeHero({
    required this.nama,
    required this.tagline,
    required this.onCta1,
    required this.onCta2,
  });
  final String nama;
  final String tagline;
  final VoidCallback onCta1;
  final VoidCallback onCta2;

  @override
  Widget build(BuildContext context) {
    return Container(
      width: double.infinity,
      decoration: const BoxDecoration(
        image: DecorationImage(
          image: AssetImage('assets/images/hero_masjid.png'),
          fit: BoxFit.cover,
          alignment: Alignment(0.15, 0),
        ),
      ),
      child: Container(
        padding: EdgeInsets.fromLTRB(20, MediaQuery.paddingOf(context).top + 28, 20, 28),
        decoration: BoxDecoration(
          gradient: LinearGradient(
            colors: [
              const Color(0xFF062E22).withValues(alpha: 0.82),
              AppColors.emeraldDeep.withValues(alpha: 0.72),
              AppColors.emerald.withValues(alpha: 0.78),
            ],
            begin: Alignment.topLeft,
            end: Alignment.bottomRight,
          ),
        ),
        child: Column(
          children: [
            Text(
              nama,
              textAlign: TextAlign.center,
              style: const TextStyle(
                color: Colors.white,
                fontSize: 28,
                fontWeight: FontWeight.w900,
                letterSpacing: 0.4,
                height: 1.15,
                shadows: [Shadow(blurRadius: 12, color: Colors.black45)],
              ),
            ),
            const SizedBox(height: 6),
            Text(
              tagline,
              textAlign: TextAlign.center,
              style: TextStyle(
                color: Colors.white.withValues(alpha: 0.9),
                fontSize: 15,
                fontWeight: FontWeight.w500,
                shadows: const [Shadow(blurRadius: 8, color: Colors.black38)],
              ),
            ),
            const SizedBox(height: 22),
            Row(
              children: [
                Expanded(
                  child: FilledButton(
                    style: FilledButton.styleFrom(
                      backgroundColor: Colors.white,
                      foregroundColor: AppColors.emeraldDeep,
                      padding: const EdgeInsets.symmetric(vertical: 14, horizontal: 8),
                    ),
                    onPressed: onCta1,
                    child: const Text('Lihat Waktu Shalat', textAlign: TextAlign.center),
                  ),
                ),
                const SizedBox(width: 10),
                Expanded(
                  child: OutlinedButton(
                    style: OutlinedButton.styleFrom(
                      foregroundColor: Colors.white,
                      side: const BorderSide(color: Colors.white70),
                      backgroundColor: Colors.black.withValues(alpha: 0.12),
                      padding: const EdgeInsets.symmetric(vertical: 14, horizontal: 8),
                    ),
                    onPressed: onCta2,
                    child: const Text('Salurkan Infaq', textAlign: TextAlign.center),
                  ),
                ),
              ],
            ),
          ],
        ),
      ),
    );
  }
}

class _PrayerBlock extends StatelessWidget {
  const _PrayerBlock({required this.city, required this.country, required this.prayerAsync});
  final String city;
  final String country;
  final AsyncValue<Map<String, String>> prayerAsync;

  @override
  Widget build(BuildContext context) {
    return Material(
      color: Colors.white,
      elevation: 6,
      shadowColor: Colors.black12,
      borderRadius: BorderRadius.circular(20),
      child: Padding(
        padding: const EdgeInsets.fromLTRB(18, 20, 18, 20),
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            Text(
              'Jadwal Shalat Hari Ini',
              style: Theme.of(context).textTheme.titleMedium?.copyWith(fontWeight: FontWeight.w800),
            ),
            const SizedBox(height: 4),
            Text(
              '$city & sekitarnya · Realtime',
              style: const TextStyle(color: AppColors.muted, fontSize: 12),
            ),
            const SizedBox(height: 18),
            prayerAsync.when(
              loading: () => const Center(
                child: Padding(
                  padding: EdgeInsets.all(16),
                  child: CircularProgressIndicator(strokeWidth: 2, color: AppColors.emerald),
                ),
              ),
              error: (_, _) => const Text('Jadwal belum tersedia', style: TextStyle(color: AppColors.muted)),
              data: (times) {
                final entries = times.entries.toList();
                return LayoutBuilder(
                  builder: (context, constraints) {
                    final w = constraints.maxWidth;
                    if (!w.isFinite || w <= 0) {
                      return const SizedBox(height: 96);
                    }
                    return GridView.builder(
                      shrinkWrap: true,
                      physics: const NeverScrollableScrollPhysics(),
                      itemCount: entries.length,
                      gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(
                        crossAxisCount: 3,
                        mainAxisSpacing: 12,
                        crossAxisSpacing: 12,
                        childAspectRatio: 1.05,
                      ),
                      itemBuilder: (context, i) {
                        final e = entries[i];
                        return Container(
                          padding: const EdgeInsets.symmetric(vertical: 12, horizontal: 6),
                          decoration: BoxDecoration(
                            color: const Color(0xFFF6F8F7),
                            borderRadius: BorderRadius.circular(14),
                            border: Border.all(color: const Color(0xFFE6EEE9)),
                          ),
                          child: Column(
                            mainAxisAlignment: MainAxisAlignment.center,
                            children: [
                              Text(
                                e.key.toUpperCase(),
                                style: const TextStyle(
                                  fontSize: 10,
                                  fontWeight: FontWeight.w700,
                                  color: AppColors.muted,
                                  letterSpacing: 0.4,
                                ),
                              ),
                              const SizedBox(height: 6),
                              Text(e.value, style: const TextStyle(fontSize: 18, fontWeight: FontWeight.w800)),
                            ],
                          ),
                        );
                      },
                    );
                  },
                );
              },
            ),
          ],
        ),
      ),
    );
  }
}

class _QuickActions extends StatelessWidget {
  const _QuickActions({
    required this.onPortal,
    required this.onKas,
    required this.onBazar,
    required this.onRide,
    required this.onMore,
  });
  final VoidCallback onPortal;
  final VoidCallback onKas;
  final VoidCallback onBazar;
  final VoidCallback onRide;
  final VoidCallback onMore;

  @override
  Widget build(BuildContext context) {
    final items = [
      (Icons.newspaper_rounded, 'Portal', onPortal),
      (Icons.two_wheeler_rounded, 'Ojek', onRide),
      (Icons.storefront_rounded, 'Bazar', onBazar),
      (Icons.apps_rounded, 'More', onMore),
    ];
    return Row(
      children: items.map((item) {
        return Expanded(
          child: Padding(
            padding: const EdgeInsets.symmetric(horizontal: 4),
            child: Material(
              color: Colors.white,
              borderRadius: BorderRadius.circular(16),
              child: InkWell(
                borderRadius: BorderRadius.circular(16),
                onTap: item.$3,
                child: Padding(
                  padding: const EdgeInsets.symmetric(vertical: 14),
                  child: Column(
                    children: [
                      Container(
                        width: 42,
                        height: 42,
                        decoration: BoxDecoration(
                          color: const Color(0xFFE8F5EF),
                          borderRadius: BorderRadius.circular(12),
                        ),
                        child: Icon(item.$1, color: AppColors.emerald),
                      ),
                      const SizedBox(height: 8),
                      Text(item.$2, style: const TextStyle(fontWeight: FontWeight.w700, fontSize: 12)),
                    ],
                  ),
                ),
              ),
            ),
          ),
        );
      }).toList(),
    );
  }
}

class _ProgramsSection extends StatelessWidget {
  const _ProgramsSection({required this.programs});
  final List programs;

  @override
  Widget build(BuildContext context) {
    if (programs.isEmpty) return const SizedBox.shrink();
    return Padding(
      padding: const EdgeInsets.fromLTRB(16, 20, 16, 8),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          const Text('AGENDA KEMAKMURAN',
              style: TextStyle(fontSize: 11, fontWeight: FontWeight.w800, color: AppColors.emerald, letterSpacing: 0.8)),
          const SizedBox(height: 4),
          const Text('Program & Kajian Rutin', style: TextStyle(fontSize: 20, fontWeight: FontWeight.w800)),
          const SizedBox(height: 4),
          const Text('Mari ramaikan masjid dengan menuntut ilmu.', style: TextStyle(color: AppColors.muted, fontSize: 13)),
          const SizedBox(height: 14),
          ...programs.map((raw) {
            final p = raw as Map<String, dynamic>;
            return Container(
              margin: const EdgeInsets.only(bottom: 10),
              padding: const EdgeInsets.all(16),
              decoration: BoxDecoration(
                color: Colors.white,
                borderRadius: BorderRadius.circular(16),
                border: Border.all(color: const Color(0xFFE6EEE9)),
              ),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Container(
                    padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                    decoration: BoxDecoration(
                      color: const Color(0xFFE8F5EF),
                      borderRadius: BorderRadius.circular(6),
                    ),
                    child: Text(
                      (p['kategori']?.toString() ?? 'Program').toUpperCase(),
                      style: const TextStyle(fontSize: 10, fontWeight: FontWeight.w800, color: AppColors.emerald),
                    ),
                  ),
                  const SizedBox(height: 8),
                  Text(p['judul']?.toString() ?? '', style: const TextStyle(fontWeight: FontWeight.w800, fontSize: 16)),
                  const SizedBox(height: 6),
                  Text(p['deskripsi']?.toString() ?? '',
                      maxLines: 3,
                      overflow: TextOverflow.ellipsis,
                      style: const TextStyle(color: AppColors.muted, height: 1.4, fontSize: 13)),
                  const SizedBox(height: 10),
                  Row(
                    children: [
                      const Icon(Icons.schedule, size: 14, color: AppColors.muted),
                      const SizedBox(width: 4),
                      Expanded(child: Text(p['jadwal']?.toString() ?? '-', style: const TextStyle(fontSize: 12, color: AppColors.muted))),
                      Text(p['lokasi']?.toString() ?? '', style: const TextStyle(fontSize: 12, fontWeight: FontWeight.w700)),
                    ],
                  ),
                ],
              ),
            );
          }),
        ],
      ),
    );
  }
}

class _KasSection extends StatelessWidget {
  const _KasSection({required this.kas, required this.onDetail});
  final Map<String, dynamic>? kas;
  final VoidCallback onDetail;

  @override
  Widget build(BuildContext context) {
    final masuk = kas?['totalMasuk'] ?? 0;
    final keluar = kas?['totalKeluar'] ?? 0;
    final saldo = kas?['saldo'] ?? 0;
    final periode = kas == null
        ? ''
        : 'Periode ${kas!['periodeBulan']}/${kas!['periodeTahun']}';

    return Container(
      margin: const EdgeInsets.only(top: 12),
      padding: const EdgeInsets.fromLTRB(16, 22, 16, 22),
      color: const Color(0xFFEEF2F0),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Row(
            children: [
              Expanded(
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    const Text('AKUNTABILITAS',
                        style: TextStyle(fontSize: 11, fontWeight: FontWeight.w800, color: AppColors.emerald, letterSpacing: 0.8)),
                    const SizedBox(height: 4),
                    const Text('Laporan Kas Transparan', style: TextStyle(fontSize: 18, fontWeight: FontWeight.w800)),
                    if (periode.isNotEmpty)
                      Text(periode, style: const TextStyle(color: AppColors.muted, fontSize: 12)),
                  ],
                ),
              ),
              FilledButton(onPressed: onDetail, child: const Text('Detail')),
            ],
          ),
          const SizedBox(height: 14),
          _KasTile(label: 'Kas Masuk', value: formatRp(masuk as num), color: AppColors.emerald),
          const SizedBox(height: 8),
          _KasTile(label: 'Pengeluaran', value: formatRp(keluar as num), color: const Color(0xFFE11D48)),
          const SizedBox(height: 8),
          _KasTile(label: 'Saldo Akhir', value: formatRp(saldo as num), color: AppColors.ink),
        ],
      ),
    );
  }
}

class _KasTile extends StatelessWidget {
  const _KasTile({required this.label, required this.value, required this.color});
  final String label;
  final String value;
  final Color color;

  @override
  Widget build(BuildContext context) {
    return Container(
      width: double.infinity,
      padding: const EdgeInsets.all(16),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(14),
        border: Border.all(color: const Color(0xFFE0E7E3)),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(label.toUpperCase(),
              style: const TextStyle(fontSize: 11, fontWeight: FontWeight.w700, color: AppColors.muted, letterSpacing: 0.5)),
          const SizedBox(height: 6),
          Text(value, style: TextStyle(fontSize: 22, fontWeight: FontWeight.w900, color: color)),
        ],
      ),
    );
  }
}

class _DonasiSection extends StatelessWidget {
  const _DonasiSection({required this.donasi, required this.rekening});
  final Map<String, dynamic>? donasi;
  final List rekening;

  @override
  Widget build(BuildContext context) {
    final judul = donasi?['judul']?.toString() ?? 'Salurkan Infaq & Sedekah';
    final deskripsi = donasi?['deskripsi']?.toString() ?? '';

    return Padding(
      padding: const EdgeInsets.fromLTRB(16, 20, 16, 8),
      child: ClipRRect(
        borderRadius: BorderRadius.circular(22),
        child: Container(
          decoration: const BoxDecoration(
            image: DecorationImage(
              image: AssetImage('assets/images/hero_masjid.png'),
              fit: BoxFit.cover,
              alignment: Alignment(0.3, 0.2),
            ),
          ),
          child: Container(
            padding: const EdgeInsets.all(20),
            decoration: BoxDecoration(
              gradient: LinearGradient(
                colors: [
                  const Color(0xFF083526).withValues(alpha: 0.88),
                  AppColors.emeraldDeep.withValues(alpha: 0.84),
                ],
                begin: Alignment.topLeft,
                end: Alignment.bottomRight,
              ),
            ),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                const Text('INFAQ ONLINE',
                    style: TextStyle(color: AppColors.amber, fontSize: 11, fontWeight: FontWeight.w800, letterSpacing: 0.8)),
                const SizedBox(height: 8),
                Text(judul, style: const TextStyle(color: Colors.white, fontSize: 20, fontWeight: FontWeight.w800, height: 1.25)),
                if (deskripsi.isNotEmpty) ...[
                  const SizedBox(height: 8),
                  Text(deskripsi, style: TextStyle(color: Colors.white.withValues(alpha: 0.85), height: 1.4, fontSize: 13)),
                ],
                const SizedBox(height: 14),
                ...rekening.take(3).map((raw) {
                  final r = raw as Map<String, dynamic>;
                  return Container(
                    width: double.infinity,
                    margin: const EdgeInsets.only(bottom: 8),
                    padding: const EdgeInsets.all(12),
                    decoration: BoxDecoration(
                      color: Colors.white.withValues(alpha: 0.08),
                      borderRadius: BorderRadius.circular(12),
                      border: Border.all(color: Colors.white24),
                    ),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text(r['namaBank']?.toString() ?? '',
                            style: const TextStyle(color: Color(0xFFF6D56B), fontWeight: FontWeight.w700, fontSize: 12)),
                        Text(r['noRekening']?.toString() ?? '',
                            style: const TextStyle(color: Colors.white, fontWeight: FontWeight.w800, fontSize: 16)),
                        Text('a.n. ${r['atasNama'] ?? '-'}',
                            style: TextStyle(color: Colors.white.withValues(alpha: 0.75), fontSize: 12)),
                      ],
                    ),
                  );
                }),
                Text(
                  'Update ${DateFormat('dd MMM yyyy').format(DateTime.now())}',
                  style: TextStyle(color: Colors.white.withValues(alpha: 0.45), fontSize: 11),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
