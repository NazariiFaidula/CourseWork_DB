using ADO.Helpers;
using ADO.Models;
using ADO.Repositories;
using ASP.Utilities;
using Microsoft.AspNetCore.Mvc;

namespace ASP.Controllers
{
	[ApiController]
	[Route("goalasso-football/auth")]
	public class AuthorizationController : Controller
	{
		private readonly AccountsRepository _accountsRepository;
		private readonly CoachesRepository _coachesRepository;

		public AuthorizationController(AccountsRepository accountsRepository, CoachesRepository coachesRepository)
		{
			_accountsRepository = accountsRepository;
			_coachesRepository = coachesRepository;
		}

		public record AuthRequest(string email, string password);

		[HttpPost("register")]
		public async Task<IActionResult> Register([FromBody] AuthRequest request)
		{
			try
			{
				var result = await _accountsRepository.CreateAccount(request.email, request.password, AccountType.User);

				if (result.ErrorMessage != null)
				{
					return Conflict(result.ErrorMessage);
				}

				string token = JWTManager.GenerateToken(result.Entity!.Email, result.Entity.AccountType.ToString());
				int? coachId = result.Entity.AccountType == AccountType.Coach ? result.Entity.AccountId : null;
				return Ok(new { AccessToken = token, CoachId = coachId });
			}
			catch (Exception ex)
			{
				return Conflict(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка реєстрації"));
			}
		}

		[HttpPost("login")]
		public async Task<IActionResult> Login([FromBody] AuthRequest request)
		{
			try
			{
				var result = await _accountsRepository.GetAccount(request.email, request.password);

				if (result.ErrorMessage != null)
				{
					return Conflict(result.ErrorMessage);
				}

				var account = result.Entity!;

				if (account.AccountType == AccountType.Coach)
				{
					var coach = await _coachesRepository.GetByAccountId(account.AccountId, activeOnly: false);
					if (coach != null && coach.DeletedAt != null)
					{
						return Conflict("Акаунт тренера видалено");
					}
				}

				string token = JWTManager.GenerateToken(account.Email, account.AccountType.ToString());
				int? coachId = account.AccountType == AccountType.Coach ? account.AccountId : null;
				return Ok(new { AccessToken = token, CoachId = coachId });
			}
			catch (Exception ex)
			{
				return Conflict(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка авторизації"));
			}
		}

		public record TokenRequest(string token);

		[HttpPost("check-token")]
		public async Task<IActionResult> CheckToken([FromBody] TokenRequest request)
		{
			if (!JWTManager.CheckToken(request.token))
			{
				return Conflict("Токен не існує або невалідний");
			}

			string? emailClaim = JWTManager.GetEmailFromToken(request.token);

			if (string.IsNullOrEmpty(emailClaim))
			{
				return BadRequest("Токен некоректного формату");
			}

			Result<int?> result = await _accountsRepository.AccountExists(emailClaim);

			if (result.ErrorMessage != null)
			{
				return Conflict(result.ErrorMessage);
			}
			return Ok(result.Entity);
		}
	}
}
