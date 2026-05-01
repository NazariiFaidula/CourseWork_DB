using ADO.Models;
using ADO.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASP.Controllers
{
	[ApiController]
	[Route("goalasso-football/matches")]
	public class MatchController : Controller
	{
		MatchesRepository _matchesRepository;
		SquadsRepository _squadsRepository;
		PlayersRepository _playersRepository;

		public MatchController(MatchesRepository matchesRepository, SquadsRepository squadsRepository, PlayersRepository playersRepository)
		{
			_matchesRepository = matchesRepository;
			_squadsRepository = squadsRepository;
			_playersRepository = playersRepository;
		}


		[HttpGet("match-previews")]
		public async Task<IActionResult> GetMatchPreviews(
	[FromQuery] DateTime date,
	[FromQuery] MatchStatus? matchStatus,
	[FromQuery] int page = 1,
	[FromQuery] int pageSize = 20)
		{
			// Валідація вхідних даних для пагінації
			if (page < 1) page = 1;
			if (pageSize < 1 || pageSize > 100) pageSize = 20;

			DateTime startUtc = DateTime.SpecifyKind(date, DateTimeKind.Utc);
			DateTime endUtc = date.AddDays(1);

			// Отримуємо схему (http/https) та хост (localhost:7185 або домен)
			string scheme = Request.Scheme;
			string host = Request.Host.Value;

			// Передаємо нові параметри scheme та host у репозиторій
			Result<List<LeagueMatchPreviewDTO>> leagueMatchPreviews = await _matchesRepository.GetMatchPreviews(
				startUtc,
				endUtc,
				matchStatus,
				scheme,
				host,
				page,
				pageSize
			);

			if (leagueMatchPreviews.ErrorMessage != null)
			{
				return BadRequest(leagueMatchPreviews.ErrorMessage);
			}

			return Ok(leagueMatchPreviews.Entity);
		}

		[HttpGet]
		public async Task<IActionResult> GetMatchById([FromQuery] int matchId)
		{
			// Отримуємо схему (http/https) та хост для формування повних шляхів до фото
			string scheme = Request.Scheme;
			string host = Request.Host.Value;

			// Передаємо нові параметри в метод репозиторію
			Result<MatchDTO> match = await _matchesRepository.GetMatchById(matchId, scheme, host);

			if (match.ErrorMessage != null)
			{
				// Якщо матч не знайдено, краще повернути NotFound або BadRequest
				return NotFound(match.ErrorMessage);
			}

			return Ok(match.Entity);
		}

		[HttpGet("club-players/{clubId}")]
		public async Task<IActionResult> GetClubPlayers(int clubId)
		{
			var players = await _playersRepository.GetClubPlayers(clubId);
			return Ok(players);
		}

		[HttpGet("existing-squad/{matchId}/{clubId}")]
		public async Task<IActionResult> GetExistingSquad(int matchId, int clubId)
		{
			var squad = await _squadsRepository.GetExistingSquad(matchId, clubId);
			return Ok(squad);
		}

		[HttpPost("submit-squad")]
		[Authorize(Roles = "Coach")]
		public async Task<IActionResult> SubmitSquad([FromBody] SquadRequestDTO squad)
		{
			if (squad == null || !squad.Squad.Any())
				return BadRequest("Заявка не може бути порожньою");

			int matchId = squad.MatchId;
			int clubId = squad.ClubId;

			var result = await _squadsRepository.SaveSquad(matchId, clubId, squad.Squad);

			if (result.ErrorMessage == null)
				return Ok(new { message = "Заявку успішно збережено" });

			return StatusCode(500, result.ErrorMessage);
		}

		[HttpGet("pending-squads")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> GetPendingSquadRequests()
		{
			var requests = await _matchesRepository.GetPendingSquadRequestsAsync();
			return Ok(requests);
		}

		// POST: goalasso-football/matches/review-squads
		[HttpPost("review-squads")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> ReviewSquads([FromBody] List<PendingSquadRequestDTO> decisions)
		{
			if (decisions == null || decisions.Count == 0)
			{
				return BadRequest("Не передано жодних рішень для збереження.");
			}

			var success = await _matchesRepository.ReviewSquadRequestsAsync(decisions);

			if (success)
			{
				return Ok();
			}

			return StatusCode(500, "Виникла помилка при збереженні статусів заявок.");
		}

		[HttpPost("{matchId}/start")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> StartMatch(int matchId, [FromQuery] DateTime occurredAt)
		{
			// Якщо клієнт не надіслав час, можна за дефолтом взяти серверний, 
			// але ми домовилися використовувати клієнтський.
			var result = await _matchesRepository.StartMatchAsync(matchId, occurredAt);
			if (result.ErrorMessage != null) return BadRequest(result.ErrorMessage);
			return Ok(new { message = result.Entity });
		}

		[HttpPost("{matchId}/break")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> StartBreak(int matchId, [FromQuery] DateTime occurredAt)
		{
			var result = await _matchesRepository.StartBreakAsync(matchId, occurredAt);
			if (result.ErrorMessage != null) return BadRequest(result.ErrorMessage);
			return Ok(new { message = result.Entity });
		}

		[HttpPost("{matchId}/end")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> EndMatch(int matchId)
		{
			var result = await _matchesRepository.EndMatchAsync(matchId);
			if (result.ErrorMessage != null) return BadRequest(result.ErrorMessage);
			return Ok(new { message = result.Entity });
		}
	}
}
