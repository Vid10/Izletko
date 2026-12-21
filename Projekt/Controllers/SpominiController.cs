using Microsoft.AspNetCore.Mvc;
using Projekt.Services;

namespace Projekt.Controllers
{
    public class StvarZahteva
    {
        public string? Ime { get; set; }
        public int? Kolicina { get; set; }
        public int? ZadolzenId { get; set; }
        public bool? Spakirano { get; set; }
    }

    public class SlikaZahteva
    {
        public string? ImeDatoteke { get; set; }
        public string? Opis { get; set; }
        public string? VsebinaBase64 { get; set; }
    }

    public class OcenaZahteva
    {
        public int? Ocena { get; set; }
        public string? Komentar { get; set; }
    }

    // ČLAN 3 – Vid Horvat – Pakiranje (8), galerija (9), ocena (10)
    [ApiController]
    [Route("api/izleti/{izletId:int}")]
    public class SpominiController : IzletkoControllerBase
    {
        private readonly SpominiService _spomini;

        public SpominiController(SpominiService spomini, UporabnikService uporabniki) : base(uporabniki)
        {
            _spomini = spomini;
        }

        // ---------- 8 Seznam stvari za s sabo ----------

        // GET api/izleti/1/pakiranje
        [HttpGet("pakiranje")]
        public IActionResult Pakiranje(int izletId) =>
            ZUporabnikom(u => Ok(_spomini.Pakiranje(izletId, u)));

        // POST api/izleti/1/pakiranje   body: { "ime": "Spalna vreča", "kolicina": 2, "zadolzenId": 1 }
        [HttpPost("pakiranje")]
        public IActionResult DodajStvar(int izletId, [FromBody] StvarZahteva z) =>
            ZUporabnikom(u => StatusCode(StatusCodes.Status201Created, _spomini.DodajStvar(izletId, u, z.Ime, z.Kolicina, z.ZadolzenId)));

        // PUT api/izleti/1/pakiranje/3   body: { "spakirano": true }
        [HttpPut("pakiranje/{stvarId:int}")]
        public IActionResult UrediStvar(int izletId, int stvarId, [FromBody] StvarZahteva z) =>
            ZUporabnikom(u => Ok(_spomini.UrediStvar(izletId, stvarId, u, z.Ime, z.Kolicina, z.ZadolzenId, z.Spakirano)));

        // DELETE api/izleti/1/pakiranje/3
        [HttpDelete("pakiranje/{stvarId:int}")]
        public IActionResult IzbrisiStvar(int izletId, int stvarId) =>
            ZUporabnikom(u =>
            {
                _spomini.IzbrisiStvar(izletId, stvarId, u);
                return NoContent();
            });

        // ---------- 9 Nalaganje slik in galerija ----------

        // GET api/izleti/1/slike
        [HttpGet("slike")]
        public IActionResult Galerija(int izletId)
        {
            int uporabnik = TrenutniUporabnikId() ?? 0;
            return Izvedi(() => Ok(_spomini.Galerija(izletId, uporabnik)));
        }

        // GET api/izleti/1/slike/2
        [HttpGet("slike/{slikaId:int}")]
        public IActionResult Slika(int izletId, int slikaId)
        {
            int uporabnik = TrenutniUporabnikId() ?? 0;
            return Izvedi(() => Ok(_spomini.Slika(izletId, slikaId, uporabnik)));
        }

        // GET api/izleti/1/slike/2/vsebina   (sama slika, npr. za <img src="...">)
        [HttpGet("slike/{slikaId:int}/vsebina")]
        public IActionResult VsebinaSlike(int izletId, int slikaId)
        {
            int uporabnik = TrenutniUporabnikId() ?? 0;
            return Izvedi(() =>
            {
                var slika = _spomini.Slika(izletId, slikaId, uporabnik);
                return File(slika.Vsebina, slika.VrstaVsebine);
            });
        }

        // POST api/izleti/1/slike   body: { "imeDatoteke": "jezero.png", "opis": "...", "vsebinaBase64": "iVBORw0..." }
        [HttpPost("slike")]
        public IActionResult NaloziSliko(int izletId, [FromBody] SlikaZahteva z) =>
            ZUporabnikom(u =>
            {
                var slika = _spomini.NaloziSliko(izletId, u, z.ImeDatoteke, z.Opis, z.VsebinaBase64);
                return CreatedAtAction(nameof(Slika), new { izletId, slikaId = slika.Id }, slika);
            });

        // DELETE api/izleti/1/slike/2
        [HttpDelete("slike/{slikaId:int}")]
        public IActionResult IzbrisiSliko(int izletId, int slikaId) =>
            ZUporabnikom(u =>
            {
                _spomini.IzbrisiSliko(izletId, slikaId, u);
                return NoContent();
            });

        // ---------- 10 Ocena izleta ----------

        // GET api/izleti/1/ocene
        [HttpGet("ocene")]
        public IActionResult Ocene(int izletId)
        {
            int uporabnik = TrenutniUporabnikId() ?? 0;
            return Izvedi(() => Ok(_spomini.Ocene(izletId, uporabnik)));
        }

        // POST api/izleti/1/ocene   body: { "ocena": 5, "komentar": "Super!" }
        [HttpPost("ocene")]
        public IActionResult Oceni(int izletId, [FromBody] OcenaZahteva z) =>
            ZUporabnikom(u => StatusCode(StatusCodes.Status201Created, _spomini.Oceni(izletId, u, z.Ocena, z.Komentar)));

        // PUT api/izleti/1/ocene/moja
        [HttpPut("ocene/moja")]
        public IActionResult SpremeniOceno(int izletId, [FromBody] OcenaZahteva z) =>
            ZUporabnikom(u => Ok(_spomini.SpremeniOceno(izletId, u, z.Ocena, z.Komentar)));

        // DELETE api/izleti/1/ocene/moja
        [HttpDelete("ocene/moja")]
        public IActionResult IzbrisiOceno(int izletId) =>
            ZUporabnikom(u =>
            {
                _spomini.IzbrisiOceno(izletId, u);
                return NoContent();
            });

        private IActionResult ZUporabnikom(Func<int, IActionResult> akcija)
        {
            var uporabnik = TrenutniUporabnikId();
            return uporabnik == null ? NiPrijave() : Izvedi(() => akcija(uporabnik.Value));
        }
    }
}
