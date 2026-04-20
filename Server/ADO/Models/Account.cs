using System;
using System.Collections.Generic;

namespace ADO.Models;

public partial class Account
{
    public int AccountId { get; set; }

    public string Email { get; set; } = null!;

    public string Password { get; set; } = null!;

	public AccountType AccountType { get; set; }
}
