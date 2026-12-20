using System.Collections.Generic;
using System.Linq;
using Quest.Story;

namespace Quest.Net;

/// <summary>The run's story stops over the network: votes go to the host, which shares them and closes the vote.</summary>
public sealed partial class RunSync
{
    private void ListenForVotes()
    {
        _hub.OnRequest<int>(NetMessages.Vote, OnVoteRequest);
        _hub.On<CastVote>(NetMessages.VoteCast, (_, vote) => OnVoteCast(vote));
        _hub.On<Dictionary<int, int>>(NetMessages.StoryResolved, (_, votes) => OnStoryResolved(votes));
    }

    private void OpenStory()
    {
        Votes = new VoteSession(Run.Data.Party.Select(m => m.PlayerId), Run.VisibleChoices().Count, _voteTimerSeconds);
        StopOpened?.Invoke(RunStop.Story);
    }

    /// <summary>Host: the story result was read; everyone moves on.</summary>
    public void FinishStoryNode()
    {
        if (!IsHost || Resolution == null || _stopFinished) return;
        _stopFinished = true;
        _hub.ToEveryone(NetMessages.Advance);
    }

    /// <summary>This player's vote. It goes to the host, who shares it with everyone if it is allowed.</summary>
    public void CastLocalVote(int choice) => _hub.ToHost(NetMessages.Vote, choice);

    private void OnVoteRequest(int from, int choice)
    {
        if (Votes != null && Resolution == null && Votes.CanCast(from, choice))
            _hub.ToEveryone(NetMessages.VoteCast, new CastVote(from, choice));
    }

    private void OnVoteCast(CastVote vote)
    {
        Votes?.Cast(vote.PlayerId, vote.Choice);
        StoryChanged?.Invoke();
        ResolveIfClosed();
    }

    /// <summary>Counts the vote timer down. Every machine shows it; only the host's closes the vote.</summary>
    public void Tick(double dt)
    {
        if (Votes == null || Resolution != null) return;
        Votes.Tick(dt);
        ResolveIfClosed();
    }

    /// <summary>Host: once everyone voted (or the timer ran out), the final votes go to everyone.</summary>
    private void ResolveIfClosed()
    {
        if (!IsHost || _resolveSent || Votes?.IsClosed != true) return;
        _resolveSent = true;
        _hub.ToEveryone(NetMessages.StoryResolved, new Dictionary<int, int>(Votes.Votes));
    }

    /// <summary>Everyone resolves the same votes the same way, so every machine gets the same outcome.</summary>
    private void OnStoryResolved(Dictionary<int, int> votes)
    {
        if (Run?.Current?.IsStory != true || Resolution != null) return;
        Resolution = Run.ResolveStory(votes);
        StoryChanged?.Invoke();
    }
}
