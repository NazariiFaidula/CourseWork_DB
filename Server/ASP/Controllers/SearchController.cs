using ADO.DTO;
using ADO.Models;
using ADO.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASP.Controllers
{
	[ApiController]
	[Route("goalasso-football/search")]
	public class SearchController : Controller
	{
		private readonly SearchRepository _searchRepository;

		public SearchController(SearchRepository searchRepository)
		{
			_searchRepository = searchRepository;
		}

		[HttpGet]
		public Task<IActionResult> SearchEntities([FromQuery] string? searchName = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? entityType = null)
		{
			return ExecuteSearchAsync(
				(p, ps) => _searchRepository.GetEntitiesByName(searchName, Request.Scheme, Request.Host.Value, p, ps, entityType),
				page,
				pageSize);
		}

		[HttpGet("admin")]
		[Authorize(Roles = "Admin")]
		public Task<IActionResult> SearchAdminEntities([FromQuery] string? searchName = null, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string? entityType = null)
		{
			return ExecuteSearchAsync(
				(p, ps) => _searchRepository.GetAdminEntitiesByName(searchName, Request.Scheme, Request.Host.Value, p, ps, entityType),
				page,
				pageSize);
		}

		private async Task<IActionResult> ExecuteSearchAsync(
			Func<int, int, Task<Result<List<MainEntityDTO>>>> searchFunc,
			int page,
			int pageSize)
		{
			if (page < 1) page = 1;
			if (pageSize < 1 || pageSize > 100) pageSize = 20;

			Result<List<MainEntityDTO>> entities = await searchFunc(page, pageSize);

			if (entities.ErrorMessage != null)
			{
				return Conflict(entities.ErrorMessage);
			}

			return Ok(entities.Entity);
		}
	}
}
