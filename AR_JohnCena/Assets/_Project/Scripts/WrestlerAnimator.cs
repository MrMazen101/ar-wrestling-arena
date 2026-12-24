using UnityEngine;

/// <summary>
/// Animates NILE FALCON, an original 3D wrestler. A move is a list of poses.
/// The script blends from one pose to the next, like key frames in an animation film.
/// </summary>
public class WrestlerAnimator : MonoBehaviour
{
    public enum Move { Landing, Flex, VictoryJump, Backflip, FistPump, Run, Dive }

    /// <summary>One key frame. Every Vector3 holds the rotation of one joint in degrees.</summary>
    private struct Pose
    {
        public float time;                  // seconds needed to reach this pose
        public Vector3 body, spine, head, armL, elbowL, armR, elbowR, legL, kneeL, legR, kneeR;
        public Vector2 place;               // position on the ring floor
        public float jump;                  // height of the feet above the floor
        public float hips;                  // height of the hips, used only when freeHips is 1
        public float freeHips;              // 0 = feet stay on the floor, 1 = flying or lying down
    }

    [Header("Joints")]
    public Transform hips;
    public Transform spine, head, armL, elbowL, armR, elbowR, legL, kneeL, legR, kneeR, footL, footR;

    [Header("Other scripts")]
    public ArenaInteraction arenaInteraction;
    public CrowdController crowdController;

    public float pauseBetweenMoves = 1.1f;

    /// <summary>The move that is playing now.</summary>
    public Move CurrentMove { get; private set; }
    public bool IsMoving { get; private set; }

    private const float StandingHips = 0.95f;
    private Pose[] poses;
    private Pose from, now;
    private int poseIndex;
    private float poseTime;
    private float idleTime;
    private int nextMove;

    // He jumps into the ring every time he is switched on.
    private void OnEnable()
    {
        nextMove = 0;
        now = Stand();
        now.hips = 5f;
        now.freeHips = 1f;
        Play(Move.Landing);
        Apply(now);
    }

    /// <summary>Starts one move from the current pose.</summary>
    public void Play(Move move)
    {
        CurrentMove = move;
        poses = GetPoses(move);
        from = now;
        poseIndex = 0;
        poseTime = 0f;
        IsMoving = true;
        crowdController.React(move == Move.Flex ? 0.7f : 1f);
    }

    /// <summary>Used by the ACTION button and by tapping him: the next move of the show.</summary>
    public void PlayNext()
    {
        Move[] show = { Move.Backflip, Move.Flex, Move.VictoryJump, Move.Run, Move.Dive, Move.FistPump };
        Play(show[nextMove % show.Length]);
        nextMove++;
    }

    private void Update()
    {
        if (IsMoving) PlayPoses();
        else Idle();
        Apply(now);
    }

    // Blends towards the next key frame. When the last one is reached, the move is finished.
    private void PlayPoses()
    {
        poseTime += Time.deltaTime;
        Pose target = poses[poseIndex];
        float t = Mathf.Clamp01(poseTime / target.time);
        now = Blend(from, target, t * t * (3f - 2f * t));
        if (t < 1f) return;

        if (target.jump < 0f || (CurrentMove == Move.Dive && target.hips < 0.3f && target.freeHips > 0.5f && from.hips > 0.6f))
            arenaInteraction.ShakeRopes();  // a heavy landing moves the ropes
        from = target;
        from.body = RemoveFullTurns(from.body);
        now = from;
        poseTime = 0f;
        poseIndex++;
        if (poseIndex < poses.Length) return;
        IsMoving = false;
        idleTime = 0f;
    }

