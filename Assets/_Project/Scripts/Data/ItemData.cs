// [DITANDAI UNTUK DIHAPUS - TAHAP A1] Duplikat lama dari Assets/Scripts/Data/ItemData.cs (Namespace ARKlinik.Data tidak dipakai).
using UnityEngine;

namespace ARKlinik.Data
{
    [CreateAssetMenu(fileName = "NewItemData", menuName = "AR Klinik/Data/Item Data")]
    public class ItemData : ScriptableObject
    {
        [Header("Identitas Bahan")]
        [SerializeField] private string id;
        [SerializeField] private string itemName;
        [SerializeField] private ItemCategory category;
        [SerializeField] private Sprite icon;
        [Tooltip("Prefab model 3D untuk dimunculkan di dunia AR")]
        [SerializeField] private GameObject prefabModel;

        [Header("Edukasi & Pedoman Medis")]
        [TextArea(2, 4)]
        [SerializeField] private string description;

        [TextArea(2, 4)]
        [Tooltip("Rujukan pedoman nyata (PMI / Kemenkes) terkait fungsi bahan")]
        [SerializeField] private string realWorldUsage;

        [TextArea(2, 4)]
        [Tooltip("Peringatan kapan bahan ini TIDAK cukup dan harus dirujuk ke faskes")]
        [SerializeField] private string limitationWarning;

        // Properti publik (read-only) untuk menjamin enkapsulasi data
        public string Id => id;
        public string ItemName => itemName;
        public ItemCategory Category => category;
        public Sprite Icon => icon;
        public GameObject PrefabModel => prefabModel;
        public string Description => description;
        public string RealWorldUsage => realWorldUsage;
        public string LimitationWarning => limitationWarning;
    }
}