using System.Text.RegularExpressions;
using DoAnSLNA.Data;
using DoAnSLNA.Models;
using DoAnSLNA.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoAnSLNA.Controllers;

public class TicketsController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public TicketsController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IActionResult> Index(int? matchId)
    {
        var now = DateTime.Now;
        var matches = await _dbContext.Matches
            .AsNoTracking()
            .OrderBy(match => match.MatchDate)
            .ToListAsync();

        if (matchId.HasValue && matches.All(match => match.MatchId != matchId.Value))
        {
            return NotFound();
        }

        var selectedMatch = matchId.HasValue
            ? matches.First(match => match.MatchId == matchId.Value)
            : matches.FirstOrDefault(match => match.MatchDate >= now) ?? matches.LastOrDefault();

        var ticketZones = selectedMatch is null
            ? new List<TicketZoneViewModel>()
            : await _dbContext.Tickets
                .AsNoTracking()
                .Where(ticket => ticket.MatchId == selectedMatch.MatchId)
                .GroupBy(ticket => ticket.SeatZone)
                .Select(group => new
                {
                    Name = group.Key,
                    Total = group.Count(),
                    Price = group.Min(ticket => (decimal?)ticket.Price),
                    Available = group.Count(ticket => ticket.Status == null || ticket.Status == "Available"),
                    SimulatedSold = group.Count(ticket => ticket.Status == "Sold-Demo")
                })
                .Select(zone => new TicketZoneViewModel
                {
                    Name = zone.Name,
                    Price = zone.Price,
                    TotalSeats = zone.Total,
                    AvailableSeats = zone.Available,
                    SoldSeats = zone.Total - zone.Available,
                    ActualSoldSeats = zone.Total - zone.Available - zone.SimulatedSold,
                    SimulatedSoldSeats = zone.SimulatedSold,
                    OccupancyPercent = zone.Total == 0
                        ? 0
                        : (int)Math.Round(100.0 * (zone.Total - zone.Available) / zone.Total),
                    IsDemo = zone.SimulatedSold > 0
                })
                .OrderBy(zone => zone.Name)
                .ToListAsync();

        var isSampleData = ticketZones.Count == 0;
        if (isSampleData)
        {
            ticketZones = CreateSampleTicketZones();
        }

        var model = new TicketSalesViewModel
        {
            Matches = matches,
            SelectedMatchId = selectedMatch?.MatchId,
            SelectedMatch = selectedMatch,
            TicketZones = ticketZones,
            StadiumSections = CreateStadiumSections(ticketZones),
            IsSampleData = isSampleData
        };

        return View(model);
    }

    private static List<TicketZoneViewModel> CreateSampleTicketZones()
    {
        var sampleZones = new (string Name, int Total, int Sold, decimal Price)[]
        {
            ("Khán đài A5", 1750, 735, 70000m),
            ("Khán đài A3", 1750, 1418, 100000m),
            ("Khán đài A1", 1750, 1645, 200000m),
            ("Khán đài A2", 1750, 1278, 100000m),
            ("Khán đài B", 6000, 4560, 70000m),
            ("Khán đài C", 1200, 696, 70000m),
            ("Khán đài D12 - Khu khách", 501, 320, 70000m)
        };

        return sampleZones.Select(zone => new TicketZoneViewModel
        {
            Name = zone.Name,
            Price = zone.Price,
            TotalSeats = zone.Total,
            SoldSeats = zone.Sold,
            AvailableSeats = zone.Total - zone.Sold,
            OccupancyPercent = (int)Math.Round(100.0 * zone.Sold / zone.Total),
            IsDemo = true
        }).ToList();
    }

    private static List<StadiumSectionViewModel> CreateStadiumSections(
        IReadOnlyList<TicketZoneViewModel> ticketZones)
    {
        var definitions = new (string Label, string Codes, string CssClass)[]
        {
            ("A5", "A5", "sales-stand-a5"),
            ("A3", "A3", "sales-stand-a3"),
            ("A1 · VIP", "A1", "sales-stand-a1"),
            ("A2", "A2", "sales-stand-a2"),
            ("A4", "A4", "sales-stand-a4"),
            ("D11", "D11", "sales-stand-d11"),
            ("D12 · KHÁCH", "D12", "sales-stand-d12"),
            ("D13", "D13", "sales-stand-d13"),
            ("C7", "C7", "sales-stand-c7"),
            ("C6", "C6", "sales-stand-c6"),
            ("B15 · B14 · B13", "B15|B14|B13", "sales-stand-b-left"),
            ("B12 · B10 · B9 · B8", "B12|B10|B9|B8", "sales-stand-b-right")
        };

        return definitions.Select(section => new StadiumSectionViewModel
        {
            Label = section.Label,
            Codes = section.Codes,
            CssClass = section.CssClass,
            TicketZone = ticketZones.FirstOrDefault(zone =>
                (section.CssClass.StartsWith("sales-stand-b-", StringComparison.Ordinal) &&
                 zone.Name.Equals("Khán đài B", StringComparison.OrdinalIgnoreCase)) ||
                section.Codes.Split('|').Any(code =>
                    Regex.IsMatch(
                        zone.Name,
                        $@"(?<![A-Z0-9]){Regex.Escape(code)}(?![A-Z0-9])",
                        RegexOptions.IgnoreCase)) ||
                (section.CssClass.StartsWith("sales-stand-a", StringComparison.Ordinal) &&
                 zone.Name.Equals("Khán đài A", StringComparison.OrdinalIgnoreCase)) ||
                (section.CssClass == "sales-stand-d12" &&
                 zone.Name.Contains("khán đài d", StringComparison.OrdinalIgnoreCase) &&
                 zone.Name.Contains("d12", StringComparison.OrdinalIgnoreCase)) ||
                ((section.CssClass == "sales-stand-c6" || section.CssClass == "sales-stand-c7") &&
                 zone.Name.Equals("Khán đài C", StringComparison.OrdinalIgnoreCase)) ||
                ((section.CssClass == "sales-stand-d11" || section.CssClass == "sales-stand-d12" || section.CssClass == "sales-stand-d13") &&
                 zone.Name.Equals("Khán đài D", StringComparison.OrdinalIgnoreCase)))
        }).ToList();
    }
}
