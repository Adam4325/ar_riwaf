import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:share_plus/share_plus.dart';

import '../../core/api_client.dart';
import '../../core/auth_state.dart';
import '../../core/format.dart';
import '../../core/theme.dart';
import '../wallet/wallet_screen.dart';

final tokenProductsProvider = FutureProvider<List<dynamic>>((ref) async {
  final res = await ref.watch(dioProvider).get('/api/ppob/products/token-pln');
  return res.data as List<dynamic>;
});

class TokenPlnScreen extends ConsumerStatefulWidget {
  const TokenPlnScreen({super.key});

  @override
  ConsumerState<TokenPlnScreen> createState() => _TokenPlnScreenState();
}

class _TokenPlnScreenState extends ConsumerState<TokenPlnScreen> {
  final _meter = TextEditingController();
  int _step = 1;
  bool _loading = false;
  String? _error;
  Map<String, dynamic>? _inquiry;
  Map<String, dynamic>? _selectedProduct;
  Map<String, dynamic>? _result;

  @override
  void dispose() {
    _meter.dispose();
    super.dispose();
  }

  Future<void> _doInquiry() async {
    final auth = ref.read(authProvider);
    if (!auth.isLoggedIn) {
      context.push('/login');
      return;
    }
    setState(() {
      _loading = true;
      _error = null;
    });
    try {
      final res = await ref.read(dioProvider).post('/api/ppob/pln/inquiry', data: {
        'customerNo': _meter.text.trim(),
      });
      setState(() {
        _inquiry = Map<String, dynamic>.from(res.data as Map);
        _step = 2;
      });
    } on DioException catch (e) {
      setState(() => _error = e.response?.data?['message']?.toString() ?? 'Inquiry gagal');
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _purchase() async {
    if (_selectedProduct == null) return;
    setState(() {
      _loading = true;
      _error = null;
    });
    try {
      final res = await ref.read(dioProvider).post('/api/ppob/pln/purchase', data: {
        'productId': _selectedProduct!['id'],
        'customerNo': _meter.text.trim(),
      });
      final data = Map<String, dynamic>.from(res.data as Map);
      setState(() {
        _result = Map<String, dynamic>.from(data['transaction'] as Map);
        _step = 4;
      });
      ref.invalidate(walletProvider);
    } on DioException catch (e) {
      final data = e.response?.data;
      if (data is Map && data['transaction'] != null) {
        setState(() {
          _result = Map<String, dynamic>.from(data['transaction'] as Map);
          _step = 4;
          _error = data['message']?.toString();
        });
      } else {
        setState(() => _error = data is Map ? data['message']?.toString() : 'Pembelian gagal');
      }
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  String _receiptText() {
    final r = _result;
    if (r == null) return '';
    return '''
AL-RIWAF · Token PLN
Status: ${r['status']}
Pelanggan: ${r['customerName']}
IDPEL/Meter: ${r['customerNo']}
Daya: ${r['segmentPower']}
Produk: ${r['productName']}
Bayar: ${formatRp(r['sellPrice'] as num? ?? 0)}
TOKEN: ${r['token'] ?? r['sn'] ?? '-'}
Ref: ${r['refId']}
'''.trim();
  }

  @override
  Widget build(BuildContext context) {
    final products = ref.watch(tokenProductsProvider);
    final wallet = ref.watch(walletProvider);

    return Scaffold(
      backgroundColor: const Color(0xFFF4F6F5),
      appBar: AppBar(
        title: const Text('Token PLN', style: TextStyle(fontWeight: FontWeight.w800)),
        backgroundColor: Colors.white,
        actions: [
          TextButton(onPressed: () => context.push('/wallet'), child: const Text('Saldo')),
        ],
      ),
      body: ListView(
        padding: const EdgeInsets.all(16),
        children: [
          wallet.when(
            data: (d) => Text('Saldo: ${formatRp(d['balance'] as num? ?? 0)}',
                style: const TextStyle(fontWeight: FontWeight.w700, color: AppColors.emerald)),
            loading: () => const SizedBox.shrink(),
            error: (_, _) => TextButton(
              onPressed: () => context.push('/login'),
              child: const Text('Login untuk cek saldo'),
            ),
          ),
          const SizedBox(height: 12),
          if (_step == 1) ...[
            TextField(
              controller: _meter,
              keyboardType: TextInputType.number,
              inputFormatters: [FilteringTextInputFormatter.digitsOnly],
              decoration: const InputDecoration(
                labelText: 'No. Meter / IDPEL',
                hintText: 'Contoh 12345678901',
              ),
            ),
            if (_error != null) ...[
              const SizedBox(height: 8),
              Text(_error!, style: const TextStyle(color: Colors.red)),
            ],
            const SizedBox(height: 14),
            FilledButton(
              onPressed: _loading ? null : _doInquiry,
              child: Text(_loading ? 'Cek...' : 'Cek Pelanggan'),
            ),
          ],
          if (_step >= 2 && _inquiry != null) ...[
            _infoCard(_inquiry!),
            const SizedBox(height: 14),
            const Text('Pilih nominal', style: TextStyle(fontWeight: FontWeight.w800, fontSize: 16)),
            const SizedBox(height: 8),
            products.when(
              loading: () => const Center(child: CircularProgressIndicator()),
              error: (e, _) => Text('$e'),
              data: (items) => Column(
                children: items.map((raw) {
                  final p = Map<String, dynamic>.from(raw as Map);
                  final selected = _selectedProduct?['id'] == p['id'];
                  return Container(
                    margin: const EdgeInsets.only(bottom: 8),
                    child: Material(
                      color: Colors.white,
                      borderRadius: BorderRadius.circular(12),
                      child: InkWell(
                        borderRadius: BorderRadius.circular(12),
                        onTap: () => setState(() {
                          _selectedProduct = p;
                          _step = 3;
                          _error = null;
                        }),
                        child: Container(
                          padding: const EdgeInsets.all(14),
                          decoration: BoxDecoration(
                            borderRadius: BorderRadius.circular(12),
                            border: Border.all(color: selected ? AppColors.emerald : const Color(0xFFE6EEE9), width: selected ? 2 : 1),
                          ),
                          child: Row(
                            children: [
                              Expanded(
                                child: Column(
                                  crossAxisAlignment: CrossAxisAlignment.start,
                                  children: [
                                    Text(p['name']?.toString() ?? '', style: const TextStyle(fontWeight: FontWeight.w800)),
                                    Text('Bayar ${formatRp(p['sellPrice'] as num)}',
                                        style: const TextStyle(color: AppColors.emerald, fontWeight: FontWeight.w700)),
                                  ],
                                ),
                              ),
                              if (selected) const Icon(Icons.check_circle, color: AppColors.emerald),
                            ],
                          ),
                        ),
                      ),
                    ),
                  );
                }).toList(),
              ),
            ),
          ],
          if (_step == 3 && _selectedProduct != null) ...[
            const SizedBox(height: 8),
            FilledButton(
              onPressed: _loading ? null : _purchase,
              child: Text(_loading ? 'Memproses...' : 'Bayar dari Saldo · ${formatRp(_selectedProduct!['sellPrice'] as num)}'),
            ),
            if (_error != null) Text(_error!, style: const TextStyle(color: Colors.red)),
            TextButton(onPressed: () => context.push('/wallet'), child: const Text('Isi saldo dulu')),
          ],
          if (_step == 4 && _result != null) ...[
            const SizedBox(height: 8),
            _receiptCard(_result!),
            const SizedBox(height: 12),
            FilledButton.icon(
              onPressed: () => SharePlus.instance.share(ShareParams(text: _receiptText())),
              icon: const Icon(Icons.share),
              label: const Text('Bagikan Struk'),
            ),
            const SizedBox(height: 8),
            OutlinedButton(
              onPressed: () {
                Clipboard.setData(ClipboardData(text: '${_result!['token'] ?? _result!['sn'] ?? ''}'));
                ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Token disalin')));
              },
              child: const Text('Salin Token'),
            ),
            TextButton(onPressed: () => context.push('/inbox'), child: const Text('Lihat Inbox')),
            TextButton(
              onPressed: () => setState(() {
                _step = 1;
                _inquiry = null;
                _selectedProduct = null;
                _result = null;
                _error = null;
                _meter.clear();
              }),
              child: const Text('Transaksi baru'),
            ),
          ],
        ],
      ),
    );
  }

  Widget _infoCard(Map<String, dynamic> i) {
    return Container(
      width: double.infinity,
      padding: const EdgeInsets.all(14),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(14),
        border: Border.all(color: const Color(0xFFE6EEE9)),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(i['name']?.toString() ?? '-', style: const TextStyle(fontWeight: FontWeight.w800, fontSize: 16)),
          const SizedBox(height: 4),
          Text('IDPEL: ${i['customerNo']}'),
          Text('Meter: ${i['meterNo']}'),
          Text('Daya: ${i['segmentPower']}'),
        ],
      ),
    );
  }

  Widget _receiptCard(Map<String, dynamic> r) {
    final ok = r['status']?.toString() == 'Success';
    return Container(
      width: double.infinity,
      padding: const EdgeInsets.all(16),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(16),
        border: Border.all(color: ok ? AppColors.emerald : Colors.red.shade200),
      ),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Text(ok ? 'Pembelian Berhasil' : 'Status: ${r['status']}',
              style: TextStyle(fontWeight: FontWeight.w900, fontSize: 18, color: ok ? AppColors.emerald : Colors.red)),
          const SizedBox(height: 10),
          Text('TOKEN', style: TextStyle(fontSize: 11, color: AppColors.muted, fontWeight: FontWeight.w700)),
          SelectableText(
            '${r['token'] ?? r['sn'] ?? '-'}',
            style: const TextStyle(fontSize: 22, fontWeight: FontWeight.w900, letterSpacing: 1.2),
          ),
          const Divider(height: 22),
          Text('Pelanggan: ${r['customerName']}'),
          Text('IDPEL: ${r['customerNo']}'),
          Text('Daya: ${r['segmentPower']}'),
          Text('Produk: ${r['productName']}'),
          Text('Bayar: ${formatRp(r['sellPrice'] as num? ?? 0)}'),
          Text('Ref: ${r['refId']}', style: const TextStyle(fontSize: 12, color: AppColors.muted)),
          if (_error != null) ...[
            const SizedBox(height: 8),
            Text(_error!, style: const TextStyle(color: Colors.red)),
          ],
        ],
      ),
    );
  }
}
