import 'dart:async';

import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_map/flutter_map.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:geolocator/geolocator.dart';
import 'package:go_router/go_router.dart';
import 'package:latlong2/latlong.dart';

import '../../core/api_client.dart';
import '../../core/auth_state.dart';
import '../../core/config.dart';
import '../../core/format.dart';
import '../../core/map_tiles.dart';
import '../../core/theme.dart';
import 'nominatim.dart';
import 'ride_hub.dart';

class RideHomeScreen extends ConsumerStatefulWidget {
  const RideHomeScreen({super.key});

  @override
  ConsumerState<RideHomeScreen> createState() => _RideHomeScreenState();
}

class _RideHomeScreenState extends ConsumerState<RideHomeScreen> {
  bool _loading = true;

  @override
  void initState() {
    super.initState();
    _boot();
  }

  Future<void> _boot() async {
    final auth = ref.read(authProvider);
    if (!auth.isLoggedIn) {
      setState(() => _loading = false);
      return;
    }
    try {
      final res = await ref.read(dioProvider).get('/api/app/rides/active');
      final ride = res.data['ride'];
      if (ride != null && mounted) {
        final id = ride['id'] as int;
        context.go('/ojek-trip/$id');
        return;
      }
    } catch (_) {}
    if (mounted) setState(() => _loading = false);
  }

  @override
  Widget build(BuildContext context) {
    final auth = ref.watch(authProvider);
    return Scaffold(
      appBar: AppBar(
        title: const Text('Ojek Al-RIWAF'),
        actions: [
          IconButton(onPressed: () => context.push('/profile'), icon: const Icon(Icons.badge_outlined), tooltip: 'Profil KYC'),
          IconButton(onPressed: () => context.push('/ojek-driver'), icon: const Icon(Icons.two_wheeler), tooltip: 'Mode Driver'),
        ],
      ),
      body: !auth.isLoggedIn
          ? Center(child: FilledButton(onPressed: () => context.push('/login'), child: const Text('Login untuk pesan ojek')))
          : _loading
              ? const Center(child: CircularProgressIndicator())
              : const _PassengerBookPanel(),
    );
  }
}

class _PassengerBookPanel extends ConsumerStatefulWidget {
  const _PassengerBookPanel();

  @override
  ConsumerState<_PassengerBookPanel> createState() => _PassengerBookPanelState();
}

class _PassengerBookPanelState extends ConsumerState<_PassengerBookPanel> {
  final _search = TextEditingController();
  final _nominatim = NominatimService();
  List<NominatimPlace> _results = [];
  NominatimPlace? _dest;
  LatLng? _pickup;
  String _pickupLabel = 'Lokasi saya';
  Map<String, dynamic>? _quote;
  bool _busy = false;
  String? _error;
  Timer? _debounce;

  @override
  void initState() {
    super.initState();
    _locate();
  }

  @override
  void dispose() {
    _debounce?.cancel();
    _search.dispose();
    super.dispose();
  }

  Future<void> _locate() async {
    try {
      var perm = await Geolocator.checkPermission();
      if (perm == LocationPermission.denied) {
        perm = await Geolocator.requestPermission();
      }
      final pos = await Geolocator.getCurrentPosition();
      setState(() {
        _pickup = LatLng(pos.latitude, pos.longitude);
        _pickupLabel = 'Lokasi saya';
      });
    } catch (e) {
      setState(() => _error = 'Gagal ambil GPS: $e');
    }
  }

  void _onQuery(String q) {
    _debounce?.cancel();
    _debounce = Timer(const Duration(milliseconds: 500), () async {
      try {
        final list = await _nominatim.search(q);
        if (mounted) setState(() => _results = list);
      } catch (_) {}
    });
  }

