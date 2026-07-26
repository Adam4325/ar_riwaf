import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../core/theme.dart';
import '../more/more_menus.dart';
import '../more/more_screen.dart';

class HomeFavoritesSection extends ConsumerWidget {
  const HomeFavoritesSection({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final favIds = ref.watch(favoriteMenusProvider);
    final items = favIds.map(moreMenuById).whereType<MoreMenuItem>().toList();

    return Column(
      crossAxisAlignment: CrossAxisAlignment.start,
      children: [
        Row(
          children: [
            const Expanded(
              child: Text('Favorit', style: TextStyle(fontSize: 17, fontWeight: FontWeight.w800)),
            ),
            TextButton(
              onPressed: () => context.pushNamed('more'),
              style: TextButton.styleFrom(
                foregroundColor: AppColors.emerald,
                visualDensity: VisualDensity.compact,
              ),
              child: const Text('Lainnya', style: TextStyle(fontWeight: FontWeight.w700)),
            ),
          ],
        ),
        const SizedBox(height: 8),
        SizedBox(
          height: 108,
          child: ListView(
            scrollDirection: Axis.horizontal,
            children: [
              ...items.map((item) {
                return Padding(
                  padding: const EdgeInsets.only(right: 10),
                  child: SizedBox(
                    width: 92,
                    child: MoreMenuTile(
                      item: item,
                      compact: true,
                      isFavorite: true,
                      onTap: () => item.id == 'token_pln'
                          ? context.pushNamed('token-pln')
                          : context.pushNamed('more-detail', pathParameters: {'id': item.id}),
                      onToggleFavorite: () => ref.read(favoriteMenusProvider.notifier).toggle(item.id),
                    ),
                  ),
                );
              }),
              Padding(
                padding: const EdgeInsets.only(right: 4),
                child: SizedBox(
                  width: 92,
                  child: Material(
                    color: Colors.white,
                    borderRadius: BorderRadius.circular(14),
                    child: InkWell(
                      borderRadius: BorderRadius.circular(14),
                      onTap: () => showAddFavoriteSheet(context, ref),
                      child: Container(
                        decoration: BoxDecoration(
                          borderRadius: BorderRadius.circular(14),
                          border: Border.all(color: const Color(0xFFB7D4C6), style: BorderStyle.solid),
                        ),
                        child: const Column(
                          mainAxisAlignment: MainAxisAlignment.center,
                          children: [
                            Icon(Icons.add_circle_outline, color: AppColors.emerald, size: 32),
                            SizedBox(height: 6),
                            Text(
                              'Add',
                              style: TextStyle(
                                fontWeight: FontWeight.w800,
                                fontSize: 12,
                                color: AppColors.emerald,
                              ),
                            ),
                          ],
                        ),
                      ),
                    ),
                  ),
                ),
              ),
            ],
          ),
        ),
        if (items.isEmpty)
          const Padding(
            padding: EdgeInsets.only(top: 6),
            child: Text(
              'Belum ada favorit. Ketuk Add untuk memilih layanan.',
              style: TextStyle(color: AppColors.muted, fontSize: 12),
            ),
          ),
      ],
    );
  }
}
