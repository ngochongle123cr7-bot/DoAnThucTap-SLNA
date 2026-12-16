using DoAnSLNA.Models;

namespace DoAnSLNA.ViewModels;

public class AdminDashboardViewModel
{
    public int ActiveUserCount { get; set; }
    public int UpcomingMatchCount { get; set; }
    public int PlayerCount { get; set; }
    public int AvailableTicketCount { get; set; }
    public int BookingCount { get; set; }

    public int PublishedBlogCount { get; set; }
    public int ActiveProductCount { get; set; }
    public int ProductOrderCount { get; set; }
    public int UnreadContactCount { get; set; }
    public decimal TicketRevenue { get; set; }
    public decimal ProductRevenue { get; set; }
    public Match? NextMatch { get; set; }

    public IReadOnlyList<RecentBookingViewModel> RecentBookings { get; set; } = Array.Empty<RecentBookingViewModel>();
    public IReadOnlyList<RecentOrderViewModel> RecentOrders { get; set; } = Array.Empty<RecentOrderViewModel>();
    public IReadOnlyList<Contact> RecentContacts { get; set; } = Array.Empty<Contact>();
}

public class RecentBookingViewModel
{
    public int BookingId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public DateTime? BookingDate { get; set; }
    public decimal TotalAmount { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
}

public class RecentOrderViewModel
{
    public int OrderId { get; set; }
    public string CustomerName { get; set; } = string.Empty;
    public DateTime? OrderDate { get; set; }
    public decimal TotalAmount { get; set; }
    public string OrderStatus { get; set; } = string.Empty;
    public string PaymentStatus { get; set; } = string.Empty;
}
