using System;
using System.Collections.Generic;

namespace ADO.Models;

public partial class Card
{
	public int CardId { get; set; }

	public int ReceiverSquadPlayerId { get; set; }

	public string Reason { get; set; } = null!;

	public short Minute { get; set; }

	public short? AddedMinute { get; set; }

	public CardType CardType { get; set; }

	public virtual SquadPlayer ReceiverSquadPlayer { get; set; } = null!;
}