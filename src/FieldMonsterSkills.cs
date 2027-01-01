using UnityEngine;

namespace BetterAstralParty;

// A snapshot is current at spawn/reconnect only. RoundStart refreshes players but omits monsters.
internal static partial class FieldMonsterSkills
{
    private sealed class Skill(int id, int total, int name, int description)
    {
        internal readonly int Id = id, Name = name, Description = description;
        internal int Total = total;
        internal int CastRound = -1;
        private int _ready;
        internal int Left(int round) => Math.Max(0, _ready - round);
        internal void UpdateCooldown(int round, int left)
        {
            if (left < 0 || left > int.MaxValue - round) return;
            // Older replays can use a longer cooldown than today's table.
            Total = Math.Max(Total, left);
            _ready = round + left;
        }
    }

    private sealed class Monster(IntPtr owner, RuntimeObject hero, int kind, int primary, List<Skill> skills)
    {
        internal readonly IntPtr Owner = owner;
        internal readonly RuntimeObject Hero = hero;
        internal readonly int Kind = kind, Primary = primary;
        internal readonly List<Skill> Skills = skills;
        internal int? LastNative;

        internal void ObservePrimary(RuntimeObject player, bool baseline = false)
        {
            // Read adds the primary first, unless it has no visible clock.
            if (Skills.Count == 0 || Skills[0].Id != Primary) return;
            var current = NativeLeft(player);
            if (!baseline && current is > 0 && current != LastNative) Skills[0].UpdateCooldown(_round, current.Value);
            LastNative = current;
        }

        internal void Snapshot(RuntimeObject map, int round, int cast = 0)
        {
            foreach (var skill in Skills)
            {
                var left = map.Result<bool, int>("ContainsKey", skill.Id) ? map.Result<int, int>("get_Item", skill.Id) : 0;
                skill.UpdateCooldown(round, left);
                if (skill.Id == cast) skill.CastRound = round;
                if (skill.Id == Primary) LastNative = left;
            }
        }
    }

    private const string Feature = "MonsterSkills";
    private static readonly Dictionary<long, Monster> Monsters = new();
    private static RuntimeObject? _room, _battle, _queue, _replay, _frames, _lastMessage, _roster;
    private static IntPtr _config;
    private static int _difficulty, _frame, _round, _rosterVersion;
    private static float _checkAt;

    private static RuntimeObject? Item(string table, int id)
    {
        var rows = RuntimeObject.StaticCall(_config, table)?.Get("InfoDict");
        return rows != null && rows.Result<bool, int>("ContainsKey", id) ? rows.Call("get_Item", id) : null;
    }

    private static Monster Read(IntPtr owner, RuntimeObject hero, int kind)
    {
        var skills = new List<Skill>();
        var info = Item("get_Monster", kind);
        var primary = info?.Get<int>("ActiveSkill") ?? 0;
        var rows = info?.Get("MonsterAttributeConfigure")?.Get("MonsterAttributeConfigureItems");
        RuntimeObject? extra = null;
        for (int i = 0, count = rows?.Get<int>("Count") ?? 0; i < count; i++)
        {
            var row = rows!.Call("get_Item", i)!;
            if (row.Get<int>("Index") != _difficulty) continue;
            primary = row.Get<int>("PveActiveSkill");
            extra = row.Get("PveActiveSkillExtra");
            break;
        }
        Add(primary);
        for (int i = 0, count = extra?.Get<int>("Count") ?? 0; i < count; i++) Add(extra!.Result<int, int>("get_Item", i));
        var monster = new Monster(owner, hero, kind, primary, skills);
        monster.Snapshot(hero.Get("SkillCds")!, _round);
        return monster;

        void Add(int id)
        {
            if (id <= 0 || Item("get_Skill", id) is not { } row || !row.Get<bool>("IsShow")
                || row.Get<int>("SkillType") != 1 || row.Get<int>("Round") is not > 0) return;
            skills.Add(new Skill(id, row.Get<int>("Round"), row.Get<int>("NameID"), row.Get<int>("DescID")));
        }
    }

