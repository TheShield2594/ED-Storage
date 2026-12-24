namespace AncientReliquary.Rules;

/// <summary>What a player asks the server to do.</summary>
public enum Wish : byte { Withdraw = 0, Deposit = 1, DepositMatching = 2, SetCore = 3, TakeCore = 4 }

/// <summary>May the server do what a player's game asked for? The game checks none of this for us.</summary>
public static class RequestRules
{
    /// <summary>How far a player may stand from the box, in metres.</summary>
    public const double Reach = 10;

    /// <summary>Is this one of our boxes, within reach? <paramref name="distance"/> is null when a position is unknown.</summary>
    public static bool InReach(bool isOurBox, double? distance) => isOurBox && distance is >= 0 and <= Reach;

    /// <summary>Wishes that put something into the box.</summary>
    public static bool Fills(Wish kind) => kind is Wish.Deposit or Wish.DepositMatching or Wish.SetCore;

    /// <summary>Requests are numbered, so one that arrives twice runs once.</summary>
    public static bool IsNew(uint number, uint lastNumber) => number > lastNumber;

    public static bool IsSensible(Wish kind, uint item, long count, int socket) => kind switch
    {
        Wish.Withdraw or Wish.Deposit => item != 0 && count > 0,
        Wish.DepositMatching => true,
        Wish.SetCore => item != 0 && socket is >= 0 and < BoxSpace.Sockets,
        Wish.TakeCore => socket is >= 0 and < BoxSpace.Sockets,
        _ => false,
    };

    /// <summary>What to tell the player afterwards.</summary>
    public static string Answer(Wish kind, long wanted, long moved, bool full)
    {
        bool taking = kind == Wish.Withdraw;
        if (kind == Wish.DepositMatching && wanted == 0) return "Nothing in your backpack matches what is stored.";
        string verb = taking ? "Took" : "Stored";
        if (moved >= wanted) return $"{verb} {moved:N0}.";
        string why = full ? taking ? "Backpack full. " : "The reliquary is full. Another Keeping Core would make room. "
            : taking ? "The rest is no longer there. " : "Items you wear, hold or keep on the action bar stay with you. ";
        return moved == 0 ? why.TrimEnd() + " Nothing moved." : $"{why}{verb} {moved:N0} of {wanted:N0}.";
    }
}
