# ReShout

ReShout is a Dalamud plugin for Final Fantasy XIV that schedules repeatable
venue shout and yell macros. It is designed for venue hosts, event staff, and
community groups that need reliable, reusable public chat announcements without
manually retyping them throughout an event.

Open ReShout in game with:

```text
/reshout
```

## Features

- Create any number of named shout/yell schedules.
- Send announcements through either `/shout` or `/yell`.
- Run schedules every X minutes.
- Run schedules at one or more local military times.
- Write multiline messages and macro-style command sequences.
- Preserve game placeholders such as `<pos>`.
- Use `<wait>` or `<wait.2>` tokens to delay the next line.
- Mix normal announcement lines with explicit slash commands.
- Preview a schedule immediately with **Run now**.
- Disable all schedules at once when an event ends.
- See each schedule's next run time in the schedule list.

## Installation

ReShout is a Dalamud plugin. Install it the same way you install other custom
Dalamud plugins, either from a plugin repository that includes ReShout or by
loading a local development build.

For local testing:

1. Build the plugin with the instructions below.
2. Open Dalamud's plugin installer settings.
3. Add the built plugin DLL as a development plugin.
4. Enable ReShout in game.
5. Run `/reshout`.

## Using ReShout

Run `/reshout` to open the manager. The window has a schedule list on the left
and an editor on the right.

To create a schedule:

1. Click **New schedule**.
2. Give the schedule a name.
3. Choose whether it is enabled.
4. Select **Shout** or **Yell**.
5. Choose a schedule type.
6. Enter the message or macro lines.
7. Click **Save**.

Saved, enabled schedules only run while your character is logged in. ReShout
uses your computer's local time for all schedule calculations.

## Schedule Types

### Every X Minutes

Use this mode for repeating announcements, such as a venue advertisement every
15 minutes.

Example:

```text
Every 15 minutes
```

When you save or enable an interval schedule, ReShout starts counting from that
moment. The minimum interval is 1 minute and the maximum is 1440 minutes.

### At Local Times

Use this mode when announcements should happen at specific local clock times.
Times can be separated with commas, spaces, semicolons, or new lines.

Accepted examples:

```text
1800
18:00
1930, 21:15, 2315
```

ReShout stores local times as military time and runs each matching schedule once
per matching minute each day.

## Writing Messages and Macros

The message editor accepts multiple lines. Lines that do not begin with `/` are
sent through the schedule's selected channel.

For a **Shout** schedule, this line:

```text
Tonight at <pos>: live music and giveaways!
```

is sent as:

```text
/shout Tonight at <pos>: live music and giveaways!
```

For a **Yell** schedule, the same line is sent with `/yell`.

Lines beginning with `/` are sent unchanged. This lets you include game commands
alongside announcements:

```text
/wave
Welcome to the venue! Live music starts now.
```

### Wait Tokens

Use `<wait>` or `<wait.N>` to pause before the next line runs.

Examples:

```text
Doors are open at <pos>! <wait.2>
DJ set starts soon. Come join us!
```

```text
/wave <wait>
Thanks for visiting!
```

Wait behavior:

- `<wait>` waits 1 second.
- `<wait.2>` waits 2 seconds.
- Decimal values such as `<wait.1.5>` are supported.
- Waits are clamped between 0.1 and 60 seconds.
- If a line has no wait token, ReShout waits briefly before sending the next
  line.
- Wait tokens are removed before the line is sent to the game.

## Queueing and Run Now

Click **Run now** to immediately queue the schedule you are editing. This is
useful for testing the message before enabling it.

ReShout runs queued macro lines in order. If another scheduled macro is already
running, the new run waits in the queue. The window shows the queue count while
macro execution is active.

## Safety Notes

ReShout sends text commands through the game command system. Review your
messages before enabling schedules, especially when using explicit slash-command
lines. Schedules do not run while you are logged out, and ReShout disables its
runtime queue when the plugin is disposed.

Use public chat responsibly and follow Final Fantasy XIV's terms of service,
server rules, and community expectations.

## Building

Prerequisites:

- XIVLauncher and Dalamud
- .NET SDK 8 or newer

Build a release DLL:

```powershell
dotnet build ReShout.sln -c Release
```

The compiled plugin is written to:

```text
ReShout/bin/x64/Release/ReShout.dll
```

## Project Structure

```text
ReShout/
  Plugin.cs              Plugin entry point, command registration, and update loop
  Windows/MainWindow.cs  Dalamud ImGui schedule manager
  ShoutSchedule.cs       Saved schedule model and enums
  ScheduleEngine.cs      Interval and local-time scheduling logic
  MacroExecutor.cs       Multiline macro parsing, waits, and queue execution
  GameCommandSender.cs   In-game text command execution
  MilitaryTime.cs        Military-time parsing and formatting
  ReShout.json           Dalamud plugin manifest
```

## License

ReShout is licensed under AGPL-3.0-or-later. See [LICENSE.md](LICENSE.md) for
details.
