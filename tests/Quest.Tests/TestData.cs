using System.IO;
using Quest.Core;
using Quest.Data;
using Quest.Story;

namespace Quest.Tests;

/// <summary>Loads the real data files from the project folder for tests.</summary>
public static class TestData
{
    public static string ProjectDir { get; } = FindProjectDir();

    public static string Read(string relativePath) => File.ReadAllText(Path.Combine(ProjectDir, relativePath));

    public static TuningData Tuning() => TuningData.Parse(Read("data/tuning.json"));

    public static StoryLibrary Story(StoryRules rules = null)
    {
        var library = new StoryLibrary();
        var loader = new EventLoader(rules ?? StoryRules.CreateDefault(), library);
        loader.LoadFile(Read("data/story/events.json"), "events.json");
        loader.LoadFile(Read("data/story/pieces.json"), "pieces.json");
        loader.Finish();
        return library;
    }

    private static string FindProjectDir()
    {
        var dir = new DirectoryInfo(System.AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "project.godot"))) dir = dir.Parent;
        return dir?.FullName ?? throw new DirectoryNotFoundException("project.godot not found above the test folder.");
    }
}
