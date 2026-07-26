import 'package:flutter/material.dart';

/// Smoke test: UI tanpa router/Riverpod/font network.
void main() {
  WidgetsFlutterBinding.ensureInitialized();
  runApp(
    const MaterialApp(
      debugShowCheckedModeBanner: false,
      home: Scaffold(
        backgroundColor: Color(0xFFF4F6F5),
        body: Center(
          child: Text(
            'AL-RIWAF OK',
            style: TextStyle(
              fontSize: 32,
              fontWeight: FontWeight.w800,
              color: Color(0xFF0F6B4C),
            ),
          ),
        ),
      ),
    ),
  );
}
