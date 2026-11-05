using System.Globalization;
using System.Text;
using DoAnSLNA.Models;

namespace DoAnSLNA.ViewModels;

public sealed record PlayerImageInfo(string Url, string? SourceUrl = null, string? Attribution = null);

public static class PlayerImageCatalog
{
    public static PlayerImageInfo Resolve(Player player, string fallbackUrl)
    {
        var name = Normalize(player.FullName);
        if (name.Contains("michael olaha", StringComparison.Ordinal))
        {
            return new PlayerImageInfo("/images/person_1.jfif");
        }

        if (name.Contains("ho van cuong", StringComparison.Ordinal))
        {
            return new PlayerImageInfo("/images/person_3.jfif");
        }

        if (name.Contains("dinh xuan tien", StringComparison.Ordinal))
        {
            return new PlayerImageInfo("/images/person_4.jpg");
        }

        if (name.Contains("tran dinh hoang", StringComparison.Ordinal))
        {
            return new PlayerImageInfo(
                "/images/players/tran-dinh-hoang.jpg",
                "https://commons.wikimedia.org/wiki/File:Tr%E1%BA%A7n_%C4%90%C3%ACnh_Ho%C3%A0ng_2019.jpg",
                "Yanee134 · CC BY-SA 4.0 · Wikimedia Commons");
        }

        if (name.Contains("le cong vinh", StringComparison.Ordinal))
        {
            return new PlayerImageInfo(
                "/images/players/le-cong-vinh.jpg",
                "https://commons.wikimedia.org/wiki/File:Lecongvinh_TMNvsSLNA.jpg",
                "Lê Công Vinh · Public domain · Wikimedia Commons");
        }

        if (name.Contains("ho khac ngoc", StringComparison.Ordinal))
        {
            return new PlayerImageInfo(
                "/images/players/ho-khac-ngoc.png",
                "https://commons.wikimedia.org/wiki/File:Ho_Khac_Ngoc.png",
                "Báo Nghệ An · CC BY 3.0 · Wikimedia Commons");
        }

        if (name.Contains("le quoc vuong", StringComparison.Ordinal))
        {
            return new PlayerImageInfo(
                "/images/players/le-quoc-vuong.png",
                "https://commons.wikimedia.org/wiki/File:Le_Quoc_Vuong_footballer.png",
                "Báo Nghệ An · CC BY-SA 3.0 · Wikimedia Commons");
        }

        return new PlayerImageInfo(string.IsNullOrWhiteSpace(player.ImageUrl) ? fallbackUrl : player.ImageUrl);
    }

    private static string Normalize(string value)
    {
        var decomposed = value.Normalize(NormalizationForm.FormD)
            .Replace('đ', 'd')
            .Replace('Đ', 'D');

        return string.Concat(decomposed
                .Where(character => CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark))
            .ToLowerInvariant();
    }
}
