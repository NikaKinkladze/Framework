using Microsoft.Playwright;

namespace UiAutomationFramework.Framework;

/// <summary>
/// Owns the browser for ONE scenario. Reqnroll creates a fresh instance per scenario and injects it
/// into hooks and step classes through their constructors, so there is no static/global browser.
/// Settings come from Resources/Settings.json.
/// </summary>
public class PlaywrightDriver
{
    private static readonly JsonSettingsFile settings = new("Settings.json");

    private IPlaywright? playwright;
    private IBrowser? browser;
    private IBrowserContext? context;
    private IPage? page;
    private bool tracingEnabled;

    public IPage Page => page ?? throw new InvalidOperationException(
        "The browser has not been started. The BeforeScenario hook calls StartAsync() before any step runs.");

    public async Task StartAsync()
    {
        var browserName = settings.GetValue<string>("browserName").ToLowerInvariant(); // chromium | chrome | msedge | firefox | webkit
        var headless = settings.GetValue<bool>("headless");
        var isChromium = browserName is not ("firefox" or "webkit");

        // A maximized window only makes sense for headed Chromium-based browsers
        var maximize = settings.GetValue<bool>("maximize") && !headless && isChromium;

        playwright = await Playwright.CreateAsync();

        var browserType = browserName switch
        {
            "firefox" => playwright.Firefox,
            "webkit" => playwright.Webkit,
            _ => playwright.Chromium
        };

        browser = await browserType.LaunchAsync(new BrowserTypeLaunchOptions
        {
            Headless = headless,
            SlowMo = settings.GetValue<int>("slowMoMs"),
            Channel = (browserName is "chrome" or "msedge") ? browserName : null,
            Args = maximize ? new[] { "--start-maximized" } : null
        });

        // Every context is a fresh, isolated profile (what --incognito gave you in Selenium)
        context = await browser.NewContextAsync(new BrowserNewContextOptions
        {
            ViewportSize = maximize ? ViewportSize.NoViewport : null
        });

        context.SetDefaultTimeout(settings.GetValue<int>("timeouts.timeoutCondition") * 1000);
        context.SetDefaultNavigationTimeout(settings.GetValue<int>("timeouts.timeoutPageLoad") * 1000);

        tracingEnabled = settings.GetValue<bool>("artifacts.traceOnFailure");
        if (tracingEnabled)
        {
            await context.Tracing.StartAsync(new TracingStartOptions { Screenshots = true, Snapshots = true });
        }

        page = await context.NewPageAsync();
    }

    public async Task StopAsync(bool scenarioFailed, string scenarioName)
    {
        var fileName = ToSafeFileName(scenarioName);
        var artifactsDir = Path.Combine(AppContext.BaseDirectory, "artifacts");

        if (scenarioFailed && page is not null && settings.GetValue<bool>("artifacts.screenshotOnFailure"))
        {
            try
            {
                var screenshotDir = Path.Combine(artifactsDir, "screenshots");
                Directory.CreateDirectory(screenshotDir);
                await page.ScreenshotAsync(new PageScreenshotOptions
                {
                    Path = Path.Combine(screenshotDir, $"{fileName}.png"),
                    FullPage = true
                });
            }
            catch (Exception ex)
            {
                // Never let a failed screenshot hide the real test failure
                Console.WriteLine($"Could not take failure screenshot: {ex.Message}");
            }
        }

        if (context is not null)
        {
            if (tracingEnabled)
            {
                if (scenarioFailed)
                {
                    var traceDir = Path.Combine(artifactsDir, "traces");
                    Directory.CreateDirectory(traceDir);
                    await context.Tracing.StopAsync(new TracingStopOptions { Path = Path.Combine(traceDir, $"{fileName}.zip") });
                }
                else
                {
                    await context.Tracing.StopAsync(); // passed: throw the trace away
                }
            }

            await context.CloseAsync();
        }

        if (browser is not null)
        {
            await browser.CloseAsync();
        }

        playwright?.Dispose();

        page = null;
        context = null;
        browser = null;
        playwright = null;
    }

    private static string ToSafeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var cleaned = new string(name.Select(c => invalid.Contains(c) || char.IsWhiteSpace(c) ? '_' : c).ToArray());
        return cleaned.Length > 100 ? cleaned[..100] : cleaned;
    }
}
