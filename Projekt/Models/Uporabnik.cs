namespace Projekt.Models
{
    public class Uporabnik
    {
        public int Id { get; set; }
        public string Email { get; set; } = string.Empty;
        public string GesloHash { get; set; } = string.Empty;

        // Profil uporabnika (#2 Uredi profil)
        public string? Ime { get; set; }
        public string? SlikaUrl { get; set; }
    }
}
