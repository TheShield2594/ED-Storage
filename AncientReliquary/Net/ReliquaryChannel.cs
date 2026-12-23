using Kiln;

namespace AncientReliquary.Net;

/// <summary>The one connection between a player's game and the server. Both sides open it the same way, in the same order.</summary>
public static class ReliquaryChannel
{
    /// <summary>Raise this when a message changes shape. Players with another version are told to update.</summary>
    private const string Version = "2";

    public static NetChannel Open(
        Action<LookRequest, NetContext> onLook, Action<MoveRequest, NetContext> onMove,
        Action<BoxView> onView, Action<MoveAnswer> onAnswer) =>
        Network.Channel("ancient-reliquary:box", Version)
            .Register<LookRequest>((m, c) => onLook(m, c), NetDirection.ToServer)
            .Register<MoveRequest>((m, c) => onMove(m, c), NetDirection.ToServer)
            .Register<BoxView>((m, _) => onView(m), NetDirection.ToClient)
            .Register<MoveAnswer>((m, _) => onAnswer(m), NetDirection.ToClient);
}
