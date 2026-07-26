import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:intl/intl.dart';

import '../../core/api_client.dart';
import '../../core/auth_state.dart';
import '../../core/format.dart';
import '../../core/theme.dart';
import '../orders/orders_screens.dart';

class AccountScreen extends ConsumerWidget {
  const AccountScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final auth = ref.watch(authProvider);
    return ListView(
      padding: const EdgeInsets.fromLTRB(16, 12, 16, 100),
      children: [
        Text('Akun', style: Theme.of(context).textTheme.titleLarge?.copyWith(fontWeight: FontWeight.w800)),
        const SizedBox(height: 12),
        Material(
          color: Colors.white,
          borderRadius: BorderRadius.circular(16),
          child: Padding(
            padding: const EdgeInsets.all(16),
            child: auth.isLoggedIn
                ? Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(auth.namaLengkap ?? '', style: const TextStyle(fontWeight: FontWeight.w800, fontSize: 18)),
                      Text('@${auth.username} · ${auth.role}'),
                      if (auth.shopStatus != null) Text('Toko: ${auth.shopStatus}'),
                      const SizedBox(height: 12),
                      OutlinedButton(onPressed: () => ref.read(authProvider.notifier).logout(), child: const Text('Keluar')),
                    ],
                  )
                : Column(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      const Text('Belum login'),
                      const SizedBox(height: 8),
                      FilledButton(onPressed: () => context.push('/login'), child: const Text('Masuk')),
                    ],
                  ),
          ),
        ),
        const SizedBox(height: 16),
        if (auth.isLoggedIn) ...[
          _MenuTile(icon: Icons.badge_outlined, title: 'Profil & KYC', onTap: () => context.push('/profile')),
          _MenuTile(icon: Icons.two_wheeler_rounded, title: 'Ojek Al-RIWAF', onTap: () => context.push('/ojek')),
          _MenuTile(icon: Icons.sports_motorsports_outlined, title: 'Mode Driver', onTap: () => context.push('/ojek-driver')),
          _MenuTile(icon: Icons.account_balance_wallet_rounded, title: 'Saldo Wallet', onTap: () => context.push('/wallet')),
          _MenuTile(icon: Icons.inbox_outlined, title: 'Inbox transaksi', onTap: () => context.push('/inbox')),
          _MenuTile(icon: Icons.bolt_outlined, title: 'Token PLN', onTap: () => context.push('/ppob/token-pln')),
          _MenuTile(icon: Icons.store_mall_directory_outlined, title: 'Panel Penjual', onTap: () => context.push('/seller')),
          _MenuTile(icon: Icons.chat_outlined, title: 'Chat', onTap: () => context.push('/chat')),
          _MenuTile(icon: Icons.article_outlined, title: 'Portal berita', onTap: () => context.push('/portal')),
          _MenuTile(icon: Icons.savings_outlined, title: 'Kas masjid', onTap: () => context.push('/kas')),
        ],
      ],
    );
  }
}

class _MenuTile extends StatelessWidget {
  const _MenuTile({required this.icon, required this.title, required this.onTap});
  final IconData icon;
  final String title;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 8),
      child: Material(
        color: Colors.white,
        borderRadius: BorderRadius.circular(12),
        child: ListTile(leading: Icon(icon, color: AppColors.emerald), title: Text(title), onTap: onTap),
      ),
    );
  }
}

class SellerPanelScreen extends ConsumerStatefulWidget {
  const SellerPanelScreen({super.key});

  @override
  ConsumerState<SellerPanelScreen> createState() => _SellerPanelScreenState();
}

class _SellerPanelScreenState extends ConsumerState<SellerPanelScreen> with SingleTickerProviderStateMixin {
  late final TabController _tabs;
  Map<String, dynamic>? _shop;
  List<dynamic> _products = [];
  List<dynamic> _orders = [];
  Map<String, dynamic>? _finance;
  CourierLocationPinger? _pinger;
  String? _error;

  @override
  void initState() {
    super.initState();
    _tabs = TabController(length: 4, vsync: this);
    _load();
  }

  Future<void> _load() async {
    final dio = ref.read(dioProvider);
    try {
      try {
        final shopRes = await dio.get('/api/bazar/shops/me');
        _shop = Map<String, dynamic>.from(shopRes.data as Map);
        await ref.read(authProvider.notifier).updateShop(
              shopId: _shop!['id'] as int?,
              shopStatus: _shop!['status']?.toString(),
            );
      } on DioException catch (e) {
        if (e.response?.statusCode != 404) rethrow;
        _shop = null;
      }

      if (_shop?['status'] == 'Approved') {
        final p = await dio.get('/api/bazar/products/me');
        _products = p.data as List<dynamic>;
        final o = await dio.get('/api/bazar/orders/shop');
        _orders = o.data as List<dynamic>;
        final f = await dio.get('/api/bazar/finance/me');
        _finance = Map<String, dynamic>.from(f.data as Map);
      }
      setState(() {});
    } catch (e) {
      setState(() => _error = '$e');
    }
  }

