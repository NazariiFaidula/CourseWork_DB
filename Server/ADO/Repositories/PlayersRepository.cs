using ADO.Models;
using ADO.DTO;
using Microsoft.EntityFrameworkCore;

namespace ADO.Repositories
{
	public class PlayersRepository
	{
		private readonly PostgresContext _context;

		public PlayersRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task<List<PlayerPreviewDTO>> GetClubPlayers(int clubId)
		{
			return await _context.Players
				.Where(p => p.ClubId == clubId && p.DeletedAt == null)
				.Select(p => new PlayerPreviewDTO
				{
					PlayerId = p.PlayerId,
					PlayerName = p.FullName,
					Position = p.Position.ToString()
				})
				.ToListAsync();
		}

		public async Task<Result<PlayerDTO>> GetPlayerById(int playerId, string scheme, string host)
		{
			try
			{
				var player = await _context.Players
					.AsNoTracking()
					.Include(p => p.Club)
					.FirstOrDefaultAsync(p => p.PlayerId == playerId && p.DeletedAt == null);

				if (player == null) return Result<PlayerDTO>.Error("Гравця не знайдено");

				string webRootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
				string playerImagesPath = Path.Combine("images", "players");
				string defaultFileName = "default_player.png";
				string? resultFileName = null;

				if (!string.IsNullOrEmpty(player.Photo))
				{
					string physicalPath = Path.Combine(webRootPath, playerImagesPath, player.Photo);
					if (System.IO.File.Exists(physicalPath)) resultFileName = player.Photo;
				}

				if (resultFileName == null)
				{
					string defaultPath = Path.Combine(webRootPath, playerImagesPath, defaultFileName);
					if (System.IO.File.Exists(defaultPath)) resultFileName = defaultFileName;
				}

				string? fullPhotoUrl = resultFileName != null
					? $"{scheme}://{host}/images/players/{resultFileName}"
					: null;

				return Result<PlayerDTO>.Ok(new PlayerDTO
				{
					PlayerId = player.PlayerId,
					FullName = player.FullName,
					Photo = fullPhotoUrl,
					ClubInfo = player.ClubId == null ? null : new ClubShortInfo { ClubId = player.ClubId.Value, ClubName = player.Club!.Name },
					Country = player.Country,
					BirthDate = player.BirthDate,
					Cost = player.Cost,
					Position = player.Position,
					ContractEndDate = player.ContractEndDate
				});
			}
			catch (Exception) { return Result<PlayerDTO>.Error("Помилка при пошуку гравця"); }
		}

