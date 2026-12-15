using System.Text.RegularExpressions;
using Microsoft.Playwright;

namespace HotelReservation.Tests;

// Checkpoint 1 tests: F-01 Room and Room Type Management (SRS 4.3).
[TestFixture]
public class RoomTests
{
    static readonly Settings S = Settings.Load();
    IPlaywright _pw = null!;
    IBrowser _browser = null!;
    IBrowserContext _ctx = null!;
    IPage _page = null!;
    readonly List<string> _notes = new();
    bool _passed;
    static readonly Random Rnd = new();

    [OneTimeSetUp]
    public async Task StartBrowser()
    {
        _pw = await Playwright.CreateAsync();
        var opt = new BrowserTypeLaunchOptions { Headless = S.Headless, SlowMo = S.SlowMo };
        if (!string.IsNullOrWhiteSpace(S.BrowserChannel)) opt.Channel = S.BrowserChannel;
        _browser = await _pw.Chromium.LaunchAsync(opt);
        Recorder.BrowserInfo = (string.IsNullOrWhiteSpace(S.BrowserChannel) ? "Chromium" : S.BrowserChannel) + " " + _browser.Version;
    }

    [OneTimeTearDown]
    public async Task StopBrowser()
    {
        await _browser.CloseAsync();
        _pw.Dispose();
    }

    [SetUp]
    public async Task NewPage()
    {
        _ctx = await _browser.NewContextAsync(new BrowserNewContextOptions { ViewportSize = new ViewportSize { Width = 1280, Height = 800 } });
        _page = await _ctx.NewPageAsync();
        _page.Dialog += async (_, d) => await d.AcceptAsync();   // accepts "Are you sure?" pop-ups
        _notes.Clear();
        _passed = true;
    }

    [TearDown]
    public async Task SaveResult()
    {
        var id = TestContext.CurrentContext.Test.Name.Substring(0, 5).Replace('_', '-');
        var result = TestContext.CurrentContext.Result;
        if (result.Outcome.Status == NUnit.Framework.Interfaces.TestStatus.Failed && _passed)
        {
            _passed = false;
            var first = (result.Message ?? "").Split('\n')[0];
            Note("The test stopped with an error: " + first);
        }
        var shot = Path.Combine(Recorder.ResultsDir, id + ".png");
        try { await _page.ScreenshotAsync(new PageScreenshotOptions { Path = shot, FullPage = true }); } catch { }
        Recorder.All.Add(new Rec { Id = id, Passed = _passed, Actual = string.Join(" ", _notes), Shot = shot });
        await _ctx.CloseAsync();
    }

    // ------------------------------------------------------------ helpers
    void Note(string text) => _notes.Add(text);

    // Writes a sentence in the report and marks the test as failed when 'ok' is false.
    void Check(bool ok, string okText, string failText)
    {
        if (ok) Note(okText); else { Note(failText); _passed = false; }
    }

    static string Unique(string prefix) => prefix + Rnd.Next(10000, 99999);

