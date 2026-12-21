namespace Projekt.Models
{
    // ČLAN 2 – Jan Senekovič – Plan in lokacije

    // 1 Dodaj kraj na izlet, 2 Opis in čas obiska, 3 Razvrščanje po dnevih, 6 Glasovanje
    public class KrajIzleta
    {
        public int Id { get; set; }
        public int IzletId { get; set; }
        public string Ime { get; set; } = string.Empty;
        public string? Opis { get; set; }
        public string? Kategorija { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
        public DateTime? CasObiska { get; set; }
        public int? Dan { get; set; }
        public int DodalId { get; set; }
        public List<int> Glasovi { get; set; } = new();
        public int SteviloGlasov => Glasovi.Count;
    }

    // 7 Priljubljeni kraji (shranjeni pri uporabniku, ne pri izletu)
    public class PriljubljenKraj
    {
        public int Id { get; set; }
        public int UporabnikId { get; set; }
        public string Ime { get; set; } = string.Empty;
        public string? Opis { get; set; }
        public string? Kategorija { get; set; }
        public double Latitude { get; set; }
        public double Longitude { get; set; }
    }

    // 5 Predlogi krajev za destinacijo
    public class PredlogKraja
    {
        public string Ime { get; set; } = string.Empty;
        public string Kategorija { get; set; } = string.Empty;
        public double Latitude { get; set; }
        public double Longitude { get; set; }
    }

    // 9 Vremenska napoved
    public class VremenskaNapoved
    {
        public int KrajId { get; set; }
        public string Kraj { get; set; } = string.Empty;
        public DateTime Datum { get; set; }
        public int TemperaturaMin { get; set; }
        public int TemperaturaMax { get; set; }
        public int VerjetnostPadavin { get; set; }
        public string Opis { get; set; } = string.Empty;
        public string Vir { get; set; } = "simulacija";
    }
}
