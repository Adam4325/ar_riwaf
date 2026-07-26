import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:shared_preferences/shared_preferences.dart';

import '../../core/theme.dart';

class MoreMenuItem {
  const MoreMenuItem({
    required this.id,
    required this.title,
    required this.icon,
  });

  final String id;
  final String title;
  final IconData icon;
}

/// Katalog layanan (PPOB / tagihan).
const List<MoreMenuItem> kMoreMenus = [
  MoreMenuItem(id: 'token_pln', title: 'Token PLN', icon: Icons.bolt_outlined),
  MoreMenuItem(id: 'pln_pascabayar', title: 'Tagihan PLN Pascabayar', icon: Icons.receipt_long_outlined),
  MoreMenuItem(id: 'pdam', title: 'PDAM', icon: Icons.water_drop_outlined),
  MoreMenuItem(id: 'bpjs', title: 'BPJS', icon: Icons.health_and_safety_outlined),
  MoreMenuItem(id: 'pulsa', title: 'Pulsa', icon: Icons.phone_android_outlined),
  MoreMenuItem(id: 'paket_data', title: 'Paket Data', icon: Icons.signal_cellular_alt_outlined),
  MoreMenuItem(id: 'ewallet', title: 'E-Wallet', icon: Icons.account_balance_wallet_outlined),
  MoreMenuItem(id: 'telkom', title: 'Telkom', icon: Icons.router_outlined),
  MoreMenuItem(id: 'multi_finance', title: 'Multi Finance', icon: Icons.account_balance_outlined),
  MoreMenuItem(id: 'tv_kabel', title: 'TV Kabel', icon: Icons.tv_outlined),
  MoreMenuItem(id: 'game_voucher', title: 'Game Voucher', icon: Icons.sports_esports_outlined),
];

MoreMenuItem? moreMenuById(String id) {
  for (final m in kMoreMenus) {
    if (m.id == id) return m;
  }
  return null;
}

class FavoriteMenusNotifier extends StateNotifier<List<String>> {
  FavoriteMenusNotifier() : super(const []) {
    _load();
  }

  static const _key = 'favorite_more_menus';
  static const maxFavorites = 8;

  Future<void> _load() async {
    final p = await SharedPreferences.getInstance();
    final saved = p.getStringList(_key) ?? [];
    state = saved.where((id) => moreMenuById(id) != null).toList();
  }

  Future<void> _persist() async {
    final p = await SharedPreferences.getInstance();
    await p.setStringList(_key, state);
  }

  bool isFavorite(String id) => state.contains(id);

  Future<void> toggle(String id) async {
    if (moreMenuById(id) == null) return;
    if (state.contains(id)) {
      state = state.where((e) => e != id).toList();
    } else {
      if (state.length >= maxFavorites) return;
      state = [...state, id];
    }
    await _persist();
  }

  Future<void> setFavorites(List<String> ids) async {
    final cleaned = ids.where((id) => moreMenuById(id) != null).take(maxFavorites).toList();
    state = cleaned;
    await _persist();
  }
}

final favoriteMenusProvider =
    StateNotifierProvider<FavoriteMenusNotifier, List<String>>((ref) => FavoriteMenusNotifier());

class MoreMenuTile extends StatelessWidget {
  const MoreMenuTile({
    super.key,
    required this.item,
    this.isFavorite = false,
    this.onTap,
    this.onToggleFavorite,
    this.compact = false,
  });

  final MoreMenuItem item;
  final bool isFavorite;
  final VoidCallback? onTap;
  final VoidCallback? onToggleFavorite;
  final bool compact;

  @override
  Widget build(BuildContext context) {
    return Material(
      color: Colors.white,
      borderRadius: BorderRadius.circular(14),
      child: InkWell(
        borderRadius: BorderRadius.circular(14),
        onTap: onTap,
        child: Container(
          padding: EdgeInsets.symmetric(horizontal: compact ? 8 : 10, vertical: compact ? 10 : 12),
          decoration: BoxDecoration(
            borderRadius: BorderRadius.circular(14),
            border: Border.all(color: const Color(0xFFE6EEE9)),
          ),
          child: Column(
            mainAxisAlignment: MainAxisAlignment.center,
            children: [
              Stack(
                clipBehavior: Clip.none,
                children: [
                  Container(
                    width: compact ? 40 : 46,
                    height: compact ? 40 : 46,
                    decoration: BoxDecoration(
                      color: const Color(0xFFE8F5EF),
                      borderRadius: BorderRadius.circular(12),
                    ),
                    child: Icon(item.icon, color: AppColors.emerald, size: compact ? 22 : 24),
                  ),
                  if (onToggleFavorite != null)
                    Positioned(
                      right: -10,
                      top: -10,
                      child: IconButton(
                        visualDensity: VisualDensity.compact,
                        padding: EdgeInsets.zero,
                        constraints: const BoxConstraints(minWidth: 28, minHeight: 28),
                        onPressed: onToggleFavorite,
                        icon: Icon(
                          isFavorite ? Icons.star_rounded : Icons.star_border_rounded,
                          size: 18,
                          color: isFavorite ? AppColors.amber : AppColors.muted,
                        ),
                      ),
                    ),
                ],
              ),
              SizedBox(height: compact ? 6 : 8),
              Text(
                item.title,
                textAlign: TextAlign.center,
                maxLines: 2,
                overflow: TextOverflow.ellipsis,
                style: TextStyle(
                  fontWeight: FontWeight.w700,
                  fontSize: compact ? 10.5 : 11.5,
                  height: 1.2,
                  color: AppColors.ink,
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
