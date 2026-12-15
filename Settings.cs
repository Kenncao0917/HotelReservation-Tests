using System.Text.Json;

namespace HotelReservation.Tests;

// Reads testsettings.json from the project folder (edit it any time, no rebuild needed).
public class Settings
{
    public string BaseUrl { get; set; } = "http://localhost:5080";
    public string ManagerUser { get; set; } = "manager";
    public string ManagerPassword { get; set; } = "";
    public string ReceptionUser { get; set; } = "reception";
    public string ReceptionPassword { get; set; } = "";
    public string BrowserChannel { get; set; } = "msedge";   // "msedge", "chrome" or "" for Playwright Chromium
    public bool Headless { get; set; } = false;
    public int SlowMo { get; set; } = 200;
    public string InputDocument { get; set; } = "TESTQUA_Hotel_Reservation_Test_Plan_Checkpoint1.docx";
    public string OutputDocument { get; set; } = "TESTQUA_Hotel_Reservation_Test_Plan_FINAL.docx";

    // The folder that contains the .csproj file (not bin/Debug/...).
    public static string ProjectDir
    {
        get
        {
            var dir = new DirectoryInfo(AppContext.BaseDirectory);
            while (dir != null && dir.GetFiles("*.csproj").Length == 0) dir = dir.Parent;
            return dir?.FullName ?? AppContext.BaseDirectory;
        }
    }

    public static Settings Load()
    {
        var path = Path.Combine(ProjectDir, "testsettings.json");
        if (!File.Exists(path)) return new Settings();
        var s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(path));
        return s ?? new Settings();
    }
}
