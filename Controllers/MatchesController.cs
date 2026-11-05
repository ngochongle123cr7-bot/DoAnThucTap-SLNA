using DoAnSLNA.Data;
using DoAnSLNA.ViewModels;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoAnSLNA.Controllers;

public class MatchesController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public MatchesController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IActionResult> Index()
    {
        var now = DateTime.Now;
        var matches = await _dbContext.Matches
            .AsNoTracking()
            .OrderBy(match => match.MatchDate)
            .ToListAsync();

        var model = new MatchListViewModel
        {
            UpcomingMatches = matches
                .Where(match => match.MatchDate >= now)
                .OrderBy(match => match.MatchDate)
                .ToList(),
            CompletedMatches = matches
                .Where(match => match.MatchDate < now)
                .OrderByDescending(match => match.MatchDate)
                .ToList()
        };

        return View(model);
    }
}
