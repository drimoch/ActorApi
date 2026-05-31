using ActorApi.Domain.Entities;
using ActorApi.Domain.Scrapers;
using HtmlAgilityPack;
using Microsoft.Extensions.Logging;
using Microsoft.Playwright;

namespace ActorApi.Infrastructure.Scrapers;

/// <summary>
/// Concrete Strategy: scrapes IMDB list <c>ls054840033</c> using a headless
/// Chromium browser (Playwright) to pass the AWS WAF JavaScript challenge,
/// then parses the resulting HTML with HtmlAgilityPack.
///
/// ──────────────────────────────────────────────────────────────────────────────
/// IMDB HTML structure targeted (IPC component layout)
/// ──────────────────────────────────────────────────────────────────────────────
/// <code>
/// &lt;ul class="ipc-metadata-list detailed-list-view"&gt;
///   &lt;li class="ipc-metadata-list-summary-item"&gt;
///     &lt;div data-testid="nlib-title"&gt;
///       &lt;a href="/name/nm0000122/?ref_=ls_t_1"&gt;
///         &lt;h3 class="ipc-title__text"&gt;1. Charles Chaplin&lt;/h3&gt;
///       &lt;/a&gt;
///     &lt;/div&gt;
///     &lt;ul data-testid="nlib-professions"&gt;
///       &lt;li&gt;Writer&lt;/li&gt;&lt;li&gt;Actor&lt;/li&gt;&lt;li&gt;Director&lt;/li&gt;
///     &lt;/ul&gt;
///     &lt;div data-testid="dli-bio"&gt;
///       &lt;div class="ipc-html-content-inner-div"&gt;Long biography…&lt;/div&gt;
///     &lt;/div&gt;
///     &lt;div data-testid="dli-item-description"&gt;
///       &lt;div class="ipc-html-content-inner-div"&gt;Short description…&lt;/div&gt;
///     &lt;/div&gt;
///   &lt;/li&gt;
/// &lt;/ul&gt;
/// </code>
/// ──────────────────────────────────────────────────────────────────────────────
/// NOTE ON TERMS OF SERVICE
/// Automated access to IMDB is subject to their Conditions of Use.
/// This implementation is intended for educational / evaluation purposes only.
/// ──────────────────────────────────────────────────────────────────────────────
/// </summary>
public sealed class ImdbScraperProvider : IActorScraperProvider
{
    // ── Constants ─────────────────────────────────────────────────────────────

    private const string ListUrl    = "https://www.imdb.com/list/ls054840033/";
    private const string ActorSource = "IMDB";

    // ── XPath selectors ───────────────────────────────────────────────────────

    private const string XpathItem =
        "//li[contains(@class,'ipc-metadata-list-summary-item')]";

    // Title node whose InnerText is "{rank}. {name}" (e.g. "1. Charles Chaplin").
    private const string XpathTitle =
        ".//div[@data-testid='nlib-title']//h3[contains(@class,'ipc-title__text')]";

    private const string XpathProfessions =
        ".//ul[@data-testid='nlib-professions']/li";

    // Primary details: the full biography block.
    private const string XpathDetailsPrimary =
        ".//div[@data-testid='dli-bio']//div[contains(@class,'ipc-html-content-inner-div')]";

    // Fallback details: the short description blockquote.
    private const string XpathDetailsFallback =
        ".//div[@data-testid='dli-item-description']//div[contains(@class,'ipc-html-content-inner-div')]";

    // ── Fields ────────────────────────────────────────────────────────────────

    private readonly ILogger<ImdbScraperProvider> _logger;

    // ── Constructor ───────────────────────────────────────────────────────────

    public ImdbScraperProvider(ILogger<ImdbScraperProvider> logger)
    {
        _logger = logger;
    }

    // ── IActorScraperProvider ─────────────────────────────────────────────────

    /// <inheritdoc />
    public string ProviderName => ActorSource;

    /// <inheritdoc />
    public async Task<IEnumerable<Actor>> ScrapeAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("[{Provider}] Starting scrape from {Url}", ProviderName, ListUrl);

        var html = await FetchHtmlAsync(cancellationToken);
        if (html is null)
            return [];

        var actors = ParseActors(html);

        _logger.LogInformation(
            "[{Provider}] Scrape complete — {Count} actor(s) parsed.",
            ProviderName, actors.Count);

