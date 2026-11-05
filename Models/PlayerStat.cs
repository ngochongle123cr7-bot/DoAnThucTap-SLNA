using System;
using System.Collections.Generic;

namespace DoAnSLNA.Models;

public partial class PlayerStat
{
    public int StatId { get; set; }

    public int PlayerId { get; set; }

    public string Season { get; set; } = null!;

    public int? Goals { get; set; }

    public int? Assists { get; set; }

    public int? Appearances { get; set; }

    public int? YellowCards { get; set; }

    public int? RedCards { get; set; }

    public virtual Player Player { get; set; } = null!;
}