    async Task Login(string user, string pass)
    {
        await _page.GotoAsync(S.BaseUrl + "/Account/Login");
        await _page.Locator("input[name='Username']").FillAsync(user);
        await _page.Locator("input[name='Password']").FillAsync(pass);
        await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { Name = "Login" }).ClickAsync();
        await _page.WaitForURLAsync(u => !u.Contains("/Account/Login"));
    }

    async Task Submit()
    {
        await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { NameRegex = new Regex("^(Save|Create|Add|Submit)", RegexOptions.IgnoreCase) })
                   .First.ClickAsync();
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
    }

    async Task AddRoomType(string name, string rate, string capacity)
    {
        await _page.GotoAsync(S.BaseUrl + "/RoomTypes/Create");
        await _page.Locator("[name='Name']").FillAsync(name);
        await _page.Locator("[name='Description']").FillAsync("Created by the automated test");
        await _page.Locator("[name='RatePerNight']").FillAsync(rate);
        await _page.Locator("[name='Capacity']").FillAsync(capacity);
        await Submit();
    }

    async Task AddRoom(string number, string typeName, string floor, string status)
    {
        await _page.GotoAsync(S.BaseUrl + "/Rooms/Create");
        await _page.Locator("[name='RoomNumber']").FillAsync(number);
        await Choose("select[name='RoomTypeId']", typeName);
        await _page.Locator("[name='Floor']").FillAsync(floor);
        await Choose("select[name='Status']", status);
        await Submit();
    }

    // Chooses the dropdown option whose text contains 'text' (works even if the option shows extra words).
    async Task Choose(string selector, string text)
    {
        var options = await _page.Locator(selector + " option").AllInnerTextsAsync();
        var match = options.Select(o => o.Trim()).FirstOrDefault(o => o.Contains(text, StringComparison.OrdinalIgnoreCase)) ?? text;
        await _page.Locator(selector).SelectOptionAsync(new SelectOptionValue { Label = match });
    }

    ILocator Row(string text) => _page.Locator("tr").Filter(new LocatorFilterOptions { HasText = text });

    async Task<string> Messages()
    {
        var texts = await _page.Locator(".alert:visible, .text-danger:visible, .field-validation-error:visible, .validation-summary-errors:visible").AllInnerTextsAsync();
        return string.Join(" | ", texts.Select(t => t.Trim()).Where(t => t.Length > 0));
    }

    async Task<bool> BodyHas(string pattern)
    {
        var body = await _page.Locator("body").InnerTextAsync();
        return Regex.IsMatch(body, pattern, RegexOptions.IgnoreCase);
    }

    // ------------------------------------------------------------ tests
    [Test]
    public async Task TC_01_Manager_adds_a_room_type()
    {
        var name = Unique("QA Type ");
        await Login(S.ManagerUser, S.ManagerPassword);
        await AddRoomType(name, "2000", "3");
        var msg = await Messages();

        await _page.GotoAsync(S.BaseUrl + "/RoomTypes");
        var row = Row(name);
        var count = await row.CountAsync();
        var text = count > 0 ? (await row.First.InnerTextAsync()).Replace("\n", " ").Replace("\t", " ") : "";
        bool rateOk = Regex.IsMatch(text, @"2,?000(\.00)?");
        bool capOk = Regex.IsMatch(text, @"\b3\b");

        Note($"Room type '{name}' (rate 2,000.00, capacity 3) was submitted. Message shown: '{msg}'.");
        Check(count == 1, "The new room type appears once in the Room Types list.", $"The new room type was found {count} time(s) in the list.");
        Check(rateOk && capOk, $"List row shows: '{text}' (rate and capacity match).", $"List row shows: '{text}' (rate or capacity does not match).");
        Assert.That(_passed, Is.True, string.Join(" ", _notes));
    }

    [Test]
    public async Task TC_02_Manager_deletes_a_room_type_in_use()
    {
        var typeName = Unique("QA Used ");
        var roomNo = "U" + Rnd.Next(1000, 9999);
        await Login(S.ManagerUser, S.ManagerPassword);
        await AddRoomType(typeName, "1800", "2");
        await AddRoom(roomNo, typeName, "1", "Available");

        await _page.GotoAsync(S.BaseUrl + "/RoomTypes");
        var before = await Row(typeName).CountAsync();
        Note($"Setup: room type '{typeName}' with room '{roomNo}' created (found {before} row in list).");

        await Row(typeName).First.Locator("a:has-text('Delete'), button:has-text('Delete')").First.ClickAsync();
        await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        // Some pages ask for a second confirmation click.
        var confirm = _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { NameRegex = new Regex("^(Delete|Confirm|Yes)", RegexOptions.IgnoreCase) });
        if (_page.Url.Contains("/Delete") && await confirm.CountAsync() > 0)
        {
            await confirm.First.ClickAsync();
            await _page.WaitForLoadStateAsync(LoadState.NetworkIdle);
        }
        var msg = await Messages();
        var inUseMsg = await BodyHas(@"in use|is used|still used|cannot be deleted|cannot delete|assigned|has rooms");

        await _page.GotoAsync(S.BaseUrl + "/RoomTypes");
        var after = await Row(typeName).CountAsync();
        Note($"Delete was attempted. Message shown: '{msg}'. In-use message found on page: {(inUseMsg ? "yes" : "no")}.");
        Check(after == 1, $"The room type '{typeName}' is still in the list after the delete attempt.", $"The room type was found {after} time(s) after the delete attempt (expected 1).");
        Assert.That(_passed, Is.True, string.Join(" ", _notes));
    }

    [Test]
    public async Task TC_03_Manager_adds_a_room()
    {
        var roomNo = "T" + Rnd.Next(10000, 99999);
        await Login(S.ManagerUser, S.ManagerPassword);
        await AddRoom(roomNo, "Standard", "1", "Available");
        var msg = await Messages();

        await _page.GotoAsync(S.BaseUrl + "/Rooms");
        var row = Row(roomNo);
        var count = await row.CountAsync();
        var text = count > 0 ? (await row.First.InnerTextAsync()).Replace("\n", " ").Replace("\t", " ") : "";
        Note($"Room '{roomNo}' (Standard, floor 1, Available) was submitted. Message shown: '{msg}'.");
        Check(count == 1, "The new room appears once in the Rooms list.", $"The new room was found {count} time(s) in the list.");
        Check(text.Contains("Standard") && text.Contains("Available"), $"List row shows: '{text}'.", $"List row shows: '{text}' (type or status does not match).");
        Assert.That(_passed, Is.True, string.Join(" ", _notes));
    }

    [Test]
    public async Task TC_04_Manager_adds_a_duplicate_room_number()
    {
        var roomNo = "D" + Rnd.Next(1000, 9999);
        await Login(S.ManagerUser, S.ManagerPassword);
        await AddRoom(roomNo, "Standard", "1", "Available");
        Note($"Setup: room '{roomNo}' was created.");

        await AddRoom(roomNo, "Standard", "1", "Available");   // second time with the same number
        var msg = await Messages();
        var dupMsg = await BodyHas(@"already|exist|duplicate|unique|taken");

        await _page.GotoAsync(S.BaseUrl + "/Rooms");
        var count = await Row(roomNo).CountAsync();
        Note($"The same room number was submitted again. Message shown: '{msg}'. Duplicate message found on page: {(dupMsg ? "yes" : "no")}.");
        Check(count == 1, $"Only one room with number '{roomNo}' is listed.", $"{count} rooms with number '{roomNo}' are listed (expected 1).");
        Assert.That(_passed, Is.True, string.Join(" ", _notes));
    }

    [Test]
    public async Task TC_05_Receptionist_views_rooms_only()
    {
        await Login(S.ReceptionUser, S.ReceptionPassword);
        await _page.GotoAsync(S.BaseUrl + "/Rooms");
        var rows = await _page.Locator("table tbody tr").CountAsync();
        var pattern = new Regex("^(Add|Create|Edit|Delete)", RegexOptions.IgnoreCase);
        var links = await _page.GetByRole(AriaRole.Link, new PageGetByRoleOptions { NameRegex = pattern }).CountAsync();
        var buttons = await _page.GetByRole(AriaRole.Button, new PageGetByRoleOptions { NameRegex = pattern }).CountAsync();
        Check(rows > 0, $"The Receptionist sees the Rooms list ({rows} rows).", "The Rooms list is empty or not displayed to the Receptionist.");
        Check(links + buttons == 0, "No Add, Edit or Delete links or buttons are shown.", $"{links + buttons} Add/Edit/Delete link(s) or button(s) are shown to the Receptionist.");

        await _page.GotoAsync(S.BaseUrl + "/Rooms/Create");
        var denied = _page.Url.Contains("AccessDenied") || await BodyHas("access denied|not allowed|forbidden");
        Check(denied, $"Opening /Rooms/Create was denied (page: {_page.Url}).", $"Opening /Rooms/Create was not denied (page: {_page.Url}).");
        Assert.That(_passed, Is.True, string.Join(" ", _notes));
    }
}
