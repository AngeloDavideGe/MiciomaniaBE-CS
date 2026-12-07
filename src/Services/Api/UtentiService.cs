using System.Text.Json;
using AdminModels;
using IndyLibrary.Service.CacheService;
using IndyLibrary.Security.Password;
using Data.ApplicationDbContext;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TaskOption;
using UserForms;
using UserModels;
using UserViews;

namespace Utenti.Services
{
    public enum PasswordUpdateResult
    {
        Updated,
        CurrentPasswordIncorrect,
        NewPasswordMatchesCurrent,
        UserNotFound
    }

    public class UtentiService
    {
        private readonly AppDbContext _context;
        private readonly CacheService _cache;

        public UtentiService(
            AppDbContext context,
            CacheService cache)
        {
            _context = context;
            _cache = cache;
        }

        public Task<List<UserParams>> GetAllUtenti()
        {
            return _cache.GetOrCreate(new CacheOptions<List<UserParams>>
            {
                CacheKey = CacheKey.UtentiCache,
                DurataCache = TimeSpan.FromHours(2),
                Task = async () =>
                {
                    List<UserParams> utenti = await _context.Users
                        .Join(
                            _context.Admins,
                            (User u) => u.id,
                            (Admin a) => a.idUtente,
                            (User u, Admin a) => new UserParams
                            {
                                id = u.id,
                                nome = u.nome,
                                profilePic = u.profilePic,
                                ruolo = a.ruolo
                            }
                        )
                        .ToListAsync();

                    // foreach (UserParams utente in utenti)
                    // {
                    //     utente.permessi = PermessiUtente.ForRole(utente.ruolo);
                    // }

                    return utenti;
                }
            });
        }

        public async Task<UserDto?> GetUtenteByCredentials(string email, string password)
        {
            User? account = await _context.Users
                .FirstOrDefaultAsync(user => user.email == email);

            if (account == null)
            {
                return null;
            }

            return await (
                from u in _context.Users
                where u.id == account.id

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
                        ruolo = admin != null ? admin.ruolo : RuoloUtente.User,
                        permessi = PermessiUtente.ForRole(
                            admin != null ? admin.ruolo : RuoloUtente.User
                        )
                    },
                    credenziali = new CredenzialiDto
                    {
                        nome = u.nome,
                        email = u.email,
                        password = "",
                        profilePic = u.profilePic,
                    },
                    profile = new ProfileDto
                    {
                        bio = u.bio,
                        compleanno = u.compleanno,
                        social = FormatSocial(u.social)
                    },
                    iscrizione = new IscrizioneDto
                    {
                        squadra = giocatore != null ? giocatore.squadra : null,
                        provincia = u.provincia,
                        punteggio = giocatore != null ? giocatore.punteggio : null
                    }
                }
            ).FirstOrDefaultAsync();
        }

        public Task<RuoloUtente?> GetRuoloUtenteById(string id)
        {
            return (
                from user in _context.Users
                where user.id == id

                join admin in _context.Admins
                    on user.id equals admin.idUtente into adminGroup
                from admin in adminGroup.DefaultIfEmpty()

                select (RuoloUtente?)(
                    admin != null ? admin.ruolo : RuoloUtente.User
                )
            ).FirstOrDefaultAsync();
        }

        public Task AggiungiUtente(UserPostForm userForm)
        {
            if (
                userForm.password.Length < 12 ||
                userForm.password.Length > 128
            )
            {
                throw new ArgumentException(
                    "La password deve contenere tra 12 e 128 caratteri",
                    nameof(userForm)
                );
            }

            return _context.Database.ExecuteSqlRawAsync(
                "SELECT utenti_schema.create_user_complete({0}, {1}, {2}, {3})",
                userForm.username,
                userForm.nome,
                userForm.email,
                PasswordHasher.Hash(userForm.password)
            );
        }

        public async Task AggiornaUtente(string id, UserDto userForm)
        {
            User? currentUser = await _context.Users
                .FirstOrDefaultAsync(user => user.id == id);

            if (currentUser == null)
                throw new InvalidOperationException("Utente non trovato");

            var compleannoParam = new NpgsqlParameter(
                "compleanno",
                NpgsqlTypes.NpgsqlDbType.Timestamp
            )
            {
                Value = DateTime.SpecifyKind(userForm.profile.compleanno ?? DateTime.MinValue, DateTimeKind.Unspecified)
            };

            await _context.Database.ExecuteSqlInterpolatedAsync(
                $@"SELECT utenti_schema.update_user_complete(
                    {id},
                    {userForm.credenziali.nome},
                    {userForm.credenziali.email},
                    {userForm.credenziali.profilePic},
                    {userForm.iscrizione.provincia},
                    {userForm.profile.bio},
                    {userForm.iscrizione.squadra},
                    {compleannoParam},
                    {JsonSerializer.Serialize(userForm.profile.social)}
                )"
            );
        }

        public async Task<PasswordUpdateResult> UpdatePassword(
            string id,
            ChangePasswordForm passwordForm)
        {
            User? user = await _context.Users
                .FirstOrDefaultAsync(user => user.id == id);

            if (user == null)
                return PasswordUpdateResult.UserNotFound;

            if (!PasswordHasher.Verify(passwordForm.oldPassword, user.password))
                return PasswordUpdateResult.CurrentPasswordIncorrect;

            if (PasswordHasher.Verify(passwordForm.newPassword, user.password))
                return PasswordUpdateResult.NewPasswordMatchesCurrent;

            user.password = PasswordHasher.Hash(passwordForm.newPassword);
            await _context.SaveChangesAsync();

            return PasswordUpdateResult.Updated;
        }

        public Task EliminaUtente(string id)
        {
            return _context.Database.ExecuteSqlInterpolatedAsync(
                $"SELECT utenti_schema.delete_user({id})"
            );
        }

        public async Task AggiornaRuoloAdmin(string idUtente, UserRuoloUpdateForm ruolo)
        {
            Task task1 = _context.Database.ExecuteSqlInterpolatedAsync(
                $@"UPDATE utenti_schema.admin 
                SET ruolo = {ruolo.ruolo.ToDatabaseValue()}
                WHERE ""idUtente"" = {idUtente};"
            );

            Task task2 = _cache.UpdateCache(
                new CacheUpdate<List<UserParams>>
                {
                    CacheKey = CacheKey.UtentiCache,
                    DurataCache = TimeSpan.FromHours(2),
                    Task = (List<UserParams> utenti) =>
                    {
                        UserParams? utente = utenti.FirstOrDefault(u => u.id == idUtente);
                        if (utente != null)
                        {
                            utente.ruolo = ruolo.ruolo;
                            // utente.permessi = PermessiUtente.ForRole(ruolo.ruolo);
                        }

                        return Task.FromResult(utenti);
                    }
                }
            );

            await Task.WhenAll(task1, task2);
        }

        private static Dictionary<string, string>? FormatSocial(JsonElement? socialElement)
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