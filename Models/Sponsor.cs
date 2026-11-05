using System;
using System.Collections.Generic;

namespace DoAnSLNA.Models;

public partial class Sponsor
{
    public int SponsorId { get; set; }

    public string SponsorName { get; set; } = null!;

    public string LogoUrl { get; set; } = null!;

    public string? WebsiteUrl { get; set; }

    public string? SponsorType { get; set; }

    public int? DisplayOrder { get; set; }

    public bool? IsActive { get; set; }
}
