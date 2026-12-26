# Kredit Aset — ClinicARNusantara

- **Nama Paket:** `ClinicARNusantara`
- **Pembuat:** Buatan sendiri / Tim Proyek (dibuat dengan bantuan AI 3D generator & disunting di Blender)
- **URL:** Tidak ada (aset lokal hasil pembuatan dengan bantuan AI & Blender; file sumber: `Doni (2).blend`, `Siti.blend`, `Budi.blend`, `ClinicBed.blend`, `small bedside cabinet 3d model` & `patient monitor 3d model` dari Tripo Studio → Blender, serta `FirstAidKit.fbx` & `IVStand.fbx` buatan prosedural Blender)
- **Jenis Lisensi:** Aset Internal Proyek / AI-Assisted *(bukan paket pihak ketiga CC-BY sehingga tidak memerlukan atribusi pihak ketiga; harap verifikasi syarat penggunaan / Terms of Service layanan AI yang dipakai sebelum rilis publik atau komersial)*
- **Tanggal Unduh / Buat:** `2026-12-22`
- **Gaya Visual:** Low-poly chibi bersudut halus, warna blok (konsisten untuk paket `ClinicARNusantara`)

## Daftar Aset & Spesifikasi Teknis

| File | Keterangan | Spesifikasi |
| :--- | :--- | :--- |
| `Assets/ThirdParty/ClinicARNusantara/Doni.fbx` | Karakter pasien `Doni` (5 mesh: `Doni_Body`, `Doni_Head`, `Doni_RightArm`, `Wound_Doni`, `Wound_Doni_Bandaged`) | Total **8.470 tris** (memenuhi anggaran performa `≤ 20.000 tris`); tanpa rig/animasi |
| `Assets/ThirdParty/ClinicARNusantara/Textures/Doni-Atlas.png` | Tekstur atlas warna utama | **1024 × 1024 px** PNG (memenuhi batas maksimal 1024 px) |
| `Assets/ThirdParty/ClinicARNusantara/Siti.fbx` | Karakter pasien `Siti` (2 mesh: `Siti_Body`, `Siti_Head`) | Total **7.012 tris** (memenuhi anggaran performa `≤ 20.000 tris`); tanpa rig/animasi |
| `Assets/ThirdParty/ClinicARNusantara/Textures/Siti-Atlas.png` | Tekstur atlas warna utama Siti | **1024 × 1024 px** PNG (memenuhi batas maksimal 1024 px) |
| `Assets/ThirdParty/ClinicARNusantara/Budi.fbx` | Karakter pasien `Budi` (3 mesh: `Budi_Body`, `Budi_Head`, `Budi_RightFoot`) | Total **8.288 tris** (memenuhi anggaran performa `≤ 20.000 tris`); tanpa rig/animasi |
| `Assets/ThirdParty/ClinicARNusantara/Textures/Budi-Atlas.png` | Tekstur atlas warna utama Budi | **1024 × 1024 px** PNG (memenuhi batas maksimal 1024 px) |
| `Assets/ThirdParty/ClinicARNusantara/ClinicBed.fbx` | Kasur klinik `Clinic Bed` (1 mesh: `Clinic Bed`, termasuk rangka, kaki, kasur teal, bantal, dan pagar samping) | Total **2.890 tris**; tanpa rig/animasi |
| `Assets/ThirdParty/ClinicARNusantara/Textures/ClinicBed.png` | Tekstur palet warna kasur klinik | **128 × 256 px** PNG (memenuhi batas maksimal 1024 px) |
| `Assets/ThirdParty/ClinicARNusantara/BedsideCabinet.fbx` | Meja nakas klinik `BedsideCabinet` (1 mesh, dioptimasi dari `17.974 tris` menjadi `~1.800 tris` via Decimate saat ekspor) | Sekitar **1.800 tris**; tanpa rig/animasi |
| `Assets/ThirdParty/ClinicARNusantara/Textures/BedsideCabinet-BaseColor.png` | Tekstur warna dasar meja nakas (diturunkan dari 2K Tripo) | **1024 × 1024 px** PNG (memenuhi batas maksimal 1024 px) |
| `Assets/ThirdParty/ClinicARNusantara/PatientMonitor.fbx` | Monitor ECG pasien `PatientMonitor` (1 mesh, dioptimasi dari `19.712 tris` menjadi `3.548 tris` via Decimate `0.18` delimit UV/Normal + EdgeSplit `38°`) | **3.548 tris**; tanpa rig/animasi |
| `Assets/ThirdParty/ClinicARNusantara/Textures/PatientMonitor-BaseColor.png` | Tekstur warna dasar monitor pasien (diturunkan dari 2K Tripo) | **1024 × 1024 px** PNG (memenuhi batas maksimal 1024 px) |
| `Assets/ThirdParty/ClinicARNusantara/FirstAidKit.fbx` | Kotak P3K jinjing meja `FirstAidKit` (1 mesh low-poly buatan Blender, gagang + 2 klip pengunci + palang merah depan & atas) | **400 tris**; tanpa rig/animasi |
| `Assets/ThirdParty/ClinicARNusantara/Textures/FirstAidKit-Atlas.png` | Atlas warna blok palet proyek untuk kotak P3K | **512 × 512 px** PNG (memenuhi batas maksimal 1024 px) |
| `Assets/ThirdParty/ClinicARNusantara/IVStand.fbx` | Tiang infus beroda 5 simetris `IVStand` (1 mesh low-poly buatan Blender, papan kertas catatan medis di tengah tiang, kantung infus + label + selang di atas) | **1.124 tris**; tanpa rig/animasi |
| `Assets/ThirdParty/ClinicARNusantara/Textures/IVStand-Atlas.png` | Atlas warna blok + grafis kertas catatan medis & label kantung infus | **512 × 512 px** PNG (memenuhi batas maksimal 1024 px) |

