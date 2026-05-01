using ADO.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASP.Controllers
{
	[ApiController]
	[Route("goalasso-football/statistics")]
	public class StatisticsController : ControllerBase
	{
		private readonly PlayerStatisticsRepository _repository;

		public StatisticsController(PlayerStatisticsRepository repository)
		{
			_repository = repository;
		}

		[HttpGet("club-analytics")]
		[Authorize(Roles = "Coach")]
		public async Task<IActionResult> GetClubAnalytics(
			[FromQuery] int clubId,
			[FromQuery] DateTime dateFrom,
			[FromQuery] DateTime dateTo)
		{
			// Обов'язково перетворюємо в UTC, якщо база даних використовує TIMESTAMPTZ
			var result = await _repository.GetClubAnalytics(clubId, dateFrom.ToUniversalTime(), dateTo.ToUniversalTime());

			if (result.ErrorMessage != null)
			{
				return BadRequest(result.ErrorMessage);
			}

			return Ok(result.Entity);
		}
	}
}