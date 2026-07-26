import 'package:cached_network_image/cached_network_image.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:geolocator/geolocator.dart';
import 'package:go_router/go_router.dart';

import 'package:dio/dio.dart';

import '../../core/api_client.dart';
import '../../core/auth_state.dart';
import '../../core/config.dart';
import '../../core/format.dart';
import '../../core/marketplace_theme.dart';
import '../../core/nav.dart';
import 'cart_state.dart';

class CheckoutScreen extends ConsumerStatefulWidget {
  const CheckoutScreen({super.key});

  @override
  ConsumerState<CheckoutScreen> createState() => _CheckoutScreenState();
}

class _CheckoutScreenState extends ConsumerState<CheckoutScreen> {
  final _nama = TextEditingController();
  final _telepon = TextEditingController();
  final _alamat = TextEditingController();
  final _pesan = TextEditingController();
  bool _loading = false;
  double _lat = -6.2431;
  double _lng = 106.8025;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) {
      final auth = ref.read(authProvider);
      _nama.text = auth.namaLengkap ?? '';
      final cart = ref.read(cartProvider);
      if (cart.isNotEmpty && _alamat.text.isEmpty) {
        _alamat.text = '';
      }
      _detectLocation();
    });
  }

  Future<void> _detectLocation() async {
    try {
      var permission = await Geolocator.checkPermission();
      if (permission == LocationPermission.denied) {
        permission = await Geolocator.requestPermission();
      }
      if (permission == LocationPermission.denied || permission == LocationPermission.deniedForever) {
        return;
      }
      final pos = await Geolocator.getCurrentPosition();
      if (!mounted) return;
      setState(() {
        _lat = pos.latitude;
        _lng = pos.longitude;
      });
    } catch (_) {}
  }

  @override
  void dispose() {
    _nama.dispose();
    _telepon.dispose();
    _alamat.dispose();
    _pesan.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    final auth = ref.read(authProvider);
    if (!auth.isLoggedIn) {
      context.push('/login');
      return;
    }
    final cart = ref.read(cartProvider);
    if (cart.isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Keranjang kosong')));
      return;
    }
    if (_alamat.text.trim().isEmpty) {
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Alamat kirim wajib diisi')));
      return;
    }

    setState(() => _loading = true);
    try {
      final shopId = cart.first.shopId;
      final res = await ref.read(dioProvider).post('/api/bazar/orders', data: {
        'shopId': shopId,
        'alamatKirim': '${_nama.text.trim()} · ${_telepon.text.trim()}\n${_alamat.text.trim()}',
        'latitude': _lat,
        'longitude': _lng,
        'note': _pesan.text.trim(),
        'items': cart.map((e) => {'productId': e.productId, 'qty': e.qty}).toList(),
      });
      ref.read(cartProvider.notifier).clear();
      final orderId = res.data['id'];
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Pesanan COD berhasil dibuat')));
      if (orderId != null) {
        context.go('/orders/$orderId');
      } else {
        context.go('/orders');
      }
    } on DioException catch (e) {
      if (!mounted) return;
      final status = e.response?.statusCode;
      final msg = e.response?.data is Map
          ? (e.response!.data['message']?.toString() ?? e.message)
          : e.message;
      if (status == 401 || status == 403) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(content: Text('Silakan login sebagai pembeli dulu')),
        );
        context.push('/login');
      } else {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text(msg ?? 'Gagal membuat pesanan ($status)')),
        );
      }
    } catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text('Gagal: $e')));
      }
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  PreferredSizeWidget _appBar() => AppBar(
        title: const Text('Checkout', style: TextStyle(fontWeight: FontWeight.w800)),
        backgroundColor: Colors.white,
        foregroundColor: MarketColors.ink,
        leading: IconButton(
          icon: const Icon(Icons.arrow_back),
          onPressed: () => goBackOr(context),
        ),
      );

  @override
  Widget build(BuildContext context) {
    final cart = ref.watch(cartProvider);
    final total = ref.read(cartProvider.notifier).total;

    if (cart.isEmpty) {
      return PopScope(
        canPop: false,
        onPopInvokedWithResult: (didPop, _) {
          if (!didPop) goBackOr(context);
        },
        child: Scaffold(
          appBar: _appBar(),
          body: Center(
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                const Text('Keranjang kosong', style: TextStyle(color: MarketColors.muted)),
                const SizedBox(height: 12),
                FilledButton(
                  style: FilledButton.styleFrom(backgroundColor: MarketColors.accent),
                  onPressed: () => context.go('/bazar'),
                  child: const Text('Belanja dulu'),
                ),
              ],
            ),
          ),
        ),
      );
    }

    final shopName = cart.first.shopName;

    return PopScope(
      canPop: false,
      onPopInvokedWithResult: (didPop, _) {
        if (!didPop) goBackOr(context);
      },
      child: Scaffold(
      backgroundColor: MarketColors.bg,
      appBar: _appBar(),
      body: ListView(
        padding: const EdgeInsets.only(bottom: 100),
        children: [
          _Section(
            child: Row(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                const Icon(Icons.location_on, color: MarketColors.accent),
                const SizedBox(width: 10),
                Expanded(
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      const Text('Alamat Pengiriman', style: TextStyle(fontWeight: FontWeight.w800)),
                      const SizedBox(height: 8),
                      TextField(
                        controller: _nama,
                        decoration: const InputDecoration(
                          labelText: 'Nama penerima',
                          isDense: true,
                          border: OutlineInputBorder(),
                        ),
                      ),
                      const SizedBox(height: 8),
                      TextField(
                        controller: _telepon,
                        keyboardType: TextInputType.phone,
                        decoration: const InputDecoration(
                          labelText: 'No. telepon',
                          isDense: true,
                          border: OutlineInputBorder(),
                        ),
                      ),
                      const SizedBox(height: 8),
                      TextField(
                        controller: _alamat,
                        maxLines: 3,
                        decoration: const InputDecoration(
                          labelText: 'Alamat lengkap',
                          alignLabelWithHint: true,
                          border: OutlineInputBorder(),
                        ),
                      ),
                      const SizedBox(height: 6),
                      Text(
                        'Pin lokasi: ${_lat.toStringAsFixed(5)}, ${_lng.toStringAsFixed(5)}',
                        style: const TextStyle(fontSize: 11, color: MarketColors.muted),
                      ),
                    ],
                  ),
                ),
              ],
            ),
          ),
          const SizedBox(height: 8),
          _Section(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Row(
                  children: [
                    Container(
                      padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 2),
                      decoration: BoxDecoration(
                        color: MarketColors.soft,
                        borderRadius: BorderRadius.circular(4),
                      ),
                      child: const Text('TOKO', style: TextStyle(color: MarketColors.accent, fontSize: 10, fontWeight: FontWeight.w800)),
                    ),
                    const SizedBox(width: 8),
                    Expanded(child: Text(shopName, style: const TextStyle(fontWeight: FontWeight.w800))),
                  ],
                ),
                const SizedBox(height: 12),
                ...cart.map((line) {
                  final img = AppConfig.uploadUrl('products', line.imageFile);
                  return Padding(
                    padding: const EdgeInsets.only(bottom: 12),
                    child: Row(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        ClipRRect(
                          borderRadius: BorderRadius.circular(6),
                          child: Container(
                            width: 64,
                            height: 64,
                            color: const Color(0xFFF3F3F3),
                            child: img.isEmpty
                                ? const Icon(Icons.image, color: MarketColors.muted)
                                : CachedNetworkImage(imageUrl: img, fit: BoxFit.cover),
                          ),
                        ),
                        const SizedBox(width: 10),
                        Expanded(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.start,
                            children: [
                              Text(line.nama, maxLines: 2, overflow: TextOverflow.ellipsis, style: const TextStyle(fontWeight: FontWeight.w600)),
                              const SizedBox(height: 4),
                              Text(formatRp(line.harga),
                                  style: const TextStyle(color: MarketColors.accent, fontWeight: FontWeight.w800)),
                            ],
                          ),
                        ),
                        Text('x${line.qty}', style: const TextStyle(color: MarketColors.muted)),
                      ],
                    ),
                  );
                }),
              ],
            ),
          ),
          const SizedBox(height: 8),
          _Section(
            child: Column(
              children: [
                TextField(
                  controller: _pesan,
                  decoration: const InputDecoration(
                    labelText: 'Pesan untuk penjual',
                    hintText: 'Tinggalkan pesan',
                    border: OutlineInputBorder(),
                    isDense: true,
                  ),
                ),
                const SizedBox(height: 12),
                Container(
                  width: double.infinity,
                  padding: const EdgeInsets.all(12),
                  decoration: BoxDecoration(
                    border: Border.all(color: MarketColors.cod.withValues(alpha: 0.5)),
                    borderRadius: BorderRadius.circular(8),
                    color: MarketColors.cod.withValues(alpha: 0.06),
                  ),
                  child: const Row(
                    children: [
                      Icon(Icons.payments_outlined, color: MarketColors.cod),
                      SizedBox(width: 10),
                      Expanded(
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Text('COD (Bayar di tempat)', style: TextStyle(fontWeight: FontWeight.w800)),
                            Text('Bayar tunai saat barang diterima', style: TextStyle(fontSize: 12, color: MarketColors.muted)),
                          ],
                        ),
                      ),
                      Icon(Icons.check_circle, color: MarketColors.cod),
                    ],
                  ),
                ),
              ],
            ),
          ),
          const SizedBox(height: 8),
          _Section(
            child: Column(
              children: [
                _row('Subtotal produk', formatRp(total)),
                _row('Ongkir', 'COD · Rp0'),
                const Divider(height: 20),
                _row('Total pembayaran', formatRp(total), bold: true, accent: true),
              ],
            ),
          ),
        ],
      ),
      bottomNavigationBar: SafeArea(
        child: Container(
          padding: const EdgeInsets.fromLTRB(14, 10, 14, 10),
          decoration: const BoxDecoration(
            color: Colors.white,
            boxShadow: [BoxShadow(color: Colors.black12, blurRadius: 8, offset: Offset(0, -2))],
          ),
          child: Row(
            children: [
              Expanded(
                child: Column(
                  mainAxisSize: MainAxisSize.min,
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    const Text('Total', style: TextStyle(fontSize: 12, color: MarketColors.muted)),
                    Text(
                      formatRp(total),
                      style: const TextStyle(color: MarketColors.accent, fontWeight: FontWeight.w900, fontSize: 20),
                    ),
                  ],
                ),
              ),
              SizedBox(
                height: 46,
                child: FilledButton(
                  style: FilledButton.styleFrom(
                    backgroundColor: MarketColors.accent,
                    padding: const EdgeInsets.symmetric(horizontal: 22),
                    shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(8)),
                  ),
                  onPressed: _loading ? null : _submit,
                  child: Text(_loading ? 'Memproses...' : 'Buat Pesanan', style: const TextStyle(fontWeight: FontWeight.w800)),
                ),
              ),
            ],
          ),
        ),
      ),
    ),
    );
  }

  Widget _row(String label, String value, {bool bold = false, bool accent = false}) {
    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 4),
      child: Row(
        children: [
          Expanded(child: Text(label, style: TextStyle(color: MarketColors.muted, fontWeight: bold ? FontWeight.w700 : FontWeight.w500))),
          Text(
            value,
            style: TextStyle(
              fontWeight: bold ? FontWeight.w900 : FontWeight.w700,
              color: accent ? MarketColors.accent : MarketColors.ink,
              fontSize: bold ? 16 : 13.5,
            ),
          ),
        ],
      ),
    );
  }
}

class _Section extends StatelessWidget {
  const _Section({required this.child});
  final Widget child;

  @override
  Widget build(BuildContext context) {
    return Container(
      width: double.infinity,
      color: Colors.white,
      padding: const EdgeInsets.all(14),
      child: child,
    );
  }
}
