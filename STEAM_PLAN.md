# Steam networking plan (M8)

This is the plan for playing Quest online over Steam: what you need to do or provide, and which code changes come
in which order. Nothing here is built yet. It sits on top of the networking that is already on main
(`INetTransport`, `NetHub`, `LobbySync`, `RunSync`, `CombatLink` in `scripts/Net`), so the game itself does not
change: Steam becomes a third transport beside the in-memory one used by tests and ENet for LAN.

Researched on 2026-12-13. Sources are at the end.

---

## Part 1: what you need to do or provide

### To start building and testing now: nothing to pay

Until you have your own game on Steam, everything runs under Valve's public test app, **app id 480 ("Spacewar")**.
Every Steam account can use it for free, and it has lobbies, invites and Steam's relay network for peer-to-peer
connections.

| What | Cost | Where | When it's needed |
|---|---|---|---|
| Say yes to adding the `Steamworks.NET.AnyCPU` package to the project | Free (MIT licence) | I add it from NuGet | Before step 1 of Part 2 |
| Steam installed and signed in on the computer you play on | Free | store.steampowered.com/about | Before your first playtest |
| A **second computer** with Steam signed in to a **second Steam account** | Free accounts | Any PC, laptop or Mac; a friend's computer works too | For the two-player playtest |
| Make the two accounts Steam friends | Free | Steam > Friends > Add a friend | Before the first invite |
| For the final check: the second computer on a different network (a phone hotspot is enough) | Free | | For the M8 acceptance test |

Things to know:
- **One account per computer.** Steam allows only one signed-in account per machine, so two players can't be tested on
  one computer the way four LAN windows can. That's why the second computer is needed.
- **Limited accounts.** A Steam account that has never spent $5 is "limited". As far as I know, a limited account
  can't send friend requests but can accept them. So if your second account is brand new, send the friend request
  from your main account.
- **What friends see.** While we use app 480, Steam shows you as playing "Spacewar", not "Quest". That's normal and
  goes away when you have your own app id.
- **No Steamworks SDK download for now.** The package already includes Valve's `steam_api` libraries for Windows,
  Mac (Intel and Apple Silicon) and Linux, so nothing has to be copied by hand. The SDK from the partner site is only
  needed later, for uploading builds to Steam.

### Later, when you want Quest to be its own game on Steam

None of this blocks the networking work. You do these yourself at **partner.steamgames.com**, because they are
legal and money steps in your name:

1. **Create a Steamworks partner account** and sign Valve's Non-Disclosure Agreement and Steam Distribution
   Agreement. You need your legal name or company name, which must match your bank and tax details.
2. **Pay the Steam Direct app fee: $100 USD per game.** It's not refundable. Valve pays it back to you once the game
   earns $1,000 in adjusted gross revenue. Any payment method Steam supports works except Steam Wallet funds, and VAT
   may be added where it applies.
3. **Bank details.** The account holder name has to match the legal name from step 1.
4. **Tax interview**, the online equivalent of a US W-9 (US people and companies) or W-8BEN (everyone else).
   Verification takes 2 to 7 business days.
5. **Identity verification.**
6. **Send me the new app id.** Changing it is a one-line change in `data/steam.json` (step 1 of Part 2).

Release timing, for when it matters: there's a 30-day wait between paying the app fee and releasing, a public
"Coming soon" store page has to be up for at least two weeks, and Valve's review of the store page and build takes
1 to 5 days. Lobbies and peer-to-peer networking need no extra setup in Steamworks.

---

## Part 2: the code changes

### Library: Steamworks.NET.AnyCPU

I recommend **Steamworks.NET.AnyCPU** (NuGet, version 2026.165.3 from October 2026, MIT licence), a maintained
fork of the widely used Steamworks.NET.

- **It fits our setup.** It's a single assembly built for .NET 10, the same framework as Quest.csproj, and names
  Godot as a supported engine. It installs with `dotnet add package`, with no editor plugin.
