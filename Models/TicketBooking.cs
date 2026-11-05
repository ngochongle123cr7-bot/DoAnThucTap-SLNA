using System;
using System.Collections.Generic;

namespace DoAnSLNA.Models;

public partial class TicketBooking
{
    public int TicketId { get; set; }

    public int BookingId { get; set; }

    public decimal PriceAtBooking { get; set; }

    public virtual Booking Booking { get; set; } = null!;

    public virtual Ticket Ticket { get; set; } = null!;
}
