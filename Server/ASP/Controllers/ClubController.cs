using ADO.Models;
using ADO.Repositories;
using ASP.Utilities;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASP.Controllers
{
	[ApiController]
	[Route("goalasso-football/clubs")]
	public class ClubController : Controller
	{
		ClubsRepository _clubsRepository;

		public ClubController(ClubsRepository clubsRepository)
		{
			_clubsRepository = clubsRepository;
		}


		[HttpGet]
		public async Task<IActionResult> GetClubById([FromQuery] int clubId)
		{
			// ДОДАНО: передача схеми та хоста для формування URL
			Result<ClubDTO> club = await _clubsRepository.GetClubById(clubId, Request.Scheme, Request.Host.Value);

			if (club.ErrorMessage != null)
			{
				return Conflict(club.ErrorMessage);
			}

			return Ok(club.Entity);
		}

		[HttpPost("create-club")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> CreateClub([FromForm] ClubCreateRequest request)
		{
			string? fileName = null;
			if (request.LogoFile != null)
			{
				fileName = await ImageManager.SaveImageAsync(request.LogoFile, "clubs");
			}

			Result<Club> club = await _clubsRepository.CreateClub(new ClubCreateDTO
			{
				Name = request.Name,
				CoachId = request.CoachId,
				StadiumId = request.StadiumId,
				LogoPhoto = fileName // Передаємо назву збереженого файлу
			});

			if (club.ErrorMessage != null) return Conflict(club.ErrorMessage);
			return Ok(club.Entity);
		}

		[HttpGet("previews")]
		public async Task<IActionResult> GetClubPreviews()
		{
			Result<List<ClubPreviewDTO>> coaches = await _clubsRepository.GetAllClubs(true);

			if (coaches.ErrorMessage != null)
			{
				return Conflict(coaches.ErrorMessage);
			}

			return Ok(coaches.Entity);
		}

		[HttpGet("league-previews")]
		public async Task<IActionResult> GetLeagueClubPreviews()
		{
			Result<List<LeagueClubPreviewDTO>> coaches = await _clubsRepository.GetAllLeagueClubs(true);

			if (coaches.ErrorMessage != null)
			{
				return Conflict(coaches.ErrorMessage);
			}

			return Ok(coaches.Entity);
		}

		[HttpPut("update-club")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> UpdateClub([FromForm] ClubUpdateRequest request)
		{
			string? fileName = null;
			if (request.LogoFile != null)
			{
				fileName = await ImageManager.SaveImageAsync(request.LogoFile, "clubs");
			}

			Result<Club> result = await _clubsRepository.UpdateClub(new ClubUpdateDTO
			{
				ClubId = request.ClubId,
				Name = request.Name,
				CoachId = request.CoachId,
				StadiumId = request.StadiumId,
				LogoPhoto = fileName
			});

			if (result.ErrorMessage != null) return Conflict(result.ErrorMessage);
			return Ok(result.Entity);
		}

		[HttpDelete("deactivate/{clubId}")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> DeactivateClub(int clubId)
		{
			Result<bool> result = await _clubsRepository.DeleteClub(clubId);

			if (result.ErrorMessage != null)
			{
				return Conflict(result.ErrorMessage);
			}

			return Ok(new { message = "Клуб успішно деактивовано, заплановані матчі завершено 0:0" });
		}
	}
}
