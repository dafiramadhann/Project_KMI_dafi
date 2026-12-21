# PROJECT_CONTEXT — AR Klinik Nusantara

Ringkasan status proyek untuk konteks **Claude Projects** (hemat token). Diperbarui: **22 Desember 2026** (HEAD `main`: `f9330e1`).

## 1. Profil Proyek & Target Build
- **Engine:** Unity 6.5 (`6000.5.9f1`), URP `17.5.0`, AR Foundation & ARCore `6.5.0`, XRI `3.5.1`.
- **Target:** Android Portrait (`1080×1920`, `CanvasScaler` Scale With Screen Size, `match = 0.5`).
- **Package / Build:** `com.KMI.ARKlinikNusantara`, IL2CPP, ARM64, OpenGLES3, `MinSDK 26` (Android 8.0), `TargetSDK Auto`.
- **Perangkat Uji:** Samsung Galaxy A32 (`SM-A325F`, `RR8T905PW6J`), Android 13 (API 33), `arm64-v8a`, `com.google.ar.core` `1.58.263130293`.

## 2. Alur Gameplay & Arsitektur Skrip Utama
Alur layar: **Menu Utama → Mode Cari Bahan (AR 360°) → Mode Klinik (taruh kasur + drag-drop perawatan) → Ensiklopedia → Laporan Guru**.
- **Mode Cari Bahan:** `ARWorldItemSpawner`, `ARItemTracker`, `ARInteractionHandler` (collector tunggal), `SpatialRadarUI`, `ItemCollectedPopupUI`. *(Catatan: `ARInteractionHandler.cs:325` `fontSize = 14` adalah dead code.)*
- **Mode Klinik:** `ARTabletopPlacement`, `ARBedManipulator`, `PatientTreatmentController`, `TreatmentUIController`, `UIDragToWorldHandler`, `MascotUIController`, `MascotGuideManager`.
- **Ensiklopedia & Guru:** `EncyclopediaUI`, `InventoryEncyclopediaManager`, `TeacherDashboardController`.
- **Generator Editor:** `SceneAutoBuilder.cs`, `PrefabGenerator.cs`, `ModelTextureGenerator.cs`, `UISpriteGenerator.cs`, `UIThemeGenerator.cs`, `SeedDataGenerator.cs`, `TreatmentFeedbackMatrixValidator.cs`.
- **Visual 3D:** `ARShadowPlaneSpawner.cs`, `ARItemOutlineHighlight.cs`, `PatientBreathingIdle.cs`.

## 3. Konten Medis (1 Sumber ScriptableObject)
Semua teks bersumber dari `ItemData` (10 bahan + 2 aksi) dan `PatientCaseData` (3 kasus), bahasa siswa SD kelas 4–6. `VerificationStatus = Belum`, `SourceReference` sengaja kosong (daftar klaim untuk guru UKS/PMI ada di `Docs/ToVerify.md`).
- **Luka Gores (Doni, lengan kanan):** Air Mengalir → Plester/Perban. Antiseptik opsional setelah Air Mengalir; Daun Sirih = pelengkap tradisional; Lidah Buaya = pengecoh luka terbuka berdarah.
- **Demam (Siti, kepala):** Kompres Hangat → Aksi "Beri Minum Air".
- **Keseleo (Budi, pergelangan kaki):** Aksi "Istirahatkan" → Kompres Dingin Berbalut Kain. Perban Elastis opsional setelah Kompres Dingin.

## 4. Design System C-1 & Standar UI
- **Palet (`KlinikNusantaraTheme.asset`):** Latar krem `#FFF6E5`, utama teal `#2BB8A5`, aksen coral `#FF7A59`, highlight `#FFC93C`, teks navy `#2D3A5A`, benar `#4CAF7A`, salah/peringatan `#E85D5D`.
- **Font:** Nunito SDF (`Assets/TextMesh Pro/Resources/Fonts & Materials/Nunito-{Bold,Regular} SDF.asset`); lisensi `Assets/Fonts/OFL.txt` sudah diunduh.
- **Kontras & Ukuran Teks:** Semua pasangan teks/latar ≥ `4.5:1`; semua teks ≥ `28px`, `overflow = 0` di 19.5:9, 16:9, dan 4:3. **Satu pengecualian terbuka:** `DistanceText` (`SceneAutoBuilder.cs:1030`, `min = 22`) untuk Batch B-4.
- **Ruang AR Tengah Mode Klinik (dengan Maskot aktif & laci terbuka):** `51.4%` (19.5:9), `50.3%` (16:9), `47.1%` (4:3) — lulus batas ≥ `45%`.