    // The game's turn jump rebuilds the room from its snapshot. Date the roster before any display gate.
    private static void CaptureRoster()
    {
        var list = _room!.Field("Monsters");
        if (list == null) return;
        var version = list.Field<int>("_version");
        if (_roster?.Pointer == list.Pointer && version == _rosterVersion) return;
        _roster = list;
        _rosterVersion = version;
        var present = new HashSet<long>();
        for (int i = 0, count = list.Get<int>("Count"); i < count; i++)
        {
            var owner = list.Call("get_Item", i);
            if (Find(owner, register: true) != null) present.Add(owner!.Get<long>("Id"));
        }
        if (present.Count < Monsters.Count)
            foreach (var id in Monsters.Keys.Where(id => !present.Contains(id)).ToArray()) Monsters.Remove(id);
    }

    private static Monster? Find(RuntimeObject? owner, bool register = false)
    {
        if (owner?.Get("Hero") is not { } hero) return null;
        var id = owner.Get<long>("Id");
        Monsters.TryGetValue(id, out var monster);
        if (!register && monster?.Owner != owner.Pointer) return null;
        var kind = hero.Get<int>("HeroId");
        if (monster == null || monster.Owner != owner.Pointer || monster.Hero.Pointer != hero.Pointer || monster.Kind != kind)
            Monsters[id] = monster = Read(owner.Pointer, hero, kind);
        return monster;
    }

    // Only actions the client has already presented. Never advance a reader or invoke a callback.
    private static void Presented(int cmd, RuntimeObject bytes, int start, int size)
    {
        if (start is not (0 or 35) || size is <= 0 or > 65536 || start + size > bytes.Get<int>("Length")) return;
        var type = cmd switch
        {
            5056 => "UseEffectCardS2C", 1040 => "UpdateHeroAttrS2C",
            1015 => "RoundStartS2C", 1018 => "MonsterRefreshS2C", _ => null
        };
        if (type == null) return;
        var parser = RuntimeObject.StaticCall(RuntimeObject.FindClass("party.protocol", type), "get_Parser")!;
        var action = parser.Call("ParseFrom", bytes, start, size)!;
        if (cmd == 1015) { _round = action.Get<int>("Round"); return; }
        if (cmd == 1018)
        {
            // A replay may already have spawned this monster after the restored turn and before our first poll.
            if (action.Get<bool>("IsHide") || action.Get("Monster") is not { } spawn) return;
            CaptureRoster();
            if (Monsters.TryGetValue(spawn.Get<long>("Id"), out var entry) && spawn.Get("Hero") is { } hero
                && entry.Kind == hero.Get<int>("HeroId")) entry.Snapshot(hero.Get("SkillCds")!, _round);
            return;
        }
        var cause = cmd == 1040 ? action.Get("Cause") : null;
        if (cmd == 1040 ? cause?.Get<int>("S") != 1 : !action.Get<bool>("UseSkill")) return;
        CaptureRoster();
        if (_battle?.Call("GetPlayerDataById", action.Get<long>("PlayerId")) is not { } player
            || player.Get<int>("characterType") != 2 || Find(player.Field("player")) is not { } monster) return;
        if (cmd == 5056)
        {
            // The full map covers visible skills even when the cast has no clock of its own.
            monster.Snapshot(action.Get("SkillCds")!, _round, action.Get<int>("SkillId"));
            if (_replay == null) monster.LastNative = NativeLeft(player);
            return;
        }
        var id = cause!.Get<long>("Id");
        foreach (var skill in monster.Skills)
            if (skill.Id == id)
            {
                if (skill.Id == monster.Primary) monster.ObservePrimary(player);
                // A camera cut may finish synchronously. Its presented skill effect identifies the cast too.
                if (skill.CastRound != _round && skill.Left(_round) == 0) skill.UpdateCooldown(_round, skill.Total);
                skill.CastRound = _round;
                return;
            }
    }

