using System;
using System.Linq;
using System.Numerics;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Windowing;

namespace ReShout.Windows;

public sealed class MainWindow : Window, IDisposable
{
    private readonly Plugin plugin;

    private ShoutSchedule? editing;
    private string localTimesText = string.Empty;
    private string validationError = string.Empty;
    private Guid? pendingDelete;
    private bool openDeleteConfirmation;

    public MainWindow(Plugin plugin)
        : base("ReShout###ReShoutMain")
    {
        this.plugin = plugin;

        SizeConstraints = new WindowSizeConstraints
        {
            MinimumSize = new Vector2(720, 500),
            MaximumSize = new Vector2(float.MaxValue, float.MaxValue),
        };
    }

    public void Dispose()
    {
    }

    public override void Draw()
    {
        DrawStatus();
        ImGui.Separator();

        var leftWidth = 245f * ImGuiHelpers.GlobalScale;
        if (ImGui.BeginChild("schedule-list", new Vector2(leftWidth, 0), true))
        {
            DrawScheduleList();
        }

        ImGui.EndChild();
        ImGui.SameLine();

        if (ImGui.BeginChild("schedule-editor", Vector2.Zero, true))
        {
            DrawEditor();
        }

        ImGui.EndChild();
        DrawDeleteConfirmation();
    }

    private void DrawStatus()
    {
        ImGui.TextUnformatted("Scheduled venue shouts");
        ImGui.SameLine();
        ImGui.TextDisabled($"Local time: {DateTime.Now:HH:mm:ss}");

        ImGui.SameLine();
        if (ImGui.Button("Disable all schedules"))
        {
            plugin.DisableAllSchedules();
            if (editing != null)
            {
                editing.Enabled = false;
            }
        }

        if (plugin.IsMacroBusy)
        {
            ImGui.SameLine();
            ImGui.TextColored(new Vector4(1f, 0.75f, 0.2f, 1f), $"Queue: {plugin.PendingMacroCount}");
        }
    }

    private void DrawScheduleList()
    {
        if (ImGui.Button("New schedule", new Vector2(-1, 0)))
        {
            BeginEdit(new ShoutSchedule());
        }

        ImGui.Spacing();

        if (plugin.Configuration.Schedules.Count == 0)
        {
            ImGui.TextDisabled("No schedules yet.");
            return;
        }

        foreach (var schedule in plugin.Configuration.Schedules.ToList())
        {
            var selected = editing?.Id == schedule.Id;
            var label = $"{(schedule.Enabled ? "[On]" : "[Off]")} {schedule.Name}##{schedule.Id}";
            if (ImGui.Selectable(label, selected))
            {
                BeginEdit(schedule.Clone());
            }

            var timing = schedule.ScheduleKind == ScheduleKind.Interval
                ? $"Every {schedule.IntervalMinutes} min"
                : MilitaryTime.FormatList(schedule.LocalTimes);
            ImGui.Indent();
            ImGui.TextDisabled($"{schedule.Channel} | {timing}");

            var nextRun = plugin.GetNextRun(schedule);
            if (nextRun.HasValue)
            {
                ImGui.TextDisabled($"Next: {nextRun.Value:g}");
            }

            ImGui.Unindent();
            ImGui.Spacing();
        }
    }