- **The native libraries come with it.** The package carries `steam_api` for win-x64, win-x86, osx-arm64, osx-x64,
  linux-x64 and linux-arm64 in the standard `runtimes/` layout, and its loader finds them in Godot's exported
  `data_Quest_<platform>` folder.
- **It's current.** It's built on Steamworks SDK 1.65.
- **It's the same API as Valve's docs.** It mirrors the C++ SDK one to one, so Valve's documentation for
  `ISteamNetworkingSockets` and `ISteamMatchmaking` applies directly.

The others:
- **GodotSteam** is the most popular Godot option, but it has no official C# version. From C# it needs a community
  bindings layer on top of a GDScript extension, and its multiplayer peer is built for Godot's high-level
  multiplayer API, which Quest doesn't use.
- **Facepunch.Steamworks** has a nicer C# API, but its NuGet package hasn't been updated since 2020 and is
  Windows x64 only. Newer versions are only on GitHub, which has a large backlog of open issues.
- **Upstream Steamworks.NET** is the fallback if the fork ever stalls. Its API is identical, so only the two small
  adapter files in step 7 would change.

### Shape of the design

```
            pure C#, unit tested with fakes                 Godot side, needs Steam running
  ┌──────────────────────────────────────────────┐   ┌──────────────────────────────────┐
  NetHub ── SteamTransport : INetTransport ── ISteamSockets  ◄── SteamworksSockets (Steamworks.NET)
                │                                            │
                └─ SteamPeerIds (SteamID <-> 1,2,3,4)        │
  SteamLobbyFlow ───────────────────────────── ISteamLobbies ◄── SteamworksLobbies (Steamworks.NET)
```

- **The game's lobby stays the source of truth.** `LobbySync` still decides who's in, refuses a fifth player and
  refuses a join after the run starts. The Steam lobby is only how friends find the host: it holds the host's Steam
  id, and invites and "Join game" in the Steam friends list point to it.
- **Connections use Steam Networking Sockets peer to peer.** That's `CreateListenSocketP2P` on the host and
  `ConnectP2P` to the host's Steam id on a client. Steam's relay network carries the traffic, so nobody opens ports
  and nobody's IP address is shown.
- **Everything that touches Steamworks.NET sits behind two small interfaces**, `ISteamSockets` and `ISteamLobbies`.
  The logic lives in pure classes in `scripts/Net/Steam` and is tested with fakes, the way `LoopbackNetwork` stands
  in for ENet today. Only two thin adapter files call Steam itself.
- ENet stays for LAN and direct IP, and solo needs neither.

### Steps, in order

**Status (2026-12-13): steps 1 to 8 are built.** Commits: 0319ab1 (steps 1 to 4), 8ce4af7 (step 5), 5b462fe
(step 6), e1a07e6 (step 7), then the docs. What's left is the playtests under "How it's tested". Where the build
differs from this plan, the step says so below.

Each step is its own commit. For every rules step, the test comes first and is seen to fail, then the code, and
`dotnet build` and `dotnet test tests/Quest.Tests` pass.

**Step 1: the app id in one config value**
- New `data/steam.json`: `{ "appId": 480 }`. It's not gameplay, so it lives here rather than in tuning.json.
- New `scripts/Data/SteamConfig.cs` loads it.
- Test `SteamConfigTests`: reads the app id, and a missing file means 480.

**Step 2: Steam ids to the small peer ids the game uses**
- New `scripts/Net/Steam/SteamPeerIds.cs`. The host is always 1. A client's Steam id gets the lowest free number
  from 2 up, the same number when it's looked up again, and the number is freed when it leaves.
- Test `SteamPeerIdsTests`.
- *As built:* a client's id is its Steam account number (the low part of its Steam id) instead of a handed-out
  number. A client can't learn a number the host picks without an extra message, and both sides already know the
  account number, so they agree with no handshake. Ids are still unique and stable, and the host is still 1.

**Step 3: the socket interface and its fake**
- New `scripts/Net/Steam/ISteamSockets.cs`. It covers only the calls we use:
  - listen
  - connect to a Steam id
  - accept a connection
  - send bytes reliably or fast
  - receive waiting messages
  - close a connection, with or without letting queued messages go out first
  - pump Steam's callbacks
  - a status event (connecting, connected, closed by the other side, problem)

  Connections are plain `uint` handles and Steam ids plain `ulong`s, so no Steam types leak in.
