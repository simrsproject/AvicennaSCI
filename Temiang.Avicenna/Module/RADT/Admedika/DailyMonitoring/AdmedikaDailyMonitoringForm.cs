using System.Collections.Generic;
using System.Linq;
using Temiang.Avicenna.Common.Admedika;

namespace Temiang.Avicenna.Module.RADT.Admedika
{
    public sealed class AdmedikaDailyMonitoringForm
    {
        public const string GroupAdministration = "Administrasi";
        public const string GroupClinical = "Klinis";
        public const string GroupGuarantee = "Jaminan & Rujukan";

        public string Code { get; private set; }
        public string Description { get; private set; }
        public string Group { get; private set; }
        public int CategoryCode { get; private set; }

        private AdmedikaDailyMonitoringForm(string code, string description, string group, int categoryCode)
        {
            Code = code;
            Description = description;
            Group = group;
            CategoryCode = categoryCode;
        }

        private static readonly string[] GroupOrder =
        {
            GroupAdministration,
            GroupClinical,
            GroupGuarantee
        };

        private static readonly AdmedikaDailyMonitoringForm[] Items =
        {
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM001A,
                "Instruksi", GroupAdministration, 15),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM002A,
                "Notes / Keterangan", GroupAdministration, 15),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM003A,
                "Nama Ruang Perawatan", GroupAdministration, 1),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM003B,
                "Kelas Perawatan", GroupAdministration, 1),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM003C,
                "Informasi Kamar Perawatan (Naik APS/penuh/toleransi SK)", GroupAdministration, 1),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM003D,
                "Harga Kamar Perawatan", GroupAdministration, 1),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM003E,
                "Harga Kamar Perawatan Terdekat dari Hak Kamar Ditempati", GroupAdministration, 1),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM004A,
                "AL, SPR, GL, CL, Persetujuan tindakan, DL", GroupAdministration, 2),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM005A,
                "Indemnity Form", GroupAdministration, 2),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM006A,
                "Perkiraan Biaya", GroupAdministration, 4),

            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM007A,
                "Dr. yang merawat / dokter DPJP", GroupClinical, 5),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM007B,
                "Dokter rawat bersama", GroupClinical, 5),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM007C,
                "Dokter Konsulen", GroupClinical, 5),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM008A,
                "Petugas RS (R. Perawatan), No Telp / HP Kontak", GroupClinical, 6),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM008B,
                "Petugas RS (Admin) No Telp / HP Kontak", GroupClinical, 6),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM008C,
                "Nama Penanggung Jawab Pasien", GroupClinical, 6),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM008D,
                "Alamat Penanggung Jawab Pasien", GroupClinical, 6),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM008E,
                "Nomor Telephone Penanggung Jawab Pasien", GroupClinical, 6),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM008F,
                "Hubungan Penanggung Jawab Pasien dengan Pasien", GroupClinical, 6),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM009A,
                "Diagnosa Riwayat Penyakit / Rawat Inap Terdahulu", GroupClinical, 7),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM010A,
                "Anamnesa Medis", GroupClinical, 8),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM011A,
                "Tanda Vital K/U", GroupClinical, 9),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM011B,
                "Tanda Vital Nadi", GroupClinical, 9),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM011C,
                "Tanda Vital Pernapasan", GroupClinical, 9),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM011D,
                "Tanda Vital Suhu Tubuh", GroupClinical, 9),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM011E,
                "Tanda Vital Cor / Pumo", GroupClinical, 9),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM011F,
                "Pemeriksaan Penunjang Radiologi", GroupClinical, 10),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM011G,
                "Pemeriksaan Fisik (Abdomen, Tumor/kelainan kulit: regio, ukuran ?)", GroupClinical, 9),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM011H,
                "Pemeriksaan Penunjang Laboratorium & Patologi Anatomi", GroupClinical, 10),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM011I,
                "Berat Badan *Wajib untuk Anak/Bayi", GroupClinical, 9),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM012A,
                "Diagnosa Primer", GroupClinical, 7),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM012B,
                "Diagnosa Sekunder", GroupClinical, 7),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM012C,
                "Diagnosa Ketiga", GroupClinical, 7),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM013A,
                "Therapy / Pengobatan", GroupClinical, 12),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM013B,
                "Rencana Treatment / Tindakan", GroupClinical, 12),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM013C,
                "Jenis / Nama Operasi", GroupClinical, 12),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM013D,
                "Laporan Operasi", GroupClinical, 12),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM013E,
                "Kode ICD9-CM Rencana Treatment / Tindakan", GroupClinical, 12),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM013F,
                "Kode ICD9-CM Jenis / Nama Operasi", GroupClinical, 12),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM014A,
                "Pemeriksaan Penunjang Medis", GroupClinical, 10),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM014B,
                "Indikasi Rawat Inap (Bila tidak kuat investigasi ke dr.)", GroupClinical, 11),

            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM015A,
                "Nomor Kartu BPJS", GroupGuarantee, 2),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM015B,
                "Nomor SEP Rawat Inap", GroupGuarantee, 11),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM015C,
                "Asal Rujukan Rawat Inap", GroupGuarantee, 11),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM015D,
                "Dokter yang merujuk", GroupGuarantee, 11),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM015E,
                "Alasan dirujuk", GroupGuarantee, 11),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM016A,
                "Jaminan Asuransi Lain", GroupGuarantee, 2),
            new AdmedikaDailyMonitoringForm(AdmedikaConstant.DailyMonitoringFormID.DCM017A,
                "Nama & Jumlah Alat Bantu (Kruk, Tongkat, Korset, dll)", GroupGuarantee, 12)
        };

        public static IReadOnlyList<AdmedikaDailyMonitoringForm> All
        {
            get { return Items; }
        }

        public static IReadOnlyList<string> Groups
        {
            get { return GroupOrder; }
        }

        public static AdmedikaDailyMonitoringForm Get(string code)
        {
            if (string.IsNullOrWhiteSpace(code)) return null;

            var normalized = code.Trim();
            return Items.FirstOrDefault(item =>
                string.Equals(item.Code, normalized, System.StringComparison.OrdinalIgnoreCase));
        }
    }
}
