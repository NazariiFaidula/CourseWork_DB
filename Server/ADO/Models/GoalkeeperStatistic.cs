using System;
using System.Collections.Generic;

namespace ADO.Models;

public partial class GoalkeeperStatistic
{
    public int? PlayerId { get; set; }

    public string? FullName { get; set; }

    public int? ClubId { get; set; }

    public long? MatchesPlayed { get; set; }

    public long? TotalMinutes { get; set; }

    public long? SubsOffCount { get; set; }

    public decimal? TotalGoalsConceded { get; set; }

    public long? CleanSheets { get; set; }
}
