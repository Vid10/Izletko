using Microsoft.AspNetCore.Mvc;
using Projekt.Services;

namespace Projekt.Controllers
{
    public class IzletZahteva
    {
        public string? Ime { get; set; }
        public DateTime? Datum { get; set; }
        public string? Destinacija { get; set; }
        public bool Javen { get; set; }
    }

    public class PovabiloZahteva
    {
        public string? Email { get; set; }
    }

    public class VlogaZahteva
    {
        public string? Vloga { get; set; }
    }

    // #3 Ustvari, #4 Uredi/izbriši, #5 Seznam, #6 Povabi, #7 Vloge, #9 Iskanje, #10 Javni/zasebni
    [ApiController]
    [Route("api/izleti")]
    public class IzletiController : IzletkoControllerBase
    {
        private readonly IzletService _izleti;
        private readonly UporabnikService _uporabniki;

        public IzletiController(IzletService izleti, UporabnikService uporabniki) : base(uporabniki)
        {
            _izleti = izleti;
            _uporabniki = uporabniki;
        }

        // GET api/izleti?iskanje=bled&od=2030-01-01&do=2030-12-31   (#5 moji izleti, #9 iskanje)
        [HttpGet]
        public IActionResult MojiIzleti([FromQuery] string? iskanje, [FromQuery] DateTime? od, [FromQuery(Name = "do")] DateTime? doDatuma)
        {
            var uporabnik = TrenutniUporabnikId();
            if (uporabnik == null)
            {
                return NiPrijave();
            }
            return Izvedi(() => Ok(_izleti.MojiIzleti(uporabnik.Value, iskanje, od, doDatuma)));
        }

        // GET api/izleti/javni?iskanje=bohinj   (#10, ne rabi prijave)
        [HttpGet("javni")]
        public IActionResult Javni([FromQuery] string? iskanje, [FromQuery] DateTime? od, [FromQuery(Name = "do")] DateTime? doDatuma)
        {
            return Izvedi(() => Ok(_izleti.JavniIzleti(iskanje, od, doDatuma)));
        }

        // GET api/izleti/5
        [HttpGet("{id:int}")]
        public IActionResult EnIzlet(int id)
        {
            int uporabnik = TrenutniUporabnikId() ?? 0;
            return Izvedi(() => Ok(_izleti.Poglej(id, uporabnik)));
        }

        // POST api/izleti   (#3)
        [HttpPost]
        public IActionResult Ustvari([FromBody] IzletZahteva zahteva)
        {
            var uporabnik = TrenutniUporabnikId();
            if (uporabnik == null)
            {
                return NiPrijave();
            }
            return Izvedi(() =>
            {
                var izlet = _izleti.Ustvari(uporabnik.Value, zahteva.Ime, zahteva.Datum, zahteva.Destinacija, zahteva.Javen);
                return CreatedAtAction(nameof(EnIzlet), new { id = izlet.Id }, izlet);
            });
        }

        // PUT api/izleti/5   (#4)
        [HttpPut("{id:int}")]
        public IActionResult Posodobi(int id, [FromBody] IzletZahteva zahteva)
        {
            var uporabnik = TrenutniUporabnikId();
            if (uporabnik == null)
            {
                return NiPrijave();
            }
            return Izvedi(() => Ok(_izleti.Posodobi(id, uporabnik.Value, zahteva.Ime, zahteva.Datum, zahteva.Destinacija, zahteva.Javen)));
        }

        // DELETE api/izleti/5   (#4)
        [HttpDelete("{id:int}")]
        public IActionResult Izbrisi(int id)
        {
            var uporabnik = TrenutniUporabnikId();
            if (uporabnik == null)
            {
                return NiPrijave();
            }
            return Izvedi(() =>
            {
                _izleti.Izbrisi(id, uporabnik.Value);
                return NoContent();
            });
        }

        // POST api/izleti/5/povabila   (#6)
        [HttpPost("{id:int}/povabila")]
        public IActionResult Povabi(int id, [FromBody] PovabiloZahteva zahteva)
        {
            var uporabnik = TrenutniUporabnikId();
            if (uporabnik == null)
            {
                return NiPrijave();
            }
            return Izvedi(() => StatusCode(StatusCodes.Status201Created, _izleti.Povabi(id, uporabnik.Value, zahteva.Email)));
        }

        // GET api/izleti/5/clani   (#7)
        [HttpGet("{id:int}/clani")]
        public IActionResult Clani(int id)
        {
            int uporabnik = TrenutniUporabnikId() ?? 0;
            return Izvedi(() => Ok(_izleti.Clani(id, uporabnik).Select(c =>
            {
                var u = _uporabniki.NajdiPoId(c.UporabnikId);
                return new { uporabnikId = c.UporabnikId, email = u?.Email, ime = u?.Ime, vloga = c.Vloga };
            })));
        }

        // PUT api/izleti/5/clani/2   (#7)  body: { "vloga": "organizator" }
        [HttpPut("{id:int}/clani/{clanId:int}")]
        public IActionResult SpremeniVlogo(int id, int clanId, [FromBody] VlogaZahteva zahteva)
        {
            var uporabnik = TrenutniUporabnikId();
            if (uporabnik == null)
            {
                return NiPrijave();
            }
            return Izvedi(() => Ok(_izleti.SpremeniVlogo(id, uporabnik.Value, clanId, zahteva.Vloga)));
        }
    }
}
