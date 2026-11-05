using System.Security.Claims;
using DoAnSLNA.Data;
using DoAnSLNA.Models;
using DoAnSLNA.Services;
using DoAnSLNA.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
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
            RecentBookings = await _dbContext.Bookings
                .AsNoTracking()
                .OrderByDescending(booking => booking.BookingDate)
                .Take(8)
                .Select(booking => new RecentBookingViewModel
                {
                    CustomerName = booking.CustomerName,
                    BookingDate = booking.BookingDate,
                    TotalAmount = booking.TotalAmount,
                    PaymentStatus = booking.PaymentStatus ?? "Chưa cập nhật"
                })
                .ToListAsync()
        };

        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Users()
    {
        var model = new AdminUsersViewModel
        {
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
                })
                .ToListAsync()
        };
        return View(model);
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
            user = await _dbContext.Users.FindAsync(input.UserId.GetValueOrDefault()) ?? throw new InvalidOperationException("Không tìm thấy tài khoản cần cập nhật.");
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
            match = await _dbContext.Matches.FindAsync(input.MatchId.GetValueOrDefault()) ?? throw new InvalidOperationException("Không tìm thấy trận đấu cần cập nhật.");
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

    [HttpGet]
    public async Task<IActionResult> Players()
    {
        return View(new AdminPlayersViewModel
        {
            Players = await _dbContext.Players.AsNoTracking().OrderBy(player => player.FullName).ToListAsync()
        });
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
            player = await _dbContext.Players.FindAsync(input.PlayerId.GetValueOrDefault()) ?? throw new InvalidOperationException("Không tìm thấy cầu thủ cần cập nhật.");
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
            TempData["AdminError"] = "Không thể xóa cầu thủ đã có thống kê mùa giải.";
            return RedirectToAction(nameof(Players));
        }
        _dbContext.Players.Remove(player);
        await _dbContext.SaveChangesAsync();
        TempData["AdminSuccess"] = "Đã xóa cầu thủ.";
        return RedirectToAction(nameof(Players));
    }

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

    private async Task<IActionResult> InvalidPlayersView(AdminPlayerInput input)
    {
        return View(nameof(Players), new AdminPlayersViewModel
        {
            NewPlayer = input,
            Players = await _dbContext.Players.AsNoTracking().OrderBy(player => player.FullName).ToListAsync()
        });
    }

    private async Task<AdminTicketsViewModel> BuildTicketsViewModel(AdminTicketInput? input = null)
    {
        return new AdminTicketsViewModel
        {
            NewTicket = input ?? new AdminTicketInput(),
            Matches = await _dbContext.Matches.AsNoTracking().OrderByDescending(match => match.MatchDate).ToListAsync(),
            Tickets = await _dbContext.Tickets.AsNoTracking().Include(ticket => ticket.Match)
                .OrderBy(ticket => ticket.Match.MatchDate).ThenBy(ticket => ticket.SeatZone).ThenBy(ticket => ticket.SeatNumber)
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

    private int CurrentUserId()
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;
    }
}
