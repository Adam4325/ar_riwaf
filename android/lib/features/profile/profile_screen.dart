import 'package:dio/dio.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:go_router/go_router.dart';
import 'package:image_picker/image_picker.dart';
import 'package:intl/intl.dart';

import '../../core/api_client.dart';
import '../../core/auth_state.dart';
import '../../core/config.dart';
import '../../core/theme.dart';

class ProfileScreen extends ConsumerStatefulWidget {
  const ProfileScreen({super.key});

  @override
  ConsumerState<ProfileScreen> createState() => _ProfileScreenState();
}

class _ProfileScreenState extends ConsumerState<ProfileScreen> {
  final _nama = TextEditingController();
  final _telepon = TextEditingController();
  final _alamat = TextEditingController();
  final _nik = TextEditingController();
  DateTime? _tglLahir;
  String _jk = 'L';
  String? _foto;
  String? _ktp;
  bool _loading = true;
  bool _saving = false;
  bool _complete = false;
  String? _error;

  @override
  void initState() {
    super.initState();
    _load();
  }

  @override
  void dispose() {
    _nama.dispose();
    _telepon.dispose();
    _alamat.dispose();
    _nik.dispose();
    super.dispose();
  }

  Future<void> _load() async {
    setState(() {
      _loading = true;
      _error = null;
    });
    try {
      final res = await ref.read(dioProvider).get('/api/app/profile');
      final d = Map<String, dynamic>.from(res.data as Map);
      _nama.text = d['namaLengkap']?.toString() ?? '';
      _telepon.text = d['telepon']?.toString() ?? '';
      final rawProfile = d['profile'];
      if (rawProfile is Map) {
        final p = Map<String, dynamic>.from(rawProfile);
        _alamat.text = p['alamatKtp']?.toString() ?? '';
        _nik.text = p['nik']?.toString() ?? '';
        _jk = p['jenisKelamin']?.toString() == 'P' ? 'P' : 'L';
        _foto = p['fotoProfilFile']?.toString();
        _ktp = p['fotoKtpFile']?.toString();
        _complete = p['isComplete'] == true;
        final tgl = p['tanggalLahir']?.toString();
        if (tgl != null && tgl.isNotEmpty) {
          _tglLahir = DateTime.tryParse(tgl);
        }
      }
    } on DioException catch (e) {
      _error = e.response?.data?['message']?.toString() ?? e.message;
    } catch (e) {
      _error = e.toString();
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  Future<ImageSource?> _chooseSource() async {
    return showModalBottomSheet<ImageSource>(
      context: context,
      showDragHandle: true,
      builder: (ctx) => SafeArea(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            ListTile(
              leading: const Icon(Icons.photo_camera_outlined),
              title: const Text('Kamera'),
              onTap: () => Navigator.pop(ctx, ImageSource.camera),
            ),
            ListTile(
              leading: const Icon(Icons.photo_library_outlined),
              title: const Text('Galeri'),
              onTap: () => Navigator.pop(ctx, ImageSource.gallery),
            ),
          ],
        ),
      ),
    );
  }

