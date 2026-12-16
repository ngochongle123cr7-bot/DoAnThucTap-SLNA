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

public class AdminPlayerStatInput
{
    public int? StatId { get; set; }

    [Range(1, int.MaxValue)]
    public int PlayerId { get; set; }

    [Required, StringLength(20)]
    public string Season { get; set; } = "2025/2026";

    [Range(0, 200)]
    public int Appearances { get; set; }

    [Range(0, 200)]
    public int Goals { get; set; }

    [Range(0, 200)]
    public int Assists { get; set; }

    [Range(0, 50)]
    public int YellowCards { get; set; }

    [Range(0, 20)]
    public int RedCards { get; set; }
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

public class AdminBulkTicketInput
{
    [Range(1, int.MaxValue)]
    public int MatchId { get; set; }

    [Required, StringLength(50)]
    public string SeatZone { get; set; } = "Khán đài A";

    [Required, StringLength(10)]
    public string Prefix { get; set; } = "A";

    [Range(1, 500)]
    public int StartNumber { get; set; } = 1;

    [Range(1, 500)]
    public int Quantity { get; set; } = 10;

    [Range(typeof(decimal), "0.01", "999999999")]
    public decimal Price { get; set; } = 100000;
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

// =====================================================================
// Tin tức & Danh mục (Blogs & Categories)
// =====================================================================
public class AdminNewsViewModel
{
    public IReadOnlyList<Blog> Blogs { get; set; } = Array.Empty<Blog>();
    public IReadOnlyList<Category> Categories { get; set; } = Array.Empty<Category>();
    public AdminBlogInput NewBlog { get; set; } = new();
    public AdminCategoryInput NewCategory { get; set; } = new();
}

public class AdminCategoryInput
{
    public int? CategoryId { get; set; }

    [Required, StringLength(100)]
    public string CategoryName { get; set; } = string.Empty;

    [StringLength(100)]
    public string? Slug { get; set; }

    public int DisplayOrder { get; set; }
}

public class AdminBlogInput
{
    public int? BlogId { get; set; }

    [Required, StringLength(255)]
    public string Title { get; set; } = string.Empty;

    [StringLength(255)]
    public string? Slug { get; set; }

    [StringLength(500)]
    public string? Summary { get; set; }

    [Required]
    public string Content { get; set; } = string.Empty;

    [StringLength(255)]
    public string? ThumbnailUrl { get; set; }

    [Range(1, int.MaxValue)]
    public int CategoryId { get; set; }

    [StringLength(100)]
    public string? Author { get; set; }

    public bool IsPublished { get; set; } = true;
}

// =====================================================================
// Sản phẩm & Đơn hàng (Products & ProductOrders)
// =====================================================================
public class AdminProductsViewModel
{
    public IReadOnlyList<Product> Products { get; set; } = Array.Empty<Product>();
    public IReadOnlyList<ProductOrder> Orders { get; set; } = Array.Empty<ProductOrder>();
    public AdminProductInput NewProduct { get; set; } = new();
}

public class AdminProductInput
{
    public int? ProductId { get; set; }

    [Required, StringLength(200)]
    public string ProductName { get; set; } = string.Empty;

    public string? Description { get; set; }

    [Range(typeof(decimal), "0.01", "999999999")]
    public decimal Price { get; set; }

    [Range(0, 100000)]
    public int StockQuantity { get; set; }

    [StringLength(255)]
    public string? ImageUrl { get; set; }

    [StringLength(100)]
    public string? Category { get; set; } = "Áo thi đấu";

    public bool IsActive { get; set; } = true;
}

public class AdminProductOrderInput
{
    [Range(1, int.MaxValue)]
    public int OrderId { get; set; }

    [Required, StringLength(50)]
    public string OrderStatus { get; set; } = "Pending";

    [Required, StringLength(50)]
    public string PaymentStatus { get; set; } = "Pending";
}

// =====================================================================
// Banner & Nhà tài trợ (Banners & Sponsors)
// =====================================================================
public class AdminMediaViewModel
{
    public IReadOnlyList<Banner> Banners { get; set; } = Array.Empty<Banner>();
    public IReadOnlyList<Sponsor> Sponsors { get; set; } = Array.Empty<Sponsor>();
    public AdminBannerInput NewBanner { get; set; } = new();
    public AdminSponsorInput NewSponsor { get; set; } = new();
}

public class AdminBannerInput
{
    public int? BannerId { get; set; }

    [StringLength(200)]
    public string? Title { get; set; }

    [Required, StringLength(255)]
    public string ImageUrl { get; set; } = string.Empty;

    [StringLength(255)]
    public string? TargetUrl { get; set; }

    [StringLength(50)]
    public string? Position { get; set; } = "HomeSlider";

    public int DisplayOrder { get; set; }

    public bool IsActive { get; set; } = true;
}

public class AdminSponsorInput
{
    public int? SponsorId { get; set; }

    [Required, StringLength(200)]
    public string SponsorName { get; set; } = string.Empty;

    [Required, StringLength(255)]
    public string LogoUrl { get; set; } = string.Empty;

    [StringLength(255)]
    public string? WebsiteUrl { get; set; }

    [StringLength(50)]
    public string? SponsorType { get; set; } = "Sponsor";

    public int DisplayOrder { get; set; }

    public bool IsActive { get; set; } = true;
}

// =====================================================================
// Hộp thư Liên hệ (Contacts)
// =====================================================================
public class AdminContactsViewModel
{
    public IReadOnlyList<Contact> Contacts { get; set; } = Array.Empty<Contact>();
    public int UnreadCount { get; set; }
}
