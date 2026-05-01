using ADO.Models;
using ADO.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASP.Controllers
{
	[ApiController]
	[Route("goalasso-football/coaches")]
	public class CoachController : Controller
	{
		private readonly CoachesRepository _coachesRepository;

		public CoachController(CoachesRepository coachesRepository)
		{
			_coachesRepository = coachesRepository;
		}

		[HttpGet("previews")]
		public async Task<IActionResult> GetCoachPreviews()
		{
			var result = await _coachesRepository.GetAllCoaches(true);
			return result.ErrorMessage != null ? Conflict(result.ErrorMessage) : Ok(result.Entity);
		}

		[HttpGet]
		public async Task<IActionResult> GetCoachId([FromQuery] int coachId)
		{
			var result = await _coachesRepository.GetCoachById(coachId);
			return result.ErrorMessage != null ? NotFound(result.ErrorMessage) : Ok(result.Entity);
		}

		[HttpGet("full-info")]
		public async Task<IActionResult> GetFullCoachById([FromQuery] int coachId)
		{
			var result = await _coachesRepository.GetFullCoachById(coachId);
			return result.ErrorMessage != null ? NotFound(result.ErrorMessage) : Ok(result.Entity);
		}

		[HttpPost("create-coach")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> CreateCoach([FromBody] CoachCreateRequest request)
		{
			var result = await _coachesRepository.CreateCoach(request.Name, request.Email, request.Password);
			return result.ErrorMessage != null ? Conflict(result.ErrorMessage) : Ok(result.Entity);
		}

		[HttpPut("update")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> UpdateCoach([FromQuery] int coachId, [FromBody] CoachUpdateRequest request)
		{
			var result = await _coachesRepository.UpdateCoach(new CoachUpdateDTO
			{
				CoachId = coachId,
				Name = request.Name,
				Email = request.Email,
				Password = request.Password
			});
			return result.ErrorMessage != null ? Conflict(result.ErrorMessage) : Ok(result.Entity);
		}

		[HttpDelete("deactivate/{coachId}")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> DeactivateCoach(int coachId)
		{
			var result = await _coachesRepository.DeactivateCoach(coachId);
			return result.ErrorMessage != null ? Conflict(result.ErrorMessage) : Ok(result.Entity);
		}

		[HttpGet("coach-info")]
		public async Task<IActionResult> GetCoachInfo([FromQuery] int accountId)
		{
			var result = await _coachesRepository.GetCoachStatic(accountId);
			return result.ErrorMessage != null ? Conflict(result.ErrorMessage) : Ok(result.Entity);
		}
	}
}