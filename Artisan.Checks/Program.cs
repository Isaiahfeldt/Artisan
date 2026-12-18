using Artisan.Tasks;

var passed = 0;
void Check(string name, Action test)
{
    test(); passed++; Console.WriteLine($"PASS {name}");
}
void Expect(MarketboardSearchStep actual, MarketboardSearchStep expected)
{
    if (actual != expected) throw new Exception($"Expected {expected}, received {actual}");
}
void True(bool value) { if (!value) throw new Exception("Assertion failed"); }
MarketboardSearchRequest Start() { var r = new MarketboardSearchRequest(); r.Start(0); return r; }
// Next(now, contextValid, listingOpen, searchReady, boardAvailable, canInteract)
const long S = MarketboardSearchRequest.SettleMs;
Check("Idle request takes no action", () => Expect(new MarketboardSearchRequest().Next(0, true, false, false, true, true), MarketboardSearchStep.Idle));
Check("Open marketboard waits to settle, then searches once without retargeting", () =>
{
    var r = Start(); Expect(r.Next(1, true, false, true, false, false), MarketboardSearchStep.Wait);
    Expect(r.Next(1 + S - 1, true, false, true, false, false), MarketboardSearchStep.Wait);
    Expect(r.Next(1 + S, true, false, true, false, false), MarketboardSearchStep.FillSearch);
    True(!r.Pending);
    Expect(r.Next(2 + S, true, false, true, false, false), MarketboardSearchStep.Idle);
});
Check("Search window that stops being ready restarts the settle wait", () =>
{
    var r = Start(); r.Next(1, true, false, true, false, false);
    Expect(r.Next(50, true, false, false, false, false), MarketboardSearchStep.Wait);
    Expect(r.Next(1 + S, true, false, true, false, false), MarketboardSearchStep.Wait);
    Expect(r.Next(1 + 2 * S, true, false, true, false, false), MarketboardSearchStep.FillSearch);
});
Check("An open listing is closed before searching", () =>
{
    var r = Start(); Expect(r.Next(1, true, true, true, false, false), MarketboardSearchStep.CloseListing);
    True(r.Pending);
    Expect(r.Next(2, true, false, true, false, false), MarketboardSearchStep.Wait);
    Expect(r.Next(2 + S, true, false, true, false, false), MarketboardSearchStep.FillSearch);
});
Check("Listing close is not spammed and is retried if it stays open", () =>
{
    var r = Start(); Expect(r.Next(1, true, true, true, false, false), MarketboardSearchStep.CloseListing);
    Expect(r.Next(2, true, true, true, false, false), MarketboardSearchStep.Wait);
    Expect(r.Next(1 + MarketboardSearchRequest.CloseRetryMs - 1, true, true, true, false, false), MarketboardSearchStep.Wait);
    Expect(r.Next(1 + MarketboardSearchRequest.CloseRetryMs, true, true, true, false, false), MarketboardSearchStep.CloseListing);
});
Check("Search never runs while a listing is still open", () =>
{
    var r = Start();
    for (var t = 1; t < 9000; t += 16)
        True(r.Next(t, true, true, true, false, false) != MarketboardSearchStep.FillSearch);
    Expect(r.Next(10000, true, true, true, false, false), MarketboardSearchStep.TimedOut);
});
Check("Select before interacting with a nearby board", () =>
{
    var r = Start(); Expect(r.Next(1, true, false, false, true, true), MarketboardSearchStep.SelectBoard);
    Expect(r.Next(2, true, false, false, true, true), MarketboardSearchStep.InteractWithBoard);
});
Check("Board interaction is throttled and retried", () =>
{
    var r = Start(); r.Next(1, true, false, false, true, true); r.Next(2, true, false, false, true, true);
    Expect(r.Next(2501, true, false, false, true, true), MarketboardSearchStep.Wait);
    Expect(r.Next(2502, true, false, false, true, true), MarketboardSearchStep.SelectBoard);
    Expect(r.Next(2503, true, false, false, true, true), MarketboardSearchStep.InteractWithBoard);
});
Check("Opening only searches after the search window is ready and settled", () =>
{
    var r = Start(); r.Next(1, true, false, false, true, true); r.Next(2, true, false, false, true, true);
    Expect(r.Next(3, true, false, true, false, false), MarketboardSearchStep.Wait); True(r.Pending);
    Expect(r.Next(3 + S, true, false, true, false, false), MarketboardSearchStep.FillSearch); True(!r.Pending);
});
Check("Opening times out and cannot search afterward", () =>
{
    var r = Start(); Expect(r.Next(10000, true, false, false, false, false), MarketboardSearchStep.TimedOut);
    Expect(r.Next(10001, true, false, true, false, false), MarketboardSearchStep.Idle);
});
Check("Context change cancels before search even if a window is ready", () =>
{
    var r = Start(); Expect(r.Next(1, false, true, true, true, true), MarketboardSearchStep.Cancelled); True(!r.Pending);
});
Check("Unrelated occupied interactions are not interrupted", () =>
{
    var r = Start(); Expect(r.Next(1, true, false, false, true, false), MarketboardSearchStep.Wait);
});
Check("A disappearing board waits rather than issuing an interaction", () =>
{
    var r = Start(); r.Next(1, true, false, false, true, true);
    Expect(r.Next(2, true, false, false, false, true), MarketboardSearchStep.Wait);
});
Check("Plugin disposal cancels a pending request", () =>
{
    var r = Start(); r.Cancel(); Expect(r.Next(1, true, true, true, true, true), MarketboardSearchStep.Idle);
});
Check("Search text is capped at the game's 40-character box", () =>
{
    True(MarketboardSearchText.Limit("  Iron Ore  ") == "Iron Ore");
    var exact = new string('a', 40);
    True(MarketboardSearchText.Limit(exact) == exact);
    True(MarketboardSearchText.Limit(new string('b', 55)).Length == 40);
    True(MarketboardSearchText.Limit(new string('c', 39) + " Dye") == new string('c', 39));
    True(MarketboardSearchText.Limit(new string('d', 39) + "\U0001F600x").Length == 39);
});
Check("Localized board names ignore display capitalization", () =>
{
    True(MarketboardObject.Matches(0, "Market Board", "market board"));
    True(MarketboardObject.Matches(0, "TABLEAU DES VENTES", "tableau des ventes"));
});
Check("Known board object IDs work independently of language", () =>
{
    foreach (var id in new uint[] { 2000073, 2000402, 2000440, 2000442, 2010285 })
        True(MarketboardObject.Matches(id, "", ""));
});
Check("Non-marketboard objects are rejected", () =>
{
    True(!MarketboardObject.Matches(2000401, "Summoning Bell", "market board"));
    True(!MarketboardObject.Matches(0, "", ""));
});
Check("Ctrl-click keeps the marketboard shortcut", () =>
{
    True(IngredientClick.Resolve(true, false, false) == IngredientClickAction.MarketboardSearch);
});
Check("Shift and Ctrl+Shift still copy names", () =>
{
    True(IngredientClick.Resolve(false, true, false) == IngredientClickAction.CopyName);
    True(IngredientClick.Resolve(true, true, false) == IngredientClickAction.CopyName);
});
Check("Plain and Alt-modified clicks retain copying", () =>
{
    True(IngredientClick.Resolve(false, false, false) == IngredientClickAction.CopyName);
    True(IngredientClick.Resolve(true, false, true) == IngredientClickAction.CopyName);
});
Check("List command accepts hyphens and full names with spaces", () =>
{
    True(ListNameCommand.GetListName("retainer-main") == "retainer-main");
    True(ListNameCommand.GetListName("  Retainer Main  ") == "Retainer Main");
    True(ListNameCommand.GetListName("\"Retainer Main\"") == "Retainer Main");
});
Check("Existing Artisan commands keep precedence", () =>
{
    foreach (var args in new[] { "", "  ", "lists", "lists 123 start", "MACROS 12", "endurance start", "settings", "automode", "builder", "workshop", "workshops", "sim" })
        True(ListNameCommand.GetListName(args) == null);
    True(ListNameCommand.GetListName("\"lists\"") == "lists");
});
Check("List names match exactly ignoring case and detect ambiguity", () =>
{
    var names = new[] { "Retainer-Main", "retainer-main", "retainer-main-extra" };
    True(names.Count(x => ListNameCommand.Matches(x, "RETAINER-MAIN")) == 2);
    True(!ListNameCommand.Matches("retainer-main", "retainer"));
});
Check("Upstream repeat command wins unless the list name is quoted", () =>
{
    foreach (var command in new[] { "repeat", "repeat start", "repeat stop", "REPEAT start" })
        True(ListNameCommand.GetListName(command) == null);
    True(ListNameCommand.GetListName("\"repeat\"") == "repeat");
});
Console.WriteLine($"{passed} checks passed.");