## 5. Riwayat Tahap Selesai (Branch `main`)
- **Tahap A (A1–A4):** Bersih-bersih teknis, 1 sumber data medis, perbaikan bug popup & umpan balik salah, hapus `levelplay` & `purchasing`.
- **Tahap B (B-1 s.d. B-3):** Layout responsif & Safe Area; `91ced9b` (B-2 Mode Klinik + Maskot ≥28px, laci 2 kolom, panel Info); `20e6266` (B-3 seluruh aplikasi ≥28px kecuali `DistanceText`).
- **Tahap C (C-1, C-2a, C-2b-1, C-2b-2):** `d8d07a1`, `ae12598`, `a538ee8`, `c46eabd` — seluruh layar bergaya C-1, semua token `legacy*` & 6 sprite UI yatim dihapus.
- **`3f96cd6`:** Fix format jarak radar `SpatialRadarUI.cs:287,291` (`{distance:0.1}` → `{distance:0.0}`). Bug sebelumnya menampilkan `11–21 m` padahal radius spawn `1.45–3.0 m` (skala `XR Origin` & `AR Session` = `1`).
- **`f9330e1`:** Tambahkan `/[Aa]ssets/Resources/GDKEditionAutoGen*` ke `.gitignore` + `git restore` noise reserialisasi 4 prefab 3D & 3 `.mat`.

## 6. Status Build Android & Working Tree Saat Ini
- **APK Dev:** `Builds/ARKlinikNusantara-dev.apk` (`48.00 MB`, gitignored) sudah berhasil dibangun (`0 error`, `6 warning`) dan berjalan lancar di `SM-A325F`. *(Perlu rebuild jika ingin menguji fix radar `3f96cd6` di HP.)*
- **Belum di-commit:**
  - `ProjectSettings/ProjectSettings.asset` (`AndroidMinSdkVersion: 34 → 26` + batching Android).
  - `Assets/Fonts/OFL.txt` (tunggu Unity generate `OFL.txt.meta` sebelum commit).
  - Reserialisasi build Android: `SampleScene.unity`, `DefaultVolumeProfile.asset`, `URP-Performant.asset`, `UniversalRenderPipelineGlobalSettings.asset`.

## 7. Hasil Audit Batch D-0 (3D & Rendering AR — Read-Only)
Semua 3D gameplay dibuat prosedural dari primitif Unity oleh `PrefabGenerator.cs` (`Cube=12`, `Cyl=80`, `Sph=768`, `Cap=768` tris). Seluruh 12 tekstur 3D berukuran `256×256` (`URP/Lit` Opaque: 94 mat; `URP/Particles/Unlit`: 2 mat).
- **Mode Klinik (`Prefab_PatientBed`):** `23.528 tris` (pasien `16.532`), 72 renderer, 33 mat, **61 collider**.
- **Mode Cari Bahan (10 `Prefab_Item_*`):** `28.172 tris` (`DaunSirih` sendiri `15.712 tris` / 56%), 100 renderer, **100 collider**.
- **3 Temuan Kritis D-0:**
  1. **Bayangan hilang di Android:** `ARShadowPlaneSpawner.shadowShader` bernilai `null` di prefab & `URPShadowReceiver.shader` tidak masuk `AlwaysIncludedShaders`.
  2. **URP `URP-Performant.asset` & kamera (Quality `Balanced`):** `4x MSAA` + `SMAA High` (double AA), `HDR = 1`, `IntermediateTexture = Always`, dan `GlobalVolumeProfile.asset` berisi 4 slot `null` (`{fileID: 0}`).
  3. **SRP Batcher putus di Mode Cari Bahan:** `ARItemOutlineHighlight.cs` memakai `MaterialPropertyBlock`.
- **Anggaran Performa Disetujui:** `≤ 20.000 tris`, `≤ 60 draw call`, `≤ 15 material` per layar.

## 8. Rencana Berikutnya & Gate Wajib
1. **Baseline uji HP (7 poin + rekaman layar)** sebelum ubah rendering/collider.
2. **Batch D-1** (1 perubahan per langkah, uji HP tiap langkah):
   - (a) Perbaiki shader bayangan (`AlwaysIncludedShaders`).
   - (b) URP: `2x MSAA`, SMAA off, HDR off, post-process volume kosong off *(diuji terpisah — ARCore sensitif terhadap MSAA/`IntermediateTexture`)*.
   - (c) Hapus collider dekoratif (wajib pertahankan collider tap bahan & drop hotspot).
   - (d) Highlight item tanpa `MaterialPropertyBlock`.
3. **Batch D-2:** Ganti `Sphere`/`Capsule` 768 tris dengan mesh low-poly buatan skrip (~100–200 tris).
4. **Batch B-4:** Lebarkan `DistanceBadge` / clamp `SpatialRadarUI` agar `DistanceText ≥ 28px`.
5. **Verifikasi medis:** Isi `SourceReference` & `VerificationStatus` berdasarkan `Docs/ToVerify.md` bersama guru UKS/PMI.

**Gate wajib lintas batch:** Compile `0 error / 0 warning`; `TreatmentFeedbackMatrixValidator` (`Docs/FeedbackMatrix.md`) = **72 uji (7 Benar, 1 Opsional, 64 Salah), 0 fallback generik, 0 sukses keliru, 0 pesan salah dobel**.

## 9. Aturan Kerja Agen
- Mode **Planning** dulu (`LANGKAH 0` audit → BERHENTI → tunggu persetujuan → `LANGKAH 1` edit).
- Scope file ketat sesuai izin batch; jangan sentuh UI, data medis, logika kasus, atau 3D di luar scope.
- Jangan `git add -A`, jangan commit tanpa persetujuan, jangan klaim gate lulus tanpa bukti nyata.
