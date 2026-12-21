using Projekt.Models;

namespace Projekt.Services
{
    // ČLAN 3 – Vid Horvat – Pakiranje (8) in Spomini (9 galerija, 10 ocena).
    // Napake: ArgumentException = 400, KeyNotFoundException = 404,
    // UnauthorizedAccessException = 403, InvalidOperationException = 409.
    public class SpominiService
    {
        public const int NajvecjaSlikaBajtov = 5 * 1024 * 1024;

        private readonly IzletService _izleti;
        private readonly List<StvarZaSSabo> _stvari = new();
        private readonly List<SlikaIzleta> _slike = new();
        private readonly List<OcenaIzleta> _ocene = new();
        private int _naslednjaStvarId = 1;
        private int _naslednjaSlikaId = 1;

        public SpominiService(IzletService izleti)
        {
            _izleti = izleti;
        }

        // ---------- 8 Seznam stvari za s sabo ----------
        public object Pakiranje(int izletId, int uporabnikId)
        {
            _izleti.PreveriClana(izletId, uporabnikId);
            var stvari = _stvari.Where(s => s.IzletId == izletId).OrderBy(s => s.Spakirano).ThenBy(s => s.Ime).ToList();
            return new { stevilo = stvari.Count, spakirano = stvari.Count(s => s.Spakirano), stvari };
        }

