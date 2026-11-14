// [DITANDAI UNTUK DIHAPUS - TAHAP A1] Duplikat lama dari Assets/Scripts/Data/Enums.cs (Namespace ARKlinik.Data tidak dipakai).
using System;
using UnityEngine;

namespace ARKlinik.Data
{
    public enum ItemCategory
    {
        Herbal,
        AlatP3K
    }

    public enum PatientCondition
    {
        LukaGores,
        DemamRingan,
        KeseleoRingan
    }

    [Serializable]
    public struct WrongActionFeedback
    {
        public ItemData wrongItem;
        
        [TextArea(2, 4)]
        [Tooltip("Penjelasan risiko medis jika memilih bahan yang salah")]
        public string feedbackMessage;
    }
}