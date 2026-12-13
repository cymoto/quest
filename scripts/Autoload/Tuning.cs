using System;
using Godot;
using Quest.Core;

namespace Quest.Autoload;

/// <summary>
/// Autoload: loads data/tuning.json once at startup. The debug_reload_tuning action (F3 by default)
/// reloads it while the game runs, so the designer can tune without restarting.
/// Anything that needs a number reads Tuning.Data.Num("path").
///
/// What an autoload is: a node Godot creates once when the game starts, before the first scene, and keeps
/// alive while scenes change (they are listed under [autoload] in project.godot). Scenes are thrown away
/// when you move to another screen, so anything that must last the whole game (loaded data, settings,
/// the current run, the network connection) lives in an autoload. Here a static property makes the data
/// easy to reach from anywhere: Tuning.Data.
///
/// "partial class ... : Node": every Godot script in C# is a partial class deriving from a Godot node type,
/// because Godot generates the other half of the class (glue code) when the project builds.
/// </summary>
public partial class Tuning : Node
{
    public const string Path = "res://data/tuning.json";

    // TuningData is plain C# (scripts/Core) that reads numbers by dotted path, such as "paladin.hp"; this node only
    // loads the file and hands the text over.
    public static TuningData Data { get; private set; }

    /// <summary>Raised after a successful reload so open screens can pick up new numbers.</summary>
    public static event Action Reloaded;

    // _EnterTree runs when this node is added to the scene tree; for an autoload that is at game start,
    // before any scene's _Ready, so the numbers are loaded before anything asks for them.
    public override void _EnterTree()
    {
        if (Data == null) Load();
    }

    public static bool Load()
    {
        try
        {
            // "res://" paths point inside the project folder (and inside the exported game's package).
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

    // Godot passes every key, mouse and controller event down the tree. _UnhandledInput gets the ones no
    // UI element (button, text box) used. IsActionPressed checks a named *input action* (see Settings.cs)
    // rather than a specific key, so players can rebind keys.
    public override void _UnhandledInput(InputEvent e)
    {
        if (e.IsActionPressed("debug_reload_tuning"))
        {
            if (Load())
            {
                Reloaded?.Invoke();
                Log.Info("Tuning reloaded from data/tuning.json");
            }
            // Marks the event as used so no other node reacts to the same key press.
            GetViewport().SetInputAsHandled();
        }
    }
}
