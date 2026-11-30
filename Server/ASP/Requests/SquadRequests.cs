using ADO.DTO;
using ADO.Models;

namespace ASP
{
	public class SubmitSquadRequest
	{
		public int MatchId { get; set; }
		public int ClubId { get; set; }
		public List<SquadMemberModel> Members { get; set; }
	}
}
