using ADO.Models;
using ADO.DTO;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace ADO.Repositories
{
	public class AccountsRepository
	{
		private readonly PostgresContext _context;
		private const string START_SALT = "сіль";
		private const string END_SALT = "сіль";

		public AccountsRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task<Result<Account>> CreateAccount(string email, string password, AccountType accountType)
		{
			if (accountType == AccountType.Admin)
			{
				return Result<Account>.Error("Заборонено створювати акаунт із типом Адміністратор");
			}

			string normalizedEmail = email.ToLower().Trim();

			if (await _context.Accounts.AnyAsync(a => a.Email == normalizedEmail))
			{
				return Result<Account>.Error("Користувач з таким Email вже існує");
			}

			Account newAccount = new Account()
			{
				Email = normalizedEmail,
				Password = HashPassword(password),
				AccountType = accountType
			};

			await _context.Accounts.AddAsync(newAccount);
			await _context.SaveChangesAsync();

			return Result<Account>.Ok(newAccount);
		}

		public async Task<Result<Account>> GetAccount(string email, string password)
		{
			string hashedPassword = HashPassword(password);
			string normalizedEmail = email.ToLower().Trim();

			Account? account = await _context.Accounts
				.FirstOrDefaultAsync(a => a.Email == normalizedEmail && a.Password == hashedPassword);

			if (account == null)
			{
				return Result<Account>.Error("Невірний логін або пароль");
			}

			if (account.AccountType == AccountType.Coach)
			{
				bool isDeletedCoach = await _context.Coaches
					.AnyAsync(c => c.AccountId == account.AccountId && c.DeletedAt != null);

				if (isDeletedCoach)
				{
					return Result<Account>.Error("Акаунт тренера видалено");
				}
			}

			return Result<Account>.Ok(account);
		}

		public string HashPassword(string password)
		{
			using (SHA256 sha256Hash = SHA256.Create())
			{
				string saltPassword = START_SALT + password + END_SALT;
				byte[] bytes = sha256Hash.ComputeHash(Encoding.UTF8.GetBytes(saltPassword));

				StringBuilder builder = new StringBuilder();
				for (int i = 0; i < bytes.Length; i++)
				{
					builder.Append(bytes[i].ToString("x2"));
				}
				return builder.ToString();
			}
		}

		public async Task<Result<int?>> AccountExists(string email)
		{
			string normalizedEmail = email.ToLower().Trim();

			Account? account = await _context.Accounts
				.FirstOrDefaultAsync(a => a.Email == normalizedEmail);

			if (account == null)
			{
				return Result<int?>.Error("Акаунт не існує в базі даних");
			}

			return Result<int?>.Ok(account.AccountType == AccountType.Coach ? account.AccountId : null);
		}
	}
}