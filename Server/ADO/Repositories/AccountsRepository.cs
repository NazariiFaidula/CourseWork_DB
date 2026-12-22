using ADO.Models;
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

			return Result<Account>.Ok(account);
		}

		public async Task<Account?> GetById(int accountId)
		{
			return await _context.Accounts.FirstOrDefaultAsync(a => a.AccountId == accountId);
		}

		public async Task<Dictionary<int, Account>> GetByIds(IEnumerable<int> accountIds)
		{
			var ids = accountIds.Distinct().ToList();
			if (ids.Count == 0) return new Dictionary<int, Account>();

			return await _context.Accounts
				.AsNoTracking()
				.Where(a => ids.Contains(a.AccountId))
				.ToDictionaryAsync(a => a.AccountId);
		}

		public async Task<Account?> GetByEmail(string email)
		{
			string normalizedEmail = email.ToLower().Trim();
			return await _context.Accounts.FirstOrDefaultAsync(a => a.Email == normalizedEmail);
		}

		public async Task<Result<Account>> UpdateAccountCredentials(int accountId, string? email, string? password)
		{
			var account = await _context.Accounts.FirstOrDefaultAsync(a => a.AccountId == accountId);
			if (account == null)
			{
				return Result<Account>.Error("Акаунт не знайдено");
			}

			if (!string.IsNullOrWhiteSpace(email))
			{
				string normalizedEmail = email.ToLower().Trim();
				if (await _context.Accounts.AnyAsync(a => a.Email == normalizedEmail && a.AccountId != accountId))
				{
					return Result<Account>.Error("Цей Email вже використовується іншим користувачем");
				}

				account.Email = normalizedEmail;
			}

			if (!string.IsNullOrWhiteSpace(password))
			{
				account.Password = HashPassword(password);
			}

			await _context.SaveChangesAsync();
			return Result<Account>.Ok(account);
		}

		public async Task<Result<bool>> RemoveAccount(int accountId)
		{
			var account = await _context.Accounts.FirstOrDefaultAsync(a => a.AccountId == accountId);
			if (account == null)
			{
				return Result<bool>.Ok(true);
			}

			_context.Accounts.Remove(account);
			await _context.SaveChangesAsync();
			return Result<bool>.Ok(true);
		}

		public async Task<Result<bool>> DowngradeToUser(int accountId)
		{
			var account = await _context.Accounts.FirstOrDefaultAsync(a => a.AccountId == accountId);
			if (account == null)
			{
				return Result<bool>.Error("Акаунт не знайдено");
			}

			account.AccountType = AccountType.User;
			await _context.SaveChangesAsync();
			return Result<bool>.Ok(true);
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