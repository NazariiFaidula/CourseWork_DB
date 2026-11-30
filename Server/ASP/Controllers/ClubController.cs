using ADO.DTO;
using ADO.Helpers;
using ADO.Models;
using ADO.Repositories;
using ASP.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASP.Controllers
{
	[ApiController]
	[Route("goalasso-football/clubs")]
	public class ClubController : Controller
	{
		private readonly PostgresContext _context;
		private readonly ClubsRepository _clubsRepository;
		private readonly CoachesRepository _coachesRepository;
		private readonly StadiumsRepository _stadiumsRepository;
		private readonly MatchesRepository _matchesRepository;
		private readonly MatchStatusHistoriesRepository _matchStatusHistoriesRepository;
		private readonly PlayersRepository _playersRepository;
		private readonly LeagueClubsRepository _leagueClubsRepository;
		private readonly LeaguesRepository _leaguesRepository;
		private readonly TransferAuctionsRepository _transferAuctionsRepository;
		private readonly TransferBidsRepository _transferBidsRepository;
		private readonly TransferHistoriesRepository _transferHistoriesRepository;
		private readonly DomainHelper _domainHelper;

		public ClubController(
			PostgresContext context,
			ClubsRepository clubsRepository,
			CoachesRepository coachesRepository,
			StadiumsRepository stadiumsRepository,
			MatchesRepository matchesRepository,
			MatchStatusHistoriesRepository matchStatusHistoriesRepository,
			PlayersRepository playersRepository,
			LeagueClubsRepository leagueClubsRepository,
			LeaguesRepository leaguesRepository,
			TransferAuctionsRepository transferAuctionsRepository,
			TransferBidsRepository transferBidsRepository,
			TransferHistoriesRepository transferHistoriesRepository,
			DomainHelper domainHelper)
		{
			_context = context;
			_clubsRepository = clubsRepository;
			_coachesRepository = coachesRepository;
			_stadiumsRepository = stadiumsRepository;
			_matchesRepository = matchesRepository;
			_matchStatusHistoriesRepository = matchStatusHistoriesRepository;
			_playersRepository = playersRepository;
			_leagueClubsRepository = leagueClubsRepository;
			_leaguesRepository = leaguesRepository;
			_transferAuctionsRepository = transferAuctionsRepository;
			_transferBidsRepository = transferBidsRepository;
			_transferHistoriesRepository = transferHistoriesRepository;
			_domainHelper = domainHelper;
		}

		[HttpGet]
		public async Task<IActionResult> GetClubById([FromQuery] int clubId)
		{
			var club = await _clubsRepository.GetById(clubId, activeOnly: false);
			if (club == null)
			{
				return Conflict("Клуб не знайдено");
			}

			var coach = await _coachesRepository.GetById(club.CoachId, activeOnly: false);
			var stadium = await _stadiumsRepository.GetById(club.StadiumId, activeOnly: false);
			var matches = await _matchesRepository.GetByClubId(clubId);
			var players = await _playersRepository.GetActivePlayersByClubId(clubId);

			var clubIds = matches.SelectMany(m => new[] { m.HomeClubId, m.AwayClubId }).Distinct();
			var clubsDict = await _clubsRepository.GetByIds(clubIds);
			var statusHistories = await _matchStatusHistoriesRepository.GetByMatchIds(matches.Select(m => m.MatchId));

			string? fullLogoPath = ImageUrlHelper.ResolveImageUrl(
				Request.Scheme,
				Request.Host.Value,
				"clubs",
				club.LogoPhoto,
				"default_club.png");

			var futureMatches = _domainHelper.BuildMatchPreviews(
				matches.Where(m => m.MatchStatus == MatchStatus.Scheduled).OrderBy(m => m.PlannedDate),
				clubsDict,
				statusHistories,
				Request.Scheme,
				Request.Host.Value);

			var resultMatches = _domainHelper.BuildMatchPreviews(
				matches.Where(m => m.MatchStatus != MatchStatus.Scheduled).OrderByDescending(m => m.PlannedDate),
				clubsDict,
				statusHistories,
				Request.Scheme,
				Request.Host.Value);

			return Ok(new ClubDTO
			{
				ClubId = club.ClubId,
				CoachId = club.CoachId,
				CoachName = coach?.Name ?? string.Empty,
				ClubName = club.Name,
				LogoPhoto = fullLogoPath,
				StadiumInfo = new StadiumInfo
				{
					StadiumId = club.StadiumId,
					StadiumName = stadium?.Name ?? string.Empty,
					Capacity = stadium?.Capacity ?? 0,
					Country = stadium?.Country ?? string.Empty,
					City = stadium?.City ?? string.Empty
				},
				MatchPreviewsFuture = futureMatches,
				MatchPreviewsResults = resultMatches,
				PlayerPreviews = players.Select(p => new ClubPlayerPreview
				{
					PlayerId = p.PlayerId,
					FullName = p.FullName,
					PlayerPosition = p.Position
				}).ToList()
			});
		}

		[HttpPost("create-club")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> CreateClub([FromForm] ClubCreateRequest request)
		{
			if (string.IsNullOrWhiteSpace(request.Name))
				return Conflict("Назва клубу не може бути порожньою");

			try
			{
				var coach = await _coachesRepository.GetById(request.CoachId, activeOnly: true);
				if (coach == null) return Conflict("Обраного тренера не знайдено або його деактивовано");

				var stadium = await _stadiumsRepository.GetById(request.StadiumId, activeOnly: true);
				if (stadium == null) return Conflict("Обраний стадіон не знайдено або його деактивовано");

				string? fileName = null;
				if (request.LogoFile != null)
				{
					fileName = await ImageManager.SaveImageAsync(request.LogoFile, "clubs");
				}

				Result<Club> club = await _clubsRepository.CreateClub(new ClubCreateDTO
				{
					Name = request.Name.Trim(),
					CoachId = request.CoachId,
					StadiumId = request.StadiumId,
					LogoPhoto = fileName
				});

				if (club.ErrorMessage != null) return Conflict(club.ErrorMessage);
				return Ok(club.Entity);
			}
			catch (Exception ex)
			{
				return Conflict(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка створення клубу"));
			}
		}

		[HttpGet("previews")]
		public async Task<IActionResult> GetClubPreviews()
		{
			Result<List<ClubPreviewDTO>> clubs = await _clubsRepository.GetAllClubs(true);
			return clubs.ErrorMessage != null ? Conflict(clubs.ErrorMessage) : Ok(clubs.Entity);
		}

		[HttpGet("league-previews")]
		public async Task<IActionResult> GetLeagueClubPreviews()
		{
			Result<List<LeagueClubPreviewDTO>> clubs = await _clubsRepository.GetAllLeagueClubs(true);
			return clubs.ErrorMessage != null ? Conflict(clubs.ErrorMessage) : Ok(clubs.Entity);
		}

		[HttpPut("update-club")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> UpdateClub([FromForm] ClubUpdateRequest request)
		{
			if (string.IsNullOrWhiteSpace(request.Name))
				return Conflict("Назва клубу не може бути порожньою");

			try
			{
				var club = await _clubsRepository.GetById(request.ClubId, activeOnly: false);
				if (club == null) return Conflict("Клуб не знайдено");

				var coach = await _coachesRepository.GetById(request.CoachId, activeOnly: true);
				if (coach == null) return Conflict("Обраного тренера не знайдено або його деактивовано");

				var stadium = await _stadiumsRepository.GetById(request.StadiumId, activeOnly: true);
				if (stadium == null) return Conflict("Обраний стадіон не знайдено або його деактивовано");

				string? fileName = null;
				if (request.LogoFile != null)
				{
					fileName = await ImageManager.SaveImageAsync(request.LogoFile, "clubs");
				}

				Result<Club> result = await _clubsRepository.UpdateClub(club, new ClubUpdateDTO
				{
					ClubId = request.ClubId,
					Name = request.Name.Trim(),
					CoachId = request.CoachId,
					StadiumId = request.StadiumId,
					LogoPhoto = fileName
				});

				if (result.ErrorMessage != null) return Conflict(result.ErrorMessage);
				return Ok(result.Entity);
			}
			catch (Exception ex)
			{
				return Conflict(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка оновлення клубу"));
			}
		}

		[HttpDelete("deactivate/{clubId}")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> DeactivateClub(int clubId)
		{
			await using var transaction = await _context.Database.BeginTransactionAsync();
			try
			{
				var club = await _clubsRepository.GetById(clubId, activeOnly: false);
				if (club == null) return Conflict("Клуб не знайдено");
				if (club.DeletedAt != null) return Conflict("Клуб вже деактивовано");

				if (await _matchesRepository.HasLiveMatchesForClub(clubId))
				{
					return Conflict("Неможливо деактивувати клуб: є матчі, що тривають");
				}

				if (await _transferAuctionsRepository.HasBlockingAuctionForClub(clubId))
				{
					return Conflict("Неможливо деактивувати клуб: у клубу є незавершені трансферні аукціони");
				}

				var activeAuctionIds = await _transferAuctionsRepository.GetActiveAuctionIds();
				if (await _transferBidsRepository.HasAnyOnAuctionsForClub(clubId, activeAuctionIds))
				{
					return Conflict("Неможливо деактивувати клуб: клуб має ставки у незавершених аукціонах");
				}

				bool hasAnyHistory =
					await _matchesRepository.HasAnyMatchesForClub(clubId) ||
					await _leagueClubsRepository.HasAnyForClub(clubId) ||
					await _leaguesRepository.HasAnyWonByClub(clubId) ||
					await _transferAuctionsRepository.HasAnyForClub(clubId) ||
					await _transferBidsRepository.HasAnyForClub(clubId) ||
					await _transferHistoriesRepository.HasAnyForClub(clubId);

				if (!hasAnyHistory)
				{
					await _playersRepository.ReleasePlayersFromClub(clubId);
					await _clubsRepository.RemoveClub(club);
				}
				else
				{
					var scheduledMatches = await _matchesRepository.GetScheduledByClubId(clubId);
					DateTime now = DateTime.UtcNow;
					var historyEntries = new List<MatchStatusHistory>();
					var affectedLeagueIds = new HashSet<int>();

					foreach (var match in scheduledMatches)
					{
						match.MatchStatus = MatchStatus.Finished;
						match.HomeGoalsCount = 0;
						match.AwayGoalsCount = 0;
						affectedLeagueIds.Add(match.LeagueId);

						historyEntries.Add(new MatchStatusHistory
						{
							MatchId = match.MatchId,
							MatchStatus = MatchStatus.Finished,
							ChangedAt = now
						});
					}

					if (scheduledMatches.Count > 0)
					{
						await _matchesRepository.SaveChangesAsync();
						await _matchStatusHistoriesRepository.AddRange(historyEntries);
					}

					await _clubsRepository.SoftDeleteClub(club);

					foreach (int leagueId in affectedLeagueIds)
					{
						await _domainHelper.TryUpdateLeagueWinnerIfFinishedAsync(leagueId);
					}
				}

				await transaction.CommitAsync();
				return Ok(new { message = "Клуб успішно деактивовано, заплановані матчі завершено 0:0" });
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				return Conflict(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка деактивації клубу"));
			}
		}
	}
}
