import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:intl/intl.dart';

import '../../core/api_client.dart';

final beritaProvider = FutureProvider.family<Map<String, dynamic>, int>((ref, page) async {
  final res = await ref.watch(dioProvider).get('/api/berita', queryParameters: {'page': page, 'pageSize': 10});
  return Map<String, dynamic>.from(res.data as Map);
});

class PortalScreen extends ConsumerWidget {
  const PortalScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final data = ref.watch(beritaProvider(1));
    return Scaffold(
      appBar: AppBar(title: const Text('Portal Berita')),
      body: data.when(
        loading: () => const Center(child: CircularProgressIndicator()),
        error: (e, _) => Center(child: Text('$e')),
        data: (d) {
          final items = (d['items'] as List?) ?? [];
          return ListView.separated(
            padding: const EdgeInsets.all(16),
            itemCount: items.length,
            separatorBuilder: (_, _) => const SizedBox(height: 10),
            itemBuilder: (_, i) {
              final b = items[i] as Map<String, dynamic>;
              final created = DateTime.tryParse(b['createdAt']?.toString() ?? '');
              return Material(
                color: Colors.white,
                borderRadius: BorderRadius.circular(14),
                child: ListTile(
                  title: Text(b['judul']?.toString() ?? '', style: const TextStyle(fontWeight: FontWeight.w700)),
                  subtitle: Text([
                    if (created != null) DateFormat('dd MMM yyyy').format(created.toLocal()),
                    b['ringkasan']?.toString() ?? '',
                  ].where((e) => e.isNotEmpty).join(' · ')),
                  onTap: () => context.push('/portal/${b['id']}'),
                ),
              );
            },
          );
        },
      ),
    );
  }
}

class BeritaDetailScreen extends ConsumerWidget {
  const BeritaDetailScreen({super.key, required this.id});
  final int id;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    return FutureBuilder(
      future: ref.read(dioProvider).get('/api/berita/$id'),
      builder: (context, snap) {
        if (!snap.hasData) {
          return Scaffold(
            appBar: AppBar(),
            body: const Center(child: CircularProgressIndicator()),
          );
        }
        final b = snap.data!.data as Map<String, dynamic>;
        return Scaffold(
          appBar: AppBar(title: const Text('Berita')),
          body: ListView(
            padding: const EdgeInsets.all(20),
            children: [
              Text(b['judul']?.toString() ?? '',
                  style: Theme.of(context).textTheme.headlineSmall?.copyWith(fontWeight: FontWeight.w800)),
              const SizedBox(height: 12),
              Text(b['isi']?.toString() ?? '', style: const TextStyle(height: 1.5)),
            ],
          ),
        );
      },
    );
  }
}
