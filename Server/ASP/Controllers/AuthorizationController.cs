using ADO.Models;
using ADO.Repositories;
using ASP.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace ASP.Controllers
{
	[ApiController]
	[Route("goalasso-football/auth")]
	public class AuthorizationController : Controller
	{
		private readonly AccountsRepository _accountsRepository;

		public AuthorizationController(AccountsRepository accountsRepository)
		{
			_accountsRepository = accountsRepository;
		}

		public record AuthRequest(string email, string password);

		[HttpPost("register")]
		public async Task<IActionResult> Register([FromBody] AuthRequest request)
		{
			// Контролер просто викликає метод репозиторію
			var result = await _accountsRepository.CreateAccount(request.email, request.password, AccountType.User);

			if (result.ErrorMessage != null)
			{
				return Conflict(result.ErrorMessage);
			}

			string token = JWTManager.GenerateToken(result.Entity!.Email, result.Entity!.AccountType.ToString());
			int? coachId = result.Entity.AccountType == AccountType.Coach ? result.Entity.AccountId : null;
			return Ok(new { AccessToken = token, CoachId = coachId });
		}

		[HttpPost("login")]
		public async Task<IActionResult> Login([FromBody] AuthRequest request)
		{
			// Репозиторій сам захешує пароль перед порівнянням
			var result = await _accountsRepository.GetAccount(request.email, request.password);

			if (result.ErrorMessage != null)
			{
				return Conflict(result.ErrorMessage);
			}

			string token = JWTManager.GenerateToken(result.Entity!.Email, result.Entity!.AccountType.ToString());
			int? coachId = result.Entity.AccountType == AccountType.Coach ? result.Entity.AccountId : null;
			return Ok(new { AccessToken = token, CoachId = coachId });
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
