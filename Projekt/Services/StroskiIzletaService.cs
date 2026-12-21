using Projekt.Models;

namespace Projekt.Services
{
    // ČLAN 3 – Vid Horvat – Stroški izleta (1–7).
    // Zneski se interno računajo v centih, da se pri deljenju ne izgubi noben cent.
    // Napake: ArgumentException = 400, KeyNotFoundException = 404,
    // UnauthorizedAccessException = 403, InvalidOperationException = 409.
    public class StroskiIzletaService
    {
        public const decimal NajvecjiZnesek = 1_000_000m;

        private readonly IzletService _izleti;
        private readonly UporabnikService _uporabniki;
        private readonly List<StrosekIzleta> _stroski = new();
        private readonly List<Poravnava> _poravnave = new();
        private readonly Dictionary<int, decimal> _proracuni = new();
        private int _naslednjiStrosekId = 1;
        private int _naslednjaPoravnavaId = 1;

        public StroskiIzletaService(IzletService izleti, UporabnikService uporabniki)
        {
            _izleti = izleti;
            _uporabniki = uporabniki;
        }

        // ---------- 1 Vnos stroška + 3 med koga se deli ----------
        public StrosekIzleta Dodaj(int izletId, int uporabnikId, string? opis, decimal? znesek, int? placnikId, List<int>? deliMed)
        {
            var izlet = _izleti.PreveriClana(izletId, uporabnikId);
            var (cistOpis, cistZnesek, placnik, delitev) = Preveri(izlet, opis, znesek, placnikId ?? uporabnikId, deliMed);

            var strosek = new StrosekIzleta
            {
                Id = _naslednjiStrosekId++,
                IzletId = izletId,
                Opis = cistOpis,
                Znesek = cistZnesek,
                PlacnikId = placnik,
                DeliMed = delitev,
                VneselId = uporabnikId,
                Datum = DateTime.UtcNow
            };
            _stroski.Add(strosek);
            return strosek;
        }

        // ---------- 2 Urejanje in brisanje stroška ----------
        public StrosekIzleta Uredi(int izletId, int strosekId, int uporabnikId, string? opis, decimal? znesek, int? placnikId, List<int>? deliMed)
        {
            var izlet = _izleti.PreveriClana(izletId, uporabnikId);
            var strosek = Najdi(izletId, strosekId);
            PreveriPravico(izlet, strosek, uporabnikId);

            var (cistOpis, cistZnesek, placnik, delitev) = Preveri(izlet, opis, znesek, placnikId ?? strosek.PlacnikId, deliMed ?? strosek.DeliMed);
            strosek.Opis = cistOpis;
            strosek.Znesek = cistZnesek;
            strosek.PlacnikId = placnik;
            strosek.DeliMed = delitev;
            return strosek;
        }

        public void Izbrisi(int izletId, int strosekId, int uporabnikId)
        {
            var izlet = _izleti.PreveriClana(izletId, uporabnikId);
            var strosek = Najdi(izletId, strosekId);
            PreveriPravico(izlet, strosek, uporabnikId);
            _stroski.Remove(strosek);
        }

        public StrosekIzleta Strosek(int izletId, int strosekId, int uporabnikId)
        {
            _izleti.PreveriClana(izletId, uporabnikId);
            return Najdi(izletId, strosekId);
        }

        // ---------- 4 Seznam vseh stroškov izleta ----------
        public object Seznam(int izletId, int uporabnikId)
        {
            _izleti.PreveriClana(izletId, uporabnikId);
            var stroski = _stroski.Where(s => s.IzletId == izletId).OrderBy(s => s.Datum).ThenBy(s => s.Id).ToList();
            return new { stevilo = stroski.Count, skupaj = stroski.Sum(s => s.Znesek), stroski };
        }

        // ---------- 5 Končni obračun: kdo komu dolguje ----------
        public object Obracun(int izletId, int uporabnikId)
        {
            var izlet = _izleti.PreveriClana(izletId, uporabnikId);
            var (placal, delez, stanje) = IzracunajStanja(izlet);

            var clani = stanje.Keys.OrderBy(id => id).Select(id => new
            {
                uporabnikId = id,
                email = _uporabniki.NajdiPoId(id)?.Email,
                ime = _uporabniki.NajdiPoId(id)?.Ime,
                placal = VEvre(placal.GetValueOrDefault(id)),
                delez = VEvre(delez.GetValueOrDefault(id)),
                stanje = VEvre(stanje[id])
            }).ToList();

