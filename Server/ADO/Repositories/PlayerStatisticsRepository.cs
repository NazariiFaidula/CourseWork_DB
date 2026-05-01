using ADO.Models;
using ADO.DTO;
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
				// 1. Отримуємо сирі дані з View з фільтрацією
				var fieldRaw = await _context.FieldPlayerStatistics
					.Where(s => s.CurrentClubId == clubId && s.StartDate >= dateFrom && s.StartDate <= dateTo)
					.ToListAsync();

				var gkRaw = await _context.GoalkeeperStatistics
					.Where(s => s.CurrentClubId == clubId && s.StartDate >= dateFrom && s.StartDate <= dateTo)
					.ToListAsync();

				// 2. Агрегуємо статистику польових гравців
				var fieldStats = fieldRaw
					.GroupBy(p => new { p.PlayerId, p.FullName })
					.Select(g => new AggregatedFieldPlayerDTO
					{
						PlayerId = g.Key.PlayerId ?? 0,
						FullName = g.Key.FullName,
						MatchesPlayed = g.Count(),
						TotalMinutes = g.Sum(x => x.MinutesInMatch ?? 0),
						Goals = g.Sum(x => x.Goals ?? 0),
						Assists = g.Sum(x => x.Assists ?? 0),
						YellowCards = g.Sum(x => x.YellowCards ?? 0),
						RedCards = g.Sum(x => x.RedCards ?? 0)
					}).ToList();

				// 3. Агрегуємо статистику воротарів
				var gkStats = gkRaw
					.GroupBy(p => new { p.PlayerId, p.FullName })
					.Select(g => new AggregatedGoalkeeperDTO
					{
						PlayerId = g.Key.PlayerId ?? 0,
						FullName = g.Key.FullName,
						MatchesPlayed = g.Count(),
						TotalMinutes = g.Sum(x => x.MinutesPlayed ?? 0),
						GoalsConceded = g.Sum(x => x.GoalsConceded ?? 0),
						CleanSheets = g.Sum(x => x.IsCleanSheet ?? 0)
					}).ToList();

				// 4. Загальна статистика клубу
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
				return Result<ClubAnalyticsDTO>.Error($"Помилка завантаження аналітики: {ex.Message}");
			}
		}
	}
}