  Future<void> _pickUpload(String kind) async {
    final source = await _chooseSource();
    if (source == null || !mounted) return;
    try {
      final picker = ImagePicker();
      final file = await picker.pickImage(source: source, imageQuality: 75, maxWidth: 1600);
      if (file == null) return;
      setState(() => _saving = true);
      final form = FormData.fromMap({
        'file': await MultipartFile.fromFile(file.path, filename: file.name),
      });
      final res = await ref.read(dioProvider).post(
            '/api/app/profile/upload/$kind',
            data: form,
            options: Options(contentType: 'multipart/form-data'),
          );
      final name = res.data['fileName']?.toString();
      setState(() {
        if (kind == 'foto') _foto = name;
        if (kind == 'ktp') _ktp = name;
      });
    } on DioException catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(e.response?.data?['message']?.toString() ?? 'Upload gagal')),
      );
    } catch (e) {
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text('Gagal ambil/upload foto: $e')),
      );
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  Future<void> _save() async {
    setState(() {
      _saving = true;
      _error = null;
    });
    try {
      await ref.read(dioProvider).put('/api/app/profile', data: {
        'namaLengkap': _nama.text.trim(),
        'telepon': _telepon.text.trim(),
        'tanggalLahir': _tglLahir == null ? null : DateFormat('yyyy-MM-dd').format(_tglLahir!),
        'alamatKtp': _alamat.text.trim(),
        'jenisKelamin': _jk,
        'nik': _nik.text.trim().isEmpty ? null : _nik.text.trim(),
        'fotoProfilFile': _foto,
        'fotoKtpFile': _ktp,
      });
      await _load();
      if (!mounted) return;
      ScaffoldMessenger.of(context).showSnackBar(const SnackBar(content: Text('Profil disimpan')));
    } on DioException catch (e) {
      setState(() => _error = e.response?.data?['message']?.toString() ?? e.message);
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final auth = ref.watch(authProvider);
    if (!auth.isLoggedIn) {
      return Scaffold(
        appBar: AppBar(title: const Text('Profil KYC')),
        body: Center(child: FilledButton(onPressed: () => context.push('/login'), child: const Text('Login dulu'))),
      );
    }

    return Scaffold(
      appBar: AppBar(title: const Text('Profil & KYC')),
      body: _loading
          ? const Center(child: CircularProgressIndicator())
          : ListView(
              padding: const EdgeInsets.all(16),
              children: [
                if (_complete)
                  const Card(
                    color: Color(0xFFE8F5EF),
                    child: ListTile(
                      leading: Icon(Icons.verified, color: AppColors.emerald),
                      title: Text('Profil lengkap — siap booking ojek / daftar driver'),
                    ),
                  )
                else
                  const Card(
                    color: Color(0xFFFFF3E0),
                    child: ListTile(
                      leading: Icon(Icons.info_outline, color: Colors.orange),
                      title: Text('Lengkapi foto, KTP, tgl lahir, alamat KTP, dan jenis kelamin'),
                    ),
                  ),
                const SizedBox(height: 12),
                Row(
                  children: [
                    Expanded(child: _PhotoBox(label: 'Foto profil', file: _foto, folder: 'profiles', onTap: () => _pickUpload('foto'))),
                    const SizedBox(width: 12),
                    Expanded(child: _PhotoBox(label: 'Foto KTP', file: _ktp, folder: 'ktp', onTap: () => _pickUpload('ktp'))),
                  ],
                ),
                const SizedBox(height: 16),
                TextField(controller: _nama, decoration: const InputDecoration(labelText: 'Nama lengkap')),
                TextField(controller: _telepon, decoration: const InputDecoration(labelText: 'Telepon'), keyboardType: TextInputType.phone),
                TextField(controller: _alamat, decoration: const InputDecoration(labelText: 'Alamat sesuai KTP'), maxLines: 2),
                TextField(controller: _nik, decoration: const InputDecoration(labelText: 'NIK (opsional)'), keyboardType: TextInputType.number),
                const SizedBox(height: 8),
                ListTile(
                  contentPadding: EdgeInsets.zero,
                  title: Text(_tglLahir == null
                      ? 'Tanggal lahir'
                      : DateFormat('dd/MM/yyyy').format(_tglLahir!)),
                  trailing: const Icon(Icons.calendar_month),
                  onTap: () async {
                    final now = DateTime.now();
                    final d = await showDatePicker(
                      context: context,
                      initialDate: _tglLahir ?? DateTime(now.year - 20),
                      firstDate: DateTime(1940),
                      lastDate: now,
                      locale: const Locale('en'),
                    );
                    if (d != null && mounted) setState(() => _tglLahir = d);
                  },
                ),
                const Text('Jenis kelamin'),
                SegmentedButton<String>(
                  segments: const [
                    ButtonSegment(value: 'L', label: Text('Laki-laki')),
                    ButtonSegment(value: 'P', label: Text('Perempuan')),
                  ],
                  selected: {_jk},
                  onSelectionChanged: (s) => setState(() => _jk = s.first),
                ),
                if (_error != null) ...[
                  const SizedBox(height: 8),
                  Text(_error!, style: const TextStyle(color: Colors.red)),
                ],
                const SizedBox(height: 16),
                FilledButton(
                  onPressed: _saving ? null : _save,
                  child: Text(_saving ? 'Menyimpan…' : 'Simpan profil'),
                ),
              ],
            ),
    );
  }
}

class _PhotoBox extends StatelessWidget {
  const _PhotoBox({required this.label, required this.file, required this.folder, required this.onTap});
  final String label;
  final String? file;
  final String folder;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    final url = AppConfig.uploadUrl(folder, file);
    return InkWell(
      onTap: onTap,
      borderRadius: BorderRadius.circular(12),
      child: Container(
        height: 120,
        decoration: BoxDecoration(
          border: Border.all(color: Colors.black12),
          borderRadius: BorderRadius.circular(12),
          color: Colors.white,
        ),
        clipBehavior: Clip.antiAlias,
        child: url.isEmpty
            ? Column(
                mainAxisAlignment: MainAxisAlignment.center,
                children: [
                  const Icon(Icons.add_a_photo_outlined),
                  Text(label, textAlign: TextAlign.center, style: const TextStyle(fontSize: 12)),
                ],
              )
            : Stack(
                fit: StackFit.expand,
                children: [
                  Image.network(url, fit: BoxFit.cover),
                  Align(
                    alignment: Alignment.bottomCenter,
                    child: Container(
                      width: double.infinity,
                      color: Colors.black54,
                      padding: const EdgeInsets.all(4),
                      child: Text(label, textAlign: TextAlign.center, style: const TextStyle(color: Colors.white, fontSize: 11)),
                    ),
                  ),
                ],
              ),
      ),
    );
  }
}
