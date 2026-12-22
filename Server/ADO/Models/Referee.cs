using System;

namespace ADO.Models;

public partial class Referee
{
	public int RefereeId { get; set; }

	public string FullName { get; set; } = null!;

	public string Country { get; set; } = null!;

	public DateTime? DeletedAt { get; set; }
}
