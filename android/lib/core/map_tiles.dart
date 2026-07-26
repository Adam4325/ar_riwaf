import 'package:flutter_map/flutter_map.dart';

/// Tile OSM bertema (Carto Voyager) — gratis, lebih bersih dari default OSM.
/// Attribution: © OpenStreetMap contributors © CARTO
class AppMapTiles {
  static const urlTemplate =
      'https://{s}.basemaps.cartocdn.com/rastertiles/voyager/{z}/{x}/{y}.png';

  static const subdomains = ['a', 'b', 'c', 'd'];
  static const userAgentPackageName = 'com.alriwaf.al_riwaf';

  static TileLayer layer() => TileLayer(
        urlTemplate: urlTemplate,
        subdomains: subdomains,
        userAgentPackageName: userAgentPackageName,
      );
}
