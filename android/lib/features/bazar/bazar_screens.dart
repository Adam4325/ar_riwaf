import 'package:flutter/material.dart';
import 'package:flutter_map/flutter_map.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:latlong2/latlong.dart';

import '../../core/api_client.dart';
import '../../core/map_tiles.dart';
import '../../core/marketplace_theme.dart';
import '../../core/theme.dart';
import '../../shared/widgets/marketplace_cards.dart';
import 'cart_state.dart';

final shopsProvider = FutureProvider<List<dynamic>>((ref) async {
  final res = await ref.watch(dioProvider).get('/api/bazar/shops');
  return res.data as List<dynamic>;
});

final productsProvider = FutureProvider.family<List<dynamic>, String>((ref, q) async {
  final res = await ref.watch(dioProvider).get('/api/bazar/products', queryParameters: {
    'pageSize': 40,
    if (q.trim().isNotEmpty) 'q': q.trim(),
  });
  final data = res.data as Map<String, dynamic>;
  return (data['items'] as List?) ?? [];
});

class BazarScreen extends ConsumerWidget {
  const BazarScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    return const _BazarBody();
  }
}

class _BazarBody extends ConsumerStatefulWidget {
  const _BazarBody();

  @override
  ConsumerState<_BazarBody> createState() => _BazarBodyState();
}

class _BazarBodyState extends ConsumerState<_BazarBody> {
  final _search = TextEditingController();
  String _query = '';