    // Between moves he bounces like a boxer, then starts the next move by himself.
    private void Idle()
    {
        idleTime += Time.deltaTime;
        float wave = Mathf.Sin(Time.time * 8f);
        Pose ready = Ready();
        ready.place = now.place;
        ready.jump = Mathf.Abs(wave) * 0.05f;
        ready.spine += new Vector3(0f, wave * 7f, 0f);
        ready.elbowL += new Vector3(wave * 14f, 0f, 0f);
        ready.elbowR -= new Vector3(wave * 14f, 0f, 0f);
        now = Blend(now, ready, 1f - Mathf.Exp(-9f * Time.deltaTime));
        if (idleTime > pauseBetweenMoves) PlayNext();
    }

    // Writes the pose into the joints. The feet decide the height of the hips.
    private void Apply(Pose p)
    {
        hips.localRotation = Quaternion.Euler(p.body);
        spine.localRotation = Quaternion.Euler(p.spine);
        head.localRotation = Quaternion.Euler(p.head);
        armL.localRotation = Quaternion.Euler(p.armL);
        elbowL.localRotation = Quaternion.Euler(p.elbowL);
        armR.localRotation = Quaternion.Euler(p.armR);
        elbowR.localRotation = Quaternion.Euler(p.elbowR);
        legL.localRotation = Quaternion.Euler(p.legL);
        kneeL.localRotation = Quaternion.Euler(p.kneeL);
        legR.localRotation = Quaternion.Euler(p.legR);
        kneeR.localRotation = Quaternion.Euler(p.kneeR);

        float left = transform.InverseTransformPoint(footL.position).y - hips.localPosition.y;
        float right = transform.InverseTransformPoint(footR.position).y - hips.localPosition.y;
        float standing = -Mathf.Min(left, right) + Mathf.Max(0f, p.jump);
        hips.localPosition = new Vector3(p.place.x, Mathf.Lerp(standing, p.hips, p.freeHips), p.place.y);
    }

    private static Pose Blend(Pose a, Pose b, float t)
    {
        Pose r = b;
        r.body = Vector3.LerpUnclamped(a.body, b.body, t);
        r.spine = Vector3.LerpUnclamped(a.spine, b.spine, t);
        r.head = Vector3.LerpUnclamped(a.head, b.head, t);
        r.armL = Vector3.LerpUnclamped(a.armL, b.armL, t);
        r.elbowL = Vector3.LerpUnclamped(a.elbowL, b.elbowL, t);
        r.armR = Vector3.LerpUnclamped(a.armR, b.armR, t);
        r.elbowR = Vector3.LerpUnclamped(a.elbowR, b.elbowR, t);
        r.legL = Vector3.LerpUnclamped(a.legL, b.legL, t);
        r.kneeL = Vector3.LerpUnclamped(a.kneeL, b.kneeL, t);
        r.legR = Vector3.LerpUnclamped(a.legR, b.legR, t);
        r.kneeR = Vector3.LerpUnclamped(a.kneeR, b.kneeR, t);
        r.place = Vector2.LerpUnclamped(a.place, b.place, t);
        r.jump = Mathf.LerpUnclamped(a.jump, b.jump, t);
        r.hips = Mathf.LerpUnclamped(a.hips, b.hips, t);
        r.freeHips = Mathf.LerpUnclamped(a.freeHips, b.freeHips, t);
        return r;
    }

    // 360 degrees looks the same as 0, so the next blend does not spin back.
    private static Vector3 RemoveFullTurns(Vector3 e)
    {
        return new Vector3(e.x - 360f * Mathf.Round(e.x / 360f), e.y - 360f * Mathf.Round(e.y / 360f), e.z - 360f * Mathf.Round(e.z / 360f));
    }

    private static Vector3 V(float x, float y = 0f, float z = 0f) { return new Vector3(x, y, z); }

    // ---------- Basic poses ----------

    private static Pose Stand()
    {
        return new Pose { time = 0.3f, hips = StandingHips, armL = V(0, 0, -14), armR = V(0, 0, 14), elbowL = V(-18), elbowR = V(-18), legL = V(0, 0, -7), legR = V(0, 0, 7) };
    }

