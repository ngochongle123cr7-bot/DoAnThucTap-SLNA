using System.Diagnostics;
using DoAnSLNA.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DoAnSLNA.Models;
using DoAnSLNA.ViewModels;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace DoAnSLNA.Controllers;

public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly ApplicationDbContext _dbContext;
    private readonly IWebHostEnvironment _environment;

    public HomeController(ILogger<HomeController> logger, ApplicationDbContext dbContext, IWebHostEnvironment environment)
    {
        _logger = logger;
        _dbContext = dbContext;
        _environment = environment;
    }

    public async Task<IActionResult> Index(int? ticketMatchId)
    {
        var now = DateTime.Now;
        var players = await _dbContext.Players
            .AsNoTracking()
            .Include(player => player.PlayerStats)
            .ToListAsync();
        var ticketMatches = await _dbContext.Matches
            .AsNoTracking()
            .OrderBy(match => match.MatchDate)
            .ToListAsync();
        if (ticketMatchId.HasValue && ticketMatches.All(match => match.MatchId != ticketMatchId.Value))
        {
            return NotFound();
        }

        var nextMatch = ticketMatches.FirstOrDefault(match => match.MatchDate >= now);
        var isDemoNextMatch = nextMatch is null;
        nextMatch ??= new DoAnSLNA.Models.Match
        {
            OpponentTeam = "Hoàng Anh Gia Lai",
            MatchDate = DateTime.Today.AddDays(1).AddHours(18),
            Stadium = "Sân vận động Vinh",
            Competition = "V.League 1",
            Status = "Lịch đấu minh họa"
        };

        var selectedTicketMatch = ticketMatchId.HasValue
            ? ticketMatches.First(match => match.MatchId == ticketMatchId.Value)
            : ticketMatches.FirstOrDefault(match => match.MatchDate >= now) ?? ticketMatches.LastOrDefault();
        var ticketZones = selectedTicketMatch is null
            ? CreateDemoTicketZones()
            : await _dbContext.Tickets
                .AsNoTracking()
                .Where(ticket => ticket.MatchId == selectedTicketMatch.MatchId)
                .GroupBy(ticket => ticket.SeatZone)
                .Select(group => new
                {
                    Zone = group.Key,
                    Total = group.Count(),
                    Price = group.Min(ticket => (decimal?)ticket.Price),
                    Available = group.Count(ticket => ticket.Status == null || ticket.Status == "Available"),
                    SimulatedSold = group.Count(ticket => ticket.Status == "Sold-Demo")
                })
                .Select(zone => new TicketZoneViewModel
                {
                    Name = zone.Zone,
                    Price = zone.Price,
                    OccupancyPercent = zone.Total == 0
                        ? 0
                        : (int)Math.Round(100.0 * (zone.Total - zone.Available) / zone.Total),
                    AvailableSeats = zone.Available,
                    SoldSeats = zone.Total - zone.Available,
                    TotalSeats = zone.Total,
                    ActualSoldSeats = zone.Total - zone.Available - zone.SimulatedSold,
                    SimulatedSoldSeats = zone.SimulatedSold,
                    IsDemo = zone.SimulatedSold > 0
                })
                .OrderBy(zone => zone.Name)
                .ToListAsync();
        if (ticketZones.Count == 0)
        {
            ticketZones = CreateDemoTicketZones();
        }
        var stadiumSections = CreateStadiumSections(ticketZones);

        var monthStart = new DateTime(now.Year, now.Month, 1);
        var fanPurchases = await _dbContext.TicketBookings
            .AsNoTracking()
            .Where(ticketBooking => ticketBooking.Booking.BookingDate >= monthStart)
            .GroupBy(ticketBooking => ticketBooking.Booking.CustomerName)
            .Select(group => group.Count())
            .OrderByDescending(ticketCount => ticketCount)
            .Take(5)
            .ToListAsync();

        var products = await _dbContext.Products
            .AsNoTracking()
            .Where(product => product.IsActive != false && product.StockQuantity > 0)
            .OrderBy(product => product.ProductName)
            .ToListAsync();
        var highlightJson = await System.IO.File.ReadAllTextAsync(
            Path.Combine(_environment.WebRootPath, "data", "goal-highlight.json"));
        var goalHighlight = JsonSerializer.Deserialize<GoalHighlightViewModel>(
            highlightJson,
            new JsonSerializerOptions(JsonSerializerDefaults.Web))
            ?? throw new InvalidDataException("The goal highlight JSON could not be read.");
        var featuredProduct = products.FirstOrDefault(product =>
            product.ProductName.Contains("áo", StringComparison.OrdinalIgnoreCase) ||
            (product.Category?.Contains("áo", StringComparison.OrdinalIgnoreCase) ?? false));
        var featuredProductImageUrl = "/images/LogoSLNA.png";

        if (!string.IsNullOrWhiteSpace(featuredProduct?.ImageUrl))
        {
            if (Uri.TryCreate(featuredProduct.ImageUrl, UriKind.Absolute, out var imageUri) &&
                imageUri.Scheme is "http" or "https")
            {
                featuredProductImageUrl = featuredProduct.ImageUrl;
            }
            else
            {
                var relativeImagePath = featuredProduct.ImageUrl
                    .TrimStart('~', '/', '\\')
                    .Replace('/', Path.DirectorySeparatorChar)
                    .Replace('\\', Path.DirectorySeparatorChar);
                var imagePath = Path.Combine(_environment.WebRootPath, relativeImagePath);
                if (System.IO.File.Exists(imagePath))
                {
                    featuredProductImageUrl = "/" + relativeImagePath.Replace(Path.DirectorySeparatorChar, '/');
                }
            }
        }

        var model = new HomeViewModel
        {
            NextMatch = nextMatch,
            IsDemoNextMatch = isDemoNextMatch,
            TicketMatches = ticketMatches,
            SelectedTicketMatchId = selectedTicketMatch?.MatchId,
            StadiumSections = stadiumSections,
            KeyPlayer = players.FirstOrDefault(player => player.FullName.Contains("Olaha", StringComparison.OrdinalIgnoreCase)),
            FeaturedPlayers = players
                .OrderByDescending(player => player.PlayerStats.Sum(stat => stat.Goals ?? 0))
                .ThenByDescending(player => player.PlayerStats.Sum(stat => stat.Appearances ?? 0))
                .ThenBy(player => player.JerseyNumber)
                .Take(4)
                .ToList(),
            LatestNews = await _dbContext.Blogs
                .AsNoTracking()
                .Where(blog => blog.IsPublished != false)
                .OrderByDescending(blog => blog.PublishDate)
                .Take(3)
                .ToListAsync(),
            TicketZones = ticketZones,
            FanLeaderboard = fanPurchases
                .Select((ticketCount, index) => new FanLeaderboardEntryViewModel
                {
                    Rank = index + 1,
                    TicketsPurchased = ticketCount
                })
                .ToList(),
            FeaturedProduct = featuredProduct,
            FeaturedProductImageUrl = featuredProductImageUrl,
            GoalHighlight = goalHighlight
        };

        return View(model);
    }

    private static List<TicketZoneViewModel> CreateDemoTicketZones()
    {
        var demoSections = new (string Name, int Occupancy)[]
        {
            ("B8-B9-B10", 76), ("C7", 58), ("C6", 68), ("A5", 42), ("A3", 81),
            ("A1", 94), ("A2", 73), ("D11", 55), ("D12", 64), ("D13", 48)
        };

        return demoSections
            .Select(section => new TicketZoneViewModel
            {
                Name = section.Name,
                Price = section.Name switch
                {
                    "A1" => 200000m,
                    "A2" => 100000m,
                    "A3" => 100000m,
                    "A5" => 70000m,
                    "B8-B9-B10" => 70000m,
                    "C6" or "C7" => 70000m,
                    _ => 70000m
                },
                OccupancyPercent = section.Occupancy,
                TotalSeats = 100,
                SoldSeats = section.Occupancy,
                AvailableSeats = 100 - section.Occupancy,
                SimulatedSoldSeats = section.Occupancy,
                IsDemo = true
            })
            .ToList();
    }

    private static List<StadiumSectionViewModel> CreateStadiumSections(
        IReadOnlyList<TicketZoneViewModel> ticketZones)
    {
        var sectionDefinitions = new (string Label, string Codes, string CssClass)[]
        {
            ("B8 · B9 · B10", "B8|B9|B10", "stadium-zone-b"),
            ("C7", "C7", "stadium-zone-c7"),
            ("C6", "C6", "stadium-zone-c6"),
            ("A5", "A5", "stadium-zone-a5"),
            ("A3", "A3", "stadium-zone-a3"),
            ("A1", "A1", "stadium-zone-a1"),
            ("A2", "A2", "stadium-zone-a2"),
            ("D11", "D11", "stadium-zone-d11"),
            ("D12 · KHU KHÁCH", "D12", "stadium-zone-d12"),
            ("D13", "D13", "stadium-zone-d13")
        };

        return sectionDefinitions
            .Select(section => new StadiumSectionViewModel
            {
                Label = section.Label,
                Codes = section.Codes,
                CssClass = section.CssClass,
                TicketZone = ticketZones.FirstOrDefault(zone =>
                    (section.CssClass == "stadium-zone-b" &&
                     string.Equals(zone.Name, "Khán đài B", StringComparison.OrdinalIgnoreCase)) ||
                    section.Codes.Split('|').Any(code =>
                        Regex.IsMatch(
                            zone.Name,
                            $@"(?<![A-Z0-9]){Regex.Escape(code)}(?![A-Z0-9])",
                            RegexOptions.IgnoreCase)))
            })
            .ToList();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    public IActionResult Simulator()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
