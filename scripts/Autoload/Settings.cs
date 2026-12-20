using System;
using System.Collections.Generic;
using Godot;
using Quest.Core;

namespace Quest.Autoload;

/// <summary>
/// Autoload, first in the list: points the rules log at Godot's output panel and registers every input
/// action with its default bindings (PLAN.md section 7). Actions are made in code rather than in
/// project.godot so the Settings screen can reset and remap them in one place.
///
/// Input actions are Godot's way to separate "what the player wants" from "which key they pressed": the game
/// asks Input.IsActionPressed("basic") and the InputMap decides which keys, mouse buttons or controller
/// buttons count as "basic". Remapping a key only changes the InputMap.
/// </summary>
public partial class Settings : Node
{
    /// <summary>Every action in the order the Settings screen lists them, with its display name.</summary>
    public static readonly (string Action, string Label)[] Actions =
    {
        ("move_up", "Move up / arrow up"),
        ("move_down", "Move down / arrow down"),
        ("move_left", "Move left / arrow left"),
        ("move_right", "Move right / arrow right"),
        ("basic", "Basic attack"),
        ("skill", "Skill"),
        ("ult", "Ult"),
        ("debug_switch_hero", "Debug: switch hero"),
        ("debug_reload_tuning", "Debug: reload tuning"),
        ("debug_invulnerable", "Debug: heroes can't die"),
        ("debug_add_idle", "Debug: add idle heroes"),
        ("debug_log", "Debug: show log"),
        ("debug_win_fight", "Debug: win the fight now"),
    };

    /// <summary>Default bindings per action. Controller buttons are a guess (PLAN.md section 17, item 16).</summary>
    private static readonly Dictionary<string, Func<InputEvent[]>> DefaultBindings = new()
    {
        ["move_up"] = () => new InputEvent[] { Key(Godot.Key.W), Key(Godot.Key.Up), Pad(JoyButton.DpadUp), Stick(JoyAxis.LeftY, -1) },
        ["move_down"] = () => new InputEvent[] { Key(Godot.Key.S), Key(Godot.Key.Down), Pad(JoyButton.DpadDown), Stick(JoyAxis.LeftY, 1) },
        ["move_left"] = () => new InputEvent[] { Key(Godot.Key.A), Key(Godot.Key.Left), Pad(JoyButton.DpadLeft), Stick(JoyAxis.LeftX, -1) },
        ["move_right"] = () => new InputEvent[] { Key(Godot.Key.D), Key(Godot.Key.Right), Pad(JoyButton.DpadRight), Stick(JoyAxis.LeftX, 1) },
        ["basic"] = () => new InputEvent[] { Key(Godot.Key.J), Key(Godot.Key.Space), Mouse(MouseButton.Left), Pad(JoyButton.A) },
        ["skill"] = () => new InputEvent[] { Key(Godot.Key.K), Mouse(MouseButton.Right), Pad(JoyButton.X) },
        ["ult"] = () => new InputEvent[] { Key(Godot.Key.L), Key(Godot.Key.Q), Pad(JoyButton.Y) },
        ["debug_switch_hero"] = () => new InputEvent[] { Key(Godot.Key.F2) },
        ["debug_reload_tuning"] = () => new InputEvent[] { Key(Godot.Key.F3) },
        ["debug_invulnerable"] = () => new InputEvent[] { Key(Godot.Key.F4) },
        ["debug_add_idle"] = () => new InputEvent[] { Key(Godot.Key.F6) },
        ["debug_log"] = () => new InputEvent[] { Key(Godot.Key.F1) },
        ["debug_win_fight"] = () => new InputEvent[] { Key(Godot.Key.F7) },
    };

    /// <summary>
    /// Extra keys for menus. Godot's built-in "ui_*" actions move keyboard focus between buttons and press the
    /// focused one, in every screen, with no code per screen. Godot binds them to the arrows, Enter, Space and
    /// Esc; this adds WASD to move, J to confirm and K to go back, matching the fight keys.
    /// </summary>
    private static readonly (string Action, Godot.Key Key)[] MenuKeys =
    {
        ("ui_up", Godot.Key.W), ("ui_down", Godot.Key.S), ("ui_left", Godot.Key.A), ("ui_right", Godot.Key.D),
        ("ui_accept", Godot.Key.J), ("ui_cancel", Godot.Key.K),
    };

    // _EnterTree runs as soon as the node joins the scene tree, before _Ready and before any screen loads,
    // so every action exists by the time a screen asks about it.
    public override void _EnterTree()
    {
        SendRulesLogToGodot();
        RegisterActions(resetToDefaults: false);
        AddMenuKeys();
    }

    private static void AddMenuKeys()
    {
        foreach (var (action, key) in MenuKeys)
        {
            var ev = Key(key);
            // ActionHasEvent stops the key being added twice (the autoload's _EnterTree runs once, but be safe).
            if (!InputMap.ActionHasEvent(action, ev)) InputMap.ActionAddEvent(action, ev);
        }
    }

    private static void SendRulesLogToGodot()
    {
        Log.InfoSink = s => GD.Print(s);
        Log.WarnSink = s => GD.PushWarning(s);
    }

    /// <summary>Makes every missing action; gives it default bindings when it is new or when resetting.</summary>
    public static void RegisterActions(bool resetToDefaults)
    {
        foreach (var (action, _) in Actions)
        {
            bool isNew = !InputMap.HasAction(action);
            // 0.4 is the dead zone: how far a stick must tilt before it counts as pressed.
            if (isNew) InputMap.AddAction(action, 0.4f);
            if (isNew || resetToDefaults) ApplyDefaultBindings(action);
        }
    }

    public static void ApplyDefaultBindings(string action)
    {
        // ActionEraseEvents unbinds every key and button from the action; ActionAddEvent binds one more.
        InputMap.ActionEraseEvents(action);
        foreach (var ev in DefaultBindings[action]()) InputMap.ActionAddEvent(action, ev);
    }

    // A physical keycode is the key's position on the keyboard, so W/A/S/D stay in the same place on AZERTY keyboards.
    // These helpers build the InputEvent objects that describe one binding: a key, a mouse button, a controller
    // button or a stick direction.
    private static InputEventKey Key(Godot.Key k) => new() { PhysicalKeycode = k };
    private static InputEventMouseButton Mouse(MouseButton b) => new() { ButtonIndex = b };
    // Device -1 means "any controller".
    private static InputEventJoypadButton Pad(JoyButton b) => new() { ButtonIndex = b, Device = -1 };
    private static InputEventJoypadMotion Stick(JoyAxis axis, float dir) => new() { Axis = axis, AxisValue = dir, Device = -1 };
}
