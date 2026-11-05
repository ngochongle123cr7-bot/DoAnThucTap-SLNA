using System.ComponentModel.DataAnnotations;
using DoAnSLNA.Models;

namespace DoAnSLNA.ViewModels;

public class AdminUsersViewModel
{
    public IReadOnlyList<AdminUserRowViewModel> Users { get; set; } = Array.Empty<AdminUserRowViewModel>();
    public AdminUserInput NewUser { get; set; } = new();
}

public class AdminUserRowViewModel
{
    public int UserId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
    public string Role { get; set; } = "User";
    public bool IsActive { get; set; }
}

public class AdminUserInput
{
    public int? UserId { get; set; }

    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, StringLength(50, MinimumLength = 3)]
    [RegularExpression(@"^[a-zA-Z0-9_.-]+$")]
    public string Username { get; set; } = string.Empty;

    [Required, EmailAddress, StringLength(150)]
    public string Email { get; set; } = string.Empty;

    [Phone, StringLength(20)]
    public string? PhoneNumber { get; set; }

    [StringLength(50)]
    public string Role { get; set; } = "User";

    public bool IsActive { get; set; } = true;

    [StringLength(100, MinimumLength = 8)]
    public string? Password { get; set; }
}

public class AdminMatchesViewModel
{
    public IReadOnlyList<Match> Matches { get; set; } = Array.Empty<Match>();
    public AdminMatchInput NewMatch { get; set; } = new();
}

public class AdminMatchInput
{
    public int? MatchId { get; set; }

    [Required, StringLength(100)]
    public string OpponentTeam { get; set; } = string.Empty;

    [Required]
    public DateTime MatchDate { get; set; } = DateTime.Now;

    [Required, StringLength(100)]
    public string Stadium { get; set; } = string.Empty;

    [StringLength(100)]
    public string? Competition { get; set; }

    [StringLength(50)]
    public string? Status { get; set; }

    [StringLength(20)]
    public string? Score { get; set; }
}

public class AdminPlayersViewModel
{
    public IReadOnlyList<Player> Players { get; set; } = Array.Empty<Player>();
    public AdminPlayerInput NewPlayer { get; set; } = new();
}

public class AdminPlayerInput
{
    public int? PlayerId { get; set; }

    [Required, StringLength(100)]
    public string FullName { get; set; } = string.Empty;

    [Required, StringLength(50)]
    public string Position { get; set; } = string.Empty;

    [Range(1, 99)]
    public int JerseyNumber { get; set; }

    public DateOnly? DateOfBirth { get; set; }

    public string? Biography { get; set; }

    [StringLength(255)]
    public string? ImageUrl { get; set; }
}

public class AdminTicketsViewModel
{
    public IReadOnlyList<Ticket> Tickets { get; set; } = Array.Empty<Ticket>();
    public IReadOnlyList<Match> Matches { get; set; } = Array.Empty<Match>();
    public IReadOnlyList<AdminBookingRowViewModel> Bookings { get; set; } = Array.Empty<AdminBookingRowViewModel>();
    public AdminTicketInput NewTicket { get; set; } = new();
}

public class AdminTicketInput
{
    public int? TicketId { get; set; }

    [Range(1, int.MaxValue)]
    public int MatchId { get; set; }

    [Required, StringLength(50)]
    public string SeatZone { get; set; } = string.Empty;

    [Required, StringLength(20)]
    public string SeatNumber { get; set; } = string.Empty;

    [Range(typeof(decimal), "0.01", "999999999")]
    public decimal Price { get; set; }

    [StringLength(20)]
    public string? Status { get; set; } = "Available";
}

public class AdminBookingRowViewModel
{
    public int BookingId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public string CustomerPhone { get; set; } = string.Empty;
    public DateTime? BookingDate { get; set; }
    public decimal TotalAmount { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
    public int TicketCount { get; set; }
}

public class AdminBookingInput
{
    [Range(1, int.MaxValue)]
    public int BookingId { get; set; }

    [Required, StringLength(50)]
    public string PaymentStatus { get; set; } = string.Empty;
}
