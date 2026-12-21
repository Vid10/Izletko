using Projekt.Models;

namespace Projekt.Services
{
    // ČLAN 2 – Jan Senekovič – Plan in lokacije.
    // Napake: ArgumentException = 400, KeyNotFoundException = 404,
    // UnauthorizedAccessException = 403, InvalidOperationException = 409.
    public class PlanService
    {
        public const int NajvecDni = 30;
        public const int NajdaljsiOpis = 500;

        private readonly IzletService _izleti;
        private readonly List<KrajIzleta> _kraji = new();
        private readonly List<PriljubljenKraj> _priljubljeni = new();
        private int _naslednjiKrajId = 1;
        private int _naslednjiPriljubljenId = 1;

        // 5 Predlogi: majhen vgrajen katalog znanih krajev po destinacijah.
        private static readonly Dictionary<string, PredlogKraja[]> Katalog = new()
        {
            ["bohinj"] = new[]
            {
                new PredlogKraja { Ime = "Slap Savica", Kategorija = "narava", Latitude = 46.2924, Longitude = 13.7964 },
                new PredlogKraja { Ime = "Vogel", Kategorija = "pohodništvo", Latitude = 46.2647, Longitude = 13.8378 },
                new PredlogKraja { Ime = "Cerkev sv. Janeza Krstnika", Kategorija = "kultura", Latitude = 46.2786, Longitude = 13.8869 },
                new PredlogKraja { Ime = "Ribčev Laz", Kategorija = "kopanje", Latitude = 46.2775, Longitude = 13.8889 }
            },
            ["bled"] = new[]
            {
                new PredlogKraja { Ime = "Blejski grad", Kategorija = "kultura", Latitude = 46.3698, Longitude = 14.1003 },
                new PredlogKraja { Ime = "Blejski otok", Kategorija = "znamenitost", Latitude = 46.3625, Longitude = 14.0903 },
                new PredlogKraja { Ime = "Soteska Vintgar", Kategorija = "narava", Latitude = 46.3936, Longitude = 14.0853 }
            },
            ["triglav"] = new[]
            {
                new PredlogKraja { Ime = "Aljažev stolp", Kategorija = "pohodništvo", Latitude = 46.3783, Longitude = 13.8369 },
                new PredlogKraja { Ime = "Triglavski dom na Kredarici", Kategorija = "koča", Latitude = 46.3794, Longitude = 13.8492 },
                new PredlogKraja { Ime = "Dolina Triglavskih jezer", Kategorija = "narava", Latitude = 46.3500, Longitude = 13.7500 }
            },
            ["ljubljana"] = new[]
            {
                new PredlogKraja { Ime = "Ljubljanski grad", Kategorija = "kultura", Latitude = 46.0489, Longitude = 14.5086 },
                new PredlogKraja { Ime = "Tromostovje", Kategorija = "znamenitost", Latitude = 46.0511, Longitude = 14.5061 },
                new PredlogKraja { Ime = "Park Tivoli", Kategorija = "narava", Latitude = 46.0547, Longitude = 14.4958 }
            },
            ["piran"] = new[]
            {
                new PredlogKraja { Ime = "Tartinijev trg", Kategorija = "znamenitost", Latitude = 45.5283, Longitude = 13.5683 },
                new PredlogKraja { Ime = "Piransko obzidje", Kategorija = "kultura", Latitude = 45.5269, Longitude = 13.5728 },
                new PredlogKraja { Ime = "Rt Madona", Kategorija = "narava", Latitude = 45.5292, Longitude = 13.5639 }
            }
        };

        public PlanService(IzletService izleti)
        {
            _izleti = izleti;
        }

