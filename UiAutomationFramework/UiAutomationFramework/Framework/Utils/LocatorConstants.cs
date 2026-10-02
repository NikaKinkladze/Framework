namespace UiAutomationFramework.Framework;

/// <summary>
/// Locator templates. Playwright treats any selector that starts with // as XPath,
/// so these can be passed straight to Page.Locator(string.Format(template, text)).
/// </summary>
public static class LocatorConstants
{
    public const string PreciseTextLocator = "//*[text()='{0}']";
}
