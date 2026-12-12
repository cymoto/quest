using System;
using System.Collections.Generic;
using System.Linq;
using Quest.Core;

namespace Quest.Story.Targets;

/// <summary>The starter targets from EVENT_FORMAT.md.</summary>
public static class StarterTargets
{
    public static void RegisterAll(TargetRegistry registry)
    {
        registry.Register("party", ctx => ctx.Party.ToList());
        registry.Register("voters", ctx => ctx.Voters.ToList());
        registry.Register("nonvoters", ctx => ctx.NonVoters.ToList());
        registry.Register("random", ctx => OneRandom(ctx.Party, ctx));
        registry.Register("random_voter", ctx => OneRandom(ctx.Voters, ctx));
        registry.Register("weakest", ctx => OneOrNone(ctx.Party.OrderBy(m => m.HpShare).FirstOrDefault()));
        registry.Register("strongest", ctx => OneOrNone(ctx.Party.OrderByDescending(m => m.Stats.STR).FirstOrDefault()));
        registry.Register("host", ctx => OneOrNone(ctx.Run.Member(ctx.Run.HostPlayerId)));
        // "you" came from the single-player story demo. With no bots every hero is a player, so it means
        // every player's own hero: the whole party (a guess, see NOTES.md).
        registry.Register("you", ctx => ctx.Party.ToList());
        foreach (var classKey in HeroClasses.All)
            registry.Register(classKey, ctx => OneOrNone(ctx.Run.MemberOfClass(classKey)));
    }

    private static IReadOnlyList<PartyMember> OneRandom(IReadOnlyList<PartyMember> from, StoryContext ctx) =>
        from.Count == 0 ? Array.Empty<PartyMember>() : new[] { ctx.Rng.Pick(from) };

    private static IReadOnlyList<PartyMember> OneOrNone(PartyMember member) =>
        member == null ? Array.Empty<PartyMember>() : new[] { member };
}
