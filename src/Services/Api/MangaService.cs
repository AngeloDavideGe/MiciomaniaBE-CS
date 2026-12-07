using IndyLibrary.Service.CacheService;
using Data.ApplicationDbContext;
using MangaModels;
using MangaUtenteModels;
using MangaViews;
using Microsoft.EntityFrameworkCore;
using TaskOption;
using MangaMiciomaniaModels;
using CanzoniModels;

namespace Manga.Services
{
    public class MangaService
    {
        private readonly AppDbContext _context;
        private readonly IDbContextFactory<AppDbContext> _contextFactory;
        private readonly CacheService _cacheService;

        public MangaService(
            AppDbContext context,
            IDbContextFactory<AppDbContext> contextFactory,
            CacheService cacheService)
        {
            _context = context;
            _contextFactory = contextFactory;
            _cacheService = cacheService;
        }

        public async Task<MangaUtenteGet> GetMangaUtente(string idUtente)
        {
            await using var context = _contextFactory.CreateDbContext();

            if (string.IsNullOrEmpty(idUtente))
            {
                return new MangaUtenteGet("", "", "", "", "");
            }

            return await context.MangaUtenti
                .Where((MangaUtente m) => m.idUtente == idUtente)
                .Select((MangaUtente m) => new MangaUtenteGet(m.mangaPreferito, m.mangaMicioPreferito, m.canzonimicio, m.mangaLeggendo, m.mangaMicioLeggendo))
                .FirstOrDefaultAsync()
                .ContinueWith((Task<MangaUtenteGet?> task) => task.Result ?? new MangaUtenteGet("", "", "", "", ""));
        }

        public async Task<List<MangaClass>> GetAllMangaCache()
        {
            await using var context = _contextFactory.CreateDbContext();

            return await _cacheService.GetOrCreate(new CacheOptions<List<MangaClass>>
            {
                Task = () => context.ListaManga.ToListAsync(),
                CacheKey = CacheKey.AllManga,
                DurataCache = TimeSpan.FromHours(2)
            });
        }

        public async Task<List<MangaMiciomania>> GetAllMangaMiciomaniaCache()
        {
            await using var context = _contextFactory.CreateDbContext();

            return await _cacheService.GetOrCreate(new CacheOptions<List<MangaMiciomania>>
            {
                Task = () => context.MangaMiciomania.ToListAsync(),
                CacheKey = CacheKey.AllMangaMiciomania,
                DurataCache = TimeSpan.FromHours(2)
            });
        }

        public async Task<List<CanzoniMiciomania>> GetAllCanzoniMiciomaniaCache()
        {
            await using var context = _contextFactory.CreateDbContext();

            return await _cacheService.GetOrCreate(new CacheOptions<List<CanzoniMiciomania>>
            {
                Task = () => context.CanzoniMiciomania.ToListAsync(),
                CacheKey = CacheKey.AllCanzoniMiciomania,
                DurataCache = TimeSpan.FromHours(2)
            });
        }

        public Task AggiungiManga(MangaClass mangaForm)
        {
            var newManga = new MangaClass
            {
                nome = mangaForm.nome,
                autore = mangaForm.autore,
                genere = mangaForm.genere,
                copertina = mangaForm.copertina,
                path = mangaForm.path,
                completato = mangaForm.completato,
                capitoli = mangaForm.capitoli
            };

            _context.ListaManga.Add(newManga);
            return _context.SaveChangesAsync();
        }

        public async Task UpsertManga(string idUtente, MangaUtenteGet nuoviManga)
        {
            MangaUtente? mangaUtente = await _context.MangaUtenti
                .FirstOrDefaultAsync(mu => mu.idUtente == idUtente);

            if (mangaUtente == null)
            {
                mangaUtente = new MangaUtente
                {
                    idUtente = idUtente,
                    mangaPreferito = nuoviManga.mangaPreferito,
                    mangaMicioPreferito = nuoviManga.mangaMicioPreferito,
                    canzonimicio = nuoviManga.canzonimicio,
                    mangaLeggendo = nuoviManga.mangaLeggendo,
                    mangaMicioLeggendo = nuoviManga.mangaMicioLeggendo
                };
                _context.MangaUtenti.Add(mangaUtente);
            }
            else
            {
                mangaUtente.mangaPreferito = nuoviManga.mangaPreferito ?? mangaUtente.mangaPreferito;
                mangaUtente.mangaMicioPreferito = nuoviManga.mangaMicioPreferito ?? mangaUtente.mangaMicioPreferito;
                mangaUtente.canzonimicio = nuoviManga.canzonimicio ?? mangaUtente.canzonimicio;
                mangaUtente.mangaLeggendo = nuoviManga.mangaLeggendo ?? mangaUtente.mangaLeggendo;
                mangaUtente.mangaMicioLeggendo = nuoviManga.mangaMicioLeggendo ?? mangaUtente.mangaMicioLeggendo;

                _context.MangaUtenti.Update(mangaUtente);
            }

            await _context.SaveChangesAsync();
        }
    }
}