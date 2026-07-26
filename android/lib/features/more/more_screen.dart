import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../core/theme.dart';
import 'more_menus.dart';

class MoreScreen extends ConsumerWidget {
  const MoreScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final favs = ref.watch(favoriteMenusProvider);

    return Scaffold(
      backgroundColor: const Color(0xFFF4F6F5),
      appBar: AppBar(
        title: const Text('Lainnya', style: TextStyle(fontWeight: FontWeight.w800)),
        backgroundColor: Colors.white,
      ),
      body: ListView(
        padding: const EdgeInsets.fromLTRB(16, 12, 16, 24),
        children: [
          const Text(
            'Layanan tagihan & top-up',
            style: TextStyle(fontSize: 18, fontWeight: FontWeight.w800),
          ),
          const SizedBox(height: 4),
          Text(
            'Ketuk bintang untuk menambah ke Favorit di beranda (maks. ${FavoriteMenusNotifier.maxFavorites}).',
            style: const TextStyle(color: AppColors.muted, fontSize: 13, height: 1.35),
          ),
          const SizedBox(height: 16),
          GridView.builder(
            shrinkWrap: true,
            physics: const NeverScrollableScrollPhysics(),
            itemCount: kMoreMenus.length,
            gridDelegate: const SliverGridDelegateWithFixedCrossAxisCount(
              crossAxisCount: 3,
              mainAxisSpacing: 10,
              crossAxisSpacing: 10,
              childAspectRatio: 0.92,
            ),
            itemBuilder: (context, i) {
              final item = kMoreMenus[i];
              final isFav = favs.contains(item.id);
              return MoreMenuTile(
                item: item,
                isFavorite: isFav,
                onTap: () => item.id == 'token_pln'
                    ? context.pushNamed('token-pln')
                    : context.pushNamed('more-detail', pathParameters: {'id': item.id}),
                onToggleFavorite: () async {
                  final notifier = ref.read(favoriteMenusProvider.notifier);
                  if (!isFav && favs.length >= FavoriteMenusNotifier.maxFavorites) {
                    ScaffoldMessenger.of(context).showSnackBar(
                      SnackBar(
                        content: Text('Favorit maksimal ${FavoriteMenusNotifier.maxFavorites} item'),
                      ),
                    );
                    return;
                  }
                  await notifier.toggle(item.id);
                },
              );
            },
          ),
        ],
      ),
    );
  }
}

class ServiceDetailScreen extends StatelessWidget {
  const ServiceDetailScreen({super.key, required this.menuId});
  final String menuId;

  @override
  Widget build(BuildContext context) {
    final item = moreMenuById(menuId);
    final title = item?.title ?? 'Layanan';
    final icon = item?.icon ?? Icons.apps_outlined;

    return Scaffold(
      backgroundColor: const Color(0xFFF4F6F5),
      appBar: AppBar(
        title: Text(title, style: const TextStyle(fontWeight: FontWeight.w800)),
        backgroundColor: Colors.white,
      ),
      body: Center(
        child: Padding(
          padding: const EdgeInsets.all(28),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              Container(
                width: 72,
                height: 72,
                decoration: BoxDecoration(
                  color: const Color(0xFFE8F5EF),
                  borderRadius: BorderRadius.circular(20),
                ),
                child: Icon(icon, size: 36, color: AppColors.emerald),
              ),
              const SizedBox(height: 16),
              Text(title, style: const TextStyle(fontSize: 20, fontWeight: FontWeight.w800)),
              const SizedBox(height: 8),
              const Text(
                'Layanan ini sedang disiapkan.\nSegera hadir di AL-RIWAF.',
                textAlign: TextAlign.center,
                style: TextStyle(color: AppColors.muted, height: 1.4),
              ),
              const SizedBox(height: 20),
              FilledButton(
                onPressed: () => context.pop(),
                child: const Text('Kembali'),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

/// Bottom sheet pilih favorit dari katalog.
Future<void> showAddFavoriteSheet(BuildContext context, WidgetRef ref) async {
  final current = [...ref.read(favoriteMenusProvider)];
  var draft = {...current};

  await showModalBottomSheet<void>(
    context: context,
    isScrollControlled: true,
    backgroundColor: Colors.white,
    shape: const RoundedRectangleBorder(
      borderRadius: BorderRadius.vertical(top: Radius.circular(20)),
    ),
    builder: (ctx) {
      return StatefulBuilder(
        builder: (ctx, setModal) {
          return SafeArea(
            child: Padding(
              padding: EdgeInsets.fromLTRB(16, 12, 16, 16 + MediaQuery.paddingOf(ctx).bottom),
              child: Column(
                mainAxisSize: MainAxisSize.min,
                crossAxisAlignment: CrossAxisAlignment.stretch,
                children: [
                  Center(
                    child: Container(
                      width: 40,
                      height: 4,
                      decoration: BoxDecoration(
                        color: const Color(0xFFD5DDD8),
                        borderRadius: BorderRadius.circular(999),
                      ),
                    ),
                  ),
                  const SizedBox(height: 14),
                  const Text('Tambah Favorit', style: TextStyle(fontSize: 18, fontWeight: FontWeight.w800)),
                  Text(
                    'Pilih hingga ${FavoriteMenusNotifier.maxFavorites} layanan',
                    style: const TextStyle(color: AppColors.muted, fontSize: 13),
                  ),
                  const SizedBox(height: 12),
                  ConstrainedBox(
                    constraints: BoxConstraints(maxHeight: MediaQuery.sizeOf(ctx).height * 0.5),
                    child: ListView.separated(
                      shrinkWrap: true,
                      itemCount: kMoreMenus.length,
                      separatorBuilder: (_, _) => const Divider(height: 1),
                      itemBuilder: (_, i) {
                        final item = kMoreMenus[i];
                        final checked = draft.contains(item.id);
                        return CheckboxListTile(
                          value: checked,
                          activeColor: AppColors.emerald,
                          secondary: Icon(item.icon, color: AppColors.emerald),
                          title: Text(item.title, style: const TextStyle(fontWeight: FontWeight.w600, fontSize: 14)),
                          onChanged: (v) {
                            setModal(() {
                              if (v == true) {
                                if (draft.length >= FavoriteMenusNotifier.maxFavorites && !checked) {
                                  ScaffoldMessenger.of(context).showSnackBar(
                                    SnackBar(
                                      content: Text(
                                        'Maksimal ${FavoriteMenusNotifier.maxFavorites} favorit',
                                      ),
                                    ),
                                  );
                                  return;
                                }
                                draft.add(item.id);
                              } else {
                                draft.remove(item.id);
                              }
                            });
                          },
                        );
                      },
                    ),
                  ),
                  const SizedBox(height: 12),
                  FilledButton(
                    onPressed: () async {
                      await ref.read(favoriteMenusProvider.notifier).setFavorites(draft.toList());
                      if (ctx.mounted) Navigator.pop(ctx);
                    },
                    child: const Text('Simpan Favorit'),
                  ),
                ],
              ),
            ),
          );
        },
      );
    },
  );
}
