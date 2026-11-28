using Microsoft.AspNetCore.Mvc;
using PostsViews;
using TweetModels;
using PostsForms;
using TaskOption;
using Posts.Services;
using Library.Service.TaskServices;
using Library.Service.BackGroundService;
using CronModels;
using Cron.Services;
using Microsoft.AspNetCore.Authorization;
using UserViews;
using System.Security.Claims;

namespace Posts.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class PostsController : ControllerBase
    {
        private readonly PostsService _postsService;
        private readonly AppTaskService _tasks;
        private readonly BackGroundService _backgroundService;

        public PostsController(PostsService postsService, AppTaskService tasks, BackGroundService backgroundService)
        {
            _postsService = postsService;
            _tasks = tasks;
            _backgroundService = backgroundService;
        }

        [AllowAnonymous]
        [HttpGet("get_all_last_posts")]
        public async Task<ActionResult<List<TweetExtend>>> GetAllLastPosts(
            [FromQuery] DateTime time,
            [FromQuery] int maxElems)
        {
            return await _tasks.SingleTask(new SingleTaskOptions<List<TweetExtend>>
            {
                Task = () => _postsService.GetLastPosts(time, maxElems),
                ErrorMessage = "Errore nel recupero dei ultimi post",
            });
        }

        [AllowAnonymous]
        [HttpGet("get_profilo")]
        public async Task<ActionResult<Profilo>> GetProfiloById(
            [FromQuery] string idUtente,
            [FromQuery] int maxElems)
        {
            return await _tasks.MultiTask(new MultiTaskOptions<UserDto, List<Tweet>, Profilo>
            {
                Task1 = () => _postsService.GetUtenteById(idUtente),
                Task2 = () => _postsService.GetUserTweets(idUtente, maxElems),
                ResultFactory = (user, tweets) => new Profilo(
                    user,
                    tweets
                ),
                ErrorMessage = "Errore nel recupero del profilo",
            });
        }

        [Authorize]
        [HttpPost("post_tweet")]
        public async Task<ActionResult> PostTweet([FromBody] PostsUtenteForm postForm)
        {
            string? idUtente = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(idUtente) || postForm.idUtente != idUtente)
                return Forbid();

            ActionResult result = await _tasks.SqlFunc(new SqlTaskOptions
            {
                Sql = () => _postsService.AggungiTweet(postForm),
                ErrorMessage = "Errore nella creazione del tweet",
                SuccessMessage = "Tweet creato con successo"
            });

            if (result is OkObjectResult)
            {
                _backgroundService.FireAndForget(async sp =>
                {
                    CronService cronService = sp.GetRequiredService<CronService>();

                    await cronService.PostUtentiCron(
                        idUtente: postForm.idUtente,
                        notifica: NotificaUtente.AggiuntaTweet,
                        sezione: SezioneCron.Posts
                    );
                });
            }

            return result;
        }

        [Authorize]
        [HttpPost("update_tweet/{id}")]
        public async Task<ActionResult> UpdateTweet(
            [FromRoute] int id,
            [FromBody] PostsUtenteForm postForm)
        {
            string? idUtente = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(idUtente) || postForm.idUtente != idUtente)
                return Forbid();

            bool updated = await _postsService.AggiornaTweet(id, idUtente, postForm);
            return updated ? Ok() : NotFound();
        }

        [Authorize]
        [HttpDelete("delete_post/{id}")]
        public async Task<ActionResult> DeletePost([FromRoute] int id)
        {
            string? idUtente = User.FindFirstValue(ClaimTypes.NameIdentifier);
            if (string.IsNullOrEmpty(idUtente))
                return Forbid();

            bool deleted = await _postsService.Elimiweet(id, idUtente);
            return deleted ? Ok() : NotFound();
        }
    }
}
