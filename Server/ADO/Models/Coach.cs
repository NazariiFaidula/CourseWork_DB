using System;
using System.Collections.Generic;

namespace ADO.Models;

public partial class Coach
{
    public int CoachId { get; set; }

    public string Name { get; set; } = null!;

    public int? AccountId { get; set; }

    public DateTime? DeletedAt { get; set; }

    public virtual Account? Account { get; set; }

    public virtual Club? Club { get; set; }
}
