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

		public async Task<Card?> GetByIdWithReceiver(int cardId)
		{
			return await _context.Cards
				.Include(c => c.ReceiverSquadPlayer)
				.FirstOrDefaultAsync(c => c.CardId == cardId);
		}

		public async Task Remove(Card card)
		{
			_context.Cards.Remove(card);
			await _context.SaveChangesAsync();
		}

		public async Task<List<Card>> GetByReceiver(int squadPlayerId)
		{
			return await _context.Cards
				.AsNoTracking()
				.Where(c => c.ReceiverSquadPlayerId == squadPlayerId)
				.OrderBy(c => c.Minute)
				.ThenBy(c => c.AddedMinute ?? 0)
				.ThenBy(c => c.CardId)
				.ToListAsync();
		}

		public async Task<bool> HasSecondYellowCard(int squadPlayerId)
		{
			return await _context.Cards.AnyAsync(c =>
				c.ReceiverSquadPlayerId == squadPlayerId &&
				c.CardType == CardType.SecondYellow);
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

		public async Task<HashSet<int>> GetSuspendedPlayerIdsForMatch(
			Match targetMatch,
			int clubId,
			Match? previousClubMatch,
			IEnumerable<int> playerIds)
		{
			var ids = playerIds.Distinct().ToList();
			if (ids.Count == 0) return new HashSet<int>();

			var priorRedCardEntries = await (
				from c in _context.Cards.AsNoTracking()
				join sp in _context.SquadPlayers.AsNoTracking() on c.ReceiverSquadPlayerId equals sp.SquadPlayerId
				join m in _context.Matches.AsNoTracking() on sp.MatchId equals m.MatchId
				where ids.Contains(sp.PlayerId)
					  && m.LeagueId == targetMatch.LeagueId
					  && m.MatchId != targetMatch.MatchId
					  && (c.CardType == CardType.Red || c.CardType == CardType.SecondYellow)
					  && (m.PlannedDate < targetMatch.PlannedDate
						  || (m.PlannedDate == targetMatch.PlannedDate && m.Round < targetMatch.Round)
						  || (m.PlannedDate == targetMatch.PlannedDate && m.Round == targetMatch.Round && m.MatchId < targetMatch.MatchId))
				select new
				{
					sp.PlayerId,
					sp.ClubId,
					m.MatchId,
					m.PlannedDate,
					m.Round
				})
				.ToListAsync();

			var suspended = new HashSet<int>();
			foreach (var entry in priorRedCardEntries)
			{
				if (previousClubMatch == null || entry.MatchId == previousClubMatch.MatchId)
				{
					suspended.Add(entry.PlayerId);
					continue;
				}

				bool isAfterPreviousClubMatch =
					entry.PlannedDate > previousClubMatch.PlannedDate
					|| (entry.PlannedDate == previousClubMatch.PlannedDate && entry.Round > previousClubMatch.Round)
					|| (entry.PlannedDate == previousClubMatch.PlannedDate && entry.Round == previousClubMatch.Round && entry.MatchId > previousClubMatch.MatchId);

				if (entry.ClubId != clubId && isAfterPreviousClubMatch)
				{
					suspended.Add(entry.PlayerId);
				}
			}

			return suspended;
		}
	}
}
