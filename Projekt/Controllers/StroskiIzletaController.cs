using Microsoft.AspNetCore.Mvc;
using Projekt.Services;

namespace Projekt.Controllers
{
    public class StrosekIzletaZahteva
    {
        public string? Opis { get; set; }
        public decimal? Znesek { get; set; }
        public int? PlacnikId { get; set; }
        public List<int>? DeliMed { get; set; }
    }

    public class PoravnavaZahteva
    {
        public int? OdId { get; set; }
        public int? ZaId { get; set; }
    }

    public class ProracunZahteva
    {
        public decimal? Znesek { get; set; }
    }

    // ČLAN 3 – Vid Horvat – Stroški izleta (1–7)
    [ApiController]
    [Route("api/izleti/{izletId:int}")]
    public class StroskiIzletaController : IzletkoControllerBase
    {
        private readonly StroskiIzletaService _stroski;

        public StroskiIzletaController(StroskiIzletaService stroski, UporabnikService uporabniki) : base(uporabniki)
        {
            _stroski = stroski;
        }

        // ---------- 4 Seznam vseh stroškov ----------

        // GET api/izleti/1/stroski
        [HttpGet("stroski")]
        public IActionResult Seznam(int izletId) =>
            ZUporabnikom(u => Ok(_stroski.Seznam(izletId, u)));

        // GET api/izleti/1/stroski/2
        [HttpGet("stroski/{strosekId:int}")]
        public IActionResult EnStrosek(int izletId, int strosekId) =>
            ZUporabnikom(u => Ok(_stroski.Strosek(izletId, strosekId, u)));

        // ---------- 1 Vnos stroška + 3 med koga se deli ----------

        // POST api/izleti/1/stroski   body: { "opis": "Bencin", "znesek": 60, "placnikId": 1, "deliMed": [1, 2] }
        [HttpPost("stroski")]
        public IActionResult Dodaj(int izletId, [FromBody] StrosekIzletaZahteva z) =>
            ZUporabnikom(u =>
            {
                var strosek = _stroski.Dodaj(izletId, u, z.Opis, z.Znesek, z.PlacnikId, z.DeliMed);
                return CreatedAtAction(nameof(EnStrosek), new { izletId, strosekId = strosek.Id }, strosek);
            });

        // ---------- 2 Urejanje in brisanje stroška ----------

        // PUT api/izleti/1/stroski/2
        [HttpPut("stroski/{strosekId:int}")]
        public IActionResult Uredi(int izletId, int strosekId, [FromBody] StrosekIzletaZahteva z) =>
            ZUporabnikom(u => Ok(_stroski.Uredi(izletId, strosekId, u, z.Opis, z.Znesek, z.PlacnikId, z.DeliMed)));

        // DELETE api/izleti/1/stroski/2
        [HttpDelete("stroski/{strosekId:int}")]
        public IActionResult Izbrisi(int izletId, int strosekId) =>
            ZUporabnikom(u =>
            {
                _stroski.Izbrisi(izletId, strosekId, u);
                return NoContent();
            });

        // ---------- 5 Končni obračun ----------

        // GET api/izleti/1/obracun
        [HttpGet("obracun")]
        public IActionResult Obracun(int izletId) =>
            ZUporabnikom(u => Ok(_stroski.Obracun(izletId, u)));

        // ---------- 6 Označi dolg kot poravnan ----------

        // POST api/izleti/1/obracun/poravnaj   body: { "odId": 2, "zaId": 1 }
        [HttpPost("obracun/poravnaj")]
        public IActionResult Poravnaj(int izletId, [FromBody] PoravnavaZahteva z)
        {
            if (z.OdId == null || z.ZaId == null)
            {
                return BadRequest(new { napaka = "Polji 'odId' in 'zaId' sta obvezni." });
            }
            return ZUporabnikom(u => StatusCode(StatusCodes.Status201Created, _stroski.Poravnaj(izletId, u, z.OdId.Value, z.ZaId.Value)));
        }

        // GET api/izleti/1/obracun/poravnave
        [HttpGet("obracun/poravnave")]
        public IActionResult Poravnave(int izletId) =>
            ZUporabnikom(u => Ok(_stroski.Poravnave(izletId, u)));

        // ---------- 7 Proračun ----------

        // GET api/izleti/1/proracun
        [HttpGet("proracun")]
        public IActionResult Proracun(int izletId) =>
            ZUporabnikom(u => Ok(_stroski.Proracun(izletId, u)));

        // PUT api/izleti/1/proracun   body: { "znesek": 300 }
        [HttpPut("proracun")]
        public IActionResult NastaviProracun(int izletId, [FromBody] ProracunZahteva z) =>
            ZUporabnikom(u => Ok(_stroski.NastaviProracun(izletId, u, z.Znesek)));

        // Vse akcije stroškov zahtevajo prijavljenega uporabnika.
        private IActionResult ZUporabnikom(Func<int, IActionResult> akcija)
        {
            var uporabnik = TrenutniUporabnikId();
            return uporabnik == null ? NiPrijave() : Izvedi(() => akcija(uporabnik.Value));
        }
    }
}