  Future<void> _fetchQuote() async {
    if (_pickup == null || _dest == null) return;
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      final res = await ref.read(dioProvider).post('/api/app/rides/quote', data: {
        'pickupLat': _pickup!.latitude,
        'pickupLng': _pickup!.longitude,
        'destLat': _dest!.lat,
        'destLng': _dest!.lng,
      });
      setState(() => _quote = Map<String, dynamic>.from(res.data as Map));
    } on DioException catch (e) {
      setState(() => _error = e.response?.data?['message']?.toString() ?? e.message);
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _book() async {
    if (_pickup == null || _dest == null) return;
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      final res = await ref.read(dioProvider).post('/api/app/rides', data: {
        'pickupLat': _pickup!.latitude,
        'pickupLng': _pickup!.longitude,
        'pickupLabel': _pickupLabel,
        'destLat': _dest!.lat,
        'destLng': _dest!.lng,
        'destLabel': _dest!.displayName,
      });
      final ride = res.data['ride'];
      final id = ride['id'] as int;
      if (!mounted) return;
      context.push('/ojek-trip/$id');
    } on DioException catch (e) {
      final msg = e.response?.data?['message']?.toString() ?? e.message;
      setState(() => _error = msg);
      if (msg != null && msg.toLowerCase().contains('profil') && mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(
            content: Text(msg),
            action: SnackBarAction(label: 'Lengkapi', onPressed: () => context.push('/profile')),
          ),
        );
      }
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final center = _pickup ?? const LatLng(-6.2431, 106.8025);
    return Column(
      children: [
        Expanded(
          flex: 3,
          child: FlutterMap(
            options: MapOptions(initialCenter: center, initialZoom: 15),
            children: [
              AppMapTiles.layer(),
              if (_pickup != null)
                MarkerLayer(markers: [
                  Marker(point: _pickup!, width: 40, height: 40, child: const Icon(Icons.my_location, color: AppColors.emerald, size: 32)),
                ]),
              if (_dest != null)
                MarkerLayer(markers: [
                  Marker(point: LatLng(_dest!.lat, _dest!.lng), width: 40, height: 40, child: const Icon(Icons.place, color: Colors.red, size: 36)),
                ]),
            ],
          ),
        ),
        Expanded(
          flex: 2,
          child: Material(
            color: Colors.white,
            elevation: 8,
            child: ListView(
              padding: const EdgeInsets.all(16),
              children: [
                TextField(
                  controller: _search,
                  decoration: const InputDecoration(
                    labelText: 'Cari tujuan (OSM)',
                    prefixIcon: Icon(Icons.search),
                    border: OutlineInputBorder(),
                  ),
                  onChanged: _onQuery,
                ),
                ..._results.map((p) => ListTile(
                      dense: true,
                      leading: const Icon(Icons.place_outlined),
                      title: Text(p.displayName, maxLines: 2, overflow: TextOverflow.ellipsis, style: const TextStyle(fontSize: 13)),
                      onTap: () async {
                        setState(() {
                          _dest = p;
                          _results = [];
                          _search.text = p.displayName;
                        });
                        await _fetchQuote();
                      },
                    )),
                if (_quote != null) ...[
                  const SizedBox(height: 8),
                  Text('Jarak ${_quote!['distanceKm']} km · Estimasi ${formatRp((_quote!['fareAmount'] as num?) ?? 0)}',
                      style: const TextStyle(fontWeight: FontWeight.w700)),
                  Text('Radius matching ${_quote!['matchRadiusMeters']} m', style: const TextStyle(color: Colors.black54, fontSize: 12)),
                ],
                if (_error != null) Text(_error!, style: const TextStyle(color: Colors.red, fontSize: 12)),
                const SizedBox(height: 12),
                FilledButton(
                  onPressed: (_busy || _dest == null || _pickup == null) ? null : _book,
                  child: Text(_busy ? 'Memproses…' : 'Pesan ojek'),
                ),
              ],
            ),
          ),
        ),
      ],
    );
  }
}

class RideActiveScreen extends ConsumerStatefulWidget {
  const RideActiveScreen({super.key, required this.rideId});
  final int rideId;

  @override
  ConsumerState<RideActiveScreen> createState() => _RideActiveScreenState();
}

class _RideActiveScreenState extends ConsumerState<RideActiveScreen> {
  Map<String, dynamic>? _ride;
  LatLng? _driverPos;
  final _hub = RideHubClient();
  final _map = MapController();
  Timer? _poll;
  Timer? _sim;
  final _infakCtrl = TextEditingController(text: '1000');
  bool _busy = false;
  bool _photoBroken = false;

  @override
  void initState() {
    super.initState();
    _load();
    _connectHub();
    _poll = Timer.periodic(const Duration(seconds: 4), (_) => _load(silent: true));
    _sim = Timer.periodic(const Duration(seconds: 2), (_) => _devSimulate());
  }

