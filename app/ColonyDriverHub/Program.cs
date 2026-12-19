namespace ColonyDriverHub;

internal static class Program
{
    [STAThread]
    private static async Task Main()
    {
        // The customer-facing interface is the website. This process stays
        // hidden and exposes a loopback-only API for the approved website.
        await LocalAgent.RunAsync();
    }
}
