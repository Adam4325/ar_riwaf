import 'package:flutter/material.dart';
import 'package:go_router/go_router.dart';

import '../../core/theme.dart';

class MainShell extends StatelessWidget {
  const MainShell({super.key, required this.navigationShell});

  final StatefulNavigationShell navigationShell;

  void _onTap(int index) => navigationShell.goBranch(
        index,
        initialLocation: index == navigationShell.currentIndex,
      );

  /// Back di tab Bazar/Pesanan/Akun → Beranda; di Beranda biarkan tutup app.
  Future<bool> _onBack() async {
    if (navigationShell.currentIndex != 0) {
      navigationShell.goBranch(0);
      return true;
    }
    return false;
  }

  @override
  Widget build(BuildContext context) {
    final onHome = navigationShell.currentIndex == 0;

    return BackButtonListener(
      onBackButtonPressed: _onBack,
      child: PopScope(
        canPop: onHome,
        onPopInvokedWithResult: (didPop, _) {
          if (!didPop && navigationShell.currentIndex != 0) {
            navigationShell.goBranch(0);
          }
        },
        child: Scaffold(
          body: navigationShell,
          bottomNavigationBar: NavigationBar(
            height: 68,
            elevation: 8,
            shadowColor: Colors.black12,
            backgroundColor: Colors.white,
            indicatorColor: const Color(0xFFDCEFE6),
            selectedIndex: navigationShell.currentIndex,
            onDestinationSelected: _onTap,
            labelBehavior: NavigationDestinationLabelBehavior.alwaysShow,
            destinations: const [
              NavigationDestination(
                icon: Icon(Icons.home_outlined),
                selectedIcon: Icon(Icons.home_rounded, color: AppColors.emerald),
                label: 'Beranda',
              ),
              NavigationDestination(
                icon: Icon(Icons.storefront_outlined),
                selectedIcon: Icon(Icons.storefront_rounded, color: AppColors.emerald),
                label: 'Bazar',
              ),
              NavigationDestination(
                icon: Icon(Icons.receipt_long_outlined),
                selectedIcon: Icon(Icons.receipt_long_rounded, color: AppColors.emerald),
                label: 'Pesanan',
              ),
              NavigationDestination(
                icon: Icon(Icons.person_outline),
                selectedIcon: Icon(Icons.person_rounded, color: AppColors.emerald),
                label: 'Akun',
              ),
            ],
          ),
        ),
      ),
    );
  }
}
