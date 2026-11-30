using ADO.Models;
using Microsoft.EntityFrameworkCore;

namespace ADO.Repositories
{
	public class CardsRepository
	{
		private readonly PostgresContext _context;

		public CardsRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task Add(Card card)
		{
			await _context.Cards.AddAsync(card);
			await _context.SaveChangesAsync();
		}

		public async Task<List<Card>> GetBySquadPlayerIds(IEnumerable<int> squadPlayerIds)
		{
			var ids = squadPlayerIds.Distinct().ToList();
			if (ids.Count == 0) return new List<Card>();

			return await _context.Cards
				.AsNoTracking()
				.Where(c => ids.Contains(c.ReceiverSquadPlayerId))
				.ToListAsync();
		}

		public async Task<bool> HasYellowCard(int squadPlayerId)
		{
			return await _context.Cards.AnyAsync(c =>
				c.ReceiverSquadPlayerId == squadPlayerId &&
				c.CardType == CardType.Yellow);
		}

		public async Task<bool> HasRedOrSecondYellowCard(int squadPlayerId)
		{
			return await _context.Cards.AnyAsync(c =>
				c.ReceiverSquadPlayerId == squadPlayerId &&
				(c.CardType == CardType.Red || c.CardType == CardType.SecondYellow));
		}

		public async Task<HashSet<int>> GetSentOffSquadPlayerIds(IEnumerable<int> squadPlayerIds)
		{
			var ids = squadPlayerIds.Distinct().ToList();
			if (ids.Count == 0) return new HashSet<int>();

			var sentOff = await _context.Cards
				.AsNoTracking()
				.Where(c => ids.Contains(c.ReceiverSquadPlayerId) &&
							(c.CardType == CardType.Red || c.CardType == CardType.SecondYellow))
				.Select(c => c.ReceiverSquadPlayerId)
				.Distinct()
				.ToListAsync();

			return sentOff.ToHashSet();
		}
	}
}
