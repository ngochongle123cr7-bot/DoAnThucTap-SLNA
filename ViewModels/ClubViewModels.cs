using DoAnSLNA.Models;

namespace DoAnSLNA.ViewModels;

public class HomeViewModel
{
    public Match? NextMatch { get; set; }
    public bool IsDemoNextMatch { get; set; }
    public IReadOnlyList<Match> TicketMatches { get; set; } = Array.Empty<Match>();
    public int? SelectedTicketMatchId { get; set; }
    public IReadOnlyList<StadiumSectionViewModel> StadiumSections { get; set; } = Array.Empty<StadiumSectionViewModel>();
    public Player? KeyPlayer { get; set; }
    public IReadOnlyList<Player> FeaturedPlayers { get; set; } = Array.Empty<Player>();
    public IReadOnlyList<Blog> LatestNews { get; set; } = Array.Empty<Blog>();
    public IReadOnlyList<TicketZoneViewModel> TicketZones { get; set; } = Array.Empty<TicketZoneViewModel>();
    public IReadOnlyList<FanLeaderboardEntryViewModel> FanLeaderboard { get; set; } = Array.Empty<FanLeaderboardEntryViewModel>();
    public Product? FeaturedProduct { get; set; }
    public string FeaturedProductImageUrl { get; set; } = "/images/LogoSLNA.png";
    public GoalHighlightViewModel GoalHighlight { get; set; } = new();
}

public class GoalHighlightViewModel
{
    public string Match { get; set; } = string.Empty;
    public IReadOnlyList<GoalHighlightEventViewModel> Events { get; set; } = Array.Empty<GoalHighlightEventViewModel>();
}

public class GoalHighlightEventViewModel
{
    public int Minute { get; set; }
    public string Player { get; set; } = string.Empty;
    public string Team { get; set; } = string.Empty;
    public int X { get; set; }
    public int Y { get; set; }
    public int DelayMs { get; set; }
    public IReadOnlyList<GoalHighlightPlayerPositionViewModel> Players { get; set; } = Array.Empty<GoalHighlightPlayerPositionViewModel>();
    public string Commentary { get; set; } = string.Empty;
    public string VoiceLine { get; set; } = string.Empty;
}

public class GoalHighlightPlayerPositionViewModel
{
    public string Id { get; set; } = string.Empty;
    public int X { get; set; }
    public int Y { get; set; }
}

public class TicketZoneViewModel
{
    public string Name { get; set; } = string.Empty;
    public decimal? Price { get; set; }
    public int OccupancyPercent { get; set; }
    public int AvailableSeats { get; set; }
    public int SoldSeats { get; set; }
    public int ActualSoldSeats { get; set; }
    public int SimulatedSoldSeats { get; set; }
    public int TotalSeats { get; set; }
    public bool IsDemo { get; set; }
}

public class StadiumSectionViewModel
{
    public string Label { get; set; } = string.Empty;
    public string Codes { get; set; } = string.Empty;
    public string CssClass { get; set; } = string.Empty;
    public TicketZoneViewModel? TicketZone { get; set; }
}

public class TicketSalesViewModel
{
    public IReadOnlyList<Match> Matches { get; set; } = Array.Empty<Match>();
    public int? SelectedMatchId { get; set; }
    public Match? SelectedMatch { get; set; }
    public IReadOnlyList<TicketZoneViewModel> TicketZones { get; set; } = Array.Empty<TicketZoneViewModel>();
    public IReadOnlyList<StadiumSectionViewModel> StadiumSections { get; set; } = Array.Empty<StadiumSectionViewModel>();
    public bool IsSampleData { get; set; }
}

public class FanLeaderboardEntryViewModel
{
    public int Rank { get; set; }
    public int TicketsPurchased { get; set; }
}

public class MatchListViewModel
{
    public IReadOnlyList<Match> UpcomingMatches { get; set; } = Array.Empty<Match>();
    public IReadOnlyList<Match> CompletedMatches { get; set; } = Array.Empty<Match>();
}
