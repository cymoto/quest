using System.Collections.Generic;
using Godot;
using Quest.Combat;

namespace Quest.UI.Combat;

/// <summary>
/// One arrow prompt above a hero: a dark strip with the arrows to type (green once typed, gold for the next one,
/// white for the rest), a round timer that empties clockwise, and "x2" when more prompts wait behind it.
/// Made of pictures from assets/ui; Show places and colours them. (0, 0) is the middle of the arrow strip.
/// </summary>
public partial class PromptBadge : Node2D
{
    private const float ArrowSpacing = 9;
    private const float TimerGap = 10;
    private const float LowTime = 0.3f;
    // The four arrows sit side by side in one picture, in this order; Hframes cuts it into four frames.
    private static readonly string[] ArrowFrames = { "up", "down", "left", "right" };

    private readonly List<Sprite2D> _arrows = new();
    private NinePatchRect _strip;
    private TextureProgressBar _timer;
    private Label _queue;

    public override void _Ready()
    {
        _strip = UiArt.Box("bar_back", new Rect2());
        AddChild(_strip);
        _timer = TimerRing();
        AddChild(_timer);
        _queue = Ui.Line(0, 0, 30, Ui.Bad);
        AddChild(_queue);
    }

    /// <summary>
    /// A TextureProgressBar in "clockwise" mode shows its fill picture as a pie slice, so a ring picture
    /// becomes a ring that empties as the value drops. It starts at the top (angle 0 is straight up here).
    /// </summary>
    private static TextureProgressBar TimerRing() => new()
    {
        TextureUnder = UiArt.Texture("timer_back"),
        TextureProgress = UiArt.Texture("timer_ring"),
        FillMode = (int)TextureProgressBar.FillModeEnum.Clockwise,
        MinValue = 0,
        MaxValue = 1,
        Step = 0,
        MouseFilter = Control.MouseFilterEnum.Ignore,
    };

    public void Show(PromptState prompt)
    {
        float width = prompt.Arrows.Count * ArrowSpacing;
        _strip.Position = new Vector2(-width / 2 - 3, -6);
        _strip.Size = new Vector2(width + 6, 12);
        ShowArrows(prompt, width);
        ShowTimer(prompt, width);
        _queue.Visible = prompt.QueueLength > 1;
        _queue.Text = $"x{prompt.QueueLength}";
        _queue.Position = new Vector2(-width / 2, -8 - Ui.Font.GetAscent(Ui.Small));
    }

    private void ShowArrows(PromptState prompt, float width)
    {
        while (_arrows.Count < prompt.Arrows.Count) _arrows.Add(NewArrow());
        for (int i = 0; i < _arrows.Count; i++)
        {
            var arrow = _arrows[i];
            arrow.Visible = i < prompt.Arrows.Count;
            if (!arrow.Visible) continue;
            arrow.Frame = System.Array.IndexOf(ArrowFrames, prompt.Arrows[i]);
            arrow.Position = new Vector2(-width / 2 + ArrowSpacing * (i + 0.5f), 0);
            arrow.Modulate = i < prompt.Progress ? Ui.Good : i == prompt.Progress ? Ui.Gold : Ui.Text;
        }
    }

    private Sprite2D NewArrow()
    {
        var arrow = UiArt.Sprite("prompt_arrows");
        arrow.Hframes = ArrowFrames.Length;
        AddChild(arrow);
        return arrow;
    }

    private void ShowTimer(PromptState prompt, float width)
    {
        double share = prompt.Duration > 0 ? prompt.TimeLeft / prompt.Duration : 0;
        _timer.Value = share;
        _timer.TintProgress = share > LowTime ? Ui.Gold : Ui.Bad;
        var size = _timer.TextureUnder.GetSize();
        _timer.Position = new Vector2(width / 2 + TimerGap, 0) - size / 2;
    }
}
