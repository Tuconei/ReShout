using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using Dalamud.Plugin.Services;

namespace ReShout;

internal sealed class MacroExecutor
{
    private static readonly Regex WaitToken = new(
        @"<wait(?:\.(?<seconds>\d+(?:\.\d+)?))?>",
        RegexOptions.Compiled | RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);

    private readonly GameCommandSender commandSender;
    private readonly IPluginLog log;
    private readonly Queue<MacroRun> pendingRuns = new();

    private MacroRun? currentRun;
    private DateTime nextStepAt = DateTime.MinValue;

    public MacroExecutor(GameCommandSender commandSender, IPluginLog log)
    {
        this.commandSender = commandSender;
        this.log = log;
    }

    public bool IsBusy => currentRun != null || pendingRuns.Count > 0;

    public int PendingRunCount => pendingRuns.Count + (currentRun == null ? 0 : 1);

    public void Enqueue(ShoutSchedule schedule)
    {
        var steps = Parse(schedule.Message, schedule.Channel);
        if (steps.Count == 0)
        {
            log.Warning("Schedule {Name} contains no executable lines.", schedule.Name);
            return;
        }

        pendingRuns.Enqueue(new MacroRun(schedule.Name, steps));
    }

    public void Update(DateTime now)
    {
        if (currentRun == null)
        {
            if (!pendingRuns.TryDequeue(out currentRun))
            {
                return;
            }

            nextStepAt = now;
            log.Debug("Starting scheduled macro {Name}.", currentRun.Name);
        }

        if (now < nextStepAt)
        {
            return;
        }

        if (!currentRun.Steps.TryDequeue(out var step))
        {
            log.Debug("Finished scheduled macro {Name}.", currentRun.Name);
            currentRun = null;
            return;
        }

        if (!string.IsNullOrWhiteSpace(step.Command) && !commandSender.TrySend(step.Command))
        {
            log.Warning("The game did not accept scheduled command: {Command}", step.Command);
        }

        var delay = step.DelayAfter > TimeSpan.Zero
            ? step.DelayAfter
            : TimeSpan.FromMilliseconds(100);
        nextStepAt = now + delay;
    }

    public void Clear()
    {
        pendingRuns.Clear();
        currentRun = null;
    }

    internal static Queue<MacroStep> Parse(string message, ShoutChannel channel)
    {
        var steps = new Queue<MacroStep>();
        var channelCommand = channel == ShoutChannel.Shout ? "/shout" : "/yell";

        foreach (var sourceLine in message.Replace("\r\n", "\n", StringComparison.Ordinal).Split('\n'))
        {
            var delay = TimeSpan.Zero;
            var matches = WaitToken.Matches(sourceLine);
            if (matches.Count > 0)
            {
                var secondsText = matches[^1].Groups["seconds"].Value;
                var seconds = string.IsNullOrEmpty(secondsText)
                    ? 1d
                    : double.Parse(secondsText, CultureInfo.InvariantCulture);
                delay = TimeSpan.FromSeconds(Math.Clamp(seconds, 0.1d, 60d));
            }

            var line = WaitToken.Replace(sourceLine, string.Empty).Trim();
            if (line.Length == 0 && delay == TimeSpan.Zero)
            {
                continue;
            }

            var command = line.Length == 0
                ? string.Empty
                : line.StartsWith("/", StringComparison.Ordinal)
                    ? line
                    : $"{channelCommand} {line}";
            steps.Enqueue(new MacroStep(command, delay));
        }

        return steps;
    }

    internal sealed record MacroStep(string Command, TimeSpan DelayAfter);

    private sealed record MacroRun(string Name, Queue<MacroStep> Steps);
}
