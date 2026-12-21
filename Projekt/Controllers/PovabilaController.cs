using Microsoft.AspNetCore.Mvc;
using Projekt.Services;

namespace Projekt.Controllers
{
    // #8 Sprejmi/zavrni povabilo
    [ApiController]
    [Route("api/povabila")]
    public class PovabilaController : IzletkoControllerBase
    {
        private readonly IzletService _izleti;

        public PovabilaController(IzletService izleti, UporabnikService uporabniki) : base(uporabniki)
        {
            _izleti = izleti;
        }

        // GET api/povabila   (povabila, ki čakajo na prijavljenega uporabnika)
        [HttpGet]
        public IActionResult MojaPovabila()
        {
            var uporabnik = TrenutniUporabnikId();
            if (uporabnik == null)
            {
                return NiPrijave();
            }
            return Izvedi(() => Ok(_izleti.MojaPovabila(uporabnik.Value)));
        }

        // PUT api/povabila/3/sprejmi
        [HttpPut("{id:int}/sprejmi")]
        public IActionResult Sprejmi(int id) => Odgovori(id, true);

        // PUT api/povabila/3/zavrni
        [HttpPut("{id:int}/zavrni")]
        public IActionResult Zavrni(int id) => Odgovori(id, false);

        private IActionResult Odgovori(int id, bool sprejmi)
        {
            var uporabnik = TrenutniUporabnikId();
            if (uporabnik == null)
            {
                return NiPrijave();
            }
            return Izvedi(() => Ok(_izleti.Odgovori(id, uporabnik.Value, sprejmi)));
        }
    }
}
