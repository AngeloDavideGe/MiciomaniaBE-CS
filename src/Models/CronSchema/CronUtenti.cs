namespace CronModels
{
    public class CronUtenti
    {
        public int id { get; set; }
        public string idUtente { get; set; } = "";
        public string azione { get; set; } = "";
        public DateTime created_at { get; set; }
        public string sezione { get; set; } = "";
    }

    public enum SezioneCron
    {
        Manga,
        Posts,
        Admin,
        Games,
        Profilo,
        MangaParodia,
        CanzoneParodia,
        Interazioni
    }

    public enum NotificaUtente
    {
        LoginUtente,
        ModificaRuoloUtente,
        AggiuntaManga,
        AggiuntaTweet,
        AggiornamentoPunteggio,
        CreazioneUtente,
        AggiornamentoMangaPreferiti,
        InterazioneUtente
    }

    public static class NotificaUtenteExtensions
    {
        public static string ToAzione(this NotificaUtente notifica, string? dettaglio = null) =>
            notifica switch
            {
                NotificaUtente.LoginUtente => "Ha effettuato il Login",
                NotificaUtente.ModificaRuoloUtente =>
                    $"Ha aggiornato il suo ruolo in {RichiediDettaglio(dettaglio, notifica)}",
                NotificaUtente.AggiuntaManga => "Ha aggiunto un nuovo manga",
                NotificaUtente.AggiuntaTweet => "Ha aggiunto un nuovo post",
                NotificaUtente.AggiornamentoPunteggio =>
                    $"Ha ottenuto {RichiediDettaglio(dettaglio, notifica)} punti ai mini-giochi",
                NotificaUtente.CreazioneUtente => "Ha creato un nuovo account",
                NotificaUtente.AggiornamentoMangaPreferiti =>
                    "Ha aggiornato i suoi manga preferiti",
                NotificaUtente.InterazioneUtente =>
                    $"Ha interagito con {RichiediDettaglio(dettaglio, notifica)}",
                _ => throw new ArgumentOutOfRangeException(nameof(notifica), notifica, null)
            };

        private static string RichiediDettaglio(string? dettaglio, NotificaUtente notifica) =>
            dettaglio ?? throw new ArgumentException(
                $"Il dettaglio è obbligatorio per la notifica {notifica}.",
                nameof(dettaglio)
            );
    }
}
