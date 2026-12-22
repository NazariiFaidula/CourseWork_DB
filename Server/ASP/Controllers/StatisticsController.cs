using ADO.Repositories;
using ASP.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASP.Controllers
{
	[ApiController]
	[Route("goalasso-football/statistics")]
	public class StatisticsController : ControllerBase
	{
		private readonly PlayerStatisticsRepository _repository;
		private readonly DomainHelper _domainHelper;

		public StatisticsController(PlayerStatisticsRepository repository, DomainHelper domainHelper)
		{
			_repository = repository;
			_domainHelper = domainHelper;
		}

		[HttpGet("club-analytics")]
		[Authorize(Roles = "Coach")]
		public async Task<IActionResult> GetClubAnalytics(
			[FromQuery] int clubId,
			[FromQuery] DateTime dateFrom,
			[FromQuery] DateTime dateTo)
		{
			var (_, coachClub, authError) = await _domainHelper.GetAuthenticatedCoachAndClubAsync(User);
			if (authError != null) return StatusCode(403, authError);

			if (coachClub!.ClubId != clubId)
			{
				return StatusCode(403, "Доступ дозволено лише для аналітики власного активного клубу");
			}

			var result = await _repository.GetClubAnalytics(clubId, dateFrom.ToUniversalTime(), dateTo.ToUniversalTime());

			if (result.ErrorMessage != null)
			{
				return BadRequest(result.ErrorMessage);
			}

			return Ok(result.Entity);
		}
	}
}