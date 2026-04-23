namespace ADO.Repositories
{
	using ADO.Models;
	using Microsoft.EntityFrameworkCore;

	public class AccountsRepository
	{
		private readonly PostgresContext _context;

		public AccountsRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task<Result<Account>> CreateAccount(string email, string password)
		{
			//TODO: переробити стрінги у свої класи експшинів
			if(await _context.Accounts.FirstOrDefaultAsync(a => a.Email == email) != null)
			{
				return Result<Account>.Error("Вже існує");
			}

			Account newAccount = new Account()
			{
				Email = email,
				Password = password,
				AccountType = AccountType.User
			};

			await _context.Accounts.AddAsync(newAccount);
			await _context.SaveChangesAsync();

			return Result<Account>.Ok(newAccount);
		}

		public async Task<Result<Account>> GetAccount(string email, string password)
		{
			Account? account = await _context.Accounts.FirstOrDefaultAsync(a => a.Email == email && a.Password == password);

			if(account == null)
			{
				return Result<Account>.Error("Немає користувача");
			}

			return Result<Account>.Ok(account);
		}
	}
}
