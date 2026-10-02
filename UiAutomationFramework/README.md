# UiAutomationFramework

A minimal starter for UI automation: **Playwright for .NET + Reqnroll (BDD) + NUnit**.
Copy it at the start of a project. `Pages/`, `StepDefinitions/`, `Features/` and `Models/` are empty on purpose, because they are different for every project.
See the [Keyword reference](#keyword-reference) for the Playwright, Gherkin and Reqnroll keywords you will use day to day.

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

## Keyword reference

The keywords you will reach for in everyday tests. It is a short list on purpose. The full APIs are at [Playwright for .NET](https://playwright.dev/dotnet/docs/api/class-playwright) and [Reqnroll docs](https://docs.reqnroll.net).

Two habits apply to everything below:

- Every Playwright method ends in `Async` and must be awaited.
- Add `using Microsoft.Playwright;` to page classes, and `using static Microsoft.Playwright.Assertions;` to any file that uses `Expect(...)`.

In a page class the browser page is `Page`. In a step class it is `driver.Page`.

### Finding elements (locators)

A locator describes how to find an element. Nothing is looked up until you act on it, so it is safe to keep locators as properties, as in the example page.

| Keyword | Use it for | Example |
|---|---|---|
| `Page.Locator("...")` | Anything. CSS (`#id`, `.class`, `[data-test='x']`) or XPath (starts with `//`) | `Page.Locator("#login-button")` |
| `Page.GetByRole(AriaRole.X, new() { Name = "..." })` | Buttons, links, headings, checkboxes, the way a user sees them | `Page.GetByRole(AriaRole.Button, new() { Name = "Log In" })` |
| `Page.GetByLabel("...")` | Form fields, by their label | `Page.GetByLabel("Password")` |
| `Page.GetByPlaceholder("...")` | Fields, by placeholder text | `Page.GetByPlaceholder("Email")` |
| `Page.GetByText("...")` | Any element, by its text. Substring and case-insensitive; add `new() { Exact = true }` for an exact match | `Page.GetByText("Welcome")` |
| `Page.GetByTestId("...")` | Elements with a test attribute. The default attribute is `data-testid`. If your app uses another (say `data-test`), add `playwright.Selectors.SetTestIdAttribute("data-test");` in `PlaywrightDriver.StartAsync()` right after `Playwright.CreateAsync()` | `Page.GetByTestId("login-button")` |
| `locator.Locator("...")` | Search inside an element (chaining) | `row.Locator("button")` |
| `.First`, `.Last`, `.Nth(i)` | Pick one of several matches (`Nth` starts at 0) | `Items.Nth(2)` |
| `.Filter(new() { HasText = "..." })` | Keep only the matches that contain some text | `Rows.Filter(new() { HasText = "Backpack" })` |
| `.Describe("name")` | Friendly name shown in error messages and traces | `.Describe("Save button")` |

Choosing a locator: prefer `GetByRole`, `GetByLabel` and `GetByTestId`, then CSS, and use XPath as a last resort.

If a locator matches more than one element and you try to click, fill or assert on it, Playwright fails with a "strict mode violation". Narrow it with `.First`, `.Nth(i)` or `.Filter(...)`.

### Doing things (actions)

Actions wait automatically until the element is visible, enabled and stable. You do not need to add waits.

| Keyword | What it does |
|---|---|
| `ClickAsync()` | Clicks the element |
| `FillAsync("text")` | Clears the field, then enters the text. `FillAsync("")` or `ClearAsync()` empties it |
| `PressAsync("Enter")` | Presses a key on the element: `Enter`, `Tab`, `Escape`, `ArrowDown`, `Control+A` |
| `PressSequentiallyAsync("text")` | Types one key at a time, for fields that react to every keystroke (search-as-you-type) |
| `SelectOptionAsync("lohi")` | Chooses a dropdown option by its value or its visible label |
| `CheckAsync()` / `UncheckAsync()` | Ticks or unticks a checkbox or radio button. Does nothing if it is already in that state |
| `HoverAsync()` | Moves the mouse over the element (dropdown menus, tooltips) |
| `SetInputFilesAsync("path")` | Uploads a file into an `<input type="file">` |

### Reading values

| Keyword | Returns | Notes |
|---|---|---|
| `InnerTextAsync()` | The visible text of an element | Closest to Aquality's `.Text`. Waits for the element to exist |
| `TextContentAsync()` | All text, including hidden text | Can be `null` |
| `InputValueAsync()` | Current value of an input, textarea or dropdown | |
| `GetAttributeAsync("href")` | An attribute value, or `null` | |
| `CountAsync()` | How many elements match | Checks once, does not wait |
| `AllInnerTextsAsync()` | The text of every match, as a list | Checks once, does not wait. Handy for checking sort order |
| `IsVisibleAsync()`, `IsCheckedAsync()`, `IsEnabledAsync()` | A bool | Checks once. For checks in tests, use `Expect` instead (next section) |

### Checking results (assertions)

There are two kinds, and you will use both:

1. **`Expect(...)`** from Playwright, for what is on the page. It retries until the timeout (`timeoutCondition`, 30 s by default), so it is the right tool for anything that appears after a click or a page change.
2. **`Assert.That(...)`** from NUnit, for values you have already read into C# variables (lists, numbers, strings). It checks once.

`Expect` on locators and pages:

| Keyword | Passes when |
|---|---|
| `Expect(locator).ToBeVisibleAsync()` | The element is shown |
| `Expect(locator).ToBeHiddenAsync()` | The element is not shown or does not exist |
| `Expect(locator).ToHaveTextAsync("text")` | The element's whole text equals this |
| `Expect(locator).ToContainTextAsync("part")` | The element's text contains this |
| `Expect(locator).ToHaveValueAsync("x")` | An input has this value |
| `Expect(locator).ToHaveCountAsync(3)` | Exactly 3 elements match |
| `Expect(locator).ToBeEnabledAsync()` / `ToBeDisabledAsync()` | The element is enabled / disabled |
| `Expect(locator).ToBeCheckedAsync()` | A checkbox or radio is ticked |
| `Expect(locator).ToHaveAttributeAsync("href", "/x")` | The attribute has this value |
| `Expect(Page).ToHaveURLAsync("https://...")` | The URL equals this. Pass `new Regex("inventory")` (needs `using System.Text.RegularExpressions;`) for a partial match |
| `Expect(Page).ToHaveTitleAsync("...")` | The page title equals this |
| `.Not` | Negates any of the above: `Expect(locator).Not.ToBeVisibleAsync()` |
| `new() { Timeout = 5000 }` | Per-assertion timeout in ms: `ToBeVisibleAsync(new() { Timeout = 5000 })` |

NUnit constraints for values you already have:

| Keyword | Checks |
|---|---|
| `Is.EqualTo(x)` | Equal |
| `Is.True` / `Is.False` | A bool |
| `Does.Contain("x")` | A string or list contains this |
| `Is.GreaterThan(n)` / `Is.LessThan(n)` | Number comparison |
| `Is.Empty` / `Is.Not.Empty` | A string or list is empty or not |
| `Is.EquivalentTo(list)` | Same items, any order |
| `Is.Ordered` / `Is.Ordered.Descending` | A list is sorted |

Example, checking that prices are sorted low to high (needs `using System.Globalization;`):

```csharp
var texts = await ProductPrices.AllInnerTextsAsync();
var prices = texts.Select(t => decimal.Parse(t.TrimStart('$'), CultureInfo.InvariantCulture)).ToList();
Assert.That(prices, Is.Ordered);
```

Avoid `Assert.That(await locator.IsVisibleAsync(), Is.True)`. It checks once and fails if the page is still loading. Use `Expect(locator).ToBeVisibleAsync()`.

### Navigation and waiting

| Keyword | What it does |
|---|---|
| `Page.GotoAsync(url)` | Opens a URL and waits for it to load |
| `Page.ReloadAsync()` | Refreshes the page |
| `Page.GoBackAsync()` | Browser back button |
| `Page.Url` | The current URL (read once) |
| `Page.WaitForURLAsync("**/inventory.html")` | Waits until the URL matches (`**` is a wildcard) |
| `locator.WaitForAsync()` | Waits until the element is visible. For other states: `new() { State = WaitForSelectorState.Hidden }` |

Do not use `Task.Delay` or `Thread.Sleep`. Actions and `Expect` already wait. If a test needs to wait for something, wait for that specific thing (an element, the URL, or an `Expect`).

### Special situations

**Alert, confirm and prompt dialogs.** Playwright dismisses them automatically. To accept one, register the handler before the click that opens it:

```csharp
Page.Dialog += async (_, dialog) => await dialog.AcceptAsync();
```

**A link that opens a new tab.** The new tab is its own page, so give it to a page object:

```csharp
var newTab = await Page.Context.RunAndWaitForPageAsync(async () =>
{
    await TermsLink.ClickAsync();
});
await Expect(newTab).ToHaveURLAsync(new Regex("terms"));
// var termsPage = new TermsPage(newTab);
```

**Content inside an iframe:**

```csharp
var cardNumber = Page.FrameLocator("#payment-frame").Locator("#card-number");
```

**A file download:**

```csharp
var download = await Page.RunAndWaitForDownloadAsync(async () =>
{
    await ExportButton.ClickAsync();
});
await download.SaveAsAsync(Path.Combine(AppContext.BaseDirectory, "artifacts", download.SuggestedFilename));
```

### Coming from Selenium / Aquality

| Selenium / Aquality | Playwright |
|---|---|
| `By.Id("x")` | `Page.Locator("#x")` |
| `By.CssSelector(...)`, `By.XPath(...)` | `Page.Locator("...")` with the same string |
| `.Click()` | `.ClickAsync()` |
| `.ClearAndType(s)`, `.SendKeys(s)` | `.FillAsync(s)` |
| `.Text` | `.InnerTextAsync()` |
| `.State.IsDisplayed` | `Expect(locator).ToBeVisibleAsync()` |
| `FindElements(...)` with `[i]` and `.Count` | `locator.Nth(i)` and `await locator.CountAsync()` |
| `SelectByValue(...)`, `SelectedValue` | `SelectOptionAsync(...)`, `InputValueAsync()` |
| `Browser.GoTo(...)`, `Refresh()`, `Driver.Url` | `Page.GotoAsync(...)`, `ReloadAsync()`, `Page.Url` |
| `WebDriverWait`, explicit waits | Not needed. Actions and `Expect` wait |
| `SwitchTo().Frame(...)` | `Page.FrameLocator(...)` |
| `SwitchTo().Alert()` | `Page.Dialog += ...` handler |
| Window handles | `RunAndWaitForPageAsync` |

### Gherkin keywords (`.feature` files)

| Keyword | Meaning |
|---|---|
| `Feature:` | The first line of a file. Names the area being tested |
| `Scenario:` | One test |
| `Given` / `When` / `Then` | Setup / action / expected result |
| `And` / `But` | Continue the previous Given, When or Then |
| `Background:` | Steps that run before every scenario in the file |
| `Scenario Outline:` + `Examples:` | One scenario run once per row of a table. Use `<column>` in the steps |
| `@Tag` | Label above a Feature or Scenario. Used for filtering and for tag-scoped hooks |
| `@ignore` | Reqnroll skips the scenario |
| `# comment` | A comment line |
| Pipe table under a step | Passes a table of data to that step |

```gherkin
@Smoke
Feature: Cart

Background:
	Given I am logged in

@Regression
Scenario Outline: Add products
	When I add <count> products to the cart
	Then the cart shows "<count>" items

	Examples:
		| count |
		| 1     |
		| 3     |

Scenario: Add specific products
	When I add these products to the cart
		| Product  | Quantity |
		| Backpack | 1        |
```

### Step definition keywords (`.cs` files)

| Keyword | Meaning |
|---|---|
| `[Binding]` | Marks a class as containing steps or hooks. Required |
| `[Given("...")]`, `[When("...")]`, `[Then("...")]` | Binds a method to a step. The text must match the step in the feature file. `And` and `But` use the keyword of the step before them |
| `[StepDefinition("...")]` | Matches the step under any keyword |
| `{int}`, `{float}`, `{word}` | Placeholders in the step text. The value is passed to the method parameter |
| `{string}` | Matches quoted text (`"abc"`) and passes it without the quotes |
| `DataTable` parameter | Receives the pipe table written under the step |

```csharp
[When("I add {int} products to the cart")]
public async Task AddProducts(int count) { /* ... */ }

[Then("the cart shows {string} items")]
public async Task CartShows(string count) { /* ... */ }

[When("I add these products to the cart")]
public async Task AddThese(DataTable table)
{
    foreach (var row in table.Rows)
    {
        var product = row["Product"];
        var quantity = int.Parse(row["Quantity"]);
        // ...
    }
}
```

In a Scenario Outline the `<count>` placeholder is replaced by the example value before matching, so `{int}` works with it.

Avoid `(`, `)`, `{`, `}` and `/` in step text. They have a special meaning in step expressions.

### Hooks

Hooks go in any class marked `[Binding]` (the starter has them in `Hooks/Hooks.cs`).

| Keyword | Runs |
|---|---|
| `[BeforeScenario]` / `[AfterScenario]` | Before / after every scenario. Already used for starting and stopping the browser |
| `[BeforeScenario("Smoke")]` | Only for scenarios tagged `@Smoke` (write the tag without the `@`) |
| `Order = n` | Sequence when several hooks run at the same time. Lower runs first. Set it explicitly, because equal orders run in an undefined sequence |
| `[BeforeStep]` / `[AfterStep]` | Around every step (logging, for example) |
| `[BeforeFeature]` / `[AfterFeature]` | Once per feature file. The method must be `static` |
| `[BeforeTestRun]` / `[AfterTestRun]` | Once per test run. The method must be `static` |

Static hooks run outside any scenario, so they cannot use `PlaywrightDriver`. Use them only for one-time work, such as clearing the artifacts folder. Do not start the browser in them.

### Sharing data between steps

Make a small class for the data and ask for it in the constructor of every step class that needs it. Reqnroll creates one instance per scenario and hands the same instance to all classes that ask, which is the same mechanism that gives them `PlaywrightDriver`.

```csharp
// Framework/Models/OrderData.cs
public class OrderData
{
    public string OrderNumber { get; set; } = "";
}

// Any step class
public class CheckoutSteps
{
    private readonly OrderData orderData;

    public CheckoutSteps(PlaywrightDriver driver, OrderData orderData)
    {
        this.orderData = orderData;
    }
}
```

If you only need to pass one value around quickly, `ScenarioContext` works as a dictionary: `scenarioContext["orderNumber"] = value;` and `var value = (string)scenarioContext["orderNumber"];`. Ask for `ScenarioContext` in the constructor, as `Hooks` does. The typed class is safer.

### Running tests

```
dotnet test                                                 # everything
dotnet test --filter "Category=Smoke"                       # scenarios tagged @Smoke
dotnet test --filter "Category=Smoke&Category=Regression"   # tagged with both
dotnet test --filter "Category=Smoke|Category=Regression"   # tagged with either
dotnet test --filter "FullyQualifiedName~Cart"              # name contains "Cart" (feature class such as CartFeature, or scenario)
dotnet test --logger "console;verbosity=detailed"           # show output of each test
```

Reqnroll turns tags into NUnit categories. `TestCategory=` works in place of `Category=` (the Reqnroll docs use that spelling). Keep the quotes around filters that contain `&` or `|`.

To run feature files in parallel, add a `.cs` file anywhere in the project with:

```csharp
[assembly: Parallelizable(ParallelScope.Fixtures)]
[assembly: LevelOfParallelism(4)]
```

The framework is built for this (one browser per scenario, nothing static), but your own test data must not clash between features. Parallel runs have not been tried on this starter.

### Debugging

- Set `"headless": false` and `"slowMoMs": 500` in `Settings.json` to watch a run in slow motion.
- Put `await Page.PauseAsync();` (or `driver.Page.PauseAsync()` in a step class) where you want to stop. It opens the Playwright Inspector in a headed browser. Remove it afterwards.
- For a failed scenario, open the saved trace (see "When a test fails" above).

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