  @override
  void dispose() {
    _poll?.cancel();
    _sim?.cancel();
    _hub.disconnect();
    _infakCtrl.dispose();
    super.dispose();
  }

  Future<void> _connectHub() async {
    final token = ref.read(authProvider).token;
    if (token == null) return;
    try {
      await _hub.connect(token);
      _hub.onEvent((event, args) {
        if (!mounted) return;
        if (event == 'DriverLocationPing' && args is List && args.isNotEmpty) {
          final m = Map<String, dynamic>.from(args.first as Map);
          final pos = LatLng((m['latitude'] as num).toDouble(), (m['longitude'] as num).toDouble());
          setState(() => _driverPos = pos);
          try {
            _map.move(pos, _map.camera.zoom);
          } catch (_) {}
        } else {
          _load(silent: true);
        }
      });
      await _hub.joinRide(widget.rideId);
    } catch (_) {}
  }

  Future<void> _devSimulate() async {
    final status = _ride?['status']?.toString();
    if (status == null || status == 'Searching' || status == 'Completed' || status == 'Cancelled') return;
    try {
      final res = await ref.read(dioProvider).post('/api/app/rides/${widget.rideId}/dev/simulate');
      final data = Map<String, dynamic>.from(res.data as Map);
      final ride = data['ride'];
      if (ride is Map && mounted) {
        setState(() {
          _ride = Map<String, dynamic>.from(ride);
          if (data['driverLat'] != null && data['driverLng'] != null) {
            _driverPos = LatLng((data['driverLat'] as num).toDouble(), (data['driverLng'] as num).toDouble());
          }
        });
        if (_driverPos != null) {
          try {
            _map.move(_driverPos!, _map.camera.zoom.clamp(13, 16));
          } catch (_) {}
        }
      }
    } catch (_) {
      // Bukan environment DEV / endpoint off — abaikan
    }
  }

  Future<void> _load({bool silent = false}) async {
    try {
      final res = await ref.read(dioProvider).get('/api/app/rides/${widget.rideId}');
      if (!mounted) return;
      final data = Map<String, dynamic>.from(res.data as Map);
      setState(() {
        _ride = data;
        _photoBroken = false;
        // Posisi awal driver dekat jemput jika belum ada ping
        if (_driverPos == null && data['driverId'] != null) {
          final plat = (data['pickupLat'] as num).toDouble();
          final plng = (data['pickupLng'] as num).toDouble();
          _driverPos = LatLng(plat + 0.0015, plng + 0.001);
        }
      });
    } catch (_) {
      if (!silent && mounted) {
        ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Gagal muat perjalanan')));
      }
    }
  }

