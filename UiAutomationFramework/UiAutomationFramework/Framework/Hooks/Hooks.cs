using Reqnroll;

namespace UiAutomationFramework.Framework;

[Binding]
public class Hooks
{
    private static readonly JsonSettingsFile config = new("Config.json");

    private readonly PlaywrightDriver driver;
    private readonly ScenarioContext scenarioContext;

    public Hooks(PlaywrightDriver driver, ScenarioContext scenarioContext)
    {
        this.driver = driver;
        this.scenarioContext = scenarioContext;
    }

    [BeforeScenario]
    public async Task Setup()
    {
        await driver.StartAsync();
        await driver.Page.GotoAsync(config.GetValue<string>("url"));
    }

    [AfterScenario]
    public async Task Teardown()
    {
        var failed = scenarioContext.TestError != null;
        await driver.StopAsync(failed, scenarioContext.ScenarioInfo.Title);
    }
}
