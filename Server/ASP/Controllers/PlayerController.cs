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
		private readonly PlayersRepository _playersRepository;

		public PlayerController(PlayersRepository playersRepository)
		{
			_playersRepository = playersRepository;
		}

		[HttpGet]
		public async Task<IActionResult> GetPlayerById([FromQuery] int playerId)
		{
			// Передаємо scheme та host для формування URL фотографії
			var result = await _playersRepository.GetPlayerById(playerId, Request.Scheme, Request.Host.Value);
			return result.ErrorMessage != null ? NotFound(result.ErrorMessage) : Ok(result.Entity);
		}

		[HttpGet("full-info")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> GetFullPlayerById([FromQuery] int playerId)
		{
			// Передаємо scheme та host для формування URL фотографії
			var result = await _playersRepository.GetFullPlayerById(playerId, Request.Scheme, Request.Host.Value);
			return result.ErrorMessage != null ? NotFound(result.ErrorMessage) : Ok(result.Entity);
		}

		[HttpPost("create-player")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> CreatePlayer([FromForm] PlayerCreateRequest request)
		{
			string? fileName = null;
			if (request.PhotoFile != null)
			{
				fileName = await ImageManager.SaveImageAsync(request.PhotoFile, "players");
			}

			var result = await _playersRepository.CreatePlayer(new PlayerCreateDTO
			{
				FullName = request.FullName,
				ShirtName = request.ShirtName,
				BirthDate = DateOnly.FromDateTime(request.BirthDate),
				Country = request.Country,
				Position = request.Position,
				ClubId = request.ClubId,
				MarketValue = request.MarketValue,
				ContractEndDate = request.ContractEndDate.HasValue
					? DateOnly.FromDateTime(request.ContractEndDate.Value)
					: null,
				Photo = fileName // Ім'я збереженого файлу
			});

			if (result.ErrorMessage != null) return Conflict(result.ErrorMessage);
			return Ok(result.Entity);
		}

		[HttpPut("update/{id}")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> UpdatePlayer(int id, [FromForm] PlayerUpdateRequest request)
		{
			string? fileName = null;
			if (request.PhotoFile != null)
			{
				fileName = await ImageManager.SaveImageAsync(request.PhotoFile, "players");
			}

			var result = await _playersRepository.UpdatePlayer(id, new PlayerUpdateDTO
			{
				FullName = request.FullName,
				ShirtName = request.ShirtName,
				Country = request.Country,
				Position = request.Position,
				ClubId = request.ClubId,
				MarketValue = request.MarketValue,
				ContractEndDate = request.ContractEndDate,
				Photo = fileName // Нове ім'я файлу, якщо було завантажено
			});

			if (result.ErrorMessage != null) return Conflict(result.ErrorMessage);
			return Ok(result.Entity);
		}

		[HttpDelete("delete/{id}")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> DeletePlayer(int id)
		{
			var result = await _playersRepository.DeletePlayer(id);
			if (result.ErrorMessage != null) return Conflict(result.ErrorMessage);
			return Ok(new { message = "Гравця успішно видалено/деактивовано" });
		}
	}
}