            var nakazila = Nakazila(stanje).Select(n => new { odId = n.Od, zaId = n.Za, znesek = VEvre(n.Centi) }).ToList();
            return new
            {
                skupaj = _stroski.Where(s => s.IzletId == izletId).Sum(s => s.Znesek),
                clani,
                nakazila,
                poravnano = nakazila.Count == 0
            };
        }

        // ---------- 6 Označi dolg kot poravnan ----------
        public Poravnava Poravnaj(int izletId, int uporabnikId, int odId, int zaId)
        {
            var izlet = _izleti.PreveriClana(izletId, uporabnikId);
            if (uporabnikId != odId && uporabnikId != zaId && !_izleti.JeOrganizator(izlet, uporabnikId))
            {
                throw new UnauthorizedAccessException("Dolg lahko označi kot poravnan dolžnik, upnik ali organizator.");
            }

            var (_, _, stanje) = IzracunajStanja(izlet);
            var nakazilo = Nakazila(stanje).FirstOrDefault(n => n.Od == odId && n.Za == zaId);
            if (nakazilo.Centi <= 0)
            {
                throw new KeyNotFoundException("Med tema uporabnikoma ni odprtega dolga.");
            }

            var poravnava = new Poravnava
            {
                Id = _naslednjaPoravnavaId++,
                IzletId = izletId,
                OdId = odId,
                ZaId = zaId,
                Znesek = VEvre(nakazilo.Centi),
                Datum = DateTime.UtcNow
            };
            _poravnave.Add(poravnava);
            return poravnava;
        }

        public List<Poravnava> Poravnave(int izletId, int uporabnikId)
        {
            _izleti.PreveriClana(izletId, uporabnikId);
            return _poravnave.Where(p => p.IzletId == izletId).OrderBy(p => p.Id).ToList();
        }

        // ---------- 7 Proračun izleta in opozorilo ob preseganju ----------
        public object NastaviProracun(int izletId, int uporabnikId, decimal? znesek)
        {
            _izleti.PreveriOrganizatorja(izletId, uporabnikId);
            if (!znesek.HasValue || znesek <= 0 || znesek > NajvecjiZnesek || decimal.Round(znesek.Value, 2) != znesek.Value)
            {
                throw new ArgumentException("Proračun mora biti pozitiven znesek z največ dvema decimalkama.", nameof(znesek));
            }
            _proracuni[izletId] = znesek.Value;
            return Proracun(izletId, uporabnikId);
        }

        public object Proracun(int izletId, int uporabnikId)
        {
            _izleti.PreveriClana(izletId, uporabnikId);
            decimal porabljeno = _stroski.Where(s => s.IzletId == izletId).Sum(s => s.Znesek);
            if (!_proracuni.TryGetValue(izletId, out decimal proracun))
            {
                return new { proracun = (decimal?)null, porabljeno, preostanek = (decimal?)null, odstotek = (decimal?)null, presezeno = false, opozorilo = (string?)null };
            }

            decimal odstotek = Math.Round(porabljeno / proracun * 100, 1);
            bool presezeno = porabljeno > proracun;
            string? opozorilo = presezeno
                ? $"Proračun je presežen za {porabljeno - proracun:0.00} €."
                : odstotek >= 90 ? $"Porabljenega je že {odstotek:0.#} % proračuna." : null;

            return new { proracun = (decimal?)proracun, porabljeno, preostanek = (decimal?)(proracun - porabljeno), odstotek = (decimal?)odstotek, presezeno, opozorilo };
        }

        // ---------- pomožne metode ----------
        private StrosekIzleta Najdi(int izletId, int strosekId) =>
            _stroski.FirstOrDefault(s => s.Id == strosekId && s.IzletId == izletId)
            ?? throw new KeyNotFoundException("Strošek ne obstaja.");

        private void PreveriPravico(Izlet izlet, StrosekIzleta strosek, int uporabnikId)
        {
            if (strosek.VneselId != uporabnikId && strosek.PlacnikId != uporabnikId && !_izleti.JeOrganizator(izlet, uporabnikId))
            {
                throw new UnauthorizedAccessException("Strošek lahko spremeni samo tisti, ki ga je vnesel ali plačal, ali organizator.");
            }
        }

