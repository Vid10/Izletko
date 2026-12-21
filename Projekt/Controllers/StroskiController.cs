using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Projekt.Services;

namespace Projekt.Controllers
{
    // Podatki, ki jih odjemalec pošlje pri POST in PUT stroška.
    public class StrosekZahteva
    {
        [Required(ErrorMessage = "Opis je obvezen.")]
        public string? Opis { get; set; }

        [Required(ErrorMessage = "Znesek je obvezen.")]
        public decimal? Znesek { get; set; }

        public DateTime? Datum { get; set; }
    }

    [ApiController]
    [Route("api/kraji/{krajId:int}/stroski")]
    public class StroskiController : ControllerBase
    {
        private readonly KrajService _servis;

        public StroskiController(KrajService servis)
        {
            _servis = servis;
        }

        // GET api/kraji/5/stroski
        [HttpGet]
        public IActionResult VsiStroski(int krajId)
        {
            var kraj = _servis.NajdiKraj(krajId);
            return kraj == null ? NotFound() : Ok(kraj.Stroski);
        }

        // GET api/kraji/5/stroski/skupaj
        [HttpGet("skupaj")]
        public IActionResult Skupaj(int krajId)
        {
            try
            {
                return Ok(new { krajId, skupaj = _servis.SkupajStroski(krajId) });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { napaka = ex.Message });
            }
        }

        // POST api/kraji/5/stroski
        [HttpPost]
        public IActionResult Dodaj(int krajId, [FromBody] StrosekZahteva zahteva)
        {
            try
            {
                var strosek = _servis.DodajStrosek(krajId, zahteva.Opis!, zahteva.Znesek!.Value, zahteva.Datum);
                return CreatedAtAction(nameof(VsiStroski), new { krajId }, strosek);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { napaka = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { napaka = ex.Message });
            }
        }

        // PUT api/kraji/5/stroski/3
        [HttpPut("{strosekId:int}")]
        public IActionResult Posodobi(int krajId, int strosekId, [FromBody] StrosekZahteva zahteva)
        {
            try
            {
                bool uspelo = _servis.PosodobiStrosek(krajId, strosekId, zahteva.Opis!, zahteva.Znesek!.Value, zahteva.Datum);
                if (!uspelo)
                {
                    return NotFound();
                }

                var strosek = _servis.NajdiKraj(krajId)!.Stroski.First(s => s.Id == strosekId);
                return Ok(strosek);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { napaka = ex.Message });
            }
        }

        // DELETE api/kraji/5/stroski/3
        [HttpDelete("{strosekId:int}")]
        public IActionResult Izbrisi(int krajId, int strosekId)
        {
            return _servis.IzbrisiStrosek(krajId, strosekId) ? NoContent() : NotFound();
        }
    }
}
