import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../features/auth/auth_screens.dart';
import '../features/bazar/bazar_screens.dart';
import '../features/bazar/checkout_screen.dart';
import '../features/bazar/product_detail_screen.dart';
import '../features/chat/chat_screens.dart';
import '../features/home/home_screen.dart';
import '../features/inbox/inbox_screens.dart';
import '../features/keuangan/kas_screen.dart';
import '../features/more/more_screen.dart';
import '../features/orders/orders_screens.dart';
import '../features/portal/portal_screens.dart';
import '../features/ppob/token_pln_screen.dart';
import '../features/profile/profile_screen.dart';
import '../features/ride/ride_screens.dart';
import '../features/seller/seller_screens.dart';
import '../features/shell/main_shell.dart';
import '../features/wallet/wallet_screen.dart';

final routerProvider = Provider<GoRouter>((ref) {
  final router = GoRouter(
    initialLocation: '/',
    debugLogDiagnostics: true,
    errorBuilder: (context, state) => Scaffold(
      appBar: AppBar(title: const Text('Navigasi')),
      body: Center(
        child: Padding(
          padding: const EdgeInsets.all(24),
          child: Text(
            'Halaman tidak ditemukan\n${state.uri}\n${state.error}',
            textAlign: TextAlign.center,
          ),
        ),
      ),
    ),
    routes: [
      StatefulShellRoute.indexedStack(
        builder: (context, state, navigationShell) => MainShell(navigationShell: navigationShell),
        branches: [
          StatefulShellBranch(routes: [
            GoRoute(path: '/', builder: (_, _) => const HomeScreen()),
          ]),
          StatefulShellBranch(routes: [
            GoRoute(path: '/bazar', builder: (_, _) => const BazarScreen()),
          ]),
          StatefulShellBranch(routes: [
            GoRoute(path: '/orders', builder: (_, _) => const OrdersScreen()),
          ]),
          StatefulShellBranch(routes: [
            GoRoute(path: '/account', builder: (_, _) => const AccountScreen()),
          ]),
        ],
      ),
      GoRoute(path: '/login', builder: (_, _) => const LoginScreen()),
      GoRoute(path: '/register', builder: (_, _) => const RegisterScreen()),
      GoRoute(path: '/forgot-password', builder: (_, _) => const ForgotPasswordScreen()),
      GoRoute(path: '/portal', builder: (_, _) => const PortalScreen()),
      GoRoute(
        path: '/portal/:id',
        builder: (_, state) => BeritaDetailScreen(id: int.parse(state.pathParameters['id']!)),
      ),
      GoRoute(path: '/kas', builder: (_, _) => const KasScreen()),
      GoRoute(
        path: '/more',
        name: 'more',
        builder: (_, _) => const MoreScreen(),
        routes: [
          GoRoute(
            path: ':id',
            name: 'more-detail',
            builder: (_, state) {
              final id = state.pathParameters['id']!;
              if (id == 'token_pln') return const TokenPlnScreen();
              return ServiceDetailScreen(menuId: id);
            },
          ),
        ],
      ),
      GoRoute(path: '/wallet', name: 'wallet', builder: (_, _) => const WalletScreen()),
      GoRoute(path: '/inbox', name: 'inbox', builder: (_, _) => const InboxScreen()),
      GoRoute(
        path: '/inbox/:id',
        name: 'inbox-detail',
        builder: (_, state) => InboxDetailScreen(id: int.parse(state.pathParameters['id']!)),
      ),
      GoRoute(path: '/ppob/token-pln', name: 'token-pln', builder: (_, _) => const TokenPlnScreen()),
      GoRoute(path: '/profile', builder: (_, _) => const ProfileScreen()),
      // Path terpisah (bukan nested /ride/:id) agar matching go_router stabil
      GoRoute(path: '/ojek', builder: (_, _) => const RideHomeScreen()),
      GoRoute(path: '/ojek-driver', builder: (_, _) => const DriverModeScreen()),
      GoRoute(
        path: '/ojek-trip/:id',
        builder: (_, state) => RideActiveScreen(
          rideId: int.parse(state.pathParameters['id']!),
        ),
      ),
      GoRoute(path: '/bazar/map', builder: (_, _) => const ShopsMapScreen()),
      GoRoute(
        path: '/bazar/product/:id',
        builder: (_, state) => ProductDetailScreen(productId: int.parse(state.pathParameters['id']!)),
      ),
      GoRoute(path: '/bazar/checkout', builder: (_, _) => const CheckoutScreen()),
      GoRoute(
        path: '/bazar/shop/:id',
        builder: (_, state) => ShopDetailScreen(shopId: int.parse(state.pathParameters['id']!)),
      ),
      GoRoute(
        path: '/orders/:id',
        builder: (_, state) => OrderDetailScreen(orderId: int.parse(state.pathParameters['id']!)),
      ),
      GoRoute(
        path: '/orders/:id/track',
        builder: (_, state) => TrackOrderScreen(orderId: int.parse(state.pathParameters['id']!)),
      ),
      GoRoute(path: '/seller', builder: (_, _) => const SellerPanelScreen()),
      GoRoute(path: '/chat', builder: (_, _) => const ChatThreadsScreen()),
      GoRoute(
        path: '/chat/:id',
        builder: (_, state) => ChatRoomScreen(threadId: int.parse(state.pathParameters['id']!)),
      ),
    ],
  );
  ref.onDispose(router.dispose);
  return router;
});
