using System;
using System.Collections.Generic;

namespace ReShout;

public enum ShoutChannel
{
    Shout,
    Yell,
}

public enum ScheduleKind
{
    Interval,
    LocalTimes,
}

[Serializable]
public sealed class ShoutSchedule
{
    public Guid Id { get; set; } = Guid.NewGuid();

    public string Name { get; set; } = "New shout";

    public bool Enabled { get; set; }

    public ShoutChannel Channel { get; set; } = ShoutChannel.Shout;

    public ScheduleKind ScheduleKind { get; set; } = ScheduleKind.Interval;

    public int IntervalMinutes { get; set; } = 15;

    public List<int> LocalTimes { get; set; } = [];

    public string Message { get; set; } = string.Empty;

    public ShoutSchedule Clone()
    {
        return new ShoutSchedule
        {
            Id = Id,
            Name = Name,
            Enabled = Enabled,
            Channel = Channel,
            ScheduleKind = ScheduleKind,
            IntervalMinutes = IntervalMinutes,
            LocalTimes = [.. LocalTimes],
            Message = Message,
        };
    }
}
