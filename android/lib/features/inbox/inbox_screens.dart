import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:intl/intl.dart';
import 'package:share_plus/share_plus.dart';

import '../../core/api_client.dart';
import '../../core/auth_state.dart';
import '../../core/theme.dart';

final inboxProvider = FutureProvider<Map<String, dynamic>>((ref) async {
  final res = await ref.watch(dioProvider).get('/api/inbox');
  return Map<String, dynamic>.from(res.data as Map);
});

class InboxScreen extends ConsumerWidget {
  const InboxScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final auth = ref.watch(authProvider);
    final inbox = ref.watch(inboxProvider);

    return Scaffold(
      backgroundColor: const Color(0xFFF4F6F5),
      appBar: AppBar(
        title: const Text('Inbox', style: TextStyle(fontWeight: FontWeight.w800)),
        backgroundColor: Colors.white,
        actions: [
          IconButton(
            onPressed: () async {
              try {
                await ref.read(dioProvider).post('/api/inbox/read-all');
                ref.invalidate(inboxProvider);
              } catch (_) {}
            },
            icon: const Icon(Icons.done_all),
          ),
        ],
      ),
      body: !auth.isLoggedIn
          ? Center(child: FilledButton(onPressed: () => context.push('/login'), child: const Text('Login')))
          : inbox.when(
              loading: () => const Center(child: CircularProgressIndicator()),
              error: (e, _) => Center(child: Text('$e')),
              data: (data) {
                final items = (data['items'] as List?) ?? [];
                if (items.isEmpty) {
                  return const Center(child: Text('Inbox kosong', style: TextStyle(color: AppColors.muted)));
                }
                return RefreshIndicator(
                  onRefresh: () async => ref.invalidate(inboxProvider),
                  child: ListView.separated(
                    padding: const EdgeInsets.all(12),
                    itemCount: items.length,
                    separatorBuilder: (_, _) => const SizedBox(height: 8),
                    itemBuilder: (_, i) {
                      final m = Map<String, dynamic>.from(items[i] as Map);
                      final read = m['isRead'] == true;
                      DateTime? dt;
                      try {
                        dt = DateTime.parse(m['createdAt'].toString()).toLocal();
                      } catch (_) {}
                      return Material(
                        color: Colors.white,
                        borderRadius: BorderRadius.circular(12),
                        child: InkWell(
                          borderRadius: BorderRadius.circular(12),
                          onTap: () => context.push('/inbox/${m['id']}'),
                          child: Container(
                            padding: const EdgeInsets.all(14),
                            decoration: BoxDecoration(
                              borderRadius: BorderRadius.circular(12),
                              border: Border.all(color: const Color(0xFFE6EEE9)),
                            ),
                            child: Row(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                Icon(
                                  m['type'] == 'PpobReceipt' ? Icons.bolt : Icons.account_balance_wallet_outlined,
                                  color: AppColors.emerald,
                                ),
                                const SizedBox(width: 10),
                                Expanded(
                                  child: Column(
                                    crossAxisAlignment: CrossAxisAlignment.start,
                                    children: [
                                      Text(
                                        m['title']?.toString() ?? '',
                                        style: TextStyle(
                                          fontWeight: read ? FontWeight.w600 : FontWeight.w800,
                                          fontSize: 14.5,
                                        ),
                                      ),
                                      const SizedBox(height: 4),
                                      Text(
                                        m['body']?.toString() ?? '',
                                        maxLines: 2,
                                        overflow: TextOverflow.ellipsis,
                                        style: const TextStyle(color: AppColors.muted, fontSize: 12.5, height: 1.3),
                                      ),
                                      if (dt != null)
                                        Text(
                                          DateFormat('dd MMM yyyy HH:mm').format(dt),
                                          style: const TextStyle(fontSize: 11, color: AppColors.muted),
                                        ),
                                    ],
                                  ),
                                ),
                                if (!read)
                                  Container(
                                    width: 8,
                                    height: 8,
                                    margin: const EdgeInsets.only(top: 6),
                                    decoration: const BoxDecoration(color: AppColors.amber, shape: BoxShape.circle),
                                  ),
                              ],
                            ),
                          ),
                        ),
                      );
                    },
                  ),
                );
              },
            ),
    );
  }
}

class InboxDetailScreen extends ConsumerStatefulWidget {
  const InboxDetailScreen({super.key, required this.id});
  final int id;

  @override
  ConsumerState<InboxDetailScreen> createState() => _InboxDetailScreenState();
}

class _InboxDetailScreenState extends ConsumerState<InboxDetailScreen> {
  Map<String, dynamic>? _data;
  String? _error;
  bool _loading = true;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    try {
      final res = await ref.read(dioProvider).get('/api/inbox/${widget.id}');
      setState(() {
        _data = Map<String, dynamic>.from(res.data as Map);
        _loading = false;
      });
      ref.invalidate(inboxProvider);
    } on DioException catch (e) {
      setState(() {
        _error = e.message;
        _loading = false;
      });
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: const Text('Detail Inbox', style: TextStyle(fontWeight: FontWeight.w800)),
        backgroundColor: Colors.white,
        actions: [
          if (_data != null)
            IconButton(
              onPressed: () => SharePlus.instance.share(
                ShareParams(text: '${_data!['title']}\n\n${_data!['body']}'),
              ),
              icon: const Icon(Icons.share),
            ),
        ],
      ),
      body: _loading
          ? const Center(child: CircularProgressIndicator())
          : _error != null
              ? Center(child: Text(_error!))
              : ListView(
                  padding: const EdgeInsets.all(20),
                  children: [
                    Text(_data!['title']?.toString() ?? '',
                        style: const TextStyle(fontSize: 20, fontWeight: FontWeight.w900)),
                    const SizedBox(height: 12),
                    SelectableText(
                      _data!['body']?.toString() ?? '',
                      style: const TextStyle(height: 1.45, fontSize: 15),
                    ),
                  ],
                ),
    );
  }
}
