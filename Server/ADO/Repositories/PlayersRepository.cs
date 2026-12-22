using ADO.DTO;
using ADO.Models;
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
				.AsNoTracking()
				.Where(p => p.ClubId == clubId && p.DeletedAt == null)
				.Select(p => new PlayerPreviewDTO
				{
					PlayerId = p.PlayerId,
					PlayerName = p.FullName,
					Position = p.Position
				})
				.ToListAsync();
		}

		public async Task<List<Player>> GetActivePlayersByClubId(int clubId)
		{
			return await _context.Players
				.AsNoTracking()
				.Where(p => p.ClubId == clubId && p.DeletedAt == null)
				.ToListAsync();
		}

		public async Task<Player?> GetById(int playerId, bool activeOnly = true)
		{
			return await _context.Players
				.FirstOrDefaultAsync(p => p.PlayerId == playerId && (!activeOnly || p.DeletedAt == null));
		}

		public async Task<Dictionary<int, Player>> GetByIds(IEnumerable<int> playerIds, bool activeOnly = false)
		{
			var ids = playerIds.Distinct().ToList();
			if (ids.Count == 0) return new Dictionary<int, Player>();

			return await _context.Players
				.AsNoTracking()
				.Where(p => ids.Contains(p.PlayerId) && (!activeOnly || p.DeletedAt == null))
				.ToDictionaryAsync(p => p.PlayerId);
		}

		public async Task<Result<Player>> CreatePlayer(PlayerCreateDTO dto)
		{
			if (!ValidateClubContractConsistency(dto.ClubId, dto.MarketValue, dto.ContractEndDate))
				return Result<Player>.Error("Для гравця в клубі обов'язково мають бути вказані вартість та контракт");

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

		public async Task<Result<Player>> UpdatePlayer(Player player, PlayerUpdateDTO dto)
		{
			if (!ValidateClubContractConsistency(dto.ClubId, dto.MarketValue, dto.ContractEndDate))
				return Result<Player>.Error("Порушено цілісність даних: клуб, ціна та контракт мають бути заповнені одночасно");

			player.FullName = dto.FullName;
			player.ShirtName = dto.ShirtName;
			if (dto.BirthDate != default)
			{
				player.BirthDate = dto.BirthDate;
			}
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

		public async Task<Result<Player>> UpdateAfterTransfer(Player player, int toClubId, DateOnly contractEndDate, int newCost)
		{
			player.ClubId = toClubId;
			player.ContractEndDate = contractEndDate;
			player.Cost = newCost;

			await _context.SaveChangesAsync();
			return Result<Player>.Ok(player);
		}

		public async Task<List<int>> ReleasePlayersFromClub(int clubId)
		{
			var clubPlayers = await _context.Players
				.Where(p => p.ClubId == clubId)
				.ToListAsync();

			var releasedPlayerIds = new List<int>(clubPlayers.Count);
			foreach (var player in clubPlayers)
			{
				releasedPlayerIds.Add(player.PlayerId);
				player.ClubId = null;
				player.Cost = null;
				player.ContractEndDate = null;
			}

			if (clubPlayers.Count > 0)
			{
				await _context.SaveChangesAsync();
			}

			return releasedPlayerIds;
		}

		public async Task<Result<bool>> RemovePlayer(Player player)
		{
			_context.Players.Remove(player);
			await _context.SaveChangesAsync();
			return Result<bool>.Ok(true);
		}

		public async Task<Result<bool>> SoftDeletePlayer(Player player)
		{
			player.DeletedAt = DateTime.UtcNow;
			await _context.SaveChangesAsync();
			return Result<bool>.Ok(true);
		}

		private static bool ValidateClubContractConsistency(int? clubId, int? cost, DateOnly? contractEnd)
		{
			bool allPresent = clubId.HasValue && cost.HasValue && contractEnd.HasValue;
			bool allNull = !clubId.HasValue && !cost.HasValue && !contractEnd.HasValue;

			return allPresent || allNull;
		}
	}
}