  @override
  void dispose() {
    _search.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final shops = ref.watch(shopsProvider);
    final products = ref.watch(productsProvider(_query));
    final topPad = MediaQuery.paddingOf(context).top;

    final cartQty = ref.watch(cartProvider).fold(0, (a, b) => a + b.qty);

    return RefreshIndicator(
      color: MarketColors.accent,
      onRefresh: () async {
        ref.invalidate(shopsProvider);
        ref.invalidate(productsProvider(_query));
      },
      child: CustomScrollView(
        physics: const AlwaysScrollableScrollPhysics(),
        slivers: [
          SliverToBoxAdapter(
            child: Container(
              decoration: const BoxDecoration(
                image: DecorationImage(
                  image: AssetImage('assets/images/hero_masjid.png'),
                  fit: BoxFit.cover,
                  alignment: Alignment.center,
                ),
              ),
              child: Container(
                padding: EdgeInsets.fromLTRB(12, topPad + 8, 12, 12),
                decoration: BoxDecoration(
                  gradient: LinearGradient(
                    colors: [
                      MarketColors.header.withValues(alpha: 0.88),
                      MarketColors.accent.withValues(alpha: 0.82),
                    ],
                  ),
                ),
                child: Row(
                  children: [
                    Expanded(
                      child: TextField(
                        controller: _search,
                        onSubmitted: (v) => setState(() => _query = v),
                        textInputAction: TextInputAction.search,
                        decoration: InputDecoration(
                          hintText: 'Cari di Bazar Al-RIWAF',
                          prefixIcon: const Icon(Icons.search, color: MarketColors.muted),
                          filled: true,
                          fillColor: Colors.white,
                          isDense: true,
                          contentPadding: const EdgeInsets.symmetric(horizontal: 10, vertical: 10),
                          border: OutlineInputBorder(
                            borderRadius: BorderRadius.circular(8),
                            borderSide: BorderSide.none,
                          ),
                        ),
                      ),
                    ),
                    IconButton(
                      onPressed: () => context.push('/bazar/map'),
                      icon: const Icon(Icons.map_outlined, color: Colors.white),
                    ),
                    Stack(
                      children: [
                        IconButton(
                          onPressed: () {
                            if (ref.read(cartProvider).isEmpty) {
                              ScaffoldMessenger.of(context).showSnackBar(
                                const SnackBar(content: Text('Keranjang masih kosong')),
                              );
                              return;
                            }
                            context.push('/bazar/checkout');
                          },
                          icon: const Icon(Icons.shopping_cart_outlined, color: Colors.white),
                        ),
                        if (cartQty > 0)
                          Positioned(
                            right: 6,
                            top: 6,
                            child: Container(
                              padding: const EdgeInsets.all(4),
                              decoration: const BoxDecoration(color: Colors.white, shape: BoxShape.circle),
                              child: Text('$cartQty',
                                  style: const TextStyle(color: MarketColors.accent, fontSize: 10, fontWeight: FontWeight.w900)),
                            ),
                          ),
                      ],
                    ),
                  ],
                ),
              ),
            ),
          ),
          SliverToBoxAdapter(
            child: Padding(
              padding: const EdgeInsets.fromLTRB(16, 16, 16, 0),
              child: SectionLabel(
                'Toko Rekomendasi',
                actionLabel: 'Peta',
                onAction: () => context.push('/bazar/map'),
              ),
            ),
          ),
          SliverToBoxAdapter(
            child: SizedBox(
              height: 124,
              child: shops.when(
                loading: () => const Center(child: CircularProgressIndicator(strokeWidth: 2)),
                error: (e, _) => Padding(padding: const EdgeInsets.all(16), child: Text('$e')),
                data: (list) => ListView.separated(
                  padding: const EdgeInsets.symmetric(horizontal: 16),
                  scrollDirection: Axis.horizontal,
                  itemCount: list.length,
                  separatorBuilder: (_, _) => const SizedBox(width: 10),
                  itemBuilder: (_, i) {
                    final s = list[i] as Map<String, dynamic>;
                    return ShopMallCard(
                      namaToko: s['namaToko']?.toString() ?? '',
                      productCount: (s['productCount'] as num?)?.toInt() ?? 0,
                      alamat: s['alamat']?.toString(),
                      logoFile: s['logoFile']?.toString(),
                      onTap: () => context.push('/bazar/shop/${s['id']}'),
                    );
                  },
                ),
              ),
            ),
          ),
          SliverToBoxAdapter(
            child: Padding(
              padding: const EdgeInsets.fromLTRB(16, 18, 16, 0),
              child: SectionLabel(_query.isEmpty ? 'Produk Terlaris' : 'Hasil pencarian'),
            ),
          ),
          products.when(
            loading: () => const SliverToBoxAdapter(
              child: Padding(
                padding: EdgeInsets.all(40),
                child: Center(child: CircularProgressIndicator()),
              ),
            ),
            error: (e, _) => SliverToBoxAdapter(child: Padding(padding: const EdgeInsets.all(16), child: Text('$e'))),
            data: (list) {
              if (list.isEmpty) {
                return const SliverToBoxAdapter(
                  child: Padding(
                    padding: EdgeInsets.all(40),
                    child: Center(child: Text('Belum ada produk', style: TextStyle(color: MarketColors.muted))),
                  ),
                );
              }
              return SliverPadding(
                padding: const EdgeInsets.fromLTRB(12, 0, 12, 110),
                sliver: SliverGrid(
                  gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(
                    crossAxisCount: 2,
                    mainAxisSpacing: 8,
                    crossAxisSpacing: 8,
                    childAspectRatio: 0.62,
                  ),
                  delegate: SliverChildBuilderDelegate(
                    (context, i) {
                      final p = list[i] as Map<String, dynamic>;
                      return ProductCard(
                        nama: p['nama']?.toString() ?? '',
                        harga: p['harga'] as num? ?? 0,
                        shopName: p['shopName']?.toString() ?? '',
                        imageFile: p['imageFile']?.toString(),
                        stok: (p['stok'] as num?)?.toInt(),
                        location: p['shopName']?.toString(),
                        onTap: () => context.push('/bazar/product/${p['id']}'),
                      );
                    },
                    childCount: list.length,
                  ),
                ),
              );
            },
          ),
        ],
      ),
    );
  }
}

class ShopDetailScreen extends ConsumerStatefulWidget {
  const ShopDetailScreen({super.key, required this.shopId});
  final int shopId;

  @override
  ConsumerState<ShopDetailScreen> createState() => _ShopDetailScreenState();
}

