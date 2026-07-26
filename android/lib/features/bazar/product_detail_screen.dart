import 'package:cached_network_image/cached_network_image.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../core/api_client.dart';
import '../../core/config.dart';
import '../../core/format.dart';
import '../../core/marketplace_theme.dart';
import '../../core/nav.dart';
import 'cart_state.dart';

final productDetailProvider = FutureProvider.family<Map<String, dynamic>, int>((ref, id) async {
  final res = await ref.watch(dioProvider).get('/api/bazar/products/$id');
  return Map<String, dynamic>.from(res.data as Map);
});

class ProductDetailScreen extends ConsumerStatefulWidget {
  const ProductDetailScreen({super.key, required this.productId});
  final int productId;

  @override
  ConsumerState<ProductDetailScreen> createState() => _ProductDetailScreenState();
}

class _ProductDetailScreenState extends ConsumerState<ProductDetailScreen> {
  int _qty = 1;

  @override
  Widget build(BuildContext context) {
    final async = ref.watch(productDetailProvider(widget.productId));
    final cartQty = ref.watch(cartProvider).fold(0, (a, b) => a + b.qty);

    return async.when(
      loading: () => PopScope(
        canPop: false,
        onPopInvokedWithResult: (didPop, _) {
          if (!didPop) goBackOr(context);
        },
        child: const Scaffold(body: Center(child: CircularProgressIndicator(color: MarketColors.accent))),
      ),
      error: (e, _) => PopScope(
        canPop: false,
        onPopInvokedWithResult: (didPop, _) {
          if (!didPop) goBackOr(context);
        },
        child: Scaffold(
          appBar: AppBar(
            title: const Text('Detail produk'),
            leading: IconButton(
              icon: const Icon(Icons.arrow_back),
              onPressed: () => goBackOr(context),
            ),
          ),
          body: Center(
            child: Padding(
              padding: const EdgeInsets.all(24),
              child: Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  const Text('Gagal memuat produk', style: TextStyle(fontWeight: FontWeight.w800, fontSize: 16)),
                  const SizedBox(height: 8),
                  Text(
                    '$e',
                    textAlign: TextAlign.center,
                    style: const TextStyle(color: MarketColors.muted, fontSize: 12),
                  ),
                  const SizedBox(height: 16),
                  FilledButton(
                    style: FilledButton.styleFrom(backgroundColor: MarketColors.accent),
                    onPressed: () => ref.invalidate(productDetailProvider(widget.productId)),
                    child: const Text('Coba lagi'),
                  ),
                  TextButton(
                    onPressed: () => goBackOr(context),
                    child: const Text('Kembali ke Bazar'),
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
      data: (p) {
        final imageUrl = AppConfig.uploadUrl('products', p['imageFile']?.toString());
        final harga = p['harga'] as num? ?? 0;
        final nama = p['nama']?.toString() ?? '';
        final shopName = p['shopName']?.toString() ?? '';
        final deskripsi = p['deskripsi']?.toString() ?? '';
        final stok = (p['stok'] as num?)?.toInt() ?? 0;
        final shopId = p['shopId'] as int;
        final alamat = p['shopAlamat']?.toString() ?? '';

        return PopScope(
          canPop: false,
          onPopInvokedWithResult: (didPop, _) {
            if (!didPop) goBackOr(context);
          },
          child: Scaffold(
          backgroundColor: MarketColors.bg,
          body: CustomScrollView(
            slivers: [
              SliverAppBar(
                pinned: true,
                backgroundColor: Colors.white,
                foregroundColor: MarketColors.ink,
                leading: IconButton(
                  icon: const Icon(Icons.arrow_back),
                  onPressed: () => goBackOr(context),
                ),
                actions: [
                  IconButton(
                    onPressed: () => context.go('/bazar'),
                    icon: const Icon(Icons.search),
                  ),
                  Stack(
                    children: [
                      IconButton(
                        onPressed: () {
                          if (ref.read(cartProvider).isEmpty) return;
                          context.push('/bazar/checkout');
                        },
                        icon: const Icon(Icons.shopping_cart_outlined),
                      ),
                      if (cartQty > 0)
                        Positioned(
                          right: 6,
                          top: 6,
                          child: Container(
                            padding: const EdgeInsets.all(4),
                            decoration: const BoxDecoration(color: MarketColors.accent, shape: BoxShape.circle),
                            child: Text('$cartQty', style: const TextStyle(color: Colors.white, fontSize: 10, fontWeight: FontWeight.w800)),
                          ),
                        ),
                    ],
                  ),
                ],
              ),
              SliverToBoxAdapter(
                child: AspectRatio(
                  aspectRatio: 1,
                  child: imageUrl.isEmpty
                      ? Container(
                          color: Colors.white,
                          child: const Icon(Icons.shopping_bag_outlined, size: 72, color: MarketColors.accent),
                        )
                      : CachedNetworkImage(imageUrl: imageUrl, fit: BoxFit.cover),
                ),
              ),
              SliverToBoxAdapter(
                child: Container(
                  color: Colors.white,
                  padding: const EdgeInsets.fromLTRB(14, 14, 14, 16),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Row(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Expanded(
                            child: Text(
                              formatRp(harga),
                              style: const TextStyle(
                                color: MarketColors.accent,
                                fontSize: 26,
                                fontWeight: FontWeight.w900,
                              ),
                            ),
                          ),
                          Text(
                            stok > 0 ? '$stok tersedia' : 'Habis',
                            style: TextStyle(
                              color: stok > 0 ? MarketColors.muted : MarketColors.accent,
                              fontWeight: FontWeight.w600,
                              fontSize: 12,
                            ),
                          ),
                        ],
                      ),
                      const SizedBox(height: 8),
                      Text(
                        nama,
                        style: const TextStyle(fontSize: 16, fontWeight: FontWeight.w700, height: 1.3, color: MarketColors.ink),
                      ),
                      const SizedBox(height: 10),
                      Wrap(
                        spacing: 6,
                        runSpacing: 6,
                        children: const [
                          _TagChip(label: 'COD', color: MarketColors.cod),
                          _TagChip(label: 'Toko Jamaah', color: MarketColors.accent),
                          _TagChip(label: 'Antar Lokal', color: Color(0xFF26AA99)),
                        ],
                      ),
                      const SizedBox(height: 12),
                      Row(
                        children: [
                          const Icon(Icons.local_shipping_outlined, size: 18, color: MarketColors.cod),
                          const SizedBox(width: 6),
                          const Expanded(
                            child: Text('Garansi antar COD sekitar masjid',
                                style: TextStyle(fontSize: 12.5, color: MarketColors.ink, fontWeight: FontWeight.w600)),
                          ),
                        ],
                      ),
                      const SizedBox(height: 10),
                      Row(
                        children: [
                          const Icon(Icons.star_rounded, color: MarketColors.star, size: 18),
                          const Text(' 4.9', style: TextStyle(fontWeight: FontWeight.w700)),
                          const Text('  ·  Produk pilihan jamaah', style: TextStyle(color: MarketColors.muted, fontSize: 12)),
                        ],
                      ),
                    ],
                  ),
                ),
              ),
              const SliverToBoxAdapter(child: SizedBox(height: 8)),
              SliverToBoxAdapter(
                child: Container(
                  color: Colors.white,
                  padding: const EdgeInsets.all(14),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      InkWell(
                        onTap: () => context.push('/bazar/shop/$shopId'),
                        child: Row(
                          children: [
                            Container(
                              width: 42,
                              height: 42,
                              decoration: BoxDecoration(
                                color: MarketColors.soft,
                                borderRadius: BorderRadius.circular(8),
                              ),
                              child: const Icon(Icons.storefront, color: MarketColors.accent),
                            ),
                            const SizedBox(width: 10),
                            Expanded(
                              child: Column(
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  Text(shopName, style: const TextStyle(fontWeight: FontWeight.w800)),
                                  Text(alamat.isEmpty ? 'Toko terverifikasi' : alamat,
                                      maxLines: 1,
                                      overflow: TextOverflow.ellipsis,
                                      style: const TextStyle(fontSize: 12, color: MarketColors.muted)),
                                ],
                              ),
                            ),
                            const Icon(Icons.chevron_right, color: MarketColors.muted),
                          ],
                        ),
                      ),
                    ],
                  ),
                ),
              ),
              const SliverToBoxAdapter(child: SizedBox(height: 8)),
              SliverToBoxAdapter(
                child: Container(
                  color: Colors.white,
                  padding: const EdgeInsets.all(14),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      const Text('Deskripsi Produk', style: TextStyle(fontWeight: FontWeight.w800, fontSize: 15)),
                      const SizedBox(height: 8),
                      Text(
                        deskripsi.isEmpty ? 'Tidak ada deskripsi.' : deskripsi,
                        style: const TextStyle(height: 1.45, color: MarketColors.ink, fontSize: 13.5),
                      ),
                      const SizedBox(height: 16),
                      const Text('Jumlah', style: TextStyle(fontWeight: FontWeight.w700)),
                      const SizedBox(height: 8),
                      Row(
                        children: [
                          _QtyBtn(icon: Icons.remove, onTap: () => setState(() => _qty = (_qty - 1).clamp(1, stok > 0 ? stok : 1))),
                          Padding(
                            padding: const EdgeInsets.symmetric(horizontal: 14),
                            child: Text('$_qty', style: const TextStyle(fontWeight: FontWeight.w800, fontSize: 16)),
                          ),
                          _QtyBtn(icon: Icons.add, onTap: () => setState(() => _qty = (_qty + 1).clamp(1, stok > 0 ? stok : 99))),
                        ],
                      ),
                    ],
                  ),
                ),
              ),
              const SliverToBoxAdapter(child: SizedBox(height: 100)),
            ],
          ),
          bottomNavigationBar: SafeArea(
            child: Container(
              padding: const EdgeInsets.fromLTRB(10, 8, 10, 8),
              decoration: const BoxDecoration(
                color: Colors.white,
                boxShadow: [BoxShadow(color: Colors.black12, blurRadius: 8, offset: Offset(0, -2))],
              ),
              child: Row(
                children: [
                  _BottomIcon(
                    icon: Icons.chat_bubble_outline,
                    label: 'Chat',
                    onTap: () => ScaffoldMessenger.of(context).showSnackBar(
                      const SnackBar(content: Text('Chat tersedia setelah order dibuat')),
                    ),
                  ),
                  _BottomIcon(
                    icon: Icons.add_shopping_cart_outlined,
                    label: 'Keranjang',
                    onTap: stok <= 0
                        ? null
                        : () {
                            ref.read(cartProvider.notifier).setItem(
                                  productId: p['id'] as int,
                                  shopId: shopId,
                                  shopName: shopName,
                                  nama: nama,
                                  harga: harga,
                                  qty: _qty,
                                  imageFile: p['imageFile']?.toString(),
                                  alamatToko: alamat,
                                );
                            ScaffoldMessenger.of(context).showSnackBar(
                              const SnackBar(content: Text('Ditambahkan ke keranjang')),
                            );
                          },
                  ),
                  const SizedBox(width: 8),
                  Expanded(
                    child: SizedBox(
                      height: 46,
                      child: FilledButton(
                        style: FilledButton.styleFrom(
                          backgroundColor: MarketColors.accent,
                          shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(8)),
                        ),
                        onPressed: stok <= 0
                            ? null
                            : () {
                                ref.read(cartProvider.notifier).setItem(
                                      productId: p['id'] as int,
                                      shopId: shopId,
                                      shopName: shopName,
                                      nama: nama,
                                      harga: harga,
                                      qty: _qty,
                                      imageFile: p['imageFile']?.toString(),
                                      alamatToko: alamat,
                                    );
                                context.push('/bazar/checkout');
                              },
                        child: Text(
                          'Beli COD · ${formatRp(harga * _qty)}',
                          style: const TextStyle(fontWeight: FontWeight.w800),
                        ),
                      ),
                    ),
                  ),
                ],
              ),
            ),
          ),
        ),
        );
      },
    );
  }
}

