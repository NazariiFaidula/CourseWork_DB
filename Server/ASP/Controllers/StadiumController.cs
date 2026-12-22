using ADO.DTO;
using ADO.Helpers;
using ADO.Repositories;
using ASP.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASP.Controllers
{
	[ApiController]
	[Route("goalasso-football/stadiums")]
	public class StadiumController : Controller
	{
		private readonly StadiumsRepository _stadiumsRepository;
		private readonly ClubsRepository _clubsRepository;
		private readonly MatchesRepository _matchesRepository;

		public StadiumController(
			StadiumsRepository stadiumsRepository,
			ClubsRepository clubsRepository,
			MatchesRepository matchesRepository)
		{
			_stadiumsRepository = stadiumsRepository;
			_clubsRepository = clubsRepository;
			_matchesRepository = matchesRepository;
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
			if (string.IsNullOrWhiteSpace(request.StadiumName) ||
				string.IsNullOrWhiteSpace(request.Country) ||
				string.IsNullOrWhiteSpace(request.City))
			{
				return Conflict("Назва, країна та місто стадіону не можуть бути порожніми");
			}

			string? nameError = InputValidationHelper.ValidateStadiumName(request.StadiumName);
			if (nameError != null) return Conflict(nameError);

			if (request.Capacity <= 0)
				return Conflict("Місткість стадіону має бути більше 0");

			try
			{
				var result = await _stadiumsRepository.CreateStadium(new StadiumCreateDTO
				{
					StadiumName = request.StadiumName.Trim(),
					Capacity = request.Capacity,
					Country = request.Country.Trim(),
					City = request.City.Trim(),
				});
				if (result.ErrorMessage != null) return Conflict(result.ErrorMessage);
				return Ok(new { message = "Стадіон успішно створено", stadiumId = result.Entity!.StadiumId });
			}
			catch (Exception ex)
			{
				return Conflict(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка створення стадіону"));
			}
		}

		[HttpPut("update/{id}")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> UpdateStadium(int id, [FromBody] StadiumUpdateRequest request)
		{
			if (string.IsNullOrWhiteSpace(request.Name))
			{
				return Conflict("Назва стадіону не може бути порожньою");
			}

			string? nameError = InputValidationHelper.ValidateStadiumName(request.Name);
			if (nameError != null) return Conflict(nameError);

			if (request.Capacity <= 0)
				return Conflict("Місткість стадіону має бути більше 0");

			try
			{
				var result = await _stadiumsRepository.UpdateStadium(id, new StadiumUpdateDTO
				{
					StadiumId = id,
					Name = request.Name.Trim(),
					Capacity = request.Capacity
				});
				if (result.ErrorMessage != null) return Conflict(result.ErrorMessage);
				return Ok(new { message = "Дані стадіону успішно оновлено", stadiumId = result.Entity!.StadiumId });
			}
			catch (Exception ex)
			{
				return Conflict(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка оновлення стадіону"));
			}
		}

		[HttpDelete("delete/{id}")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> DeleteStadium(int id)
		{
			try
			{
				var stadium = await _stadiumsRepository.GetById(id, activeOnly: true);
				if (stadium == null) return Conflict("Стадіон не знайдено");

				if (await _clubsRepository.IsStadiumUsedByActiveClub(id))
				{
					return Conflict("Неможливо видалити: стадіон належить одному з активних клубів");
				}

				var reasons = new List<string>();
				if (await _clubsRepository.HasAnyForStadium(id))
					reasons.Add("стадіон закріплений за деактивованим клубом в історії");
				if (await _matchesRepository.HasMatchesOnStadium(id))
					reasons.Add("на стадіоні є матчі (заплановані або завершені)");

				if (reasons.Count == 0)
				{
					await _stadiumsRepository.RemoveStadium(stadium);
					return Ok(new { deleted = true, message = "Стадіон успішно видалено" });
				}

				await _stadiumsRepository.SoftDeleteStadium(stadium);
				return Ok(new { deleted = false, message = $"Стадіон деактивовано. Причина: {string.Join("; ", reasons)}" });
			}
			catch (Exception ex)
			{
				return Conflict(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка при видаленні стадіону"));
			}
		}

		[HttpGet("full-info")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> GetFullStadiumById([FromQuery] int stadiumId)
		{
			var result = await _stadiumsRepository.GetFullStadiumById(stadiumId);
			return result.ErrorMessage != null ? NotFound(result.ErrorMessage) : Ok(result.Entity);
		}
	}
}