class _ShopDetailScreenState extends ConsumerState<ShopDetailScreen> {
  Map<String, dynamic>? _shop;
  String? _error;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    try {
      final res = await ref.read(dioProvider).get('/api/bazar/shops/${widget.shopId}');
      setState(() => _shop = Map<String, dynamic>.from(res.data as Map));
    } catch (e) {
      setState(() => _error = '$e');
    }
  }

  @override
  Widget build(BuildContext context) {
    if (_error != null) {
      return Scaffold(appBar: AppBar(), body: Center(child: Text(_error!)));
    }
    if (_shop == null) {
      return Scaffold(appBar: AppBar(), body: const Center(child: CircularProgressIndicator(color: MarketColors.accent)));
    }

    final products = (_shop!['products'] as List?) ?? [];

    return Scaffold(
      backgroundColor: MarketColors.bg,
      appBar: AppBar(
        title: Text(_shop!['namaToko']?.toString() ?? 'Toko'),
        backgroundColor: Colors.white,
      ),
      body: CustomScrollView(
        slivers: [
          SliverToBoxAdapter(
            child: Container(
              color: Colors.white,
              padding: const EdgeInsets.all(16),
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  Text(_shop!['namaToko']?.toString() ?? '',
                      style: const TextStyle(fontSize: 20, fontWeight: FontWeight.w900)),
                  const SizedBox(height: 6),
                  Text(_shop!['deskripsi']?.toString() ?? '',
                      style: const TextStyle(color: AppColors.muted, height: 1.4)),
                  const SizedBox(height: 8),
                  Row(
                    children: [
                      const Icon(Icons.location_on_outlined, size: 16, color: AppColors.emerald),
                      const SizedBox(width: 4),
                      Expanded(
                        child: Text(_shop!['alamat']?.toString() ?? '-',
                            style: const TextStyle(fontSize: 12, color: AppColors.muted)),
                      ),
                    ],
                  ),
                  const SizedBox(height: 8),
                  Container(
                    padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
                    decoration: BoxDecoration(
                      color: const Color(0xFFFFF3E8),
                      borderRadius: BorderRadius.circular(6),
                    ),
                    child: const Text('COD · Antar ke lokasi Anda',
                        style: TextStyle(fontSize: 11, fontWeight: FontWeight.w700, color: MarketColors.accent)),
                  ),
                ],
              ),
            ),
          ),
          const SliverToBoxAdapter(
            child: Padding(
              padding: EdgeInsets.fromLTRB(16, 16, 16, 8),
              child: SectionLabel('Semua Produk'),
            ),
          ),
          SliverPadding(
            padding: const EdgeInsets.fromLTRB(12, 0, 12, 24),
            sliver: products.isEmpty
                ? const SliverToBoxAdapter(
                    child: Padding(
                      padding: EdgeInsets.all(32),
                      child: Center(child: Text('Belum ada produk')),
                    ),
                  )
                : SliverGrid(
                    gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(
                      crossAxisCount: 2,
                      mainAxisSpacing: 10,
                      crossAxisSpacing: 10,
                      childAspectRatio: 0.58,
                    ),
                    delegate: SliverChildBuilderDelegate(
                      (context, i) {
                        final p = products[i] as Map<String, dynamic>;
                        return ProductCard(
                          nama: p['nama']?.toString() ?? '',
                          harga: p['harga'] as num? ?? 0,
                          shopName: _shop!['namaToko']?.toString() ?? '',
                          imageFile: p['imageFile']?.toString(),
                          stok: (p['stok'] as num?)?.toInt(),
                          location: _shop!['alamat']?.toString(),
                          onTap: () => context.push('/bazar/product/${p['id']}'),
                        );
                      },
                      childCount: products.length,
                    ),
                  ),
          ),
        ],
      ),
    );
  }
}

class ShopsMapScreen extends ConsumerWidget {
  const ShopsMapScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final shops = ref.watch(shopsProvider);
    return Scaffold(
      appBar: AppBar(title: const Text('Peta Toko'), backgroundColor: Colors.white),
      body: shops.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (e, _) => Center(child: Text('$e')),
        data: (list) {
          final markers = list.map((raw) {
            final s = raw as Map<String, dynamic>;
            final lat = (s['latitude'] as num?)?.toDouble() ?? -6.2;
            final lng = (s['longitude'] as num?)?.toDouble() ?? 106.8;
            return Marker(
              point: LatLng(lat, lng),
              width: 40,
              height: 40,
              child: GestureDetector(
                onTap: () => context.push('/bazar/shop/${s['id']}'),
                child: const Icon(Icons.store, color: AppColors.emerald, size: 36),
              ),
            );
          }).toList();

          final center = markers.isNotEmpty ? markers.first.point : const LatLng(-6.2431, 106.8025);

          return FlutterMap(
            options: MapOptions(initialCenter: center, initialZoom: 14),
            children: [
              AppMapTiles.layer(),
              MarkerLayer(markers: markers),
            ],
          );
        },
      ),
    );
  }
}
