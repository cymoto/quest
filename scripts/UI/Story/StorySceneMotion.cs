using System.Collections.Generic;
using Godot;
using Quest.Core;

namespace Quest.UI.Story;

/// <summary>
/// Gives a story scene picture a little life with assets/shaders/story_scene_motion.gdshader: lamps, candles and
/// ghost glows flicker, stars twinkle, fog drifts across night and crypt scenes (thicker in a few), and the storm
/// flashes with lightning. No extra frames are drawn; the shader changes the still picture's pixels over time.
/// </summary>
public static class StorySceneMotion
{
    private const string ShaderPath = "res://assets/shaders/story_scene_motion.gdshader";

    // How much fog drifts over a scene, by the event's mood, and stronger for a few pictures where fog is the point.
    private static readonly Dictionary<string, float> FogByMood = new() { ["night"] = 0.1f, ["crypt"] = 0.08f };
    private static readonly Dictionary<string, float> FogByPicture = new()
    {
        ["fog"] = 0.5f, ["frozen_lake"] = 0.3f, ["singing_graves"] = 0.3f, ["ghost_ship"] = 0.3f,
        ["gravedigger"] = 0.25f, ["cove"] = 0.2f, ["knight_grave"] = 0.2f,
    };
    private static readonly Dictionary<string, float> LightningByPicture = new() { ["storm"] = 4.5f };
    private const float NightFogFallback = 0.08f;

    /// <summary>
    /// A ShaderMaterial is the shader plus its uniform values; setting it as a node's Material makes the node
    /// draw through the shader. Each picture slot gets its own material so its settings don't leak to others.
    /// </summary>
    public static ShaderMaterial MakeMaterial() => new() { Shader = GD.Load<Shader>(ShaderPath) };

    /// <summary>Sets the fog and lightning for this picture and scenery.</summary>
    // A "uniform" is a setting a shader reads from outside (from C#), here fog_amount and lightning_every.
    public static void Apply(ShaderMaterial material, string picture, Scenery scenery)
    {
        material.SetShaderParameter("fog_amount", FogFor(picture, scenery));
        material.SetShaderParameter("lightning_every", LightningByPicture.GetValueOrDefault(picture ?? "", 0f));
    }

    private static float FogFor(string picture, Scenery scenery)
    {
        if (FogByPicture.TryGetValue(picture ?? "", out var fog)) return fog;
        if (FogByMood.TryGetValue(scenery.Mood, out fog)) return fog;
        return scenery.IsNight ? NightFogFallback : 0f;
    }
}
