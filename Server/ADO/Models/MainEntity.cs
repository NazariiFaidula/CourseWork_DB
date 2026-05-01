using System;
using System.Collections.Generic;

namespace ADO.Models;

public partial class MainEntity
{
    public int? EntityId { get; set; }

	public string? Photo { get; set; }

    public string? EntityName { get; set; }

    public string? Type { get; set; }
}
