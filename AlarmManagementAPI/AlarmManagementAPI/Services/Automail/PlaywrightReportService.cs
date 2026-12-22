namespace AlarmManagementAPI.Services.Automail;

using AlarmManagementAPI.Models;
using Microsoft.Extensions.Options;
using Microsoft.Playwright;
using System.Net.Http.Json;
using System.Text.Json;

public class PlaywrightReportService : IPlaywrightReportService
{
    private const string LoginApiPath = "/api/Users/Login";

    private readonly ILogger<PlaywrightReportService> _logger;
    private readonly PlaywrightOptions _options;

    public PlaywrightReportService(
        ILogger<PlaywrightReportService> logger,
        IOptions<PlaywrightOptions> options)
    {
        _logger = logger;
        _options = options.Value;
    }

    public async Task<string> GeneratePdfAsync(
        string reportUrl,
        string outputFile,
        string username,
        string password,
        string? loginUrl = null,
        CancellationToken ct = default)
    {
        _logger.LogInformation(
            "Starting Playwright PDF generation. Report URL: {ReportUrl}",
            reportUrl);

        // Config/env values often carry stray whitespace or newlines
        username = (username ?? string.Empty).Trim();
        password = (password ?? string.Empty).Trim();

        if (username.Length == 0 || password.Length == 0)
        {
            throw new InvalidOperationException(
                "Username or password is empty. Check your configuration.");
        }

        _logger.LogInformation(
            "Credentials received. Username: '{User}', Password length: {Len}",
            username,
            password.Length);

        loginUrl ??= new Uri(reportUrl).GetLeftPart(UriPartial.Authority) + "/login";

        var outputDirectory = Path.GetDirectoryName(outputFile);

        if (!string.IsNullOrWhiteSpace(outputDirectory))
        {
            Directory.CreateDirectory(outputDirectory);
        }

        using var playwright = await Playwright.CreateAsync();

        ct.ThrowIfCancellationRequested();

        await using var browser = await playwright.Chromium.LaunchAsync(
            new BrowserTypeLaunchOptions
            {
                Headless = _options.Browser.Headless
            });

        await using var context = await browser.NewContextAsync(
            new BrowserNewContextOptions
            {
                ViewportSize = new ViewportSize
                {
                    Width = _options.Browser.ViewportWidth,
                    Height = _options.Browser.ViewportHeight
                }
            });

        var page = await context.NewPageAsync();

        try
        {
            AttachDebugHandlers(page);

            // ============================================================
            // 1. FAST PATH: API login + inject session into localStorage
            // ============================================================

            var sessionInjected = await TryInjectSessionAsync(
                page, loginUrl, username, password, ct);

            // ============================================================
            // 2. OPEN REPORT
            // ============================================================

            var onLoginPage = await OpenReportAsync(page, reportUrl, ct);

            // ============================================================
            // 3. FALLBACK: normal UI login if the session was not accepted
            // ============================================================

            if (!sessionInjected || onLoginPage)
            {
                _logger.LogWarning(
                    "Session injection {Result}. Falling back to UI login.",
                    sessionInjected ? "was rejected by the app" : "was not possible");

                // Clear anything we injected so it cannot interfere
                await page.EvaluateAsync("() => { localStorage.clear(); sessionStorage.clear(); }");

                await LoginViaUiAsync(page, loginUrl, username, password, outputDirectory, ct);

                onLoginPage = await OpenReportAsync(page, reportUrl, ct);

                if (onLoginPage)
                {
                    throw new InvalidOperationException(
                        $"Still redirected to the login page after a successful login: {page.Url}");
                }
            }

            // ============================================================
            // 4. REPORT READY
            // ============================================================

            _logger.LogInformation(
                "Using report ready selector: {Selector}",
                _options.Report.ReadySelector);

            try
            {
                await page.WaitForSelectorAsync(
                    _options.Report.ReadySelector,
                    new PageWaitForSelectorOptions
                    {
                        State = WaitForSelectorState.Attached,
                        Timeout = _options.Report.ReadyTimeoutMs
                    });
            }
            catch (System.TimeoutException)
            {
                await LogReadyTimeoutAsync(page, outputDirectory);
                throw;
            }

            _logger.LogInformation("Report is ready.");

            await page.WaitForTimeoutAsync(1000);

            ct.ThrowIfCancellationRequested();

            // ============================================================
            // 5. GENERATE PDF
            // ============================================================

            // Print only the generated report, not the whole app (sidebar, header, filters)
            var contentSelector = string.IsNullOrWhiteSpace(_options.Report.ContentSelector)
                ? _options.Report.ReadySelector
                : _options.Report.ContentSelector;

            await IsolateReportContentAsync(page, contentSelector);

            // Keep the same look as on screen (the app's own print CSS may hide things)
            await page.EmulateMediaAsync(
                new PageEmulateMediaOptions { Media = Microsoft.Playwright.Media.Screen });

            await page.WaitForTimeoutAsync(300);

            _logger.LogInformation("Generating PDF: {OutputFile}", outputFile);

            await page.PdfAsync(
                new PagePdfOptions
                {
                    Path = outputFile,
                    Format = "A4",
                    Landscape = true,
                    PrintBackground = true,
                    PreferCSSPageSize = true,
                    Margin = new Margin
                    {
                        Top = "10mm",
                        Bottom = "10mm",
                        Left = "10mm",
                        Right = "10mm"
                    }
                });

            _logger.LogInformation("PDF generated successfully: {OutputFile}", outputFile);

            return outputFile;
        }
        catch (OperationCanceledException)
        {
            _logger.LogWarning("Playwright PDF generation was cancelled.");
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate PDF using Playwright.");

            try
            {
                if (!string.IsNullOrWhiteSpace(outputDirectory))
                {
                    await page.ScreenshotAsync(
                        new PageScreenshotOptions
                        {
                            Path = Path.Combine(outputDirectory, "playwright-error-debug.png"),
                            FullPage = true
                        });
                }
            }
            catch
            {
                // Ignore screenshot errors.
            }

            throw;
        }
        finally
        {
            try
            {
                await page.CloseAsync();
            }
            catch
            {
                // Ignore page close errors.
            }
        }
    }

