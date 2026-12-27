# mic

A small Linux command line tool that switches a Bluetooth headset, such as AirPods Pro,
between **microphone** and **high quality sound**.

Bluetooth Classic cannot do both at once:

| Mode | Microphone | Sound | Bluetooth profile |
|---|---|---|---|
| `mic on` | yes | call quality, mono | HFP |
| `mic off` | no | high quality, stereo | A2DP |

Each command does its job and exits. Nothing keeps running in the background.

## Requirements

- Linux with PipeWire (`pipewire-pulse`) or PulseAudio 16+
- `pactl` and `pacat` (package `pulseaudio-utils` on Ubuntu)
- .NET 10 SDK to build, .NET 10 runtime to run
- `notify-send` (package `libnotify-bin`), optional, for `mic toggle` notifications

## Install

```bash
./install.sh
```

This builds a single file and copies it to `~/.local/bin/mic`. Pass another directory to
install elsewhere: `./install.sh /some/dir`. To uninstall, delete the `mic` file.

## Usage

| Command | Description |
|---|---|
| `mic`, `mic status` | Show the connection, current mode and default input |
| `mic on` | Turn the headset microphone on and make it the default input |
| `mic off` | Return to high quality sound |
| `mic toggle` | Switch to the other mode and show a desktop notification |
| `mic test [sec]` | Test the microphone, 1 to 60 seconds (default 5) |
| `mic help` | Show the help |

If several Bluetooth headsets are connected, the one used as the default output is chosen.

### Testing the microphone

`mic test`:

1. turns the microphone on if it is off,
2. beeps, then records,
3. plays the recording back,
4. reports the peak level and suspected dropouts,
5. restores the previous mode, also after Ctrl+C.

The recording is kept in memory only. It is never written to disk and is gone when the
command ends.

The dropout count is an estimate: it looks for short stretches of pure digital silence inside
audible sound. Noise suppression in the headset can look similar, so trust your ears first.

### Keyboard shortcut

In GNOME, open **Settings > Keyboard > View and Customize Shortcuts > Custom Shortcuts** and
add a shortcut with the full path as the command, for example `/home/you/.local/bin/mic toggle`.

### Colors and exit codes

Colors are turned off when the output is not a terminal or when `NO_COLOR` is set.

| Exit code | Meaning |
|---|---|
| 0 | Success |
| 1 | Failure, for example no headset connected |
| 2 | Wrong usage |
| 130 | Cancelled |

## Good to know

- The mode may change when the headset reconnects. Run `mic on` or `mic off` again.
- After `mic off` the headset has no microphone, so the system picks another default input.
  This can be a *monitor*, which records the sound being played. `mic status` warns about it.

## Development

```bash
dotnet run --project src/Mic -- status
dotnet test
```

```
src/Mic/
  Program.cs    Argument parsing and exit codes
  Commands/     One flow per command
  Audio/        Headset modes, recording, playback, analysis
  Shell/        External programs, notifications, colored output
tests/Mic.Tests/
```

Calls go one way: `Commands` -> `Audio` -> `Shell`. The unit tests need no headset.

## License

[MIT](LICENSE)