        private static (string, decimal, int, List<int>) Preveri(Izlet izlet, string? opis, decimal? znesek, int placnikId, List<int>? deliMed)
        {
            if (string.IsNullOrWhiteSpace(opis))
            {
                throw new ArgumentException("Opis stroška je obvezen.", nameof(opis));
            }
            if (opis.Trim().Length > 200)
            {
                throw new ArgumentException("Opis je lahko dolg največ 200 znakov.", nameof(opis));
            }
            if (!znesek.HasValue || znesek <= 0)
            {
                throw new ArgumentException("Znesek mora biti večji od 0.", nameof(znesek));
            }
            if (znesek > NajvecjiZnesek || decimal.Round(znesek.Value, 2) != znesek.Value)
            {
                throw new ArgumentException("Znesek je prevelik ali ima več kot dve decimalki.", nameof(znesek));
            }
            if (!IzletService.JeClan(izlet, placnikId))
            {
                throw new ArgumentException("Plačnik mora biti član izleta.", nameof(placnikId));
            }

            List<int> delitev = deliMed == null
                ? izlet.Clani.Select(c => c.UporabnikId).ToList()
                : deliMed.Distinct().ToList();
            if (delitev.Count == 0)
            {
                throw new ArgumentException("Strošek se mora deliti vsaj med enega člana.", nameof(deliMed));
            }
            if (delitev.Any(id => !IzletService.JeClan(izlet, id)))
            {
                throw new ArgumentException("Strošek se lahko deli samo med člane izleta.", nameof(deliMed));
            }
            return (opis.Trim(), znesek.Value, placnikId, delitev.OrderBy(id => id).ToList());
        }

        private (Dictionary<int, long> placal, Dictionary<int, long> delez, Dictionary<int, long> stanje) IzracunajStanja(Izlet izlet)
        {
            var placal = new Dictionary<int, long>();
            var delez = new Dictionary<int, long>();
            var stanje = izlet.Clani.ToDictionary(c => c.UporabnikId, _ => 0L);

            foreach (var s in _stroski.Where(s => s.IzletId == izlet.Id))
            {
                long centi = (long)(s.Znesek * 100);
                long del = centi / s.DeliMed.Count;
                long ostanek = centi % s.DeliMed.Count;

                placal[s.PlacnikId] = placal.GetValueOrDefault(s.PlacnikId) + centi;
                stanje[s.PlacnikId] = stanje.GetValueOrDefault(s.PlacnikId) + centi;
                for (int i = 0; i < s.DeliMed.Count; i++)
                {
                    int id = s.DeliMed[i];
                    long moj = del + (i < ostanek ? 1 : 0);
                    delez[id] = delez.GetValueOrDefault(id) + moj;
                    stanje[id] = stanje.GetValueOrDefault(id) - moj;
                }
            }
            foreach (var p in _poravnave.Where(p => p.IzletId == izlet.Id))
            {
                long centi = (long)(p.Znesek * 100);
                stanje[p.OdId] = stanje.GetValueOrDefault(p.OdId) + centi;
                stanje[p.ZaId] = stanje.GetValueOrDefault(p.ZaId) - centi;
            }
            return (placal, delez, stanje);
        }

        // Pohlepni algoritem: največji dolžnik plača največjemu upniku, dokler ni vse poravnano.
        private static List<(int Od, int Za, long Centi)> Nakazila(Dictionary<int, long> stanje)
        {
            var dolzniki = stanje.Where(p => p.Value < 0).Select(p => (Id: p.Key, Centi: -p.Value)).OrderByDescending(x => x.Centi).ThenBy(x => x.Id).ToList();
            var upniki = stanje.Where(p => p.Value > 0).Select(p => (Id: p.Key, Centi: p.Value)).OrderByDescending(x => x.Centi).ThenBy(x => x.Id).ToList();
            var rezultat = new List<(int, int, long)>();

            int d = 0, u = 0;
            while (d < dolzniki.Count && u < upniki.Count)
            {
                long znesek = Math.Min(dolzniki[d].Centi, upniki[u].Centi);
                rezultat.Add((dolzniki[d].Id, upniki[u].Id, znesek));
                dolzniki[d] = (dolzniki[d].Id, dolzniki[d].Centi - znesek);
                upniki[u] = (upniki[u].Id, upniki[u].Centi - znesek);
                if (dolzniki[d].Centi == 0) d++;
                if (upniki[u].Centi == 0) u++;
            }
            return rezultat;
        }

        private static decimal VEvre(long centi) => centi / 100m;
    }
}
