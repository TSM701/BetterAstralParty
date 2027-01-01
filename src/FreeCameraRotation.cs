using Cinemachine;
using UnityEngine;

namespace BetterAstralParty;

// 자유 시점 회전 / Free Camera Rotation (Experimental, default OFF; user-chosen 2026-12-15, design and drafts in
// .agents/skills/bap-guide/references/records/design-history.md, Field rotation): a wheel-button drag that starts where the wheel would zoom the field turns
// the owned free view (FieldFreeCamera) about its anchor, left and right without limit (yaw about the world's up) and up and down (pitch about the
// game's view's right axis) from 10 degrees above the horizon to straight down, never lower than the land tiles allow, and the
// angle stays after release. Dragging right carries the board's near side right, dragging down looks further down. The
// anchor's rotation carries the follow offset, the owned transposer binding in the anchor's space (LockToTarget) instead of
// the world's, and the camera turns by the same rotation, so the wheel zoom's offset and its checks stay as they are. Leaving
// the free view destroys its camera and the turn with it; turning the setting OFF, PvP and the breaker put the game's angle
// back, and so does the turn bar's "회전 시점 초기화" (FreeCameraResetUi) without leaving the free view. The game uses the wheel
// button only for FairyGUI's UI events: a draggable under the press (a hand card) starts its own native drag, so FieldZoomUi
// leaves that press alone.
internal static class FreeCameraRotation
{
    internal const string Feature = "FreeCameraRotation";
    // Degrees a pixel of drag (drafted for the peek at 0.12, user-approved 2026-12-15). Flattest and steepest look-down angles,
    // and how far above the land tiles' top the camera stays when it tilts down.
    private const float Sensitivity = .12f, Flattest = 10f, Steepest = 89f, Clearance = 20f, ResetSeconds = .4f;
    // ClipStage: room above the land tiles for what stands on them.
    private const float Headroom = 150f;
    private static float _yaw, _pitch, _minPitch, _maxPitch, _resetYaw, _resetPitch, _resetAt = -1f, _near, _boardAt;
    private static bool _clipped;
    private static Quaternion _base;
    private static Vector3 _right;
    private static Vector2 _last;
    private static IntPtr _camera, _logicClass, _landClass;
    private static Bounds? _board;
    private static int _frame;
    private static GameObject? _anchor;
    private static CinemachineTransposer? _body;
    private static bool _turned, _dragging, _pondGirl;

    // Standees face the camera (draft B, user-chosen 2026-12-15): the game turns each character's first child to its own
    // camera only as it moves (Character.UpdateTransform: LookAt along vCamera's forward and up), so under a turn the players
    // and monsters kept the game's angle (dev.13, user-reported), and so did the girl on Magic Academy's pond (map 82017), whom the
    // game builds apart from them and turns the same way once (MapGimmickManager017.ShowCheongsam; user-reported on dev.15). While turned, each turns by the
    // view's rotation about its own place; the game's own turn of it wins whenever it changes it, and it is given back when the
    // turn ends.
    private sealed class Standee { internal Transform Transform = null!; internal Quaternion Native, Applied; }
    private static readonly Dictionary<IntPtr, Standee> Standees = new();
    private static readonly List<Transform> Characters = new();

    internal static bool Enabled => Plugin.FreeCameraRotation.Value && Compatibility.Allowed(Feature) && !PvpSafety.Suspended;

    // FieldZoomUi, as the wheel button goes down: `allowed` where the wheel would zoom the field, `draggable` over something
    // whose own drag the press starts. The drag lasts until the button is released.
    internal static void Press(bool allowed, bool draggable)
    {
        _dragging = allowed && !draggable;
        Plugin.Diagnostics.State("freeCameraRotation.press", _dragging ? "taken" : allowed ? "draggable" : "input-owned");
    }

    // FieldZoomUi, each frame the field takes input: true while a drag wants the owned free view, which FieldZoomUi enters when
    // it is absent.
    internal static bool Drag(bool allowed)
    {
        if (!allowed || !Enabled || !Input.GetMouseButton(2)) _dragging = false;
        return _dragging;
    }

