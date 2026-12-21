using Projekt.Models;

namespace Projekt.Services
{
    // 9 Vremenska napoved (ČLAN 2).
    // Aplikacija nima dostopa do zunanje vremenske storitve, zato napoved SIMULIRA:
    // za isti kraj in datum vedno vrne isto napoved (odvisno od letnega časa in lokacije).
    // Kasneje se lahko zamenja s pravo storitvijo (npr. Open-Meteo), ne da bi se spremenil API.
    public static class VremeService
    {
        // Povprečne dnevne temperature po mesecih (°C, približno za Slovenijo).
        private static readonly int[] PovprecjeMeseca = { 0, 2, 6, 11, 15, 19, 21, 20, 16, 11, 6, 1 };

        private static readonly string[] Opisi = { "jasno", "delno oblačno", "oblačno", "plohe", "dež", "nevihte" };

        public static VremenskaNapoved Napoved(KrajIzleta kraj, DateTime datum)
        {
            int seme = unchecked((int)(kraj.Latitude * 1000) * 31 + (int)(kraj.Longitude * 1000) * 17 + datum.Year * 400 + datum.DayOfYear);
            var nakljucno = new Random(seme);

            int osnova = PovprecjeMeseca[datum.Month - 1] - (int)Math.Round((kraj.Latitude - 46.0) * 2);
            int max = osnova + nakljucno.Next(2, 8);
            int min = osnova - nakljucno.Next(2, 8);
            int padavine = nakljucno.Next(0, 101);

            string opis = padavine switch
            {
                < 15 => Opisi[0],
                < 35 => Opisi[1],
                < 55 => Opisi[2],
                < 75 => Opisi[3],
                < 90 => Opisi[4],
                _ => Opisi[5]
            };
            if (max <= 1 && padavine >= 55)
            {
                opis = "sneg";
            }

            return new VremenskaNapoved
            {
                KrajId = kraj.Id,
                Kraj = kraj.Ime,
                Datum = datum.Date,
                TemperaturaMin = min,
                TemperaturaMax = max,
                VerjetnostPadavin = padavine,
                Opis = opis
            };
        }
    }
}