- New `tests/Quest.Tests/FakeSteamNetwork.cs`: linked fake sockets in memory, like `LoopbackNetwork`, with switches
  to refuse a connection or drop fast messages.

**Step 4: SteamTransport, the actual transport**
- New `scripts/Net/Steam/SteamTransport.cs : INetTransport`, built on `ISteamSockets` and `SteamPeerIds`.
  - **Host:** accepts incoming connections and raises `PeerConnected(id)` once each one is up.
  - **Client:** raises `PeerConnected(1)` once connected. Losing the connection raises `PeerDisconnected(1)` if it
    had connected, and `ConnectionFailed` if it never did.
  - **Delivery:** `Reliable` maps to Steam's reliable send and `Fast` to unreliable, no-delay.
  - **Disconnect(peer)** closes with linger on, so a refusal message still arrives before the drop. This is the same
    lesson ENet taught with `PeerDisconnectLater`.
  - **Poll()** pumps callbacks, then drains messages into `Received` and turns the bytes back into a `NetPacket`.
  - Garbage packets are dropped.
- Tests in `SteamTransportTests`:
  - connect, send both ways, send to all
  - a fast message lost while a reliable one still arrives
  - disconnect after a refusal
  - the host closing and clients seeing it
  - failing to reach a host
- Then the existing co-op tests run over it. A `CoopTestKit` option builds the players on `SteamTransport` with
  fake sockets, so the lobby, a whole run and a fight with a player quitting all run over the new transport.

**Step 5: Steam names in the lobby**
- `LobbySync.JoinGame(transport, name)`: the join message (Hello) carries the player's name, and `HostGame` takes
  the host's name.
- The host keeps a sent name if it isn't blank. It's trimmed to a length limit and gets " (2)" added if two players
  share it. Otherwise it falls back to "Player N" as today, so ENet joins don't change.
- Tests in `LobbySyncTests`.

**Step 6: the Steam lobby flow**
- New `scripts/Net/Steam/ISteamLobbies.cs`: create a lobby (friends only, 4 seats), join, leave, set and read lobby
  data, set joinable, show the invite dialog, invite one friend, and events for created, entered, failed and "the
  player asked to join this lobby from Steam".
- New `scripts/Net/Steam/SteamLobbyFlow.cs`:
  - **Host:** create the lobby, write its own Steam id as `host` in the lobby data, then open the transport.
  - **Join:** enter the lobby, read `host`, then connect.
  - Mark the Steam lobby not joinable once the run starts, and leave it when the game ends.
  - Read `+connect_lobby <id>` from the command line. Steam adds that when you accept an invite while Quest isn't
    running.
  - Failures (lobby full, gone or no host id) become one message: "Could not join the Steam lobby."
- Tests `SteamLobbyFlowTests` with a fake `ISteamLobbies`, including the command-line parsing.

