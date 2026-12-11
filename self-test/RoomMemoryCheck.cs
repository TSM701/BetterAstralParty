using BetterAstralParty;

// Remember Room Settings (issue #23, 2026-12-10): a fresh instance takes the saved choices and is never saved from, only choices
// the session showed overwrite saved ones, Reset All Settings stays cleared, and a hand-edited entry restores nothing odd.
static class RoomMemoryCheck
{
    internal static void Run()
    {
        void Check(bool value, string name) { if (!value) throw new Exception("Room memory regression: " + name); }

        var fresh = RoomChoices.None with { Password = "" };
        Check(RoomMemoryPlan.Fresh(fresh) && RoomMemoryPlan.Fresh(RoomChoices.None), "an untouched instance is fresh");
        Check(!RoomMemoryPlan.Fresh(fresh with { Think = 1 }) && !RoomMemoryPlan.Fresh(fresh with { Password = "12" }), "one shown choice or a password is not fresh");

        var full = new RoomChoices(82017, 1, 0, 2, 0, 3, "1234");
        const string text = "map=82017;think=1;speed=0;label=2;upgrade=0;difficulty=3;pw=1234";
        Check(RoomMemoryPlan.Format(full) == text && RoomMemoryPlan.Parse(text) == full, "the entry round-trips in a fixed order");
        Check(RoomMemoryPlan.Parse("pw=") == RoomChoices.None with { Password = "" } && RoomMemoryPlan.Format(RoomChoices.None with { Password = "" }) == "pw=",
            "a public room's empty password is kept");
        Check(RoomMemoryPlan.Parse("") == RoomChoices.None && RoomMemoryPlan.Parse(null) == RoomChoices.None, "nothing saved restores nothing");
        foreach (var bad in new[] { "map=-1", "map=+5", "map= 5", "map=10000000", "think=100", "map=", "pw=1234567", "pw=12a4", "pw=١٢", "map=1;map=2",
            "color=1", "map=1;", "map", "map=82017;pw=1234;x", "think=1;pw=0000;speed=999" })
            Check(RoomMemoryPlan.Parse(bad) == RoomChoices.None, "a malformed entry restores nothing: " + bad);
        Check(RoomMemoryPlan.Format(full with { Map = -5, Think = 100, Password = "12345678" }) == "speed=0;label=2;upgrade=0;difficulty=3",
            "a value the game should never hold is left out rather than voiding the rest");

        // Only choices the session showed (their flag set) overwrite the saved ones.
        var saved = RoomMemoryPlan.Format(full);
        var shown = fresh with { Map = 82014, Difficulty = 1 };
        Check(RoomMemoryPlan.Save(saved, fresh, shown) == "map=82014;think=1;speed=0;label=2;upgrade=0;difficulty=1;pw=", "shown choices and the password replace saved ones, the rest stay");
        Check(RoomMemoryPlan.Save(saved, shown, shown) == null, "nothing changed, nothing saved");
        Check(RoomMemoryPlan.Save("", shown, shown) == null, "Reset All Settings is not undone by the next look");
        Check(RoomMemoryPlan.Save(saved, fresh, fresh with { Password = "1234" }) == null, "a change that matches the entry writes nothing");
        Check(RoomMemoryPlan.Save(null, fresh, shown with { Password = "77" }) == "map=82014;difficulty=1;pw=77", "a first save holds only what was shown");

        Check(RoomMemoryPlan.Names(full) == "map,think,speed,label,upgrade,difficulty,pw" && !RoomMemoryPlan.Names(full).Contains("1234")
            && RoomMemoryPlan.Names(RoomChoices.None) == "none", "the log names fields, never values");
        Check(RoomMemoryPlan.Password("") && RoomMemoryPlan.Password("123456") && !RoomMemoryPlan.Password("1234567") && !RoomMemoryPlan.Password(null),
            "the password takes what the game's input takes: up to six digits");
    }
}