  Future<void> _payInfak() async {
    final amount = num.tryParse(_infakCtrl.text.replaceAll('.', '').replaceAll(',', '')) ?? 0;
    setState(() => _busy = true);
    try {
      await ref.read(dioProvider).post('/api/app/rides/${widget.rideId}/infak', data: {'amount': amount});
      await _load();
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Infak berhasil. Bill dikirim ke email.')));
      context.go('/');
    } on DioException catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(e.response?.data?['message']?.toString() ?? 'Gagal infak')),
      );
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _cancel() async {
    await ref.read(dioProvider).post('/api/app/rides/${widget.rideId}/status', data: {'status': 'Cancelled'});
    if (mounted) context.go('/ojek');
  }

  String _statusLabel(String s) => switch (s) {
        'Searching' => 'Mencari driver',
        'Accepted' => 'Driver menuju jemput',
        'DriverArriving' => 'Driver di lokasi jemput',
        'InTrip' => 'Dalam perjalanan',
        'Completed' => 'Selesai',
        'Cancelled' => 'Dibatalkan',
        _ => s,
      };

  String _short(String? s, [int max = 48]) {
    final t = (s ?? '').trim();
    if (t.length <= max) return t;
    return '${t.substring(0, max)}…';
  }

  @override
  Widget build(BuildContext context) {
    final r = _ride;
    if (r == null) {
      return Scaffold(appBar: AppBar(title: const Text('Perjalanan')), body: const Center(child: CircularProgressIndicator()));
    }

    final pickup = LatLng((r['pickupLat'] as num).toDouble(), (r['pickupLng'] as num).toDouble());
    final dest = LatLng((r['destLat'] as num).toDouble(), (r['destLng'] as num).toDouble());
    final status = r['status']?.toString() ?? '';
    final fotoUrl = AppConfig.uploadUrl('profiles', r['driverFoto']?.toString());
    final driverName = r['driverName']?.toString() ?? 'Driver';
    final initials = driverName.trim().isEmpty
        ? 'D'
        : driverName.trim().split(RegExp(r'\s+')).take(2).map((w) => w[0].toUpperCase()).join();

    return Scaffold(
      backgroundColor: const Color(0xFFF4F6F5),
      body: Column(
        children: [
          Expanded(
            flex: 5,
            child: Stack(
              children: [
                FlutterMap(
                  mapController: _map,
                  options: MapOptions(initialCenter: _driverPos ?? pickup, initialZoom: 15),
                  children: [
                    AppMapTiles.layer(),
                    MarkerLayer(markers: [
                      Marker(
                        point: pickup,
                        width: 44,
                        height: 44,
                        child: const _MapPin(color: AppColors.emerald, icon: Icons.trip_origin),
                      ),
                      Marker(
                        point: dest,
                        width: 44,
                        height: 44,
                        child: const _MapPin(color: Colors.redAccent, icon: Icons.flag_rounded),
                      ),
                      if (_driverPos != null)
                        Marker(
                          point: _driverPos!,
                          width: 52,
                          height: 52,
                          child: Container(
                            decoration: BoxDecoration(
                              color: AppColors.emerald,
                              shape: BoxShape.circle,
                              border: Border.all(color: Colors.white, width: 3),
                              boxShadow: const [BoxShadow(color: Colors.black26, blurRadius: 8)],
                            ),
                            child: const Icon(Icons.two_wheeler, color: Colors.white, size: 26),
                          ),
                        ),
                    ]),
                  ],
                ),
                SafeArea(
                  child: Padding(
                    padding: const EdgeInsets.fromLTRB(12, 8, 12, 0),
                    child: Row(
                      children: [
                        Material(
                          color: Colors.white,
                          shape: const CircleBorder(),
                          elevation: 2,
                          child: IconButton(
                            icon: const Icon(Icons.close),
                            onPressed: () => context.go('/'),
                          ),
                        ),
                        const SizedBox(width: 10),
                        Expanded(
                          child: Material(
                            color: Colors.white,
                            borderRadius: BorderRadius.circular(999),
                            elevation: 2,
                            child: Padding(
                              padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 10),
                              child: Text(
                                _statusLabel(status),
                                textAlign: TextAlign.center,
                                style: const TextStyle(fontWeight: FontWeight.w800),
                              ),
                            ),
                          ),
                        ),
                      ],
                    ),
                  ),
                ),
              ],
            ),
          ),
          Expanded(
            flex: 4,
            child: Material(
              color: Colors.white,
              elevation: 16,
              borderRadius: const BorderRadius.vertical(top: Radius.circular(24)),
              clipBehavior: Clip.antiAlias,
              child: ListView(
                padding: const EdgeInsets.fromLTRB(20, 12, 20, 24),
                children: [
                  Center(
                    child: Container(
                      width: 40,
                      height: 4,
                      decoration: BoxDecoration(color: Colors.black12, borderRadius: BorderRadius.circular(99)),
                    ),
                  ),
                  const SizedBox(height: 14),
                  if (status == 'Searching') ...[
                    const LinearProgressIndicator(color: AppColors.emerald),
                    const SizedBox(height: 12),
                    const Text('Mencari driver terdekat…', style: TextStyle(fontWeight: FontWeight.w800, fontSize: 16)),
                    TextButton(onPressed: _cancel, child: const Text('Batalkan')),
                  ],
                  if (r['driverId'] != null) ...[
                    Row(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Container(
                          width: 72,
                          height: 72,
                          decoration: BoxDecoration(
                            shape: BoxShape.circle,
                            gradient: const LinearGradient(
                              colors: [AppColors.emerald, AppColors.emeraldDeep],
                              begin: Alignment.topLeft,
                              end: Alignment.bottomRight,
                            ),
                            border: Border.all(color: const Color(0xFFDCEFE6), width: 3),
                            boxShadow: const [BoxShadow(color: Colors.black12, blurRadius: 10, offset: Offset(0, 4))],
                          ),
                          clipBehavior: Clip.antiAlias,
                          child: fotoUrl.isNotEmpty && !_photoBroken
                              ? Image.network(
                                  fotoUrl,
                                  fit: BoxFit.cover,
                                  errorBuilder: (_, _, _) => Center(
                                    child: Text(initials, style: const TextStyle(color: Colors.white, fontWeight: FontWeight.w800, fontSize: 22)),
                                  ),
                                )
                              : Center(
                                  child: Text(initials, style: const TextStyle(color: Colors.white, fontWeight: FontWeight.w800, fontSize: 22)),
                                ),
                        ),
                        const SizedBox(width: 14),
                        Expanded(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Text(driverName, style: const TextStyle(fontWeight: FontWeight.w800, fontSize: 18)),
                              const SizedBox(height: 4),
                              Text(
                                '${r['merk'] ?? ''} ${r['tipe'] ?? ''} · ${r['warna'] ?? ''}'.trim().replaceAll(RegExp(r'\s+'), ' '),
                                style: const TextStyle(color: AppColors.muted, fontSize: 13),
                              ),
                              const SizedBox(height: 8),
                              Wrap(
                                spacing: 8,
                                runSpacing: 6,
                                children: [
                                  _InfoChip(icon: Icons.two_wheeler, label: r['jenisKendaraan']?.toString() ?? 'Motor'),
                                  _InfoChip(icon: Icons.confirmation_number_outlined, label: r['nomorPolisi']?.toString() ?? '-'),
                                ],
                              ),
                            ],
                          ),
                        ),
                      ],
                    ),
                    const SizedBox(height: 16),
                    Container(
                      padding: const EdgeInsets.all(14),
                      decoration: BoxDecoration(
                        color: const Color(0xFFF3F7F4),
                        borderRadius: BorderRadius.circular(16),
                      ),
                      child: Column(
                        children: [
                          _RouteRow(icon: Icons.radio_button_checked, color: AppColors.emerald, text: _short(r['pickupLabel']?.toString(), 56)),
                          const Padding(
                            padding: EdgeInsets.only(left: 11),
                            child: Align(
                              alignment: Alignment.centerLeft,
                              child: SizedBox(height: 10, child: VerticalDivider(thickness: 2, color: Color(0xFFB7D2C4))),
                            ),
                          ),
                          _RouteRow(icon: Icons.location_on, color: Colors.redAccent, text: _short(r['destLabel']?.toString(), 56)),
                        ],
                      ),
                    ),
                    const SizedBox(height: 12),
                    Row(
                      children: [
                        Expanded(
                          child: _StatBox(label: 'Jarak', value: '${((r['distanceKm'] as num?) ?? 0).toStringAsFixed(1)} km'),
                        ),
                        const SizedBox(width: 10),
                        Expanded(
                          child: _StatBox(label: 'Tarif · Cash', value: formatRp((r['fareAmount'] as num?) ?? 0)),
                        ),
                      ],
                    ),
                    if (status != 'Completed' && status != 'Cancelled') ...[
                      const SizedBox(height: 10),
                      Text(
                        status == 'InTrip'
                            ? 'Driver sedang mengantar ke tujuan…'
                            : 'Driver sedang menuju lokasi Anda…',
                        style: const TextStyle(color: AppColors.muted, fontSize: 12),
                      ),
                    ],
                  ],
                  if (status == 'Completed' && r['infakPaid'] != true) ...[
                    const SizedBox(height: 16),
                    const Text('Perjalanan selesai', style: TextStyle(fontWeight: FontWeight.w800, fontSize: 16)),
                    const Text('Silakan berinfak (min Rp 1.000). Order baru bisa dibuat setelah ini.', style: TextStyle(color: AppColors.muted, fontSize: 13)),
                    const SizedBox(height: 10),
                    TextField(
                      controller: _infakCtrl,
                      keyboardType: TextInputType.number,
                      decoration: const InputDecoration(
                        labelText: 'Nominal infak',
                        prefixText: 'Rp ',
                        border: OutlineInputBorder(),
                      ),
                    ),
                    const SizedBox(height: 10),
                    SizedBox(
                      width: double.infinity,
                      child: FilledButton(
                        onPressed: _busy ? null : _payInfak,
                        child: const Text('Bayar infak & terima bill email'),
                      ),
                    ),
                  ],
                  if (status == 'Searching' || status == 'Accepted')
                    TextButton(onPressed: _cancel, child: const Text('Batalkan order')),
                ],
              ),
            ),
          ),
        ],
      ),
    );
  }
}

