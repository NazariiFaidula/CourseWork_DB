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

		public Task<Result<List<MainEntityDTO>>> GetEntitiesByName(string? name, string scheme, string host, int page = 1, int pageSize = 20, string? entityType = null)
		{
			IQueryable<MainEntity> query = _context.MainEntities.AsNoTracking();
			return ExecuteSearchQueryAsync(query, name, scheme, host, page, pageSize, entityType);
		}

		public Task<Result<List<MainEntityDTO>>> GetAdminEntitiesByName(string? name, string scheme, string host, int page = 1, int pageSize = 20, string? entityType = null)
		{
			IQueryable<MainEntity> query = _context.MainEntities
				.FromSqlRaw(
					"SELECT entity_id, photo::text AS photo, entity_name::text AS entity_name, type::text AS type FROM mainentities " +
					"UNION ALL " +
					"SELECT entity_id, NULL::text AS photo, entity_name::text AS entity_name, type::text AS type FROM mainadminentities")
				.AsNoTracking();

			return ExecuteSearchQueryAsync(query, name, scheme, host, page, pageSize, entityType);
		}

		private static async Task<Result<List<MainEntityDTO>>> ExecuteSearchQueryAsync(
			IQueryable<MainEntity> query,
			string? name,
			string scheme,
			string host,
			int page,
			int pageSize,
			string? entityType)
		{
			try
			{
				string? trimmedType = entityType?.Trim();
				if (!string.IsNullOrWhiteSpace(trimmedType))
				{
					query = query.Where(e => e.Type == trimmedType);
				}

				string? trimmedName = name?.Trim();
				if (!string.IsNullOrWhiteSpace(trimmedName))
				{
					query = query.Where(e => EF.Functions.ILike(e.EntityName!, $"%{trimmedName}%"));
				}

				var entities = await query
					.OrderBy(e => e.EntityName)
					.ThenBy(e => e.Type)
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
				return Result<List<MainEntityDTO>>.Error(DbExceptionHelper.ExtractErrorMessage(ex, "Помилка під час виконання пошуку"));
			}
		}
	}
}
