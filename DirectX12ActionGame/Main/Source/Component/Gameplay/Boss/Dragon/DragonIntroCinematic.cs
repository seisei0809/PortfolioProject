using System.Numerics;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ドラゴン登場の台本を再生し、演出中の操作とカメラを引き受け、終了時に戦闘へ戻す。
/// </summary>
[SceneComponent("DragonIntroCinematic")]
public sealed class DragonIntroCinematic : Component {

    /// <summary>
    /// 撮影の基準にするプレイヤーのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? player = null;
    /// <summary>
    /// 演出中に視点を置き換えるPlayerCameraRigのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? camera = null;
    /// <summary>
    /// 完了を待つプレイヤーの登場演出のGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? intro = null;
    /// <summary>
    /// 動かすドラゴンのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? dragon = null;
    /// <summary>
    /// 台本のJSONのPack内Pathを保持する。
    /// </summary>
    [SerializeField]
    private string settings = string.Empty;

    /// <summary>
    /// 読み込んだ台本を保持する。
    /// </summary>
    private DragonIntroSettings? loaded;
    /// <summary>
    /// 台本の飛行経路を保持する。
    /// </summary>
    private CinematicPath? path;
    /// <summary>
    /// 台本の時間の速さの変化を保持する。
    /// </summary>
    private CinematicTimeWarp? warpSpeed;
    /// <summary>
    /// 演出を始める前のSceneの時間の速さを保持する。終わった時に戻す。
    /// </summary>
    private float previousTimeScale = 1.0f;
    /// <summary>
    /// 撮影の基準にするプレイヤーを保持する。
    /// </summary>
    private PlayerController? actor;
    /// <summary>
    /// 演出中に視点を置き換えるカメラの追従部品を保持する。
    /// </summary>
    private PlayerCameraRig? rig;
    /// <summary>
    /// 完了を待つプレイヤーの登場演出を保持する。
    /// </summary>
    private PlayerWarpIntro? warp;
    /// <summary>
    /// ドラゴンのアニメーションを再生する描画部品を保持する。静止モデルの時はnull。
    /// </summary>
    private RiggedModelRenderer? model;
    /// <summary>
    /// ドラゴンがCharacter（ボス）の場合に、その本体を保持する。位置の更新を移動部品へ渡すために使う。
    /// </summary>
    private Character? body;
    /// <summary>
    /// 再生中の演出カメラを保持する。再生していない時はnull。
    /// </summary>
    private CinematicShotCamera? director;
    /// <summary>
    /// 演出の開始からの経過秒数を保持する。
    /// </summary>
    private float elapsed;
    /// <summary>
    /// 演出を最後まで再生したかを保持する。
    /// </summary>
    private bool finished;
    /// <summary>
    /// 演出の後に漂う中心の位置を保持する。
    /// </summary>
    private Vector3 hoverAnchor;
    /// <summary>
    /// 演出の後に漂い始めてからの秒数を保持する。
    /// </summary>
    private float hoverTime;

    /// <summary>
    /// 登場演出を再生中かを取得する。
    /// </summary>
    public bool Playing => director is not null;
    /// <summary>
    /// 登場演出を最後まで再生したかを取得する。
    /// </summary>
    public bool Finished => finished;
    /// <summary>
    /// 演出の開始からの経過秒数（台本の時刻）を取得する。
    /// </summary>
    public float Elapsed => elapsed;
    /// <summary>
    /// ドラゴンの今のWorld位置を取得する。
    /// </summary>
    public Vector3 DragonPosition => dragon?.Transform.GetPosition() ?? Vector3.Zero;

