using Microsoft.Playwright;
using static Microsoft.Playwright.Assertions;

namespace UiAutomationFramework.Framework;

/// <summary>
/// Base class for page objects. Holds the IPage and a locator that identifies the page.
/// Page classes expose their elements as private ILocator properties and their actions as public methods.
/// </summary>
internal abstract class BasePage
{
    private readonly ILocator identifier;

    protected IPage Page { get; }
    protected string Name { get; }

    /// <param name="page">The scenario's page (from PlaywrightDriver.Page)</param>
    /// <param name="name">Friendly page name, used in error messages and traces</param>
    /// <param name="identifierLocator">CSS or XPath that is visible only when this page is open</param>
    protected BasePage(IPage page, string name, string identifierLocator)
    {
        Page = page;
        Name = name;
        identifier = page.Locator(identifierLocator).Describe($"{name} page identifier");
    }

    /// <summary>Waits (up to the default timeout) until the page identifier is visible, otherwise fails.</summary>
    public Task AssertIsOpen() => Expect(identifier).ToBeVisibleAsync();
}
