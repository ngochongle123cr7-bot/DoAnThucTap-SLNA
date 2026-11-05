using System;
using System.Collections.Generic;

namespace DoAnSLNA.Models;

public partial class Player
{
    public int PlayerId { get; set; }

    public string FullName { get; set; } = null!;

    public string Position { get; set; } = null!;

    public int JerseyNumber { get; set; }

    public DateOnly? DateOfBirth { get; set; }

    public string? Biography { get; set; }

    public string? ImageUrl { get; set; }

    public virtual ICollection<PlayerStat> PlayerStats { get; set; } = new List<PlayerStat>();
}