    // Each frame the owned free view holds the field.
    internal static void Tick(GameObject anchor, CinemachineVirtualCamera camera)
    {
        if (!Compatibility.Allowed(Feature)) return;
        try { Update(anchor, camera); }
        catch (Exception ex) { Compatibility.Block(Feature, ex, () => Clear("breaker")); }
    }

    private static void Update(GameObject anchor, CinemachineVirtualCamera camera)
    {
        // A view just entered keeps the drag that entered it (dev.16 dropped it here, so the first drag only entered).
        if (camera.Pointer != _camera) { if (_camera != IntPtr.Zero) Clear("new free view"); _camera = camera.Pointer; }
        Vector2 mouse = Input.mousePosition;
        // After frames without this tick (the view entered late, the game's camera in between) the turn goes on from the pointer.
        if (Time.frameCount != _frame + 1) _last = mouse;
        _frame = Time.frameCount;
        float dx = mouse.x - _last.x, dy = mouse.y - _last.y;
        _last = mouse;
        if (!Enabled) { Clear("off"); _camera = camera.Pointer; return; }
        if (_dragging && Input.GetMouseButton(2))
        {
            if ((dx != 0 || dy != 0) && float.IsFinite(dx) && float.IsFinite(dy))
            {
                if (!_turned) Start(anchor, camera);
                _resetAt = -1;
                _yaw = (_yaw + dx * Sensitivity) % 360f;
                _pitch = Math.Clamp(_pitch - dy * Sensitivity, _minPitch, _maxPitch);
                FieldFreeCamera.Touched();
            }
        }
        else if (_dragging)
        {
            _dragging = false;
            Plugin.Diagnostics.State("freeCameraRotation", FormattableString.Invariant($"yaw={_yaw:F0}; pitch={_pitch:F0}; range={_minPitch:F0}..{_maxPitch:F0}; standees={Characters.Count}; pondGirl={_pondGirl}"));
        }
        if (!_turned) return;
        if (_resetAt >= 0)
        {
            var t = Math.Clamp((Time.unscaledTime - _resetAt) / ResetSeconds, 0f, 1f);
            var left = 1 - t * t * (3 - 2 * t);
            _yaw = _resetYaw * left; _pitch = _resetPitch * left;
            if (t >= 1) { _resetAt = -1; _yaw = _pitch = 0; }
        }
        // Tilted down, the camera stays above the land tiles at this zoom.
        if (_pitch < 0 && Board() is { } board)
            _pitch = Math.Max(_pitch, LowestPitch(anchor.transform.position.y, board.max.y + Clearance));
        var rotation = Rotation;
        anchor.transform.rotation = rotation;
        camera.transform.rotation = rotation * _base;
        if (Turning) Face(rotation); else Release();
        ClipStage(camera);
    }

    private static void Start(GameObject anchor, CinemachineVirtualCamera camera)
    {
        _body = camera.GetCinemachineComponent(CinemachineCore.Stage.Body)?.TryCast<CinemachineTransposer>()
            ?? throw new InvalidOperationException("Owned free view has no transposer");
        _body.m_BindingMode = CinemachineTransposer.BindingMode.LockToTarget;
        _body.m_PitchDamping = _body.m_YawDamping = _body.m_RollDamping = 0f;
        _base = camera.transform.rotation;
        _right = _base * Vector3.right;
        // How far down the game's view looks, and so how far it can tilt either way.
        var forward = _base * Vector3.forward;
        var look = (float)(Math.Asin(Math.Clamp(-forward.y, -1f, 1f)) * 180 / Math.PI);
        _maxPitch = Math.Max(0f, Steepest - look);
        _minPitch = Math.Min(0f, Flattest - look);
        _yaw = _pitch = 0;
        _anchor = anchor;
        _turned = true;
    }

