using System;
using Godot;
using Quest.Core;

namespace Quest.Autoload;

/// <summary>
/// Autoload: loads data/tuning.json once at startup. The debug_reload_tuning action (F3 by default)
/// reloads it while the game runs, so the designer can tune without restarting.
/// Anything that needs a number reads Tuning.Data.Num("path").
/// </summary>
public partial class Tuning : Node
{
    public const string Path = "res://data/tuning.json";

    public static TuningData Data { get; private set; }

    /// <summary>Raised after a successful reload so open screens can pick up new numbers.</summary>
    public static event Action Reloaded;

    public override void _EnterTree()
    {
        if (Data == null) Load();
    }

    public static bool Load()
    {
        try
        {
            var text = FileAccess.GetFileAsString(Path);
            if (string.IsNullOrEmpty(text))
            {
                GD.PushError($"Tuning: could not read {Path} ({FileAccess.GetOpenError()}).");
                return false;
            }
            Data = TuningData.Parse(text);
            GD.Print("Tuning: loaded data/tuning.json");
            return true;
        }
        catch (Exception e)
        {
            GD.PushError($"Tuning: {Path} failed to load: {e.Message}");
            return false;
        }
    }

    public override void _UnhandledInput(InputEvent e)
    {
        if (e.IsActionPressed("debug_reload_tuning"))
        {
            if (Load())
            {
                Reloaded?.Invoke();
                Log.Info("Tuning reloaded from data/tuning.json");
            }
            GetViewport().SetInputAsHandled();
        }
    }
}
