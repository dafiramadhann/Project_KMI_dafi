using UnityEngine;

namespace ARKlinikNusantara.Data
{
    using ARKlinikNusantara.Core;

    /// <summary>
    /// ScriptableObject satu sumber kebenaran (Single Source of Truth) untuk menyimpan
    /// seluruh informasi bahan herbal maupun alat P3K.
    /// </summary>
    [CreateAssetMenu(fileName = "NewItemData", menuName = "Klinik Nusantara/Item Data", order = 1)]
    public class ItemData : ScriptableObject
    {
        [Header("Identitas Bahan")]
        [Tooltip("ID unik bahan (contoh: air_mengalir, perban_bersih)")]
        [SerializeField] private string id;

        [Tooltip("Nama tampilan bahan di UI")]
        [SerializeField] private string itemName;

        [Tooltip("Kategori bahan: Herbal Nusantara atau P3K Standar")]
        [SerializeField] private ItemCategory category;

        [Tooltip("Label ringkas 2-3 kata untuk kartu laci obat (Drawer)")]
        [SerializeField] private string shortTagline;

        [Header("Aset Visual")]
        [Tooltip("Ikon 2D untuk inventori dan ensiklopedia")]
        [SerializeField] private Sprite icon;

        [Tooltip("Prefab 3D untuk di-spawn di mode pencarian AR")]
        [SerializeField] private GameObject prefabModel;

        [Header("Konten Edukasi Medis (Bahasa Anak SD Kelas 4-6)")]
        [Tooltip("Kegunaan dasar bahan dalam pertolongan pertama")]
        [TextArea(2, 4)]
        [SerializeField] private string basicUsage;

        [Tooltip("Peringatan batasan medis: Kapan bahan ini TIDAK cukup dan harus ke dokter/Puskesmas")]
        [TextArea(2, 4)]
        [SerializeField] private string limitationWarning;

        [Tooltip("Penjelasan cara penggunaan nyata di rumah/sekolah (Di Dunia Nyata)")]
        [TextArea(3, 5)]
        [SerializeField] private string realWorldUsage;

        [Tooltip("Ringkasan kalimat intisari khusus bahasa anak SD kelas 4-6")]
        [TextArea(2, 4)]
        [SerializeField] private string ageLevelText;

        [Header("Verifikasi & Referensi Guru / Medis")]
        [Tooltip("Diisi sendiri oleh pengguna/guru setelah diverifikasi (kosongkan secara default)")]
        [SerializeField] private string sourceReference = "";

        [Tooltip("Status verifikasi konten oleh guru UKS / pembina PMI")]
        [SerializeField] private VerificationStatus verificationStatus = VerificationStatus.Belum;

        // Public Getters
        public string Id => id;
        public string ItemName => itemName;
        public ItemCategory Category => category;
        public string ShortTagline => !string.IsNullOrEmpty(shortTagline) ? shortTagline : (category == ItemCategory.Herbal ? "Bahan Tradisional" : "Alat P3K");
        public Sprite Icon => icon;
        public GameObject PrefabModel => prefabModel;
        public string BasicUsage => basicUsage;
        public string Description => basicUsage;
        public string LimitationWarning => limitationWarning;
        public string RealWorldUsage => realWorldUsage;
        public string AgeLevelText => ageLevelText;
        public string SourceReference => sourceReference;
        public VerificationStatus VerificationStatus => verificationStatus;

#if UNITY_EDITOR
        /// <summary>
        /// Helper khusus Editor untuk mengisi data awal (Seed Data) secara otomatis.
        /// </summary>
        public void SetData(
            string id,
            string itemName,
            ItemCategory category,
            string shortTagline,
            string basicUsage,
            string limitationWarning,
            string realWorldUsage,
            string ageLevelText,
            string sourceReference = "",
            VerificationStatus verificationStatus = VerificationStatus.Belum)
        {
            this.id = id;
            this.itemName = itemName;
            this.category = category;
            this.shortTagline = shortTagline;
            this.basicUsage = basicUsage;
            this.limitationWarning = limitationWarning;
            this.realWorldUsage = realWorldUsage;
            this.ageLevelText = ageLevelText;
            this.sourceReference = sourceReference ?? "";
            this.verificationStatus = verificationStatus;
        }
#endif
    }
}
