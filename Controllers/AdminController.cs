using System.Globalization;
using System.Security.Claims;
using System.Text;
using DoAnSLNA.Data;
using DoAnSLNA.Models;
using DoAnSLNA.Services;
using DoAnSLNA.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.EntityFrameworkCore;

namespace DoAnSLNA.Controllers;

[Authorize(Roles = "Admin")]
public class AdminController : Controller
{
    private readonly ApplicationDbContext _dbContext;
    private readonly IPasswordHasherService _passwordHasher;

    public AdminController(ApplicationDbContext dbContext, IPasswordHasherService passwordHasher)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
    }

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        if (string.Equals(context.HttpContext.Request.Method, "GET", StringComparison.OrdinalIgnoreCase))
        {
            ViewBag.UnreadContactCount = await _dbContext.Contacts.CountAsync(c => c.IsRead != true);
        }
        await next();
    }

    public async Task<IActionResult> Index()
    {
        var now = DateTime.Now;
        var model = new AdminDashboardViewModel
        {
            ActiveUserCount = await _dbContext.Users.CountAsync(user => user.IsActive),
            UpcomingMatchCount = await _dbContext.Matches.CountAsync(match => match.MatchDate >= now),
            PlayerCount = await _dbContext.Players.CountAsync(),
            AvailableTicketCount = await _dbContext.Tickets.CountAsync(ticket =>
                ticket.Status == null || ticket.Status == "Available"),
            BookingCount = await _dbContext.Bookings.CountAsync(),
            PublishedBlogCount = await _dbContext.Blogs.CountAsync(blog => blog.IsPublished == true),
            ActiveProductCount = await _dbContext.Products.CountAsync(product => product.IsActive == true),
            ProductOrderCount = await _dbContext.ProductOrders.CountAsync(),
            UnreadContactCount = await _dbContext.Contacts.CountAsync(contact => contact.IsRead != true),
            TicketRevenue = await _dbContext.Bookings
                .Where(b => b.PaymentStatus == "Paid")
                .SumAsync(b => (decimal?)b.TotalAmount) ?? 0m,
            ProductRevenue = await _dbContext.ProductOrders
                .Where(o => o.PaymentStatus == "Paid")
                .SumAsync(o => (decimal?)o.TotalAmount) ?? 0m,
            NextMatch = await _dbContext.Matches
                .AsNoTracking()
                .Where(m => m.MatchDate >= now)
                .OrderBy(m => m.MatchDate)
                .FirstOrDefaultAsync(),
            RecentBookings = await _dbContext.Bookings
                .AsNoTracking()
                .OrderByDescending(booking => booking.BookingDate)
                .Take(6)
                .Select(booking => new RecentBookingViewModel
                {
                    BookingId = booking.BookingId,
                    CustomerName = booking.CustomerName,
                    BookingDate = booking.BookingDate,
                    TotalAmount = booking.TotalAmount,
                    PaymentStatus = booking.PaymentStatus ?? "Chưa cập nhật"
                })
                .ToListAsync(),
            RecentOrders = await _dbContext.ProductOrders
                .AsNoTracking()
                .OrderByDescending(order => order.OrderDate)
                .Take(5)
                .Select(order => new RecentOrderViewModel
                {
                    OrderId = order.OrderId,
                    CustomerName = order.CustomerName,
                    OrderDate = order.OrderDate,
                    TotalAmount = order.TotalAmount,
                    OrderStatus = order.OrderStatus ?? "Pending",
                    PaymentStatus = order.PaymentStatus ?? "Pending"
                })
                .ToListAsync(),
            RecentContacts = await _dbContext.Contacts
                .AsNoTracking()
                .OrderByDescending(c => c.CreatedAt)
                .Take(4)
                .ToListAsync()
        };

        return View(model);
    }

    // =========================================================================
    // TÀI KHOẢN (USERS)
    // =========================================================================
    [HttpGet]
    public async Task<IActionResult> Users()
    {
        return View(await BuildUsersViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveUser(AdminUserInput input)
    {
        input.FullName = input.FullName.Trim();
        input.Username = input.Username.Trim();
        input.Email = input.Email.Trim();
        input.Role = input.Role.Trim();
        if (input.Role is not ("Admin" or "User"))
        {
            ModelState.AddModelError(nameof(input.Role), "Vai trò không hợp lệ.");
        }

        if (!input.UserId.HasValue && string.IsNullOrWhiteSpace(input.Password))
        {
            ModelState.AddModelError(nameof(input.Password), "Vui lòng nhập mật khẩu (ít nhất 8 ký tự).");
        }

        if (input.UserId.HasValue && !string.IsNullOrWhiteSpace(input.Password) && input.Password.Length < 8)
        {
            ModelState.AddModelError(nameof(input.Password), "Mật khẩu phải có ít nhất 8 ký tự.");
        }

        if (!ModelState.IsValid)
        {
            return await InvalidUsersView(input);
        }

        var duplicate = await _dbContext.Users.AnyAsync(user =>
            (user.Username == input.Username || user.Email == input.Email) &&
            user.UserId != (input.UserId ?? 0));
        if (duplicate)
        {
            ModelState.AddModelError(string.Empty, "Tên đăng nhập hoặc email đã được sử dụng.");
            return await InvalidUsersView(input);
        }

        User user;
        var isNew = !input.UserId.HasValue;
        if (isNew)
        {
            user = new User
            {
                CreatedAt = DateTime.Now,
                Username = input.Username,
                Email = input.Email,
                FullName = input.FullName,
                Role = input.Role,
                IsActive = input.IsActive,
                PhoneNumber = input.PhoneNumber
            };
            user.PasswordHash = _passwordHasher.HashPassword(user, input.Password!);
            _dbContext.Users.Add(user);
        }
        else
        {
            user = await _dbContext.Users.FindAsync(input.UserId.GetValueOrDefault())
                ?? throw new InvalidOperationException("Không tìm thấy tài khoản cần cập nhật.");
            if (user.UserId == CurrentUserId() && (!input.IsActive || input.Role != "Admin"))
            {
                TempData["AdminError"] = "Không thể tự khóa hoặc hạ quyền tài khoản đang đăng nhập.";
                return RedirectToAction(nameof(Users));
            }

            if (user.Role == "Admin" && user.IsActive && (!input.IsActive || input.Role != "Admin") &&
                await _dbContext.Users.CountAsync(item => item.Role == "Admin" && item.IsActive) <= 1)
            {
                TempData["AdminError"] = "Không thể khóa hoặc hạ quyền quản trị viên đang hoạt động cuối cùng.";
                return RedirectToAction(nameof(Users));
            }

            user.FullName = input.FullName;
            user.Username = input.Username;
            user.Email = input.Email;
            user.PhoneNumber = input.PhoneNumber;
            user.Role = input.Role;
            user.IsActive = input.IsActive;
            if (!string.IsNullOrWhiteSpace(input.Password))
            {
                user.PasswordHash = _passwordHasher.HashPassword(user, input.Password);
            }
        }

        await _dbContext.SaveChangesAsync();
        TempData["AdminSuccess"] = isNew ? "Đã tạo tài khoản." : "Đã cập nhật tài khoản.";
        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteUser(int id)
    {
        var user = await _dbContext.Users.FindAsync(id);
        if (user is null) return NotFound();
        if (user.UserId == CurrentUserId())
        {
            TempData["AdminError"] = "Không thể xóa tài khoản đang đăng nhập.";
            return RedirectToAction(nameof(Users));
        }
        if (user.Role == "Admin" && user.IsActive &&
            await _dbContext.Users.CountAsync(item => item.Role == "Admin" && item.IsActive) <= 1)
        {
            TempData["AdminError"] = "Không thể xóa quản trị viên đang hoạt động cuối cùng.";
            return RedirectToAction(nameof(Users));
        }

        _dbContext.Users.Remove(user);
        await _dbContext.SaveChangesAsync();
        TempData["AdminSuccess"] = "Đã xóa tài khoản.";
        return RedirectToAction(nameof(Users));
    }

    // =========================================================================
    // TRẬN ĐẤU (MATCHES)
    // =========================================================================
    [HttpGet]
    public async Task<IActionResult> Matches()
    {
        return View(new AdminMatchesViewModel
        {
            Matches = await _dbContext.Matches.AsNoTracking().OrderByDescending(match => match.MatchDate).ToListAsync()
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveMatch(AdminMatchInput input)
    {
        if (!ModelState.IsValid) return await InvalidMatchesView(input);
        Match match;
        var isNew = !input.MatchId.HasValue;
        if (isNew)
        {
            match = new Match();
            _dbContext.Matches.Add(match);
        }
        else
        {
            match = await _dbContext.Matches.FindAsync(input.MatchId.GetValueOrDefault())
                ?? throw new InvalidOperationException("Không tìm thấy trận đấu cần cập nhật.");
        }

        match.OpponentTeam = input.OpponentTeam.Trim();
        match.MatchDate = input.MatchDate;
        match.Stadium = input.Stadium.Trim();
        match.Competition = input.Competition?.Trim();
        match.Status = input.Status?.Trim();
        match.Score = input.Score?.Trim();
        await _dbContext.SaveChangesAsync();
        TempData["AdminSuccess"] = isNew ? "Đã thêm trận đấu." : "Đã cập nhật trận đấu.";
        return RedirectToAction(nameof(Matches));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteMatch(int id)
    {
        var match = await _dbContext.Matches.FindAsync(id);
        if (match is null) return NotFound();
        if (await _dbContext.Tickets.AnyAsync(ticket => ticket.MatchId == id))
        {
            TempData["AdminError"] = "Không thể xóa trận đấu đã có vé. Hãy xử lý vé liên quan trước.";
            return RedirectToAction(nameof(Matches));
        }

        _dbContext.Matches.Remove(match);
        await _dbContext.SaveChangesAsync();
        TempData["AdminSuccess"] = "Đã xóa trận đấu.";
        return RedirectToAction(nameof(Matches));
    }

    // =========================================================================
    // CẦU THỦ & CHỈ SỐ (PLAYERS & PLAYER STATS)
    // =========================================================================
    [HttpGet]
    public async Task<IActionResult> Players()
    {
        return View(await BuildPlayersViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SavePlayer(AdminPlayerInput input)
    {
        if (!ModelState.IsValid) return await InvalidPlayersView(input);
        Player player;
        var isNew = !input.PlayerId.HasValue;
        if (isNew)
        {
            player = new Player();
            _dbContext.Players.Add(player);
        }
        else
        {
            player = await _dbContext.Players.FindAsync(input.PlayerId.GetValueOrDefault())
                ?? throw new InvalidOperationException("Không tìm thấy cầu thủ cần cập nhật.");
        }

        player.FullName = input.FullName.Trim();
        player.Position = input.Position.Trim();
        player.JerseyNumber = input.JerseyNumber;
        player.DateOfBirth = input.DateOfBirth;
        player.Biography = input.Biography;
        player.ImageUrl = input.ImageUrl?.Trim();
        await _dbContext.SaveChangesAsync();
        TempData["AdminSuccess"] = isNew ? "Đã thêm cầu thủ." : "Đã cập nhật cầu thủ.";
        return RedirectToAction(nameof(Players));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeletePlayer(int id)
    {
        var player = await _dbContext.Players.FindAsync(id);
        if (player is null) return NotFound();
        if (await _dbContext.PlayerStats.AnyAsync(stat => stat.PlayerId == id))
        {
            TempData["AdminError"] = "Không thể xóa cầu thủ đã có thống kê mùa giải. Hãy xóa thống kê trước.";
            return RedirectToAction(nameof(Players));
        }
        _dbContext.Players.Remove(player);
        await _dbContext.SaveChangesAsync();
        TempData["AdminSuccess"] = "Đã xóa cầu thủ.";
        return RedirectToAction(nameof(Players));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SavePlayerStat(AdminPlayerStatInput input)
    {
        if (!ModelState.IsValid || !await _dbContext.Players.AnyAsync(p => p.PlayerId == input.PlayerId))
        {
            TempData["AdminError"] = "Dữ liệu thống kê cầu thủ không hợp lệ.";
            return RedirectToAction(nameof(Players));
        }

        PlayerStat stat;
        var isNew = !input.StatId.HasValue;
        if (isNew)
        {
            stat = new PlayerStat { PlayerId = input.PlayerId };
            _dbContext.PlayerStats.Add(stat);
        }
        else
        {
            stat = await _dbContext.PlayerStats.FindAsync(input.StatId.GetValueOrDefault())
                ?? throw new InvalidOperationException("Không tìm thấy thống kê cần cập nhật.");
        }

        stat.Season = input.Season.Trim();
        stat.Appearances = input.Appearances;
        stat.Goals = input.Goals;
        stat.Assists = input.Assists;
        stat.YellowCards = input.YellowCards;
        stat.RedCards = input.RedCards;

        await _dbContext.SaveChangesAsync();
        TempData["AdminSuccess"] = isNew ? "Đã thêm thống kê mùa giải." : "Đã cập nhật thống kê mùa giải.";
        return RedirectToAction(nameof(Players));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeletePlayerStat(int id)
    {
        var stat = await _dbContext.PlayerStats.FindAsync(id);
        if (stat is null) return NotFound();
        _dbContext.PlayerStats.Remove(stat);
        await _dbContext.SaveChangesAsync();
        TempData["AdminSuccess"] = "Đã xóa bản ghi thống kê.";
        return RedirectToAction(nameof(Players));
    }

    // =========================================================================
    // VÉ & ĐẶT VÉ (TICKETS & BOOKINGS)
    // =========================================================================
    [HttpGet]
    public async Task<IActionResult> Tickets()
    {
        return View(await BuildTicketsViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveTicket(AdminTicketInput input)
    {
        var matchExists = await _dbContext.Matches.AnyAsync(match => match.MatchId == input.MatchId);
        if (!matchExists) ModelState.AddModelError(nameof(input.MatchId), "Vui lòng chọn trận đấu hợp lệ.");
        if (input.Status is not (null or "Available" or "Sold" or "Sold-Demo"))
        {
            ModelState.AddModelError(nameof(input.Status), "Trạng thái vé không hợp lệ.");
        }
        if (!ModelState.IsValid) return await InvalidTicketsView(input);

        Ticket ticket;
        var isNew = !input.TicketId.HasValue;
        if (isNew)
        {
            ticket = new Ticket();
            _dbContext.Tickets.Add(ticket);
        }
        else
        {
            ticket = await _dbContext.Tickets.Include(item => item.TicketBookings)
                .FirstOrDefaultAsync(item => item.TicketId == input.TicketId.GetValueOrDefault())
                ?? throw new InvalidOperationException("Không tìm thấy vé cần cập nhật.");
            if (ticket.TicketBookings.Count > 0 &&
                (ticket.MatchId != input.MatchId || ticket.SeatZone != input.SeatZone || ticket.SeatNumber != input.SeatNumber || ticket.Price != input.Price))
            {
                TempData["AdminError"] = "Vé đã được đặt nên không thể thay đổi trận, khu, số ghế hoặc giá.";
                return RedirectToAction(nameof(Tickets));
            }
            if (ticket.TicketBookings.Count > 0 && input.Status is null or "Available")
            {
                TempData["AdminError"] = "Không thể đánh dấu vé đã đặt là còn trống.";
                return RedirectToAction(nameof(Tickets));
            }
        }

        ticket.MatchId = input.MatchId;
        ticket.SeatZone = input.SeatZone.Trim();
        ticket.SeatNumber = input.SeatNumber.Trim();
        ticket.Price = input.Price;
        ticket.Status = input.Status;
        await _dbContext.SaveChangesAsync();
        TempData["AdminSuccess"] = isNew ? "Đã thêm vé." : "Đã cập nhật vé.";
        return RedirectToAction(nameof(Tickets));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GenerateTickets(AdminBulkTicketInput input)
    {
        if (!ModelState.IsValid || !await _dbContext.Matches.AnyAsync(m => m.MatchId == input.MatchId))
        {
            TempData["AdminError"] = "Vui lòng kiểm tra thông tin tạo vé hàng loạt.";
            return RedirectToAction(nameof(Tickets));
        }

        var zone = input.SeatZone.Trim();
        var prefix = input.Prefix.Trim();
        var existingSeats = await _dbContext.Tickets
            .Where(t => t.MatchId == input.MatchId && t.SeatZone == zone)
            .Select(t => t.SeatNumber)
            .ToListAsync();
        var existingSet = new HashSet<string>(existingSeats, StringComparer.OrdinalIgnoreCase);

        var createdCount = 0;
        for (var i = 0; i < input.Quantity; i++)
        {
            var seatNumber = $"{prefix}{input.StartNumber + i:D2}";
            if (existingSet.Contains(seatNumber)) continue;

            _dbContext.Tickets.Add(new Ticket
            {
                MatchId = input.MatchId,
                SeatZone = zone,
                SeatNumber = seatNumber,
                Price = input.Price,
                Status = "Available"
            });
            existingSet.Add(seatNumber);
            createdCount++;
        }

        await _dbContext.SaveChangesAsync();
        TempData["AdminSuccess"] = createdCount > 0
            ? $"Đã phát hành thêm {createdCount} vé mới cho {zone}."
            : "Tất cả số ghế trong dải này đã tồn tại.";
        return RedirectToAction(nameof(Tickets));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteTicket(int id)
    {
        var ticket = await _dbContext.Tickets.Include(item => item.TicketBookings)
            .FirstOrDefaultAsync(item => item.TicketId == id);
        if (ticket is null) return NotFound();
        if (ticket.TicketBookings.Count > 0)
        {
            TempData["AdminError"] = "Không thể xóa vé đã được đặt.";
            return RedirectToAction(nameof(Tickets));
        }

        _dbContext.Tickets.Remove(ticket);
        await _dbContext.SaveChangesAsync();
        TempData["AdminSuccess"] = "Đã xóa vé.";
        return RedirectToAction(nameof(Tickets));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateBooking(AdminBookingInput input)
    {
        var allowedStatuses = new[] { "Pending", "Paid", "Cancelled", "Refunded" };
        if (!allowedStatuses.Contains(input.PaymentStatus, StringComparer.OrdinalIgnoreCase))
        {
            TempData["AdminError"] = "Trạng thái thanh toán không hợp lệ.";
            return RedirectToAction(nameof(Tickets));
        }

        var booking = await _dbContext.Bookings.FindAsync(input.BookingId);
        if (booking is null) return NotFound();
        booking.PaymentStatus = allowedStatuses.First(status => string.Equals(status, input.PaymentStatus, StringComparison.OrdinalIgnoreCase));
        await _dbContext.SaveChangesAsync();
        TempData["AdminSuccess"] = "Đã cập nhật trạng thái đặt vé.";
        return RedirectToAction(nameof(Tickets));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteBooking(int id)
    {
        await using var transaction = await _dbContext.Database.BeginTransactionAsync();
        var booking = await _dbContext.Bookings.Include(item => item.TicketBookings)
            .ThenInclude(item => item.Ticket)
            .FirstOrDefaultAsync(item => item.BookingId == id);
        if (booking is null) return NotFound();

        var ticketIds = booking.TicketBookings.Select(item => item.TicketId).Distinct().ToArray();
        _dbContext.TicketBookings.RemoveRange(booking.TicketBookings);
        _dbContext.Bookings.Remove(booking);
        await _dbContext.SaveChangesAsync();

        var stillBookedTicketIds = await _dbContext.TicketBookings
            .Where(item => ticketIds.Contains(item.TicketId))
            .Select(item => item.TicketId)
            .Distinct()
            .ToListAsync();
        var unbookedTicketIds = ticketIds.Except(stillBookedTicketIds).ToArray();
        var ticketsToRelease = await _dbContext.Tickets
            .Where(ticket => unbookedTicketIds.Contains(ticket.TicketId))
            .ToListAsync();
        foreach (var ticket in ticketsToRelease) ticket.Status = "Available";

        await _dbContext.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["AdminSuccess"] = "Đã xóa lượt đặt vé và giải phóng các vé không còn liên kết.";
        return RedirectToAction(nameof(Tickets));
    }

    // =========================================================================
    // TIN TỨC & DANH MỤC (BLOGS & CATEGORIES)
    // =========================================================================
    [HttpGet]
    public async Task<IActionResult> News()
    {
        return View(await BuildNewsViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveCategory(AdminCategoryInput input)
    {
        if (!ModelState.IsValid)
        {
            TempData["AdminError"] = "Tên danh mục không hợp lệ.";
            return RedirectToAction(nameof(News));
        }

        var slug = string.IsNullOrWhiteSpace(input.Slug)
            ? Slugify(input.CategoryName)
            : Slugify(input.Slug);

        Category category;
        var isNew = !input.CategoryId.HasValue;
        if (isNew)
        {
            category = new Category();
            _dbContext.Categories.Add(category);
        }
        else
        {
            category = await _dbContext.Categories.FindAsync(input.CategoryId.GetValueOrDefault())
                ?? throw new InvalidOperationException("Không tìm thấy danh mục.");
        }

        category.CategoryName = input.CategoryName.Trim();
        category.Slug = slug;
        category.DisplayOrder = input.DisplayOrder;
        await _dbContext.SaveChangesAsync();
        TempData["AdminSuccess"] = isNew ? "Đã thêm danh mục tin tức." : "Đã cập nhật danh mục.";
        return RedirectToAction(nameof(News));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        var category = await _dbContext.Categories.FindAsync(id);
        if (category is null) return NotFound();
        if (await _dbContext.Blogs.AnyAsync(b => b.CategoryId == id))
        {
            TempData["AdminError"] = "Không thể xóa danh mục đang có bài viết.";
            return RedirectToAction(nameof(News));
        }

        _dbContext.Categories.Remove(category);
        await _dbContext.SaveChangesAsync();
        TempData["AdminSuccess"] = "Đã xóa danh mục.";
        return RedirectToAction(nameof(News));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveBlog(AdminBlogInput input)
    {
        if (!await _dbContext.Categories.AnyAsync(c => c.CategoryId == input.CategoryId))
        {
            ModelState.AddModelError(nameof(input.CategoryId), "Vui lòng chọn danh mục hợp lệ.");
        }

        if (!ModelState.IsValid)
        {
            return View(nameof(News), await BuildNewsViewModel(input));
        }

        var slug = string.IsNullOrWhiteSpace(input.Slug)
            ? Slugify(input.Title)
            : Slugify(input.Slug);

        Blog blog;
        var isNew = !input.BlogId.HasValue;
        if (isNew)
        {
            blog = new Blog
            {
                PublishDate = DateTime.Now,
                IsViews = 0
            };
            _dbContext.Blogs.Add(blog);
        }
        else
        {
            blog = await _dbContext.Blogs.FindAsync(input.BlogId.GetValueOrDefault())
                ?? throw new InvalidOperationException("Không tìm thấy bài viết.");
        }

        blog.Title = input.Title.Trim();
        blog.Slug = slug;
        blog.Summary = input.Summary?.Trim();
        blog.Content = input.Content.Trim();
        blog.ThumbnailUrl = input.ThumbnailUrl?.Trim();
        blog.CategoryId = input.CategoryId;
        blog.Author = string.IsNullOrWhiteSpace(input.Author) ? User.Identity?.Name ?? "Ban Biên Tập SLNA" : input.Author.Trim();
        blog.IsPublished = input.IsPublished;

        await _dbContext.SaveChangesAsync();
        TempData["AdminSuccess"] = isNew ? "Đã đăng bài viết mới." : "Đã cập nhật bài viết.";
        return RedirectToAction(nameof(News));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteBlog(int id)
    {
        var blog = await _dbContext.Blogs.FindAsync(id);
        if (blog is null) return NotFound();
        _dbContext.Blogs.Remove(blog);
        await _dbContext.SaveChangesAsync();
        TempData["AdminSuccess"] = "Đã xóa bài viết.";
        return RedirectToAction(nameof(News));
    }

    // =========================================================================
    // SẢN PHẨM & ĐƠN HÀNG (PRODUCTS & ORDERS)
    // =========================================================================
    [HttpGet]
    public async Task<IActionResult> Products()
    {
        return View(await BuildProductsViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveProduct(AdminProductInput input)
    {
        if (!ModelState.IsValid)
        {
            return View(nameof(Products), await BuildProductsViewModel(input));
        }

        Product product;
        var isNew = !input.ProductId.HasValue;
        if (isNew)
        {
            product = new Product();
            _dbContext.Products.Add(product);
        }
        else
        {
            product = await _dbContext.Products.FindAsync(input.ProductId.GetValueOrDefault())
                ?? throw new InvalidOperationException("Không tìm thấy sản phẩm.");
        }

        product.ProductName = input.ProductName.Trim();
        product.Description = input.Description?.Trim();
        product.Price = input.Price;
        product.StockQuantity = input.StockQuantity;
        product.ImageUrl = input.ImageUrl?.Trim();
        product.Category = string.IsNullOrWhiteSpace(input.Category) ? "Áo thi đấu" : input.Category.Trim();
        product.IsActive = input.IsActive;

        await _dbContext.SaveChangesAsync();
        TempData["AdminSuccess"] = isNew ? "Đã thêm sản phẩm SLNA Store." : "Đã cập nhật sản phẩm.";
        return RedirectToAction(nameof(Products));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProduct(int id)
    {
        var product = await _dbContext.Products.FindAsync(id);
        if (product is null) return NotFound();
        if (await _dbContext.OrderDetails.AnyAsync(od => od.ProductId == id))
        {
            TempData["AdminError"] = "Sản phẩm đã phát sinh đơn hàng, không thể xóa. Hãy tắt trạng thái bán thay thế.";
            return RedirectToAction(nameof(Products));
        }

        _dbContext.Products.Remove(product);
        await _dbContext.SaveChangesAsync();
        TempData["AdminSuccess"] = "Đã xóa sản phẩm.";
        return RedirectToAction(nameof(Products));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateProductOrder(AdminProductOrderInput input)
    {
        var order = await _dbContext.ProductOrders.FindAsync(input.OrderId);
        if (order is null) return NotFound();

        var allowedOrderStatuses = new[] { "Pending", "Processing", "Shipping", "Completed", "Cancelled" };
        var allowedPaymentStatuses = new[] { "Pending", "Paid", "Failed", "Refunded" };
        if (!allowedOrderStatuses.Contains(input.OrderStatus, StringComparer.OrdinalIgnoreCase) ||
            !allowedPaymentStatuses.Contains(input.PaymentStatus, StringComparer.OrdinalIgnoreCase))
        {
            TempData["AdminError"] = "Trạng thái đơn hàng hoặc thanh toán không hợp lệ.";
            return RedirectToAction(nameof(Products));
        }

        order.OrderStatus = allowedOrderStatuses.First(s => string.Equals(s, input.OrderStatus, StringComparison.OrdinalIgnoreCase));
        order.PaymentStatus = allowedPaymentStatuses.First(s => string.Equals(s, input.PaymentStatus, StringComparison.OrdinalIgnoreCase));
        await _dbContext.SaveChangesAsync();
        TempData["AdminSuccess"] = $"Đã cập nhật đơn hàng #{order.OrderId}.";
        return RedirectToAction(nameof(Products));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteProductOrder(int id)
    {
        await using var tx = await _dbContext.Database.BeginTransactionAsync();
        var order = await _dbContext.ProductOrders
            .Include(o => o.OrderDetails)
            .FirstOrDefaultAsync(o => o.OrderId == id);
        if (order is null) return NotFound();

        _dbContext.OrderDetails.RemoveRange(order.OrderDetails);
        _dbContext.ProductOrders.Remove(order);
        await _dbContext.SaveChangesAsync();
        await tx.CommitAsync();

        TempData["AdminSuccess"] = $"Đã xóa đơn hàng #{id}.";
        return RedirectToAction(nameof(Products));
    }

    // =========================================================================
    // BANNER & NHÀ TÀI TRỢ (MEDIA)
    // =========================================================================
    [HttpGet]
    public async Task<IActionResult> Media()
    {
        return View(await BuildMediaViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveBanner(AdminBannerInput input)
    {
        if (!ModelState.IsValid)
        {
            return View(nameof(Media), await BuildMediaViewModel(bannerInput: input));
        }

        Banner banner;
        var isNew = !input.BannerId.HasValue;
        if (isNew)
        {
            banner = new Banner();
            _dbContext.Banners.Add(banner);
        }
        else
        {
            banner = await _dbContext.Banners.FindAsync(input.BannerId.GetValueOrDefault())
                ?? throw new InvalidOperationException("Không tìm thấy banner.");
        }

        banner.Title = input.Title?.Trim();
        banner.ImageUrl = input.ImageUrl.Trim();
        banner.TargetUrl = input.TargetUrl?.Trim();
        banner.Position = string.IsNullOrWhiteSpace(input.Position) ? "HomeSlider" : input.Position.Trim();
        banner.DisplayOrder = input.DisplayOrder;
        banner.IsActive = input.IsActive;

        await _dbContext.SaveChangesAsync();
        TempData["AdminSuccess"] = isNew ? "Đã thêm banner." : "Đã cập nhật banner.";
        return RedirectToAction(nameof(Media));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteBanner(int id)
    {
        var banner = await _dbContext.Banners.FindAsync(id);
        if (banner is null) return NotFound();
        _dbContext.Banners.Remove(banner);
        await _dbContext.SaveChangesAsync();
        TempData["AdminSuccess"] = "Đã xóa banner.";
        return RedirectToAction(nameof(Media));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SaveSponsor(AdminSponsorInput input)
    {
        if (!ModelState.IsValid)
        {
            return View(nameof(Media), await BuildMediaViewModel(sponsorInput: input));
        }

        Sponsor sponsor;
        var isNew = !input.SponsorId.HasValue;
        if (isNew)
        {
            sponsor = new Sponsor();
            _dbContext.Sponsors.Add(sponsor);
        }
        else
        {
            sponsor = await _dbContext.Sponsors.FindAsync(input.SponsorId.GetValueOrDefault())
                ?? throw new InvalidOperationException("Không tìm thấy nhà tài trợ.");
        }

        sponsor.SponsorName = input.SponsorName.Trim();
        sponsor.LogoUrl = input.LogoUrl.Trim();
        sponsor.WebsiteUrl = input.WebsiteUrl?.Trim();
        sponsor.SponsorType = string.IsNullOrWhiteSpace(input.SponsorType) ? "Sponsor" : input.SponsorType.Trim();
        sponsor.DisplayOrder = input.DisplayOrder;
        sponsor.IsActive = input.IsActive;

        await _dbContext.SaveChangesAsync();
        TempData["AdminSuccess"] = isNew ? "Đã thêm nhà tài trợ." : "Đã cập nhật nhà tài trợ.";
        return RedirectToAction(nameof(Media));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteSponsor(int id)
    {
        var sponsor = await _dbContext.Sponsors.FindAsync(id);
        if (sponsor is null) return NotFound();
        _dbContext.Sponsors.Remove(sponsor);
        await _dbContext.SaveChangesAsync();
        TempData["AdminSuccess"] = "Đã xóa nhà tài trợ.";
        return RedirectToAction(nameof(Media));
    }

    // =========================================================================
    // HỘP THƯ LIÊN HỆ (CONTACTS)
    // =========================================================================
    [HttpGet]
    public async Task<IActionResult> Contacts()
    {
        var contacts = await _dbContext.Contacts.AsNoTracking()
            .OrderBy(c => c.IsRead == true)
            .ThenByDescending(c => c.CreatedAt)
            .ToListAsync();

        return View(new AdminContactsViewModel
        {
            Contacts = contacts,
            UnreadCount = contacts.Count(c => c.IsRead != true)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleContactRead(int id)
    {
        var contact = await _dbContext.Contacts.FindAsync(id);
        if (contact is null) return NotFound();
        contact.IsRead = !(contact.IsRead ?? false);
        await _dbContext.SaveChangesAsync();
        TempData["AdminSuccess"] = contact.IsRead == true ? "Đã đánh dấu đã đọc." : "Đã đánh dấu chưa đọc.";
        return RedirectToAction(nameof(Contacts));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteContact(int id)
    {
        var contact = await _dbContext.Contacts.FindAsync(id);
        if (contact is null) return NotFound();
        _dbContext.Contacts.Remove(contact);
        await _dbContext.SaveChangesAsync();
        TempData["AdminSuccess"] = "Đã xóa liên hệ.";
        return RedirectToAction(nameof(Contacts));
    }

    // =========================================================================
    // VIEW MODEL BUILDERS & HELPERS
    // =========================================================================
    private async Task<AdminUsersViewModel> BuildUsersViewModel(AdminUserInput? input = null)
    {
        return new AdminUsersViewModel
        {
            NewUser = input ?? new AdminUserInput(),
            Users = await _dbContext.Users.AsNoTracking()
                .OrderBy(user => user.Username)
                .Select(user => new AdminUserRowViewModel
                {
                    UserId = user.UserId,
                    FullName = user.FullName,
                    Username = user.Username,
                    Email = user.Email,
                    PhoneNumber = user.PhoneNumber,
                    Role = user.Role,
                    IsActive = user.IsActive
                }).ToListAsync()
        };
    }

    private async Task<IActionResult> InvalidUsersView(AdminUserInput input)
    {
        return View(nameof(Users), await BuildUsersViewModel(input));
    }

    private async Task<IActionResult> InvalidMatchesView(AdminMatchInput input)
    {
        return View(nameof(Matches), new AdminMatchesViewModel
        {
            NewMatch = input,
            Matches = await _dbContext.Matches.AsNoTracking().OrderByDescending(match => match.MatchDate).ToListAsync()
        });
    }

    private async Task<AdminPlayersViewModel> BuildPlayersViewModel(AdminPlayerInput? input = null)
    {
        return new AdminPlayersViewModel
        {
            NewPlayer = input ?? new AdminPlayerInput(),
            Players = await _dbContext.Players.AsNoTracking()
                .Include(p => p.PlayerStats)
                .OrderBy(player => player.JerseyNumber)
                .ThenBy(player => player.FullName)
                .ToListAsync()
        };
    }

    private async Task<IActionResult> InvalidPlayersView(AdminPlayerInput input)
    {
        return View(nameof(Players), await BuildPlayersViewModel(input));
    }

    private async Task<AdminTicketsViewModel> BuildTicketsViewModel(AdminTicketInput? input = null)
    {
        return new AdminTicketsViewModel
        {
            NewTicket = input ?? new AdminTicketInput(),
            Matches = await _dbContext.Matches.AsNoTracking().OrderByDescending(match => match.MatchDate).ToListAsync(),
            Tickets = await _dbContext.Tickets.AsNoTracking().Include(ticket => ticket.Match)
                .OrderByDescending(ticket => ticket.Match.MatchDate).ThenBy(ticket => ticket.SeatZone).ThenBy(ticket => ticket.SeatNumber)
                .Take(300).ToListAsync(),
            Bookings = await _dbContext.Bookings.AsNoTracking().OrderByDescending(booking => booking.BookingDate)
                .Select(booking => new AdminBookingRowViewModel
                {
                    BookingId = booking.BookingId,
                    CustomerName = booking.CustomerName,
                    CustomerPhone = booking.CustomerPhone,
                    BookingDate = booking.BookingDate,
                    TotalAmount = booking.TotalAmount,
                    PaymentStatus = booking.PaymentStatus ?? "Pending",
                    TicketCount = booking.TicketBookings.Count
                }).Take(300).ToListAsync()
        };
    }

    private async Task<IActionResult> InvalidTicketsView(AdminTicketInput input)
    {
        return View(nameof(Tickets), await BuildTicketsViewModel(input));
    }

    private async Task<AdminNewsViewModel> BuildNewsViewModel(AdminBlogInput? blogInput = null, AdminCategoryInput? categoryInput = null)
    {
        return new AdminNewsViewModel
        {
            NewBlog = blogInput ?? new AdminBlogInput(),
            NewCategory = categoryInput ?? new AdminCategoryInput(),
            Categories = await _dbContext.Categories.AsNoTracking()
                .OrderBy(c => c.DisplayOrder ?? 0)
                .ThenBy(c => c.CategoryName)
                .ToListAsync(),
            Blogs = await _dbContext.Blogs.AsNoTracking()
                .Include(b => b.Category)
                .OrderByDescending(b => b.PublishDate)
                .Take(200)
                .ToListAsync()
        };
    }

    private async Task<AdminProductsViewModel> BuildProductsViewModel(AdminProductInput? productInput = null)
    {
        return new AdminProductsViewModel
        {
            NewProduct = productInput ?? new AdminProductInput(),
            Products = await _dbContext.Products.AsNoTracking()
                .OrderByDescending(p => p.ProductId)
                .ToListAsync(),
            Orders = await _dbContext.ProductOrders.AsNoTracking()
                .Include(o => o.OrderDetails)
                .ThenInclude(od => od.Product)
                .OrderByDescending(o => o.OrderDate)
                .Take(200)
                .ToListAsync()
        };
    }

    private async Task<AdminMediaViewModel> BuildMediaViewModel(AdminBannerInput? bannerInput = null, AdminSponsorInput? sponsorInput = null)
    {
        return new AdminMediaViewModel
        {
            NewBanner = bannerInput ?? new AdminBannerInput(),
            NewSponsor = sponsorInput ?? new AdminSponsorInput(),
            Banners = await _dbContext.Banners.AsNoTracking()
                .OrderBy(b => b.DisplayOrder ?? 0)
                .ThenByDescending(b => b.BannerId)
                .ToListAsync(),
            Sponsors = await _dbContext.Sponsors.AsNoTracking()
                .OrderBy(s => s.DisplayOrder ?? 0)
                .ThenByDescending(s => s.SponsorId)
                .ToListAsync()
        };
    }

    private static string Slugify(string value)
    {
        var decomposed = value.Trim().Normalize(NormalizationForm.FormD)
            .Replace('đ', 'd')
            .Replace('Đ', 'D');
        var ascii = string.Concat(decomposed
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark))
            .ToLowerInvariant();
        var slug = System.Text.RegularExpressions.Regex.Replace(ascii, @"[^a-z0-9]+", "-").Trim('-');
        return string.IsNullOrWhiteSpace(slug) ? $"slna-{DateTimeOffset.UtcNow.ToUnixTimeSeconds()}" : slug;
    }

    private int CurrentUserId()
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    }
}
