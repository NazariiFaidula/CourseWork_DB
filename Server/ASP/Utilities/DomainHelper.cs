using ADO.DTO;
using ADO.Helpers;
using ADO.Models;
using ADO.Repositories;
using System.Security.Claims;

namespace ASP.Utilities
{
	public class DomainHelper
	{
		private readonly AccountsRepository _accountsRepository;
		private readonly CoachesRepository _coachesRepository;
		private readonly ClubsRepository _clubsRepository;
		private readonly SquadsRepository _squadsRepository;
		private readonly MatchesRepository _matchesRepository;
		private readonly LeaguesRepository _leaguesRepository;
		private readonly StandingsRepository _standingsRepository;

		public DomainHelper(
			AccountsRepository accountsRepository,
			CoachesRepository coachesRepository,
			ClubsRepository clubsRepository,
			SquadsRepository squadsRepository,
			MatchesRepository matchesRepository,
			LeaguesRepository leaguesRepository,
			StandingsRepository standingsRepository)
		{
			_accountsRepository = accountsRepository;
			_coachesRepository = coachesRepository;
			_clubsRepository = clubsRepository;
			_squadsRepository = squadsRepository;
			_matchesRepository = matchesRepository;
			_leaguesRepository = leaguesRepository;
			_standingsRepository = standingsRepository;
		}

		public async Task<(Coach? Coach, Club? Club, string? ErrorMessage)> GetAuthenticatedCoachAndClubAsync(ClaimsPrincipal user)
		{
			string? email = user.FindFirstValue(ClaimTypes.Email) ?? user.FindFirstValue("email");
			if (string.IsNullOrWhiteSpace(email))
			{
				return (null, null, "Не вдалося визначити користувача з токена авторизації");
			}

			var account = await _accountsRepository.GetByEmail(email);
			if (account == null || account.AccountType != AccountType.Coach)
			{
				return (null, null, "Акаунт тренера не знайдено");
			}

			var coach = await _coachesRepository.GetByAccountId(account.AccountId, activeOnly: true);
			if (coach == null)
			{
				return (null, null, "Профіль тренера не знайдено або деактивовано");
			}

			var club = await _clubsRepository.GetByCoachId(coach.CoachId, activeOnly: true);
			if (club == null)
			{
				return (coach, null, "Тренер наразі не очолює жодного активного клубу");
			}

			return (coach, club, null);
		}

		public async Task<string?> EnsurePlayerNotLockedInMatchesAsync(int playerId)
		{
			var squadEntries = await _squadsRepository.GetByPlayerIdAndStatuses(
				playerId,
				SquadPlayerStatus.Accepted,
				SquadPlayerStatus.InReview);

			if (squadEntries.Count == 0)
			{
				return null;
			}

			var matches = await _matchesRepository.GetByIds(squadEntries.Select(sp => sp.MatchId));

			bool isLocked = squadEntries.Any(sp =>
				matches.TryGetValue(sp.MatchId, out var match) &&
				(match.MatchStatus == MatchStatus.FirstHalf ||
				 match.MatchStatus == MatchStatus.HalfTime ||
				 match.MatchStatus == MatchStatus.SecondHalf ||
				 match.MatchStatus == MatchStatus.Scheduled));

			if (isLocked)
			{
				return "Дія неможлива: гравець зараз бере участь у матчі або заявлений на майбутню гру";
			}

			return null;
		}

		public List<MatchPreview> BuildMatchPreviews(
			IEnumerable<Match> matches,
			IReadOnlyDictionary<int, Club> clubs,
			IEnumerable<MatchStatusHistory> statusHistories,
			string scheme,
			string host)
		{
			var historyLookup = statusHistories
				.GroupBy(h => (h.MatchId, h.MatchStatus))
				.ToDictionary(g => g.Key, g => g.Max(x => x.ChangedAt));

			return matches.Select(m =>
			{
				clubs.TryGetValue(m.HomeClubId, out var homeClub);
				clubs.TryGetValue(m.AwayClubId, out var awayClub);

				DateTime? changedAt = historyLookup.TryGetValue((m.MatchId, m.MatchStatus), out var dt)
					? dt
					: null;

				return new MatchPreview
				{
					MatchId = m.MatchId,
					HomeGoalsCount = m.HomeGoalsCount,
					AwayGoalsCount = m.AwayGoalsCount,
					StartDate = m.PlannedDate,
					HomeClubName = homeClub?.Name,
					HomeClubLogo = ImageUrlHelper.ResolveImageUrl(scheme, host, "clubs", homeClub?.LogoPhoto, "default_club.png"),
					AwayClubName = awayClub?.Name,
					AwayClubLogo = ImageUrlHelper.ResolveImageUrl(scheme, host, "clubs", awayClub?.LogoPhoto, "default_club.png"),
					MatchStatus = m.MatchStatus,
					CurrentStatusChangedAt = changedAt
				};
			}).ToList();
		}

		public async Task TryUpdateLeagueWinnerIfFinishedAsync(int leagueId)
		{
			if (!await _matchesRepository.AreAllLeagueMatchesFinished(leagueId))
			{
				return;
			}

			var league = await _leaguesRepository.GetById(leagueId);
			if (league == null)
			{
				return;
			}

			var standings = await _standingsRepository.GetByLeagueId(leagueId);
			var topStanding = standings
				.OrderByDescending(s => (s.Wins * 3) + s.Draws)
				.ThenByDescending(s => s.GoalsScored - s.GoalsConceded)
				.ThenByDescending(s => s.GoalsScored)
				.FirstOrDefault();

			if (topStanding != null)
			{
				await _leaguesRepository.SetWinnerClub(league, topStanding.ClubId);
			}
		}
	}
}
