import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../core/api_client.dart';
import '../../core/auth_state.dart';
import '../../core/theme.dart';

/// FCM stub — pasang firebase_messaging setelah google-services.json tersedia.
class FcmStub {
  static Future<void> initAndRegister(WidgetRef ref) async {
    // TODO: Firebase.initializeApp + getToken + POST /api/app/fcm/register
  }
}

final chatThreadsProvider = FutureProvider<List<dynamic>>((ref) async {
  if (!ref.watch(authProvider).isLoggedIn) return [];
  final res = await ref.watch(dioProvider).get('/api/bazar/chat/threads');
  return res.data as List<dynamic>;
});

class ChatThreadsScreen extends ConsumerWidget {
  const ChatThreadsScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final auth = ref.watch(authProvider);
    if (!auth.isLoggedIn) {
      return Scaffold(
        appBar: AppBar(title: const Text('Chat')),
        body: Center(child: FilledButton(onPressed: () => context.push('/login'), child: const Text('Login'))),
      );
    }

    final threads = ref.watch(chatThreadsProvider);
    return Scaffold(
      appBar: AppBar(title: const Text('Chat')),
      body: threads.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (e, _) => Center(child: Text('$e')),
        data: (list) => ListView.separated(
          itemCount: list.length,
          separatorBuilder: (_, _) => const Divider(height: 1),
          itemBuilder: (_, i) {
            final t = list[i] as Map<String, dynamic>;
            return ListTile(
              title: Text('${t['shopName']} · Order #${t['orderId']}'),
              subtitle: Text(t['lastMessage']?.toString() ?? 'Belum ada pesan'),
              onTap: () => context.push('/chat/${t['id']}'),
            );
          },
        ),
      ),
    );
  }
}

class ChatRoomScreen extends ConsumerStatefulWidget {
  const ChatRoomScreen({super.key, required this.threadId});
  final int threadId;

  @override
  ConsumerState<ChatRoomScreen> createState() => _ChatRoomScreenState();
}

class _ChatRoomScreenState extends ConsumerState<ChatRoomScreen> {
  final _ctrl = TextEditingController();
  List<dynamic> _messages = [];
  bool _loading = true;

  @override
  void initState() {
    super.initState();
    _load();
  }

  Future<void> _load() async {
    final res = await ref.read(dioProvider).get('/api/bazar/chat/threads/${widget.threadId}/messages');
    final data = res.data as Map<String, dynamic>;
    setState(() {
      _messages = (data['items'] as List?) ?? [];
      _loading = false;
    });
  }

  Future<void> _send() async {
    final body = _ctrl.text.trim();
    if (body.isEmpty) return;
    _ctrl.clear();
    await ref.read(dioProvider).post('/api/bazar/chat/threads/${widget.threadId}/messages', data: {'body': body});
    await _load();
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: Text('Chat #${widget.threadId}')),
      body: Column(
        children: [
          Expanded(
            child: _loading
                ? const Center(child: CircularProgressIndicator())
                : ListView.builder(
                    padding: const EdgeInsets.all(12),
                    itemCount: _messages.length,
                    itemBuilder: (_, i) {
                      final m = _messages[i] as Map<String, dynamic>;
                      return Align(
                        alignment: Alignment.centerLeft,
                        child: Container(
                          margin: const EdgeInsets.only(bottom: 8),
                          padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 8),
                          decoration: BoxDecoration(
                            color: Colors.white,
                            borderRadius: BorderRadius.circular(12),
                            border: Border.all(color: const Color(0xFFE0E8E3)),
                          ),
                          child: Text(m['body']?.toString() ?? ''),
                        ),
                      );
                    },
                  ),
          ),
          SafeArea(
            child: Padding(
              padding: const EdgeInsets.fromLTRB(12, 0, 12, 12),
              child: Row(
                children: [
                  Expanded(child: TextField(controller: _ctrl, decoration: const InputDecoration(hintText: 'Tulis pesan...'))),
                  IconButton(onPressed: _send, icon: const Icon(Icons.send, color: AppColors.emerald)),
                ],
              ),
            ),
          ),
        ],
      ),
    );
  }
}
