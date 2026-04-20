using System;
using System.Collections.Generic;

namespace ADO.Models;

public partial class Player
{
    public int PlayerId { get; set; }

    public string ShirtName { get; set; } = null!;

    public string FullName { get; set; } = null!;

    public string Country { get; set; } = null!;

    public string? Photo { get; set; }

    public DateOnly BirthDate { get; set; }

    public int? ClubId { get; set; }

    public int? Cost { get; set; }

    public DateOnly? ContractEndDate { get; set; }

    public DateTime? DeletedAt { get; set; }

    public virtual Club? Club { get; set; }

	public PlayerPosition Position { get; set; }
}
