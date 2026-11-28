using CronModels;
using Data.ApplicationDbContext;
using Library.Extensions.Enumeratore;
using Microsoft.EntityFrameworkCore;

namespace Cron.Services
{
    public class CronService
    {
        private readonly AppDbContext _context;

        public CronService(AppDbContext context)
        {
            _context = context;
        }

        public async Task<List<CronUtenti>> GetUtentiCron(
            string idUtente,
            int maxElems)
        {
            return await _context.CronUtenti
                .Where(cron => cron.idUtente == idUtente)
                .OrderByDescending((CronUtenti cron) => cron.created_at)
                .Take(maxElems)
                .ToListAsync();
        }

        public async Task PostUtentiCron(
            string idUtente,
            NotificaUtente notifica,
            SezioneCron sezione,
            string? dettaglio = null)
        {
            string sezioneString = sezione.GetNameEnum();
            string azione = notifica.ToAzione(dettaglio);

            await _context.Database.ExecuteSqlInterpolatedAsync(
                $@"
                    INSERT INTO crono_schema.cron_utenti 
                    (""idUtente"", azione, sezione, created_at)
                    VALUES 
                    ({idUtente}, {azione}, {sezioneString}, {DateTime.UtcNow})
                "
            );
        }
    }
}