import 'package:cached_network_image/cached_network_image.dart';
import 'package:flutter/material.dart';

import '../../core/config.dart';
import '../../core/format.dart';
import '../../core/marketplace_theme.dart';

class ProductCard extends StatelessWidget {
  const ProductCard({
    super.key,
    required this.nama,
    required this.harga,
    required this.shopName,
    this.imageFile,
    this.stok,
    this.location,
    this.onTap,
  });

  final String nama;
  final num harga;
  final String shopName;
  final String? imageFile;
  final int? stok;
  final String? location;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final imageUrl = AppConfig.uploadUrl('products', imageFile);

    return Material(
      color: Colors.white,
      borderRadius: BorderRadius.circular(8),
      clipBehavior: Clip.antiAlias,
      child: InkWell(
        onTap: onTap,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            AspectRatio(
              aspectRatio: 1,
              child: Stack(
                fit: StackFit.expand,
                children: [
                  imageUrl.isEmpty
                      ? Container(
                          color: const Color(0xFFF3F3F3),
                          child: const Icon(Icons.shopping_bag_outlined, size: 40, color: MarketColors.accent),
                        )
                      : CachedNetworkImage(
                          imageUrl: imageUrl,
                          fit: BoxFit.cover,
                          placeholder: (_, _) => Container(color: const Color(0xFFF3F3F3)),
                          errorWidget: (_, _, _) => Container(
                            color: const Color(0xFFF3F3F3),
                            child: const Icon(Icons.image_not_supported_outlined, color: MarketColors.muted),
                          ),
                        ),
                  Positioned(
                    left: 0,
                    bottom: 0,
                    child: Container(
                      padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 3),
                      color: MarketColors.cod,
                      child: const Text('COD',
                          style: TextStyle(color: Colors.white, fontSize: 10, fontWeight: FontWeight.w800)),
                    ),
                  ),
                ],
              ),
            ),
            Expanded(
              child: Padding(
                padding: const EdgeInsets.fromLTRB(8, 6, 8, 6),
                child: Column(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    Flexible(
                      child: Text(
                        nama,
                        maxLines: 2,
                        overflow: TextOverflow.ellipsis,
                        style: const TextStyle(
                          fontSize: 12.5,
                          fontWeight: FontWeight.w500,
                          height: 1.2,
                          color: MarketColors.ink,
                        ),
                      ),
                    ),
                    const SizedBox(height: 4),
                    Text(
                      formatRp(harga),
                      maxLines: 1,
                      overflow: TextOverflow.ellipsis,
                      style: const TextStyle(
                        color: MarketColors.accent,
                        fontWeight: FontWeight.w800,
                        fontSize: 14,
                      ),
                    ),
                    const SizedBox(height: 2),
                    Row(
                      children: [
                        const Icon(Icons.star_rounded, size: 12, color: MarketColors.star),
                        const Text(' 4.9', style: TextStyle(fontSize: 10.5, color: MarketColors.muted)),
                        const Text(' · ', style: TextStyle(color: MarketColors.muted, fontSize: 10.5)),
                        Flexible(
                          child: Text(
                            stok != null ? 'Stok $stok' : 'COD',
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: const TextStyle(fontSize: 10.5, color: MarketColors.muted),
                          ),
                        ),
                      ],
                    ),
                    const SizedBox(height: 2),
                    Row(
                      children: [
                        const Icon(Icons.location_on_outlined, size: 11, color: MarketColors.muted),
                        const SizedBox(width: 2),
                        Expanded(
                          child: Text(
                            location?.isNotEmpty == true ? location! : shopName,
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: const TextStyle(fontSize: 10, color: MarketColors.muted),
                          ),
                        ),
                      ],
                    ),
                  ],
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class ShopMallCard extends StatelessWidget {
  const ShopMallCard({
    super.key,
    required this.namaToko,
    required this.productCount,
    this.alamat,
    this.logoFile,
    this.onTap,
  });

  final String namaToko;
  final int productCount;
  final String? alamat;
  final String? logoFile;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    final logoUrl = AppConfig.uploadUrl('shops', logoFile);

    return Material(
      color: Colors.white,
      borderRadius: BorderRadius.circular(10),
      child: InkWell(
        borderRadius: BorderRadius.circular(10),
        onTap: onTap,
        child: Container(
          width: 160,
          height: double.infinity,
          padding: const EdgeInsets.all(10),
          decoration: BoxDecoration(
            borderRadius: BorderRadius.circular(10),
            border: Border.all(color: MarketColors.line),
          ),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  ClipRRect(
                    borderRadius: BorderRadius.circular(8),
                    child: Container(
                      width: 40,
                      height: 40,
                      color: MarketColors.soft,
                      child: logoUrl.isEmpty
                          ? const Icon(Icons.store, color: MarketColors.accent, size: 22)
                          : CachedNetworkImage(imageUrl: logoUrl, fit: BoxFit.cover),
                    ),
                  ),
                  const SizedBox(width: 8),
                  Expanded(
                    child: Text(
                      namaToko,
                      maxLines: 2,
                      overflow: TextOverflow.ellipsis,
                      style: const TextStyle(fontWeight: FontWeight.w700, fontSize: 12.5, height: 1.2),
                    ),
                  ),
                ],
              ),
              const Spacer(),
              Container(
                padding: const EdgeInsets.symmetric(horizontal: 6, vertical: 2),
                decoration: BoxDecoration(
                  color: MarketColors.soft,
                  borderRadius: BorderRadius.circular(4),
                ),
                child: Text(
                  '$productCount produk',
                  style: const TextStyle(fontSize: 10, color: MarketColors.accent, fontWeight: FontWeight.w700),
                ),
              ),
              if (alamat != null && alamat!.isNotEmpty) ...[
                const SizedBox(height: 4),
                Text(
                  alamat!,
                  maxLines: 1,
                  overflow: TextOverflow.ellipsis,
                  style: const TextStyle(fontSize: 10, color: MarketColors.muted),
                ),
              ],
            ],
          ),
        ),
      ),
    );
  }
}

class SectionLabel extends StatelessWidget {
  const SectionLabel(this.title, {super.key, this.actionLabel, this.onAction});

  final String title;
  final String? actionLabel;
  final VoidCallback? onAction;

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.only(bottom: 10),
      child: Row(
        children: [
          Expanded(
            child: Text(
              title,
              style: const TextStyle(fontSize: 15, fontWeight: FontWeight.w800, color: MarketColors.ink),
            ),
          ),
          if (actionLabel != null)
            TextButton(
              onPressed: onAction,
              style: TextButton.styleFrom(
                foregroundColor: MarketColors.accent,
                padding: EdgeInsets.zero,
                visualDensity: VisualDensity.compact,
              ),
              child: Text(actionLabel!, style: const TextStyle(fontWeight: FontWeight.w700, fontSize: 12)),
            ),
        ],
      ),
    );
  }
}

class MarketCard extends StatelessWidget {
  const MarketCard({super.key, required this.child, this.padding = const EdgeInsets.all(12), this.onTap});
  final Widget child;
  final EdgeInsets padding;
  final VoidCallback? onTap;

  @override
  Widget build(BuildContext context) {
    return Material(
      color: Colors.white,
      child: InkWell(
        onTap: onTap,
        child: Container(
          width: double.infinity,
          padding: padding,
          decoration: const BoxDecoration(
            border: Border(bottom: BorderSide(color: MarketColors.line)),
          ),
          child: child,
        ),
      ),
    );
  }
}

// Keep AppColors import used? ShopMallCard no longer uses AppColors - remove unused if analyzer complains.
// Actually I removed AppColors usage - remove import.
