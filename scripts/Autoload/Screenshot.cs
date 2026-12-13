using System;
using Godot;

namespace Quest.Autoload;

/// <summary>
/// Autoload for checking the look without clicking around: run the game with
///   -- --screenshot FILE.png [--screenshot-after SECONDS] [--press SCRIPT] [--fight KEY or any other start option]
/// and it saves what is on screen after that many seconds (default 3), then quits.
/// --press presses input actions at set times first (see ScriptedPresses), e.g. to catch a charge or a shot.
/// Off unless the option is given. It needs a real window: a --headless run draws nothing.
/// </summary>
public partial class Screenshot : Node
{
    private string _path;
    private double _left = 3;
    private ScriptedPresses _presses;

    public override void _Ready()
    {
        var args = OS.GetCmdlineUserArgs();
        int at = Array.IndexOf(args, "--screenshot");
        // SetProcess(false) switches off this node's _Process calls, so with no --screenshot option it costs nothing.
        if (at < 0 || at + 1 >= args.Length) { SetProcess(false); return; }
        _path = args[at + 1];
        int after = Array.IndexOf(args, "--screenshot-after");
        if (after >= 0 && after + 1 < args.Length) _left = double.Parse(args[after + 1], System.Globalization.CultureInfo.InvariantCulture);
        int press = Array.IndexOf(args, "--press");
        if (press >= 0 && press + 1 < args.Length) _presses = ScriptedPresses.Parse(args[press + 1]);
    }

    // Counts real seconds down with delta, then grabs the frame once.
    public override void _Process(double delta)
    {
        _presses?.Advance(delta);
        _left -= delta;
        if (_left > 0) return;
        SetProcess(false);
        Save();
    }

    /// <summary>
    /// The root viewport is the game's whole screen; its texture is the last frame drawn, and GetImage copies
    /// it from the graphics card so it can be written to a PNG.
    /// </summary>
    private void Save()
    {
        var image = GetViewport().GetTexture().GetImage();
        var error = image.SavePng(_path);
        GD.Print(error == Error.Ok ? $"Screenshot saved to {_path}" : $"Screenshot failed: {error}");
        GetTree().Quit();
    }
}
