using System;
using Dalamud.Game.Command;
using Dalamud.Interface.Windowing;
using Dalamud.IoC;
using Dalamud.Plugin;
using Dalamud.Plugin.Services;
using ReShout.Windows;

namespace ReShout;

public sealed class Plugin : IDalamudPlugin
{
    private const string CommandName = "/reshout";

    [PluginService] internal static IDalamudPluginInterface PluginInterface { get; private set; } = null!;
    [PluginService] internal static ICommandManager CommandManager { get; private set; } = null!;
    [PluginService] internal static IClientState ClientState { get; private set; } = null!;
    [PluginService] internal static IFramework Framework { get; private set; } = null!;
    [PluginService] internal static IPluginLog Log { get; private set; } = null!;

    private readonly WindowSystem windowSystem = new("ReShout");
    private readonly MainWindow mainWindow;
    private readonly MacroExecutor macroExecutor;
    private readonly ScheduleEngine scheduleEngine;

    public Plugin()
    {
        Configuration = PluginInterface.GetPluginConfig() as Configuration ?? new Configuration();
        Configuration.Schedules ??= [];

        macroExecutor = new MacroExecutor(new GameCommandSender(Log), Log);
        scheduleEngine = new ScheduleEngine(Configuration, macroExecutor.Enqueue, () => ClientState.IsLoggedIn);
        mainWindow = new MainWindow(this);
        windowSystem.AddWindow(mainWindow);

        CommandManager.AddHandler(CommandName, new CommandInfo(OnCommand)
        {
            HelpMessage = "Open ReShout's scheduled shout and yell manager.",
            ShowInHelp = true,
        });

        Framework.Update += OnFrameworkUpdate;
        PluginInterface.UiBuilder.Draw += windowSystem.Draw;
        PluginInterface.UiBuilder.OpenConfigUi += ToggleMainUi;
        PluginInterface.UiBuilder.OpenMainUi += ToggleMainUi;
    }

    public Configuration Configuration { get; }

    public bool IsMacroBusy => macroExecutor.IsBusy;

    public int PendingMacroCount => macroExecutor.PendingRunCount;

    public void Dispose()
    {
        Framework.Update -= OnFrameworkUpdate;
        PluginInterface.UiBuilder.Draw -= windowSystem.Draw;
        PluginInterface.UiBuilder.OpenConfigUi -= ToggleMainUi;
        PluginInterface.UiBuilder.OpenMainUi -= ToggleMainUi;
        CommandManager.RemoveHandler(CommandName);

        macroExecutor.Clear();
        windowSystem.RemoveAllWindows();
        mainWindow.Dispose();
    }

    public void RunNow(ShoutSchedule schedule)
    {
        if (!ClientState.IsLoggedIn)
        {
            Log.Warning("Cannot run {Name} while the player is not logged in.", schedule.Name);
            return;
        }

        macroExecutor.Enqueue(schedule);
    }

    public void SaveSchedule(ShoutSchedule schedule)
    {
        var existingIndex = Configuration.Schedules.FindIndex(item => item.Id == schedule.Id);
        if (existingIndex >= 0)
        {
            Configuration.Schedules[existingIndex] = schedule;
        }
        else
        {
            Configuration.Schedules.Add(schedule);
        }

        Configuration.Save();
        scheduleEngine.Reset(schedule, DateTime.Now);
    }

    public void DeleteSchedule(Guid id)
    {
        Configuration.Schedules.RemoveAll(item => item.Id == id);
        Configuration.Save();
    }

    public void DisableAllSchedules()
    {
        foreach (var schedule in Configuration.Schedules)
        {
            schedule.Enabled = false;
        }

        Configuration.Save();
        scheduleEngine.DisableAll();
    }

    public DateTime? GetNextRun(ShoutSchedule schedule)
    {
        return scheduleEngine.GetNextRun(schedule, DateTime.Now);
    }

    public void ToggleMainUi()
    {
        mainWindow.Toggle();
    }

    private void OnCommand(string command, string args)
    {
        ToggleMainUi();
    }

    private void OnFrameworkUpdate(IFramework framework)
    {
        var now = DateTime.Now;
        scheduleEngine.Update(now);

        if (ClientState.IsLoggedIn)
        {
            macroExecutor.Update(now);
        }
    }
}