## Catatan Integrasi Unity

- **Penamaan Material:** Material utama diekspor dengan nama `Mat_Doni_ClinicChibi` (dirapikan dari `Doni | Clinic Chibi` saat ekspor agar aman di Windows ketika ekstraksi material di Unity). File sumber `.blend` asli tidak diubah.
- **Vertex Color pada Luka & Perban:** Objek `Wound_Doni` dan `Wound_Doni_Bandaged` menggunakan Vertex Color (`Color`, `SRGB`). Shader bawaan Unity `URP/Lit` tidak otomatis merender Vertex Color, sehingga saat integrasi ke prefab diperlukan shader yang mendukung Vertex Color atau penggantian dengan material/tekstur warna terpisah.
- **Objek Tersembunyi di Blender:** `Wound_Doni_Bandaged` tetap diikutsertakan di dalam `Doni.fbx` agar siap diaktifkan/dinonaktifkan saat perawatan di Mode Klinik.
- **Integrasi Karakter Siti:** Material utama diekspor dengan nama `Mat_Siti_ClinicChibi` (dirapikan dari `Siti | Clinic Chibi` saat ekspor agar aman di Windows). Kompres hangat dahi menggunakan mesh kain lengkung `Prop_Siti_WarmCompress` di atas dahi `Siti_Head`, sedangkan gelas air minum memakai `Prop_GingerDrink` di atas meja nakas.
- **Integrasi Karakter Budi:** Material utama diekspor dengan nama `Mat_Budi_ClinicChibi` (dirapikan dari `Budi | Clinic Chibi` saat ekspor agar aman di Windows). Efek pembengkakan keseleo memakai `Prop_Budi_SwollenAnkle` (URP Transparent merah lembut), istirahat kaki memakai bantal penyangga `Prop_Budi_RestPillow`, dan kompres dingin memakai `Prop_Budi_IcePack` berbalut kain krem di pergelangan kaki kanan `Budi_RightFoot`.
- **Integrasi Kasur Klinik:** Material utama diekspor dengan nama `Mat_ClinicBed_TealPorcelain` (dirapikan dari `Clinic | Teal and porcelain` saat ekspor agar aman di Windows). Model `ClinicBed.fbx` menggantikan primitif kasur lama di `Prefab_PatientBed.prefab` dengan kaki kasur tepat di `Y = 0` di atas bidang bayangan AR.
- **Integrasi Meja Nakas:** Material `Mat_BedsideCabinet` (`URP/Lit`), menggantikan primitif `CabinetBody` di `Prefab_PatientBed.prefab` dengan laci menghadap depan (`-Z`) dan permukaan meja rapi untuk `ECGMonitor`, `FirstAidKit`, serta gelas air minum `Prop_GingerDrink`.
- **Integrasi Monitor Pasien:** Material `Mat_PatientMonitor` (`URP/Lit`), menggantikan primitif `ECGMonitor` + `ECGWave` di atas `BedsideCabinet` pada `Prefab_PatientBed.prefab`.
- **Integrasi Kotak P3K & Tiang Infus:** Material `Mat_FirstAidKit` dan `Mat_IVStand` (`URP/Lit`), dibuat langsung di Blender sesuai palet proyek (bukan campuran gaya). `FirstAidKit.fbx` menggantikan kotak P3K primitif di atas `BedsideCabinet`, dan `IVStand.fbx` menggantikan tiang infus lama dengan 5 roda simetris menapak `Y = 0` serta papan kertas catatan medis di tengah tiang.
- **Animasi / Mixamo:** Tidak digunakan pada aset ini. Jika kelak menambahkan animasi dari Mixamo, gunakan khusus untuk animasi karakter dan periksa kembali ketentuan lisensinya sebelum dipakai.
