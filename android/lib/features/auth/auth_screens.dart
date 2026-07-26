import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';

import '../../core/api_client.dart';
import '../../core/auth_state.dart';
import '../../core/theme.dart';

class LoginScreen extends ConsumerStatefulWidget {
  const LoginScreen({super.key});

  @override
  ConsumerState<LoginScreen> createState() => _LoginScreenState();
}

class _LoginScreenState extends ConsumerState<LoginScreen> {
  final _user = TextEditingController();
  final _pass = TextEditingController();
  bool _loading = false;
  bool _obscure = true;
  String? _error;

  @override
  void dispose() {
    _user.dispose();
    _pass.dispose();
    super.dispose();
  }

  Future<void> _submit() async {
    setState(() {
      _loading = true;
      _error = null;
    });
    try {
      final res = await ref.read(dioProvider).post('/api/app/auth/login', data: {
        'username': _user.text.trim(),
        'password': _pass.text,
      });
      final d = res.data as Map<String, dynamic>;
      await ref.read(authProvider.notifier).save(
            token: d['token'] as String,
            username: d['username'] as String,
            namaLengkap: d['namaLengkap'] as String,
            role: d['role'] as String,
            shopId: d['shopId'] as int?,
            shopStatus: d['shopStatus'] as String?,
          );
      if (mounted) context.go('/');
    } on DioException catch (e) {
      setState(() => _error = e.response?.data?['message']?.toString() ?? 'Login gagal');
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      body: Container(
        decoration: const BoxDecoration(
          gradient: LinearGradient(
            colors: [AppColors.emeraldDeep, AppColors.emerald, Color(0xFF1A8F66)],
            begin: Alignment.topLeft,
            end: Alignment.bottomRight,
          ),
        ),
        child: SafeArea(
          child: Center(
            child: SingleChildScrollView(
              padding: const EdgeInsets.all(24),
              child: Column(
                children: [
                  Text('AL-RIWAF',
                      style: Theme.of(context).textTheme.headlineMedium?.copyWith(
                            color: Colors.white,
                            fontWeight: FontWeight.w800,
                            letterSpacing: 1.2,
                          )),
                  const SizedBox(height: 8),
                  Text('Portal Masjid & Bazar',
                      style: TextStyle(color: Colors.white.withValues(alpha: 0.85))),
                  const SizedBox(height: 28),
                  Container(
                    padding: const EdgeInsets.all(20),
                    decoration: BoxDecoration(
                      color: Colors.white,
                      borderRadius: BorderRadius.circular(20),
                    ),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.stretch,
                      children: [
                        TextField(
                          controller: _user,
                          decoration: const InputDecoration(labelText: 'Username atau Email'),
                          textInputAction: TextInputAction.next,
                        ),
                        const SizedBox(height: 12),
                        TextField(
                          controller: _pass,
                          obscureText: _obscure,
                          decoration: InputDecoration(
                            labelText: 'Password',
                            suffixIcon: IconButton(
                              onPressed: () => setState(() => _obscure = !_obscure),
                              icon: Icon(_obscure ? Icons.visibility_outlined : Icons.visibility_off_outlined),
                            ),
                          ),
                          onSubmitted: (_) => _loading ? null : _submit(),
                        ),
                        Align(
                          alignment: Alignment.centerRight,
                          child: TextButton(
                            onPressed: () => context.push('/forgot-password'),
                            child: const Text('Lupa password?'),
                          ),
                        ),
                        if (_error != null) ...[
                          Text(_error!, style: const TextStyle(color: Colors.red)),
                          const SizedBox(height: 8),
                        ],
                        FilledButton(
                          onPressed: _loading ? null : _submit,
                          child: Text(_loading ? 'Masuk...' : 'Masuk'),
                        ),
                        TextButton(
                          onPressed: () => context.push('/register'),
                          child: const Text('Belum punya akun? Daftar (OTP Email)'),
                        ),
                        TextButton(
                          onPressed: () => context.go('/'),
                          child: const Text('Lanjut tanpa login'),
                        ),
                      ],
                    ),
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}

class RegisterScreen extends ConsumerStatefulWidget {
  const RegisterScreen({super.key});

  @override
  ConsumerState<RegisterScreen> createState() => _RegisterScreenState();
}

class _RegisterScreenState extends ConsumerState<RegisterScreen> {
  final _email = TextEditingController();
  final _user = TextEditingController();
  final _pass = TextEditingController();
  final _nama = TextEditingController();
  final _tel = TextEditingController();
  final _otp = TextEditingController();
  bool _seller = false;
  bool _loading = false;
  bool _obscure = true;
  int _step = 1;
  String? _error;
  String? _info;
  String? _devOtp;

  @override
  void dispose() {
    _email.dispose();
    _user.dispose();
    _pass.dispose();
    _nama.dispose();
    _tel.dispose();
    _otp.dispose();
    super.dispose();
  }

  Future<void> _sendOtp() async {
    setState(() {
      _loading = true;
      _error = null;
      _info = null;
      _devOtp = null;
    });
    try {
      final res = await ref.read(dioProvider).post('/api/app/auth/register/send-otp', data: {
        'email': _email.text.trim(),
        'username': _user.text.trim(),
        'password': _pass.text,
        'namaLengkap': _nama.text.trim(),
        'telepon': _tel.text.trim(),
        'role': _seller ? 'Seller' : 'Buyer',
      });
      final d = res.data as Map<String, dynamic>;
      setState(() {
        _step = 2;
        _info = d['message']?.toString() ?? 'OTP dikirim ke email.';
        _devOtp = d['devOtp']?.toString();
        if (_devOtp != null && _devOtp!.isNotEmpty) {
          _otp.text = _devOtp!;
        }
      });
    } on DioException catch (e) {
      setState(() => _error = e.response?.data?['message']?.toString() ?? 'Gagal kirim OTP');
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _confirm() async {
    setState(() {
      _loading = true;
      _error = null;
    });
    try {
      final res = await ref.read(dioProvider).post('/api/app/auth/register/confirm', data: {
        'email': _email.text.trim(),
        'otp': _otp.text.trim(),
      });
      final d = res.data as Map<String, dynamic>;
      await ref.read(authProvider.notifier).save(
            token: d['token'] as String,
            username: d['username'] as String,
            namaLengkap: d['namaLengkap'] as String,
            role: d['role'] as String,
          );
      if (mounted) context.go('/');
    } on DioException catch (e) {
      setState(() => _error = e.response?.data?['message']?.toString() ?? 'Verifikasi gagal');
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(
        title: Text(_step == 1 ? 'Daftar' : 'Verifikasi OTP'),
        leading: IconButton(
          icon: const Icon(Icons.arrow_back),
          onPressed: () {
            if (_step == 2) {
              setState(() => _step = 1);
            } else {
              context.pop();
            }
          },
        ),
      ),
      body: ListView(
        padding: const EdgeInsets.all(20),
        children: [
          if (_step == 1) ...[
            const Text(
              'Pendaftaran memakai verifikasi OTP ke email agar akun lebih aman.',
              style: TextStyle(color: AppColors.muted, height: 1.4),
            ),
            const SizedBox(height: 16),
            TextField(controller: _nama, decoration: const InputDecoration(labelText: 'Nama lengkap')),
            const SizedBox(height: 12),
            TextField(
              controller: _email,
              keyboardType: TextInputType.emailAddress,
              decoration: const InputDecoration(labelText: 'Email (untuk OTP)'),
            ),
            const SizedBox(height: 12),
            TextField(controller: _user, decoration: const InputDecoration(labelText: 'Username')),
            const SizedBox(height: 12),
            TextField(controller: _tel, decoration: const InputDecoration(labelText: 'Telepon'), keyboardType: TextInputType.phone),
            const SizedBox(height: 12),
            TextField(
              controller: _pass,
              obscureText: _obscure,
              decoration: InputDecoration(
                labelText: 'Password (min. 8, huruf+angka)',
                suffixIcon: IconButton(
                  onPressed: () => setState(() => _obscure = !_obscure),
                  icon: Icon(_obscure ? Icons.visibility_outlined : Icons.visibility_off_outlined),
                ),
              ),
            ),
            SwitchListTile(
              contentPadding: EdgeInsets.zero,
              title: const Text('Saya ingin berjualan (Seller)'),
              value: _seller,
              onChanged: (v) => setState(() => _seller = v),
            ),
            if (_error != null) Text(_error!, style: const TextStyle(color: Colors.red)),
            const SizedBox(height: 12),
            FilledButton(
              onPressed: _loading ? null : _sendOtp,
              child: Text(_loading ? 'Mengirim OTP...' : 'Kirim OTP ke Email'),
            ),
          ] else ...[
            Text('Kode 6 digit dikirim ke', style: TextStyle(color: AppColors.muted)),
            Text(_email.text.trim(), style: const TextStyle(fontWeight: FontWeight.w800, fontSize: 16)),
            if (_info != null) ...[
              const SizedBox(height: 8),
              Text(_info!, style: const TextStyle(color: AppColors.emerald)),
            ],
            if (_devOtp != null) ...[
              const SizedBox(height: 8),
              Container(
                padding: const EdgeInsets.all(10),
                decoration: BoxDecoration(
                  color: const Color(0xFFFFF8E1),
                  borderRadius: BorderRadius.circular(8),
                ),
                child: Text('Mode dev (SMTP belum di-set): OTP = $_devOtp',
                    style: const TextStyle(fontSize: 12, fontWeight: FontWeight.w700)),
              ),
            ],
            const SizedBox(height: 16),
            TextField(
              controller: _otp,
              keyboardType: TextInputType.number,
              maxLength: 6,
              inputFormatters: [FilteringTextInputFormatter.digitsOnly],
              decoration: const InputDecoration(
                labelText: 'Kode OTP',
                counterText: '',
              ),
            ),
            if (_error != null) ...[
              const SizedBox(height: 8),
              Text(_error!, style: const TextStyle(color: Colors.red)),
            ],
            const SizedBox(height: 12),
            FilledButton(
              onPressed: _loading ? null : _confirm,
              child: Text(_loading ? 'Memverifikasi...' : 'Verifikasi & Buat Akun'),
            ),
            TextButton(
              onPressed: _loading ? null : _sendOtp,
              child: const Text('Kirim ulang OTP'),
            ),
          ],
        ],
      ),
    );
  }
}

class ForgotPasswordScreen extends ConsumerStatefulWidget {
  const ForgotPasswordScreen({super.key});

  @override
  ConsumerState<ForgotPasswordScreen> createState() => _ForgotPasswordScreenState();
}

class _ForgotPasswordScreenState extends ConsumerState<ForgotPasswordScreen> {
  final _email = TextEditingController();
  final _otp = TextEditingController();
  final _pass = TextEditingController();
  bool _loading = false;
  bool _obscure = true;
  int _step = 1;
  String? _error;
  String? _info;
  String? _devOtp;

  @override
  void dispose() {
    _email.dispose();
    _otp.dispose();
    _pass.dispose();
    super.dispose();
  }

  Future<void> _sendOtp() async {
    setState(() {
      _loading = true;
      _error = null;
      _info = null;
      _devOtp = null;
    });
    try {
      final res = await ref.read(dioProvider).post('/api/app/auth/password/forgot', data: {
        'email': _email.text.trim(),
      });
      final d = res.data as Map<String, dynamic>;
      setState(() {
        _step = 2;
        _info = d['message']?.toString();
        _devOtp = d['devOtp']?.toString();
        if (_devOtp != null && _devOtp!.isNotEmpty) _otp.text = _devOtp!;
      });
    } on DioException catch (e) {
      setState(() => _error = e.response?.data?['message']?.toString() ?? 'Gagal kirim OTP');
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<void> _reset() async {
    setState(() {
      _loading = true;
      _error = null;
    });
    try {
      final res = await ref.read(dioProvider).post('/api/app/auth/password/reset', data: {
        'email': _email.text.trim(),
        'otp': _otp.text.trim(),
        'newPassword': _pass.text,
      });
      final msg = (res.data as Map)['message']?.toString() ?? 'Password diganti.';
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(msg)));
      context.go('/login');
    } on DioException catch (e) {
      setState(() => _error = e.response?.data?['message']?.toString() ?? 'Reset gagal');
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    return Scaffold(
      appBar: AppBar(title: const Text('Reset Password')),
      body: ListView(
        padding: const EdgeInsets.all(20),
        children: [
          const Text(
            'Reset password memakai OTP ke email terdaftar. Jangan bagikan kode ke siapa pun.',
            style: TextStyle(color: AppColors.muted, height: 1.4),
          ),
          const SizedBox(height: 16),
          if (_step == 1) ...[
            TextField(
              controller: _email,
              keyboardType: TextInputType.emailAddress,
              decoration: const InputDecoration(labelText: 'Email akun'),
            ),
            if (_error != null) ...[
              const SizedBox(height: 8),
              Text(_error!, style: const TextStyle(color: Colors.red)),
            ],
            const SizedBox(height: 16),
            FilledButton(
              onPressed: _loading ? null : _sendOtp,
              child: Text(_loading ? 'Mengirim...' : 'Kirim OTP'),
            ),
          ] else ...[
            Text('OTP dikirim ke ${_email.text.trim()}', style: const TextStyle(fontWeight: FontWeight.w700)),
            if (_info != null) Text(_info!, style: const TextStyle(color: AppColors.emerald, fontSize: 13)),
            if (_devOtp != null) ...[
              const SizedBox(height: 8),
              Text('Dev OTP: $_devOtp', style: const TextStyle(fontWeight: FontWeight.w700, color: Colors.orange)),
            ],
            const SizedBox(height: 12),
            TextField(
              controller: _otp,
              keyboardType: TextInputType.number,
              maxLength: 6,
              inputFormatters: [FilteringTextInputFormatter.digitsOnly],
              decoration: const InputDecoration(labelText: 'Kode OTP', counterText: ''),
            ),
            const SizedBox(height: 12),
            TextField(
              controller: _pass,
              obscureText: _obscure,
              decoration: InputDecoration(
                labelText: 'Password baru (min. 8, huruf+angka)',
                suffixIcon: IconButton(
                  onPressed: () => setState(() => _obscure = !_obscure),
                  icon: Icon(_obscure ? Icons.visibility_outlined : Icons.visibility_off_outlined),
                ),
              ),
            ),
            if (_error != null) ...[
              const SizedBox(height: 8),
              Text(_error!, style: const TextStyle(color: Colors.red)),
            ],
            const SizedBox(height: 16),
            FilledButton(
              onPressed: _loading ? null : _reset,
              child: Text(_loading ? 'Memproses...' : 'Ubah Password'),
            ),
            TextButton(onPressed: _loading ? null : _sendOtp, child: const Text('Kirim ulang OTP')),
          ],
        ],
      ),
    );
  }
}
