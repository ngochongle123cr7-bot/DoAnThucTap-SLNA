using System;
using System.Collections.Generic;

namespace DoAnSLNA.Models;

public partial class Ticket
{
    public int TicketId { get; set; }

    public int MatchId { get; set; }

    public string SeatZone { get; set; } = null!;

    public string SeatNumber { get; set; } = null!;

    public decimal Price { get; set; }

    public string? Status { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual Match Match { get; set; } = null!;

    public virtual ICollection<TicketBooking> TicketBookings { get; set; } = new List<TicketBooking>();
}
