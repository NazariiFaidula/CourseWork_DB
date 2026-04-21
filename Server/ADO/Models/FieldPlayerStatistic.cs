using System;
using System.Collections.Generic;

namespace ADO.Models;

public partial class FieldPlayerStatistic
{
    public int? PlayerId { get; set; }

    public string? FullName { get; set; }

    public int? ClubId { get; set; }

    public long? MatchesPlayed { get; set; }

    public long? TotalMinutes { get; set; }

    public long? SubsOffCount { get; set; }

    public long? Goals { get; set; }

    public long? Assists { get; set; }

    public long? YellowCards { get; set; }

    public long? RedCards { get; set; }
}
