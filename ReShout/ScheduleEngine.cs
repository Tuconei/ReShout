using System;
using System.Collections.Generic;
using System.Linq;

namespace ReShout;

internal sealed class ScheduleEngine
{
    private readonly Configuration configuration;
    private readonly Action<ShoutSchedule> execute;
    private readonly Func<bool> canExecute;
    private readonly Dictionary<Guid, DateTime> intervalDue = [];
    private readonly HashSet<string> firedLocalTimes = [];

    private DateOnly trackedDate = DateOnly.MinValue;
    private DateTime nextCheckAt = DateTime.MinValue;

    public ScheduleEngine(Configuration configuration, Action<ShoutSchedule> execute, Func<bool> canExecute)
    {
        this.configuration = configuration;
        this.execute = execute;
        this.canExecute = canExecute;
        Reconcile(DateTime.Now);
    }

    public void Update(DateTime now)
    {
        if (now < nextCheckAt)
        {
            return;
        }

        nextCheckAt = now.AddMilliseconds(500);
        Reconcile(now);

        var today = DateOnly.FromDateTime(now);
        if (today != trackedDate)
        {
            trackedDate = today;
            firedLocalTimes.Clear();
        }

        if (!canExecute())
        {
            return;
        }

        var minuteOfDay = (now.Hour * 60) + now.Minute;
        foreach (var schedule in configuration.Schedules.Where(item => item.Enabled))
        {
            if (schedule.ScheduleKind == ScheduleKind.Interval)
            {
                if (intervalDue.TryGetValue(schedule.Id, out var due) && now >= due)
                {
                    execute(schedule);
                    intervalDue[schedule.Id] = now.AddMinutes(Math.Max(1, schedule.IntervalMinutes));
                }

                continue;
            }

            if (!schedule.LocalTimes.Contains(minuteOfDay))
            {
                continue;
            }

            var occurrence = $"{schedule.Id:N}:{today:yyyyMMdd}:{minuteOfDay}";
            if (firedLocalTimes.Add(occurrence))
            {
                execute(schedule);
            }
        }
    }

    public void Reset(ShoutSchedule schedule, DateTime now)
    {
        intervalDue.Remove(schedule.Id);
        firedLocalTimes.RemoveWhere(value => value.StartsWith($"{schedule.Id:N}:", StringComparison.Ordinal));

        if (schedule.Enabled && schedule.ScheduleKind == ScheduleKind.Interval)
        {
            intervalDue[schedule.Id] = now.AddMinutes(Math.Max(1, schedule.IntervalMinutes));
        }
    }

    public void DisableAll()
    {
        intervalDue.Clear();
    }

    public DateTime? GetNextRun(ShoutSchedule schedule, DateTime now)
    {
        if (!schedule.Enabled)
        {
            return null;
        }

        if (schedule.ScheduleKind == ScheduleKind.Interval)
        {
            return intervalDue.TryGetValue(schedule.Id, out var due)
                ? due
                : now.AddMinutes(Math.Max(1, schedule.IntervalMinutes));
        }

        foreach (var minute in schedule.LocalTimes.Order())
        {
            var candidate = now.Date.AddMinutes(minute);
            if (candidate > now)
            {
                return candidate;
            }
        }

        return schedule.LocalTimes.Count == 0
            ? null
            : now.Date.AddDays(1).AddMinutes(schedule.LocalTimes.Min());
    }

    private void Reconcile(DateTime now)
    {
        var activeIntervals = configuration.Schedules
            .Where(item => item.Enabled && item.ScheduleKind == ScheduleKind.Interval)
            .Select(item => item.Id)
            .ToHashSet();

        foreach (var removedId in intervalDue.Keys.Where(id => !activeIntervals.Contains(id)).ToList())
        {
            intervalDue.Remove(removedId);
        }

        foreach (var schedule in configuration.Schedules.Where(item => activeIntervals.Contains(item.Id)))
        {
            intervalDue.TryAdd(schedule.Id, now.AddMinutes(Math.Max(1, schedule.IntervalMinutes)));
        }
    }
}
