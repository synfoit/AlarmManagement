namespace AlarmManagementAPI.Models;

public class PlaywrightOptions
{
    public LoginOptions Login { get; set; } = new();

    public ReportOptions Report { get; set; } = new();

    public BrowserOptions Browser { get; set; } = new();
}

public class LoginOptions
{
    public string UsernameSelector { get; set; } = "#username";

    public string PasswordSelector { get; set; } = "#password";

    public string SubmitSelector { get; set; }
        = "button[type='submit']";

    public string? SuccessUrlContains { get; set; }

    public int TimeoutMs { get; set; } = 30000;


    public string ApiLoginUrl { get; set; } = "http://192.168.1.73:7072/api/Users/Login";
    public Dictionary<string, string> StorageMap { get; set; } = new();
}

public class ReportOptions
{
    public string ReadySelector { get; set; }
        = "[data-report-ready='true']";

    public string ContentSelector { get; set; }
    public int ReadyTimeoutMs { get; set; } = 60000;



}

public class BrowserOptions
{
    public bool Headless { get; set; } = true;

    public int ViewportWidth { get; set; } = 1920;

    public int ViewportHeight { get; set; } = 1080;
}

