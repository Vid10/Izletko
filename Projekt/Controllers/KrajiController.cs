using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Projekt.Services;

namespace Projekt.Controllers
{
    // Podatki, ki jih odjemalec pošlje pri POST in PUT.
    public class KrajZahteva
    {
        [Required(ErrorMessage = "Ime je obvezno.")]
        public string? Ime { get; set; }

        public string? Opis { get; set; }

        [Required(ErrorMessage = "Zemljepisna širina je obvezna.")]
        public double? Latitude { get; set; }

        [Required(ErrorMessage = "Zemljepisna dolžina je obvezna.")]
        public double? Longitude { get; set; }
    }

    [ApiController]
    [Route("api/kraji")]
    public class KrajiController : ControllerBase
    {
        private readonly KrajService _servis;

        public KrajiController(KrajService servis)
        {
            _servis = servis;
        }

        // GET api/kraji  ali  api/kraji?iskanje=mar&status=Obiskani
        [HttpGet]
        public IActionResult VsiKraji([FromQuery] string? iskanje, [FromQuery] StatusFilter status = StatusFilter.Vsi)
        {
            return Ok(_servis.Isci(iskanje, status));
        }

        // GET api/kraji/5
        [HttpGet("{id:int}")]
        public IActionResult EnKraj(int id)
        {
            var kraj = _servis.NajdiKraj(id);
            return kraj == null ? NotFound() : Ok(kraj);
        }

        // POST api/kraji
        [HttpPost]
        public IActionResult Dodaj([FromBody] KrajZahteva zahteva)
        {
            try
            {
                var kraj = _servis.DodajKraj(zahteva.Ime!, zahteva.Opis, zahteva.Latitude!.Value, zahteva.Longitude!.Value);
                return CreatedAtAction(nameof(EnKraj), new { id = kraj.Id }, kraj);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { napaka = ex.Message });
            }
        }

        // PUT api/kraji/5
        [HttpPut("{id:int}")]
        public IActionResult Posodobi(int id, [FromBody] KrajZahteva zahteva)
        {
            try
            {
                bool uspelo = _servis.PosodobiKraj(id, zahteva.Ime!, zahteva.Opis, zahteva.Latitude!.Value, zahteva.Longitude!.Value);
                return uspelo ? Ok(_servis.NajdiKraj(id)) : NotFound();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { napaka = ex.Message });
            }
        }

        // PUT api/kraji/5/obiskan
        [HttpPut("{id:int}/obiskan")]
        public IActionResult OznaciObiskan(int id)
        {
            return _servis.OznaciKotObiskan(id) ? Ok(_servis.NajdiKraj(id)) : NotFound();
        }

        // DELETE api/kraji/5
        [HttpDelete("{id:int}")]
        public IActionResult Izbrisi(int id)
        {
            return _servis.IzbrisiKraj(id) ? NoContent() : NotFound();
        }

        // GET api/kraji/razdalja?od=1&do=2
        [HttpGet("razdalja")]
        public IActionResult Razdalja([FromQuery] int od, [FromQuery(Name = "do")] int doKraja)
        {
            try
            {
                double km = _servis.RazdaljaMedKraji(od, doKraja);
                return Ok(new { od, @do = doKraja, razdaljaKm = Math.Round(km, 2) });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { napaka = ex.Message });
            }
        }
    }
}
