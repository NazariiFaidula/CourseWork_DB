using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ASP.Controllers
{
	[ApiController]
	[Route("goalasso-football/players")]
	public class PlayerController : Controller
	{
		[HttpGet]
		[Authorize]
		public IActionResult GetSecureData()
		{
			return Ok("Це секретні дані для ");
		}

		[HttpGet("admin")]
		[Authorize(Roles = "Адмін")] // Тільки для адмінів
		public IActionResult GetAdminData()
		{
			return Ok("Тільки адмін бачить це");
		}
	}
}
