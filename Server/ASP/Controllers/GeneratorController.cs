using Microsoft.AspNetCore.Mvc;
using ADO.Repositories;
using System.Threading.Tasks;
using System;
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

		/// <summary>
		/// Запускає повний цикл генерації даних: від JSON до 1000+ записів у таблицях.
		/// </summary>
		[HttpPost("generate-database")]
		public async Task<IActionResult> GenerateDatabase()
		{
			try
			{
				// Шлях до вашого файлу initial_data.json в корені проекту або папці Data
				string jsonPath = Path.Combine(_env.ContentRootPath, "Generation", "initial_data.json");

				if (!System.IO.File.Exists(jsonPath))
				{
					return NotFound(new { message = $"Файл не знайдено за шляхом: {jsonPath}" });
				}

				// Запускаємо генерацію
				// Важливо: для дуже великих об'ємів даних можна використовувати Task.Run, 
				// щоб не блокувати запит, але для 1000 рядків звичайного await достатньо.
				await _generatorRepository.GenerateDataAsync(jsonPath);

				return Ok(new
				{
					message = "Генерація успішно завершена!",
					details = "Перевірте базу даних та файл логів у корені сервера."
				});
			}
			catch (Exception ex)
			{
				return StatusCode(500, new
				{
					error = "Під час генерації виникла критична помилка",
					details = ex.Message
				});
			}
		}
	}
}