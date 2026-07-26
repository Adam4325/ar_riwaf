import 'package:dio/dio.dart';

class NominatimPlace {
  const NominatimPlace({required this.displayName, required this.lat, required this.lng});
  final String displayName;
  final double lat;
  final double lng;
}

class NominatimService {
  NominatimService()
      : _dio = Dio(BaseOptions(
          baseUrl: 'https://nominatim.openstreetmap.org',
          headers: {'User-Agent': 'AlRiwafRide/1.0 (alriwaf.local)'},
          connectTimeout: const Duration(seconds: 12),
          receiveTimeout: const Duration(seconds: 12),
        ));

  final Dio _dio;

  Future<List<NominatimPlace>> search(String q) async {
    final query = q.trim();
    if (query.length < 3) return [];
    final res = await _dio.get('/search', queryParameters: {
      'q': query,
      'format': 'json',
      'addressdetails': 0,
      'limit': 8,
      'countrycodes': 'id',
    });
    final list = res.data as List? ?? [];
    return list.map((e) {
      final m = Map<String, dynamic>.from(e as Map);
      return NominatimPlace(
        displayName: m['display_name']?.toString() ?? '',
        lat: double.tryParse(m['lat']?.toString() ?? '') ?? 0,
        lng: double.tryParse(m['lon']?.toString() ?? '') ?? 0,
      );
    }).where((p) => p.lat != 0 && p.lng != 0).toList();
  }
}
