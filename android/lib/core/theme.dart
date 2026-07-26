import 'package:flutter/material.dart';
import 'package:google_fonts/google_fonts.dart';

class AppColors {
  static const emerald = Color(0xFF0F6B4C);
  static const emeraldDeep = Color(0xFF0A4D38);
  static const amber = Color(0xFFD4A017);
  static const cream = Color(0xFFF3F7F4);
  static const ink = Color(0xFF15231C);
  static const muted = Color(0xFF5B6B62);
}

ThemeData buildAppTheme() {
  final base = ThemeData(
    useMaterial3: true,
    colorScheme: ColorScheme.fromSeed(
      seedColor: AppColors.emerald,
      primary: AppColors.emerald,
      secondary: AppColors.amber,
      surface: Colors.white,
      brightness: Brightness.light,
    ),
  );

  // Fallback ke font lokal dulu; Google Fonts runtime fetch dimatikan di main.dart
  TextTheme textTheme;
  try {
    textTheme = GoogleFonts.plusJakartaSansTextTheme(base.textTheme);
  } catch (_) {
    textTheme = base.textTheme;
  }

  return base.copyWith(
    scaffoldBackgroundColor: const Color(0xFFF4F6F5),
    textTheme: textTheme.apply(
      bodyColor: AppColors.ink,
      displayColor: AppColors.ink,
    ),
    appBarTheme: AppBarTheme(
      backgroundColor: Colors.transparent,
      elevation: 0,
      foregroundColor: AppColors.ink,
      titleTextStyle: textTheme.titleLarge?.copyWith(
        fontWeight: FontWeight.w700,
        fontSize: 18,
        color: AppColors.ink,
      ),
    ),
    filledButtonTheme: FilledButtonThemeData(
      style: FilledButton.styleFrom(
        backgroundColor: AppColors.emerald,
        foregroundColor: Colors.white,
        padding: const EdgeInsets.symmetric(horizontal: 20, vertical: 14),
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
      ),
    ),
    inputDecorationTheme: InputDecorationTheme(
      filled: true,
      fillColor: Colors.white,
      border: OutlineInputBorder(borderRadius: BorderRadius.circular(12)),
      enabledBorder: OutlineInputBorder(
        borderRadius: BorderRadius.circular(12),
        borderSide: const BorderSide(color: Color(0xFFD5DDD8)),
      ),
    ),
    bottomNavigationBarTheme: const BottomNavigationBarThemeData(
      selectedItemColor: AppColors.emerald,
      unselectedItemColor: AppColors.muted,
      type: BottomNavigationBarType.fixed,
      backgroundColor: Colors.white,
    ),
  );
}