        public StvarZaSSabo DodajStvar(int izletId, int uporabnikId, string? ime, int? kolicina, int? zadolzenId)
        {
            var izlet = _izleti.PreveriClana(izletId, uporabnikId);
            var (cistoIme, cistaKolicina) = PreveriStvar(izlet, ime, kolicina, zadolzenId);
            if (_stvari.Any(s => s.IzletId == izletId && s.Ime.Equals(cistoIme, StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException("Ta stvar je že na seznamu.");
            }

            var stvar = new StvarZaSSabo
            {
                Id = _naslednjaStvarId++,
                IzletId = izletId,
                Ime = cistoIme,
                Kolicina = cistaKolicina,
                ZadolzenId = zadolzenId
            };
            _stvari.Add(stvar);
            return stvar;
        }

        public StvarZaSSabo UrediStvar(int izletId, int stvarId, int uporabnikId, string? ime, int? kolicina, int? zadolzenId, bool? spakirano)
        {
            var izlet = _izleti.PreveriClana(izletId, uporabnikId);
            var stvar = _stvari.FirstOrDefault(s => s.Id == stvarId && s.IzletId == izletId)
                ?? throw new KeyNotFoundException("Stvari ni na seznamu.");

            var (cistoIme, cistaKolicina) = PreveriStvar(izlet, ime ?? stvar.Ime, kolicina ?? stvar.Kolicina, zadolzenId);
            if (_stvari.Any(s => s.Id != stvarId && s.IzletId == izletId && s.Ime.Equals(cistoIme, StringComparison.OrdinalIgnoreCase)))
            {
                throw new InvalidOperationException("Ta stvar je že na seznamu.");
            }

            stvar.Ime = cistoIme;
            stvar.Kolicina = cistaKolicina;
            stvar.ZadolzenId = zadolzenId;
            if (spakirano.HasValue)
            {
                stvar.Spakirano = spakirano.Value;
            }
            return stvar;
        }

        public void IzbrisiStvar(int izletId, int stvarId, int uporabnikId)
        {
            _izleti.PreveriClana(izletId, uporabnikId);
            var stvar = _stvari.FirstOrDefault(s => s.Id == stvarId && s.IzletId == izletId)
                ?? throw new KeyNotFoundException("Stvari ni na seznamu.");
            _stvari.Remove(stvar);
        }

        private static (string, int) PreveriStvar(Izlet izlet, string? ime, int? kolicina, int? zadolzenId)
        {
            if (string.IsNullOrWhiteSpace(ime))
            {
                throw new ArgumentException("Ime stvari je obvezno.", nameof(ime));
            }
            if (ime.Trim().Length > 100)
            {
                throw new ArgumentException("Ime stvari je lahko dolgo največ 100 znakov.", nameof(ime));
            }
            int k = kolicina ?? 1;
            if (k < 1 || k > 100)
            {
                throw new ArgumentException("Količina mora biti med 1 in 100.", nameof(kolicina));
            }
            if (zadolzenId.HasValue && !IzletService.JeClan(izlet, zadolzenId.Value))
            {
                throw new ArgumentException("Zadolžen je lahko samo član izleta.", nameof(zadolzenId));
            }
            return (ime.Trim(), k);
        }

        // ---------- 9 Nalaganje slik in galerija ----------
        public SlikaIzleta NaloziSliko(int izletId, int uporabnikId, string? imeDatoteke, string? opis, string? vsebinaBase64)
        {
            _izleti.PreveriClana(izletId, uporabnikId);
            if (string.IsNullOrWhiteSpace(imeDatoteke))
            {
                throw new ArgumentException("Ime datoteke je obvezno.", nameof(imeDatoteke));
            }
            if (string.IsNullOrWhiteSpace(vsebinaBase64))
            {
                throw new ArgumentException("Vsebina slike je obvezna.", nameof(vsebinaBase64));
            }

            byte[] bajti;
            try
            {
                bajti = Convert.FromBase64String(vsebinaBase64.Trim());
            }
            catch (FormatException)
            {
                throw new ArgumentException("Vsebina ni veljaven Base64 zapis.", nameof(vsebinaBase64));
            }
            if (bajti.Length == 0)
            {
                throw new ArgumentException("Slika je prazna.", nameof(vsebinaBase64));
            }
            if (bajti.Length > NajvecjaSlikaBajtov)
            {
                throw new ArgumentException("Slika je lahko velika največ 5 MB.", nameof(vsebinaBase64));
            }

            string? vrsta = PrepoznajVrsto(bajti)
                ?? throw new ArgumentException("Dovoljeni sta samo sliki JPG in PNG.", nameof(vsebinaBase64));

            var slika = new SlikaIzleta
            {
                Id = _naslednjaSlikaId++,
                IzletId = izletId,
                ImeDatoteke = Path.GetFileName(imeDatoteke.Trim()),
                Opis = string.IsNullOrWhiteSpace(opis) ? null : opis.Trim(),
                VrstaVsebine = vrsta,
                VelikostBajtov = bajti.Length,
                NalozilId = uporabnikId,
                Datum = DateTime.UtcNow,
                Vsebina = bajti
            };
            _slike.Add(slika);
            return slika;
        }

        public List<SlikaIzleta> Galerija(int izletId, int uporabnikId)
        {
            _izleti.Poglej(izletId, uporabnikId);
            return _slike.Where(s => s.IzletId == izletId).OrderBy(s => s.Datum).ThenBy(s => s.Id).ToList();
        }

        public SlikaIzleta Slika(int izletId, int slikaId, int uporabnikId)
        {
            _izleti.Poglej(izletId, uporabnikId);
            return _slike.FirstOrDefault(s => s.Id == slikaId && s.IzletId == izletId)
                ?? throw new KeyNotFoundException("Slika ne obstaja.");
        }

        public void IzbrisiSliko(int izletId, int slikaId, int uporabnikId)
        {
            var izlet = _izleti.PreveriClana(izletId, uporabnikId);
            var slika = _slike.FirstOrDefault(s => s.Id == slikaId && s.IzletId == izletId)
                ?? throw new KeyNotFoundException("Slika ne obstaja.");
            if (slika.NalozilId != uporabnikId && !_izleti.JeOrganizator(izlet, uporabnikId))
            {
                throw new UnauthorizedAccessException("Sliko lahko izbriše samo tisti, ki jo je naložil, ali organizator.");
            }
            _slike.Remove(slika);
        }

        private static string? PrepoznajVrsto(byte[] b)
        {
            if (b.Length >= 8 && b[0] == 0x89 && b[1] == 0x50 && b[2] == 0x4E && b[3] == 0x47)
            {
                return "image/png";
            }
            if (b.Length >= 3 && b[0] == 0xFF && b[1] == 0xD8 && b[2] == 0xFF)
            {
                return "image/jpeg";
            }
            return null;
        }

        // ---------- 10 Ocena izleta ----------
        public object Ocene(int izletId, int uporabnikId)
        {
            _izleti.Poglej(izletId, uporabnikId);
            var ocene = _ocene.Where(o => o.IzletId == izletId).OrderBy(o => o.Datum).ToList();
            decimal? povprecje = ocene.Count == 0 ? null : Math.Round((decimal)ocene.Average(o => o.Ocena), 2);
            return new { stevilo = ocene.Count, povprecje, ocene };
        }

        public OcenaIzleta Oceni(int izletId, int uporabnikId, int? ocena, string? komentar)
        {
            _izleti.PreveriClana(izletId, uporabnikId);
            if (_ocene.Any(o => o.IzletId == izletId && o.UporabnikId == uporabnikId))
            {
                throw new InvalidOperationException("Izlet si že ocenil. Oceno lahko spremeniš.");
            }
            PreveriOceno(ocena, komentar);

            var nova = new OcenaIzleta
            {
                IzletId = izletId,
                UporabnikId = uporabnikId,
                Ocena = ocena!.Value,
                Komentar = string.IsNullOrWhiteSpace(komentar) ? null : komentar.Trim(),
                Datum = DateTime.UtcNow
            };
            _ocene.Add(nova);
            return nova;
        }

        public OcenaIzleta SpremeniOceno(int izletId, int uporabnikId, int? ocena, string? komentar)
        {
            _izleti.PreveriClana(izletId, uporabnikId);
            var obstojeca = _ocene.FirstOrDefault(o => o.IzletId == izletId && o.UporabnikId == uporabnikId)
                ?? throw new KeyNotFoundException("Izleta še nisi ocenil.");
            PreveriOceno(ocena, komentar);

            obstojeca.Ocena = ocena!.Value;
            obstojeca.Komentar = string.IsNullOrWhiteSpace(komentar) ? null : komentar.Trim();
            obstojeca.Datum = DateTime.UtcNow;
            return obstojeca;
        }

        public void IzbrisiOceno(int izletId, int uporabnikId)
        {
            _izleti.PreveriClana(izletId, uporabnikId);
            var obstojeca = _ocene.FirstOrDefault(o => o.IzletId == izletId && o.UporabnikId == uporabnikId)
                ?? throw new KeyNotFoundException("Izleta še nisi ocenil.");
            _ocene.Remove(obstojeca);
        }

        private static void PreveriOceno(int? ocena, string? komentar)
        {
            if (!ocena.HasValue || ocena < 1 || ocena > 5)
            {
                throw new ArgumentException("Ocena mora biti med 1 in 5.", nameof(ocena));
            }
            if (komentar != null && komentar.Trim().Length > 500)
            {
                throw new ArgumentException("Komentar je lahko dolg največ 500 znakov.", nameof(komentar));
            }
        }
    }
}
