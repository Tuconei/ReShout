using System;
using System.Collections.Generic;
using Dalamud.Configuration;

namespace ReShout;

[Serializable]
public class Configuration : IPluginConfiguration
{
    public int Version { get; set; } = 1;

    public List<ShoutSchedule> Schedules { get; set; } = [];

    public void Save()
    {
        Plugin.PluginInterface.SavePluginConfig(this);
    }
}
