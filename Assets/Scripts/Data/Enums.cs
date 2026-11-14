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

    /// <summary>
    /// Status verifikasi konten medis oleh guru UKS / pembina PMI / tenaga kesehatan.
    /// </summary>
    public enum VerificationStatus
    {
        Belum,
        SudahDiverifikasi
    }
}
