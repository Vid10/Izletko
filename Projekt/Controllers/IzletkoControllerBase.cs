using Microsoft.AspNetCore.Mvc;
using Projekt.Services;

namespace Projekt.Controllers
{
    // Skupna logika za kontrolerje uporabnikov, izletov in povabil.
    // Prijavljen uporabnik se pošlje v glavi zahtevka:  X-Uporabnik-Id: 1
    public abstract class IzletkoControllerBase : ControllerBase
    {
        public const string GlavaUporabnik = "X-Uporabnik-Id";

        private readonly UporabnikService _uporabnikService;

        protected IzletkoControllerBase(UporabnikService uporabnikService)
        {
            _uporabnikService = uporabnikService;
        }

        // Vrne id prijavljenega uporabnika ali null, če glave ni oziroma uporabnik ne obstaja.
        protected int? TrenutniUporabnikId()
        {
            if (!Request.Headers.TryGetValue(GlavaUporabnik, out var vrednost)
                || !int.TryParse(vrednost.ToString(), out int id)
                || _uporabnikService.NajdiPoId(id) == null)
            {
                return null;
            }
            return id;
        }

        protected IActionResult NiPrijave() =>
            Unauthorized(new { napaka = $"Manjka ali je neveljavna glava {GlavaUporabnik}." });

        // Izjeme iz servisa pretvori v ustrezne statusne kode.
        protected IActionResult Izvedi(Func<IActionResult> akcija)
        {
            try
            {
                return akcija();
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { napaka = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { napaka = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return StatusCode(StatusCodes.Status403Forbidden, new { napaka = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { napaka = ex.Message });
            }
        }
    }
}
