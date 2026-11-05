namespace DoAnSLNA.ViewModels;

public class AdminDashboardViewModel
{
    public int ActiveUserCount { get; set; }
    public int UpcomingMatchCount { get; set; }
    public int PlayerCount { get; set; }
    public int AvailableTicketCount { get; set; }
    public int BookingCount { get; set; }
    public IReadOnlyList<RecentBookingViewModel> RecentBookings { get; set; } = Array.Empty<RecentBookingViewModel>();
}

public class RecentBookingViewModel
{
    public string CustomerName { get; set; } = string.Empty;
    public DateTime? BookingDate { get; set; }
    public decimal TotalAmount { get; set; }
    public string PaymentStatus { get; set; } = string.Empty;
}
