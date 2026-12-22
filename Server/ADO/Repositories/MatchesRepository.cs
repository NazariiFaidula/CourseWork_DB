using ADO.Models;
using Microsoft.EntityFrameworkCore;

namespace ADO.Repositories
{
	public class MatchesRepository
	{
		private readonly PostgresContext _context;

		public MatchesRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task<List<(int LeagueId, short Round)>> GetPagedLeagueRoundKeys(
			DateTime dateFromUtc,
			DateTime dateToUtc,
			MatchStatus? matchStatus,
			int page,
			int pageSize)
		{
			var keys = await _context.Matches
				.AsNoTracking()
				.Where(m => m.PlannedDate >= dateFromUtc && m.PlannedDate < dateToUtc &&
							(matchStatus == null || m.MatchStatus == matchStatus))
				.Select(m => new { m.LeagueId, m.Round })
				.Distinct()
				.OrderBy(x => x.LeagueId)
				.ThenBy(x => x.Round)
				.Skip((page - 1) * pageSize)
				.Take(pageSize)
				.ToListAsync();

			return keys.Select(k => (k.LeagueId, k.Round)).ToList();
		}

		public async Task<List<Match>> GetMatchesInRange(DateTime dateFromUtc, DateTime dateToUtc, MatchStatus? matchStatus)
		{
			return await _context.Matches
				.AsNoTracking()
				.Where(m => m.PlannedDate >= dateFromUtc && m.PlannedDate < dateToUtc &&
							(matchStatus == null || m.MatchStatus == matchStatus))
				.ToListAsync();
		}

		public async Task<Match?> GetById(int matchId)
		{
			return await _context.Matches.FirstOrDefaultAsync(m => m.MatchId == matchId);
		}

		public async Task<Dictionary<int, Match>> GetByIds(IEnumerable<int> matchIds)
		{
			var ids = matchIds.Distinct().ToList();
			if (ids.Count == 0) return new Dictionary<int, Match>();

			return await _context.Matches
				.AsNoTracking()
				.Where(m => ids.Contains(m.MatchId))
				.ToDictionaryAsync(m => m.MatchId);
		}

		public async Task<List<Match>> GetByClubId(int clubId)
		{
			return await _context.Matches
				.AsNoTracking()
				.Where(m => m.HomeClubId == clubId || m.AwayClubId == clubId)
				.OrderBy(m => m.PlannedDate)
				.ToListAsync();
		}

		public async Task<List<Match>> GetByLeagueId(int leagueId)
		{
			return await _context.Matches
				.AsNoTracking()
				.Where(m => m.LeagueId == leagueId)
				.OrderBy(m => m.Round)
				.ThenBy(m => m.PlannedDate)
				.ToListAsync();
		}

		public async Task<List<Match>> GetScheduledByClubId(int clubId)
		{
			return await _context.Matches
				.Where(m => (m.HomeClubId == clubId || m.AwayClubId == clubId) &&
							m.MatchStatus == MatchStatus.Scheduled)
				.ToListAsync();
		}

		public async Task<Match?> GetPreviousMatchForClubInLeague(Match targetMatch, int clubId)
		{
			return await _context.Matches
				.AsNoTracking()
				.Where(m => m.LeagueId == targetMatch.LeagueId
							&& m.MatchId != targetMatch.MatchId
							&& (m.HomeClubId == clubId || m.AwayClubId == clubId)
							&& (m.PlannedDate < targetMatch.PlannedDate
								|| (m.PlannedDate == targetMatch.PlannedDate && m.Round < targetMatch.Round)
								|| (m.PlannedDate == targetMatch.PlannedDate && m.Round == targetMatch.Round && m.MatchId < targetMatch.MatchId)))
				.OrderByDescending(m => m.PlannedDate)
				.ThenByDescending(m => m.Round)
				.ThenByDescending(m => m.MatchId)
				.FirstOrDefaultAsync();
		}

		public async Task<List<Match>> GetMatchesForClubsInRange(
			IEnumerable<int> clubIds,
			DateTime rangeStartUtc,
			DateTime rangeEndUtc,
			int? excludeMatchId = null)
		{
			var ids = clubIds.Distinct().ToList();
			if (ids.Count == 0) return new List<Match>();

			return await _context.Matches
				.AsNoTracking()
				.Where(m => (ids.Contains(m.HomeClubId) || ids.Contains(m.AwayClubId)) &&
							m.PlannedDate >= rangeStartUtc &&
							m.PlannedDate <= rangeEndUtc &&
							(excludeMatchId == null || m.MatchId != excludeMatchId))
				.ToListAsync();
		}

		public async Task<List<Match>> GetMatchesInDateRange(
			DateTime rangeStartUtc,
			DateTime rangeEndUtc,
			int? excludeMatchId = null)
		{
			return await _context.Matches
				.AsNoTracking()
				.Where(m => m.PlannedDate >= rangeStartUtc &&
							m.PlannedDate <= rangeEndUtc &&
							(excludeMatchId == null || m.MatchId != excludeMatchId))
				.ToListAsync();
		}

		public async Task<bool> HasLiveMatchesForClub(int clubId)
		{
			return await _context.Matches.AnyAsync(m =>
				(m.HomeClubId == clubId || m.AwayClubId == clubId) &&
				(m.MatchStatus == MatchStatus.FirstHalf ||
				 m.MatchStatus == MatchStatus.HalfTime ||
				 m.MatchStatus == MatchStatus.SecondHalf));
		}

		public async Task<bool> HasAnyMatchesForClub(int clubId)
		{
			return await _context.Matches.AnyAsync(m => m.HomeClubId == clubId || m.AwayClubId == clubId);
		}

		public async Task<bool> HasMatchesOnStadium(int stadiumId)
		{
			return await _context.Matches.AnyAsync(m => m.StadiumId == stadiumId);
		}

		public async Task<bool> HasMatchesForReferee(int refereeId)
		{
			return await _context.Matches.AnyAsync(m => m.RefereeId == refereeId);
		}

		public async Task<bool> HasAnyMatchesForCoach(int coachId)
		{
			return await _context.Matches.AnyAsync(m => m.HomeCoachId == coachId || m.AwayCoachId == coachId);
		}

		public async Task<bool> HasActiveOrFinishedMatchesForLeague(int leagueId)
		{
			return await _context.Matches.AnyAsync(m => m.LeagueId == leagueId && m.MatchStatus != MatchStatus.Scheduled);
		}

		public async Task<bool> AreAllLeagueMatchesFinished(int leagueId)
		{
			bool hasAny = await _context.Matches.AnyAsync(m => m.LeagueId == leagueId);
			if (!hasAny) return false;

			bool hasUnfinished = await _context.Matches.AnyAsync(m =>
				m.LeagueId == leagueId && m.MatchStatus != MatchStatus.Finished);

			return !hasUnfinished;
		}

		public async Task CreateMatchesRange(IEnumerable<Match> matches)
		{
			await _context.Matches.AddRangeAsync(matches);
			await _context.SaveChangesAsync();
		}

		public async Task SaveChangesAsync()
		{
			await _context.SaveChangesAsync();
		}
	}
}
