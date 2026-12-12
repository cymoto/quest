using Godot;

namespace Quest.Autoload;

/// <summary>
/// Autoload: the session layer (PLAN.md section 12). The only code that talks to the network transport.
/// Built in M7. An autoload (a node that lives for the whole game, see Tuning.cs) because the connection
/// must survive every screen change.
/// </summary>
public partial class NetSession : Node
{
}
