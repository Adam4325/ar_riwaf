import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:intl/intl.dart';

import '../../core/api_client.dart';
import '../../core/auth_state.dart';
import '../../core/format.dart';
import '../../core/theme.dart';

final walletProvider = FutureProvider<Map<String, dynamic>>((ref) async {
  final res = await ref.watch(dioProvider).get('/api/wallet');
  return Map<String, dynamic>.from(res.data as Map);
});

class WalletScreen extends ConsumerStatefulWidget {
  const WalletScreen({super.key});

  @override
  ConsumerState<WalletScreen> createState() => _WalletScreenState();
}

class _WalletScreenState extends ConsumerState<WalletScreen> {
  final _amount = TextEditingController(text: '50000');
  bool _loading = false;

  @override
  void dispose() {
    _amount.dispose();
    super.dispose();
  }

  Future<void> _topUp() async {
    final auth = ref.read(authProvider);
    if (!auth.isLoggedIn) {
      context.push('/login');
      return;
    }
    final nominal = num.tryParse(_amount.text.replaceAll('.', '').replaceAll(',', '')) ?? 0;
    setState(() => _loading = true);
    try {
      final res = await ref.read(dioProvider).post('/api/wallet/topup', data: {'amount': nominal});
      final d = Map<String, dynamic>.from(res.data as Map);
      if (!mounted) return;
      await showModalBottomSheet<void>(
        context: context,
        isScrollControlled: true,
        shape: const RoundedRectangleBorder(borderRadius: BorderRadius.vertical(top: Radius.circular(18))),
        builder: (ctx) => Padding(
          padding: const EdgeInsets.fromLTRB(20, 16, 20, 28),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              const Text('Transfer ke VA BSI', style: TextStyle(fontSize: 18, fontWeight: FontWeight.w800)),
              const SizedBox(height: 8),
              Text(d['instructions']?.toString() ?? '', style: const TextStyle(color: AppColors.muted, height: 1.4)),
              const SizedBox(height: 12),
              Container(
                padding: const EdgeInsets.all(14),
                decoration: BoxDecoration(color: const Color(0xFFE8F5EF), borderRadius: BorderRadius.circular(12)),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    const Text('Nomor VA', style: TextStyle(fontSize: 12, color: AppColors.muted)),
                    Row(
                      children: [
                        Expanded(
                          child: Text('${d['vaNumber']}', style: const TextStyle(fontSize: 20, fontWeight: FontWeight.w900)),
                        ),
                        IconButton(
                          onPressed: () {
                            Clipboard.setData(ClipboardData(text: '${d['vaNumber']}'));
                            ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('VA disalin')));
                          },
                          icon: const Icon(Icons.copy, color: AppColors.emerald),
                        ),
                      ],
                    ),
                    Text('Nominal: ${formatRp(d['amount'] as num)}', style: const TextStyle(fontWeight: FontWeight.w700)),
                  ],
                ),
              ),
              const SizedBox(height: 12),
              FilledButton(
                onPressed: () async {
                  Navigator.pop(ctx);
                  await _simulatePay(d['id'] as int);
                },
                child: const Text('Simulasikan bayar (Dev)'),
              ),
              TextButton(onPressed: () => Navigator.pop(ctx), child: const Text('Tutup')),
            ],
          ),
        ),
      );
      ref.invalidate(walletProvider);
    } on DioException catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text(e.response?.data?['message']?.toString() ?? 'Top-up gagal')),
        );
      }
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _simulatePay(int id) async {
    try {
      final res = await ref.read(dioProvider).post('/api/wallet/topup/$id/simulate-pay');
      final msg = (res.data as Map)['message']?.toString() ?? 'OK';
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(msg)));
      }
      ref.invalidate(walletProvider);
    } on DioException catch (e) {
      if (mounted) {
        ScaffoldMessenger.of(context).showSnackBar(
          SnackBar(content: Text(e.response?.data?['message']?.toString() ?? 'Gagal')),
        );
      }
    }
  }

  @override
  Widget build(BuildContext context) {
    final wallet = ref.watch(walletProvider);
    final auth = ref.watch(authProvider);

    return Scaffold(
      backgroundColor: const Color(0xFFF4F6F5),
      appBar: AppBar(
        title: const Text('Saldo Wallet', style: TextStyle(fontWeight: FontWeight.w800)),
        backgroundColor: Colors.white,
        actions: [
          IconButton(onPressed: () => context.push('/inbox'), icon: const Icon(Icons.inbox_outlined)),
        ],
      ),
      body: !auth.isLoggedIn
          ? Center(
              child: FilledButton(onPressed: () => context.push('/login'), child: const Text('Login dulu')),
            )
          : ListView(
              padding: const EdgeInsets.all(16),
              children: [
                Container(
                  padding: const EdgeInsets.all(20),
                  decoration: BoxDecoration(
                    gradient: const LinearGradient(colors: [AppColors.emeraldDeep, AppColors.emerald]),
                    borderRadius: BorderRadius.circular(18),
                  ),
                  child: wallet.when(
                    loading: () => const Center(child: CircularProgressIndicator(color: Colors.white)),
                    error: (e, _) => Text('Gagal memuat: $e', style: const TextStyle(color: Colors.white)),
                    data: (d) => Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Text('Saldo tersedia', style: TextStyle(color: Colors.white.withValues(alpha: 0.85))),
                        const SizedBox(height: 6),
                        Text(
                          formatRp(d['balance'] as num? ?? 0),
                          style: const TextStyle(color: Colors.white, fontSize: 32, fontWeight: FontWeight.w900),
                        ),
                      ],
                    ),
                  ),
                ),
                const SizedBox(height: 18),
                const Text('Top-up via BSI VA', style: TextStyle(fontWeight: FontWeight.w800, fontSize: 16)),
                const SizedBox(height: 8),
                TextField(
                  controller: _amount,
                  keyboardType: TextInputType.number,
                  decoration: const InputDecoration(
                    labelText: 'Nominal (min. 10.000)',
                    prefixText: 'Rp ',
                  ),
                ),
                const SizedBox(height: 12),
                FilledButton(
                  onPressed: _loading ? null : _topUp,
                  child: Text(_loading ? 'Memproses...' : 'Buat Virtual Account'),
                ),
                const SizedBox(height: 8),
                const Text(
                  'Setelah transfer, di production webhook BSI akan mengkredit saldo. Di mode dev, gunakan tombol simulasi.',
                  style: TextStyle(color: AppColors.muted, fontSize: 12, height: 1.35),
                ),
              ],
            ),
    );
  }
}

String formatLedgerTime(dynamic iso) {
  try {
    return DateFormat('dd MMM yyyy HH:mm').format(DateTime.parse(iso.toString()).toLocal());
  } catch (_) {
    return '$iso';
  }
}
