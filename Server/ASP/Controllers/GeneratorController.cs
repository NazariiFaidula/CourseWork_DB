using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ADO.Helpers;
using ADO.Repositories;
using Newtonsoft.Json.Linq;
using System.Threading.Tasks;
using System;
using System.Collections.Generic;
using System.IO;

namespace WebAPI.Controllers
{
	[ApiController]
	[Route("goalasso-football/generator")]
	public class GeneratorController : ControllerBase
	{
		private readonly GeneratorRepository _generatorRepository;
		private readonly IWebHostEnvironment _env;

		public GeneratorController(GeneratorRepository generatorRepository, IWebHostEnvironment env)
		{
			_generatorRepository = generatorRepository;
			_env = env;
		}

		[HttpPost("generate-database")]
		public async Task<IActionResult> GenerateDatabase()
		{
			try
			{
				string jsonPath = Path.Combine(_env.ContentRootPath, "Generation", "initial_data.json");

				if (!System.IO.File.Exists(jsonPath))
				{
					return NotFound(new { message = "Файл початкових даних не знайдено" });
				}

				await CleanupUnusedImagesAsync(jsonPath);
				await _generatorRepository.GenerateDataAsync(jsonPath);

				return Ok(new
				{
					message = "Генерація успішно завершена!",
					details = "Перевірте базу даних на наявність оновлених даних."
				});
			}
			catch (Exception ex)
			{
				return StatusCode(500, new
				{
					message = "Під час генерації виникла помилка. Всі зміни відкочено.",
					details = DbExceptionHelper.ExtractErrorMessage(ex, "Внутрішня помилка генерації даних")
				});
			}
		}

		private async Task CleanupUnusedImagesAsync(string jsonPath)
		{
			string webRoot = string.IsNullOrWhiteSpace(_env.WebRootPath)
				? Path.Combine(_env.ContentRootPath, "wwwroot")
				: _env.WebRootPath;
			string imagesRoot = Path.Combine(webRoot, "images");

			if (!Directory.Exists(imagesRoot))
			{
				return;
			}

			string jsonContent = await System.IO.File.ReadAllTextAsync(jsonPath);
			JObject data = JObject.Parse(jsonContent);

			var preservedByFolder = new Dictionary<string, HashSet<string>>(StringComparer.OrdinalIgnoreCase)
			{
				["clubs"] = ExtractFileNames(data["Clubs"], "LogoPhoto"),
				["players"] = ExtractFileNames(data["Players"], "Photo"),
				["leagues"] = ExtractFileNames(data["Leagues"], "LogoPhoto")
			};

			foreach (string filePath in Directory.EnumerateFiles(imagesRoot, "*", SearchOption.AllDirectories))
			{
				string relativePath = Path.GetRelativePath(imagesRoot, filePath);
				string? folder = Path.GetDirectoryName(relativePath)?.Split(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)[0];
				string fileName = Path.GetFileName(filePath);

				bool isPreserved = !string.IsNullOrEmpty(folder)
					&& preservedByFolder.TryGetValue(folder, out var allowedFiles)
					&& allowedFiles.Contains(fileName);

				if (!isPreserved)
				{
					System.IO.File.Delete(filePath);
				}
			}
		}

		private static HashSet<string> ExtractFileNames(JToken? items, string propertyName)
		{
			var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
			if (items is not JArray array) return names;

			foreach (JToken item in array)
			{
				string? rawValue = item[propertyName]?.ToString();
				if (string.IsNullOrWhiteSpace(rawValue)) continue;

				string fileName = Path.GetFileName(rawValue.Trim());
				if (!string.IsNullOrEmpty(fileName))
				{
					names.Add(fileName);
				}
			}

			return names;
		}
	}
}