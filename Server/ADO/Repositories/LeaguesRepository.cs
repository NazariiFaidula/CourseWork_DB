using ADO.DTO;
using ADO.Models;
using Microsoft.EntityFrameworkCore;

namespace ADO.Repositories
{
	public class LeaguesRepository
	{
		private readonly PostgresContext _context;

		public LeaguesRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task<League?> GetById(int leagueId)
		{
			return await _context.Leagues.FirstOrDefaultAsync(l => l.LeagueId == leagueId);
		}

		public async Task<Dictionary<int, League>> GetByIds(IEnumerable<int> leagueIds)
		{
			var ids = leagueIds.Distinct().ToList();
			if (ids.Count == 0) return new Dictionary<int, League>();

			return await _context.Leagues
				.AsNoTracking()
				.Where(l => ids.Contains(l.LeagueId))
				.ToDictionaryAsync(l => l.LeagueId);
		}

		public async Task<Result<List<LeaguePreviewDTO>>> GetAllLeagues(bool isActive)
		{
			DateOnly today = DateOnly.FromDateTime(DateTime.UtcNow);

			List<LeaguePreviewDTO> leagues = await _context.Leagues
				.AsNoTracking()
				.Where(l => !isActive || l.DateEnd >= today)
				.Select(l => new LeaguePreviewDTO
				{
					LeagueId = l.LeagueId,
					LeagueName = $"{l.Name} {l.DateStart.ToString("yy")}/{l.DateEnd.ToString("yy")}"
				})
				.ToListAsync();

			return Result<List<LeaguePreviewDTO>>.Ok(leagues);
		}

		public async Task<bool> ExistsByNameAndYear(string name, int year)
		{
			return await _context.Leagues.AnyAsync(l =>
				EF.Functions.ILike(l.Name, name) &&
				l.DateStart.Year == year);
		}

		public async Task<bool> HasAnyWonByClub(int clubId)
		{
			return await _context.Leagues.AnyAsync(l => l.WinnerClubId == clubId);
		}

		public async Task<Result<League>> CreateLeague(League league)
		{
			await _context.Leagues.AddAsync(league);
			await _context.SaveChangesAsync();
			return Result<League>.Ok(league);
		}

		public async Task<Result<League>> UpdateLeague(League league, LeagueUpdateDTO dto)
		{
			if (!string.Equals(league.Name, dto.Name, StringComparison.OrdinalIgnoreCase))
			{
				bool exists = await _context.Leagues.AnyAsync(l =>
					l.LeagueId != league.LeagueId &&
					EF.Functions.ILike(l.Name, dto.Name) &&
					l.DateStart == league.DateStart &&
					l.DateEnd == league.DateEnd);

				if (exists)
				{
					return Result<League>.Error("Ліга з такою назвою та датами проведення вже існує");
				}

				league.Name = dto.Name;
			}

			if (!string.IsNullOrEmpty(dto.Logo))
			{
				league.LogoPhoto = dto.Logo;
			}

			await _context.SaveChangesAsync();
			return Result<League>.Ok(league);
		}

		public async Task SetWinnerClub(League league, int? winnerClubId)
		{
			league.WinnerClubId = winnerClubId;
			await _context.SaveChangesAsync();
		}

		public async Task<Result<bool>> DeleteLeague(League league)
		{
			_context.Leagues.Remove(league);
			await _context.SaveChangesAsync();
			return Result<bool>.Ok(true);
		}

		public async Task<Result<LeagueGetDTO>> GetFullLeagueById(int leagueId)
		{
			var league = await _context.Leagues
				.AsNoTracking()
				.FirstOrDefaultAsync(l => l.LeagueId == leagueId);

			if (league == null) return Result<LeagueGetDTO>.Error("Лігу не знайдено");

			return Result<LeagueGetDTO>.Ok(new LeagueGetDTO
			{
				LeagueId = league.LeagueId,
				Name = league.Name
			});
		}
	}
}
