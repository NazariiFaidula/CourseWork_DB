using ADO.DTO;
using ADO.Helpers;
using ADO.Models;
using Microsoft.EntityFrameworkCore;

namespace ADO.Repositories
{
	public class PlayerStatisticsRepository
	{
		private readonly PostgresContext _context;

		public PlayerStatisticsRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task<Result<ClubAnalyticsDTO>> GetClubAnalytics(int clubId, DateTime dateFrom, DateTime dateTo)
		{
			try
			{
				var fieldRaw = await _context.FieldPlayerStatistics
					.AsNoTracking()
					.Where(s => s.MatchClubId == clubId && s.PlannedDate >= dateFrom && s.PlannedDate <= dateTo)
					.ToListAsync();

				var gkRaw = await _context.GoalkeeperStatistics
					.AsNoTracking()
					.Where(s => s.MatchClubId == clubId && s.PlannedDate >= dateFrom && s.PlannedDate <= dateTo)
					.ToListAsync();

				var fieldStats = fieldRaw
					.GroupBy(p => new { p.PlayerId, p.FullName })
					.Select(g => new AggregatedFieldPlayerDTO
					{
						PlayerId = g.Key.PlayerId ?? 0,
						FullName = g.Key.FullName ?? string.Empty,
						MatchesPlayed = g.Sum(x => x.PlayedInMatch ?? 0),
						TotalMinutes = g.Sum(x => x.MinutesInMatch ?? 0),
						Goals = g.Sum(x => x.Goals ?? 0),
						Assists = g.Sum(x => x.Assists ?? 0),
						YellowCards = g.Sum(x => x.YellowCards ?? 0),
						RedCards = g.Sum(x => x.RedCards ?? 0)
					}).ToList();

				var gkStats = gkRaw
					.GroupBy(p => new { p.PlayerId, p.FullName })
					.Select(g => new AggregatedGoalkeeperDTO
					{
						PlayerId = g.Key.PlayerId ?? 0,
						FullName = g.Key.FullName ?? string.Empty,
						MatchesPlayed = g.Sum(x => x.PlayedInMatch ?? 0),
						TotalMinutes = g.Sum(x => x.MinutesPlayed ?? 0),
						GoalsConceded = g.Sum(x => x.GoalsConceded ?? 0),
						CleanSheets = g.Sum(x => x.IsCleanSheet ?? 0)
					}).ToList();

				var summary = new ClubTotalSummary
				{
					Goals = fieldStats.Sum(x => x.Goals),
					Assists = fieldStats.Sum(x => x.Assists),
					YellowCards = fieldStats.Sum(x => x.YellowCards),
					RedCards = fieldStats.Sum(x => x.RedCards),
					SubsOffCount = fieldRaw.Sum(x => x.WasSubbedOff ?? 0) + gkRaw.Sum(x => x.WasSubbedOff ?? 0),
					TotalGoalsConceded = gkStats.Sum(x => x.GoalsConceded),
					CleanSheets = gkStats.Sum(x => x.CleanSheets)
				};

				return Result<ClubAnalyticsDTO>.Ok(new ClubAnalyticsDTO
				{
					FieldPlayerStatistics = fieldStats,
					GoalkeeperStatistics = gkStats,
					ClubStatistics = summary
				});
			}
			catch (Exception ex)
			{
				return Result<ClubAnalyticsDTO>.Error(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка завантаження аналітики"));
			}
		}
	}
}
