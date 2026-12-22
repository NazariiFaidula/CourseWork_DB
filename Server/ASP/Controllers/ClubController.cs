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
		private readonly SquadsRepository _squadsRepository;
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
			SquadsRepository squadsRepository,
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
			_squadsRepository = squadsRepository;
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
				IsDeactivated = club.DeletedAt != null,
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
			string? nameError = InputValidationHelper.ValidateClubName(request.Name);
			if (nameError != null) return Conflict(nameError);

			if (request.LogoFile == null || request.LogoFile.Length == 0)
				return Conflict("Логотип клубу є обов'язковим");

			string? pngError = InputValidationHelper.ValidatePngFile(request.LogoFile);
			if (pngError != null) return Conflict(pngError);

			try
			{
				var coach = await _coachesRepository.GetById(request.CoachId, activeOnly: true);
				if (coach == null) return Conflict("Обраного тренера не знайдено або його деактивовано");

				var stadium = await _stadiumsRepository.GetById(request.StadiumId, activeOnly: true);
				if (stadium == null) return Conflict("Обраний стадіон не знайдено або його деактивовано");

				string fileName = await ImageManager.SaveImageAsync(request.LogoFile, "clubs");

				Result<Club> club = await _clubsRepository.CreateClub(new ClubCreateDTO
				{
					Name = request.Name.Trim(),
					CoachId = request.CoachId,
					StadiumId = request.StadiumId,
					LogoPhoto = fileName
				});

				if (club.ErrorMessage != null) return Conflict(club.ErrorMessage);
				return Ok(new { message = "Клуб успішно створено", clubId = club.Entity!.ClubId });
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
			if (clubs.ErrorMessage != null) return Conflict(clubs.ErrorMessage);

			string scheme = Request.Scheme;
			string host = Request.Host.Value;
			foreach (var club in clubs.Entity!)
			{
				club.LogoPhoto = ImageUrlHelper.ResolveImageUrl(scheme, host, "clubs", club.LogoPhoto, "default_club.png");
			}

			return Ok(clubs.Entity);
		}

		[HttpPut("update-club")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> UpdateClub([FromForm] ClubUpdateRequest request)
		{
			string? nameError = InputValidationHelper.ValidateClubName(request.Name);
			if (nameError != null) return Conflict(nameError);

			if (request.LogoFile != null)
			{
				string? pngError = InputValidationHelper.ValidatePngFile(request.LogoFile);
				if (pngError != null) return Conflict(pngError);
			}

			try
			{
				var club = await _clubsRepository.GetById(request.ClubId, activeOnly: false);
				if (club == null) return Conflict("Клуб не знайдено");

				var coach = await _coachesRepository.GetById(request.CoachId, activeOnly: true);
				if (coach == null) return Conflict("Обраного тренера не знайдено або його деактивовано");

				var stadium = await _stadiumsRepository.GetById(request.StadiumId, activeOnly: true);
				if (stadium == null) return Conflict("Обраний стадіон не знайдено або його деактивовано");

				string? fileName = null;
				if (request.LogoFile != null && request.LogoFile.Length > 0)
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
				return Ok(new { message = "Дані клубу успішно оновлено", clubId = result.Entity!.ClubId });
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

				var reasons = new List<string>();
				if (await _matchesRepository.HasAnyMatchesForClub(clubId))
					reasons.Add("є матчі (заплановані або завершені)");
				if (await _squadsRepository.HasAnyForClub(clubId))
					reasons.Add("клуб фігурує у заявках на матчі");
				if (await _leagueClubsRepository.HasAnyForClub(clubId))
					reasons.Add("клуб зареєстрований у лігах");
				if (await _leaguesRepository.HasAnyWonByClub(clubId))
					reasons.Add("клуб є переможцем ліги");
				if (await _transferAuctionsRepository.HasAnyForClub(clubId))
					reasons.Add("є записи у трансферних аукціонах");
				if (await _transferBidsRepository.HasAnyForClub(clubId))
					reasons.Add("є ставки у трансферних аукціонах");
				if (await _transferHistoriesRepository.HasAnyForClub(clubId))
					reasons.Add("є записи в історії трансферів");

				if (reasons.Count == 0)
				{
					await _playersRepository.ReleasePlayersFromClub(clubId);
					await _clubsRepository.RemoveClub(club);
					await transaction.CommitAsync();
					return Ok(new { deleted = true, message = "Клуб успішно видалено" });
				}

				var scheduledMatches = await _matchesRepository.GetScheduledByClubId(clubId);
				DateTime now = DateTime.UtcNow;
				var historyEntries = new List<MatchStatusHistory>();
				var affectedLeagueIds = new HashSet<int>();

				foreach (var match in scheduledMatches)
				{
					match.MatchStatus = MatchStatus.Finished;
					if (match.HomeClubId == clubId)
					{
						match.HomeGoalsCount = 0;
						match.AwayGoalsCount = 3;
					}
					else
					{
						match.HomeGoalsCount = 3;
						match.AwayGoalsCount = 0;
					}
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

				var releasedPlayerIds = await _playersRepository.ReleasePlayersFromClub(clubId);
				if (releasedPlayerIds.Count > 0)
				{
					var releaseHistories = releasedPlayerIds.Select(playerId => new TransferHistory
					{
						PlayerId = playerId,
						FromClubId = clubId,
						ToClubId = null,
						TransferAuctionId = null,
						TransferFee = 0,
						ContractSignedAt = now
					});
					await _transferHistoriesRepository.CreateRange(releaseHistories);
				}

				await _clubsRepository.SoftDeleteClub(club);

				foreach (int leagueId in affectedLeagueIds)
				{
					await _domainHelper.TryUpdateLeagueWinnerIfFinishedAsync(leagueId);
				}

				await transaction.CommitAsync();
				string reasonText = string.Join("; ", reasons);
				string message = scheduledMatches.Count > 0
					? $"Клуб деактивовано (у запланованих матчах зараховано технічну поразку 0:3, гравців переведено у вільні агенти). Причина: {reasonText}"
					: $"Клуб деактивовано (гравців переведено у вільні агенти). Причина: {reasonText}";

				return Ok(new { deleted = false, message });
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				return Conflict(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка деактивації клубу"));
			}
		}
	}
}