		public async Task<Result<PlayerUpdateDTO>> GetFullPlayerById(int playerId, string scheme, string host)
		{
			try
			{
				var player = await _context.Players
					.AsNoTracking()
					.Include(p => p.Club)
					.FirstOrDefaultAsync(p => p.PlayerId == playerId && p.DeletedAt == null);

				if (player == null) return Result<PlayerUpdateDTO>.Error("Гравця не знайдено");

				string webRootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");
				string playerImagesPath = Path.Combine("images", "players");
				string defaultFileName = "default_player.png";
				string? resultFileName = null;

				if (!string.IsNullOrEmpty(player.Photo))
				{
					string physicalPath = Path.Combine(webRootPath, playerImagesPath, player.Photo);
					if (System.IO.File.Exists(physicalPath)) resultFileName = player.Photo;
				}

				if (resultFileName == null)
				{
					string defaultPath = Path.Combine(webRootPath, playerImagesPath, defaultFileName);
					if (System.IO.File.Exists(defaultPath)) resultFileName = defaultFileName;
				}

				string? fullPhotoUrl = resultFileName != null
					? $"{scheme}://{host}/images/players/{resultFileName}"
					: null;

				return Result<PlayerUpdateDTO>.Ok(new PlayerUpdateDTO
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
			catch (Exception) { return Result<PlayerUpdateDTO>.Error("Помилка при пошуку гравця"); }
		}

		public async Task<Result<Player>> CreatePlayer(PlayerCreateDTO dto)
		{
			if (!ValidateClubContractConsistency(dto.ClubId, dto.MarketValue, dto.ContractEndDate))
				return Result<Player>.Error("Для гравця в клубі обов'язково мають бути вказані вартість та контракт");

			try
			{
				Player newPlayer = new Player
				{
					FullName = dto.FullName,
					ShirtName = dto.ShirtName,
					BirthDate = dto.BirthDate,
					Country = dto.Country,
					Position = dto.Position,
					ClubId = dto.ClubId,
					Cost = dto.MarketValue,
					ContractEndDate = dto.ContractEndDate,
					Photo = dto.Photo
				};

				await _context.Players.AddAsync(newPlayer);
				await _context.SaveChangesAsync();
				return Result<Player>.Ok(newPlayer);
			}
			catch (Exception ex) { return Result<Player>.Error($"Помилка створення: {ex.Message}"); }
		}

		public async Task<Result<Player>> UpdatePlayer(int playerId, PlayerUpdateDTO dto)
		{
			var player = await _context.Players.FirstOrDefaultAsync(p => p.PlayerId == playerId && p.DeletedAt == null);
			if (player == null) return Result<Player>.Error("Гравця не знайдено");

			if (player.ClubId != dto.ClubId)
			{
				var lockCheck = await IsPlayerLockedInMatches(playerId);
				if (!lockCheck.Entity) return Result<Player>.Error(lockCheck.ErrorMessage!);
			}

			if (!ValidateClubContractConsistency(dto.ClubId, dto.MarketValue, dto.ContractEndDate))
				return Result<Player>.Error("Порушено цілісність даних: клуб, ціна та контракт мають бути заповнені одночасно");

			player.FullName = dto.FullName;
			player.ShirtName = dto.ShirtName;
			player.Country = dto.Country;
			player.Position = dto.Position;
			player.ClubId = dto.ClubId;
			player.Cost = dto.MarketValue;
			player.ContractEndDate = dto.ContractEndDate;

			if (!string.IsNullOrEmpty(dto.Photo))
			{
				player.Photo = dto.Photo;
			}

			await _context.SaveChangesAsync();
			return Result<Player>.Ok(player);
		}

		public async Task<Result<bool>> DeletePlayer(int playerId)
		{
			try
			{
				var player = await _context.Players
					.FirstOrDefaultAsync(p => p.PlayerId == playerId && p.DeletedAt == null);

				if (player == null) return Result<bool>.Error("Гравця не знайдено");

				if (player.ClubId != null)
					return Result<bool>.Error("Неможливо видалити гравця, який перебуває у складі клубу. Спочатку розірвіть контракт.");

				var lockCheck = await IsPlayerLockedInMatches(playerId);
				if (!lockCheck.Entity)
					return Result<bool>.Error(lockCheck.ErrorMessage ?? "Гравець заблокований у активних матчах");

				bool hasAnyMatchHistory = await _context.SquadPlayers.AnyAsync(sp => sp.PlayerId == playerId);

				if (!hasAnyMatchHistory)
				{
					_context.Players.Remove(player);
				}
				else
				{
					player.DeletedAt = DateTime.UtcNow;
				}

				await _context.SaveChangesAsync();
				return Result<bool>.Ok(true);
			}
			catch (Exception ex)
			{
				return Result<bool>.Error($"Помилка при видаленні: {ex.Message}");
			}
		}

		private async Task<Result<bool>> IsPlayerLockedInMatches(int playerId)
		{
			var activeParticipation = await _context.SquadPlayers
				.Include(sp => sp.Match)
				.AnyAsync(sp => sp.PlayerId == playerId && (
					sp.Match.MatchStatus == MatchStatus.Live ||
					(sp.Match.MatchStatus == MatchStatus.Scheduled && (sp.PlayerStatus == SquadPlayerStatus.Accepted || sp.PlayerStatus == SquadPlayerStatus.InReview))
				));

			if (activeParticipation)
				return Result<bool>.Error("Дія неможлива: гравець зараз бере участь у матчі або підтверджений на майбутню гру");

			return Result<bool>.Ok(true);
		}

		private bool ValidateClubContractConsistency(int? clubId, int? cost, DateOnly? contractEnd)
		{
			bool allPresent = clubId.HasValue && cost.HasValue && contractEnd.HasValue;
			bool allNull = !clubId.HasValue && !cost.HasValue && !contractEnd.HasValue;

			return allPresent || allNull;
		}
	}
}