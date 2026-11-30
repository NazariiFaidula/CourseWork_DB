using ADO.DTO;
using ADO.Helpers;
using ADO.Models;
using Microsoft.EntityFrameworkCore;

namespace ADO.Repositories
{
	public class SearchRepository
	{
		private readonly PostgresContext _context;

		public SearchRepository(PostgresContext context)
		{
			_context = context;
		}

		public async Task<Result<List<MainEntityDTO>>> GetEntitiesByName(string? name, string scheme, string host, int page = 1, int pageSize = 10)
		{
			try
			{
				var query = _context.MainEntities.AsNoTracking().AsQueryable();

				if (!string.IsNullOrEmpty(name))
				{
					query = query.Where(e => EF.Functions.ILike(e.EntityName!, $"%{name}%"));
				}

				var entities = await query
					.OrderBy(e => e.EntityName)
					.ThenBy(e => e.EntityId)
					.Skip((page - 1) * pageSize)
					.Take(pageSize)
					.ToListAsync();

				if (entities.Count == 0)
				{
					return Result<List<MainEntityDTO>>.Ok(new List<MainEntityDTO>());
				}

				var result = entities.Select(e =>
				{
					(string? typeFolder, string? defaultFile) = e.Type switch
					{
						"Гравець" => ("players", "default_player.png"),
						"Клуб" => ("clubs", "default_club.png"),
						"Ліга" => ("leagues", "default_league.png"),
						_ => (null, null)
					};

					string? fullPhotoPath = typeFolder != null && defaultFile != null
						? ImageUrlHelper.ResolveImageUrl(scheme, host, typeFolder, e.Photo, defaultFile)
						: null;

					return new MainEntityDTO
					{
						EntityId = e.EntityId ?? 0,
						EntityName = e.EntityName ?? string.Empty,
						Type = e.Type ?? string.Empty,
						Photo = fullPhotoPath
					};
				}).ToList();

				return Result<List<MainEntityDTO>>.Ok(result);
			}
			catch (Exception ex)
			{
				return Result<List<MainEntityDTO>>.Error(ex.Message);
			}
		}
	}
}
