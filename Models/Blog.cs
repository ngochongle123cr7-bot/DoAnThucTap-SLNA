using System;
using System.Collections.Generic;

namespace DoAnSLNA.Models;

public partial class Blog
{
    public int BlogId { get; set; }

    public string Title { get; set; } = null!;

    public string Slug { get; set; } = null!;

    public string? Summary { get; set; }

    public string Content { get; set; } = null!;

    public string? ThumbnailUrl { get; set; }

    public DateTime? PublishDate { get; set; }

    public int CategoryId { get; set; }

    public string? Author { get; set; }

    public int? IsViews { get; set; }

    public bool? IsPublished { get; set; }

    public virtual Category Category { get; set; } = null!;
}
