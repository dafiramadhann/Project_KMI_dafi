using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ARKlinikNusantara.EditorScripts
{
    using ARKlinikNusantara.Core;
    using ARKlinikNusantara.Data;

    /// <summary>
    /// Editor Script untuk meng-generate seluruh aset ScriptableObject (Single Source of Truth):
    /// - 10 ItemData di Assets/Resources/GameData/Items/
    /// - 3 PatientCaseData di Assets/Resources/GameData/Cases/
    /// Seluruh teks menggunakan bahasa anak SD kelas 4-6, tanpa klaim atribut institusi yang belum diverifikasi,
    /// dengan SourceReference kosong ("") dan VerificationStatus = Belum.
    /// </summary>
    public static class SeedDataGenerator
    {
        private const string ITEMS_PATH = "Assets/Resources/GameData/Items";
        private const string CASES_PATH = "Assets/Resources/GameData/Cases";

        [MenuItem("Klinik Nusantara/Generate Seed Data")]
        public static void GenerateSeedDataMenu()
        {
            GenerateSeedData(true);
        }

        public static void GenerateSeedData(bool showDialog = false)
        {
            EnsureDirectoriesExist();

            // =========================================================================
            // 1. GENERATE 10 ITEM DATA (3 HERBAL NUSANTARA & 7 ALAT/BAHAN P3K)
            // =========================================================================

            // 1. Air Mengalir (Bahan Baru - Langkah 1 Luka Gores)
            // TODO-VERIFIKASI: klaim batas waktu perdarahan "ditekan 5 menit" di limitationWarning belum ada di dokumen desain.
            ItemData itemAirMengalir = CreateOrUpdateItem(
                fileName: "Item_AirMengalir",
                id: "air_mengalir",
                itemName: "Air Mengalir",
                category: ItemCategory.P3K,
                shortTagline: "Pembilas Luka Pertama",
                basicUsage: "Membilas tanah, pasir, dan kotoran pada luka gores baru agar luka bersih sebelum ditutup.",
                limitationWarning: "Jika luka sangat dalam, darah terus memancar tidak berhenti setelah ditekan 5 menit, atau tertancap benda tajam, segera bawa ke Puskesmas atau dokter.",
                realWorldUsage: "Siram luka gores di bawah keran air bersih yang mengalir atau tuangkan air bersih dari gayung secara perlahan selama beberapa saat sampai tidak ada lagi tanah atau kotoran yang menempel.",
                ageLevelText: "Air bersih yang mengalir adalah langkah pertama paling penting untuk mencuci luka lecet supaya debu dan kotoran hilang tanpa membuat luka terasa perih."
            );

            // 2. Kasa Steril (Dipisahkan dari Perban Elastis)
            ItemData itemKasaSteril = CreateOrUpdateItem(
                fileName: "Item_PerbanBersih",
                id: "perban_bersih",
                itemName: "Kasa Steril",
                category: ItemCategory.P3K,
                shortTagline: "Penutup Luka Bersih",
                basicUsage: "Menutup luka gores yang sudah dicuci bersih agar terlindung dari debu, lalat, dan kuman.",
                limitationWarning: "Tidak boleh langsung ditempelkan pada luka yang masih kotor penuh tanah, dan harus diganti baru jika kasa sudah basah atau kotor.",
                realWorldUsage: "Setelah luka dibilas air mengalir dan dikeringkan perlahan, tempelkan lembaran kasa steril bersih di atas luka lalu rekatkan tepinya dengan plester.",
                ageLevelText: "Kain kasa berjaring lembut yang sudah bebas kuman untuk menyelimuti luka yang agak lebar setelah lukanya dicuci bersih."
            );

            // 3. Plester Cepat
            ItemData itemPlester = CreateOrUpdateItem(
                fileName: "Item_PlesterCepat",
                id: "plester_cepat",
                itemName: "Plester Cepat",
                category: ItemCategory.P3K,
                shortTagline: "Penutup Luka Kecil",
                basicUsage: "Menutup luka gores atau lecet kecil secara praktis setelah luka dicuci dengan air mengalir.",
                limitationWarning: "Hanya untuk luka gores kecil dan dangkal. Tidak cocok untuk luka yang lebar, luka bakar, atau luka yang masih basah dan kotor.",
                realWorldUsage: "Buka bungkus plester tanpa menyentuh bantalan putih di bagian tengahnya, lalu tempelkan tepat menutupi luka yang sudah bersih dan kering.",
                ageLevelText: "Plester praktis dengan bantalan lembut di tengahnya untuk melindungi luka lecet kecil dari gesekan baju dan debu."
            );

            // 4. Cairan Antiseptik
            ItemData itemAntiseptik = CreateOrUpdateItem(
                fileName: "Item_CairanAntiseptik",
                id: "cairan_antiseptik",
                itemName: "Cairan Antiseptik",
                category: ItemCategory.P3K,
                shortTagline: "Pembersih Kuman Kulit",
                basicUsage: "Membantu membersihkan kuman di kulit sekitar luka setelah luka terlebih dahulu dibilas dengan air mengalir.",
                limitationWarning: "Jangan dituangkan berlebihan langsung ke luka yang dalam, jangan terkena mata, dan tidak boleh diminum. Tetap wajib mencuci luka dengan air mengalir terlebih dahulu.",
                realWorldUsage: "Setelah luka dibilas bersih dengan air mengalir, oleskan sedikit cairan antiseptik menggunakan kapas atau kasa di tepi sekitar luka sebelum ditutup.",
                ageLevelText: "Cairan obat luar di kotak P3K yang membantu mengusir kuman di sekitar luka setelah luka selesai dicuci air bersih."
            );

            // 5. Kompres Hangat
            // TODO-VERIFIKASI: ambang suhu "39 derajat Celsius" di limitationWarning belum ada di dokumen desain.
            ItemData itemKompresHangat = CreateOrUpdateItem(
                fileName: "Item_KompresHangat",
                id: "kompres_hangat",
                itemName: "Kompres Hangat",
                category: ItemCategory.P3K,
                shortTagline: "Penurun Panas Demam",
                basicUsage: "Membantu menurunkan suhu tubuh saat demam ringan dengan cara ditempelkan pada dahi atau lipatan ketiak.",
                limitationWarning: "Jangan gunakan untuk kaki yang baru keseleo karena justru membuat bengkak makin besar. Jika demam sangat tinggi lebih dari 39 derajat Celsius atau disertai kejang, segera ke dokter.",
                realWorldUsage: "Celupkan handuk kecil bersih ke dalam air hangat suam-suam kuku (tidak terlalu panas di kulit), peras airnya, lalu letakkan di dahi teman yang sedang demam.",
                ageLevelText: "Handuk kecil basah yang hangat suam-suam kuku untuk membantu panas di badan keluar perlahan sehingga tubuh terasa lebih nyaman saat demam."
            );

            // 6. Kompres Dingin Berbalut Kain
            // TODO-VERIFIKASI: durasi kompres "15 sampai 20 menit" di realWorldUsage belum ada di dokumen desain.
            ItemData itemKompresDingin = CreateOrUpdateItem(
                fileName: "Item_KompresDingin",
                id: "kompres_dingin",
                itemName: "Kompres Dingin Berbalut Kain",
                category: ItemCategory.P3K,
                shortTagline: "Pereda Bengkak Keseleo",
                basicUsage: "Mengurangi bengkak dan rasa nyeri pada pergelangan kaki yang baru terkilir atau memar setelah bagian yang sakit diistirahatkan.",
                limitationWarning: "Jangan tempelkan es batu langsung ke kulit tanpa dibungkus kain, dan jangan dipakai untuk mengompres anak yang sedang demam karena akan membuat tubuhnya menggigil.",
                realWorldUsage: "Bungkus kantong es dengan kain atau handuk tipis terlebih dahulu, lalu tempelkan pada pergelangan kaki yang bengkak selama 15 sampai 20 menit.",
                ageLevelText: "Kantong es dingin yang dibungkus kain handuk untuk menyejukkan sendi yang terkilir agar bengkaknya cepat kempes dan tidak terlalu sakit."
            );

            // 7. Perban Elastis (Dipisahkan dari Kasa Steril)
            ItemData itemPerbanElastis = CreateOrUpdateItem(
                fileName: "Item_PerbanElastis",
                id: "perban_elastis",
                itemName: "Perban Elastis",
                category: ItemCategory.P3K,
                shortTagline: "Penyangga Sendi Terkilir",
                basicUsage: "Menyangga dan menahan pergelangan kaki atau sendi yang terkilir setelah diistirahatkan dan dikompres dingin agar tidak banyak bergeser.",
                limitationWarning: "Tidak boleh dipakai untuk menutup luka terbuka berdarah secara langsung, dan jangan dililit terlalu kencang sampai jari kaki terasa kesemutan atau membiru.",
                realWorldUsage: "Setelah kaki yang terkilir diistirahatkan dan dikompres dingin, lilitkan perban elastis secukupnya di pergelangan kaki untuk membantu menopang sendi. Jika dicurigai patah tulang, jangan dibalut sendiri dan segera ke rumah sakit.",
                ageLevelText: "Kain perban lentur berwarna cokelat muda khusus untuk menopang pergelangan kaki yang keseleo, bukan untuk menutup luka berdarah."
            );

            // 8. Daun Sirih (Herbal Pelengkap Tradisional)
            // TODO-VERIFIKASI: klaim perebusan & penggunaan daun sirih pada realWorldUsage/ageLevelText perlu verifikasi guru UKS/PMI.
            ItemData itemDaunSirih = CreateOrUpdateItem(
                fileName: "Item_DaunSirih",
                id: "daun_sirih",
                itemName: "Daun Sirih",
                category: ItemCategory.Herbal,
                shortTagline: "Pelengkap Tradisional",
                basicUsage: "Tanaman obat tradisional yang air rebusannya sudah dingin dapat menjadi pelengkap untuk menjaga kebersihan kulit luar, tetapi bukan pengganti mencuci luka dengan air mengalir.",
                limitationWarning: "Bukan pengganti langkah utama membilas luka dengan air bersih mengalir. Jangan tempelkan tumbukan daun sirih mentah langsung ke dalam luka terbuka karena berisiko membawa kotoran.",
                realWorldUsage: "Di rumah, beberapa lembar daun sirih dicuci bersih lalu direbus dan ditunggu sampai benar-benar dingin untuk membasuh kulit luar. Untuk luka lecet baru di sekolah, selalu utamakan mencuci dengan air bersih mengalir terlebih dahulu.",
                ageLevelText: "Daun tanaman merambat tradisional yang dikenal membantu melawan kuman ringan di kulit luar sebagai pelengkap setelah luka dibersihkan dengan air mengalir."
            );

            // 9. Lidah Buaya (Herbal Pengecoh untuk Luka Terbuka)
            // TODO-VERIFIKASI: cara pengolahan lidah buaya ("buang getah kuningnya, lalu oleskan gel beningnya...") belum ada di dokumen desain.
            ItemData itemLidahBuaya = CreateOrUpdateItem(
                fileName: "Item_LidahBuaya",
                id: "lidah_buaya",
                itemName: "Lidah Buaya",
                category: ItemCategory.Herbal,
                shortTagline: "Penyejuk Kulit Kemerahan",
                basicUsage: "Menyejukkan permukaan kulit yang kemerahan dan terasa hangat karena terpapar sinar matahari atau panas sangat ringan yang kulitnya tidak mengelupas.",
                limitationWarning: "Tidak untuk luka terbuka berdarah! Jangan dioleskan pada luka gores berdarah atau luka bakar yang melepuh dan mengelupas karena gel tanaman mentah tidak steril dan bisa mengiritasi luka terbuka.",
                realWorldUsage: "Kupas kulit daun lidah buaya yang sudah dicuci bersih, buang getah kuningnya, lalu oleskan gel beningnya hanya pada permukaan kulit utuh yang kemerahan karena panas ringan.",
                ageLevelText: "Tanaman berdaging tebal berisi gel bening yang sejuk untuk kulit kemerahan karena panas matahari, tetapi tidak boleh dioleskan ke luka lecet yang terbuka dan berdarah."
            );

            // 10. Jahe (Herbal Penghangat Tubuh)
            // TODO-VERIFIKASI: cara penyajian jahe ("dimemarkan, lalu diseduh... madu atau gula aren") belum ada di dokumen desain.
            ItemData itemJahe = CreateOrUpdateItem(
                fileName: "Item_Jahe",
                id: "jahe",
                itemName: "Jahe",
                category: ItemCategory.Herbal,
                shortTagline: "Minuman Penghangat Badan",
                basicUsage: "Minuman tradisional hangat untuk memberikan rasa nyaman saat badan terasa dingin karena kehujanan atau masuk angin ringan.",
                limitationWarning: "Bukan pengganti minum air putih saat demam, tidak boleh dioleskan pada luka gores karena sangat perih, dan tidak boleh dibalurkan ke kaki yang baru keseleo karena rasa panasnya memperparah bengkak.",
                realWorldUsage: "Rimpang jahe dicuci bersih, dimemarkan, lalu diseduh dengan air hangat dan sedikit madu atau gula aren untuk diminum perlahan saat cuaca dingin.",
                ageLevelText: "Rimpang tanaman tradisional untuk membuat minuman hangat saat cuaca dingin, tetapi bukan obat oles untuk luka maupun keseleo."
            );

            // =========================================================================
            // 2. GENERATE 3 PATIENT CASE DATA (LUKA GORES, DEMAM RINGAN, KESELEO RINGAN)
            // =========================================================================

            // -------------------------------------------------------------------------
            // KASUS 1: LUKA GORES (DONI - LENGAN KANAN)
            // Alur: Langkah 1 = Air Mengalir -> Langkah 2 = Kasa Steril / Plester Cepat
            // -------------------------------------------------------------------------
            var stepsLukaGores = new List<TreatmentStep>
            {
                new TreatmentStep
                {
                    stepDescription = "Langkah 1: Bersihkan luka di lengan kanan Doni dengan Air Mengalir",
                    requiredActionId = "",
                    requiredActionLabel = "",
                    acceptedItems = new List<ItemData> { itemAirMengalir }
                },
                new TreatmentStep
                {
                    stepDescription = "Langkah 2: Tutup luka yang sudah bersih dengan Kasa Steril atau Plester Cepat",
                    requiredActionId = "",
                    requiredActionLabel = "",
                    acceptedItems = new List<ItemData> { itemKasaSteril, itemPlester },
                    optionalAcceptedItems = new List<ItemData> { itemAntiseptik },
                    optionalAcceptedFeedback = "Bagus, Cairan Antiseptik boleh dioleskan tipis di sekitar luka yang sudah dibilas air! Sekarang lanjut tutup luka dengan Kasa Steril atau Plester Cepat."
                }
            };

            var wrongLukaGores = new List<WrongActionFeedback>
            {
                new WrongActionFeedback
                {
                    wrongItem = itemAirMengalir,
                    medicalRiskExplanation = "Luka di lengan kanan Doni sudah bersih dibilas Air Mengalir. Sekarang lanjutkan ke Langkah 2: tutup luka dengan Kasa Steril atau Plester Cepat!"
                },
                new WrongActionFeedback
                {
                    wrongItem = itemKasaSteril,
                    medicalRiskExplanation = "Luka di lengan kanan Doni masih ada pasir dan kotorannya. Jangan langsung ditutup Kasa Steril ya! Bilas dulu lukanya dengan Air Mengalir pada Langkah 1."
                },
                new WrongActionFeedback
                {
                    wrongItem = itemPlester,
                    medicalRiskExplanation = "Tunggu dulu! Luka di lengan kanan Doni masih kotor. Cuci dulu lukanya dengan Air Mengalir pada Langkah 1 sebelum menempelkan Plester Cepat."
                },
                new WrongActionFeedback
                {
                    wrongItem = itemAntiseptik,
                    medicalRiskExplanation = "Bilas dulu dengan air mengalir, baru antiseptik boleh dipakai di sekitar luka."
                },
                new WrongActionFeedback
                {
                    wrongItem = itemDaunSirih,
                    medicalRiskExplanation = "Daun sirih adalah pelengkap tradisional untuk kebersihan kulit luar, bukan pengganti langkah utama membersihkan luka dengan Air Mengalir. Gunakan Air Mengalir dulu untuk membilas luka Doni ya!"
                },
                new WrongActionFeedback
                {
                    wrongItem = itemLidahBuaya,
                    medicalRiskExplanation = "Lidah buaya tidak untuk luka terbuka berdarah seperti di lengan kanan Doni! Gel lidah buaya hanya untuk menyejukkan kulit utuh yang kemerahan karena panas."
                },
                new WrongActionFeedback
                {
                    wrongItem = itemJahe,
                    medicalRiskExplanation = "Jahe adalah bahan minuman penghangat badan, tidak boleh diberikan pada luka gores terbuka karena rasanya pedas dan membuat luka lengan kanan Doni sangat perih!"
                },
                new WrongActionFeedback
                {
                    wrongItem = itemKompresHangat,
                    medicalRiskExplanation = "Kompres hangat dipakai di dahi untuk membantu menurunkan panas demam, bukan untuk membersihkan atau menutup luka gores berdarah di lengan kanan Doni."
                },
                new WrongActionFeedback
                {
                    wrongItem = itemKompresDingin,
                    medicalRiskExplanation = "Kompres dingin berbalut kain dipakai untuk mengurangi bengkak pada kaki yang terkilir. Luka gores di lengan kanan Doni harus dicuci Air Mengalir lalu ditutup Kasa Steril atau Plester Cepat."
                },
                new WrongActionFeedback
                {
                    wrongItem = itemPerbanElastis,
                    medicalRiskExplanation = "Perban elastis dipakai untuk menyangga sendi kaki yang terkilir, bukan untuk menutup luka terbuka berdarah. Gunakan Kasa Steril atau Plester Cepat setelah luka Doni dicuci Air Mengalir."
                },
                new WrongActionFeedback
                {
                    wrongActionId = "aksi_istirahatkan",
                    medicalRiskExplanation = "Aksi 'Istirahatkan' adalah langkah pertama untuk sendi kaki yang keseleo. Untuk luka gores di lengan kanan Doni, langkah pertamanya adalah mencuci luka dengan Air Mengalir."
                },
                new WrongActionFeedback
                {
                    wrongActionId = "aksi_beri_minum_air",
                    medicalRiskExplanation = "Aksi 'Beri Minum Air' adalah langkah kedua untuk teman yang sedang demam. Untuk merawat luka gores di lengan kanan Doni, bilas lukanya dengan Air Mengalir lalu tutup dengan Kasa Steril atau Plester Cepat."
                }
            };

            // TODO-VERIFIKASI: angka nadi "85 bpm / 82 bpm / 80 bpm" di Case_LukaGores belum ada di dokumen desain.
            CreateOrUpdateCase(
                fileName: "Case_LukaGores",
                caseTitle: "Kasus 1: Luka Gores di Lengan Kanan",
                patientName: "Doni",
                avatarResourcePath: "Icons/icon_avatar_doni",
                condition: PatientCondition.LukaGores,
                patientDialogue: "<i>\"Aduh Dokter Cilik, lengan kananku lecet dan berdarah karena tergores ranting... tolong bersihkan dan tutup lukaku ya!\"</i>",
                caseNarrative: "Saat bermain di halaman sekolah, Doni terjatuh dan lengan kanannya tergores ranting pohon. Lukanya tampak kotor terkena debu dan mengeluarkan sedikit darah.",
                incidentStory: "Doni terjatuh saat berlari di dekat taman sekolah pada jam istirahat. Lengan kanannya tergores ranting pohon hingga lecet berdarah dan terkena debu tanah.",
                missionChecklist: "1. Langkah 1: Bilas luka lengan kanan dengan Air Mengalir\n2. Langkah 2: Tutup luka dengan Kasa Steril atau Plester Cepat",
                initialVitalSigns: "<b>[LUKA GORES] Lengan Kanan Lecet</b> | Nadi: 85 bpm | <i>Tugas: 1. Bilas Air Mengalir, 2. Tutup Kasa Steril / Plester Cepat</i>",
                step1VitalSigns: "<b>[LUKA BERSIH] Debu & tanah terbilas</b> | Nadi: 82 bpm | <i>Langkah 2: Tutup lengan kanan dengan Kasa Steril atau Plester Cepat</i>",
                completedVitalSigns: "<b>[TERLINDUNGI] Luka tertutup rapi</b> | Nadi: 80 bpm | <i>Luka lengan kanan Doni bersih dan aman dari kuman!</i>",
                step1GuidePrompt: "Langkah 1: Tarik AIR MENGALIR dari kotak obat ke luka di lengan kanan Doni untuk membilas kotorannya!",
                step2GuidePrompt: "Bagus! Luka lengan kanan Doni sudah bersih. Langkah 2: Tarik KASA STERIL atau PLESTER CEPAT ke lengan kanan Doni!",
                completedGuidePrompt: "Hebat Dokter Cilik! Luka di lengan kanan Doni sudah bersih, tertutup rapi, dan Doni tersenyum kembali!",
                examinationTip: "[Pemeriksaan Lengan Kanan] Kulit lengan kanan Doni lecet berdarah dan kotor! Langkah 1: Bilas dengan Air Mengalir, Langkah 2: Tutup dengan Kasa Steril atau Plester Cepat.",
                steps: stepsLukaGores,
                wrongFeedbacks: wrongLukaGores,
                completionNote: "Di Dunia Nyata:\nSaat mengalami luka gores ringan, cuci tanganmu lebih dulu, lalu bilas luka di bawah air bersih yang mengalir agar debu dan pasir hilang. Keringkan tepi luka perlahan dan tutup dengan kasa steril atau plester. Jika luka sangat dalam atau perdarahan tidak berhenti, segera minta bantuan guru UKS atau bawa ke Puskesmas.",
                ageLevelText: "Jika temanmu mengalami luka lecet di lengan kanan, jangan langsung ditutup plester atau diberi gel lidah buaya. Cuci dulu lukanya dengan air bersih yang mengalir, lalu tutup dengan kasa steril atau plester."
            );

            // -------------------------------------------------------------------------
            // KASUS 2: DEMAM RINGAN (SITI - DAHI)
            // Alur: Langkah 1 = Kompres Hangat -> Langkah 2 = Aksi "Beri Minum Air"
            // -------------------------------------------------------------------------
            var stepsDemam = new List<TreatmentStep>
            {
                new TreatmentStep
                {
                    stepDescription = "Langkah 1: Letakkan Kompres Hangat pada dahi Siti",
                    requiredActionId = "",
                    requiredActionLabel = "",
                    acceptedItems = new List<ItemData> { itemKompresHangat }
                },
                new TreatmentStep
                {
                    stepDescription = "Langkah 2: Lakukan aksi 'Beri Minum Air' agar Siti tidak kekurangan cairan",
                    requiredActionId = "aksi_beri_minum_air",
                    requiredActionLabel = "Beri Minum Air",
                    acceptedItems = new List<ItemData>()
                }
            };

            var wrongDemam = new List<WrongActionFeedback>
            {
                new WrongActionFeedback
                {
                    wrongItem = itemKompresHangat,
                    medicalRiskExplanation = "Kain Kompres Hangat sudah terpasang di dahi Siti. Sekarang lanjutkan ke Langkah 2: tekan tombol aksi 'Beri Minum Air' agar tubuh Siti tidak kekurangan cairan!"
                },
                new WrongActionFeedback
                {
                    wrongItem = itemKompresDingin,
                    medicalRiskExplanation = "Jangan mengompres teman yang sedang demam dengan es atau kompres dingin! Suhu dingin yang mendadak justru membuat Siti menggigil kedinginan dan panas di dalam tubuhnya sulit keluar."
                },
                new WrongActionFeedback
                {
                    wrongItem = itemJahe,
                    medicalRiskExplanation = "Saat anak sedang demam, minuman yang paling dibutuhkan adalah air putih biasa melalui aksi 'Beri Minum Air' agar tidak kekurangan cairan, bukan jahe yang rasanya pedas di perut."
                },
                new WrongActionFeedback
                {
                    wrongItem = itemAirMengalir,
                    medicalRiskExplanation = "Air Mengalir dari keran dipakai untuk membilas luka gores yang kotor di kulit. Untuk memberi Siti air putih matang, selesaikan Langkah 1 (Kompres Hangat) lalu tekan tombol aksi 'Beri Minum Air' ya!"
                },
                new WrongActionFeedback
                {
                    wrongItem = itemKasaSteril,
                    medicalRiskExplanation = "Kasa Steril dipakai untuk menutup luka gores yang berdarah, bukan untuk mengompres dahi Siti yang sedang demam."
                },
                new WrongActionFeedback
                {
                    wrongItem = itemPlester,
                    medicalRiskExplanation = "Plester Cepat adalah penutup luka gores kecil di kulit, tidak bisa menurunkan suhu badan Siti yang sedang demam."
                },
                new WrongActionFeedback
                {
                    wrongItem = itemAntiseptik,
                    medicalRiskExplanation = "Cairan Antiseptik adalah obat luar pembersih kuman di sekitar luka gores, tidak boleh dipakai untuk mengompres demam atau diminum!"
                },
                new WrongActionFeedback
                {
                    wrongItem = itemPerbanElastis,
                    medicalRiskExplanation = "Perban Elastis dipakai untuk menyangga pergelangan kaki yang keseleo, bukan untuk merawat Siti yang sedang demam."
                },
                new WrongActionFeedback
                {
                    wrongItem = itemDaunSirih,
                    medicalRiskExplanation = "Daun Sirih adalah tanaman pelengkap tradisional untuk kebersihan kulit luar, bukan untuk menurunkan panas demam Siti. Gunakan Kompres Hangat di dahi Siti ya!"
                },
                new WrongActionFeedback
                {
                    wrongItem = itemLidahBuaya,
                    medicalRiskExplanation = "Lidah buaya tidak untuk luka terbuka berdarah dan juga bukan obat penurun demam. Untuk membantu Siti yang demam, gunakan Kompres Hangat lalu tekan aksi 'Beri Minum Air'."
                },
                new WrongActionFeedback
                {
                    wrongActionId = "aksi_beri_minum_air",
                    medicalRiskExplanation = "Memberi minum air putih memang sangat baik saat demam, tetapi lakukan berurutan ya: Langkah 1 tempelkan Kompres Hangat di dahi Siti terlebih dahulu, baru Langkah 2 tekan tombol 'Beri Minum Air'!"
                },
                new WrongActionFeedback
                {
                    wrongActionId = "aksi_istirahatkan",
                    medicalRiskExplanation = "Aksi 'Istirahatkan' adalah langkah pertama khusus untuk sendi kaki yang terkilir. Siti sudah berbaring di kasur UKS, jadi langsung lakukan Langkah 1 dengan menempelkan Kompres Hangat di dahinya."
                }
            };

            // TODO-VERIFIKASI: angka suhu "38,5 derajat Celsius", "37.6°C", "36.8°C", serta angka nadi bpm di Case_DemamRingan perlu diverifikasi.
            CreateOrUpdateCase(
                fileName: "Case_DemamRingan",
                caseTitle: "Kasus 2: Demam Ringan di Sekolah",
                patientName: "Siti",
                avatarResourcePath: "Icons/icon_avatar_siti",
                condition: PatientCondition.DemamRingan,
                patientDialogue: "<i>\"Dokter Cilik, kepalaku pusing, badanku terasa panas, dan tenggorokanku haus sekali... tolong bantu aku ya!\"</i>",
                caseNarrative: "Siti merasa lemas saat belajar di kelas. Saat diperiksa di ruang UKS, dahinya teraba hangat dengan suhu tubuh 38,5 derajat Celsius.",
                incidentStory: "Sejak pagi hari Siti merasa kurang enak badan. Saat jam pelajaran berlangsung, wajah Siti tampak kemerahan, dahinya panas ketika disentuh, dan ia dibawa beristirahat ke ruang UKS.",
                missionChecklist: "1. Langkah 1: Tempelkan Kompres Hangat pada dahi Siti\n2. Langkah 2: Pilih aksi 'Beri Minum Air' agar Siti tidak kekurangan cairan",
                initialVitalSigns: "<b>[DEMAM] Suhu: 38.5°C</b> | Nadi: 94 bpm | <i>Tugas: 1. Kompres Hangat di dahi, 2. Aksi Beri Minum Air</i>",
                step1VitalSigns: "<b>[MULAI TURUN] Suhu: 37.6°C</b> | Nadi: 86 bpm | <i>Langkah 2: Tekan tombol aksi 'Beri Minum Air' untuk Siti</i>",
                completedVitalSigns: "<b>[SEGAR KEMBALI] Suhu: 36.8°C</b> | Nadi: 78 bpm | <i>Siti sudah nyaman, tidak haus, dan suhu tubuhnya membaik!</i>",
                step1GuidePrompt: "Langkah 1: Tarik KOMPRES HANGAT dari kotak obat ke dahi Siti untuk membantu menurunkan panasnya!",
                step2GuidePrompt: "Bagus! Dahi Siti sudah dikompres hangat. Langkah 2: Tekan tombol aksi 'BERI MINUM AIR' agar Siti tidak kekurangan cairan!",
                completedGuidePrompt: "Hebat Dokter Cilik! Siti sudah dikompres hangat, minum air putih yang cukup, dan merasa jauh lebih segar!",
                examinationTip: "[Pemeriksaan Dahi] Suhu tubuh Siti 38.5°C (Demam Ringan)! Langkah 1: Tempelkan Kompres Hangat di dahi, Langkah 2: Tekan aksi 'Beri Minum Air'.",
                steps: stepsDemam,
                wrongFeedbacks: wrongDemam,
                completionNote: "Di Dunia Nyata:\nSaat teman mengalami demam ringan di sekolah, biarkan ia berbaring dengan pakaian yang nyaman, kompres dahinya atau lipatan ketiak dengan kain hangat suam-suam kuku, dan beri minum air putih yang cukup agar tidak kekurangan cairan. Jika demam tidak turun atau anak tampak sangat lemas, segera hubungi orang tua dan bawa ke dokter.",
                ageLevelText: "Saat demam, kompres dahi dengan kain hangat suam-suam kuku (bukan es dingin) dan beri minum air putih yang cukup agar tubuh tidak kekurangan cairan."
            );

            // -------------------------------------------------------------------------
            // KASUS 3: KESELEO RINGAN (BUDI - PERGELANGAN KAKI)
            // Alur: Langkah 1 = Aksi "Istirahatkan" -> Langkah 2 = Kompres Dingin Berbalut Kain
            // -------------------------------------------------------------------------
            var stepsKeseleo = new List<TreatmentStep>
            {
                new TreatmentStep
                {
                    stepDescription = "Langkah 1: Lakukan aksi 'Istirahatkan' agar kaki Budi berhenti digerakkan",
                    requiredActionId = "aksi_istirahatkan",
                    requiredActionLabel = "Istirahatkan",
                    acceptedItems = new List<ItemData>()
                },
                new TreatmentStep
                {
                    stepDescription = "Langkah 2: Tempelkan Kompres Dingin Berbalut Kain pada pergelangan kaki Budi",
                    requiredActionId = "",
                    requiredActionLabel = "",
                    acceptedItems = new List<ItemData> { itemKompresDingin }
                }
            };

            var wrongKeseleo = new List<WrongActionFeedback>
            {
                new WrongActionFeedback
                {
                    wrongItem = itemKompresDingin,
                    medicalRiskExplanation = "Kompres Dingin Berbalut Kain memang tepat untuk mengurangi bengkak keseleo, tetapi ikuti urutan langkahnya dulu ya: Langkah 1 tekan tombol aksi 'Istirahatkan' agar kaki Budi tidak bergerak, baru Langkah 2 beri Kompres Dingin Berbalut Kain!"
                },
                new WrongActionFeedback
                {
                    wrongItem = itemKompresHangat,
                    medicalRiskExplanation = "Jangan memberi Kompres Hangat pada pergelangan kaki yang baru saja keseleo! Suhu hangat justru membuat bengkak di kaki Budi semakin membesar dan tambah nyeri."
                },
                new WrongActionFeedback
                {
                    wrongItem = itemPerbanElastis,
                    medicalRiskExplanation = "Perban elastis bagus untuk menyangga sendi, tapi lakukan Istirahatkan dan Kompres Dingin Berbalut Kain dulu ya!"
                },
                new WrongActionFeedback
                {
                    wrongItem = itemKasaSteril,
                    medicalRiskExplanation = "Kasa Steril dipakai untuk menutup luka gores terbuka yang berdarah, bukan untuk meredakan bengkak pada pergelangan kaki Budi yang terkilir."
                },
                new WrongActionFeedback
                {
                    wrongItem = itemPlester,
                    medicalRiskExplanation = "Plester Cepat hanya untuk menutup luka lecet kecil di kulit, tidak bisa mengobati sendi pergelangan kaki Budi yang bengkak karena terkilir."
                },
                new WrongActionFeedback
                {
                    wrongItem = itemAirMengalir,
                    medicalRiskExplanation = "Air Mengalir dipakai untuk mencuci luka gores yang kotor. Kaki Budi tidak terluka berdarah, melainkan terkilir di bagian sendi sehingga harus diistirahatkan lalu diberi Kompres Dingin Berbalut Kain."
                },
                new WrongActionFeedback
                {
                    wrongItem = itemAntiseptik,
                    medicalRiskExplanation = "Cairan Antiseptik dipakai untuk membersihkan kuman pada luka luar di kulit, tidak berguna untuk kaki keseleo karena kulit kaki Budi tidak robek."
                },
                new WrongActionFeedback
                {
                    wrongItem = itemDaunSirih,
                    medicalRiskExplanation = "Daun Sirih adalah tanaman pelengkap tradisional untuk kebersihan luka luar, bukan untuk mengempeskan bengkak di dalam sendi kaki Budi yang terkilir."
                },
                new WrongActionFeedback
                {
                    wrongItem = itemLidahBuaya,
                    medicalRiskExplanation = "Lidah buaya tidak untuk luka terbuka berdarah dan juga tidak bisa meredakan bengkak keseleo. Untuk kaki Budi yang terkilir, lakukan aksi 'Istirahatkan' lalu beri Kompres Dingin Berbalut Kain."
                },
                new WrongActionFeedback
                {
                    wrongItem = itemJahe,
                    medicalRiskExplanation = "Jangan memijat atau mengoleskan jahe yang panas pada kaki yang baru keseleo! Pijatan dan rasa panas pada cedera baru justru membuat bengkak kaki Budi makin parah."
                },
                new WrongActionFeedback
                {
                    wrongActionId = "aksi_istirahatkan",
                    medicalRiskExplanation = "Pergelangan kaki Budi sudah selesai diistirahatkan pada Langkah 1. Sekarang lanjutkan ke Langkah 2: tarik Kompres Dingin Berbalut Kain ke pergelangan kaki Budi!"
                },
                new WrongActionFeedback
                {
                    wrongActionId = "aksi_beri_minum_air",
                    medicalRiskExplanation = "Aksi 'Beri Minum Air' adalah langkah untuk merawat teman yang sedang demam. Untuk kaki Budi yang terkilir, pilih aksi 'Istirahatkan' pada Langkah 1 lalu beri Kompres Dingin Berbalut Kain pada Langkah 2."
                }
            };

            // TODO-VERIFIKASI: durasi kompres "15 sampai 20 menit" di completionNote dan angka nadi "88/84/78 bpm" di Case_KeseleoRingan belum ada di dokumen desain.
            CreateOrUpdateCase(
                fileName: "Case_KeseleoRingan",
                caseTitle: "Kasus 3: Keseleo Ringan di Pergelangan Kaki",
                patientName: "Budi",
                avatarResourcePath: "Icons/icon_avatar_budi",
                condition: PatientCondition.KeseleoRingan,
                patientDialogue: "<i>\"Aduh Dokter Cilik, pergelangan kakiku nyeri dan bengkak sehabis salah mendarat saat olahraga... tolong bantu aku ya!\"</i>",
                caseNarrative: "Saat bermain bola di lapangan sekolah, tumpuan kaki Budi miring sehingga pergelangan kakinya terkilir. Pergelangan kakinya tampak mulai membengkak dan nyeri bila digerakkan.",
                incidentStory: "Budi sedang berolahraga di lapangan sekolah bersama teman-temannya. Ketika melompat mengejar bola, Budi salah menumpu sehingga pergelangan kakinya terkilir dan mulai bengkak.",
                missionChecklist: "1. Langkah 1: Pilih aksi 'Istirahatkan' agar kaki Budi tidak digerakkan\n2. Langkah 2: Tempelkan Kompres Dingin Berbalut Kain pada kaki yang bengkak",
                initialVitalSigns: "<b>[KESELEO] Pergelangan Kaki Bengkak</b> | Nadi: 88 bpm | <i>Tugas: 1. Aksi Istirahatkan, 2. Kompres Dingin Berbalut Kain</i>",
                step1VitalSigns: "<b>[DIHENTIKAN GERAK] Kaki tenang & disangga</b> | Nadi: 84 bpm | <i>Langkah 2: Tarik Kompres Dingin Berbalut Kain ke kaki Budi</i>",
                completedVitalSigns: "<b>[BENGKAK MEREDA] Nyeri kaki berkurang</b> | Nadi: 78 bpm | <i>Pergelangan kaki Budi sudah diistirahatkan dan dikompres dingin!</i>",
                step1GuidePrompt: "Langkah 1: Tekan tombol aksi 'ISTIRAHATKAN' agar Budi menghentikan gerakan pada kakinya yang terkilir!",
                step2GuidePrompt: "Bagus! Kaki Budi sudah diistirahatkan. Langkah 2: Tarik KOMPRES DINGIN BERBALUT KAIN ke pergelangan kaki Budi!",
                completedGuidePrompt: "Hebat Dokter Cilik! Kaki Budi sudah diistirahatkan dan dikompres dingin berbalut kain sehingga bengkaknya mereda!",
                examinationTip: "[Pemeriksaan Pergelangan Kaki] Sendi kaki Budi terkilir dan bengkak! Langkah 1: Tekan aksi 'Istirahatkan', Langkah 2: Tempelkan Kompres Dingin Berbalut Kain.",
                steps: stepsKeseleo,
                wrongFeedbacks: wrongKeseleo,
                completionNote: "Di Dunia Nyata:\nSaat mengalami keseleo ringan, segera hentikan aktivitas dan istirahatkan kaki agar tidak menahan beban tubuh. Selanjutnya, tempelkan es yang sudah dibungkus kain handuk selama 15 sampai 20 menit untuk mengurangi bengkak. Jangan dipijat atau diberi balsem/kompres panas. Jika kaki tidak bisa digerakkan sama sekali atau dicurigai patah tulang, segera bawa ke dokter.",
                ageLevelText: "Jika pergelangan kaki terkilir saat berolahraga, langkah pertama adalah mengistirahatkan kaki dan tidak memijatnya, lalu langkah kedua menempelkan kompres dingin yang dibungkus kain."
            );

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            Debug.Log("[SeedDataGenerator] Sukses membuat/memperbarui 10 ItemData dan 3 PatientCaseData di Assets/Resources/GameData/!");
            if (showDialog)
            {
                EditorUtility.DisplayDialog(
                    "Generate Seed Data Berhasil!",
                    "10 ItemData dan 3 PatientCaseData telah berhasil dibuat di folder Assets/Resources/GameData/.",
                    "OK"
                );
            }
        }

        private static void EnsureDirectoriesExist()
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");

            if (!AssetDatabase.IsValidFolder("Assets/Resources/GameData"))
                AssetDatabase.CreateFolder("Assets/Resources", "GameData");

            if (!AssetDatabase.IsValidFolder(ITEMS_PATH))
                AssetDatabase.CreateFolder("Assets/Resources/GameData", "Items");

            if (!AssetDatabase.IsValidFolder(CASES_PATH))
                AssetDatabase.CreateFolder("Assets/Resources/GameData", "Cases");
        }

        private static ItemData CreateOrUpdateItem(
            string fileName,
            string id,
            string itemName,
            ItemCategory category,
            string shortTagline,
            string basicUsage,
            string limitationWarning,
            string realWorldUsage,
            string ageLevelText)
        {
            string fullPath = $"{ITEMS_PATH}/{fileName}.asset";
            ItemData asset = AssetDatabase.LoadAssetAtPath<ItemData>(fullPath);

            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<ItemData>();
                AssetDatabase.CreateAsset(asset, fullPath);
            }

            asset.SetData(
                id: id,
                itemName: itemName,
                category: category,
                shortTagline: shortTagline,
                basicUsage: basicUsage,
                limitationWarning: limitationWarning,
                realWorldUsage: realWorldUsage,
                ageLevelText: ageLevelText,
                sourceReference: "",
                verificationStatus: VerificationStatus.Belum
            );
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static PatientCaseData CreateOrUpdateCase(
            string fileName,
            string caseTitle,
            string patientName,
            string avatarResourcePath,
            PatientCondition condition,
            string patientDialogue,
            string caseNarrative,
            string incidentStory,
            string missionChecklist,
            string initialVitalSigns,
            string step1VitalSigns,
            string completedVitalSigns,
            string step1GuidePrompt,
            string step2GuidePrompt,
            string completedGuidePrompt,
            string examinationTip,
            List<TreatmentStep> steps,
            List<WrongActionFeedback> wrongFeedbacks,
            string completionNote,
            string ageLevelText)
        {
            string fullPath = $"{CASES_PATH}/{fileName}.asset";
            PatientCaseData asset = AssetDatabase.LoadAssetAtPath<PatientCaseData>(fullPath);

            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<PatientCaseData>();
                AssetDatabase.CreateAsset(asset, fullPath);
            }

            asset.SetCaseData(
                caseTitle: caseTitle,
                patientName: patientName,
                avatarResourcePath: avatarResourcePath,
                condition: condition,
                patientDialogue: patientDialogue,
                caseNarrative: caseNarrative,
                incidentStory: incidentStory,
                missionChecklist: missionChecklist,
                initialVitalSigns: initialVitalSigns,
                step1VitalSigns: step1VitalSigns,
                completedVitalSigns: completedVitalSigns,
                step1GuidePrompt: step1GuidePrompt,
                step2GuidePrompt: step2GuidePrompt,
                completedGuidePrompt: completedGuidePrompt,
                examinationTip: examinationTip,
                steps: steps,
                wrongFeedbacks: wrongFeedbacks,
                completionNote: completionNote,
                ageLevelText: ageLevelText,
                sourceReference: "",
                verificationStatus: VerificationStatus.Belum
            );
            EditorUtility.SetDirty(asset);
            return asset;
        }
    }
}
