using System;
using System.Collections.Generic;

namespace ADO.Models;

public partial class Club
{
    public int ClubId { get; set; }

    public string Name { get; set; } = null!;

    public int CoachId { get; set; }

    public string? LogoPhoto { get; set; }

    public int StadiumId { get; set; }

    public DateTime? DeletedAt { get; set; }

    public virtual Coach Coach { get; set; } = null!;

    public virtual ICollection<Player> Players { get; set; } = new List<Player>();

    public virtual Stadium Stadium { get; set; } = null!;
}
