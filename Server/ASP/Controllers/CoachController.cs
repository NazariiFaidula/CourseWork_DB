using ADO.DTO;
using ADO.Helpers;
using ADO.Models;
using ADO.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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

		public CoachController(
			PostgresContext context,
			CoachesRepository coachesRepository,
			AccountsRepository accountsRepository,
			ClubsRepository clubsRepository)
		{
			_context = context;
			_coachesRepository = coachesRepository;
			_accountsRepository = accountsRepository;
			_clubsRepository = clubsRepository;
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

		[HttpGet]
		public async Task<IActionResult> GetCoachId([FromQuery] int coachId)
		{
			var coach = await _coachesRepository.GetById(coachId, activeOnly: true);
			if (coach == null)
			{
				return NotFound("Тренера не знайдено");
			}

			var club = await _clubsRepository.GetByCoachId(coachId, activeOnly: true);

			return Ok(new CoachInfoDTO
			{
				CoachId = coach.CoachId,
				Name = coach.Name,
				CurrentClub = club == null ? null : new ClubPreviewDTO
				{
					ClubId = club.ClubId,
					ClubName = club.Name
				}
			});
		}

		[HttpGet("full-info")]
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
				return Ok(coachResult.Entity);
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
			if (string.IsNullOrWhiteSpace(request.Name))
			{
				return Conflict("Ім'я тренера не може бути порожнім");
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
				return Ok(coach);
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
					return Conflict($"Неможливо деактивувати: тренер очолює клуб '{activeClub.Name}'");
				}

				if (coach.AccountId.HasValue)
				{
					await _accountsRepository.DowngradeToUser(coach.AccountId.Value);
				}

				await _coachesRepository.SoftDeleteCoach(coach);
				await transaction.CommitAsync();
				return Ok(true);
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				return Conflict(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка деактивації тренера"));
			}
		}

		[HttpGet("coach-info")]
		public async Task<IActionResult> GetCoachInfo([FromQuery] int accountId)
		{
			var coach = await _coachesRepository.GetByAccountId(accountId, activeOnly: true);
			if (coach == null)
			{
				return Conflict("Тренера не знайдено");
			}

			var club = await _clubsRepository.GetByCoachId(coach.CoachId, activeOnly: true);

			return Ok(new CoachStaticDTO
			{
				CoachId = coach.CoachId,
				ClubId = club?.ClubId
			});
		}
	}
}