    private void DrawEditor()
    {
        if (editing == null)
        {
            ImGui.TextWrapped("Create a schedule or select one from the list.");
            ImGui.Spacing();
            ImGui.TextWrapped("Each non-command line is sent through the selected shout channel. Lines beginning with '/' are run as game commands. Macro placeholders are preserved, and <wait.2> delays the next line by two seconds.");
            return;
        }

        ImGui.TextUnformatted(editing.Id == Guid.Empty ? "New schedule" : "Schedule");
        ImGui.Spacing();

        ImGui.SetNextItemWidth(-1);
        var name = editing.Name;
        if (ImGui.InputText("##schedule-name", ref name, 100))
        {
            editing.Name = name;
        }

        var enabled = editing.Enabled;
        if (ImGui.Checkbox("Enabled", ref enabled))
        {
            editing.Enabled = enabled;
        }

        ImGui.SameLine();
        var channelIndex = (int)editing.Channel;
        ImGui.SetNextItemWidth(130f * ImGuiHelpers.GlobalScale);
        if (ImGui.Combo("Channel", ref channelIndex, "Shout\0Yell\0"))
        {
            editing.Channel = (ShoutChannel)channelIndex;
        }

        ImGui.Spacing();
        ImGui.TextUnformatted("Schedule");

        var isInterval = editing.ScheduleKind == ScheduleKind.Interval;
        if (ImGui.RadioButton("Every X minutes", isInterval))
        {
            editing.ScheduleKind = ScheduleKind.Interval;
        }

        ImGui.SameLine();
        if (ImGui.RadioButton("At local times", !isInterval))
        {
            editing.ScheduleKind = ScheduleKind.LocalTimes;
        }

        if (editing.ScheduleKind == ScheduleKind.Interval)
        {
            var interval = editing.IntervalMinutes;
            ImGui.SetNextItemWidth(130f * ImGuiHelpers.GlobalScale);
            if (ImGui.InputInt("Minutes", ref interval))
            {
                editing.IntervalMinutes = Math.Clamp(interval, 1, 1440);
            }
        }
        else
        {
            ImGui.SetNextItemWidth(-1);
            ImGui.InputText("Military times", ref localTimesText, 500);
            ImGui.TextDisabled("Comma or space separated, for example: 1800, 1930, 21:15");
        }

        ImGui.Spacing();
        ImGui.TextUnformatted("Message / macro");
        ImGui.TextDisabled("Raw lines use the selected channel. Slash-command lines run unchanged. Use <wait.2> between multiline shouts.");

        var editorHeight = Math.Max(150f, ImGui.GetContentRegionAvail().Y - (75f * ImGuiHelpers.GlobalScale));
        var message = editing.Message;
        if (ImGui.InputTextMultiline(
            "##message",
            ref message,
            8000,
            new Vector2(-1, editorHeight)))
        {
            editing.Message = message;
        }

        if (!string.IsNullOrEmpty(validationError))
        {
            ImGui.TextColored(new Vector4(1f, 0.35f, 0.35f, 1f), validationError);
        }

        if (ImGui.Button("Save"))
        {
            SaveEditingSchedule();
        }

        ImGui.SameLine();
        if (ImGui.Button("Run now"))
        {
            if (ValidateEditingSchedule())
            {
                plugin.RunNow(editing.Clone());
            }
        }

        if (plugin.Configuration.Schedules.Any(item => item.Id == editing.Id))
        {
            ImGui.SameLine();
            if (ImGui.Button("Delete"))
            {
                pendingDelete = editing.Id;
                openDeleteConfirmation = true;
            }
        }
    }

    private void DrawDeleteConfirmation()
    {
        const string PopupId = "Delete schedule?##delete-schedule-confirmation";

        if (openDeleteConfirmation)
        {
            ImGui.OpenPopup(PopupId);
            openDeleteConfirmation = false;
        }

        if (!ImGui.BeginPopupModal(PopupId, ImGuiWindowFlags.AlwaysAutoResize))
        {
            return;
        }

        ImGui.TextWrapped("Delete this schedule permanently?");
        ImGui.Spacing();

        if (ImGui.Button("Delete##confirm-delete-schedule"))
        {
            if (pendingDelete.HasValue)
            {
                plugin.DeleteSchedule(pendingDelete.Value);
                editing = null;
            }

            pendingDelete = null;
            ImGui.CloseCurrentPopup();
        }

        ImGui.SameLine();
        if (ImGui.Button("Cancel##cancel-delete-schedule"))
        {
            pendingDelete = null;
            ImGui.CloseCurrentPopup();
        }

        ImGui.EndPopup();
    }

    private void BeginEdit(ShoutSchedule schedule)
    {
        editing = schedule;
        localTimesText = MilitaryTime.FormatList(schedule.LocalTimes);
        validationError = string.Empty;
    }

    private void SaveEditingSchedule()
    {
        if (!ValidateEditingSchedule() || editing == null)
        {
            return;
        }

        plugin.SaveSchedule(editing.Clone());
        BeginEdit(editing.Clone());
    }

    private bool ValidateEditingSchedule()
    {
        if (editing == null)
        {
            return false;
        }

        validationError = string.Empty;
        editing.Name = editing.Name.Trim();
        if (editing.Name.Length == 0)
        {
            validationError = "Give this schedule a name.";
            return false;
        }

        if (string.IsNullOrWhiteSpace(editing.Message))
        {
            validationError = "Enter at least one message or command line.";
            return false;
        }

        editing.IntervalMinutes = Math.Clamp(editing.IntervalMinutes, 1, 1440);
        if (editing.ScheduleKind == ScheduleKind.LocalTimes)
        {
            if (!MilitaryTime.TryParseList(localTimesText, out var times, out validationError))
            {
                return false;
            }

            editing.LocalTimes = times;
            localTimesText = MilitaryTime.FormatList(times);
        }

        return true;
    }
}
