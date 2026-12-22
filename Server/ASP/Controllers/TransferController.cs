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
	[Route("goalasso-football/transfers")]
	public class TransferController : ControllerBase
	{
		private readonly PostgresContext _context;
		private readonly TransferWindowsRepository _windowsRepository;
		private readonly TransferAuctionsRepository _auctionsRepository;
		private readonly TransferAuctionStatusHistoriesRepository _auctionHistoriesRepository;
		private readonly TransferBidsRepository _bidsRepository;
		private readonly TransferHistoriesRepository _transferHistoriesRepository;
		private readonly PlayersRepository _playersRepository;
		private readonly ClubsRepository _clubsRepository;
		private readonly DomainHelper _domainHelper;

		public TransferController(
			PostgresContext context,
			TransferWindowsRepository windowsRepository,
			TransferAuctionsRepository auctionsRepository,
			TransferAuctionStatusHistoriesRepository auctionHistoriesRepository,
			TransferBidsRepository bidsRepository,
			TransferHistoriesRepository transferHistoriesRepository,
			PlayersRepository playersRepository,
			ClubsRepository clubsRepository,
			DomainHelper domainHelper)
		{
			_context = context;
			_windowsRepository = windowsRepository;
			_auctionsRepository = auctionsRepository;
			_auctionHistoriesRepository = auctionHistoriesRepository;
			_bidsRepository = bidsRepository;
			_transferHistoriesRepository = transferHistoriesRepository;
			_playersRepository = playersRepository;
			_clubsRepository = clubsRepository;
			_domainHelper = domainHelper;
		}

		[HttpGet("windows")]
		[Authorize(Roles = "Admin,Coach")]
		public async Task<IActionResult> GetWindows()
		{
			var windows = await _windowsRepository.GetAll();
			var counts = await _auctionsRepository.GetCountsByWindowIds(windows.Select(w => w.TransferWindowId));

			var result = windows.Select(w => new TransferWindowPreviewDTO
			{
				TransferWindowId = w.TransferWindowId,
				Name = w.Name,
				Status = w.Status,
				OpenedAt = w.OpenedAt,
				ClosedAt = w.ClosedAt,
				AuctionsCount = counts.TryGetValue(w.TransferWindowId, out int cnt) ? cnt : 0
			}).ToList();

			return Ok(result);
		}

		[HttpPost("windows/open")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> OpenWindow([FromBody] TransferWindowCreateDTO dto)
		{
			if (string.IsNullOrWhiteSpace(dto.Name))
			{
				return BadRequest("Назва трансферного вікна не може бути порожньою");
			}

			try
			{
				var window = await _windowsRepository.Create(new TransferWindow
				{
					Name = dto.Name.Trim(),
					Status = TransferWindowStatus.Open,
					OpenedAt = DateTime.UtcNow,
					ClosedAt = null
				});

				return Ok(new TransferWindowPreviewDTO
				{
					TransferWindowId = window.TransferWindowId,
					Name = window.Name,
					Status = window.Status,
					OpenedAt = window.OpenedAt,
					ClosedAt = window.ClosedAt,
					AuctionsCount = 0
				});
			}
			catch (Exception ex)
			{
				return Conflict(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка відкриття трансферного вікна"));
			}
		}

		[HttpPost("windows/{windowId}/close")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> CloseWindow(int windowId)
		{
			try
			{
				var window = await _windowsRepository.GetById(windowId);
				if (window == null) return NotFound("Трансферне вікно не знайдено");

				if (window.Status == TransferWindowStatus.Closed)
					return BadRequest("Трансферне вікно вже закрите");

				await _windowsRepository.Close(window, DateTime.UtcNow);

				return Ok(new { message = "Трансферне вікно закрито" });
			}
			catch (Exception ex)
			{
				return Conflict(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка закриття трансферного вікна"));
			}
		}

		[HttpGet("auctions/window/{windowId}")]
		[Authorize(Roles = "Admin,Coach")]
		public async Task<IActionResult> GetAuctionsByWindow(
			int windowId,
			[FromQuery] TransferAuctionStatus? status = null,
			[FromQuery] string? scope = null)
		{
			var window = await _windowsRepository.GetById(windowId);
			if (window == null) return NotFound("Трансферне вікно не знайдено");

			string normalizedScope = string.IsNullOrWhiteSpace(scope) ? "all" : scope.Trim().ToLowerInvariant();
			int? sellerClubId = null;
			int? bidderClubId = null;

			if (normalizedScope != "all")
			{
				if (normalizedScope != "myauctions" && normalizedScope != "mybids")
				{
					return BadRequest("Некоректний параметр фільтрації аукціонів");
				}

				if (User.Identity?.IsAuthenticated != true || !User.IsInRole("Coach"))
				{
					return StatusCode(403, "Цей фільтр доступний лише тренерам");
				}

				var (_, coachClub, authError) = await _domainHelper.GetAuthenticatedCoachAndClubAsync(User);
				if (authError != null) return StatusCode(403, authError);

				if (normalizedScope == "myauctions")
				{
					sellerClubId = coachClub!.ClubId;
				}
				else
				{
					bidderClubId = coachClub!.ClubId;
				}
			}

			var auctions = await _auctionsRepository.GetByWindowId(windowId, status, sellerClubId, bidderClubId);
			var previews = await BuildAuctionPreviewsAsync(auctions);
			return Ok(previews);
		}

		[HttpGet("auctions/{auctionId}")]
		[Authorize(Roles = "Admin,Coach")]
		public async Task<IActionResult> GetAuctionById(int auctionId)
		{
			var auction = await _auctionsRepository.GetById(auctionId);
			if (auction == null) return NotFound("Аукціон не знайдено");

			var window = await _windowsRepository.GetById(auction.TransferWindowId);
			var player = await _playersRepository.GetById(auction.PlayerId, activeOnly: false);
			var bids = await _bidsRepository.GetByAuctionId(auctionId);

			var clubIds = bids.Select(b => b.BidderClubId).Append(auction.SellerClubId);
			var clubs = await _clubsRepository.GetByIds(clubIds);

			clubs.TryGetValue(auction.SellerClubId, out var sellerClub);

			string scheme = Request.Scheme;
			string host = Request.Host.Value;

			var bidDtos = bids.Select(b =>
			{
				clubs.TryGetValue(b.BidderClubId, out var bidderClub);
				return new TransferBidDTO
				{
					TransferBidId = b.TransferBidId,
					BidderClubId = b.BidderClubId,
					BidderClubName = bidderClub?.Name ?? string.Empty,
					BidderClubLogo = ImageUrlHelper.ResolveImageUrl(scheme, host, "clubs", bidderClub?.LogoPhoto, "default_club.png"),
					Amount = b.Amount,
					CreatedAt = b.CreatedAt
				};
			}).ToList();

			bool isAdmin = User.Identity?.IsAuthenticated == true && User.IsInRole("Admin");
			bool canViewStatusHistory = isAdmin;

			if (!canViewStatusHistory && User.Identity?.IsAuthenticated == true && User.IsInRole("Coach"))
			{
				var (_, coachClub, authError) = await _domainHelper.GetAuthenticatedCoachAndClubAsync(User);
				if (authError == null && coachClub != null)
				{
					bool isSellerClub = coachClub.ClubId == auction.SellerClubId;
					bool isWinningClub = bidDtos.Count > 0
						&& (auction.Status == TransferAuctionStatus.Approved || auction.Status == TransferAuctionStatus.Completed)
						&& coachClub.ClubId == bidDtos[0].BidderClubId;

					canViewStatusHistory = isSellerClub || isWinningClub;
				}
			}

			var statusHistoryDtos = new List<TransferAuctionStatusHistoryDTO>();

			if (canViewStatusHistory)
			{
				var statusHistories = await _auctionHistoriesRepository.GetByAuctionId(auctionId);
				statusHistoryDtos = statusHistories.Select(h => new TransferAuctionStatusHistoryDTO
				{
					Status = h.Status,
					ChangedAt = h.ChangedAt
				}).ToList();
			}

			return Ok(new TransferAuctionDTO
			{
				TransferAuctionId = auction.TransferAuctionId,
				TransferWindowId = auction.TransferWindowId,
				TransferWindowName = window?.Name ?? string.Empty,
				PlayerId = auction.PlayerId,
				PlayerName = player?.FullName ?? string.Empty,
				PlayerPhoto = ImageUrlHelper.ResolveImageUrl(scheme, host, "players", player?.Photo, "default_player.png"),
				Position = player?.Position ?? default,
				SellerClubId = auction.SellerClubId,
				SellerClubName = sellerClub?.Name ?? string.Empty,
				SellerClubLogo = ImageUrlHelper.ResolveImageUrl(scheme, host, "clubs", sellerClub?.LogoPhoto, "default_club.png"),
				StartingPrice = auction.StartingPrice,
				CurrentHighestBid = bidDtos.Count > 0 ? bidDtos[0].Amount : null,
				Status = auction.Status,
				CreatedAt = auction.CreatedAt,
				StatusHistory = statusHistoryDtos,
				Bids = bidDtos
			});
		}

		[HttpPost("auctions/create")]
		[Authorize(Roles = "Coach")]
		public async Task<IActionResult> CreateAuction([FromBody] TransferAuctionCreateDTO dto)
		{
			if (dto.StartingPrice <= 0)
			{
				return BadRequest("Початкова ціна має бути додатною");
			}

			var (_, coachClub, authError) = await _domainHelper.GetAuthenticatedCoachAndClubAsync(User);
			if (authError != null) return StatusCode(403, authError);

			if (coachClub!.ClubId != dto.SellerClubId)
			{
				return StatusCode(403, "Ви можете виставляти на аукціон лише гравців свого клубу");
			}

			string? lockError = await _domainHelper.EnsurePlayerNotLockedInMatchesAsync(dto.PlayerId);
			if (lockError != null) return Conflict(lockError);

			var openWindow = await _windowsRepository.GetOpenWindow();
			if (openWindow == null)
			{
				return Conflict("Немає відкритого трансферного вікна для створення аукціону");
			}

			await using var transaction = await _context.Database.BeginTransactionAsync();
			try
			{
				DateTime now = DateTime.UtcNow;

				var auction = await _auctionsRepository.Create(new TransferAuction
				{
					TransferWindowId = openWindow.TransferWindowId,
					PlayerId = dto.PlayerId,
					SellerClubId = dto.SellerClubId,
					StartingPrice = dto.StartingPrice,
					Status = TransferAuctionStatus.Active,
					CreatedAt = now
				});

				await _auctionHistoriesRepository.Add(auction.TransferAuctionId, TransferAuctionStatus.Active, now);

				await transaction.CommitAsync();
				return Ok(new { message = "Гравця успішно виставлено на аукціон", transferAuctionId = auction.TransferAuctionId });
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				return Conflict(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка створення аукціону"));
			}
		}

		[HttpPut("auctions/update-status")]
		[Authorize(Roles = "Admin,Coach")]
		public async Task<IActionResult> UpdateAuctionStatus([FromBody] TransferAuctionStatusUpdateDTO dto)
		{
			var auction = await _auctionsRepository.GetById(dto.TransferAuctionId);
			if (auction == null) return NotFound("Аукціон не знайдено");

			if (auction.Status == dto.Status)
			{
				return BadRequest("Аукціон вже перебуває у цьому статусі");
			}

			bool isAdmin = User.IsInRole("Admin");

			if (!isAdmin)
			{
				var (_, coachClub, authError) = await _domainHelper.GetAuthenticatedCoachAndClubAsync(User);
				if (authError != null) return StatusCode(403, authError);

				if (coachClub!.ClubId != auction.SellerClubId)
				{
					return StatusCode(403, "Ви можете керувати лише аукціонами власного клубу");
				}

				if (dto.Status != TransferAuctionStatus.Cancelled)
				{
					return StatusCode(403, "Тренер може лише скасувати активний аукціон свого клубу");
				}
			}
			else if (dto.Status == TransferAuctionStatus.Completed)
			{
				return BadRequest("Для завершення трансферу та підписання контракту використовуйте метод завершення трансферу");
			}

			await using var transaction = await _context.Database.BeginTransactionAsync();
			try
			{
				await _auctionsRepository.UpdateStatus(auction, dto.Status);
				await _auctionHistoriesRepository.Add(auction.TransferAuctionId, dto.Status, DateTime.UtcNow);

				await transaction.CommitAsync();
				return Ok(new { message = "Статус аукціону успішно оновлено" });
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				return Conflict(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка оновлення статусу аукціону"));
			}
		}

		[HttpPost("auctions/complete")]
		[Authorize(Roles = "Coach")]
		public async Task<IActionResult> CompleteTransfer([FromBody] CompleteTransferDTO dto)
		{
			if (dto.ContractEndDate <= DateOnly.FromDateTime(DateTime.UtcNow))
			{
				return BadRequest("Дата завершення контракту має бути у майбутньому");
			}

			if (dto.NewCost.HasValue && dto.NewCost.Value <= 0)
			{
				return BadRequest("Нова вартість гравця має бути додатною");
			}

			var auction = await _auctionsRepository.GetById(dto.TransferAuctionId);
			if (auction == null) return NotFound("Аукціон не знайдено");

			var highestBid = await _bidsRepository.GetHighestBid(dto.TransferAuctionId);
			if (highestBid == null)
			{
				return Conflict("На цей аукціон немає жодної ставки");
			}

			if (dto.WinningBidId != 0 && dto.WinningBidId != highestBid.TransferBidId)
			{
				return Conflict("Підписати контракт можна лише за найвищою ставкою аукціону");
			}

			var (_, coachClub, authError) = await _domainHelper.GetAuthenticatedCoachAndClubAsync(User);
			if (authError != null) return StatusCode(403, authError);

			if (coachClub!.ClubId != highestBid.BidderClubId)
			{
				return StatusCode(403, "Підписати контракт може лише тренер клубу, який зробив найвищу ставку");
			}

			var player = await _playersRepository.GetById(auction.PlayerId, activeOnly: true);
			if (player == null)
			{
				return Conflict("Гравця не знайдено або його видалено");
			}

			string? lockError = await _domainHelper.EnsurePlayerNotLockedInMatchesAsync(player.PlayerId);
			if (lockError != null) return Conflict(lockError);

			await using var transaction = await _context.Database.BeginTransactionAsync();
			try
			{
				DateTime now = DateTime.UtcNow;

				await _auctionsRepository.UpdateStatus(auction, TransferAuctionStatus.Completed);
				await _auctionHistoriesRepository.Add(auction.TransferAuctionId, TransferAuctionStatus.Completed, now);

				int updatedCost = dto.NewCost ?? highestBid.Amount;
				await _playersRepository.UpdateAfterTransfer(player, highestBid.BidderClubId, dto.ContractEndDate, updatedCost);

				await _transferHistoriesRepository.Create(new TransferHistory
				{
					PlayerId = player.PlayerId,
					FromClubId = auction.SellerClubId,
					ToClubId = highestBid.BidderClubId,
					TransferAuctionId = auction.TransferAuctionId,
					TransferFee = highestBid.Amount,
					ContractSignedAt = now
				});

				await transaction.CommitAsync();
				return Ok(new { message = "Контракт підписано, трансфер успішно завершено" });
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				return Conflict(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка завершення трансферу"));
			}
		}

		[HttpPost("bids")]
		[Authorize(Roles = "Coach")]
		public async Task<IActionResult> PlaceBid([FromBody] TransferBidCreateDTO dto)
		{
			if (dto.Amount <= 0)
			{
				return BadRequest("Сума ставки має бути додатною");
			}

			if (dto.BidderClubId <= 0)
			{
				return BadRequest("Некоректний ідентифікатор клубу");
			}

			var auction = await _auctionsRepository.GetById(dto.TransferAuctionId);
			if (auction == null)
			{
				return NotFound("Аукціон не знайдено");
			}

			var (_, coachClub, authError) = await _domainHelper.GetAuthenticatedCoachAndClubAsync(User);
			if (authError != null) return StatusCode(403, authError);

			if (coachClub!.ClubId != dto.BidderClubId)
			{
				return StatusCode(403, "Ви можете робити ставки лише від імені власного клубу");
			}

			try
			{
				var bid = await _bidsRepository.Create(new TransferBid
				{
					TransferAuctionId = dto.TransferAuctionId,
					BidderClubId = dto.BidderClubId,
					Amount = dto.Amount,
					CreatedAt = DateTime.UtcNow
				});

				return Ok(new { message = "Ставку успішно прийнято", transferBidId = bid.TransferBidId });
			}
			catch (Exception ex)
			{
				return Conflict(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка створення ставки"));
			}
		}

		[HttpGet("history/player/{playerId}")]
		[Authorize]
		public async Task<IActionResult> GetPlayerTransferHistory(int playerId)
		{
			var player = await _playersRepository.GetById(playerId, activeOnly: false);
			if (player == null) return NotFound("Гравця не знайдено");

			var history = await _transferHistoriesRepository.GetByPlayerId(playerId);
			var clubIds = history
				.SelectMany(h => new[] { h.FromClubId, h.ToClubId })
				.Where(id => id.HasValue)
				.Select(id => id!.Value)
				.Distinct();

			var clubs = await _clubsRepository.GetByIds(clubIds);

			var result = history.Select(h =>
			{
				string? fromClubName = h.FromClubId.HasValue && clubs.TryGetValue(h.FromClubId.Value, out var fromClub)
					? fromClub.Name
					: null;

				string? toClubName = h.ToClubId.HasValue && clubs.TryGetValue(h.ToClubId.Value, out var toClub)
					? toClub.Name
					: null;

				return new TransferHistoryDTO
				{
					TransferHistoryId = h.TransferHistoryId,
					PlayerId = h.PlayerId,
					PlayerName = player.FullName,
					FromClubId = h.FromClubId,
					FromClubName = fromClubName,
					ToClubId = h.ToClubId,
					ToClubName = toClubName,
					TransferAuctionId = h.TransferAuctionId,
					TransferFee = h.TransferFee,
					ContractSignedAt = h.ContractSignedAt
				};
			}).ToList();

			return Ok(result);
		}

		private async Task<List<TransferAuctionPreviewDTO>> BuildAuctionPreviewsAsync(List<TransferAuction> auctions)
		{
			if (auctions.Count == 0)
			{
				return new List<TransferAuctionPreviewDTO>();
			}

			var auctionIds = auctions.Select(a => a.TransferAuctionId).ToList();
			var bids = await _bidsRepository.GetByAuctionIds(auctionIds);
			var bidsByAuction = bids.GroupBy(b => b.TransferAuctionId).ToDictionary(g => g.Key, g => g.ToList());

			var players = await _playersRepository.GetByIds(auctions.Select(a => a.PlayerId));

			var clubIds = auctions.Select(a => a.SellerClubId)
				.Concat(bids.Select(b => b.BidderClubId));
			var clubs = await _clubsRepository.GetByIds(clubIds);

			string scheme = Request.Scheme;
			string host = Request.Host.Value;

			return auctions.Select(a =>
			{
				players.TryGetValue(a.PlayerId, out var player);
				clubs.TryGetValue(a.SellerClubId, out var sellerClub);

				bidsByAuction.TryGetValue(a.TransferAuctionId, out var auctionBids);
				var highestBid = auctionBids?.FirstOrDefault();
				string? highestBidderName = highestBid != null && clubs.TryGetValue(highestBid.BidderClubId, out var bidderClub)
					? bidderClub.Name
					: null;

				return new TransferAuctionPreviewDTO
				{
					TransferAuctionId = a.TransferAuctionId,
					TransferWindowId = a.TransferWindowId,
					PlayerId = a.PlayerId,
					PlayerName = player?.FullName ?? string.Empty,
					PlayerPhoto = ImageUrlHelper.ResolveImageUrl(scheme, host, "players", player?.Photo, "default_player.png"),
					Position = player?.Position ?? default,
					SellerClubId = a.SellerClubId,
					SellerClubName = sellerClub?.Name ?? string.Empty,
					SellerClubLogo = ImageUrlHelper.ResolveImageUrl(scheme, host, "clubs", sellerClub?.LogoPhoto, "default_club.png"),
					StartingPrice = a.StartingPrice,
					CurrentHighestBid = highestBid?.Amount,
					CurrentHighestBidderClubName = highestBidderName,
					BidsCount = auctionBids?.Count ?? 0,
					Status = a.Status,
					CreatedAt = a.CreatedAt
				};
			}).ToList();
		}
	}
}
