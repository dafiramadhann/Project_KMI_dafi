namespace ARKlinikNusantara.Core
{
    /// <summary>
    /// Kategori bahan dalam AR Klinik Nusantara.
    /// Mendukung pemilahan antara obat herbal alami Nusantara dan peralatan P3K standar medis.
    /// </summary>
    public enum ItemCategory
    {
        Herbal,
        P3K
    }

    /// <summary>
    /// Kondisi atau keluhan pasien yang disimulasikan dalam skenario penanganan.
    /// Sesuai target edukasi pertolongan pertama dasar untuk siswa SD.
    /// </summary>
    public enum PatientCondition
    {
        LukaGores,
        DemamRingan,
        KeseleoRingan
    }

    public static class PatientConditionExtensions
    {
        /// <summary>
        /// Mengubah enum atau nama teknis kondisi kasus menjadi nama ramah baca untuk laporan guru.
        /// </summary>
        public static string ToDisplayName(this PatientCondition condition)
        {
            switch (condition)
            {
                case PatientCondition.LukaGores: return "Luka Gores";
                case PatientCondition.DemamRingan: return "Demam Ringan";
                case PatientCondition.KeseleoRingan: return "Keseleo Ringan";
                default: return condition.ToString();
            }
        }

        public static string ToReadableConditionName(string rawCondition)
        {
            if (string.IsNullOrWhiteSpace(rawCondition)) return "Kasus Umum";

            string trimmed = rawCondition.Trim();
            if (trimmed == nameof(PatientCondition.LukaGores) || trimmed == "Luka Gores") return "Luka Gores";
            if (trimmed == nameof(PatientCondition.DemamRingan) || trimmed == "Demam Ringan") return "Demam Ringan";
            if (trimmed == nameof(PatientCondition.KeseleoRingan) || trimmed == "Keseleo Ringan") return "Keseleo Ringan";

            // Sisipkan spasi sebelum huruf kapital pada nama PascalCase teknis yang mungkin tersimpan
            var sb = new System.Text.StringBuilder(trimmed.Length + 4);
            for (int i = 0; i < trimmed.Length; i++)
            {
                char c = trimmed[i];
                if (i > 0 && char.IsUpper(c) && char.IsLower(trimmed[i - 1]))
                {
                    sb.Append(' ');
                }
                sb.Append(c);
            }
            return sb.ToString();
        }
    }

    /// <summary>
    /// Status verifikasi konten medis oleh guru UKS / pembina PMI / tenaga kesehatan.
    /// </summary>
    public enum VerificationStatus
    {
        Belum,
        SudahDiverifikasi
    }
}