    // ================================================================
    // SESSION INJECTION (fast path)
    // ================================================================

    /// <summary>
    /// Logs in through the API and writes the session into localStorage once.
    /// Returns false (never throws) if anything goes wrong, so the caller
    /// can fall back to the UI login.
    /// </summary>
    private async Task<bool> TryInjectSessionAsync(
        IPage page,
        string loginUrl,
        string username,
        string password,
        CancellationToken ct)
    {
        try
        {
            var loginJson = await LoginViaApiAsync(username, password, ct);
            var entries = BuildStorageEntries(loginJson);

            // localStorage is per-origin, so load a page on the app's origin first
            await page.GotoAsync(
                loginUrl,
                new PageGotoOptions
                {
                    WaitUntil = WaitUntilState.Load,
                    Timeout = 60000
                });

            await page.EvaluateAsync(
                "entries => { for (const k in entries) localStorage.setItem(k, entries[k]); }",
                entries);

            _logger.LogInformation(
                "Injected localStorage keys: {Keys}",
                string.Join(", ", entries.Keys));

            return true;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "API session injection failed.");
            return false;
        }
    }

    private async Task<string> LoginViaApiAsync(
        string username,
        string password,
        CancellationToken ct)
    {
        var apiUrl = _options.Login.ApiLoginUrl;

        if (string.IsNullOrWhiteSpace(apiUrl))
        {
            throw new InvalidOperationException("Login:ApiLoginUrl is not configured.");
        }

        _logger.LogInformation("Logging in via API: {ApiUrl}", apiUrl);

        using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };

        using var response = await http.PostAsJsonAsync(
            apiUrl,
            new Dictionary<string, string>
            {
                ["username"] = username,
                ["password"] = password
            },
            ct);

        var body = await response.Content.ReadAsStringAsync(ct);

        if (!response.IsSuccessStatusCode)
        {
            throw new InvalidOperationException(
                $"API login failed with HTTP {(int)response.StatusCode}: {body}");
        }

        // Property NAMES only (never values) to help configure StorageMap
        try
        {
            using var doc = JsonDocument.Parse(body);

            if (doc.RootElement.ValueKind == JsonValueKind.Object)
            {
                _logger.LogInformation(
                    "API login response properties: {Props}",
                    string.Join(", ", doc.RootElement.EnumerateObject().Select(p => p.Name)));
            }
        }
        catch (JsonException)
        {
            _logger.LogWarning("API login response was not valid JSON.");
        }

        return body;
    }

    /// <summary>
    /// StorageMap: localStorage key -> response path ("$" = whole response,
    /// or a dotted path such as "user.token").
    /// </summary>
    private Dictionary<string, string> BuildStorageEntries(string loginJson)
    {
        var map = _options.Login.StorageMap;

        if (map == null || map.Count == 0)
        {
            _logger.LogWarning(
                "Login:StorageMap is empty in config. Using the built-in default map.");

            map = new Dictionary<string, string>
            {
                ["token"] = "user.token",
                ["user"] = "user"
            };
        }

        using var doc = JsonDocument.Parse(loginJson);

        var entries = new Dictionary<string, string>();

        foreach (var (storageKey, path) in map)
        {
            if (path == "$")
            {
                entries[storageKey] = loginJson;
                continue;
            }

            var current = doc.RootElement;

            foreach (var part in path.Split('.', StringSplitOptions.RemoveEmptyEntries))
            {
                if (current.ValueKind != JsonValueKind.Object
                    || !current.TryGetProperty(part, out current))
                {
                    throw new InvalidOperationException(
                        $"StorageMap path '{path}' (for key '{storageKey}') " +
                        "was not found in the login response.");
                }
            }

            entries[storageKey] = current.ValueKind == JsonValueKind.String
                ? current.GetString() ?? string.Empty
                : current.GetRawText();
        }

        return entries;
    }

    // ================================================================
    // UI LOGIN (fallback)
    // ================================================================

    private async Task LoginViaUiAsync(
        IPage page,
        string loginUrl,
        string username,
        string password,
        string? outputDirectory,
        CancellationToken ct)
    {
        _logger.LogInformation("Opening login page: {LoginUrl}", loginUrl);

        await page.GotoAsync(
            loginUrl,
            new PageGotoOptions
            {
                WaitUntil = WaitUntilState.Load,
                Timeout = 60000
            });

        ct.ThrowIfCancellationRequested();

        if (!string.IsNullOrWhiteSpace(outputDirectory))
        {
            await page.ScreenshotAsync(
                new PageScreenshotOptions
                {
                    Path = Path.Combine(outputDirectory, "login-debug.png"),
                    FullPage = true
                });
        }

        var usernameInput = page.Locator(_options.Login.UsernameSelector);

        await usernameInput.WaitForAsync(
            new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Visible,
                Timeout = _options.Login.TimeoutMs
            });

        await usernameInput.ClickAsync();
        await usernameInput.FillAsync(string.Empty);
        // Real key events so SPA frameworks register the value
        await usernameInput.PressSequentiallyAsync(
            username,
            new LocatorPressSequentiallyOptions { Delay = 30 });

        var passwordInput = page.Locator(_options.Login.PasswordSelector);

        await passwordInput.WaitForAsync(
            new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Visible,
                Timeout = _options.Login.TimeoutMs
            });

        await passwordInput.ClickAsync();
        await passwordInput.FillAsync(string.Empty);
        await passwordInput.PressSequentiallyAsync(
            password,
            new LocatorPressSequentiallyOptions { Delay = 30 });

        ct.ThrowIfCancellationRequested();

        var loginButton = page.Locator(_options.Login.SubmitSelector);

        await loginButton.WaitForAsync(
            new LocatorWaitForOptions
            {
                State = WaitForSelectorState.Visible,
                Timeout = _options.Login.TimeoutMs
            });

        var loginResponse = await page.RunAndWaitForResponseAsync(
            async () => await loginButton.ClickAsync(),
            r => r.Url.Contains(LoginApiPath, StringComparison.OrdinalIgnoreCase),
            new PageRunAndWaitForResponseOptions
            {
                Timeout = _options.Login.TimeoutMs
            });

        _logger.LogInformation(
            "UI login submitted. Login API status: {Status}",
            loginResponse.Status);

        if (!loginResponse.Ok)
        {
            string failureBody;

            try
            {
                failureBody = await loginResponse.TextAsync();
            }
            catch
            {
                failureBody = "<unreadable>";
            }

            throw new InvalidOperationException(
                $"UI login failed with HTTP {loginResponse.Status}: {failureBody}");
        }

        // Give the SPA a moment to store the token and navigate
        await page.WaitForTimeoutAsync(2000);

        ct.ThrowIfCancellationRequested();

        if (!string.IsNullOrWhiteSpace(_options.Login.SuccessUrlContains))
        {
            if (!page.Url.Contains(
                    _options.Login.SuccessUrlContains,
                    StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException(
                    $"Login verification failed. Expected URL to contain " +
                    $"'{_options.Login.SuccessUrlContains}', but current URL is '{page.Url}'.");
            }
        }
        else if (page.Url.Contains("/login", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Login failed. Still on login page: {page.Url}");
        }

        _logger.LogInformation("UI login successful. Current URL: {Url}", page.Url);
    }

    // ================================================================
    // REPORT NAVIGATION + DIAGNOSTICS
    // ================================================================

    /// <summary>
    /// Opens the report and returns true if the app ended up on the login page.
    /// </summary>
    private async Task<bool> OpenReportAsync(
        IPage page,
        string reportUrl,
        CancellationToken ct)
    {
        _logger.LogInformation("Opening report page: {ReportUrl}", reportUrl);

        await page.GotoAsync(
            reportUrl,
            new PageGotoOptions
            {
                WaitUntil = WaitUntilState.Load,
                Timeout = 120000
            });

        ct.ThrowIfCancellationRequested();

        // Let the SPA finish its own redirects before judging the URL
        try
        {
            await page.WaitForLoadStateAsync(
                LoadState.NetworkIdle,
                new PageWaitForLoadStateOptions { Timeout = 15000 });
        }
        catch (System.TimeoutException)
        {
            // Pages with polling/websockets never go idle; that's fine.
        }

        await page.WaitForTimeoutAsync(1500);

        _logger.LogInformation("Report page loaded. URL: {Url}", page.Url);

        return page.Url.Contains("/login", StringComparison.OrdinalIgnoreCase)
            && !reportUrl.Contains("/login", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Hides everything on the page except the element matching the selector:
    /// siblings along the path to the body are hidden, and the ancestors' layout
    /// constraints (padding, fixed height, overflow) are neutralized so the
    /// report prints full width and flows across pages.
    /// </summary>
    private async Task IsolateReportContentAsync(IPage page, string selector)
    {
        _logger.LogInformation(
            "Isolating report content using selector: {Selector}",
            selector);

        var found = await page.EvaluateAsync<bool>(
            @"selector => {
                const el = document.querySelector(selector);
                if (!el) return false;

                const important = (n, props) => {
                    for (const [k, v] of Object.entries(props)) {
                        n.style.setProperty(k, v, 'important');
                    }
                };

                let node = el;
                while (node && node !== document.body) {
                    const parent = node.parentElement;
                    if (!parent) break;

                    for (const sib of Array.from(parent.children)) {
                        if (sib === node) continue;
                        const tag = sib.tagName;
                        if (tag === 'SCRIPT' || tag === 'STYLE' ||
                            tag === 'LINK' || tag === 'META') continue;
                        important(sib, { 'display': 'none' });
                    }

                    important(parent, {
                        'position': 'static',
                        'display': 'block',
                        'margin': '0',
                        'padding': '0',
                        'width': '100%',
                        'max-width': 'none',
                        'height': 'auto',
                        'min-height': '0',
                        'max-height': 'none',
                        'overflow': 'visible',
                        'transform': 'none',
                        'border': 'none',
                        'box-shadow': 'none'
                    });

                    node = parent;
                }

                important(el, {
                    'margin': '0',
                    'width': '100%',
                    'max-width': 'none',
                    'box-shadow': 'none'
                });

                return true;
            }",
            selector);

        if (!found)
        {
            throw new InvalidOperationException(
                $"Report content element not found for selector '{selector}'. " +
                "Set Report:ContentSelector to the element that wraps the generated report.");
        }
    }

    private async Task LogReadyTimeoutAsync(IPage page, string? outputDirectory)
    {
        try
        {
            _logger.LogError(
                "Ready selector timed out. URL: {Url}, Title: {Title}",
                page.Url,
                await page.TitleAsync());

            var readyAttrs = await page.EvaluateAsync<string[]>(
                @"() => Array.from(document.querySelectorAll('[data-report-ready]'))
                    .map(e => e.tagName + ' data-report-ready=' + e.getAttribute('data-report-ready'))");

            _logger.LogError(
                "Elements with data-report-ready: {Attrs}",
                string.Join(" | ", readyAttrs));

            var bodyText = await page.EvaluateAsync<string>(
                "() => (document.body?.innerText ?? '').slice(0, 500)");

            _logger.LogError("Body text: {Body}", bodyText);

            if (!string.IsNullOrWhiteSpace(outputDirectory))
            {
                await page.ScreenshotAsync(
                    new PageScreenshotOptions
                    {
                        Path = Path.Combine(outputDirectory, "report-timeout-debug.png"),
                        FullPage = true
                    });
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Could not collect ready-timeout diagnostics.");
        }
    }

    private void AttachDebugHandlers(IPage page)
    {
        page.Console += (_, msg) =>
        {
            _logger.LogInformation(
                "Browser Console [{Type}]: {Text}",
                msg.Type,
                msg.Text);
        };

        page.RequestFailed += (_, request) =>
        {
            _logger.LogError(
                "Browser Request Failed: {Method} {Url}",
                request.Method,
                request.Url);
        };

        page.Response += async (_, response) =>
        {
            if (response.Status < 400)
            {
                return;
            }

            _logger.LogError(
                "Browser HTTP Error {Status}: {Url}",
                response.Status,
                response.Url);

            // Body only on login failures (success bodies may contain tokens)
            if (response.Url.Contains(LoginApiPath, StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    _logger.LogWarning(
                        "Login API failure body: {Body}",
                        await response.TextAsync());
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(ex, "Could not read Login API response body.");
                }
            }
        };
    }
}