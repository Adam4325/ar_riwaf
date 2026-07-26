import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter_map/flutter_map.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:geolocator/geolocator.dart';
import 'package:go_router/go_router.dart';
import 'package:latlong2/latlong.dart';

import '../../core/api_client.dart';
import '../../core/auth_state.dart';
import '../../core/format.dart';
import '../../core/map_tiles.dart';
import '../../core/theme.dart';

final myOrdersProvider = FutureProvider<List<dynamic>>((ref) async {
  final auth = ref.watch(authProvider);
  if (!auth.isLoggedIn) return [];
  final res = await ref.watch(dioProvider).get('/api/bazar/orders/mine');
  return res.data as List<dynamic>;
});

class OrdersScreen extends ConsumerWidget {
  const OrdersScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final auth = ref.watch(authProvider);
    if (!auth.isLoggedIn) {
      return Center(
        child: FilledButton(onPressed: () => context.push('/login'), child: const Text('Login untuk lihat pesanan')),
      );
    }

    final orders = ref.watch(myOrdersProvider);
    return RefreshIndicator(
      onRefresh: () async => ref.invalidate(myOrdersProvider),
      child: orders.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (e, _) => ListView(children: [Padding(padding: const EdgeInsets.all(24), child: Text('$e'))]),
        data: (list) => ListView.separated(
          padding: const EdgeInsets.fromLTRB(16, 12, 16, 100),
          itemCount: list.length,
          separatorBuilder: (_, _) => const SizedBox(height: 8),
          itemBuilder: (_, i) {
            final o = list[i] as Map<String, dynamic>;
            return Material(
              color: Colors.white,
              borderRadius: BorderRadius.circular(14),
              child: ListTile(
                title: Text('${o['shopName']} · #${o['id']}', style: const TextStyle(fontWeight: FontWeight.w700)),
                subtitle: Text('${o['status']} · COD'),
                trailing: Text(formatRp(o['total'] ?? 0),
                    style: const TextStyle(color: AppColors.emerald, fontWeight: FontWeight.w700)),
                onTap: () => context.push('/orders/${o['id']}'),
              ),
            );
          },
        ),
      ),
    );
  }
}

class OrderDetailScreen extends ConsumerStatefulWidget {
  const OrderDetailScreen({super.key, required this.orderId});
  final int orderId;

  @override
  ConsumerState<OrderDetailScreen> createState() => _OrderDetailScreenState();
}

class _OrderDetailScreenState extends ConsumerState<OrderDetailScreen> {
  Map<String, dynamic>? _order;
  String? _error;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    try {
      final res = await ref.read(dioProvider).get('/api/bazar/orders/${widget.orderId}');
      setState(() => _order = Map<String, dynamic>.from(res.data as Map));
    } catch (e) {
      setState(() => _error = '$e');
    }
  }

  @override
  Widget build(BuildContext context) {
    if (_error != null) return Scaffold(appBar: AppBar(), body: Center(child: Text(_error!)));
    if (_order == null) {
      return Scaffold(appBar: AppBar(), body: const Center(child: CircularProgressIndicator()));
    }

    final items = (_order!['items'] as List?) ?? [];
    final threadId = _order!['threadId'] as int?;
    final status = _order!['status']?.toString() ?? '';

    return Scaffold(
      appBar: AppBar(title: Text('Order #${_order!['id']}')),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          Text('Status: $status', style: const TextStyle(fontWeight: FontWeight.w700, fontSize: 16)),
          Text('Total: ${formatRp(_order!['total'] ?? 0)}'),
          Text('Alamat: ${_order!['alamatKirim']}'),
          const SizedBox(height: 12),
          ...items.map((raw) {
            final i = raw as Map<String, dynamic>;
            return ListTile(
              contentPadding: EdgeInsets.zero,
              title: Text(i['productName']?.toString() ?? ''),
              subtitle: Text('${i['qty']} x ${formatRp(i['harga'] ?? 0)}'),
            );
          }),
          const SizedBox(height: 12),
          if (status == 'Mengantar')
            FilledButton.icon(
              onPressed: () => context.push('/orders/${widget.orderId}/track'),
              icon: const Icon(Icons.map_outlined),
              label: const Text('Lacak kurir'),
            ),
          if (threadId != null)
            OutlinedButton.icon(
              onPressed: () => context.push('/chat/$threadId'),
              icon: const Icon(Icons.chat_bubble_outline),
              label: const Text('Chat penjual'),
            ),
        ],
      ),
    );
  }
}

class TrackOrderScreen extends ConsumerStatefulWidget {
  const TrackOrderScreen({super.key, required this.orderId});
  final int orderId;

  @override
  ConsumerState<TrackOrderScreen> createState() => _TrackOrderScreenState();
}

class _TrackOrderScreenState extends ConsumerState<TrackOrderScreen> {
  Timer? _timer;
  LatLng? _courier;
  LatLng? _dest;
  LatLng? _shop;

  @override
  void initState() {
    super.initState();
    _poll();
    _timer = Timer.periodic(const Duration(seconds: 5), (_) => _poll());
  }

  Future<void> _poll() async {
    try {
      final res = await ref.read(dioProvider).get('/api/bazar/orders/${widget.orderId}/location');
      final d = res.data as Map<String, dynamic>;
      final dest = d['destination'] as Map<String, dynamic>?;
      final shop = d['shop'] as Map<String, dynamic>?;
      final courier = d['courier'] as Map<String, dynamic>?;
      setState(() {
        if (dest != null) {
          _dest = LatLng((dest['latitude'] as num).toDouble(), (dest['longitude'] as num).toDouble());
        }
        if (shop != null) {
          _shop = LatLng((shop['latitude'] as num).toDouble(), (shop['longitude'] as num).toDouble());
        }
        if (courier != null) {
          _courier = LatLng((courier['latitude'] as num).toDouble(), (courier['longitude'] as num).toDouble());
        }
      });
    } catch (_) {}
  }

  @override
  void dispose() {
    _timer?.cancel();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final center = _courier ?? _dest ?? _shop ?? const LatLng(-6.2431, 106.8025);
    return Scaffold(
      appBar: AppBar(title: const Text('Lacak Pesanan')),
      body: FlutterMap(
        options: MapOptions(initialCenter: center, initialZoom: 15),
        children: [
          AppMapTiles.layer(),
          MarkerLayer(markers: [
            if (_shop != null)
              Marker(point: _shop!, child: const Icon(Icons.store, color: AppColors.emerald, size: 32)),
            if (_dest != null)
              Marker(point: _dest!, child: const Icon(Icons.home, color: AppColors.amber, size: 32)),
            if (_courier != null)
              Marker(point: _courier!, child: const Icon(Icons.delivery_dining, color: Colors.blue, size: 36)),
          ]),
        ],
      ),
    );
  }
}

/// Dipakai seller saat status Mengantar — ping lokasi berkala.
class CourierLocationPinger {
  CourierLocationPinger(this.dio, this.orderId);
  final dynamic dio;
  final int orderId;
  Timer? _timer;

  Future<void> start() async {
    var permission = await Geolocator.checkPermission();
    if (permission == LocationPermission.denied) {
      permission = await Geolocator.requestPermission();
    }
    _timer = Timer.periodic(const Duration(seconds: 8), (_) async {
      try {
        final pos = await Geolocator.getCurrentPosition();
        await dio.post('/api/bazar/orders/$orderId/location', data: {
          'latitude': pos.latitude,
          'longitude': pos.longitude,
        });
      } catch (_) {}
    });
  }

  void stop() => _timer?.cancel();
}