class _MapPin extends StatelessWidget {
  const _MapPin({required this.color, required this.icon});
  final Color color;
  final IconData icon;

  @override
  Widget build(BuildContext context) {
    return Container(
      decoration: BoxDecoration(
        color: color,
        shape: BoxShape.circle,
        border: Border.all(color: Colors.white, width: 2),
        boxShadow: const [BoxShadow(color: Colors.black26, blurRadius: 6)],
      ),
      child: Icon(icon, color: Colors.white, size: 22),
    );
  }
}

class _InfoChip extends StatelessWidget {
  const _InfoChip({required this.icon, required this.label});
  final IconData icon;
  final String label;

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 6),
      decoration: BoxDecoration(
        color: const Color(0xFFE8F5EF),
        borderRadius: BorderRadius.circular(999),
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Icon(icon, size: 14, color: AppColors.emerald),
          const SizedBox(width: 4),
          Text(label, style: const TextStyle(fontWeight: FontWeight.w700, fontSize: 12, color: AppColors.emeraldDeep)),
        ],
      ),
    );
  }
}

class _RouteRow extends StatelessWidget {
  const _RouteRow({required this.icon, required this.color, required this.text});
  final IconData icon;
  final Color color;
  final String text;

  @override
  Widget build(BuildContext context) {
    return Row(
      children: [
        Icon(icon, size: 18, color: color),
        const SizedBox(width: 10),
        Expanded(child: Text(text, style: const TextStyle(fontSize: 13, fontWeight: FontWeight.w600))),
      ],
    );
  }
}