class _TagChip extends StatelessWidget {
  const _TagChip({required this.label, required this.color});
  final String label;
  final Color color;

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
      decoration: BoxDecoration(
        border: Border.all(color: color.withValues(alpha: 0.45)),
        borderRadius: BorderRadius.circular(4),
        color: color.withValues(alpha: 0.08),
      ),
      child: Text(label, style: TextStyle(color: color, fontSize: 11, fontWeight: FontWeight.w700)),
    );
  }
}

class _QtyBtn extends StatelessWidget {
  const _QtyBtn({required this.icon, required this.onTap});
  final IconData icon;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return InkWell(
      onTap: onTap,
      child: Container(
        width: 34,
        height: 34,
        decoration: BoxDecoration(
          border: Border.all(color: MarketColors.line),
          borderRadius: BorderRadius.circular(6),
        ),
        child: Icon(icon, size: 18),
      ),
    );
  }
}

class _BottomIcon extends StatelessWidget {
  const _BottomIcon({required this.icon, required this.label, this.onTap});
  final IconData icon;
  final String label;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    return InkWell(
      onTap: onTap,
      child: SizedBox(
        width: 56,
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Icon(icon, color: MarketColors.accent, size: 22),
            const SizedBox(height: 2),
            Text(label, style: const TextStyle(fontSize: 10, color: MarketColors.accent, fontWeight: FontWeight.w600)),
          ],
        ),
      ),
    );
  }
}
