using Microsoft.AspNetCore.Mvc;
using Projekt.Services;

namespace Projekt.Controllers
{
    public class KrajIzletaZahteva
    {
        public string? Ime { get; set; }
        public string? Opis { get; set; }
        public string? Kategorija { get; set; }
        public double? Latitude { get; set; }
        public double? Longitude { get; set; }
    }

    public class ObiskZahteva
    {
        public string? Opis { get; set; }
        public DateTime? CasObiska { get; set; }
    }

    public class DanZahteva
    {
        public int? Dan { get; set; }
    }

    // ČLAN 2 – Jan Senekovič – Plan in lokacije
    [ApiController]
    [Route("api/izleti/{izletId:int}")]
    public class PlanController : IzletkoControllerBase
    {
        private readonly PlanService _plan;

        public PlanController(PlanService plan, UporabnikService uporabniki) : base(uporabniki)
        {
            _plan = plan;
        }

        // ---------- 1 Dodaj kraj na izlet ----------

        // GET api/izleti/1/kraji?razvrsti=glasovi
        [HttpGet("kraji")]
        public IActionResult Kraji(int izletId, [FromQuery] string? razvrsti)
        {
            int uporabnik = TrenutniUporabnikId() ?? 0;
            return Izvedi(() => Ok(_plan.Kraji(izletId, uporabnik, razvrsti)));
        }

        // GET api/izleti/1/kraji/3
        [HttpGet("kraji/{krajId:int}")]
        public IActionResult Kraj(int izletId, int krajId)
        {
            int uporabnik = TrenutniUporabnikId() ?? 0;
            return Izvedi(() => Ok(_plan.Kraj(izletId, krajId, uporabnik)));
        }

        // POST api/izleti/1/kraji
        [HttpPost("kraji")]
        public IActionResult DodajKraj(int izletId, [FromBody] KrajIzletaZahteva zahteva)
        {
            var uporabnik = TrenutniUporabnikId();
            if (uporabnik == null)
            {
                return NiPrijave();
            }
            return Izvedi(() =>
            {
                var kraj = _plan.DodajKraj(izletId, uporabnik.Value, zahteva.Ime, zahteva.Opis, zahteva.Kategorija, zahteva.Latitude, zahteva.Longitude);
                return CreatedAtAction(nameof(Kraj), new { izletId, krajId = kraj.Id }, kraj);
            });
        }

        // DELETE api/izleti/1/kraji/3
        [HttpDelete("kraji/{krajId:int}")]
        public IActionResult IzbrisiKraj(int izletId, int krajId)
        {
            var uporabnik = TrenutniUporabnikId();
            if (uporabnik == null)
            {
                return NiPrijave();
            }
            return Izvedi(() =>
            {
                _plan.IzbrisiKraj(izletId, krajId, uporabnik.Value);
                return NoContent();
            });
        }

        // ---------- 2 Opis in čas obiska ----------

        // PUT api/izleti/1/kraji/3/obisk   body: { "opis": "...", "casObiska": "2030-07-10T10:00:00" }
        [HttpPut("kraji/{krajId:int}/obisk")]
        public IActionResult UrediObisk(int izletId, int krajId, [FromBody] ObiskZahteva zahteva)
        {
            var uporabnik = TrenutniUporabnikId();
            if (uporabnik == null)
            {
                return NiPrijave();
            }
            return Izvedi(() => Ok(_plan.UrediOpisInCas(izletId, krajId, uporabnik.Value, zahteva.Opis, zahteva.CasObiska)));
        }

        // ---------- 3 Razvrščanje krajev po dnevih ----------

        // PUT api/izleti/1/kraji/3/dan   body: { "dan": 2 }
        [HttpPut("kraji/{krajId:int}/dan")]
        public IActionResult NastaviDan(int izletId, int krajId, [FromBody] DanZahteva zahteva)
        {
            var uporabnik = TrenutniUporabnikId();
            if (uporabnik == null)
            {
                return NiPrijave();
            }
            return Izvedi(() => Ok(_plan.NastaviDan(izletId, krajId, uporabnik.Value, zahteva.Dan)));
        }

        // GET api/izleti/1/program
        [HttpGet("program")]
        public IActionResult Program(int izletId)
        {
            int uporabnik = TrenutniUporabnikId() ?? 0;
            return Izvedi(() => Ok(_plan.Program(izletId, uporabnik)));
        }

        // ---------- 4 Prikaz krajev na zemljevidu ----------

        // GET api/izleti/1/zemljevid   (GeoJSON za Leaflet / Google Maps)
        [HttpGet("zemljevid")]
        public IActionResult Zemljevid(int izletId)
        {
            int uporabnik = TrenutniUporabnikId() ?? 0;
            return Izvedi(() => Ok(_plan.Zemljevid(izletId, uporabnik)));
        }

        // ---------- 5 Predlogi krajev za destinacijo ----------

        // GET api/izleti/1/predlogi
        [HttpGet("predlogi")]
        public IActionResult Predlogi(int izletId)
        {
            int uporabnik = TrenutniUporabnikId() ?? 0;
            return Izvedi(() => Ok(_plan.Predlogi(izletId, uporabnik)));
        }

        // ---------- 6 Glasovanje za kraje ----------

