using System;
using System.Collections.Generic;

namespace DoAnSLNA.Models;

public partial class Match
{
    public int MatchId { get; set; }

    public string OpponentTeam { get; set; } = null!;

    public DateTime MatchDate { get; set; }

    public string Stadium { get; set; } = null!;

    public string? Competition { get; set; }

    public string? Status { get; set; }

    public string? Score { get; set; }

    public virtual ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
}
