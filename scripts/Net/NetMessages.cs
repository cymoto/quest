namespace Quest.Net;

/// <summary>Every network message type, in one place. "→ host" are requests; "→ all" are the host's results.</summary>
public static class NetMessages
{
    // lobby
    public const string Hello = "hello";               // → host: a client wants in
    public const string Refused = "refused";           // → one client: why they can't join
    public const string Lobby = "lobby";               // → all: the whole lobby
    public const string Pick = "pick";                 // → host: a class pick
    public const string Lock = "lock";                 // → host: lock in the pick
    public const string Screen = "screen";             // → all: open this screen (class select, lobby)

    // run
    public const string RunStarted = "run_started";    // → all: seed and players; everyone builds the same run
    public const string Vote = "vote";                 // → host: a vote
    public const string VoteCast = "vote_cast";        // → all: a vote the host accepted
    public const string StoryResolved = "story_resolved"; // → all: the final votes; everyone resolves the same way
    public const string Advance = "advance";           // → all: on to the next stop
    public const string FightFinished = "fight_finished"; // → all: the fight's result; on to the next stop
    public const string PlayerLeft = "player_left";    // → all: a player left; their hero leaves the run
    public const string ShopBuy = "shop_buy";          // → host: buy this item for my hero
    public const string ShopBought = "shop_bought";    // → all: a purchase the host accepted; everyone makes it
    public const string ShopDone = "shop_done";        // → host: I've finished shopping
    public const string ShopFinished = "shop_finished"; // → all: that player has finished shopping

    // combat
    public const string Command = "cmd";               // → host: a combat command
    public const string Events = "events";             // → clients: combat events
    public const string Snapshot = "snapshot";         // → clients: combat snapshot (fast)
    public const string FightOver = "fight_over";      // → clients: the fight ended (waiting for the host to continue)
}
