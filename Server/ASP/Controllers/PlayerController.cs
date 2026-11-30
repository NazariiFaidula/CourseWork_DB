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
	[Route("goalasso-football/players")]
	public class PlayerController : Controller
	{
		private readonly PostgresContext _context;
		private readonly PlayersRepository _playersRepository;
		private readonly ClubsRepository _clubsRepository;
		private readonly SquadsRepository _squadsRepository;
		private readonly TransferAuctionsRepository _transferAuctionsRepository;
		private readonly TransferHistoriesRepository _transferHistoriesRepository;
		private readonly DomainHelper _domainHelper;

		public PlayerController(
			PostgresContext context,
			PlayersRepository playersRepository,
			ClubsRepository clubsRepository,
			SquadsRepository squadsRepository,
			TransferAuctionsRepository transferAuctionsRepository,
			TransferHistoriesRepository transferHistoriesRepository,
			DomainHelper domainHelper)
		{
			_context = context;
			_playersRepository = playersRepository;
			_clubsRepository = clubsRepository;
			_squadsRepository = squadsRepository;
			_transferAuctionsRepository = transferAuctionsRepository;
			_transferHistoriesRepository = transferHistoriesRepository;
			_domainHelper = domainHelper;
		}

		[HttpGet]
		public async Task<IActionResult> GetPlayerById([FromQuery] int playerId)
		{
			var player = await _playersRepository.GetById(playerId, activeOnly: true);
			if (player == null)
			{
				return NotFound("Гравця не знайдено");
			}

			Club? club = player.ClubId.HasValue
				? await _clubsRepository.GetById(player.ClubId.Value, activeOnly: false)
				: null;

			string? fullPhotoUrl = ImageUrlHelper.ResolveImageUrl(
				Request.Scheme,
				Request.Host.Value,
				"players",
				player.Photo,
				"default_player.png");

			return Ok(new PlayerDTO
			{
				PlayerId = player.PlayerId,
				FullName = player.FullName,
				Photo = fullPhotoUrl,
				ClubInfo = club == null ? null : new ClubShortInfo
				{
					ClubId = club.ClubId,
					ClubName = club.Name
				},
				Country = player.Country,
				BirthDate = player.BirthDate,
				Cost = player.Cost,
				Position = player.Position,
				ContractEndDate = player.ContractEndDate
			});
		}

		[HttpGet("full-info")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> GetFullPlayerById([FromQuery] int playerId)
		{
			var player = await _playersRepository.GetById(playerId, activeOnly: true);
			if (player == null)
			{
				return NotFound("Гравця не знайдено");
			}

			string? fullPhotoUrl = ImageUrlHelper.ResolveImageUrl(
				Request.Scheme,
				Request.Host.Value,
				"players",
				player.Photo,
				"default_player.png");

			return Ok(new PlayerUpdateDTO
			{
				PlayerId = player.PlayerId,
				FullName = player.FullName,
				ShirtName = player.ShirtName,
				BirthDate = player.BirthDate,
				Country = player.Country,
				Position = player.Position,
				ClubId = player.ClubId,
				MarketValue = player.Cost,
				ContractEndDate = player.ContractEndDate,
				Photo = fullPhotoUrl
			});
		}

		[HttpPost("create-player")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> CreatePlayer([FromForm] PlayerCreateRequest request)
		{
			if (string.IsNullOrWhiteSpace(request.FullName) ||
				string.IsNullOrWhiteSpace(request.ShirtName) ||
				string.IsNullOrWhiteSpace(request.Country))
			{
				return Conflict("ПІБ, ім'я на футболці та країна гравця не можуть бути порожніми");
			}

			await using var transaction = await _context.Database.BeginTransactionAsync();
			try
			{
				if (request.ClubId.HasValue)
				{
					var club = await _clubsRepository.GetById(request.ClubId.Value, activeOnly: true);
					if (club == null) return Conflict("Обраний клуб не знайдено або деактивовано");
				}

				string? fileName = null;
				if (request.PhotoFile != null)
				{
					fileName = await ImageManager.SaveImageAsync(request.PhotoFile, "players");
				}

				var result = await _playersRepository.CreatePlayer(new PlayerCreateDTO
				{
					FullName = request.FullName.Trim(),
					ShirtName = request.ShirtName.Trim(),
					BirthDate = DateOnly.FromDateTime(request.BirthDate),
					Country = request.Country.Trim(),
					Position = request.Position,
					ClubId = request.ClubId,
					MarketValue = request.MarketValue,
					ContractEndDate = request.ContractEndDate.HasValue
						? DateOnly.FromDateTime(request.ContractEndDate.Value)
						: null,
					Photo = fileName
				});

				if (result.ErrorMessage != null)
				{
					await transaction.RollbackAsync();
					return Conflict(result.ErrorMessage);
				}

				var createdPlayer = result.Entity!;

				if (createdPlayer.ClubId.HasValue)
				{
					await _transferHistoriesRepository.Create(new TransferHistory
					{
						PlayerId = createdPlayer.PlayerId,
						FromClubId = null,
						ToClubId = createdPlayer.ClubId.Value,
						TransferAuctionId = null,
						TransferFee = 0,
						ContractSignedAt = DateTime.UtcNow
					});
				}

				await transaction.CommitAsync();
				return Ok(createdPlayer);
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				return Conflict(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка створення гравця"));
			}
		}

		[HttpPut("update/{id}")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> UpdatePlayer(int id, [FromForm] PlayerUpdateRequest request)
		{
			if (string.IsNullOrWhiteSpace(request.FullName) ||
				string.IsNullOrWhiteSpace(request.ShirtName) ||
				string.IsNullOrWhiteSpace(request.Country))
			{
				return Conflict("ПІБ, ім'я на футболці та країна гравця не можуть бути порожніми");
			}

			await using var transaction = await _context.Database.BeginTransactionAsync();
			try
			{
				var player = await _playersRepository.GetById(id, activeOnly: true);
				if (player == null) return Conflict("Гравця не знайдено");

				int? oldClubId = player.ClubId;
				bool clubChanged = oldClubId != request.ClubId;

				if (clubChanged)
				{
					string? matchLockError = await _domainHelper.EnsurePlayerNotLockedInMatchesAsync(id);
					if (matchLockError != null) return Conflict(matchLockError);

					if (await _transferAuctionsRepository.HasBlockingAuctionForPlayer(id))
					{
						return Conflict("Неможливо змінити клуб гравця, поки він бере участь у незавершеному трансферному аукціоні");
					}

					if (request.ClubId.HasValue)
					{
						var targetClub = await _clubsRepository.GetById(request.ClubId.Value, activeOnly: true);
						if (targetClub == null) return Conflict("Обраний клуб не знайдено або деактивовано");
					}
				}

				string? fileName = null;
				if (request.PhotoFile != null)
				{
					fileName = await ImageManager.SaveImageAsync(request.PhotoFile, "players");
				}

				var result = await _playersRepository.UpdatePlayer(player, new PlayerUpdateDTO
				{
					PlayerId = id,
					FullName = request.FullName.Trim(),
					ShirtName = request.ShirtName.Trim(),
					Country = request.Country.Trim(),
					Position = request.Position,
					ClubId = request.ClubId,
					MarketValue = request.MarketValue,
					ContractEndDate = request.ContractEndDate,
					Photo = fileName
				});

				if (result.ErrorMessage != null)
				{
					await transaction.RollbackAsync();
					return Conflict(result.ErrorMessage);
				}

				if (clubChanged && request.ClubId.HasValue)
				{
					await _transferHistoriesRepository.Create(new TransferHistory
					{
						PlayerId = player.PlayerId,
						FromClubId = oldClubId,
						ToClubId = request.ClubId.Value,
						TransferAuctionId = null,
						TransferFee = 0,
						ContractSignedAt = DateTime.UtcNow
					});
				}

				await transaction.CommitAsync();
				return Ok(result.Entity);
			}
			catch (Exception ex)
			{
				await transaction.RollbackAsync();
				return Conflict(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка оновлення гравця"));
			}
		}

		[HttpDelete("delete/{id}")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> DeletePlayer(int id)
		{
			try
			{
				var player = await _playersRepository.GetById(id, activeOnly: true);
				if (player == null) return Conflict("Гравця не знайдено");

				if (player.ClubId != null)
				{
					return Conflict("Неможливо видалити гравця, який перебуває у складі клубу. Спочатку розірвіть контракт.");
				}

				string? matchLockError = await _domainHelper.EnsurePlayerNotLockedInMatchesAsync(id);
				if (matchLockError != null) return Conflict(matchLockError);

				if (await _transferAuctionsRepository.HasBlockingAuctionForPlayer(id))
				{
					return Conflict("Неможливо видалити гравця, поки триває або не завершено трансферний аукціон");
				}

				bool hasAnyHistory =
					await _squadsRepository.HasAnyForPlayer(id) ||
					await _transferAuctionsRepository.HasAnyForPlayer(id) ||
					await _transferHistoriesRepository.HasAnyForPlayer(id);

				if (!hasAnyHistory)
				{
					await _playersRepository.RemovePlayer(player);
				}
				else
				{
					await _playersRepository.SoftDeletePlayer(player);
				}

				return Ok(new { message = "Гравця успішно видалено/деактивовано" });
			}
			catch (Exception ex)
			{
				return Conflict(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка при видаленні гравця"));
			}
		}
	}
}
