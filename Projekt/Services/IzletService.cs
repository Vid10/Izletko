using Projekt.Models;

namespace Projekt.Services
{
    // Izleti, povabila in vloge (Tai Cigüt, #2–#10).
    // Napake: ArgumentException = 400, KeyNotFoundException = 404,
    // UnauthorizedAccessException = 403, InvalidOperationException = 409.
    public class IzletService
    {
        private readonly UporabnikService _uporabniki;
        private readonly List<Izlet> _izleti = new();
        private readonly List<Povabilo> _povabila = new();
        private int _naslednjiIzletId = 1;
        private int _naslednjePovabiloId = 1;

        public IzletService(UporabnikService uporabniki)
        {
            _uporabniki = uporabniki;
        }

        // ---------- #3 Ustvari izlet ----------
        public Izlet Ustvari(int organizatorId, string? ime, DateTime? datum, string? destinacija, bool javen)
        {
            if (_uporabniki.NajdiPoId(organizatorId) == null)
            {
                throw new KeyNotFoundException("Uporabnik ne obstaja.");
            }
            Preveri(ime, datum, destinacija);

            var izlet = new Izlet
            {
                Id = _naslednjiIzletId++,
                Ime = ime!.Trim(),
                Datum = datum!.Value.Date,
                Destinacija = destinacija!.Trim(),
                Javen = javen,
                OrganizatorId = organizatorId
            };
            izlet.Clani.Add(new ClanIzleta { UporabnikId = organizatorId, Vloga = Vloge.Organizator });
            _izleti.Add(izlet);
            return izlet;
        }

        public Izlet? Najdi(int id) => _izleti.FirstOrDefault(i => i.Id == id);

        // #10 Zasebni izlet vidijo samo člani, javnega vsi.
        public Izlet Poglej(int id, int uporabnikId)
        {
            var izlet = Najdi(id) ?? throw new KeyNotFoundException("Izlet ne obstaja.");
            if (!izlet.Javen && !JeClan(izlet, uporabnikId))
            {
                throw new UnauthorizedAccessException("Izlet je zaseben.");
            }
            return izlet;
        }

        // ---------- #4 Uredi / izbriši izlet ----------
        public Izlet Posodobi(int id, int uporabnikId, string? ime, DateTime? datum, string? destinacija, bool javen)
        {
            var izlet = Najdi(id) ?? throw new KeyNotFoundException("Izlet ne obstaja.");
            PreveriOrganizatorja(izlet, uporabnikId);
            Preveri(ime, datum, destinacija);

            izlet.Ime = ime!.Trim();
            izlet.Datum = datum!.Value.Date;
            izlet.Destinacija = destinacija!.Trim();
            izlet.Javen = javen;
            return izlet;
        }

        public void Izbrisi(int id, int uporabnikId)
        {
            var izlet = Najdi(id) ?? throw new KeyNotFoundException("Izlet ne obstaja.");
            PreveriOrganizatorja(izlet, uporabnikId);
            _izleti.Remove(izlet);
            _povabila.RemoveAll(p => p.IzletId == id);
        }

        // ---------- #5 Seznam izletov, #9 Iskanje in filtriranje ----------
        public List<Izlet> MojiIzleti(int uporabnikId, string? iskanje = null, DateTime? od = null, DateTime? @do = null)
        {
            return Filtriraj(_izleti.Where(i => JeClan(i, uporabnikId)), iskanje, od, @do);
        }

        // #10 Javni izleti
        public List<Izlet> JavniIzleti(string? iskanje = null, DateTime? od = null, DateTime? @do = null)
        {
            return Filtriraj(_izleti.Where(i => i.Javen), iskanje, od, @do);
        }

        private static List<Izlet> Filtriraj(IEnumerable<Izlet> izleti, string? iskanje, DateTime? od, DateTime? @do)
        {
            if (od.HasValue && @do.HasValue && od.Value.Date > @do.Value.Date)
            {
                throw new ArgumentException("Datum 'od' mora biti pred datumom 'do'.");
            }

            if (!string.IsNullOrWhiteSpace(iskanje))
            {
                string niz = iskanje.Trim();
                izleti = izleti.Where(i =>
                    i.Ime.Contains(niz, StringComparison.OrdinalIgnoreCase) ||
                    i.Destinacija.Contains(niz, StringComparison.OrdinalIgnoreCase));
            }
            if (od.HasValue)
            {
                izleti = izleti.Where(i => i.Datum >= od.Value.Date);
            }
            if (@do.HasValue)
            {
                izleti = izleti.Where(i => i.Datum <= @do.Value.Date);
            }
            return izleti.OrderBy(i => i.Datum).ToList();
        }

        // ---------- #6 Povabi prijatelje ----------
        public Povabilo Povabi(int izletId, int uporabnikId, string? email)
        {
            var izlet = Najdi(izletId) ?? throw new KeyNotFoundException("Izlet ne obstaja.");
            PreveriOrganizatorja(izlet, uporabnikId);

            if (string.IsNullOrWhiteSpace(email) || !email.Contains('@') || email.Trim().Contains(' '))
            {
                throw new ArgumentException("Vnesi veljaven e-naslov.", nameof(email));
            }
            string normaliziran = email.Trim().ToLowerInvariant();

            var obstojec = _uporabniki.NajdiPoEmailu(normaliziran);
            if (obstojec != null && JeClan(izlet, obstojec.Id))
            {
                throw new InvalidOperationException("Uporabnik je že član izleta.");
            }
            if (_povabila.Any(p => p.IzletId == izletId && p.Email == normaliziran && p.Status == StatusiPovabila.Caka))
            {
                throw new InvalidOperationException("Povabilo za ta e-naslov že čaka na odgovor.");
            }

            var povabilo = new Povabilo
            {
                Id = _naslednjePovabiloId++,
                IzletId = izletId,
                Email = normaliziran,
                Koda = Guid.NewGuid().ToString("N")
            };
            _povabila.Add(povabilo);
            return povabilo;
        }