    /// <summary>
    /// 台本を読んで検証し、ドラゴンを経路の始め（画面外の高空）へ置いて、プレイヤーの登場の完了を待つ。
    /// </summary>
    public override void Start() {

        SettingsValidation.Text(settings, "DragonIntroCinematic.settings");
        loaded = DataSerializer.Load<DragonIntroSettings>(Assets, settings);
        SettingsValidation.Part(loaded, settings);
        path = new CinematicPath(loaded.Flight);
        warpSpeed = new CinematicTimeWarp(loaded.TimeWarp);
        foreach (CinematicScreenCue cue in loaded.ScreenCues) {

            Context.ScreenEffects?.Prepare(cue.Effect);

        }
        actor = player.RequireComponent<PlayerController>("DragonIntroCinematic.playerにはPlayerControllerが必要です。");
        rig = camera.RequireComponent<PlayerCameraRig>("DragonIntroCinematic.cameraにはPlayerCameraRigが必要です。");
        warp = intro.RequireComponent<PlayerWarpIntro>("DragonIntroCinematic.introにはPlayerWarpIntroが必要です。");
        SettingsValidation.Require(dragon is not null, "DragonIntroCinematic.dragon", "ドラゴンのGameObjectを指定してください。");
        model = dragon?.GetComponent<RiggedModelRenderer>();
        body = dragon?.GetComponent<Character>();
        Place(0.0f);
        warp.Completed += Begin;

    }
    /// <summary>
    /// 演出中は台本の時刻を進めてドラゴンを動かし、終わった後はその場で上下に漂わせる。
    /// </summary>
    /// <param name="deltaSeconds">Sceneの時間倍率と停止を反映した経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (loaded is null || dragon is null) {

