using System;
using System.Collections.Generic;
using Godot;
using Quest.Story;

namespace Quest.UI.Story;

/// <summary>
/// Up to four lettered choices. Each player's vote shows as a small class-coloured marker on the choice they
/// picked. Clicking (or pressing 1-4 or A-D on the Story screen) votes.
/// It is a VBoxContainer, so the choice buttons stack top to bottom by themselves; the buttons are rebuilt each
/// time a new event's choices are shown.
/// </summary>
public partial class ChoiceList : VBoxContainer
{
    public static readonly string[] Letters = { "A", "B", "C", "D" };
    private readonly List<Button> _buttons = new();

    /// <summary>A C# event the Story screen subscribes to (+=); raised with the choice's index when clicked.</summary>
    public event Action<int> Chose;

    public void ShowChoices(IReadOnlyList<StoryChoice> choices)
    {
        foreach (var child in GetChildren()) child.QueueFree();
        _buttons.Clear();
        for (int i = 0; i < choices.Count; i++) AddChoice(i, choices[i].Label);
        // Keyboard focus on choice A, so arrow keys and Enter work as well as the mouse.
        if (_buttons.Count > 0) _buttons[0].GrabFocus();
    }

    private void AddChoice(int index, string label)
    {
        var button = Ui.Button($"{Letters[index]}.  {label}", Ui.Normal);
        button.Alignment = HorizontalAlignment.Left;
        // Pressed is the Button's signal; the lambda remembers which choice this button is for.
        button.Pressed += () => Chose?.Invoke(index);
        _buttons.Add(button);
        AddChild(button);
    }

    /// <summary>Puts each voter's marker on their choice; the local player's vote locks the buttons.</summary>
    public void ShowVotes(IReadOnlyDictionary<int, int> votes, Func<int, string> classOfPlayer, bool localHasVoted)
    {
        for (int i = 0; i < _buttons.Count; i++)
        {
            _buttons[i].Disabled = localHasVoted;
            foreach (var marker in _buttons[i].GetChildren()) marker.QueueFree();
        }
        var count = new int[_buttons.Count];
        foreach (var (player, choice) in votes)
        {
            if (choice < 0 || choice >= _buttons.Count) continue;
            _buttons[choice].AddChild(VoteMarker(classOfPlayer(player), count[choice]++));
        }
    }

    // A ColorRect is a Control that just fills its rectangle with a colour. Adding it as a child of the
    // button places it relative to the button's top-left corner.
    private static ColorRect VoteMarker(string classKey, int slot) => new()
    {
        Color = ClassInfo.Colour(classKey),
        Size = new Vector2(6, 6),
        Position = new Vector2(310 - slot * 8, 4),
        MouseFilter = MouseFilterEnum.Ignore,
    };
}
