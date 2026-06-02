using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using HRIS.Data;
using HRIS.Model;



namespace VideoGameApi.Controllers

{
    [ApiController]
    [Route("api/[controller]")]
    public class VideoGameController : ControllerBase
    {
        private readonly VideoGameRepository _repo;

        public VideoGameController(VideoGameRepository repo)
        {
            _repo = repo;
        }

        [HttpGet("{id}")]
        public async Task<ActionResult> Get(int id)
        {
            var game = await _repo.GetByIdAsync(id);
            if (game == null) return NotFound();
            return Ok(game);
        }

        [HttpPost]
        public async Task<IActionResult> Post(VideoGame game)
        {
            await _repo.AddAsync(game);
            return Ok();
        }
    }
    /*
    [Route("api/[controller]")]
    [ApiController]
    public class VideoGameController(VideoGameDbContext context) : ControllerBase
    {
        private readonly VideoGameDbContext _context = context;
        //private readonly VideoGameRepository _repo = context;
        //public VideoGameController(VideoGameRepository repo)
        //{
        //    _repo = repo;
        //}

        [HttpGet]
        public async Task<ActionResult<List<VideoGame>>> GetVideoGames()
        {
            return Ok(await _context.VideoGames
                .Include(g => g.VideoGameDetails)
                .Include(g => g.Developer)
                .Include(g => g.Publisher)
                .Include(g => g.Genres)
                .ToListAsync());
        }

        //[HttpGet("{id}")]
        //public async Task<ActionResult<VideoGame>> GetVideoGameById(int id)
        //{
        //    var game = await _context.VideoGames
        //        .Include(g => g.VideoGameDetails)
        //        .Include(g => g.Developer)
        //        .Include(g => g.Publisher)
        //        .Include(g => g.Genres)
        //        .FirstOrDefaultAsync(g => g.Id == id);

        //    if (game == null) return NotFound();

        //    return Ok(game);
        //}


        [HttpGet("{id}")]
        public async Task<ActionResult<VideoGame>> Get(int id)
        {
            var game = await _context. .GetByIdAsync(id);
            if (game == null) return NotFound();
            return Ok(game);
        }



        //[HttpGet("{id}")]
        //public async Task<ActionResult<VideoGame>> GetVideoGameById(int id)
        //{
        //    var game = await _context.VideoGames
        //        .Where(g => g.Id == id)
        //        .Select(g => new
        //        {
        //            g.Id,
        //            Title = g.Title,
        //            DeveloperName = g.Developer != null ? g.Developer.Name : null,
        //            PublisherName = g.Publisher != null ? g.Publisher.Name : null,
        //            GenreName = g.Genres != null ? g.Genres.Name : null,
        //            GameDetails = g.VideoGameDetails,
        //        })
        //        .FirstOrDefaultAsync();

        //    if (game is null)
        //    {
        //        return NotFound();
        //    }

        //    return Ok(game);

        //}

        [HttpPost]
        public async Task<ActionResult<VideoGame>> AddVideoGame(VideoGame newGame)
        {
            if (newGame is null)
                return BadRequest();

            _context.VideoGames.Add(newGame);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetVideoGameById), new { id = newGame.Id }, newGame);
        }

        [HttpPut("{id}")]
        public async Task<IActionResult> UpdateVideoGame(int id, VideoGame updatedGame)
        {
            var game = await _context.VideoGames.FindAsync(id);
            if (game is null)
                return NotFound();

            game.Title = updatedGame.Title;
            game.Platform = updatedGame.Platform;
            game.Developer = updatedGame.Developer;
            game.Publisher = updatedGame.Publisher;

            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpDelete("{id}")]
        public async Task<IActionResult> DeleteVideoGame(int id)
        {
            var game = await _context.VideoGames.FindAsync(id);
            if (game is null)
                return NotFound();

            _context.VideoGames.Remove(game);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        // 
        // 
        // Developer - EndPoint
        [HttpGet("Developer/{Id}")]
        public async Task<ActionResult<Developer>> GetDeveloperById(int Id)
        {
            var game = await _context.Developer.FindAsync(Id);
            if (game is null)
                return NotFound();

            return Ok(game);
        }
 
        [HttpPost("PostDeveloper")] // Remove the {newGenre} from here
        public async Task<ActionResult<Developer>> AddDeveloper([FromBody] Developer newDeveloper)
        {
            _context.Developer.Add(newDeveloper);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetGenreById), new { id = newDeveloper.Id }, newDeveloper);
        }

        // 
        // 
        // Genres - EndPoint
        [HttpGet("Genre/{id}")]
        public async Task<ActionResult<Genre>> GetGenreById(int id)
        {
            var game = await _context.Genre.FindAsync(id);
            if (game is null)
                return NotFound();

            return Ok(game);
        }
        [HttpPost("PostGenre")] // Remove the {newGenre} from here
        public async Task<ActionResult<Genre>> AddGenre([FromBody] Genre newGenre)
        {
            _context.Genre.Add(newGenre);
            await _context.SaveChangesAsync();
            return CreatedAtAction(nameof(GetGenreById), new { id = newGenre.Id }, newGenre);
        }

        // 
        // 
        // Publishers - EndPoint
        [HttpGet("Publisher/{id}")]
        public async Task<ActionResult<Publisher>> GetPublisherId(int id)
        {
            var game = await _context.Publisher.FindAsync(id);
            if (game is null)
                return NotFound();

            return Ok(game);
        }
        [HttpPost ("PostPublisher")]
        public async Task<ActionResult<Publisher>> AddPublisher([FromBody] Publisher newPublisher)
        {
            if (newPublisher is null)
                return BadRequest();

            _context.Publisher.Add(newPublisher);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetVideoGameById), new { id = newPublisher.Id }, newPublisher);
        }


        // 
        // 
        // VideoGameDetails - EndPoint
        [HttpGet("VideoGameDetails/{id}")]
        public async Task<ActionResult<Publisher>> GetVideoGameDetails(int id)
        {
            var game = await _context.VideoGameDetails.FindAsync(id);
            if (game is null)
                return NotFound();

            return Ok(game);
        }
        [HttpPost("PostVideoGameDetails")]
        public async Task<ActionResult<Publisher>> AddVideoGameDetails([FromBody] VideoGameDetails newVideoGameDetails)
        {
            if (newVideoGameDetails is null)
                return BadRequest();
            _context.VideoGameDetails.Add(newVideoGameDetails);
            await _context.SaveChangesAsync();

            return CreatedAtAction(nameof(GetVideoGameById), new { id = newVideoGameDetails.Id }, newVideoGameDetails);
        }

    }
    */
}
