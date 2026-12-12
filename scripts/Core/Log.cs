using System;
using System.Collections.Generic;

namespace Quest.Core;

/// <summary>
/// Debug log usable from pure rules code. The game points the sinks at Godot's output panel;
/// tests leave them at their defaults (console) or capture them.
/// </summary>
public static class Log
{
    public static Action<string> InfoSink = s => Console.WriteLine(s);
    public static Action<string> WarnSink = s => Console.WriteLine("WARNING: " + s);

    /// <summary>Last lines logged, newest last, for the in-game debug overlay.</summary>
    public static readonly List<string> Recent = new();

    public static void Info(string msg) { Remember(msg); InfoSink?.Invoke(msg); }
    public static void Warn(string msg) { Remember("! " + msg); WarnSink?.Invoke(msg); }

    private static void Remember(string msg)
    {
        lock (Recent)
        {
            Recent.Add(msg);
            if (Recent.Count > 50) Recent.RemoveAt(0);
        }
    }
}
