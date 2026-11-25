using System;
using System.Collections.Generic;

namespace ADO.Models;

public partial class TransferWindow
{
	public int TransferWindowId { get; set; }

	public string Name { get; set; } = null!;

	public TransferWindowStatus Status { get; set; }

	public DateTime OpenedAt { get; set; }

	public DateTime? ClosedAt { get; set; }

	public virtual ICollection<TransferAuction> TransferAuctions { get; set; } = new List<TransferAuction>();
}