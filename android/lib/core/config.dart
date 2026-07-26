import 'dart:io';

import 'package:flutter/foundation.dart';

class AppConfig {
  /// Override: `flutter run --dart-define=API_BASE=http://192.168.x.x:5046`
  static String get apiBaseUrl {
    const fromEnv = String.fromEnvironment('API_BASE');
    if (fromEnv.isNotEmpty) return fromEnv;

    // Android emulator → host machine localhost
    if (!kIsWeb && Platform.isAndroid) {
      return 'http://10.0.2.2:5046';
    }

    // Desktop / iOS simulator / web
    return 'http://localhost:5046';
  }

  static String uploadUrl(String folder, String? fileName) {
    if (fileName == null || fileName.isEmpty) return '';
    return '$apiBaseUrl/uploads/$folder/$fileName';
  }
}
