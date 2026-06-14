using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Client.System.String;
using FFXIVClientStructs.FFXIV.Client.UI;

namespace ReShout;

internal sealed class GameCommandSender
{
    private readonly IPluginLog log;

    public GameCommandSender(IPluginLog log)
    {
        this.log = log;
    }

    public unsafe bool TrySend(string command)
    {
        var uiModule = UIModule.Instance();
        var shellModule = uiModule == null ? null : uiModule->GetRaptureShellModule();
        if (uiModule == null || shellModule == null || shellModule->IsTextCommandUnavailable)
        {
            return false;
        }

        var commandString = new Utf8String();
        commandString.Ctor();
        try
        {
            commandString.SetString(command);
            shellModule->ExecuteCommandInner(&commandString, uiModule);
            return true;
        }
        catch (System.Exception exception)
        {
            log.Error(exception, "Failed to execute game command {Command}.", command);
            return false;
        }
        finally
        {
            commandString.Dtor();
        }
    }
}
