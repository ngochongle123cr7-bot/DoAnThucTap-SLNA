namespace DoAnSLNA.Services;

public interface IAzureSpeechService
{
    bool IsConfigured { get; }
    Task<byte[]> GetGoalCommentaryAudioAsync(CancellationToken cancellationToken);
}

public sealed class AzureSpeechProviderException(string message) : Exception(message);
