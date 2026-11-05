using DoAnSLNA.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoAnSLNA.Controllers;

public class PlayersController : Controller
{
    private readonly ApplicationDbContext _dbContext;

    public PlayersController(ApplicationDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IActionResult> Index()
    {
        var players = await _dbContext.Players
            .AsNoTracking()
            .OrderBy(player => player.Position)
            .ThenBy(player => player.JerseyNumber)
            .ToListAsync();

        return View(players);
    }

    public async Task<IActionResult> Details(int id)
    {
        var player = await _dbContext.Players
            .AsNoTracking()
            .Include(item => item.PlayerStats)
            .FirstOrDefaultAsync(item => item.PlayerId == id);

        return player is null ? NotFound() : View(player);
    }
}