**Step 7: the Godot side (checked by playing; Steam can't run in tests)**
- **`scripts/Platform/SteamworksSockets.cs` and `SteamworksLobbies.cs`:** the two adapters, each a few dozen lines of
  calls to `SteamNetworkingSockets`, `SteamMatchmaking` and `SteamFriends` plus Steamworks.NET's `Callback<T>` and
  `CallResult<T>`. They sit outside the rules folders, so the tests never load Steam. (*As built:* the folder is
  `scripts/Platform`, because a `Steam` namespace would clash with Steamworks.NET's own names.)
- **New `scripts/Autoload/SteamService.cs` autoload:**
  - Starts Steam with `SteamAPI.InitEx` and keeps the reason if it fails, then sets up relay access early.
  - Calls `SteamAPI.RunCallbacks` every frame in `_Process`, and shuts Steam down in `_ExitTree`.
  - Fails soft: if Steam is closed it logs one line, `IsRunning` is false, and solo and LAN work as before.
  - Registered in project.godot before NetSession.
- **`NetSession`:** `OpenSteamHost()` and `OpenSteamJoin(lobbyId)`, beside the ENet ones. (*As built:* NetSession
  owns a `SteamLobbyFlow`, and `GameSession.HostOnSteam()` / `JoinOnSteam(lobbyId)` drive it.)
- **`MainMenu`:**
  - A "Host on Steam" button. When Steam isn't running it's disabled, with "Steam isn't running".
  - It joins on its own when Steam reports a join request or the game was started with `+connect_lobby`.
- **Lobby screen:**
  - An "Invite friends" button that opens Steam's invite dialog.
  - An in-game list of online friends with an Invite button each. Steam's overlay doesn't always show in
    Godot games, especially on Mac, so this list works without it.
- **`steam_appid.txt`** containing `480` in the project folder, so F5 from the editor runs as app 480. It's kept out
  of exports. (*As built:* nothing is committed. `SteamService` writes the file from data/steam.json into the
  game's user:// folder and starts Steam from there, unless Steam itself launched the game.)
- Generous comments for Godot and Steam newcomers on all of it: what a callback is, why `RunCallbacks` runs every
  frame, what a lobby is versus a connection, and what the relay is.

**Step 8: exports and docs**
- Check that an exported build on Mac and on Windows finds the `steam_api` library next to the game.
- README: a "Playing over Steam" section with how to test.
- PLAN.md: M8 status.
- NOTES.md: the guesses (name length limit, joinable off once the run starts, the in-game friends list).

### How it's tested

1. **Unit tests, in the cloud and on every change.** The fake Steam network runs the transport, the lobby flow and the
   existing lobby, run and fight tests, including drops, refusals and the host leaving.
2. **One computer with Steam open.** F5, press "Host on Steam". The log shows the lobby id and your Steam name, and
   the invite dialog and friends list open. With Steam closed, the button is disabled and solo and LAN still work.
3. **Two computers, same network.** You host on one, invite the other account, accept on the second computer, pick
   two different classes, vote and finish a run. Then close the client mid-fight (its hero is removed), close the
   host (the other player goes back to the menu with "The host left the game.") and accept an invite after the run
   has started (refused with "The run has already started.").
4. **M8 acceptance (PLAN.md section 16).** The same on two different networks, such as one computer on a phone
   hotspot, on different accounts, with app id 480. Solo still works with Steam closed.

I can't run Steam in the cloud, so steps 1 to 6 are fully tested here. Step 7 is checked by your playtests 2 to 4,
with clear log lines at each stage (Steam started, lobby created, joined lobby, connecting to host, connected) so a
failure shows where it stopped.

### Risks and how the plan handles them

- **The Steam overlay may not appear in Godot, especially on Mac.** The in-game friends list and join requests from
  the Steam friends list don't need the overlay.
- **The fork has one maintainer.** Steam is only touched by two adapter files, so switching to upstream
  Steamworks.NET or Facepunch is a small change.
- **App 480 is shared by every developer.** We never search the public lobby list, only friends' invites, so other
  people's Spacewar lobbies never show up.
- **Mac notarization for a store release** will need the `steam_api` library signed with the app. That's an export
  task for later, not part of M8.

---

## Sources

- Steam Direct fee: https://partner.steamgames.com/doc/gettingstarted/appfee
- Steamworks onboarding (agreements, bank, tax, identity, waiting periods): https://partner.steamgames.com/doc/gettingstarted/onboarding
- Steam Networking Sockets: https://partner.steamgames.com/doc/api/ISteamNetworkingSockets
- Steam lobbies and matchmaking: https://partner.steamgames.com/doc/features/multiplayer/matchmaking
- Steamworks.NET.AnyCPU on NuGet: https://www.nuget.org/packages/Steamworks.NET.AnyCPU
- Steamworks.NET.AnyCPU source: https://github.com/Akarinnnnn/Steamworks.NET.AnyCPU
- Steamworks.NET docs: https://steamworks.github.io/
- GodotSteam C# status: https://godotsteam.com/
- Facepunch.Steamworks: https://github.com/Facepunch/Facepunch.Steamworks