        return actors;
    }

    // ── Private: browser fetch ────────────────────────────────────────────────

    /// <summary>
    /// Launches a headless Chromium browser via Playwright, navigates to the
    /// IMDB list page (executing the AWS WAF JavaScript challenge in the process),
    /// waits for the page to fully settle, then returns the final HTML.
    /// Returns <c>null</c> and logs the error on failure.
    /// </summary>
    // cancellationToken is not forwarded to Playwright (its API uses timeouts, not tokens);
    // it is still checked so callers can abort before the browser even launches.
    private async Task<string?> FetchHtmlAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            if (_logger.IsEnabled(LogLevel.Information))
                _logger.LogInformation("[{Provider}] Launching headless browser to bypass WAF challenge…", ProviderName);

            using var playwright = await Playwright.CreateAsync();

            await using var browser = await playwright.Chromium.LaunchAsync(new BrowserTypeLaunchOptions
            {
                Headless = true
            });

            var context = await browser.NewContextAsync(new BrowserNewContextOptions
            {
                UserAgent = "Mozilla/5.0 (Windows NT 10.0; Win64; x64) " +
                            "AppleWebKit/537.36 (KHTML, like Gecko) " +
                            "Chrome/124.0.0.0 Safari/537.36"
            });

            var page = await context.NewPageAsync();

            await page.GotoAsync(ListUrl, new PageGotoOptions
            {
                WaitUntil = WaitUntilState.NetworkIdle,
                Timeout   = 30_000
            });

            var html = await page.ContentAsync();

            if (_logger.IsEnabled(LogLevel.Information))
                _logger.LogInformation("[{Provider}] Page loaded — {Length} chars.", ProviderName, html.Length);

            return html;
        }
        catch (OperationCanceledException)
        {
            if (_logger.IsEnabled(LogLevel.Information))
                _logger.LogInformation("[{Provider}] Scrape cancelled.", ProviderName);
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[{Provider}] Failed to fetch HTML from {Url}.", ProviderName, ListUrl);
            return null;
        }
    }

    // ── Private: HTML parsing ─────────────────────────────────────────────────

    private List<Actor> ParseActors(string html)
    {
        var doc = new HtmlDocument { OptionOutputAsXml = false };
        doc.LoadHtml(html);

        var items = doc.DocumentNode.SelectNodes(XpathItem);

        if (items is null || items.Count == 0)
        {
            _logger.LogWarning(
                "[{Provider}] No list items matched selector '{Selector}'. " +
                "IMDB may have changed their page structure.",
                ProviderName, XpathItem);
            return [];
        }

        _logger.LogDebug("[{Provider}] Found {Count} raw list items.", ProviderName, items.Count);

        var actors = new List<Actor>(items.Count);

        foreach (var item in items)
        {
            if (TryParseItem(item, out var actor) && actor is not null)
                actors.Add(actor);
        }

        return actors;
    }

    private bool TryParseItem(HtmlNode item, out Actor? actor)
    {
        actor = null;

        try
        {
            // Title text is "{rank}. {name}", e.g. "1. Charles Chaplin".
            var titleText = Decode(item.SelectSingleNode(XpathTitle)?.InnerText);
            if (string.IsNullOrWhiteSpace(titleText))
            {
                _logger.LogDebug("[{Provider}] Skipping item: title node missing.", ProviderName);
                return false;
            }

            var dotIndex = titleText.IndexOf(". ", StringComparison.Ordinal);
            if (dotIndex <= 0)
            {
                _logger.LogDebug(
                    "[{Provider}] Skipping item: no rank separator in '{Title}'.",
                    ProviderName, titleText);
                return false;
            }

            if (!int.TryParse(titleText[..dotIndex], out var rank) || rank <= 0)
            {
                _logger.LogDebug(
                    "[{Provider}] Skipping item: bad rank in '{Title}'.",
                    ProviderName, titleText);
                return false;
            }

            var name = titleText[(dotIndex + 2)..].Trim();
            if (string.IsNullOrWhiteSpace(name))
            {
                _logger.LogDebug(
                    "[{Provider}] Skipping rank {Rank}: name empty after split.", ProviderName, rank);
                return false;
            }

            var professionNodes = item.SelectNodes(XpathProfessions);
            var type = professionNodes is { Count: > 0 }
                ? string.Join(", ", professionNodes.Select(n => Decode(n.InnerText)).Where(s => s.Length > 0))
                : string.Empty;

            var detailsNode =
                item.SelectSingleNode(XpathDetailsPrimary) ??
                item.SelectSingleNode(XpathDetailsFallback);

            var details = Decode(detailsNode?.InnerText);

            actor = new Actor
            {
                Name    = name,
                Details = details,
                Type    = type,
                Rank    = rank,
                Source  = ActorSource
            };

            _logger.LogDebug(
                "[{Provider}] Parsed rank {Rank}: {Name}", ProviderName, rank, name);

            return true;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex,
                "[{Provider}] Unexpected error parsing a list item — item skipped.", ProviderName);
            return false;
        }
    }

    // ── Private: helpers ──────────────────────────────────────────────────────

    private static string Decode(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return string.Empty;

        var decoded = HtmlEntity.DeEntitize(raw);
        return System.Text.RegularExpressions.Regex.Replace(decoded.Trim(), @"\s+", " ");
    }
}
