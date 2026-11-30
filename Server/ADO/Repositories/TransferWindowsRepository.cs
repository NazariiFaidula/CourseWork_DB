using ADO.Models;
using Microsoft.EntityFrameworkCore;

namespace ADO.Repositories
{
	public class TransferWindowsRepository
	{
		private readonly PostgresContext _context;

		public TransferWindowsRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task<List<TransferWindow>> GetAll()
		{
			return await _context.TransferWindows
				.AsNoTracking()
				.OrderByDescending(tw => tw.OpenedAt)
				.ToListAsync();
		}

		public async Task<TransferWindow?> GetById(int transferWindowId)
		{
			return await _context.TransferWindows
				.FirstOrDefaultAsync(tw => tw.TransferWindowId == transferWindowId);
		}

		public async Task<TransferWindow?> GetOpenWindow()
		{
			return await _context.TransferWindows
				.AsNoTracking()
				.FirstOrDefaultAsync(tw => tw.Status == TransferWindowStatus.Open);
		}

		public async Task<TransferWindow> Create(TransferWindow window)
		{
			await _context.TransferWindows.AddAsync(window);
			await _context.SaveChangesAsync();
			return window;
		}

		public async Task Close(TransferWindow window, DateTime closedAt)
		{
			window.Status = TransferWindowStatus.Closed;
			window.ClosedAt = closedAt;
			await _context.SaveChangesAsync();
		}
	}
}