    // The lowest pitch at which the camera, at this zoom's offset, stays at `floor` or above. The offset's height is linear in
    // the pitch's cosine and sine, so two rotations give it, and a bisection finds the edge.
    private static float LowestPitch(float anchorY, float floor)
    {
        var offset = _body!.m_FollowOffset;
        float a = offset.y, b = (Quaternion.AngleAxis(90, _right) * offset).y, c = floor - anchorY;
        bool Above(float degrees) { var r = degrees * Math.PI / 180; return a * Math.Cos(r) + b * Math.Sin(r) >= c; }
        if (Above(_minPitch)) return _minPitch;
        if (!Above(0)) return 0;
        float low = _minPitch, high = 0;
        for (var i = 0; i < 16; i++) { var mid = (low + high) / 2; if (Above(mid)) high = mid; else low = mid; }
        return high;
    }

    // The yaw about the world's up after the pitch about the game's view's right: the whole rig turns about the anchor.
    private static Quaternion Rotation => Quaternion.AngleAxis(_yaw, Vector3.up) * Quaternion.AngleAxis(_pitch, _right);

    // FreeCameraResetUi: the game's angle back over ResetSeconds, the shorter way round, keeping the free view's place and zoom.
    internal static void Reset()
    {
        if (!_turned) return;
        _resetYaw = UnityMath.DeltaAngle(0, _yaw); _resetPitch = _pitch; _resetAt = Time.unscaledTime;
        Plugin.Diagnostics.Write(FormattableString.Invariant($"freeCameraRotation reset from yaw={_resetYaw:F0}; pitch={_resetPitch:F0}"));
    }

    // The view's turn from the game's angle, for what keeps its screen pose under it (FieldDiceUi).
    internal static bool Turning => _turned && (_yaw != 0 || _pitch != 0);
    internal static Quaternion Turn => Rotation;

    // The follow offset as the turned view applies it, for the wheel's field fit (FieldZoomUi).
    internal static Vector3 Rotated(Vector3 offset) => Turning ? Rotation * offset : offset;

    // A pan's world move, from the native free camera's axes to the turned view's: the yaw only, since a pan stays level.
    internal static Vector3 Turned(Vector3 delta) => _turned && _yaw != 0 ? Quaternion.AngleAxis(_yaw, Vector3.up) * delta : delta;

    private static RuntimeObject? Players()
    {
        if (_logicClass == IntPtr.Zero) _logicClass = RuntimeObject.FindClass("GameLogic", "GameLogicManager");
        return RuntimeObject.StaticField(_logicClass, "_inst")?.Get("battle")?.Field("PlayerDatas");
    }

    // Each character's first child, the model the game turns to its camera.
    private static void CollectCharacters()
    {
        Characters.Clear();
        if (Players() is { } players)
            for (int i = 0, count = players.Get<int>("Count"); i < count; i++)
                if (players.Call("get_Item", i)?.Field("CharacterInst") is { } character
                    && new Component(character.Pointer) is var unit && unit && unit.transform.childCount > 0)
                    Characters.Add(unit.transform.GetChild(0));
        if (_landClass == IntPtr.Zero) _landClass = RuntimeObject.FindClass("Core.Unit", "LandManager");
        _pondGirl = false;
        if (RuntimeObject.StaticField(_landClass, "_inst")?.Field("MapGimmickManager") is { TypeName: "MapGimmickManager017" } gimmick
            && gimmick.Field("_CheongsamGirl") is { } figure && new GameObject(figure.Pointer) is var girl && girl && girl.transform.childCount > 0)
        {
            Characters.Add(girl.transform.GetChild(0));
            _pondGirl = true;
        }
    }

    private static void Face(Quaternion turn)
    {
        CollectCharacters();
        foreach (var character in Characters) TurnStandee(character, turn);
    }

    private static void TurnStandee(Transform transform, Quaternion turn)
    {
        if (!Standees.TryGetValue(transform.Pointer, out var standee))
            Standees[transform.Pointer] = standee = new Standee { Transform = transform, Native = transform.rotation, Applied = transform.rotation };
        var rotation = transform.rotation;
        if (Quaternion.Angle(rotation, standee.Applied) > .01f) standee.Native = rotation;
        standee.Applied = turn * standee.Native;
        if (Quaternion.Angle(rotation, standee.Applied) > .01f) transform.rotation = standee.Applied;
    }