class _StatBox extends StatelessWidget {
  const _StatBox({required this.label, required this.value});
  final String label;
  final String value;

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 10),
      decoration: BoxDecoration(
        border: Border.all(color: const Color(0xFFE2E8E4)),
        borderRadius: BorderRadius.circular(14),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(label, style: const TextStyle(color: AppColors.muted, fontSize: 11, fontWeight: FontWeight.w600)),
          const SizedBox(height: 2),
          Text(value, style: const TextStyle(fontWeight: FontWeight.w800, fontSize: 15)),
        ],
      ),
    );
  }
}

class DriverModeScreen extends ConsumerStatefulWidget {
  const DriverModeScreen({super.key});

  @override
  ConsumerState<DriverModeScreen> createState() => _DriverModeScreenState();
}

class _DriverModeScreenState extends ConsumerState<DriverModeScreen> {
  Map<String, dynamic>? _me;
  Map<String, dynamic>? _offer;
  Map<String, dynamic>? _active;
  bool _online = false;
  bool _busy = false;
  final _hub = RideHubClient();
  Timer? _presence;
  Timer? _ping;

  final _nopol = TextEditingController();
  final _merk = TextEditingController();
  final _tipe = TextEditingController();
  final _warna = TextEditingController();
  String _jenis = 'Motor';

  @override
  void initState() {
    super.initState();
    _refresh();
    _connectHub();
  }

  @override
  void dispose() {
    _presence?.cancel();
    _ping?.cancel();
    _hub.disconnect();
    _nopol.dispose();
    _merk.dispose();
    _tipe.dispose();
    _warna.dispose();
    super.dispose();
  }

  Future<void> _connectHub() async {
    final token = ref.read(authProvider).token;
    if (token == null) return;
    try {
      await _hub.connect(token);
      _hub.onEvent((event, args) async {
        if (!mounted) return;
        if (event == 'RideOffered' && args is List && args.isNotEmpty) {
          setState(() => _offer = Map<String, dynamic>.from(args.first as Map));
        } else {
          await _loadActive();
        }
      });
    } catch (_) {}
  }

