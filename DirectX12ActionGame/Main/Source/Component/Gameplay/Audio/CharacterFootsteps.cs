using System.Numerics;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 実際のClipの接地時刻と跳躍・着地通知から、床材に合った足音を出す。
/// </summary>
[SceneComponent("CharacterFootsteps")]
public sealed class CharacterFootsteps : Component {

    /// <summary>
    /// キャラクターのProfileから取得した足音の共通設定を保持する。
    /// </summary>
    private FootstepSettings settings = new();
    /// <summary>
    /// 位置と接地を読むCharacterを保持する。
    /// </summary>
    private Character? actor;
    /// <summary>
    /// 前回の位置を保持する。
    /// </summary>
    private Vector3 previous;
    /// <summary>
    /// 前回の接地状態を保持する。
    /// </summary>
    private bool grounded;
    /// <summary>
    /// 最初の位置を取得済みかを保持する。
    /// </summary>
    private bool initialized;
    /// <summary>
    /// Clip名から接地時刻を引く一覧を保持する。
    /// </summary>
    private readonly Dictionary<string, float[]> tracks = [];
    /// <summary>
    /// 実際に再生しているModelを保持する。
    /// </summary>
    private RiggedModelRenderer? model;
    /// <summary>
    /// 前回確認したClipの開始番号を保持する。
    /// </summary>
    private int revision = -1;
    /// <summary>
    /// 前回確認したNative Clip内秒を保持する。
    /// </summary>
    private double previousTime;
    /// <summary>
    /// Timeline通知と自動接地検出の重複を防ぐ時間を保持する。
    /// </summary>
    private float sinceSound = 1.0f;
    /// <summary>
    /// Sceneの床の音を保持する。
    /// </summary>
    private string surface = "player_step_floor";

    /// <summary>
    /// Characterと床材を解決する。
    /// </summary>
    public override void Start() {

        actor = GameObject.GetComponent<Character>() ?? throw new InvalidDataException("CharacterFootstepsにはCharacterが必要です。");
        settings = actor.Settings.Footsteps ?? throw new InvalidDataException("キャラクターに足音の共通設定がありません。");
        surface = Scene.GetComponents<FootstepSurface>().FirstOrDefault()?.Cue ?? surface;
        model = GameObject.GetComponent<RiggedModelRenderer>();
        foreach (FootstepAnimation track in settings.Animations) {

            tracks.Add(track.Clip, track.Contacts);

        }
        actor.Motor.Launched += OnLaunched;

    }
    /// <summary>
    /// Native更新後に接地とClip内時刻を確認し、接地の印を通過した時だけ鳴らす。
    /// </summary>
    /// <param name="deltaSeconds">このSceneの経過秒</param>
    public override void LateUpdate(float deltaSeconds) {

        if (actor is not { IsRuntimeReady: true }) {

            return;

        }
        sinceSound += deltaSeconds;
        Vector3 position = actor.Position;
        bool now = actor.Motor.IsGrounded;
        if (!initialized || actor.Motor.SuspendGravity || !actor.IsAlive) {

            previous = position;
            grounded = now;
            initialized = true;
            revision = -1;
            return;

        }
        float distance = GameMath.Flat(position - previous).Length();
        previous = position;
        if (grounded != now) {

            if (now && settings.Transitions) {

                PlayStep(settings.LandCue);

            }
            revision = -1;

        }
        AdvanceAnimationContacts(now && distance > 0.000001f);
        grounded = now;

    }
    /// <summary>
    /// Motorの踏み切り通知との接続を解除する。
    /// </summary>
    public override void OnDestroy() {

        if (actor is { IsRuntimeReady: true }) {

            actor.Motor.Launched -= OnLaunched;

        }

    }
    /// <summary>
    /// 同じ床の音を鳴らし、同時刻の接地通知を重複させない。
    /// </summary>
    /// <param name="overrideCue">固有音がある場合の登録名</param>
    internal void PlayStep(string overrideCue = "") {

        if (sinceSound < 0.1f) {

            return;

        }
        Context.Sounds?.Play(overrideCue.Length > 0 ? overrideCue : settings.StepCue.Length > 0 ? settings.StepCue : surface,
            actor?.Position ?? throw new InvalidOperationException("足音のCharacterが初期化されていません。"));
        sinceSound = 0;

    }
    /// <summary>
    /// 現在Clipの接地印を、再開・Seek・Loopを区別して一度ずつ通過させる。
    /// </summary>
    /// <param name="moving">接地して実際に水平移動しているか</param>
    private void AdvanceAnimationContacts(bool moving) {

        if (model is not { IsReady: true } || !tracks.TryGetValue(model.CurrentAnimation, out float[]? contacts)) {

            revision = -1;
            return;

        }
        AnimationClock clock = model.GetAnimationClock();
        if (clock.DurationSeconds <= 0 || contacts[^1] >= clock.DurationSeconds) {

            throw new InvalidDataException($"接地時刻がアニメーションの尺を超えています: {model.CurrentAnimation}");

        }
        double previous = revision == model.AnimationRevision ? previousTime : Math.Min(model.AnimationStartTime,
            clock.TimeSeconds) - 0.000001;
        foreach (float contact in contacts) {

            bool crossed = clock.TimeSeconds >= previous
                ? contact > previous && contact <= clock.TimeSeconds
                : contact > previous || contact <= clock.TimeSeconds;
            if (moving && crossed) {

                PlayStep();

            }

        }
        previousTime = clock.TimeSeconds;
        revision = model.AnimationRevision;

    }
    /// <summary>
    /// 地上の踏み切りは床材、空中の再踏み切りは専用音で通知する。
    /// </summary>
    /// <param name="fromGround">接地してから踏み切ったか</param>
    private void OnLaunched(bool fromGround) {

        if (!settings.Transitions) {

            return;

        }
        if (!fromGround && settings.AirJumpCue.Length > 0) {

            Context.Sounds?.Play(settings.AirJumpCue,
                actor?.Position ?? throw new InvalidOperationException("足音のCharacterが初期化されていません。"));
            sinceSound = 0;

        }
        else {

            PlayStep(settings.JumpCue);

        }

    }

}
