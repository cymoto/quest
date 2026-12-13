using System.Collections.Generic;
using System.Globalization;
using Godot;

namespace Quest.Autoload;

/// <summary>
/// Presses input actions at set times, for screenshots of moments that need a player (a charge, a shot):
///   --press "debug_switch_hero@1,skill@2+3"
/// presses debug_switch_hero 1 s in, and holds skill from 2 s for 3 s. Each entry is action@start[+hold].
/// Used by the Screenshot autoload; off unless --press is given.
///
/// It sends InputEventAction events through Input.ParseInputEvent, which feeds them into Godot exactly as if
/// the player pressed a key bound to that action, so the game's normal input code handles them.
/// </summary>
public sealed class ScriptedPresses
{
    // One scheduled press: which action, when it goes down, how long it's held, and how far it has got.
    private sealed class Press
    {
        public string Action;
        public double At;
        public double Hold;
        public bool Down;
        public bool Done;
    }

    private readonly List<Press> _presses = new();
    private double _clock;

    public static ScriptedPresses Parse(string spec)
    {
        var script = new ScriptedPresses();
        foreach (var entry in spec.Split(',', System.StringSplitOptions.RemoveEmptyEntries))
            script._presses.Add(ParseEntry(entry.Trim()));
        return script;
    }

    private static Press ParseEntry(string entry)
    {
        var (action, timing) = (entry.Split('@')[0], entry.Split('@')[1]);
        var parts = timing.Split('+');
        double hold = parts.Length > 1 ? double.Parse(parts[1], CultureInfo.InvariantCulture) : 0.05;
        return new Press { Action = action, At = double.Parse(parts[0], CultureInfo.InvariantCulture), Hold = hold };
    }

    /// <summary>Called every frame with delta (seconds since the last frame) to move the script's clock on.</summary>
    public void Advance(double delta)
    {
        _clock += delta;
        foreach (var press in _presses) Step(press);
    }

    private void Step(Press press)
    {
        if (press.Done) return;
        if (!press.Down && _clock >= press.At) { Send(press.Action, true); press.Down = true; }
        else if (press.Down && _clock >= press.At + press.Hold) { Send(press.Action, false); press.Done = true; }
    }

    private static void Send(string action, bool pressed) =>
        Input.ParseInputEvent(new InputEventAction { Action = action, Pressed = pressed, Strength = pressed ? 1 : 0 });
}
