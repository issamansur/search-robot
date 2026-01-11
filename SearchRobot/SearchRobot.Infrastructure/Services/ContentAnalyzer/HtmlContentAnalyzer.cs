using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using HtmlAgilityPack;
using Microsoft.Extensions.Logging;
using SearchRobot.Application.Services.ContentAnalyzer;

namespace SearchRobot.Infrastructure.Services.ContentAnalyzer;

/// <summary>
/// Реализация анализатора HTML контента через HtmlAgilityPack.
/// </summary>
public partial class HtmlContentAnalyzer(
    ILogger<HtmlContentAnalyzer> logger) : IContentAnalyzer
{
    public Task<AnalysisResult> AnalyzeAsync(string html, string sourceUrl, CancellationToken cancellationToken = default)
    {
        var stopwatch = Stopwatch.StartNew();

        try
        {
            logger.LogDebug("Analyzing HTML content from: {Url} ({Size} bytes)", sourceUrl, html.Length);

            var doc = new HtmlDocument();
            doc.LoadHtml(html);

            var sourceUri = new Uri(sourceUrl);

            // Извлекаем все данные
            var metadata = ExtractMetadata(doc);
            var links = ExtractLinks(doc, sourceUri);
            var images = ExtractImages(doc, sourceUri);
            var textContent = ExtractTextContent(doc);
            var wordCount = CountWords(textContent);

            // Вычисляем hash контента для дедупликации
            var contentHash = ComputeContentHash(textContent);

            // Разделяем ссылки на внутренние и внешние
            var (internalLinks, externalLinks) = SplitLinks(links, sourceUri);

            logger.LogDebug("Analysis complete: {LinkCount} links, {WordCount} words, Hash: {Hash}, {Duration}ms",
                links.Count, wordCount, contentHash[..8], stopwatch.ElapsedMilliseconds);

            return Task.FromResult(new AnalysisResult
            {
                SourceUrl = sourceUrl,
                Metadata = metadata,
                Links = links,
                TextContent = textContent,
                ContentHash = contentHash,
                WordCount = wordCount,
                ContentSize = Encoding.UTF8.GetByteCount(html),
                ExternalLinks = externalLinks,
                InternalLinks = internalLinks,
                Images = images,
                AnalysisDuration = stopwatch.Elapsed,
                HasError = false
            });
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error analyzing HTML content from: {Url}", sourceUrl);

            return Task.FromResult(new AnalysisResult
            {
                SourceUrl = sourceUrl,
                HasError = true,
                ErrorMessage = ex.Message,
                AnalysisDuration = stopwatch.Elapsed
            });
        }
    }

    /// <summary>
    /// Извлекает метаданные страницы (title, description, keywords и т.д.).
    /// </summary>
    private PageMetadata ExtractMetadata(HtmlDocument doc)
    {
        var titleNode = doc.DocumentNode.SelectSingleNode("//title");
        var title = titleNode?.InnerText.Trim();

        // Meta теги
        var description = GetMetaContent(doc, "description");
        var keywords = GetMetaContent(doc, "keywords");
        var author = GetMetaContent(doc, "author");
        var canonicalUrl = doc.DocumentNode.SelectSingleNode("//link[@rel='canonical']")?.GetAttributeValue("href", null);

        // Open Graph
        var ogTitle = GetMetaProperty(doc, "og:title");
        var ogDescription = GetMetaProperty(doc, "og:description");
        var ogImage = GetMetaProperty(doc, "og:image");

        // Язык
        var language = doc.DocumentNode.SelectSingleNode("//html")?.GetAttributeValue("lang", null)
            ?? GetMetaContent(doc, "language");

        // Дата публикации
        var publishedDateStr = GetMetaProperty(doc, "article:published_time")
            ?? GetMetaContent(doc, "date")
            ?? GetMetaContent(doc, "DC.date.issued");

        DateTime? publishedDate = null;
        if (!string.IsNullOrEmpty(publishedDateStr) && DateTime.TryParse(publishedDateStr, out var parsedDate))
        {
            publishedDate = parsedDate;
        }

        return new PageMetadata
        {
            Title = title,
            Description = description,
            Keywords = keywords,
            Language = language,
            CanonicalUrl = canonicalUrl,
            Author = author,
            PublishedDate = publishedDate,
            OgTitle = ogTitle,
            OgDescription = ogDescription,
            OgImage = ogImage
        };
    }

    /// <summary>
    /// Извлекает все ссылки со страницы и нормализует их.
    /// </summary>
    private List<string> ExtractLinks(HtmlDocument doc, Uri sourceUri)
    {
        var links = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var linkNodes = doc.DocumentNode.SelectNodes("//a[@href]");
        if (linkNodes == null) return links.ToList();

        foreach (var linkNode in linkNodes)
        {
            var href = linkNode.GetAttributeValue("href", string.Empty).Trim();

            // Пропускаем пустые, якоря, mailto, javascript
            if (string.IsNullOrWhiteSpace(href) ||
                href.StartsWith("#") ||
                href.StartsWith("mailto:", StringComparison.OrdinalIgnoreCase) ||
                href.StartsWith("javascript:", StringComparison.OrdinalIgnoreCase) ||
                href.StartsWith("tel:", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            // Нормализуем относительные URL в абсолютные
            if (TryNormalizeUrl(href, sourceUri, out var absoluteUrl))
            {
                links.Add(absoluteUrl);
            }
        }

        return links.ToList();
    }

    /// <summary>
    /// Извлекает URL изображений.
    /// </summary>
    private List<string> ExtractImages(HtmlDocument doc, Uri sourceUri)
    {
        var images = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        var imgNodes = doc.DocumentNode.SelectNodes("//img[@src]");
        if (imgNodes == null) return images.ToList();

        foreach (var imgNode in imgNodes)
        {
            var src = imgNode.GetAttributeValue("src", string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(src)) continue;

            if (TryNormalizeUrl(src, sourceUri, out var absoluteUrl))
            {
                images.Add(absoluteUrl);
            }
        }

        return images.ToList();
    }

    /// <summary>
    /// Извлекает текстовый контент без HTML тегов.
    /// </summary>
    private string ExtractTextContent(HtmlDocument doc)
    {
        // Удаляем script, style, nav, footer - они не содержат полезного текста
        var nodesToRemove = doc.DocumentNode.SelectNodes("//script | //style | //nav | //footer | //header");
        if (nodesToRemove != null)
        {
            foreach (var node in nodesToRemove)
            {
                node.Remove();
            }
        }

        var text = doc.DocumentNode.InnerText;

        // Декодируем HTML entities (&nbsp;, &amp;, etc)
        text = HtmlEntity.DeEntitize(text);

        // Удаляем лишние пробелы и переносы строк
        text = WhitespaceRegex().Replace(text, " ");

        return text.Trim();
    }

    /// <summary>
    /// Подсчитывает количество слов в тексте.
    /// </summary>
    private int CountWords(string text)
    {
        if (string.IsNullOrWhiteSpace(text)) return 0;

        var words = text.Split(new[] { ' ', '\t', '\n', '\r' }, StringSplitOptions.RemoveEmptyEntries);
        return words.Length;
    }

    /// <summary>
    /// Разделяет ссылки на внутренние (тот же домен) и внешние.
    /// </summary>
    private (List<string> Internal, List<string> External) SplitLinks(List<string> links, Uri sourceUri)
    {
        var internalLinks = new List<string>();
        var externalLinks = new List<string>();

        foreach (var link in links)
        {
            if (Uri.TryCreate(link, UriKind.Absolute, out var linkUri))
            {
                if (linkUri.Host.Equals(sourceUri.Host, StringComparison.OrdinalIgnoreCase))
                {
                    internalLinks.Add(link);
                }
                else
                {
                    externalLinks.Add(link);
                }
            }
        }

        return (internalLinks, externalLinks);
    }

    /// <summary>
    /// Нормализует URL (относительный → абсолютный).
    /// </summary>
    private bool TryNormalizeUrl(string url, Uri baseUri, out string absoluteUrl)
    {
        absoluteUrl = string.Empty;

        try
        {
            if (Uri.TryCreate(baseUri, url, out var uri) &&
                (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            {
                absoluteUrl = uri.AbsoluteUri;
                return true;
            }
        }
        catch
        {
            // Ignore invalid URLs
        }

        return false;
    }

    /// <summary>
    /// Получает содержимое meta тега по имени.
    /// </summary>
    private string? GetMetaContent(HtmlDocument doc, string name)
    {
        var node = doc.DocumentNode.SelectSingleNode($"//meta[@name='{name}']");
        return node?.GetAttributeValue("content", null)?.Trim();
    }

    /// <summary>
    /// Получает содержимое meta тега по property (Open Graph).
    /// </summary>
    private string? GetMetaProperty(HtmlDocument doc, string property)
    {
        var node = doc.DocumentNode.SelectSingleNode($"//meta[@property='{property}']");
        return node?.GetAttributeValue("content", null)?.Trim();
    }

    /// <summary>
    /// Вычисляет SHA256 хэш текстового контента для дедупликации.
    /// Нормализует текст перед хешированием (удаляет лишние пробелы).
    /// </summary>
    /// <param name="textContent">Текстовый контент для хеширования.</param>
    /// <returns>SHA256 хэш в виде lowercase hex строки (64 символа).</returns>
    private static string ComputeContentHash(string textContent)
    {
        if (string.IsNullOrWhiteSpace(textContent))
        {
            return string.Empty;
        }

        // Нормализация: удаляем лишние пробелы и trim
        var normalized = WhitespaceRegex().Replace(textContent.Trim(), " ");

        // Вычисляем SHA256 hash
        var bytes = Encoding.UTF8.GetBytes(normalized);
        var hashBytes = SHA256.HashData(bytes);

        // Конвертируем в hex строку (lowercase)
        return Convert.ToHexString(hashBytes).ToLowerInvariant();
    }

    /// <summary>
    /// Regex для удаления лишних пробелов (compiled для производительности).
    /// </summary>
    [GeneratedRegex(@"\s+")]
    private static partial Regex WhitespaceRegex();
}
