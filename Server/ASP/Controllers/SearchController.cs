using ADO.DTO;
using ADO.Models;
using ADO.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace ASP.Controllers
{
	[ApiController]
	[Route("goalasso-football/search")]
	public class SearchController : Controller
	{
		SearchRepository _searchRepository;

		public SearchController(SearchRepository searchRepository)
		{
			_searchRepository = searchRepository;
		}


		[HttpGet]
		public async Task<IActionResult> SearchEntities([FromQuery] string? searchName = null, [FromQuery] int page = 1,[FromQuery] int pageSize = 20)
		{
			// Базова валідація параметрів пагінації
			if (page < 1) page = 1;
			if (pageSize < 1 || pageSize > 100) pageSize = 20;

			// Передаємо параметри в репозиторій
			Result<List<MainEntityDTO>> entities = await _searchRepository.GetEntitiesByName(
				searchName,
				Request.Scheme,
				Request.Host.Value,
				page,
				pageSize
			);

			if (entities.ErrorMessage != null)
			{
				return Conflict(entities.ErrorMessage);
			}

			return Ok(entities.Entity);
		}
	}
}
