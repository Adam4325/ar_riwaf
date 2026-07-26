import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:shared_preferences/shared_preferences.dart';

class AuthState {
  const AuthState({
    this.token,
    this.username,
    this.namaLengkap,
    this.role,
    this.shopId,
    this.shopStatus,
  });

  final String? token;
  final String? username;
  final String? namaLengkap;
  final String? role;
  final int? shopId;
  final String? shopStatus;

  bool get isLoggedIn => token != null && token!.isNotEmpty;
  bool get isSellerApproved => shopStatus == 'Approved' && shopId != null;

  AuthState copyWith({
    String? token,
    String? username,
    String? namaLengkap,
    String? role,
    int? shopId,
    String? shopStatus,
    bool clear = false,
  }) {
    if (clear) return const AuthState();
    return AuthState(
      token: token ?? this.token,
      username: username ?? this.username,
      namaLengkap: namaLengkap ?? this.namaLengkap,
      role: role ?? this.role,
      shopId: shopId ?? this.shopId,
      shopStatus: shopStatus ?? this.shopStatus,
    );
  }
}

class AuthNotifier extends StateNotifier<AuthState> {
  AuthNotifier() : super(const AuthState()) {
    _load();
  }

  static const _kToken = 'token';
  static const _kUser = 'username';
  static const _kName = 'nama';
  static const _kRole = 'role';
  static const _kShopId = 'shop_id';
  static const _kShopStatus = 'shop_status';

  Future<void> _load() async {
    final p = await SharedPreferences.getInstance();
    final token = p.getString(_kToken);
    if (token == null) return;
    state = AuthState(
      token: token,
      username: p.getString(_kUser),
      namaLengkap: p.getString(_kName),
      role: p.getString(_kRole),
      shopId: p.getInt(_kShopId),
      shopStatus: p.getString(_kShopStatus),
    );
  }

  Future<void> save({
    required String token,
    required String username,
    required String namaLengkap,
    required String role,
    int? shopId,
    String? shopStatus,
  }) async {
    final p = await SharedPreferences.getInstance();
    await p.setString(_kToken, token);
    await p.setString(_kUser, username);
    await p.setString(_kName, namaLengkap);
    await p.setString(_kRole, role);
    if (shopId != null) {
      await p.setInt(_kShopId, shopId);
    } else {
      await p.remove(_kShopId);
    }
    if (shopStatus != null) {
      await p.setString(_kShopStatus, shopStatus);
    } else {
      await p.remove(_kShopStatus);
    }
    state = AuthState(
      token: token,
      username: username,
      namaLengkap: namaLengkap,
      role: role,
      shopId: shopId,
      shopStatus: shopStatus,
    );
  }

  Future<void> updateShop({int? shopId, String? shopStatus}) async {
    final p = await SharedPreferences.getInstance();
    if (shopId != null) await p.setInt(_kShopId, shopId);
    if (shopStatus != null) await p.setString(_kShopStatus, shopStatus);
    state = state.copyWith(shopId: shopId, shopStatus: shopStatus);
  }

  Future<void> logout() async {
    final p = await SharedPreferences.getInstance();
    await p.clear();
    state = const AuthState();
  }
}

final authProvider = StateNotifierProvider<AuthNotifier, AuthState>((ref) => AuthNotifier());