        // POST api/izleti/1/kraji/3/glas
        [HttpPost("kraji/{krajId:int}/glas")]
        public IActionResult Glasuj(int izletId, int krajId)
        {
            var uporabnik = TrenutniUporabnikId();
            if (uporabnik == null)
            {
                return NiPrijave();
            }
            return Izvedi(() => Ok(_plan.Glasuj(izletId, krajId, uporabnik.Value)));
        }

        // DELETE api/izleti/1/kraji/3/glas
        [HttpDelete("kraji/{krajId:int}/glas")]
        public IActionResult PrekliciGlas(int izletId, int krajId)
        {
            var uporabnik = TrenutniUporabnikId();
            if (uporabnik == null)
            {
                return NiPrijave();
            }
            return Izvedi(() => Ok(_plan.PrekliciGlas(izletId, krajId, uporabnik.Value)));
        }

        // ---------- 7 Priljubljeni kraji: dodaj priljubljenega na izlet ----------

        // POST api/izleti/2/kraji/iz-priljubljenih/1
        [HttpPost("kraji/iz-priljubljenih/{priljubljenId:int}")]
        public IActionResult DodajIzPriljubljenih(int izletId, int priljubljenId)
        {
            var uporabnik = TrenutniUporabnikId();
            if (uporabnik == null)
            {
                return NiPrijave();
            }
            return Izvedi(() =>
            {
                var kraj = _plan.DodajIzPriljubljenih(izletId, uporabnik.Value, priljubljenId);
                return CreatedAtAction(nameof(Kraj), new { izletId, krajId = kraj.Id }, kraj);
            });
        }

        // ---------- 8 Razdalja med kraji ----------

        // GET api/izleti/1/razdalja?od=3&do=4
        [HttpGet("razdalja")]
        public IActionResult Razdalja(int izletId, [FromQuery] int? od, [FromQuery(Name = "do")] int? doKraja)
        {
            if (od == null || doKraja == null)
            {
                return BadRequest(new { napaka = "Parametra 'od' in 'do' sta obvezna." });
            }
            int uporabnik = TrenutniUporabnikId() ?? 0;
            return Izvedi(() =>
            {
                double km = _plan.Razdalja(izletId, uporabnik, od.Value, doKraja.Value);
                return Ok(new { od, @do = doKraja, razdaljaKm = Math.Round(km, 2) });
            });
        }

        // ---------- 9 Vremenska napoved ----------

        // GET api/izleti/1/kraji/3/vreme
        [HttpGet("kraji/{krajId:int}/vreme")]
        public IActionResult Vreme(int izletId, int krajId)
        {
            int uporabnik = TrenutniUporabnikId() ?? 0;
            return Izvedi(() => Ok(_plan.Vreme(izletId, krajId, uporabnik)));
        }

        // ---------- 10 Izvoz programa izleta v PDF ----------

        // GET api/izleti/1/program/pdf
        [HttpGet("program/pdf")]
        public IActionResult ProgramPdf(int izletId)
        {
            int uporabnik = TrenutniUporabnikId() ?? 0;
            return Izvedi(() =>
            {
                var (vsebina, ime) = _plan.ProgramPdf(izletId, uporabnik);
                return File(vsebina, "application/pdf", ime);
            });
        }
    }

    public class PriljubljenZahteva
    {
        public int? IzletId { get; set; }
        public int? KrajId { get; set; }
    }

    // 7 Priljubljeni kraji (ČLAN 2) – seznam prijavljenega uporabnika
    [ApiController]
    [Route("api/priljubljeni")]
    public class PriljubljeniController : IzletkoControllerBase
    {
        private readonly PlanService _plan;

        public PriljubljeniController(PlanService plan, UporabnikService uporabniki) : base(uporabniki)
        {
            _plan = plan;
        }

        // GET api/priljubljeni
        [HttpGet]
        public IActionResult Seznam()
        {
            var uporabnik = TrenutniUporabnikId();
            if (uporabnik == null)
            {
                return NiPrijave();
            }
            return Ok(_plan.Priljubljeni(uporabnik.Value));
        }

        // POST api/priljubljeni   body: { "izletId": 1, "krajId": 3 }
        [HttpPost]
        public IActionResult Dodaj([FromBody] PriljubljenZahteva zahteva)
        {
            var uporabnik = TrenutniUporabnikId();
            if (uporabnik == null)
            {
                return NiPrijave();
            }
            if (zahteva.IzletId == null || zahteva.KrajId == null)
            {
                return BadRequest(new { napaka = "Polji 'izletId' in 'krajId' sta obvezni." });
            }
            return Izvedi(() => StatusCode(StatusCodes.Status201Created,
                _plan.DodajMedPriljubljene(uporabnik.Value, zahteva.IzletId.Value, zahteva.KrajId.Value)));
        }

        // DELETE api/priljubljeni/1
        [HttpDelete("{id:int}")]
        public IActionResult Odstrani(int id)
        {
            var uporabnik = TrenutniUporabnikId();
            if (uporabnik == null)
            {
                return NiPrijave();
            }
            return Izvedi(() =>
            {
                _plan.OdstraniPriljubljenega(uporabnik.Value, id);
                return NoContent();
            });
        }
    }
}
