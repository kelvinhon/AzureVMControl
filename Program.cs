using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using AzureVMControl.Configuration;
using AzureVMControl.Forms;
using AzureVMControl.Helpers;
using AzureVMControl.Logging;
using AzureVMControl.Services;

namespace AzureVMControl;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);

        var services = new ServiceCollection();
        ConfigureServices(services);

        using var provider = services.BuildServiceProvider();

        var mainForm = provider.GetRequiredService<MainForm>();
        Application.Run(mainForm);
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        // Static app settings (UI preferences, log retention, Google OAuth)
        var config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
            .Build();

        var appSettings = new AppSettings();
        config.Bind(appSettings);
        services.AddSingleton(appSettings);

        // Audit logger — no Azure dependencies, register early
        services.AddSingleton<AuditLogger>(_ => new AuditLogger());

        // General-purpose UI console + file logger (TextBox injected post-construction)
        services.AddSingleton<Logger>(sp =>
            new Logger(
                consoleBox: null,
                retentionDays: sp.GetRequiredService<AppSettings>().UI.LogRetentionDays));

        // Configuration service (loads %APPDATA%\AzureVMControl\config.json)
        services.AddSingleton<ConfigurationService>();

        // Azure services
        services.AddSingleton<AzureAuthenticationService>();
        services.AddSingleton<AzureResourceGroupService>();
        services.AddSingleton<AzureVMService>();

        // Google Drive sync — singleton so auth state persists across dialog opens
        services.AddSingleton<GoogleSyncService>();

        // MainForm factory — wires the Logger's TextBox once the form control exists
        services.AddTransient<MainForm>(sp =>
        {
            var form = new MainForm(
                sp.GetRequiredService<ConfigurationService>(),
                sp.GetRequiredService<AzureAuthenticationService>(),
                sp.GetRequiredService<AzureResourceGroupService>(),
                sp.GetRequiredService<AzureVMService>(),
                sp.GetRequiredService<AuditLogger>(),
                sp.GetRequiredService<Logger>(),
                sp.GetRequiredService<GoogleSyncService>());

            sp.GetRequiredService<Logger>().SetConsoleBox(form.txtConsole);
            return form;
        });
    }
}
