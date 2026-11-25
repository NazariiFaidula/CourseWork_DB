using ADO.Models;
using ADO.DTO;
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

		public async Task<Result<List<MainEntityDTO>>> GetEntitiesByName(string name, string scheme, string host, int page = 1, int pageSize = 10)
		{
			try
			{
				var query = _context.MainEntities.AsQueryable();

				if (!string.IsNullOrEmpty(name))
				{
					query = query.Where(e => EF.Functions.ILike(e.EntityName!, $"%{name}%"));
				}

				// 1. Сортування та пагінація
				var entities = await query
					.OrderBy(e => e.EntityName)
					.ThenBy(e => e.EntityId)
					.Skip((page - 1) * pageSize)
					.Take(pageSize)
					.ToListAsync();

				if (entities == null || !entities.Any())
				{
					return Result<List<MainEntityDTO>>.Ok(new List<MainEntityDTO>());
				}

				string webRootPath = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot");

				// 2. Формуємо результат із повними URL
				var result = entities.Select(e =>
				{
					// Визначаємо підпапку на основі типу сутності
					// Допускаємо, що Type повертає "Player", "Club", "League", "Stadium", "Coach"
					string? typeFolder = e.Type switch
					{
						"Гравець" => "players",
						"Клуб" => "clubs",
						"Ліга" => "leagues",
						_ => null
					};

					string? fileName = null;
					if (typeFolder != null)
					{
						string folderPath = Path.Combine("images", typeFolder);
						string defaultFile = $"default_{e.Type?.ToLower()}.png";

						// Перевірка наявності фото з БД
						if (!string.IsNullOrEmpty(e.Photo))
						{
							string physicalPath = Path.Combine(webRootPath, folderPath, e.Photo);
							if (System.IO.File.Exists(physicalPath))
							{
								fileName = e.Photo;
							}
						}

						// Якщо фото немає, використовуємо дефолтне
						if (fileName == null)
						{
							string defaultPhysicalPath = Path.Combine(webRootPath, folderPath, defaultFile);
							if (System.IO.File.Exists(defaultPhysicalPath))
							{
								fileName = defaultFile;
							}
						}
					}

					// Формуємо URL
					string? fullPhotoPath = fileName != null
						? $"{scheme}://{host}/images/{typeFolder}/{fileName}"
						: null;

					return new MainEntityDTO
					{
						EntityId = e.EntityId ?? 0,
						EntityName = e.EntityName,
						Type = e.Type,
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
