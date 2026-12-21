using System;

namespace Artisan.Tasks;

internal enum MarketboardSearchStep { Idle, Wait, SelectBoard, InteractWithBoard, CloseListing, FillSearch, Cancelled, TimedOut }

internal sealed class MarketboardSearchRequest
{
    // The search window must stay ready this long before Artisan touches it, so the
    // game finishes opening it (or finishes closing a listing) before the search runs.
    internal const long SettleMs = 200;
    internal const long CloseRetryMs = 500;

    internal bool Pending { get; private set; }
    private bool selected;
    private long deadline;
    private long nextInteraction;
    private long nextClose;
    private long readySince;

    internal void Start(long now)
    {
        Pending = true;
        selected = false;
        deadline = now + 10000;
        nextInteraction = now;
        nextClose = now;
        readySince = -1;
    }

    internal void Cancel() => Pending = false;

    internal MarketboardSearchStep Next(long now, bool contextValid, bool listingOpen, bool searchReady, bool boardAvailable, bool canInteract)
    {
        if (!Pending) return MarketboardSearchStep.Idle;
        if (!contextValid) { Pending = false; return MarketboardSearchStep.Cancelled; }
        if (now >= deadline) { Pending = false; return MarketboardSearchStep.TimedOut; }
        if (listingOpen)
        {
            readySince = -1;
            if (now < nextClose) return MarketboardSearchStep.Wait;
            nextClose = now + CloseRetryMs;
            return MarketboardSearchStep.CloseListing;
        }
        if (searchReady)
        {
            if (readySince < 0) readySince = now;
            if (now - readySince < SettleMs) return MarketboardSearchStep.Wait;
            Pending = false;
            return MarketboardSearchStep.FillSearch;
        }
        readySince = -1;
        if (!boardAvailable || !canInteract || now < nextInteraction) return MarketboardSearchStep.Wait;
        if (!selected) { selected = true; return MarketboardSearchStep.SelectBoard; }
        selected = false;
        nextInteraction = now + 2500;
        return MarketboardSearchStep.InteractWithBoard;
    }
}

internal static class MarketboardSearchText
{
    // The game's search box holds at most 40 characters. Writing a longer name can
    // overrun it, so cut long names; the search matches partial names anyway.
    internal const int MaxLength = 40;

    internal static string Limit(string name)
    {
        name = name.Trim();
        if (name.Length <= MaxLength) return name;
        var length = MaxLength;
        if (char.IsHighSurrogate(name[length - 1])) length--;
        return name[..length].TrimEnd();
    }
}

internal static class MarketboardObject
{
    // EObjName rows with the English noun "market board" in game data.
    internal static bool Matches(uint baseId, string name, string localizedName) =>
        baseId is 2000073 or 2000402 or 2000440 or 2000442 or 2010285
        || (!string.IsNullOrWhiteSpace(localizedName)
            && name.Trim().Equals(localizedName.Trim(), StringComparison.OrdinalIgnoreCase));
}
