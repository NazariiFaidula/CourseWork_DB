using ADO.Models;
using ADO.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASP.Controllers
{
	[ApiController]
	[Route("goalasso-football/stadiums")]
	public class StadiumController : Controller
	{
		private readonly StadiumsRepository _stadiumsRepository;

		public StadiumController(StadiumsRepository stadiumsRepository)
		{
			_stadiumsRepository = stadiumsRepository;
		}

		[HttpGet("previews")]
		public async Task<IActionResult> GetStadiumPreviews()
		{
			var result = await _stadiumsRepository.GetAllStadiums(true);
			return result.ErrorMessage != null ? Conflict(result.ErrorMessage) : Ok(result.Entity);
		}

		[HttpPost("create-stadium")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> CreateStadium([FromBody] StadiumCreateRequest request)
		{
			var result = await _stadiumsRepository.CreateStadium(new StadiumCreateDTO()
			{
				StadiumName = request.StadiumName,
				Capacity = request.Capacity,
				Country = request.Country,
				City = request.City,
			});
			return result.ErrorMessage != null ? Conflict(result.ErrorMessage) : Ok(result.Entity);
		}

		[HttpPut("update/{id}")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> UpdateStadium(int id, [FromBody] StadiumUpdateRequest request)
		{
			var result = await _stadiumsRepository.UpdateStadium(id, new StadiumUpdateDTO()
			{
				Name = request.Name,
				Capacity = request.Capacity
			});
			return result.ErrorMessage != null ? Conflict(result.ErrorMessage) : Ok(result.Entity);
		}

		[HttpDelete("delete/{id}")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> DeleteStadium(int id)
		{
			var result = await _stadiumsRepository.DeleteStadium(id);
			return result.ErrorMessage != null ? Conflict(result.ErrorMessage) : Ok(new { message = "Стадіон успішно видалено/деактивовано" });
		}

		[HttpGet("full-info")]
		public async Task<IActionResult> GetFullStadiumById([FromQuery] int stadiumId)
		{
			var result = await _stadiumsRepository.GetFullStadiumById(stadiumId);
			return result.ErrorMessage != null ? NotFound(result.ErrorMessage) : Ok(result.Entity);
		}
	}
}