using ADO.DTO;
using ADO.Helpers;
using ADO.Models;
using ADO.Repositories;
using ASP.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace ASP.Controllers
{
	[ApiController]
	[Route("goalasso-football/coaches")]
	public class CoachController : Controller
	{
		private readonly PostgresContext _context;
		private readonly CoachesRepository _coachesRepository;
		private readonly AccountsRepository _accountsRepository;
		private readonly ClubsRepository _clubsRepository;
		private readonly MatchesRepository _matchesRepository;

		public CoachController(
			PostgresContext context,
			CoachesRepository coachesRepository,
			AccountsRepository accountsRepository,
			ClubsRepository clubsRepository,
			MatchesRepository matchesRepository)
		{
			_context = context;
			_coachesRepository = coachesRepository;
			_accountsRepository = accountsRepository;
			_clubsRepository = clubsRepository;
			_matchesRepository = matchesRepository;
		}

		[HttpGet("previews")]
		public async Task<IActionResult> GetCoachPreviews()
		{
			var coaches = await _coachesRepository.GetAllCoaches(true);
			var accountIds = coaches.Where(c => c.AccountId.HasValue).Select(c => c.AccountId!.Value);
			var accounts = await _accountsRepository.GetByIds(accountIds);

			var result = coaches.Select(c =>
			{
				string emailSuffix = c.AccountId.HasValue && accounts.TryGetValue(c.AccountId.Value, out var acc)
					? $" ({acc.Email})"
					: string.Empty;

				return new CoachDTO
				{
					CoachId = c.CoachId,
					CoachName = c.Name + emailSuffix
				};
			}).ToList();

			return Ok(result);
		}

		[HttpGet("full-info")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> GetFullCoachById([FromQuery] int coachId)
		{
			var coach = await _coachesRepository.GetById(coachId, activeOnly: true);
			if (coach == null)
			{
				return NotFound("Тренера не знайдено");
			}

			Account? account = coach.AccountId.HasValue
				? await _accountsRepository.GetById(coach.AccountId.Value)
				: null;

			return Ok(new CoachUpdateDTO
			{
				CoachId = coach.CoachId,
				Name = coach.Name,
				Email = account?.Email
			});
		}

		[HttpPost("create-coach")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> CreateCoach([FromBody] CoachCreateRequest request)
		{
			if (string.IsNullOrWhiteSpace(request.Name) ||
				string.IsNullOrWhiteSpace(request.Email) ||
				string.IsNullOrWhiteSpace(request.Password))
			{
				return Conflict("Ім'я, Email та пароль тренера не можуть бути порожніми");
			}

			string? nameError = InputValidationHelper.ValidatePersonName(
				request.Name,
				"Ім'я тренера не може бути порожнім",
				"Довжина ПІБ тренера має бути від 3 до 50 символів",
				"Ім'я тренера введено некоректно (латиниця та цифри заборонені)");
			if (nameError != null) return Conflict(nameError);

			string? emailError = InputValidationHelper.ValidateEmail(request.Email);
			if (emailError != null) return Conflict(emailError);

			string? passwordError = InputValidationHelper.ValidatePassword(request.Password);
			if (passwordError != null) return Conflict(passwordError);

			await using var transaction = await _context.Database.BeginTransactionAsync();
			try
			{
				var accountResult = await _accountsRepository.CreateAccount(request.Email.Trim(), request.Password, AccountType.Coach);
				if (accountResult.ErrorMessage != null)
				{
					await transaction.RollbackAsync();
					return Conflict(accountResult.ErrorMessage);
				}

				var coachResult = await _coachesRepository.CreateCoach(request.Name.Trim(), accountResult.Entity!.AccountId);
				if (coachResult.ErrorMessage != null)
				{
					await transaction.RollbackAsync();
					return Conflict(coachResult.ErrorMessage);
				}

				await transaction.CommitAsync();
				return Ok(new { message = "Тренера успішно створено", coachId = coachResult.Entity!.CoachId });
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				return Conflict(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка створення тренера"));
			}
		}

		[HttpPut("update")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> UpdateCoach([FromQuery] int coachId, [FromBody] CoachUpdateRequest request)
		{
			string? nameError = InputValidationHelper.ValidatePersonName(
				request.Name,
				"Ім'я тренера не може бути порожнім",
				"Довжина ПІБ тренера має бути від 3 до 50 символів",
				"Ім'я тренера введено некоректно (латиниця та цифри заборонені)");
			if (nameError != null) return Conflict(nameError);

			string? emailError = InputValidationHelper.ValidateEmail(request.Email);
			if (emailError != null) return Conflict(emailError);

			if (!string.IsNullOrEmpty(request.Password))
			{
				string? passwordError = InputValidationHelper.ValidatePassword(request.Password);
				if (passwordError != null) return Conflict(passwordError);
			}

			await using var transaction = await _context.Database.BeginTransactionAsync();
			try
			{
				var coach = await _coachesRepository.GetById(coachId, activeOnly: true);
				if (coach == null)
				{
					return Conflict("Тренера не знайдено");
				}

				await _coachesRepository.UpdateCoachName(coach, request.Name.Trim());

				if (coach.AccountId.HasValue)
				{
					var accResult = await _accountsRepository.UpdateAccountCredentials(
						coach.AccountId.Value,
						request.Email,
						request.Password);

					if (accResult.ErrorMessage != null)
					{
						await transaction.RollbackAsync();
						return Conflict(accResult.ErrorMessage);
					}
				}

				await transaction.CommitAsync();
				return Ok(new { message = "Дані тренера успішно оновлено", coachId = coach.CoachId });
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				return Conflict(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка оновлення тренера"));
			}
		}

		[HttpDelete("deactivate/{coachId}")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> DeactivateCoach(int coachId)
		{
			await using var transaction = await _context.Database.BeginTransactionAsync();
			try
			{
				var coach = await _coachesRepository.GetById(coachId, activeOnly: false);
				if (coach == null) return Conflict("Тренера не знайдено");
				if (coach.DeletedAt != null) return Conflict("Тренера вже деактивовано");

				var activeClub = await _clubsRepository.GetByCoachId(coachId, activeOnly: true);
				if (activeClub != null)
				{
					return Conflict($"Неможливо видалити або деактивувати: тренер очолює клуб '{activeClub.Name}'");
				}

				var reasons = new List<string>();
				if (await _clubsRepository.HasAnyForCoach(coachId))
					reasons.Add("тренер прив'язаний до деактивованого клубу в історії");
				if (await _matchesRepository.HasAnyMatchesForCoach(coachId))
					reasons.Add("є матчі за участі тренера");

				if (reasons.Count == 0)
				{
					int? accountId = coach.AccountId;
					await _coachesRepository.RemoveCoach(coach);
					if (accountId.HasValue)
					{
						await _accountsRepository.RemoveAccount(accountId.Value);
					}

					await transaction.CommitAsync();
					return Ok(new { deleted = true, message = "Тренера успішно видалено" });
				}

				if (coach.AccountId.HasValue)
				{
					await _accountsRepository.DowngradeToUser(coach.AccountId.Value);
				}

				await _coachesRepository.SoftDeleteCoach(coach);
				await transaction.CommitAsync();
				return Ok(new { deleted = false, message = $"Тренера деактивовано. Причина: {string.Join("; ", reasons)}" });
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				return Conflict(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка деактивації тренера"));
			}
		}

		[HttpGet("coach-info")]
		[Authorize(Roles = "Admin,Coach")]
		public async Task<IActionResult> GetCoachInfo([FromQuery] int accountId)
		{
			if (!User.IsInRole("Admin"))
			{
				string? email = User.FindFirstValue(ClaimTypes.Email) ?? User.FindFirstValue("email");
				var account = string.IsNullOrWhiteSpace(email) ? null : await _accountsRepository.GetByEmail(email);
				if (account == null || account.AccountId != accountId)
				{
					return StatusCode(403, "Доступ заборонено");
				}
			}

			var coach = await _coachesRepository.GetByAccountId(accountId, activeOnly: true);
			if (coach == null)
			{
				return Conflict("Тренера не знайдено");
			}

			var club = await _clubsRepository.GetByCoachId(coach.CoachId, activeOnly: true);

			return Ok(new CoachStaticDTO
			{
				CoachId = coach.CoachId,
				ClubId = club?.ClubId,
				ClubName = club?.Name
			});
		}
	}
}
