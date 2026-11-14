# Daftar Angka & Klaim Medis untuk Diverifikasi (`TODO-VERIFIKASI`)

Dokumen ini mencatat seluruh angka klinis dan klaim pengolahan bahan yang **belum tercantum di dokumen desain asli pengguna** dan saat ini masih tersimpan apa adanya di data ScriptableObject ([SeedDataGenerator.cs](file:///c:/Users/Acer/Project_KMI_dafi/Assets/Editor/SeedDataGenerator.cs)).

Status semua item di bawah: **`TODO-VERIFIKASI` (Belum diverifikasi guru UKS / pembina PMI)**.

---

## 1. Angka Klinis & Durasi Tindakan

| No | Tag | Nilai / Klaim Saat Ini | Lokasi Aset & Field | Sumber Kode | Catatan Verifikasi Guru UKS / PMI |
| :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | `TODO-VERIFIKASI` | **"ditekan 5 menit"** (`darah terus memancar tidak berhenti setelah ditekan 5 menit`) | `Item_AirMengalir` (`limitationWarning`) | [SeedDataGenerator.cs#L44-L45](file:///c:/Users/Acer/Project_KMI_dafi/Assets/Editor/SeedDataGenerator.cs#L44-L45) | Pastikan durasi batas penekanan luka sebelum rujuk ke Puskesmas/dokter sesuai pedoman P3K anak SD. |
| 2 | `TODO-VERIFIKASI` | **"lebih dari 39 derajat Celsius"** (`Jika demam sangat tinggi lebih dari 39 derajat Celsius atau disertai kejang, segera ke dokter`) | `Item_KompresHangat` (`limitationWarning`) | [SeedDataGenerator.cs#L97](file:///c:/Users/Acer/Project_KMI_dafi/Assets/Editor/SeedDataGenerator.cs#L97) | Konfirmasi apakah ambang suhu rujukan untuk anak SD sebaiknya 39°C, 38,5°C, atau 40°C. |
| 3 | `TODO-VERIFIKASI` | **"38,5 derajat Celsius"**, **"37.6°C"**, **"36.8°C"**, dan angka nadi (`94 bpm`, `86 bpm`, `78 bpm`) | `Case_DemamRingan` (`caseNarrative`, `initialVitalSigns`, `step1VitalSigns`, `completedVitalSigns`, `examinationTip`) | [SeedDataGenerator.cs#L375-L384](file:///c:/Users/Acer/Project_KMI_dafi/Assets/Editor/SeedDataGenerator.cs#L375-L384) | Angka simulasi klinis yang ditambahkan agar tanda vital terlihat; verifikasi kewajaran batas suhu demam ringan dan rentang nadi anak SD. |
| 4 | `TODO-VERIFIKASI` | **"15 sampai 20 menit"** (`tempelkan pada pergelangan kaki yang bengkak selama 15 sampai 20 menit`) | `Item_KompresDingin` (`realWorldUsage`), `Case_KeseleoRingan` (`correctCompletionNote`) | [SeedDataGenerator.cs#L112](file:///c:/Users/Acer/Project_KMI_dafi/Assets/Editor/SeedDataGenerator.cs#L112), [SeedDataGenerator.cs#L497](file:///c:/Users/Acer/Project_KMI_dafi/Assets/Editor/SeedDataGenerator.cs#L497) | Konfirmasi durasi kompres dingin yang aman bagi anak (sering disarankan 10-20 menit dengan jeda). |
| 5 | `TODO-VERIFIKASI` | Angka nadi **`85 bpm` -> `82 bpm` -> `80 bpm`** (Doni) dan **`88 bpm` -> `84 bpm` -> `78 bpm`** (Budi) | `Case_LukaGores`, `Case_KeseleoRingan` (`initialVitalSigns`, `step1VitalSigns`, `completedVitalSigns`) | [SeedDataGenerator.cs#L268-L272](file:///c:/Users/Acer/Project_KMI_dafi/Assets/Editor/SeedDataGenerator.cs#L268-L272), [SeedDataGenerator.cs#L488-L492](file:///c:/Users/Acer/Project_KMI_dafi/Assets/Editor/SeedDataGenerator.cs#L488-L492) | Angka nadi simulasi; konfirmasi bila perlu disesuaikan atau diganti deskripsi non-angka. |

---

## 2. Klaim Manfaat & Cara Olah Bahan Herbal

| No | Tag | Bahan | Klaim / Cara Olah Saat Ini | Lokasi Aset & Field | Sumber Kode | Catatan Verifikasi Guru UKS / PMI |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| 6 | `TODO-VERIFIKASI` | **Daun Sirih** (`Item_DaunSirih`) | - Klaim: `air rebusannya sudah dingin dapat menjadi pelengkap untuk menjaga kebersihan kulit luar` / `membantu melawan kuman ringan di kulit luar`<br>- Cara olah: `beberapa lembar daun sirih dicuci bersih lalu direbus dan ditunggu sampai benar-benar dingin untuk membasuh kulit luar`<br>- Larangan mentah: `Jangan tempelkan tumbukan daun sirih mentah langsung ke dalam luka terbuka` | `Item_DaunSirih` (`basicUsage`, `limitationWarning`, `realWorldUsage`, `ageLevelText`) | [SeedDataGenerator.cs#L131-L142](file:///c:/Users/Acer/Project_KMI_dafi/Assets/Editor/SeedDataGenerator.cs#L131-L142) | Konfirmasi kesesuaian klaim antibakteri ringan & cara penggunaan rebusan dingin pada konteks P3K sekolah dasar. |
| 7 | `TODO-VERIFIKASI` | **Lidah Buaya** (`Item_LidahBuaya`) | - Cara olah: `Kupas kulit daun lidah buaya yang sudah dicuci bersih, buang getah kuningnya, lalu oleskan gel beningnya hanya pada permukaan kulit utuh yang kemerahan karena panas ringan`<br>- Batasan: `gel tanaman mentah tidak steril dan bisa mengiritasi luka terbuka` | `Item_LidahBuaya` (`basicUsage`, `limitationWarning`, `realWorldUsage`, `ageLevelText`) | [SeedDataGenerator.cs#L145-L155](file:///c:/Users/Acer/Project_KMI_dafi/Assets/Editor/SeedDataGenerator.cs#L145-L155) | Verifikasi instruksi pembuangan getah kuning (aloin) dan kesesuaian bahasa keamanan untuk siswa kelas 4-6 SD. |
| 8 | `TODO-VERIFIKASI` | **Jahe** (`Item_Jahe`) | - Cara olah: `Rimpang jahe dicuci bersih, dimemarkan, lalu diseduh dengan air hangat dan sedikit madu atau gula aren untuk diminum perlahan saat cuaca dingin` | `Item_Jahe` (`basicUsage`, `limitationWarning`, `realWorldUsage`, `ageLevelText`) | [SeedDataGenerator.cs#L158-L169](file:///c:/Users/Acer/Project_KMI_dafi/Assets/Editor/SeedDataGenerator.cs#L158-L169) | Verifikasi cara penyajian jahe hangat untuk anak SD serta konsistensi larangan pada demam/luka/keseleo. |