    private static Pose Ready()             // boxing stance
    {
        Pose p = Stand();
        p.spine = V(10); p.head = V(-6);
        p.armL = V(-38, 0, -20); p.armR = V(-38, 0, 20); p.elbowL = V(-100); p.elbowR = V(-100);
        p.legL = V(-24, 0, -9); p.kneeL = V(36); p.legR = V(-10, 0, 11); p.kneeR = V(30);
        return p;
    }

    private static Pose Crouch(float time)
    {
        Pose p = Stand();
        p.time = time; p.spine = V(34); p.head = V(-22);
        p.armL = V(46, 0, -16); p.armR = V(46, 0, 16);
        p.legL = V(-78, 0, -10); p.kneeL = V(112); p.legR = V(-78, 0, 10); p.kneeR = V(112);
        return p;
    }

    private static Pose ArmsUp(float time)  // big V for victory
    {
        Pose p = Stand();
        p.time = time; p.spine = V(-8); p.head = V(-14);
        p.armL = V(0, 0, -150); p.armR = V(0, 0, 150); p.elbowL = V(0, 0, -8); p.elbowR = V(0, 0, 8);
        p.legL = V(0, 0, -16); p.legR = V(0, 0, 16);
        return p;
    }

    private static Pose Biceps(float time, float squeeze)
    {
        Pose p = Stand();
        p.time = time; p.spine = V(-6, 0, squeeze * 5f); p.head = V(-4, squeeze * 24f);
        p.armL = V(0, 0, -96); p.armR = V(0, 0, 96);
        p.elbowL = V(0, 0, -104 - squeeze * 16f); p.elbowR = V(0, 0, 104 - squeeze * 16f);
        p.legL = V(-8, 0, -15); p.kneeL = V(14); p.legR = V(-8, 0, 15); p.kneeR = V(14);
        return p;
    }

    private static Pose Stride(float time, float side, float x, float turn)     // running step
    {
        Pose p = Stand();
        p.time = time; p.body = V(0, turn); p.spine = V(20); p.place = new Vector2(x, 0f); p.jump = 0.07f;
        p.armL = V(side * 58f, 0, -10); p.armR = V(-side * 58f, 0, 10); p.elbowL = V(-88); p.elbowR = V(-88);
        p.legL = V(side > 0 ? -70 : 34); p.kneeL = V(side > 0 ? 62 : 72);
        p.legR = V(side > 0 ? 34 : -70); p.kneeR = V(side > 0 ? 72 : 62);
        return p;
    }

    // ---------- Moves ----------

