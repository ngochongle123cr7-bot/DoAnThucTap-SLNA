using System.Net.Http.Headers;
using System.Security;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace DoAnSLNA.Services;

public sealed class AzureSpeechService : IAzureSpeechService
{
    private const string CacheKey = "slna-goal-commentary-vi-vn-namminh";
    private const string Commentary = "Hoàng Bò Ghi bàn vô lưới đội nớ rồi bay ơi!, đội bạn truột chạc rồi";
    private static readonly SemaphoreSlim SynthesisLock = new(1, 1);
    private readonly HttpClient _httpClient;
    private readonly AzureSpeechOptions _options;
    private readonly IMemoryCache _cache;
    private readonly ILogger<AzureSpeechService> _logger;
    private readonly IWebHostEnvironment _environment;

    public AzureSpeechService(
        HttpClient httpClient,
        IOptions<AzureSpeechOptions> options,
        IMemoryCache cache,
        ILogger<AzureSpeechService> logger,
        IWebHostEnvironment environment)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _cache = cache;
        _logger = logger;
        _environment = environment;
    }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(_options.Key) &&
        !string.IsNullOrWhiteSpace(_options.Region) &&
        _options.Region.All(character => char.IsAsciiLetterOrDigit(character) || character == '-');

    public async Task<byte[]> GetGoalCommentaryAudioAsync(CancellationToken cancellationToken)
    {
        if (_cache.TryGetValue(CacheKey, out byte[]? cachedAudio) && cachedAudio is not null)
        {
            return cachedAudio;
        }

        await SynthesisLock.WaitAsync(cancellationToken);
        try
        {
            if (_cache.TryGetValue(CacheKey, out cachedAudio) && cachedAudio is not null)
            {
                return cachedAudio;
            }

            byte[] audio;
            if (IsConfigured)
            {
                try
                {
                    audio = await SynthesizeAsync(cancellationToken);
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Azure Speech failed, falling back to local commentary audio.");
                    audio = await GetFallbackAudioAsync(cancellationToken);
                }
            }
            else
            {
                audio = await GetFallbackAudioAsync(cancellationToken);
            }

            _cache.Set(CacheKey, audio, new MemoryCacheEntryOptions
            {
                Priority = CacheItemPriority.NeverRemove
            });
            return audio;
        }
        finally
        {
            SynthesisLock.Release();
        }
    }

    private async Task<byte[]> GetFallbackAudioAsync(CancellationToken cancellationToken)
    {
        var localFilePath = Path.Combine(_environment.WebRootPath, "audio", "slna-goal-commentary.mp3");
        if (File.Exists(localFilePath))
        {
            return await File.ReadAllBytesAsync(localFilePath, cancellationToken);
        }

        try
        {
            var encoded = Uri.EscapeDataString(Commentary);
            var url = $"https://translate.google.com/translate_tts?ie=UTF-8&tl=vi&client=tw-ob&q={encoded}";
            using var req = new HttpRequestMessage(HttpMethod.Get, url);
            req.Headers.UserAgent.ParseAdd("Mozilla/5.0");
            using var res = await _httpClient.SendAsync(req, cancellationToken);
            if (res.IsSuccessStatusCode)
            {
                var bytes = await res.Content.ReadAsByteArrayAsync(cancellationToken);
                if (bytes.Length > 0)
                {
                    var dir = Path.GetDirectoryName(localFilePath);
                    if (!string.IsNullOrEmpty(dir))
                    {
                        Directory.CreateDirectory(dir);
                    }
                    await File.WriteAllBytesAsync(localFilePath, bytes, cancellationToken);
                    return bytes;
                }
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not fetch online TTS fallback.");
        }

        throw new AzureSpeechProviderException("Không tìm thấy dữ liệu âm thanh lời bình tiếng Việt.");
    }

    private async Task<byte[]> SynthesizeAsync(CancellationToken cancellationToken)
    {
        var escapedCommentary = SecurityElement.Escape(Commentary)
            ?? throw new InvalidOperationException("The goal commentary could not be encoded as SSML.");
        var ssml = $"""
            <speak version="1.0" xml:lang="vi-VN">
              <voice name="vi-VN-NamMinhNeural">
                <prosody rate="1.05" pitch="+2%">{escapedCommentary}</prosody>
              </voice>
            </speak>
            """;
        var endpoint = new Uri($"https://{_options.Region}.tts.speech.microsoft.com/cognitiveservices/v1");
        using var request = new HttpRequestMessage(HttpMethod.Post, endpoint);
        request.Headers.TryAddWithoutValidation("Ocp-Apim-Subscription-Key", _options.Key);
        request.Headers.TryAddWithoutValidation("X-Microsoft-OutputFormat", "audio-24khz-48kbitrate-mono-mp3");
        request.Headers.UserAgent.Add(new ProductInfoHeaderValue("DoAnSLNA", "1.0"));
        request.Content = new StringContent(ssml, Encoding.UTF8, "application/ssml+xml");

        try
        {
            using var response = await _httpClient.SendAsync(
                request,
                HttpCompletionOption.ResponseHeadersRead,
                cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                _logger.LogWarning(
                    "Azure Speech returned HTTP {StatusCode} while synthesizing the SLNA goal commentary.",
                    (int)response.StatusCode);
                throw new AzureSpeechProviderException("Azure Speech could not synthesize the Vietnamese commentary.");
            }

            var audio = await response.Content.ReadAsByteArrayAsync(cancellationToken);
            if (audio.Length == 0)
            {
                _logger.LogWarning("Azure Speech returned an empty audio response for the SLNA goal commentary.");
                throw new AzureSpeechProviderException("Azure Speech returned an empty audio response.");
            }

            return audio;
        }
        catch (HttpRequestException exception)
        {
            _logger.LogWarning(exception, "The Azure Speech request failed for the SLNA goal commentary.");
            throw new AzureSpeechProviderException("Could not connect to Azure Speech.");
        }
        catch (TaskCanceledException exception) when (!cancellationToken.IsCancellationRequested)
        {
            _logger.LogWarning(exception, "The Azure Speech request timed out for the SLNA goal commentary.");
            throw new AzureSpeechProviderException("Azure Speech timed out while generating the commentary.");
        }
    }
}
