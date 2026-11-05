using DoAnSLNA.Services;
using Microsoft.AspNetCore.Mvc;

namespace DoAnSLNA.Controllers;

[ApiController]
[Route("api/speech")]
public sealed class SpeechController : ControllerBase
{
    private readonly IAzureSpeechService _speechService;

    public SpeechController(IAzureSpeechService speechService)
    {
        _speechService = speechService;
    }

    /// <summary>Returns the preconfigured Vietnamese SLNA goal commentary as MP3 audio.</summary>
    [HttpGet("goal-commentary")]
    [Produces("audio/mpeg")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    public async Task<IActionResult> GetGoalCommentary(CancellationToken cancellationToken)
    {
        try
        {
            var audio = await _speechService.GetGoalCommentaryAudioAsync(cancellationToken);
            return File(audio, "audio/mpeg", "slna-goal-commentary.mp3");
        }
        catch (AzureSpeechProviderException ex)
        {
            return Problem(
                statusCode: StatusCodes.Status502BadGateway,
                title: "Không tạo được lời bình tiếng Việt",
                detail: ex.Message);
        }
    }
}