    // A fight's stage stands about 1000 above the board (logged 990 to 1018) on the terrain's own layer. Tilted down and zoomed
    // far out, the view in a Fight PiP fight, which keeps the field on, showed the stage's backdrop over the whole board
    // (user-reported on dev.15, captured on dev.16; by the zoom's reach the view was then above the stage, which no log line
    // caught). While a PIP shows the stage, the view's near plane stops Headroom above the land tiles, so nothing between is
    // drawn; the player's angle and zoom stay.
    private static void ClipStage(CinemachineVirtualCamera camera)
    {
        var near = 0f;
        if (Turning && FightPip.Picture != null && Board() is { } board)
        {
            Vector3 min = board.min, max = board.max, place = camera.transform.position, forward = camera.transform.forward;
            near = (float)FieldZoomGeometry.NearestDepth(new(min.x, min.y, min.z), new(max.x, max.y, max.z),
                new(place.x, place.y, place.z), new(forward.x, forward.y, forward.z)) - Headroom;
        }
        if (near <= _near && _near == 0) return;
        var lens = camera.m_Lens;
        if (_near == 0) _near = lens.NearClipPlane;
        var raised = near > _near;
        lens.NearClipPlane = raised ? near : _near;
        camera.m_Lens = lens;
        Plugin.Diagnostics.State("freeCameraRotation.stageClip", raised ? "on" : "off");
        if (raised && !_clipped) Plugin.Diagnostics.Write(FormattableString.Invariant(
            $"freeCameraRotation stageClip; cameraY={camera.transform.position.y:F0}; near={near:F0}; gameNear={_near:F1}; pitch={_pitch:F0}"));
        _clipped = raised;
        if (!raised) _near = 0;
    }

    // The near plane without ClipStage, for the wheel's field fit: the raised one refused to zoom in.
    internal static float Near(float rendered) => _near > 0 ? _near : rendered;

    // The land tiles' bounds, read again each second: every tile's renderer is asked.
    private static Bounds? Board()
    {
        if (Time.unscaledTime >= _boardAt)
        {
            _boardAt = Time.unscaledTime + 1;
            _board = FieldZoomUi.TryPanBounds(out var bounds) ? bounds : null;
        }
        return _board;
    }

    private static void Release()
    {
        foreach (var standee in Standees.Values)
            try { if (standee.Transform && Quaternion.Angle(standee.Transform.rotation, standee.Applied) <= .01f) standee.Transform.rotation = standee.Native; }
            catch { } // A destroyed scene object needs no restore.
        Standees.Clear();
    }

    // The game's angle back: standees, and the anchor and camera of a free view that stays (setting OFF, PvP, the breaker);
    // with the anchor unturned the transposer's anchor-space offset is the world-space one again. A turn cleared for another
    // reason than the setting says so with its callers, for a view that looked reset during play (user-reported on dev.15).
    internal static void Clear(string reason)
    {
        if (_turned && reason != "off")
        {
            var callers = string.Join(" < ", new System.Diagnostics.StackTrace(1, false).GetFrames().Take(4)
                .Select(frame => frame.GetMethod() is { } method ? method.DeclaringType?.Name + "." + method.Name : "?"));
            Plugin.Diagnostics.Write(FormattableString.Invariant($"freeCameraRotation cleared; reason={reason}; yaw={_yaw:F0}; pitch={_pitch:F0}; from={callers}"));
        }
        Release();
        try
        {
            if (_turned && _anchor && _camera != IntPtr.Zero && new CinemachineVirtualCamera(_camera) is var camera && camera)
            {
                _anchor!.transform.rotation = Quaternion.identity;
                camera.transform.rotation = _base;
                if (_near > 0) { var lens = camera.m_Lens; lens.NearClipPlane = _near; camera.m_Lens = lens; }
            }
        }
        catch { } // A free view torn down with its scene needs no restore.
        _camera = IntPtr.Zero; _anchor = null; _body = null; _board = null; _turned = _dragging = _clipped = false;
        _yaw = _pitch = _near = _boardAt = 0; _resetAt = -1;
    }
}
