# ReShout

ReShout is a Dalamud plugin for scheduling repeatable venue advertisements in
shout or yell chat.

## Features

- Send through `/shout` or `/yell`.
- Repeat a message every X minutes.
- Run at one or more local military times, such as `1800`, `19:30`, or `2215`.
- Write multiline messages with game macro placeholders.
- Use `<wait.2>` to delay the next line by two seconds.
- Include explicit slash-command lines alongside channel-prefixed message lines.
- Preview any schedule with **Run now**.

## Usage

Open the manager with:

```text
/reshout
```

Create a schedule, choose its chat channel and timing mode, then enter the
message. Lines without a leading slash use the selected shout or yell channel.
Lines beginning with `/` are sent unchanged through the game command system.

For example:

```text
Tonight at <pos>: live music and giveaways! <wait.2>
Doors are open now. Come join us!
```

ReShout preserves macro placeholders for the game and handles the wait token
between lines. Schedules use the computer's local time and only execute while
the character is logged in.

## Building

Prerequisites:

- XIVLauncher and Dalamud
- .NET SDK 8 or newer

Build with:

```powershell
dotnet build ReShout.sln -c Release
```

The resulting plugin is written to:

```text
ReShout/bin/x64/Release/ReShout.dll
```

Add that DLL as a Dalamud dev plugin location to test it in game.
