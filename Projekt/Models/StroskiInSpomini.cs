using System.Text.Json.Serialization;

namespace Projekt.Models
{
    // ČLAN 3 – Vid Horvat – Stroški, Pakiranje, Spomini

    // 1 Vnos stroška, 2 Urejanje/brisanje, 3 Med koga se deli
    public class StrosekIzleta
    {
        public int Id { get; set; }
        public int IzletId { get; set; }
        public string Opis { get; set; } = string.Empty;
        public decimal Znesek { get; set; }
        public int PlacnikId { get; set; }
        public List<int> DeliMed { get; set; } = new();
        public int VneselId { get; set; }
        public DateTime Datum { get; set; }
    }

    // 6 Označi dolg kot poravnan
    public class Poravnava
    {
        public int Id { get; set; }
        public int IzletId { get; set; }
        public int OdId { get; set; }
        public int ZaId { get; set; }
        public decimal Znesek { get; set; }
        public DateTime Datum { get; set; }
    }

    // 8 Seznam stvari za s sabo
    public class StvarZaSSabo
    {
        public int Id { get; set; }
        public int IzletId { get; set; }
        public string Ime { get; set; } = string.Empty;
        public int Kolicina { get; set; } = 1;
        public int? ZadolzenId { get; set; }
        public bool Spakirano { get; set; }
    }

    // 9 Nalaganje slik in galerija
    public class SlikaIzleta
    {
        public int Id { get; set; }
        public int IzletId { get; set; }
        public string ImeDatoteke { get; set; } = string.Empty;
        public string? Opis { get; set; }
        public string VrstaVsebine { get; set; } = string.Empty;
        public int VelikostBajtov { get; set; }
        public int NalozilId { get; set; }
        public DateTime Datum { get; set; }
        public string Url => $"/api/izleti/{IzletId}/slike/{Id}/vsebina";

        [JsonIgnore]
        public byte[] Vsebina { get; set; } = Array.Empty<byte>();
    }

    // 10 Ocena izleta
    public class OcenaIzleta
    {
        public int IzletId { get; set; }
        public int UporabnikId { get; set; }
        public int Ocena { get; set; }
        public string? Komentar { get; set; }
        public DateTime Datum { get; set; }
    }
}