        // Povabila, ki čakajo na odgovor prijavljenega uporabnika.
        public List<Povabilo> MojaPovabila(int uporabnikId)
        {
            var uporabnik = _uporabniki.NajdiPoId(uporabnikId) ?? throw new KeyNotFoundException("Uporabnik ne obstaja.");
            return _povabila.Where(p => p.Email == uporabnik.Email && p.Status == StatusiPovabila.Caka).ToList();
        }

        // ---------- #8 Sprejmi / zavrni povabilo ----------
        public Povabilo Odgovori(int povabiloId, int uporabnikId, bool sprejmi)
        {
            var povabilo = _povabila.FirstOrDefault(p => p.Id == povabiloId)
                ?? throw new KeyNotFoundException("Povabilo ne obstaja.");
            var uporabnik = _uporabniki.NajdiPoId(uporabnikId)
                ?? throw new KeyNotFoundException("Uporabnik ne obstaja.");

            if (povabilo.Email != uporabnik.Email)
            {
                throw new UnauthorizedAccessException("To povabilo ni namenjeno tebi.");
            }
            if (povabilo.Status != StatusiPovabila.Caka)
            {
                throw new InvalidOperationException("Na povabilo je že bilo odgovorjeno.");
            }

            povabilo.Status = sprejmi ? StatusiPovabila.Sprejeto : StatusiPovabila.Zavrnjeno;
            if (sprejmi)
            {
                var izlet = Najdi(povabilo.IzletId) ?? throw new KeyNotFoundException("Izlet ne obstaja več.");
                if (!JeClan(izlet, uporabnikId))
                {
                    izlet.Clani.Add(new ClanIzleta { UporabnikId = uporabnikId, Vloga = Vloge.Clan });
                }
            }
            return povabilo;
        }

        // ---------- #7 Vloge (organizator/član) ----------
        public List<ClanIzleta> Clani(int izletId, int uporabnikId)
        {
            return Poglej(izletId, uporabnikId).Clani;
        }

        public ClanIzleta SpremeniVlogo(int izletId, int uporabnikId, int clanId, string? vloga)
        {
            var izlet = Najdi(izletId) ?? throw new KeyNotFoundException("Izlet ne obstaja.");
            PreveriOrganizatorja(izlet, uporabnikId);

            if (!Vloge.JeVeljavna(vloga))
            {
                throw new ArgumentException("Vloga mora biti 'organizator' ali 'clan'.", nameof(vloga));
            }
            var clan = izlet.Clani.FirstOrDefault(c => c.UporabnikId == clanId)
                ?? throw new KeyNotFoundException("Uporabnik ni član izleta.");

            bool zadnjiOrganizator = clan.Vloga == Vloge.Organizator
                && vloga == Vloge.Clan
                && izlet.Clani.Count(c => c.Vloga == Vloge.Organizator) == 1;
            if (zadnjiOrganizator)
            {
                throw new InvalidOperationException("Izlet mora imeti vsaj enega organizatorja.");
            }

            clan.Vloga = vloga!;
            return clan;
        }

        // ---------- preverjanja za ostale dele aplikacije (plan, stroški, spomini) ----------

        // Vrne izlet, če je uporabnik njegov član. Sicer 404 (ni izleta) ali 403 (ni član).
        public Izlet PreveriClana(int izletId, int uporabnikId)
        {
            var izlet = Najdi(izletId) ?? throw new KeyNotFoundException("Izlet ne obstaja.");
            if (!JeClan(izlet, uporabnikId))
            {
                throw new UnauthorizedAccessException("Samo člani izleta lahko to naredijo.");
            }
            return izlet;
        }

        // Vrne izlet, če je uporabnik njegov organizator.
        public Izlet PreveriOrganizatorja(int izletId, int uporabnikId)
        {
            var izlet = Najdi(izletId) ?? throw new KeyNotFoundException("Izlet ne obstaja.");
            PreveriOrganizatorja(izlet, uporabnikId);
            return izlet;
        }

        public bool JeOrganizator(Izlet izlet, int uporabnikId) =>
            izlet.Clani.Any(c => c.UporabnikId == uporabnikId && c.Vloga == Vloge.Organizator);

        // ---------- pomožne metode ----------
        public static bool JeClan(Izlet izlet, int uporabnikId) =>
            izlet.Clani.Any(c => c.UporabnikId == uporabnikId);

        private static void PreveriOrganizatorja(Izlet izlet, int uporabnikId)
        {
            if (!izlet.Clani.Any(c => c.UporabnikId == uporabnikId && c.Vloga == Vloge.Organizator))
            {
                throw new UnauthorizedAccessException("To lahko naredi samo organizator izleta.");
            }
        }

        private static void Preveri(string? ime, DateTime? datum, string? destinacija)
        {
            if (string.IsNullOrWhiteSpace(ime))
            {
                throw new ArgumentException("Ime izleta je obvezno.", nameof(ime));
            }
            if (string.IsNullOrWhiteSpace(destinacija))
            {
                throw new ArgumentException("Destinacija je obvezna.", nameof(destinacija));
            }
            if (!datum.HasValue)
            {
                throw new ArgumentException("Datum je obvezen.", nameof(datum));
            }
            if (datum.Value.Date < DateTime.UtcNow.Date)
            {
                throw new ArgumentException("Datum izleta ne sme biti v preteklosti.", nameof(datum));
            }
        }
    }
}