    private static Pose[] GetPoses(Move move)
    {
        switch (move)
        {
            case Move.Landing:
            {
                Pose fall = ArmsUp(0.55f); fall.hips = 1.0f; fall.freeHips = 1f; fall.legL = V(-30); fall.kneeL = V(40);
                Pose land = Crouch(0.13f); land.jump = -0.01f; land.spine = V(48); land.armR = V(-62, 0, 22); land.elbowR = V(0); land.armL = V(62, 0, -34);
                Pose hold = land; hold.time = 0.55f; hold.jump = 0f; hold.head = V(-44);
                return new[] { fall, land, hold, ArmsUp(0.45f), ArmsUp(0.8f) };
            }
            case Move.Flex:
                return new[] { Crouch(0.3f), Biceps(0.35f, 0), Biceps(0.22f, 1), Biceps(0.35f, 1), Biceps(0.22f, -1), Biceps(0.35f, -1), Biceps(0.2f, 1), Biceps(0.2f, 0), Biceps(0.6f, 0) };

            case Move.VictoryJump:
            {
                Pose up = ArmsUp(0.34f); up.jump = 0.75f; up.body = V(0, 200); up.legL = V(18, 0, -26); up.kneeL = V(70); up.legR = V(-10, 0, 26); up.kneeR = V(30);
                Pose down = Crouch(0.32f); down.body = V(0, 360); down.jump = -0.01f;
                Pose up2 = ArmsUp(0.28f); up2.jump = 0.5f; up2.legL = V(0, 0, -44); up2.legR = V(0, 0, 44);
                Pose down2 = Crouch(0.26f); down2.jump = -0.01f;
                return new[] { Crouch(0.32f), up, down, up2, down2, ArmsUp(0.3f), ArmsUp(0.8f) };
            }
            case Move.Backflip:
            {
                Pose lift = ArmsUp(0.2f); lift.hips = 1.45f; lift.freeHips = 1f; lift.body = V(-40);
                Pose tuck = Crouch(0.22f); tuck.hips = 1.95f; tuck.freeHips = 1f; tuck.body = V(-190); tuck.armL = V(-70, 0, -8); tuck.armR = V(-70, 0, 8); tuck.legL = V(-112); tuck.legR = V(-112); tuck.kneeL = V(126); tuck.kneeR = V(126);
                Pose open = Stand(); open.time = 0.2f; open.hips = 1.2f; open.freeHips = 1f; open.body = V(-335); open.legL = V(-34); open.kneeL = V(34); open.legR = V(-34); open.kneeR = V(34); open.armL = V(-70, 0, -30); open.armR = V(-70, 0, 30);
                Pose land = Crouch(0.12f); land.body = V(-360); land.jump = -0.01f; land.hips = 0.6f;
                return new[] { Crouch(0.34f), lift, tuck, open, land, ArmsUp(0.35f), ArmsUp(0.8f) };
            }
            case Move.FistPump:
            {
                Pose[] list = new Pose[9];
                for (int i = 0; i < 8; i++)
                {
                    Pose p = Stand(); bool high = i % 2 == 0;
                    p.time = 0.2f; p.body = V(0, (i - 3.5f) * 14f); p.spine = V(high ? -10 : 8, high ? -12 : 0); p.head = V(high ? -20 : 0); p.jump = high ? 0.12f : 0f;
                    p.armR = V(0, 0, high ? 172 : 128); p.elbowR = V(0, 0, high ? 6 : 92); p.armL = V(-10, 0, -42); p.elbowL = V(0, 0, 78);
                    p.legL = V(high ? 0 : -26, 0, -12); p.kneeL = V(high ? 0 : 42); p.legR = V(high ? 0 : -26, 0, 12); p.kneeR = V(high ? 0 : 42);
                    list[i] = p;
                }
                list[8] = ArmsUp(0.5f);
                return list;
            }
            case Move.Run:
            {
                Pose[] list = new Pose[14];
                float[] path = { 0.2f, 0.42f, 0.62f, 0.45f, 0.15f, -0.2f, -0.55f, -0.85f, -0.55f, -0.25f, 0f };
                for (int i = 0; i < path.Length; i++)
                    list[i] = Stride(0.16f, i % 2 == 0 ? 1f : -1f, path[i], i < 3 || i > 7 ? 90f : -90f);
                list[11] = Crouch(0.25f);
                list[12] = Biceps(0.3f, 0);
                list[13] = Biceps(0.7f, 1);
                return list;
            }
            default:    // Dive: jump, fly flat, land on the canvas, push up, stand
            {
                Pose fly = ArmsUp(0.34f); fly.hips = 1.55f; fly.freeHips = 1f; fly.body = V(68); fly.legL = V(12); fly.legR = V(12);
                Pose flat = fly; flat.time = 0.26f; flat.hips = 0.17f; flat.body = V(90); flat.head = V(-30);
                Pose push = flat; push.time = 0.45f; push.hips = 0.42f; push.body = V(66); push.armL = V(-78, 0, -12); push.armR = V(-78, 0, 12); push.legL = V(-20); push.legR = V(-20); push.kneeL = V(50); push.kneeR = V(50);
                Pose hit = flat; hit.time = 0.3f;
                return new[] { Crouch(0.32f), fly, flat, hit, push, Crouch(0.35f), ArmsUp(0.32f), ArmsUp(0.8f) };
            }
        }
    }
}