    private static int? NativeLeft(RuntimeObject player) => player.Get("Property")?.Field("activeSkillCD")?.Get<int>("Value");

    private static void Observe()
    {
        if (_replay != null)
        {
            var index = _replay.Get<int>("CurrentFrameIndex");
            if (index < 0 || _frames == null) return;
            // PlayAsync sets CurrentFrameIndex before injection. Stop strictly before it.
            for (; _frame < index; _frame++)
            {
                var frame = _frames.Call("get_Item", _frame)!;
                var cmd = frame.Get<int>("CmdId");
                if (cmd is 5056 or 1015 or 1018 && frame.Get("Payload") is { } payload)
                    Presented(cmd, payload, 0, frame.Get<int>("PayloadLength"));
            }
            return;
        }
        if (_queue == null || _queue.Get<int>("Count") == 0) { _lastMessage = null; return; }
        var head = _queue.CallPointer("get_Item", 0);
        if (head == _lastMessage?.Pointer) return;
        var msg = _queue.Call("get_Item", 0)!;
        if (msg.Pointer != head) return;
        var command = msg.Get<int>("CMDID");
        if (command is 5056 or 1040 && msg.Get<int>("errId") == 0 && msg.Get("PARAM") is { } buffer)
        {
            // ProcessNextPushRPCMsg retains the head while awaiting the animation. ReadObject has finished.
            var length = buffer.Field<int>("byteLen");
            if (length != buffer.Get<int>("readerIndex")) return;
            var size = msg.Get("frame")!.Field<int>("LENGTH");
            _round = _room!.Get<int>("Round");
            Presented(command, buffer.Field("data")!, length - size, size);
        }
        _lastMessage = msg;
    }

    internal static void Tick()
    {
        if (!Compatibility.Allowed(Feature)) return;
        try
        {
            if (Time.unscaledTime >= _checkAt)
            {
                _checkAt = Time.unscaledTime + .2f;
                var type = RuntimeObject.FindClass("GameLogic", "GameLogicManager");
                var logic = type == IntPtr.Zero ? null : RuntimeObject.StaticField(type, "_inst");
                var room = logic?.Get("room")?.Get("curRoomInfo");
                if (!VisibleCombatAdvisor.IsPve(room?.Field("info")?.Get<int>("MapType") ?? 0))
                { if (_room != null) Clear(true); return; }
                var session = logic!.Get("replay")?.Get("Session");
                var replay = session?.Get("CurrentPlayer");
                if (session?.Get<bool>("IsReplay") == true && replay == null) { Clear(true); return; }
                var round = room!.Get<int>("Round");
                if (room.Pointer != _room?.Pointer || replay?.Pointer != _replay?.Pointer || round < _round)
                {
                    Clear(true);
                    _checkAt = Time.unscaledTime + .2f;
                    _config = RuntimeObject.FindClass("", "StaticConfigure");
                    _room = room;
                    _difficulty = room.Get<int>("Difficulty");
                    _replay = replay;
                    if (replay != null)
                    {
                        _frames = session!.Get("CurrentPackage")?.Field("Frames");
                        // PlayAsync subtracts the actual turn start from the package count, even after a seek.
                        _frame = Math.Max(0, (_frames?.Get<int>("Count") ?? 0) - replay.Get<int>("TotalFrameCount"));
                        _round = Math.Max(1, room.Field("info")!.Get<int>("Round"));
                    }
                    else _queue = RuntimeObject.StaticField(RuntimeObject.FindClass("Core.Net", "NetManager"), "_inst")
                        ?.Field("RPC")?.Field("_OnPushRPCMsg");
                }
                _battle = logic.Get("battle");
                if (_replay == null) _round = round;
                CaptureRoster();
            }
            if (_room != null) Observe();
        }
        catch (Exception ex) { Fail(ex); }
    }

    private static void Fail(Exception ex) => Compatibility.Block(Feature, ex, () => Clear(true));
}
