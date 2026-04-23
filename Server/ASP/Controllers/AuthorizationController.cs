using ADO.Models;
using ADO.Repositories;
using ASP.JWT;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Data;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;

namespace ASP.Controllers
{
	[ApiController]
	[Route("goalasso-football/auth")]
	public class AuthorizationController : Controller
	{
		private const string START_SALT = "сіль";
		private const string END_SALT = "сіль";

		AccountsRepository _accountsRepository;

		public AuthorizationController(AccountsRepository accountsRepository)
		{
			_accountsRepository = accountsRepository;
		}

		public record AuthRequest(string email, string password);

		[HttpPost("register")]
		public async Task<IActionResult> Register([FromBody] AuthRequest request)
		{
			string hashedPassword = HashPassword(request.password);

			Result<Account> newAccount = await _accountsRepository.CreateAccount(request.email.ToLower(), hashedPassword);

			if(newAccount.ErrorMessage != null)
			{
				return Conflict(newAccount.ErrorMessage);
			}

			string token = JWTManager.GenerateToken(newAccount.Entity!.Email, newAccount.Entity!.AccountType.ToString());

			return Ok(new {AccessToken = token});
		}

		[HttpPost("login")]
		public async Task<IActionResult> Login([FromBody] AuthRequest request)
		{
			string hashedPassword = HashPassword(request.password);

			Result<Account> account = await _accountsRepository.GetAccount(request.email.ToLower(), hashedPassword);

			if (account.ErrorMessage != null)
			{
				return Conflict(account.ErrorMessage);
			}

			string token = JWTManager.GenerateToken(account.Entity!.Email, account.Entity!.AccountType.ToString());

			return Ok(new { AccessToken = token });
		}

		public record TokenRequest(string token);

		[HttpPost("check-token")]
		public async Task<IActionResult> CheckToken([FromBody] TokenRequest request)
		{
			bool isTokenValid = JWTManager.CheckToken(request.token);

			if (isTokenValid)
			{
				return Ok();
			}
			else
			{
				return Conflict("Токен не існує");
			}
		}

		private string HashPassword(string password)
		{
			string hashedPassword;
			using (SHA256 sha256Hash = SHA256.Create())
			{
				string saltPassword = START_SALT + password + END_SALT;
				byte[] bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(saltPassword));

				StringBuilder builder = new StringBuilder();
				for (int i = 0; i < bytes.Length; i++)
				{
					builder.Append(bytes[i].ToString("x2"));
				}
				hashedPassword = builder.ToString();
			}
			return hashedPassword;
		}

	}
}