  Future<void> _applyShop() async {
    final nama = TextEditingController();
    final alamat = TextEditingController();
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Ajukan Toko'),
        content: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            TextField(controller: nama, decoration: const InputDecoration(labelText: 'Nama toko')),
            TextField(controller: alamat, decoration: const InputDecoration(labelText: 'Alamat')),
          ],
        ),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Batal')),
          FilledButton(onPressed: () => Navigator.pop(ctx, true), child: const Text('Kirim')),
        ],
      ),
    );
    if (ok != true) return;
    await ref.read(dioProvider).post('/api/bazar/shops', data: {
      'namaToko': nama.text.trim(),
      'deskripsi': 'Toko jamaah',
      'alamat': alamat.text.trim(),
      'latitude': -6.2431,
      'longitude': 106.8025,
    });
    await _load();
  }

  Future<void> _addProduct() async {
    final nama = TextEditingController();
    final harga = TextEditingController();
    final stok = TextEditingController(text: '10');
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Tambah produk'),
        content: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            TextField(controller: nama, decoration: const InputDecoration(labelText: 'Nama')),
            TextField(controller: harga, decoration: const InputDecoration(labelText: 'Harga'), keyboardType: TextInputType.number),
            TextField(controller: stok, decoration: const InputDecoration(labelText: 'Stok awal'), keyboardType: TextInputType.number),
          ],
        ),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Batal')),
          FilledButton(onPressed: () => Navigator.pop(ctx, true), child: const Text('Simpan')),
        ],
      ),
    );
    if (ok != true) return;
    await ref.read(dioProvider).post('/api/bazar/products/me', data: {
      'nama': nama.text.trim(),
      'deskripsi': '',
      'harga': num.tryParse(harga.text) ?? 0,
      'stok': int.tryParse(stok.text) ?? 0,
      'isActive': true,
    });
    await _load();
  }

  Future<void> _stockIn(int productId) async {
    final qty = TextEditingController(text: '5');
    final ok = await showDialog<bool>(
      context: context,
      builder: (ctx) => AlertDialog(
        title: const Text('Tambah stok'),
        content: TextField(controller: qty, keyboardType: TextInputType.number, decoration: const InputDecoration(labelText: 'Qty')),
        actions: [
          TextButton(onPressed: () => Navigator.pop(ctx, false), child: const Text('Batal')),
          FilledButton(onPressed: () => Navigator.pop(ctx, true), child: const Text('OK')),
        ],
      ),
    );
    if (ok != true) return;
    await ref.read(dioProvider).post('/api/bazar/stock/me/in', data: {
      'productId': productId,
      'qty': int.tryParse(qty.text) ?? 0,
      'note': 'Restock',
    });
    await _load();
  }

  Future<void> _setStatus(int orderId, String status) async {
    await ref.read(dioProvider).put('/api/bazar/orders/$orderId/status', data: {'status': status});
    if (status == 'Mengantar') {
      _pinger?.stop();
      _pinger = CourierLocationPinger(ref.read(dioProvider), orderId);
      await _pinger!.start();
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          const SnackBar(content: Text('Tracking lokasi aktif saat mengantar')),
        );
      }
    }
    if (status == 'Selesai' || status == 'Batal') _pinger?.stop();
    await _load();
  }

  @override
  void dispose() {
    _pinger?.stop();
    _tabs.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final auth = ref.watch(authProvider);
    if (!auth.isLoggedIn) {
      return Scaffold(
        appBar: AppBar(title: const Text('Penjual')),
        body: Center(child: FilledButton(onPressed: () => context.push('/login'), child: const Text('Login dulu'))),
      );
    }

    if (_error != null) {
      return Scaffold(appBar: AppBar(title: const Text('Penjual')), body: Center(child: Text(_error!)));
    }

    if (_shop == null) {
      return Scaffold(
        appBar: AppBar(title: const Text('Penjual')),
        body: Center(
          child: FilledButton(onPressed: _applyShop, child: const Text('Ajukan toko baru')),
        ),
      );
    }

    if (_shop!['status'] != 'Approved') {
      return Scaffold(
        appBar: AppBar(title: const Text('Penjual')),
        body: Padding(
          padding: const EdgeInsets.all(24),
          child: Column(
            mainAxisAlignment: MainAxisAlignment.center,
            children: [
              Text('Toko: ${_shop!['namaToko']}', style: const TextStyle(fontWeight: FontWeight.w700, fontSize: 18)),
              const SizedBox(height: 8),
              Text('Status: ${_shop!['status']}'),
              const SizedBox(height: 8),
              const Text('Menunggu persetujuan admin CMS (/Admin/Shops).', textAlign: TextAlign.center),
              const SizedBox(height: 16),
              OutlinedButton(onPressed: _load, child: const Text('Refresh status')),
            ],
          ),
        ),
      );
    }

    return Scaffold(
      appBar: AppBar(
        title: Text(_shop!['namaToko']?.toString() ?? 'Toko'),
        bottom: TabBar(
          controller: _tabs,
          isScrollable: true,
          tabs: const [
            Tab(text: 'Produk'),
            Tab(text: 'Stok'),
            Tab(text: 'Order'),
            Tab(text: 'Laporan'),
          ],
        ),
      ),
      floatingActionButton: FloatingActionButton(
        onPressed: _addProduct,
        backgroundColor: AppColors.emerald,
        child: const Icon(Icons.add),
      ),
      body: TabBarView(
        controller: _tabs,
        children: [
          ListView(
            padding: const EdgeInsets.all(12),
            children: _products.map((raw) {
              final p = raw as Map<String, dynamic>;
              return ListTile(
                title: Text(p['nama']?.toString() ?? ''),
                subtitle: Text('${formatRp(p['harga'] ?? 0)} · stok ${p['stok']}'),
                trailing: Text(p['isActive'] == true ? 'Aktif' : 'Nonaktif'),
              );
            }).toList(),
          ),
          ListView(
            padding: const EdgeInsets.all(12),
            children: _products.map((raw) {
              final p = raw as Map<String, dynamic>;
              return ListTile(
                title: Text(p['nama']?.toString() ?? ''),
                subtitle: Text('Saldo: ${p['stok']}'),
                trailing: TextButton(onPressed: () => _stockIn(p['id'] as int), child: const Text('+ Stok')),
              );
            }).toList(),
          ),
          ListView(
            padding: const EdgeInsets.all(12),
            children: _orders.map((raw) {
              final o = raw as Map<String, dynamic>;
              final status = o['status']?.toString() ?? '';
              return Card(
                child: Padding(
                  padding: const EdgeInsets.all(12),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text('#${o['id']} · ${o['buyerName']}', style: const TextStyle(fontWeight: FontWeight.w700)),
                      Text('$status · ${formatRp(o['total'] ?? 0)}'),
                      Text(o['alamatKirim']?.toString() ?? ''),
                      const SizedBox(height: 8),
                      Wrap(
                        spacing: 6,
                        children: [
                          if (status == 'Baru')
                            FilledButton(onPressed: () => _setStatus(o['id'] as int, 'Diproses'), child: const Text('Proses')),
                          if (status == 'Diproses')
                            FilledButton(onPressed: () => _setStatus(o['id'] as int, 'Mengantar'), child: const Text('Antar')),
                          if (status == 'Mengantar')
                            FilledButton(onPressed: () => _setStatus(o['id'] as int, 'Selesai'), child: const Text('Selesai')),
                          if (status == 'Baru' || status == 'Diproses')
                            TextButton(onPressed: () => _setStatus(o['id'] as int, 'Batal'), child: const Text('Batal')),
                        ],
                      ),
                    ],
                  ),
                ),
              );
            }).toList(),
          ),
          ListView(
            padding: const EdgeInsets.all(16),
            children: [
              Text('Omzet COD', style: Theme.of(context).textTheme.titleMedium?.copyWith(fontWeight: FontWeight.w700)),
              Text(formatRp(_finance?['omzet'] ?? 0),
                  style: const TextStyle(fontSize: 28, fontWeight: FontWeight.w800, color: AppColors.emerald)),
              Text('${_finance?['orderCount'] ?? 0} order selesai'),
              const SizedBox(height: 16),
              const Text('Per produk', style: TextStyle(fontWeight: FontWeight.w700)),
              ...(((_finance?['byProduct'] as List?) ?? []).map((raw) {
                final p = raw as Map<String, dynamic>;
                return ListTile(
                  contentPadding: EdgeInsets.zero,
                  title: Text(p['name']?.toString() ?? ''),
                  subtitle: Text('Qty ${p['qty']}'),
                  trailing: Text(formatRp(p['omzet'] ?? 0)),
                );
              })),
              const SizedBox(height: 8),
              Text('Periode: ${_finance?['start']} — ${_finance?['end']}',
                  style: TextStyle(color: AppColors.muted, fontSize: 12)),
              Text(DateFormat('dd MMM yyyy HH:mm').format(DateTime.now()),
                  style: const TextStyle(color: AppColors.muted, fontSize: 11)),
            ],
          ),
        ],
      ),
    );
  }
}