        // ---------- 1 Dodaj kraj na izlet ----------
        public KrajIzleta DodajKraj(int izletId, int uporabnikId, string? ime, string? opis, string? kategorija, double? latitude, double? longitude)
        {
            _izleti.PreveriClana(izletId, uporabnikId);
            PreveriKraj(ime, opis, latitude, longitude);

            string cisto = ime!.Trim();
            if (_kraji.Any(k => k.IzletId == izletId && k.Ime.Equals(cisto, StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException("Kraj s tem imenom je že na izletu.");
            }

            var kraj = new KrajIzleta
            {
                Id = _naslednjiKrajId++,
                IzletId = izletId,
                Ime = cisto,
                Opis = string.IsNullOrWhiteSpace(opis) ? null : opis.Trim(),
                Kategorija = string.IsNullOrWhiteSpace(kategorija) ? null : kategorija.Trim().ToLowerInvariant(),
                Latitude = latitude!.Value,
                Longitude = longitude!.Value,
                DodalId = uporabnikId
            };
            _kraji.Add(kraj);
            return kraj;
        }

        // Seznam krajev izleta. razvrsti = "glasovi" razvrsti po številu glasov (6).
        public List<KrajIzleta> Kraji(int izletId, int uporabnikId, string? razvrsti = null)
        {
            _izleti.Poglej(izletId, uporabnikId);
            var kraji = _kraji.Where(k => k.IzletId == izletId);

            if (string.IsNullOrWhiteSpace(razvrsti))
            {
                return kraji.OrderBy(k => k.Id).ToList();
            }
            return razvrsti.Trim().ToLowerInvariant() switch
            {
                "glasovi" => kraji.OrderByDescending(k => k.SteviloGlasov).ThenBy(k => k.Id).ToList(),
                "cas" => kraji.OrderBy(k => k.Dan ?? int.MaxValue).ThenBy(k => k.CasObiska ?? DateTime.MaxValue).ThenBy(k => k.Id).ToList(),
                "ime" => kraji.OrderBy(k => k.Ime).ToList(),
                _ => throw new ArgumentException("Razvrščanje je lahko 'glasovi', 'cas' ali 'ime'.")
            };
        }

        public KrajIzleta Kraj(int izletId, int krajId, int uporabnikId)
        {
            _izleti.Poglej(izletId, uporabnikId);
            return NajdiKraj(izletId, krajId);
        }

        public void IzbrisiKraj(int izletId, int krajId, int uporabnikId)
        {
            var izlet = _izleti.PreveriClana(izletId, uporabnikId);
            var kraj = NajdiKraj(izletId, krajId);
            if (kraj.DodalId != uporabnikId && !_izleti.JeOrganizator(izlet, uporabnikId))
            {
                throw new UnauthorizedAccessException("Kraj lahko izbriše samo tisti, ki ga je dodal, ali organizator.");
            }
            _kraji.Remove(kraj);
        }

        // ---------- 2 Opis in čas obiska ----------
        public KrajIzleta UrediOpisInCas(int izletId, int krajId, int uporabnikId, string? opis, DateTime? casObiska)
        {
            var izlet = _izleti.PreveriClana(izletId, uporabnikId);
            var kraj = NajdiKraj(izletId, krajId);

            if (opis != null && opis.Trim().Length > NajdaljsiOpis)
            {
                throw new ArgumentException($"Opis je lahko dolg največ {NajdaljsiOpis} znakov.", nameof(opis));
            }
            if (casObiska.HasValue
                && (casObiska.Value.Date < izlet.Datum.Date || casObiska.Value.Date > izlet.Datum.Date.AddDays(NajvecDni - 1)))
            {
                throw new ArgumentException($"Čas obiska mora biti med začetkom izleta in {NajvecDni}. dnem izleta.", nameof(casObiska));
            }

            kraj.Opis = string.IsNullOrWhiteSpace(opis) ? null : opis.Trim();
            kraj.CasObiska = casObiska;
            if (casObiska.HasValue)
            {
                // Dan se nastavi samodejno iz datuma obiska.
                kraj.Dan = (casObiska.Value.Date - izlet.Datum.Date).Days + 1;
            }
            return kraj;
        }

        // ---------- 3 Razvrščanje krajev po dnevih ----------
        public KrajIzleta NastaviDan(int izletId, int krajId, int uporabnikId, int? dan)
        {
            var izlet = _izleti.PreveriClana(izletId, uporabnikId);
            var kraj = NajdiKraj(izletId, krajId);

            if (dan.HasValue && (dan.Value < 1 || dan.Value > NajvecDni))
            {
                throw new ArgumentException($"Dan mora biti med 1 in {NajvecDni}.", nameof(dan));
            }
            kraj.Dan = dan;
            if (dan.HasValue && kraj.CasObiska.HasValue && (kraj.CasObiska.Value.Date - izlet.Datum.Date).Days + 1 != dan.Value)
            {
                // Če se dan spremeni, ohranimo uro obiska, datum pa prestavimo na izbrani dan.
                kraj.CasObiska = izlet.Datum.Date.AddDays(dan.Value - 1).Add(kraj.CasObiska.Value.TimeOfDay);
            }
            return kraj;
        }

        public object Program(int izletId, int uporabnikId)
        {
            var izlet = _izleti.Poglej(izletId, uporabnikId);
            var kraji = _kraji.Where(k => k.IzletId == izletId).ToList();

            var dnevi = kraji.Where(k => k.Dan.HasValue)
                .GroupBy(k => k.Dan!.Value)
                .OrderBy(g => g.Key)
                .Select(g =>
                {
                    var urejeni = g.OrderBy(k => k.CasObiska ?? DateTime.MaxValue).ThenBy(k => k.Id).ToList();
                    return new
                    {
                        dan = g.Key,
                        datum = izlet.Datum.Date.AddDays(g.Key - 1),
                        kraji = urejeni,
                        razdaljaKm = Math.Round(DolzinaPoti(urejeni), 2)
                    };
                })
                .ToList();

            return new
            {
                izletId = izlet.Id,
                ime = izlet.Ime,
                destinacija = izlet.Destinacija,
                datum = izlet.Datum,
                dnevi,
                nerazporejeni = kraji.Where(k => !k.Dan.HasValue).OrderBy(k => k.Id).ToList()
            };
        }

        // ---------- 4 Prikaz krajev na zemljevidu (GeoJSON) ----------
        public object Zemljevid(int izletId, int uporabnikId)
        {
            _izleti.Poglej(izletId, uporabnikId);
            var kraji = _kraji.Where(k => k.IzletId == izletId).OrderBy(k => k.Dan ?? int.MaxValue).ThenBy(k => k.Id).ToList();

            var tocke = kraji.Select(k => new
            {
                type = "Feature",
                geometry = new { type = "Point", coordinates = new[] { k.Longitude, k.Latitude } },
                properties = new { id = k.Id, ime = k.Ime, kategorija = k.Kategorija, dan = k.Dan, steviloGlasov = k.SteviloGlasov }
            }).ToList();

            double[]? bbox = kraji.Count == 0
                ? null
                : new[] { kraji.Min(k => k.Longitude), kraji.Min(k => k.Latitude), kraji.Max(k => k.Longitude), kraji.Max(k => k.Latitude) };

            return new { type = "FeatureCollection", bbox, features = tocke };
        }

        // ---------- 5 Predlogi krajev za destinacijo ----------
        public List<PredlogKraja> Predlogi(int izletId, int uporabnikId)
        {
            var izlet = _izleti.Poglej(izletId, uporabnikId);
            string destinacija = izlet.Destinacija.ToLowerInvariant();
            var zeDodani = _kraji.Where(k => k.IzletId == izletId).Select(k => k.Ime.ToLowerInvariant()).ToHashSet();

            return Katalog
                .Where(par => destinacija.Contains(par.Key))
                .SelectMany(par => par.Value)
                .Where(p => !zeDodani.Contains(p.Ime.ToLowerInvariant()))
                .ToList();
        }

        // ---------- 6 Glasovanje za kraje ----------
        public KrajIzleta Glasuj(int izletId, int krajId, int uporabnikId)
        {
            _izleti.PreveriClana(izletId, uporabnikId);
            var kraj = NajdiKraj(izletId, krajId);
            if (kraj.Glasovi.Contains(uporabnikId))
            {
                throw new InvalidOperationException("Za ta kraj si že glasoval.");
            }
            kraj.Glasovi.Add(uporabnikId);
            return kraj;
        }

        public KrajIzleta PrekliciGlas(int izletId, int krajId, int uporabnikId)
        {
            _izleti.PreveriClana(izletId, uporabnikId);
            var kraj = NajdiKraj(izletId, krajId);
            if (!kraj.Glasovi.Remove(uporabnikId))
            {
                throw new KeyNotFoundException("Za ta kraj nisi glasoval.");
            }
            return kraj;
        }

        // ---------- 7 Priljubljeni kraji ----------
        public PriljubljenKraj DodajMedPriljubljene(int uporabnikId, int izletId, int krajId)
        {
            var kraj = Kraj(izletId, krajId, uporabnikId);
            bool zeObstaja = _priljubljeni.Any(p => p.UporabnikId == uporabnikId
                && p.Ime.Equals(kraj.Ime, StringComparison.OrdinalIgnoreCase)
                && Math.Abs(p.Latitude - kraj.Latitude) < 0.0001
                && Math.Abs(p.Longitude - kraj.Longitude) < 0.0001);
            if (zeObstaja)
            {
                throw new InvalidOperationException("Kraj je že med priljubljenimi.");
            }

            var priljubljen = new PriljubljenKraj
            {
                Id = _naslednjiPriljubljenId++,
                UporabnikId = uporabnikId,
                Ime = kraj.Ime,
                Opis = kraj.Opis,
                Kategorija = kraj.Kategorija,
                Latitude = kraj.Latitude,
                Longitude = kraj.Longitude
            };
            _priljubljeni.Add(priljubljen);
            return priljubljen;
        }

        public List<PriljubljenKraj> Priljubljeni(int uporabnikId) =>
            _priljubljeni.Where(p => p.UporabnikId == uporabnikId).OrderBy(p => p.Ime).ToList();

        public void OdstraniPriljubljenega(int uporabnikId, int priljubljenId)
        {
            var p = _priljubljeni.FirstOrDefault(x => x.Id == priljubljenId && x.UporabnikId == uporabnikId)
                ?? throw new KeyNotFoundException("Priljubljenega kraja ni.");
            _priljubljeni.Remove(p);
        }

        public KrajIzleta DodajIzPriljubljenih(int izletId, int uporabnikId, int priljubljenId)
        {
            var p = _priljubljeni.FirstOrDefault(x => x.Id == priljubljenId && x.UporabnikId == uporabnikId)
                ?? throw new KeyNotFoundException("Priljubljenega kraja ni.");
            return DodajKraj(izletId, uporabnikId, p.Ime, p.Opis, p.Kategorija, p.Latitude, p.Longitude);
        }

        // ---------- 8 Razdalja med kraji ----------
        public double Razdalja(int izletId, int uporabnikId, int odId, int doId)
        {
            _izleti.Poglej(izletId, uporabnikId);
            var a = NajdiKraj(izletId, odId);
            var b = NajdiKraj(izletId, doId);
            return DistanceCalculator.HaversineKm(a.Latitude, a.Longitude, b.Latitude, b.Longitude);
        }

        private static double DolzinaPoti(List<KrajIzleta> kraji)
        {
            double skupaj = 0;
            for (int i = 1; i < kraji.Count; i++)
            {
                skupaj += DistanceCalculator.HaversineKm(kraji[i - 1].Latitude, kraji[i - 1].Longitude, kraji[i].Latitude, kraji[i].Longitude);
            }
            return skupaj;
        }

        // ---------- 9 Vremenska napoved ----------
        public VremenskaNapoved Vreme(int izletId, int krajId, int uporabnikId)
        {
            var izlet = _izleti.Poglej(izletId, uporabnikId);
            var kraj = NajdiKraj(izletId, krajId);
            DateTime datum = kraj.CasObiska?.Date ?? izlet.Datum.Date.AddDays((kraj.Dan ?? 1) - 1);
            return VremeService.Napoved(kraj, datum);
        }

        // ---------- 10 Izvoz programa v PDF ----------
        public (byte[] Vsebina, string ImeDatoteke) ProgramPdf(int izletId, int uporabnikId)
        {
            var izlet = _izleti.Poglej(izletId, uporabnikId);
            var kraji = _kraji.Where(k => k.IzletId == izletId).ToList();

            var vrstice = new List<string>
            {
                $"Destinacija: {izlet.Destinacija}",
                $"Zacetek: {izlet.Datum:dd. MM. yyyy}",
                $"Stevilo krajev: {kraji.Count}",
                ""
            };
            foreach (var skupina in kraji.Where(k => k.Dan.HasValue).GroupBy(k => k.Dan!.Value).OrderBy(g => g.Key))
            {
                vrstice.Add($"{skupina.Key}. dan ({izlet.Datum.AddDays(skupina.Key - 1):dd. MM. yyyy})");
                foreach (var k in skupina.OrderBy(k => k.CasObiska ?? DateTime.MaxValue).ThenBy(k => k.Id))
                {
                    string ura = k.CasObiska.HasValue ? k.CasObiska.Value.ToString("HH:mm") + "  " : "";
                    vrstice.Add($"   {ura}{k.Ime}" + (k.Opis != null ? $" - {k.Opis}" : ""));
                }
                vrstice.Add("");
            }
            var nerazporejeni = kraji.Where(k => !k.Dan.HasValue).ToList();
            if (nerazporejeni.Count > 0)
            {
                vrstice.Add("Se nerazporejeni kraji:");
                vrstice.AddRange(nerazporejeni.Select(k => $"   {k.Ime}"));
            }

            byte[] pdf = PdfIzvoz.Ustvari($"Program izleta: {izlet.Ime}", vrstice);
            return (pdf, $"program-izleta-{izlet.Id}.pdf");
        }

        // ---------- pomožne metode ----------
        private KrajIzleta NajdiKraj(int izletId, int krajId) =>
            _kraji.FirstOrDefault(k => k.Id == krajId && k.IzletId == izletId)
            ?? throw new KeyNotFoundException("Kraj na tem izletu ne obstaja.");

        private static void PreveriKraj(string? ime, string? opis, double? latitude, double? longitude)
        {
            if (string.IsNullOrWhiteSpace(ime))
            {
                throw new ArgumentException("Ime kraja je obvezno.", nameof(ime));
            }
            if (opis != null && opis.Trim().Length > NajdaljsiOpis)
            {
                throw new ArgumentException($"Opis je lahko dolg največ {NajdaljsiOpis} znakov.", nameof(opis));
            }
            if (!latitude.HasValue || latitude < -90 || latitude > 90)
            {
                throw new ArgumentException("Zemljepisna širina mora biti med -90 in 90.", nameof(latitude));
            }
            if (!longitude.HasValue || longitude < -180 || longitude > 180)
            {
                throw new ArgumentException("Zemljepisna dolžina mora biti med -180 in 180.", nameof(longitude));
            }
        }
    }
}
