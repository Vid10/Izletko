namespace Projekt.Models
{
    // #3 Ustvari izlet, #10 Javni/zasebni izleti
    public class Izlet
    {
        public int Id { get; set; }
        public string Ime { get; set; } = string.Empty;
        public DateTime Datum { get; set; }
        public string Destinacija { get; set; } = string.Empty;
        public bool Javen { get; set; }
        public int OrganizatorId { get; set; }
        public List<ClanIzleta> Clani { get; set; } = new();
    }

    // #7 Vloge (organizator/clan)
    public static class Vloge
    {
        public const string Organizator = "organizator";
        public const string Clan = "clan";

        public static bool JeVeljavna(string? vloga) => vloga == Organizator || vloga == Clan;
    }

    public class ClanIzleta
    {
        public int UporabnikId { get; set; }
        public string Vloga { get; set; } = Vloge.Clan;
    }

    // #6 Povabi prijatelje, #8 Sprejmi/zavrni povabilo
    public static class StatusiPovabila
    {
        public const string Caka = "caka";
        public const string Sprejeto = "sprejeto";
        public const string Zavrnjeno = "zavrnjeno";
    }

    public class Povabilo
    {
        public int Id { get; set; }
        public int IzletId { get; set; }
        public string Email { get; set; } = string.Empty;
        public string Status { get; set; } = StatusiPovabila.Caka;
        public string Koda { get; set; } = string.Empty;
        public string Povezava => $"/povabilo/{Koda}";
    }
}
