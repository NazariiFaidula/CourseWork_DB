using ADO.Models;
using ADO.Repositories;
using ASP; // Назва простору імен ваших Request-класів
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ADO.Controllers
{
	[ApiController]
	[Route("goalasso-football/leagues")]
	public class LeaguesController : ControllerBase
	{
		private readonly LeaguesRepository _leaguesRepository;

		public LeaguesController(LeaguesRepository leaguesRepository)
		{
			_leaguesRepository = leaguesRepository;
		}

		[HttpGet]
		public async Task<IActionResult> GetLeagueById([FromQuery] int leagueId)
		{
			// Передаємо scheme та host для формування URL фотографії
			var result = await _leaguesRepository.GetLeagueById(leagueId, Request.Scheme, Request.Host.Value);
			return result.ErrorMessage != null ? NotFound(result.ErrorMessage) : Ok(result.Entity);
		}

		// КРОК 2: Генерація чернетки розкладу (без запису в БД)
		[HttpPost("generate-draft-schedule")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> GenerateDraft([FromBody] LeagueGenerateRequest request)
		{
			var result = await _leaguesRepository.GenerateOptimalSchedule(
				request.LeagueName,
				request.StartDate,
				request.EndDate,
				request.ClubIds
			);

			if (result.ErrorMessage == null)
				return Ok(result.Entity); // Повертає List<ProposedMatchDTO>

			return BadRequest(result.ErrorMessage);
		}

		// КРОК 5-6: Фінальне створення ліги
		[HttpPost("finalize-create-league")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> FinalizeCreate([FromBody] LeagueCreateRequest request)
		{
			if (request == null || request.ApprovedMatches == null || request.ApprovedMatches.Count == 0)
				return BadRequest("Розклад не може бути порожнім.");

			foreach (var match in request.ApprovedMatches)
			{
				match.MatchDate = match.MatchDate.ToUniversalTime();
			}
			var dto = new LeagueCreateDTO
			{
				LeagueName = request.LeagueName,
				StartDate = DateOnly.FromDateTime(request.StartDate),
				EndDate = DateOnly.FromDateTime(request.EndDate),
				ClubIds = request.ClubIds,
				ApprovedMatches = request.ApprovedMatches.Select(m => new ProposedMatchDTO
				{
					HomeClubId = m.HomeClubId,
					HomeClubName = m.HomeClubName,
					AwayClubId = m.AwayClubId,
					AwayClubName = m.AwayClubName,
					StadiumId = m.StadiumId,
					Round = m.Round,
					MatchDate = m.MatchDate.Kind == DateTimeKind.Utc
						? m.MatchDate
						: DateTime.SpecifyKind(m.MatchDate, DateTimeKind.Utc)
				}).ToList()
			};

			var result = await _leaguesRepository.CreateLeagueWithSchedule(dto);

			if (result.ErrorMessage == null)
				return Ok(new { message = "Лігу та розклад успішно створено" });

			return BadRequest(result.ErrorMessage);
		}

		[HttpPut("update")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> UpdateName([FromBody] LeagueUpdateRequest request)
		{
			var result = await _leaguesRepository.UpdateLeagueName(request.LeagueId, request.Name);
			if (result.ErrorMessage == null) return Ok(result.Entity);
			return BadRequest(result.ErrorMessage);
		}

		[HttpDelete("deactivate/{id}")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> Delete(int id)
		{
			var result = await _leaguesRepository.DeleteLeague(id);
			if (result.ErrorMessage == null) return Ok();
			return BadRequest(result.ErrorMessage);
		}

		[HttpGet("full-info")]
		public async Task<IActionResult> GetFullLeagueById([FromQuery] int leagueId)
		{
			var result = await _leaguesRepository.GetFullLeagueById(leagueId);
			return result.ErrorMessage != null ? NotFound(result.ErrorMessage) : Ok(result.Entity);
		}
	}
}