  Future<void> _refresh() async {
    try {
      final res = await ref.read(dioProvider).get('/api/app/driver/me');
      final d = Map<String, dynamic>.from(res.data as Map);
      setState(() {
        _me = d;
        _online = d['presence']?['isOnline'] == true;
        final v = d['vehicle'] as Map?;
        if (v != null) {
          _jenis = v['jenis']?.toString() ?? 'Motor';
          _nopol.text = v['nomorPolisi']?.toString() ?? '';
          _merk.text = v['merk']?.toString() ?? '';
          _tipe.text = v['tipe']?.toString() ?? '';
          _warna.text = v['warna']?.toString() ?? '';
        }
      });
      await _loadActive();
    } catch (_) {}
  }

  Future<void> _loadActive() async {
    try {
      final res = await ref.read(dioProvider).get('/api/app/rides/active');
      final ride = res.data['ride'];
      setState(() => _active = ride == null ? null : Map<String, dynamic>.from(ride as Map));
      if (_active != null) {
        _startPing();
        await _hub.joinRide(_active!['id'] as int);
      } else {
        _ping?.cancel();
      }
    } catch (_) {}
  }

  Future<void> _apply() async {
    setState(() => _busy = true);
    try {
      await ref.read(dioProvider).post('/api/app/driver/apply');
      await _refresh();
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Pengajuan dikirim ke admin')));
    } on DioException catch (e) {
      if (!mounted) return;
      final msg = e.response?.data?['message']?.toString() ?? 'Gagal';
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(
        content: Text(msg),
        action: msg.toLowerCase().contains('profil')
            ? SnackBarAction(label: 'KYC', onPressed: () => context.push('/profile'))
            : null,
      ));
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _saveVehicle() async {
    setState(() => _busy = true);
    try {
      await ref.read(dioProvider).put('/api/app/driver/vehicle', data: {
        'jenis': _jenis,
        'nomorPolisi': _nopol.text.trim(),
        'merk': _merk.text.trim(),
        'tipe': _tipe.text.trim(),
        'warna': _warna.text.trim(),
      });
      await _refresh();
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Kendaraan disimpan')));
    } on DioException catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(e.response?.data?['message']?.toString() ?? 'Gagal')),
      );
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _setOnline(bool v) async {
    try {
      final pos = await Geolocator.getCurrentPosition();
      await ref.read(dioProvider).put('/api/app/driver/presence', data: {
        'isOnline': v,
        'latitude': pos.latitude,
        'longitude': pos.longitude,
      });
      setState(() => _online = v);
      _presence?.cancel();
      if (v) {
        _presence = Timer.periodic(const Duration(seconds: 15), (_) async {
          try {
            final p = await Geolocator.getCurrentPosition();
            await ref.read(dioProvider).put('/api/app/driver/presence', data: {
              'isOnline': true,
              'latitude': p.latitude,
              'longitude': p.longitude,
            });
          } catch (_) {}
        });
      }
    } on DioException catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(e.response?.data?['message']?.toString() ?? 'Gagal online')),
      );
    }
  }

  void _startPing() {
    _ping?.cancel();
    _ping = Timer.periodic(const Duration(seconds: 5), (_) async {
      final id = _active?['id'] as int?;
      if (id == null) return;
      try {
        final p = await Geolocator.getCurrentPosition();
        final speedKmh = p.speed.isNaN || p.speed < 0 ? 0.0 : p.speed * 3.6;
        await ref.read(dioProvider).post('/api/app/rides/$id/location', data: {
          'latitude': p.latitude,
          'longitude': p.longitude,
          'speed': double.parse(speedKmh.toStringAsFixed(1)),
        });
      } catch (_) {}
    });
  }

  Future<void> _accept(int id) async {
    setState(() => _busy = true);
    try {
      await ref.read(dioProvider).post('/api/app/rides/$id/accept');
      setState(() => _offer = null);
      await _loadActive();
    } on DioException catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(e.response?.data?['message']?.toString() ?? 'Gagal ambil order')),
      );
      setState(() => _offer = null);
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _status(String s) async {
    final id = _active?['id'] as int?;
    if (id == null) return;
    await ref.read(dioProvider).post('/api/app/rides/$id/status', data: {'status': s});
    await _loadActive();
  }

  Future<void> _complete() async {
    final id = _active?['id'] as int?;
    if (id == null) return;
    await ref.read(dioProvider).post('/api/app/rides/$id/complete');
    await _loadActive();
    if (!mounted) return;
    ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Trip selesai — penumpang diminta berinfak')));
  }

  @override
  Widget build(BuildContext context) {
    final auth = ref.watch(authProvider);
    if (!auth.isLoggedIn) {
      return Scaffold(
        appBar: AppBar(title: const Text('Mode Driver')),
        body: Center(child: FilledButton(onPressed: () => context.push('/login'), child: const Text('Login'))),
      );
    }

    final applied = _me?['applied'] == true;
    final status = _me?['status']?.toString();

    return Scaffold(
      appBar: AppBar(title: const Text('Mode Driver')),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          if (_offer != null)
            Card(
              color: const Color(0xFFFFF8E1),
              child: Padding(
                padding: const EdgeInsets.all(12),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    const Text('Order masuk!', style: TextStyle(fontWeight: FontWeight.w800, fontSize: 16)),
                    Text('${_offer!['pickupLabel']} → ${_offer!['destLabel']}'),
                    Text('${_offer!['distanceKm']} km · ${formatRp((_offer!['fareAmount'] as num?) ?? 0)}'),
                    const SizedBox(height: 8),
                    FilledButton(
                      onPressed: _busy ? null : () => _accept(_offer!['id'] as int),
                      child: const Text('Ambil order'),
                    ),
                  ],
                ),
              ),
            ),
          if (_active != null) ...[
            Card(
              child: Padding(
                padding: const EdgeInsets.all(12),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.stretch,
                  children: [
                    Text('Trip aktif · ${_active!['status']}', style: const TextStyle(fontWeight: FontWeight.w800)),
                    Text('${_active!['pickupLabel']} → ${_active!['destLabel']}'),
                    Text('Penumpang: ${_active!['passengerName']}'),
                    const SizedBox(height: 8),
                    Wrap(
                      spacing: 8,
                      children: [
                        if (_active!['status'] == 'Accepted')
                          FilledButton(onPressed: () => _status('DriverArriving'), child: const Text('Menuju jemput')),
                        if (_active!['status'] == 'Accepted' || _active!['status'] == 'DriverArriving')
                          FilledButton(onPressed: () => _status('InTrip'), child: const Text('Mulai perjalanan')),
                        if (_active!['status'] == 'InTrip' || _active!['status'] == 'DriverArriving' || _active!['status'] == 'Accepted')
                          FilledButton.tonal(onPressed: _complete, child: const Text('Selesai / Close')),
                      ],
                    ),
                  ],
                ),
              ),
            ),
          ],
          if (!applied)
            FilledButton(onPressed: _busy ? null : _apply, child: const Text('Daftar jadi Driver'))
          else ...[
            ListTile(
              title: Text('Status: $status'),
              subtitle: Text(_me?['catatanAdmin']?.toString() ?? 'Isi kendaraan setelah Approved, lalu online.'),
            ),
            if (status == 'Approved') ...[
              SwitchListTile(
                title: const Text('Online terima order'),
                value: _online,
                onChanged: _setOnline,
              ),
              const Divider(),
              const Text('Data kendaraan (STNK)', style: TextStyle(fontWeight: FontWeight.w800)),
              SegmentedButton<String>(
                segments: const [
                  ButtonSegment(value: 'Motor', label: Text('Motor')),
                  ButtonSegment(value: 'Mobil', label: Text('Mobil')),
                ],
                selected: {_jenis},
                onSelectionChanged: (s) => setState(() => _jenis = s.first),
              ),
              TextField(controller: _nopol, decoration: const InputDecoration(labelText: 'Nomor polisi')),
              TextField(controller: _merk, decoration: const InputDecoration(labelText: 'Merk')),
              TextField(controller: _tipe, decoration: const InputDecoration(labelText: 'Tipe')),
              TextField(controller: _warna, decoration: const InputDecoration(labelText: 'Warna')),
              const SizedBox(height: 8),
              OutlinedButton(onPressed: _busy ? null : _saveVehicle, child: const Text('Simpan kendaraan')),
            ],
            if (status == 'Pending') const Text('Menunggu approve admin…'),
            if (status == 'Rejected')
              FilledButton(onPressed: _busy ? null : _apply, child: const Text('Ajukan ulang')),
          ],
        ],
      ),
    );
  }
}
