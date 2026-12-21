using Microsoft.AspNetCore.Mvc;
using Projekt.Models;
using Projekt.Services;

namespace Projekt.Controllers
{
    public class ProfilZahteva
    {
        public string? Ime { get; set; }
        public string? SlikaUrl { get; set; }
    }

    // #2 Uredi profil (ime, slika)
    [ApiController]
    [Route("api/uporabniki")]
    public class UporabnikiController : IzletkoControllerBase
    {
        private readonly UporabnikService _servis;

        public UporabnikiController(UporabnikService servis) : base(servis)
        {
            _servis = servis;
        }

        // GET api/uporabniki/5/profil
        [HttpGet("{id:int}/profil")]
        public IActionResult Profil(int id)
        {
            var uporabnik = _servis.NajdiPoId(id);
            return uporabnik == null
                ? NotFound(new { napaka = "Uporabnik ne obstaja." })
                : Ok(VProfil(uporabnik));
        }

        // PUT api/uporabniki/5/profil   (glava X-Uporabnik-Id mora biti 5)
        [HttpPut("{id:int}/profil")]
        public IActionResult UrediProfil(int id, [FromBody] ProfilZahteva zahteva)
        {
            var trenutni = TrenutniUporabnikId();
            if (trenutni == null)
            {
                return NiPrijave();
            }
            if (_servis.NajdiPoId(id) == null)
            {
                return NotFound(new { napaka = "Uporabnik ne obstaja." });
            }
            if (trenutni != id)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { napaka = "Urejaš lahko samo svoj profil." });
            }

            return Izvedi(() => Ok(VProfil(_servis.PosodobiProfil(id, zahteva.Ime ?? "", zahteva.SlikaUrl)!)));
        }

        private static object VProfil(Uporabnik u) => new { id = u.Id, email = u.Email, ime = u.Ime, slikaUrl = u.SlikaUrl };
    }
}
