import 'package:flutter_riverpod/flutter_riverpod.dart';

class CartLine {
  const CartLine({
    required this.productId,
    required this.shopId,
    required this.shopName,
    required this.nama,
    required this.harga,
    required this.qty,
    this.imageFile,
    this.alamatToko,
  });

  final int productId;
  final int shopId;
  final String shopName;
  final String nama;
  final num harga;
  final int qty;
  final String? imageFile;
  final String? alamatToko;

  num get subtotal => harga * qty;

  CartLine copyWith({int? qty}) => CartLine(
        productId: productId,
        shopId: shopId,
        shopName: shopName,
        nama: nama,
        harga: harga,
        qty: qty ?? this.qty,
        imageFile: imageFile,
        alamatToko: alamatToko,
      );
}

class CartNotifier extends StateNotifier<List<CartLine>> {
  CartNotifier() : super(const []);

  void setItem({
    required int productId,
    required int shopId,
    required String shopName,
    required String nama,
    required num harga,
    required int qty,
    String? imageFile,
    String? alamatToko,
  }) {
    if (qty <= 0) {
      state = state.where((e) => e.productId != productId).toList();
      return;
    }
    // Satu checkout = satu toko (seperti alur COD toko jamaah)
    final otherShop = state.any((e) => e.shopId != shopId);
    var next = otherShop ? <CartLine>[] : [...state];
    final idx = next.indexWhere((e) => e.productId == productId);
    final line = CartLine(
      productId: productId,
      shopId: shopId,
      shopName: shopName,
      nama: nama,
      harga: harga,
      qty: qty,
      imageFile: imageFile,
      alamatToko: alamatToko,
    );
    if (idx >= 0) {
      next[idx] = line;
    } else {
      next.add(line);
    }
    state = next;
  }

  void clear() => state = const [];

  int get totalQty => state.fold(0, (a, b) => a + b.qty);
  num get total => state.fold<num>(0, (a, b) => a + b.subtotal);
  int? get shopId => state.isEmpty ? null : state.first.shopId;
}

final cartProvider = StateNotifierProvider<CartNotifier, List<CartLine>>((ref) => CartNotifier());
