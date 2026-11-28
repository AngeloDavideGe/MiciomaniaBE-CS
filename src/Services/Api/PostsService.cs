using System.Text.Json;
using AdminModels;
using Data.ApplicationDbContext;
using Microsoft.EntityFrameworkCore;
using PostsForms;
using PostsViews;
using TweetModels;
using UserModels;
using UserViews;

namespace Posts.Services
{
    public class PostsService
    {
        private readonly AppDbContext _context;
        private readonly IDbContextFactory<AppDbContext> _contextFactory;

        public PostsService(
            AppDbContext context,
            IDbContextFactory<AppDbContext> contextFactory)
        {
            _context = context;
            _contextFactory = contextFactory;
        }

        public async Task<UserDto> GetUtenteById(string id)
        {
            return await (
                from u in _context.Users
                where u.id == id

                join a in _context.Admins
                    on u.id equals a.idUtente into adminGroup
                from admin in adminGroup.DefaultIfEmpty()

                join g in _context.Giocatori
                    on u.id equals g.idUtente into giocatoreGroup
                from giocatore in giocatoreGroup.DefaultIfEmpty()

                select new UserDto
                {
                    id = u.id,

                    admin = new AdminDto
                    {
                        ruolo = admin != null
                            ? admin.ruolo
                            : RuoloUtente.User,

                        permessi = PermessiUtente.ForRole(
                            admin != null ? admin.ruolo : RuoloUtente.User
                        )
                    },
                    credenziali = new CredenzialiDto
                    {
                        nome = u.nome,
                        email = "",
                        profilePic = u.profilePic
                    },
                    profile = new ProfileDto
                    {
                        bio = u.bio,
                        compleanno = u.compleanno,
                        social = FormatSocial(u.social)
                    },
                    iscrizione = new IscrizioneDto
                    {
                        squadra = giocatore != null
                            ? giocatore.squadra
                            : null,

                        provincia = u.provincia,
                        punteggio = giocatore != null
                            ? giocatore.punteggio
                            : null
                    }
                }
            ).FirstOrDefaultAsync() ?? throw new Exception("Utente non trovato");
        }

        public async Task<List<Tweet>> GetUserTweets(string idUtente, int maxElems)
        {
            await using var context = _contextFactory.CreateDbContext();

            return await context.Tweets
                .Where((Tweet t) => t.idUtente == idUtente)
                .OrderByDescending((Tweet t) => t.dataCreazione)
                .Take(maxElems)
                .ToListAsync();
        }

        public Task<List<TweetExtend>> GetLastPosts(DateTime time, int maxElems)
        {
            return _context.Tweets
                .Where((Tweet tweet) => tweet.dataCreazione > time)
                .Join(
                    _context.Users,
                    (Tweet tweet) => tweet.idUtente,
                    (User user) => user.id,
                    (Tweet tweet, User user) => new TweetExtend
                    {
                        id = tweet.id,
                        dataCreazione = tweet.dataCreazione,
                        testo = tweet.testo,
                        idUtente = tweet.idUtente,
                        immaginePost = tweet.immaginePost,
                        userProfilePic = user.profilePic,
                        userName = user.nome
                    }
                )
                .Take(maxElems)
                .ToListAsync();
        }

        public Task AggungiTweet(PostsUtenteForm postForm)
        {
            Tweet newTweet = new Tweet
            {
                dataCreazione = DateTime.UtcNow,
                testo = postForm.testo,
                idUtente = postForm.idUtente,
                immaginePost = postForm.immaginePost
            };
            _context.Tweets.Add(newTweet);
            return _context.SaveChangesAsync();
        }

        public async Task<bool> AggiornaTweet(
            int id,
            string idUtente,
            PostsUtenteForm postForm)
        {
            Tweet? tweet = await _context.Tweets
                .FirstOrDefaultAsync(t => t.id == id && t.idUtente == idUtente);

            if (tweet == null)
                return false;

            tweet.dataCreazione = DateTime.UtcNow;
            tweet.testo = postForm.testo;
            tweet.idUtente = postForm.idUtente;
            tweet.immaginePost = postForm.immaginePost;

            _context.Tweets.Update(tweet);
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<bool> Elimiweet(int id, string idUtente)
        {
            Tweet? tweet = await _context.Tweets
                .FirstOrDefaultAsync(t => t.id == id && t.idUtente == idUtente);

            if (tweet == null)
                return false;

            _context.Tweets.Remove(tweet);
            await _context.SaveChangesAsync();
            return true;
        }

        // -----------------------------------------------------------------------
        public static Dictionary<string, string>? FormatSocial(JsonElement? socialElement)
        {
            if (socialElement == null || !socialElement.HasValue || socialElement.Value.ValueKind == JsonValueKind.Null)
            {
                return null;
            }

            try
            {
                return JsonSerializer.Deserialize<Dictionary<string, string>>(socialElement.Value);
            }
            catch
            {
                return null;
            }
        }
    }
}
