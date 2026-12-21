using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Projekt.Services;

namespace Projekt.Controllers
{
    // Podatki, ki jih odjemalec pošlje pri registraciji in prijavi.
    public class UporabnikZahteva
    {
        [Required(ErrorMessage = "E-naslov je obvezen.")]
        public string? Email { get; set; }

        [Required(ErrorMessage = "Geslo je obvezno.")]
        public string? Geslo { get; set; }
    }

    [ApiController]
    [Route("api/auth")]
    public class AuthController : ControllerBase
    {
        private readonly UporabnikService _servis;

        public AuthController(UporabnikService servis)
        {
            _servis = servis;
        }

        // POST api/auth/registracija
        [HttpPost("registracija")]
        public IActionResult Registracija([FromBody] UporabnikZahteva zahteva)
        {
            try
            {
                var uporabnik = _servis.Registracija(zahteva.Email!, zahteva.Geslo!);
                return Created($"/api/auth/{uporabnik.Id}", new { id = uporabnik.Id, email = uporabnik.Email });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { napaka = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { napaka = ex.Message });
            }
        }

        // POST api/auth/prijava
        [HttpPost("prijava")]
        public IActionResult Prijava([FromBody] UporabnikZahteva zahteva)
        {
            var uporabnik = _servis.Prijava(zahteva.Email!, zahteva.Geslo!);
            return uporabnik == null
                ? Unauthorized(new { napaka = "Napačen e-naslov ali geslo." })
                : Ok(new { id = uporabnik.Id, email = uporabnik.Email });
        }
    }
}
