using System;
using System.Collections.Generic;

namespace DoAnSLNA.Models;

public partial class Category
{
    public int CategoryId { get; set; }

    public string CategoryName { get; set; } = null!;

    public string Slug { get; set; } = null!;

    public int? DisplayOrder { get; set; }

    public virtual ICollection<Blog> Blogs { get; set; } = new List<Blog>();
}
