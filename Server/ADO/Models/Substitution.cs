using System;
using System.Collections.Generic;

namespace ADO.Models;

public partial class Substitution
{
    public int SubstitutionId { get; set; }

    public int SubbedOnSquadPlayerId { get; set; }

    public int SubbedOffSquadPlayerId { get; set; }

    public int MatchId { get; set; }

    public short Minute { get; set; }

    public short? AddedMinute { get; set; }

    public virtual Match Match { get; set; } = null!;

    public virtual SquadPlayer SubbedOffSquadPlayer { get; set; } = null!;

    public virtual SquadPlayer SubbedOnSquadPlayer { get; set; } = null!;
}
