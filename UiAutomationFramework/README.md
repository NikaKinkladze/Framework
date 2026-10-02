# UiAutomationFramework

A minimal starter for UI automation: **Playwright for .NET + Reqnroll (BDD) + NUnit**.
Copy it at the start of a project. `Pages/`, `StepDefinitions/`, `Features/` and `Models/` are empty on purpose, because they are different for every project.

## What's included

```
UiAutomationFramework/
├─ UiAutomationFramework.sln
└─ UiAutomationFramework/
   ├─ UiAutomationFramework.csproj
   ├─ Framework/
   │  ├─ Features/            (empty) .feature files
   │  ├─ Hooks/Hooks.cs       starts the browser + opens the start URL before each scenario, cleans up after
   │  ├─ Models/              (empty) plain data classes
   │  ├─ Pages/               (empty) your page objects
   │  ├─ StepDefinitions/     (empty) your step classes
   │  └─ Utils/
   │     ├─ PlaywrightDriver.cs    browser lifecycle for one scenario (injected, never static)
   │     ├─ BasePage.cs            base class for your page objects
   │     ├─ JsonSettingsFile.cs    reads Resources/*.json, dot notation: GetValue<string>("a.b")
   │     └─ LocatorConstants.cs    shared locator templates
   └─ Resources/
      ├─ Config.json          "url": opened before every scenario
      └─ Settings.json        browser, timeouts, failure artifacts
```

(The `.gitkeep` files only exist so Git keeps the empty folders.)

## First run

1. Install the **.NET 10 SDK**. If you only have .NET 8, change `TargetFramework` to `net8.0` in the csproj. .NET 8 and 9 go out of support on 10 Nov 2026, so prefer 10.
2. Build once so the Playwright install script is generated:
   ```
   dotnet build
   ```
3. Install the browser (needs PowerShell, `pwsh`):
   ```
   pwsh UiAutomationFramework/bin/Debug/net10.0/playwright.ps1 install chromium
   ```
   On a Linux CI machine use `install --with-deps chromium`. If you set `"browserName": "chrome"`, install with `install chrome` instead.
4. Set `url` in `Resources/Config.json` to your application, then run:
   ```
   dotnet test
   ```
   With no features yet it reports that no tests were found. That is expected.

## Smoke test (optional, delete afterwards)

Confirms the setup works end to end. Adjust the title to your application.

`Framework/Features/Smoke.feature`
```gherkin
Feature: Smoke
Scenario: Start page opens
	Then the start page is displayed
```

`Framework/StepDefinitions/SmokeSteps.cs`
```csharp
using Reqnroll;
using static Microsoft.Playwright.Assertions;

namespace UiAutomationFramework.Framework.StepDefinitions;

[Binding]
public class SmokeSteps
{
    private readonly PlaywrightDriver driver;

    public SmokeSteps(PlaywrightDriver driver) => this.driver = driver;

    [Then("the start page is displayed")]
    public async Task StartPageIsDisplayed()
    {
        await Expect(driver.Page).ToHaveTitleAsync("Example Domain");
    }
}
```

## Settings

`Resources/Settings.json`

| Key | Meaning |
|---|---|
| `browserName` | `chromium` (default), `chrome`, `msedge`, `firefox`, `webkit` |
| `headless` | `false` shows the browser window |
| `maximize` | Maximized window (headed Chromium-based browsers only) |
| `slowMoMs` | Delay in ms between actions, handy when watching a run |
| `timeouts.timeoutCondition` | Seconds Playwright waits for elements and assertions (default timeout) |
| `timeouts.timeoutPageLoad` | Seconds for navigations |
| `artifacts.screenshotOnFailure` | Full-page screenshot when a scenario fails |
| `artifacts.traceOnFailure` | A Playwright trace is recorded every run and kept only for failures |

## When a test fails

Artifacts are written next to the test assembly, in `UiAutomationFramework/bin/Debug/net10.0/artifacts/`:

- `screenshots/<scenario>.png`
- `traces/<scenario>.zip`, open it with:
  ```
  pwsh UiAutomationFramework/bin/Debug/net10.0/playwright.ps1 show-trace UiAutomationFramework/bin/Debug/net10.0/artifacts/traces/<scenario>.zip
  ```

## Adding a test

1. **Feature**: `Framework/Features/Something.feature`.
2. **Page**: `Framework/Pages/SomethingPage.cs`, deriving from `BasePage`. Locators are private `ILocator` properties, actions are public methods:
   ```csharp
   using Microsoft.Playwright;

   namespace UiAutomationFramework.Framework.Pages;

   internal class SomethingPage : BasePage
   {
       private ILocator SaveButton => Page.Locator("#save").Describe("Save button");

       // name, then a CSS/XPath locator that is visible only on this page
       public SomethingPage(IPage page) : base(page, "Something", "#save") { }

       public Task ClickSave() => SaveButton.ClickAsync();
   }
   ```
   `await somethingPage.AssertIsOpen()` waits until the identifier locator is visible.
3. **Steps**: `Framework/StepDefinitions/SomethingSteps.cs`. Take `PlaywrightDriver` in the constructor and build the page from `driver.Page`:
   ```csharp
   [Binding]
   public class SomethingSteps
   {
       private readonly SomethingPage somethingPage;

       public SomethingSteps(PlaywrightDriver driver)
       {
           somethingPage = new SomethingPage(driver.Page);
       }

       [When("I save")]
       public async Task WhenISave() => await somethingPage.ClickSave();
   }
   ```
4. **Test data / models**: add a `Resources/TestData.json` and read it with `new JsonSettingsFile("TestData.json")`. Remember it is copied to the output folder automatically (everything in `Resources/*.json`).
5. **Different start URL for some scenarios**: add a second hook in `Hooks.cs`, e.g. `[BeforeScenario("SomeTag", Order = 1)]` that calls `GotoAsync`. Set `Order` explicitly because hooks with the same order run in an undefined sequence.

## Rules of the road

- **`await` every Playwright call.** `CS4014` (missing await) is a build error in the csproj on purpose.
- **Use `Expect(...)` for checks on what is on screen.** It retries until the timeout. `IsVisibleAsync()` and `CountAsync()` check once and do not wait.
- **No static browser.** `PlaywrightDriver` is created per scenario by Reqnroll and injected into hooks and step classes. Keep it that way.
- **Hooks run before the first step**, which is why step classes can create pages in their constructors. If you ever need `Page` inside a hook of a step class, create the page lazily instead.
- **File names are case-sensitive on Linux/macOS.** Use `"Config.json"`, not `"config.json"`.
- Playwright actions already wait for elements. Don't add sleeps or manual polling.

## Renaming the project

1. Rename the folder, the `.csproj` and the `.sln`, and update the project path inside the `.sln`.
2. Find and replace `UiAutomationFramework` with your name in all `.cs` files and in `<RootNamespace>`.

## Package versions

Microsoft.Playwright 1.62.0, Reqnroll.NUnit 3.3.4, NUnit 4.4.0, NUnit3TestAdapter 6.2.0, Microsoft.NET.Test.Sdk 18.0.1.

## Status

The C# was compiled against stand-ins for Playwright, Reqnroll and NUnit, and the JSON settings reader was run against the real files. A full build and a real browser run against the real packages still need to happen on your machine, because the NuGet packages could not be downloaded where this was generated.
