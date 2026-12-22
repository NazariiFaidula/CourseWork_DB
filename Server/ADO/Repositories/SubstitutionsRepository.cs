using ADO.Models;
using Microsoft.EntityFrameworkCore;

namespace ADO.Repositories
{
	public class SubstitutionsRepository
	{
		private readonly PostgresContext _context;

		public SubstitutionsRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task Add(Substitution substitution)
		{
			await _context.Substitutions.AddAsync(substitution);
			await _context.SaveChangesAsync();
		}

		public async Task<Substitution?> GetByIdWithPlayers(int substitutionId)
		{
			return await _context.Substitutions
				.Include(s => s.SubbedOnSquadPlayer)
				.Include(s => s.SubbedOffSquadPlayer)
				.FirstOrDefaultAsync(s => s.SubstitutionId == substitutionId);
		}

		public async Task Remove(Substitution substitution)
		{
			_context.Substitutions.Remove(substitution);
			await _context.SaveChangesAsync();
		}

		public async Task<Substitution?> GetSubbedOffEntry(int squadPlayerId)
		{
			return await _context.Substitutions
				.AsNoTracking()
				.FirstOrDefaultAsync(s => s.SubbedOffSquadPlayerId == squadPlayerId);
		}

		public async Task<List<Substitution>> GetBySquadPlayerIds(IEnumerable<int> squadPlayerIds)
		{
			var ids = squadPlayerIds.Distinct().ToList();
			if (ids.Count == 0) return new List<Substitution>();

			return await _context.Substitutions
				.AsNoTracking()
				.Where(s => ids.Contains(s.SubbedOnSquadPlayerId) || ids.Contains(s.SubbedOffSquadPlayerId))
				.ToListAsync();
		}

		public async Task<Substitution?> GetSubbedOnEntry(int squadPlayerId)
		{
			return await _context.Substitutions
				.AsNoTracking()
				.FirstOrDefaultAsync(s => s.SubbedOnSquadPlayerId == squadPlayerId);
		}

		public async Task<bool> WasSubbedOn(int squadPlayerId)
		{
			return await _context.Substitutions.AnyAsync(s => s.SubbedOnSquadPlayerId == squadPlayerId);
		}

		public async Task<bool> WasSubbedOff(int squadPlayerId)
		{
			return await _context.Substitutions.AnyAsync(s => s.SubbedOffSquadPlayerId == squadPlayerId);
		}
	}
}
