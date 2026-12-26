using BetterAstralParty;

// The move of a character's PvE level bonuses, which the game holds only as text (2026-12-24, a player's report).
static class LevelMoveCheck
{
    internal static void Run()
    {
        void Check(bool value, string name) { if (!value) throw new Exception("Level move regression: " + name); }
        Check(LevelMovePlan.Parse("达到1星时防御力+1、移动速度+1") == (1, 1) && LevelMovePlan.Parse("达到3星时攻击力+1、移动速度+2") == (3, 2)
            && LevelMovePlan.Parse("达到2星时移动速度+1、生命值上限+1") == (2, 1), "a bonus with movement gives its star and number");
        Check(LevelMovePlan.Parse("达到1星时攻击力+1") == null && LevelMovePlan.Parse("获得2次强化筹码重选次数") == null
            && LevelMovePlan.Parse("额外使目标4格内的所有怪物下次移动速度[color=#FF4646]-3[/color]。") == null, "any other text gives none");
        var lines = new List<(int, int, int)> { (2, 1, 1), (4, 3, 1) }; // Character 307
        Check(LevelMovePlan.Sum(lines, 6, 0) == 0 && LevelMovePlan.Sum(lines, 6, 1) == 1 && LevelMovePlan.Sum(lines, 6, 2) == 1 && LevelMovePlan.Sum(lines, 6, 3) == 2, "each star level adds its own");
        Check(LevelMovePlan.Sum(lines, 1, 3) == 0 && LevelMovePlan.Sum(lines, 3, 3) == 1, "a level not reached adds none");
    }
}
