using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using AdminModels;
using UserViews;
using UserForms;
using TaskOption;
using Library.Service.TaskServices;
using Library.Service.BackGroundService;
using Library.Service.TokenServices;
using CronModels;
using Cron.Services;
using Utenti.Services;

namespace Utenti.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class UtentiController : ControllerBase
    {
        private readonly UtentiService _utentiService;
        private readonly BackGroundService _backgroundService;
        private readonly AppTaskService _task;
        private readonly TokenService _tokenService;

        public UtentiController(
            UtentiService utentiService,
            AppTaskService task,
            BackGroundService backgroundService,
            TokenService tokenService)
        {
            _utentiService = utentiService;
            _task = task;
            _backgroundService = backgroundService;
            _tokenService = tokenService;
        }

        [AllowAnonymous]
        [HttpGet("get_all_utenti")]
        public async Task<ActionResult<List<UserParams>>> GetAllUtenti()
        {
            return await _task.SingleTask(
                new SingleTaskOptions<List<UserParams>>
                {
                    Task = _utentiService.GetAllUtenti,
                    ErrorMessage = "Errore recupero utenti"
                }
            );
        }

        [AllowAnonymous]
        [HttpPost("get_token")]
        public async Task<ActionResult<object>> GetToken(
            [FromBody] UserTokenForm tokenForm)
        {
            RuoloUtente? ruolo =
                await _utentiService.GetRuoloUtenteById(tokenForm.id);

            if (ruolo == null)
            {
                return Unauthorized();
            }

            string token =
                _tokenService.GenerateToken(tokenForm.id, ruolo.Value);

            return Ok(new
            {
                response = true,
                data = token
            });
        }

        [AllowAnonymous]
        [HttpPost("login")]
        public async Task<ActionResult<object>> Login(
            [FromBody] UserLoginForm loginForm)
        {
            UserDto? user = await _utentiService.GetUtenteByCredentials(
                loginForm.email,
                loginForm.password
            );

            if (user == null)
            {
                return Unauthorized(new ProblemDetails
                {
                    Title = "Credenziali non valide",
                    Detail = "Email o password errati",
                    Status = StatusCodes.Status401Unauthorized
                });
            }

            string token = _tokenService.GenerateToken(user);

            _backgroundService.FireAndForget(async sp =>
            {
                CronService cronService =
                    sp.GetRequiredService<CronService>();

                await cronService.PostUtentiCron(
                    idUtente: user.id,
                    notifica: NotificaUtente.LoginUtente,
                    sezione: SezioneCron.Profilo
                );
            });

            return Ok(new
            {
                user,
                token
            });
        }

        [AllowAnonymous]
        [HttpPost("post_utente")]
        public async Task<ActionResult> PostUser(
            [FromBody] UserPostForm userForm)
        {
            ActionResult result = await _task.SqlFunc(new SqlTaskOptions
            {
                Sql = () => _utentiService.AggiungiUtente(userForm),
                SuccessMessage = "Utente aggiunto con successo",
                ErrorMessage = "Errore creazione utente"
            });

            if (result is OkObjectResult)
            {
                _backgroundService.FireAndForget(async sp =>
                {
                    CronService cronService =
                        sp.GetRequiredService<CronService>();

                    await cronService.PostUtentiCron(
                        idUtente: userForm.username,
                        notifica: NotificaUtente.CreazioneUtente,
                        sezione: SezioneCron.Profilo
                    );
                });
            }

            return result;
        }

        [Authorize]
        [HttpPut("update_utente/{id}")]
        public async Task<ActionResult> UpdateUser(
            string id,
            [FromBody] UserDto userForm)
        {
            string? idUtente =
                User.FindFirstValue(
                    ClaimTypes.NameIdentifier
                );

            if (string.IsNullOrEmpty(idUtente) || idUtente != id || userForm.id != id)
            {
                return Forbid();
            }

            string? newPassword = userForm.credenziali.password;
            if (
                !string.IsNullOrEmpty(newPassword) &&
                (newPassword.Length < 12 || newPassword.Length > 128)
            )
            {
                return BadRequest(
                    "La password deve contenere tra 12 e 128 caratteri"
                );
            }

            return await _task.SqlFunc(
                new SqlTaskOptions
                {
                    Sql = () => _utentiService.AggiornaUtente(
                        idUtente,
                        userForm
                    ),
                    SuccessMessage = "Utente aggiornato con successo",
                    ErrorMessage = "Errore aggiornamento utente"
                }
            );
        }

        [Authorize(Roles = "admin,miciomane")]
        [HttpDelete("delete_utente/{id}")]
        public async Task<ActionResult> DeleteUser(
            string id)
        {
            return await _task.SqlFunc(
                new SqlTaskOptions
                {
                    Sql = () => _utentiService.EliminaUtente(id),
                    SuccessMessage = "Utente eliminato con successo",
                    ErrorMessage = "Errore eliminazione utente"
                }
            );
        }

        [Authorize(Roles = "miciomane")]
        [HttpPut("update_ruolo_admin/{idUtente}")]
        public async Task<ActionResult> UpdateRuoloAdmin(
            string idUtente,
            [FromBody] UserRuoloUpdateForm ruoloForm)
        {
            ActionResult result =
                await _task.SqlFunc(
                    new SqlTaskOptions
                    {
                        Sql = () => _utentiService.AggiornaRuoloAdmin(
                            idUtente,
                            ruoloForm
                        ),
                        SuccessMessage = "Ruolo aggiornato con successo",
                        ErrorMessage = "Errore aggiornamento ruolo"
                    }
                );

            if (result is OkObjectResult)
            {
                _backgroundService.FireAndForget(async sp =>
                {
                    CronService cronService =
                        sp.GetRequiredService<CronService>();

                    await cronService.PostUtentiCron(
                        idUtente: idUtente,
                        notifica: NotificaUtente.ModificaRuoloUtente,
                        sezione: SezioneCron.Admin,
                        dettaglio: ruoloForm.ruolo.ToString()
                    );
                });
            }

            return result;
        }
    }
}