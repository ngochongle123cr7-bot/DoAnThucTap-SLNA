using System;
using System.Collections.Generic;

namespace DoAnSLNA.Models;

public partial class OrderDetail
{
    public int OrderId { get; set; }

    public int ProductId { get; set; }

    public int Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public string? SizeSelected { get; set; }

    public virtual ProductOrder Order { get; set; } = null!;

    public virtual Product Product { get; set; } = null!;
}
