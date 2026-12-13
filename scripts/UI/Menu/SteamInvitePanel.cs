using System.Linq;
using Godot;
using Quest.Autoload;
using Quest.Net;

namespace Quest.UI.Menu;

/// <summary>
/// The lobby screen's "Invite Steam friends" box: a button for Steam's own invite window, and the online
/// friends with an Invite button each. Steam's window is part of the Steam overlay, which doesn't appear in
/// every game (often not on Mac), so the in-game list always works. A friend accepts the invite in Steam and
/// their game joins this lobby by itself.
///
/// Godot ideas used here:
/// - PanelContainer draws the theme's panel box around one child and sizes itself to fit it.
/// - A Timer node counts down and sends its Timeout signal; here it rebuilds the list every few seconds, so
///   friends who come online show up without leaving the screen.
/// </summary>
public partial class SteamInvitePanel : PanelContainer
{
    private const int MostFriendsShown = 7;
    private const double RefreshSeconds = 5;

    private readonly ulong _lobbyId;
    private VBoxContainer _friends;

    // A node made in code can take constructor arguments; its children are still built in _Ready, once it is in
    // the scene tree.
    public SteamInvitePanel(ulong lobbyId) => _lobbyId = lobbyId;

    private static SteamService Steam => SteamService.Instance;

    public override void _Ready()
    {
        var column = new VBoxContainer { CustomMinimumSize = new Vector2(150, 0) };
        AddChild(column);
        column.AddChild(Ui.Label("Invite Steam friends", Ui.Normal, Ui.Accent));
        var window = Ui.Button("Steam invite window");
        window.Pressed += () => Steam.OpenInviteWindow(_lobbyId);
        column.AddChild(window);
        _friends = new VBoxContainer();
        column.AddChild(_friends);
        StartRefreshTimer();
        ShowFriends();
    }

    private void StartRefreshTimer()
    {
        var timer = new Timer { WaitTime = RefreshSeconds, Autostart = true };
        timer.Timeout += ShowFriends;
        AddChild(timer);
    }

    private void ShowFriends()
    {
        // QueueFree removes a node at the end of the frame (freeing it straight away mid-frame isn't safe).
        foreach (var child in _friends.GetChildren()) child.QueueFree();
        var online = Steam.OnlineFriends();
        if (online.Count == 0) _friends.AddChild(Ui.Label("No friends online.", Ui.Small, Ui.Dim));
        foreach (var (id, name) in online.Take(MostFriendsShown)) _friends.AddChild(FriendRow(id, name));
        if (online.Count > MostFriendsShown)
            _friends.AddChild(Ui.Label($"+{online.Count - MostFriendsShown} more in the invite window", Ui.Small, Ui.Dim));
    }

    /// <summary>"Invite" then the friend's name; the button reads "Sent" once pressed.</summary>
    private Control FriendRow(ulong friendId, string name)
    {
        var row = new HBoxContainer();
        var invite = Ui.Button("Invite", Ui.Small);
        invite.Pressed += () =>
        {
            Steam.Invite(_lobbyId, friendId);
            invite.Text = "Sent";
            invite.Disabled = true;
        };
        row.AddChild(invite);
        // Cut like lobby names, so a long Steam name can't push the box off the screen.
        row.AddChild(Ui.Label(PlayerNames.Clean(name), Ui.Small));
        return row;
    }
}