            return;

        }
        if (director is not null) {

            // 受け取る秒数は前のFrameで掛けたSceneの速さで既に伸び縮みしているので、そのまま台本の時計に足す
            Context.CinematicSkip.Offer();
            float before = elapsed;
            elapsed += deltaSeconds;
            director.Time = elapsed;
            Place(elapsed);
            PlayScreenCues(before, elapsed);
            PlayAnimationCues(before, elapsed);
            ContinueFinishedClip();
            if (warpSpeed is not null) {

                Scene.TimeScale = warpSpeed.Speed(elapsed);

            }
            if (elapsed >= loaded.Duration) {

                Finish();

            }
            return;

        }
        if (!finished || body is not null) {

            return;

        }

        // 演出の後は最後の位置を中心に、ゆっくり上下させて飛んでいる感じを残す
        hoverTime += deltaSeconds;
        float bob = MathF.Sin(hoverTime / loaded.HoverPeriod * MathF.Tau) * loaded.HoverBob;
        Vector3 position = hoverAnchor + Vector3.UnitY * bob;
        dragon.Transform.Position = [position.X, position.Y, position.Z];

    }
    /// <summary>
    /// 再生中に破棄された時は、黒帯とカメラと操作を戻し、通知の登録を外す。
    /// </summary>
    public override void OnDestroy() {

        if (warp is not null) {

            warp.Completed -= Begin;

        }
        if (director is not null) {

            Release();

        }

    }

    /// <summary>
    /// プレイヤーの登場が終わった同じFrameで、黒帯・操作の停止・演出カメラを掛けて再生を始める。
    /// </summary>
    private void Begin() {

        if (loaded is null || actor is null || rig is null || finished || director is not null) {

            return;

        }
        elapsed = 0.0f;
        previousTimeScale = Scene.TimeScale;
        Scene.TimeScale = warpSpeed?.Speed(0.0f) ?? 1.0f;
        PlayScreenCues(-1.0f, 0.0f);
        model?.SetAnimationCrossfade(loaded.AnimationCrossfade);
        PlayAnimationCues(-1.0f, 0.0f);
        CinematicRequests.For(Scene).Request(this);
        actor.SetControlLocked(true);
        PlayerController subject = actor;
        director = new CinematicShotCamera(loaded.Shots, () => (subject.Position, subject.Forward), DragonFrame);
        rig.SetDirector(director);
        Place(0.0f);

    }
    /// <summary>
    /// 最後まで再生したら、黒帯・カメラ・操作を戻し、最後の位置で漂い始める。
    /// </summary>
    private void Finish() {

        Release();
        // 演出の後は、プレイヤーの背後からドラゴンを見る向きへ滑らかに戻す。
        rig?.AlignBehindPlayerTowards(DragonPosition);
        finished = true;
        hoverAnchor = DragonPosition;
        hoverTime = 0.0f;
        // ボスなら、待機のアニメーションは次の状態（ボスの待機）が自分の補間で再生する。
        if (body is null && model is not null && loaded is not null && loaded.HoverAnimation.Length > 0) {

            // 演出の最後の姿勢と待機の姿勢は差が大きいことがあるので、専用の秒数で混ぜる
            model.SetAnimationCrossfade(loaded.HoverCrossfade);
            model.PlayAnimation(new AnimationPlayback { Clip = loaded.HoverAnimation, Restart = false });

        }

    }
    /// <summary>
    /// 演出カメラ・黒帯・操作の停止を外す。
    /// </summary>
    private void Release() {

        if (director is not null) {

            rig?.ReleaseDirector(director);
            director = null;
            Scene.TimeScale = previousTimeScale;

        }
        actor?.SetControlLocked(false);
        CinematicRequests.For(Scene).Release(this);

    }
    /// <summary>
    /// 前のFrameの時刻から今の時刻までに通過した画面効果を、ドラゴンを中心にして再生する。
    /// </summary>
    /// <param name="from">前のFrameの台本の時刻（この時刻ちょうどは含まない）</param>
    /// <param name="to">今の台本の時刻</param>
    private void PlayScreenCues(float from, float to) {

        if (loaded is null || Context.ScreenEffects is null) {

            return;

        }
        foreach (CinematicScreenCue cue in loaded.ScreenCues) {

            if (cue.Time > from && cue.Time <= to) {

                Context.ScreenEffects.Play(cue.Effect, dragon, cue.Duration > 0.0f ? cue.Duration : null);

            }

        }

    }
    /// <summary>
    /// 繰り返さないClipが台本の次の合図より先に終わったら、最後の姿勢で翼が止まらないよう待機のClipへ移す。
    /// 時間の伸び縮み（timeWarp）でClipが台本より早く終わる時にも使う。
    /// </summary>
    private void ContinueFinishedClip() {

        if (loaded is null || model is null || loaded.FinishedCrossfade < 0.0f || loaded.HoverAnimation.Length == 0) {

            return;

        }
        if (!model.IsAnimationFinished() || model.CurrentAnimation == loaded.HoverAnimation) {

            return;

        }
        model.SetAnimationCrossfade(loaded.FinishedCrossfade);
        model.PlayAnimation(new AnimationPlayback { Clip = loaded.HoverAnimation, Loop = true });
        model.SetAnimationCrossfade(loaded.AnimationCrossfade);

    }
    /// <summary>
    /// 前のFrameの時刻から今の時刻までに通過したアニメーションの切り替えを、ドラゴンのモデルへ反映する。
    /// </summary>
    /// <param name="from">前のFrameの台本の時刻（この時刻ちょうどは含まない）</param>
    /// <param name="to">今の台本の時刻</param>
    private void PlayAnimationCues(float from, float to) {

        if (loaded is null || model is null) {

            return;

        }
        foreach (CinematicAnimationCue cue in loaded.Animations) {

            if (cue.Time > from && cue.Time <= to) {

                // 通常の先頭開始では補間を保ち、明示した途中開始だけ指定時刻へ移す。
                model.PlayAnimation(new AnimationPlayback { Clip = cue.Clip, Loop = cue.Loop, Speed = cue.Speed });
                float offset = cue.StartTime + (to - cue.Time) * cue.Speed;
                if (cue.StartTime > 0.0f) {

                    model.SetAnimationTime(offset);

                }

            }

        }

    }
    /// <summary>
    /// 指定した時刻の飛行経路の位置と向きへドラゴンを置く。
    /// </summary>
    /// <param name="time">演出の開始からの秒数</param>
    private void Place(float time) {

        if (path is null || dragon is null) {

            return;

        }
        (Vector3 position, Vector3 rotation) = path.Evaluate(time);
        // ボスは表示のずれ（胴体の骨の補正）を移動部品が足すので、論理位置として渡す。開始前は直接置き、開始時に移動部品が読み取る。
        if (body is { IsRuntimeReady: true }) {

            body.Motor.Teleport(position);

        }
        else {

            dragon.Transform.Position = [position.X, position.Y, position.Z];

        }
        dragon.Transform.Rotation = [rotation.X, rotation.Y, rotation.Z];

    }
    /// <summary>
    /// 撮影の基準にするドラゴンの位置と水平の正面を返す。
    /// </summary>
    /// <returns>位置と水平の正面</returns>
    private (Vector3 Position, Vector3 Forward) DragonFrame() {

        float yaw = dragon?.Transform.Rotation[1] ?? 0.0f;
        return (DragonPosition, GameMath.DirectionFromYaw(yaw));

    }

}
