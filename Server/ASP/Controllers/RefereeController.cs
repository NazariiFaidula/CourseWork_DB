using ADO.DTO;
using ADO.Helpers;
using ADO.Repositories;
using ASP.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASP.Controllers
{
	[ApiController]
	[Route("goalasso-football/referees")]
	public class RefereeController : Controller
	{
		private readonly RefereesRepository _refereesRepository;
		private readonly MatchesRepository _matchesRepository;

		public RefereeController(
			RefereesRepository refereesRepository,
			MatchesRepository matchesRepository)
		{
			_refereesRepository = refereesRepository;
			_matchesRepository = matchesRepository;
		}

		[HttpPost("create-referee")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> CreateReferee([FromBody] RefereeCreateRequest request)
		{
			if (string.IsNullOrWhiteSpace(request.FullName) || string.IsNullOrWhiteSpace(request.Country))
			{
				return Conflict("ПІБ та країна судді не можуть бути порожніми");
			}

			string? nameError = InputValidationHelper.ValidatePersonName(
				request.FullName,
				"ПІБ судді не може бути порожнім",
				"Довжина ПІБ судді має бути від 3 до 50 символів",
				"ПІБ судді введено некоректно (латиниця та цифри заборонені)");
			if (nameError != null) return Conflict(nameError);

			try
			{
				var result = await _refereesRepository.CreateReferee(new RefereeCreateDTO
				{
					FullName = request.FullName.Trim(),
					Country = request.Country.Trim()
				});

				if (result.ErrorMessage != null) return Conflict(result.ErrorMessage);
				return Ok(new { message = "Суддю успішно створено", refereeId = result.Entity!.RefereeId });
			}
			catch (Exception ex)
			{
				return Conflict(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка створення судді"));
			}
		}

		[HttpPut("update/{id}")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> UpdateReferee(int id, [FromBody] RefereeUpdateRequest request)
		{
			if (string.IsNullOrWhiteSpace(request.FullName) || string.IsNullOrWhiteSpace(request.Country))
			{
				return Conflict("ПІБ та країна судді не можуть бути порожніми");
			}

			string? nameError = InputValidationHelper.ValidatePersonName(
				request.FullName,
				"ПІБ судді не може бути порожнім",
				"Довжина ПІБ судді має бути від 3 до 50 символів",
				"ПІБ судді введено некоректно (латиниця та цифри заборонені)");
			if (nameError != null) return Conflict(nameError);

			try
			{
				var result = await _refereesRepository.UpdateReferee(id, new RefereeUpdateDTO
				{
					RefereeId = id,
					FullName = request.FullName.Trim(),
					Country = request.Country.Trim()
				});

				if (result.ErrorMessage != null) return Conflict(result.ErrorMessage);
				return Ok(new { message = "Дані судді успішно оновлено", refereeId = result.Entity!.RefereeId });
			}
			catch (Exception ex)
			{
				return Conflict(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка оновлення судді"));
			}
		}

		[HttpDelete("delete/{id}")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> DeleteReferee(int id)
		{
			try
			{
				var referee = await _refereesRepository.GetById(id, activeOnly: true);
				if (referee == null) return Conflict("Суддю не знайдено або його вже деактивовано");

				if (await _matchesRepository.HasMatchesForReferee(id))
				{
					await _refereesRepository.SoftDeleteReferee(referee);
					return Ok(new { deleted = false, message = "Суддю деактивовано. Причина: суддя закріплений за матчами (запланованими або завершеними)" });
				}

				await _refereesRepository.RemoveReferee(referee);
				return Ok(new { deleted = true, message = "Суддю успішно видалено" });
			}
			catch (Exception ex)
			{
				return Conflict(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка при видаленні судді"));
			}
		}

		[HttpGet("full-info")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> GetFullRefereeById([FromQuery] int refereeId)
		{
			var result = await _refereesRepository.GetFullRefereeById(refereeId);
			return result.ErrorMessage != null ? NotFound(result.ErrorMessage) : Ok(result.Entity);
		}
	}
}
