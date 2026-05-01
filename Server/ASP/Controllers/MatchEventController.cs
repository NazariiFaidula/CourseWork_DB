using ADO.DTO;
using ADO.Models;
using ADO.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Controllers
{
	[Route("goalasso-football/matches/{matchId}")]
	[ApiController]
	public class MatchEventsController : Controller
	{
		private readonly EventsRepository _repo;

		public MatchEventsController(EventsRepository repo) => _repo = repo;

		[HttpGet("squad/{clubId}")]
		public async Task<IActionResult> GetSquad(int matchId, int clubId)
		{
			var squad = await _repo.GetSquadPlayersAsync(matchId, clubId);
			return Ok(squad);
		}

		[HttpPost("goals")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> AddGoal([FromBody] GoalCreateDTO dto)
		{
			var result = await _repo.AddGoalAsync(dto, dto.OccurredAt);
			if (result.ErrorMessage != null) return BadRequest(result.ErrorMessage);
			return Ok(new { message = result.Entity });
		}

		[HttpPost("cards")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> AddCard([FromBody] CardCreateDTO dto)
		{
			var result = await _repo.AddCardAsync(dto, dto.OccurredAt);
			if (result.ErrorMessage != null) return BadRequest(result.ErrorMessage);
			return Ok(new { message = result.Entity });
		}

		[HttpPost("substitutions")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> AddSubstitution([FromBody] SubstitutionCreateDTO dto)
		{
			var result = await _repo.AddSubstitutionAsync(dto, dto.OccurredAt);
			if (result.ErrorMessage != null) return BadRequest(result.ErrorMessage);
			return Ok(new { message = result.Entity });
		}

		[HttpGet("context")]
		public async Task<IActionResult> GetMatchContext(int matchId)
		{
			var context = await _repo.GetMatchContextAsync(matchId);
			if (context == null) return NotFound("Матч не знайдено");
			return Ok(context);
		}
	}
}