using System.Numerics;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 魔法陣からプレイヤーを順に描き出し、演出中のカメラと操作を終了時に戻して完了を通知する。
/// </summary>
[SceneComponent("PlayerWarpIntro")]
public sealed class PlayerWarpIntro : Component {

    /// <summary>
    /// 登場させるプレイヤーのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? player = null;
    /// <summary>
    /// 登場を撮るCameraとPlayerCameraRigのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? camera = null;
    /// <summary>
    /// 光の線と螺旋の粒を出すEffectSpawnerのGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? effects = null;
    /// <summary>
    /// 演出の設定ファイルを保持する。
    /// </summary>
    [SerializeField]
    private string settings = string.Empty;

    /// <summary>
    /// 読み込んだ演出の設定を保持する。
    /// </summary>
    private WarpIntroSettings? loaded;
    /// <summary>
    /// 操作を止めるプレイヤーを保持する。
    /// </summary>
    private PlayerController? controller;
    /// <summary>
    /// 登場の間だけ視点を任せるCameraの追従部品を保持する。
    /// </summary>
    private PlayerCameraRig? rig;
    /// <summary>
    /// 光の線と螺旋の粒を出す窓口を保持する。
    /// </summary>
    private EffectSpawner? spawner;
    /// <summary>
    /// 体を足元から描き出す見た目を保持する。
    /// </summary>
    private WarpForming? forming;
    /// <summary>
    /// 外側の魔法陣を保持する。
    /// </summary>
    private Decal? outerCircle;
    /// <summary>
    /// 内側の魔法陣を保持する。
    /// </summary>
    private Decal? innerCircle;
    /// <summary>
    /// 登場のカメラを保持する。
    /// </summary>
    private WarpIntroCamera? director;
    /// <summary>
    /// 再生中の光の線と螺旋の粒を保持する。
    /// </summary>
    private readonly List<NativeParticleEffect> playing = [];
    /// <summary>
    /// 登場の間だけ隠すプレイヤーの妖精を保持する。
    /// </summary>
    private readonly List<FairyCompanion> hiddenFairies = [];
    /// <summary>
    /// 演出開始からの経過秒を保持する。
    /// </summary>
    private float elapsed;
    /// <summary>
    /// プレイヤーの足元を保持する。
    /// </summary>
    private Vector3 feet;
    /// <summary>
    /// 演出の段階を保持する。
    /// </summary>
    private WarpIntroPhase phase = WarpIntroPhase.Waiting;
    /// <summary>
    /// 最初の登場の完了を通知したかを保持する。落下後の呼び直しでは通知しない。
    /// </summary>
    private bool announced;
    /// <summary>
    /// 今回の再生がステージ開始時の演出か（黒帯・専用カメラを使うか）を保持する。落下後の呼び直しではfalse。
    /// </summary>
    private bool cinematic = true;

    /// <summary>
    /// ステージ開始時の登場演出が終わった時に一度だけ通知する。落下後の呼び直しでは通知しない。
    /// </summary>
    public event Action? Completed;
    /// <summary>
    /// 登場演出を最後まで終えたかを取得する。
    /// </summary>
    public bool Finished => phase == WarpIntroPhase.Finished;
    /// <summary>
    /// ステージ開始時の演出（黒帯・操作停止あり）を再生中かを取得する。落下後の呼び直しの間はfalse。
    /// </summary>
    public bool PlayingCinematic => cinematic && !Finished;

    /// <summary>
    /// 設定を読み、描き出し用のMaterialと魔法陣をロード中に用意する。
    /// </summary>
    public override void Start() {

        loaded = DataSerializer.Load<WarpIntroSettings>(Assets, settings);
        controller = player.RequireComponent<PlayerController>("PlayerWarpIntro.playerにはPlayerControllerが必要です。");
        ModelRenderer model = player.RequireComponent<ModelRenderer>("PlayerWarpIntro.playerにはModelRendererが必要です。");
        rig = camera.RequireComponent<PlayerCameraRig>("PlayerWarpIntro.cameraにはPlayerCameraRigが必要です。");
        spawner = effects.RequireComponent<EffectSpawner>("PlayerWarpIntro.effectsにはEffectSpawnerが必要です。");
        forming = new WarpForming(Core, Assets, loaded.Forming, model);
        outerCircle = CreateCircle(loaded.OuterCircleMaterial);
        innerCircle = CreateCircle(loaded.InnerCircleMaterial);

    }
    /// <summary>
    /// 段階ごとに魔法陣・光の線・体の描き出し・カメラを進める。
    /// </summary>
    /// <param name="deltaSeconds">このFrameの経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (loaded is null || controller is null || forming is null || phase == WarpIntroPhase.Finished) {

            return;

        }
        if (phase == WarpIntroPhase.Waiting) {

            // Cameraが最初の視点を決める時に演出を外すため、それを終えてから始める。
            if (!controller.IsRuntimeReady || rig is { ViewReady: false }) {

                return;

            }
            Begin(loaded, controller, forming);

        }
        // 黒帯の登場演出の間だけ飛ばせる。落下後の呼び直しは短いので飛ばさない。
        if (cinematic) {

            Context.CinematicSkip.Offer();

        }
        elapsed += deltaSeconds;

        // 魔法陣は広がりながら回り、内側は逆に回る。最後の段階で薄くなって消える。
        float circle = GameMath.SmoothStep(Math.Clamp(elapsed / loaded.CircleSeconds, 0.0f, 1.0f));
        float formEnd = loaded.FormDelay + loaded.FormSeconds;
        float fade = 1.0f - Math.Clamp((elapsed - formEnd) / loaded.SettleSeconds, 0.0f, 1.0f);
        PlaceCircle(outerCircle, loaded.OuterCircleRadius * circle, elapsed * loaded.CircleRotationSpeed, circle * fade);
        PlaceCircle(innerCircle, loaded.InnerCircleRadius * circle, -elapsed * loaded.CircleRotationSpeed * 1.5f, circle * fade);

        // 魔法陣が開き切る途中で光の線、描き出しの開始で螺旋の粒を出す。
        if (phase == WarpIntroPhase.Circle && elapsed >= loaded.CircleSeconds * 0.5f) {

            Play(loaded.PillarEffect);
            phase = WarpIntroPhase.Pillar;

        }
        if (phase == WarpIntroPhase.Pillar && elapsed >= loaded.FormDelay) {

            foreach (string effect in loaded.SpiralEffects) {

                Play(effect);

            }
            phase = WarpIntroPhase.Forming;

        }

        // 体は足元から描き出され、カメラは後ろから回り込みながら上がる。
        float form = Math.Clamp((elapsed - loaded.FormDelay) / loaded.FormSeconds, 0.0f, 1.0f);
        forming.Update(form, feet, elapsed);
        if (director is not null) {

            director.CircleProgress = Math.Clamp(elapsed / Math.Max(loaded.FormDelay, 0.0001f), 0.0f, 1.0f);
            director.FormProgress = form;

        }
        if (phase == WarpIntroPhase.Forming && form >= 1.0f) {

            forming.End();
            FadeEffects(loaded.EffectFadeFlag);
            phase = WarpIntroPhase.Settle;

        }
        if (phase == WarpIntroPhase.Settle && fade <= 0.0f) {

            Finish();

        }

    }
    /// <summary>
    /// 落下後の呼び直しとして、魔法陣と体の描き出しをもう一度再生する。操作は止めるが、黒帯・専用カメラは使わずHUDも出したまま進める。
    /// プレイヤーを呼び直す位置へ移した後に呼ぶ。
    /// </summary>
    public void Replay() {

        if (loaded is null || controller is null || forming is null) {

            return;

        }
        if (phase is not WarpIntroPhase.Waiting and not WarpIntroPhase.Finished) {

            forming.End();
            FadeEffects(loaded.EffectFadeFlag);
            ReleaseCameraAndControl();

        }
        elapsed = 0.0f;
        phase = WarpIntroPhase.Waiting;
        cinematic = false;
        if (controller.IsRuntimeReady && rig is not { ViewReady: false }) {

            Begin(loaded, controller, forming);

        }

    }
    /// <summary>
    /// 途中で破棄された時も、カメラ・操作・Materialを元へ戻して所有物を解放する。
    /// </summary>
    public override void OnDestroy() {

        if (phase is not WarpIntroPhase.Waiting and not WarpIntroPhase.Finished) {

            forming?.End();
            foreach (NativeParticleEffect effect in playing) {

                effect.Stop();

            }
            playing.Clear();
            ReleaseCameraAndControl();

        }
        outerCircle?.Dispose();
        innerCircle?.Dispose();
        outerCircle = null;
        innerCircle = null;

    }

    /// <summary>
    /// 操作と妖精を止め、カメラを登場用へ切り替えて、体を消した状態から始める。
    /// </summary>
    /// <param name="current">演出の設定</param>
    /// <param name="actor">登場させるプレイヤー</param>
    /// <param name="body">体の描き出し</param>
    private void Begin(WarpIntroSettings current, PlayerController actor, WarpForming body) {

        feet = actor.Position;
        body.Begin(feet);
        phase = WarpIntroPhase.Circle;
        // 呼び直しは演出扱いにせず（黒帯なし・ボスは動いたまま）、操作だけを止めて魔法陣の間は無敵にする。
        if (!cinematic) {

            actor.SetInputSuspended(true);
            actor.ExternallyInvulnerable = true;
            return;

        }

        actor.SetControlLocked(true);

        // ステージ開始時だけ、黒帯を出して専用カメラで撮る。妖精は体が現れてから出るよう隠す。
        CinematicRequests.For(Scene).Request(this);
        director = new WarpIntroCamera(current.Camera, feet, GameMath.DirectionFromEuler(0.0f, actor.Yaw));
        rig?.SetDirector(director);
        foreach (FairyCompanion fairy in Scene.GetComponents<FairyCompanion>()) {

            if (fairy.Owner == actor.GameObject && fairy.GameObject.Active) {

                fairy.GameObject.Active = false;
                hiddenFairies.Add(fairy);

            }

        }

    }
    /// <summary>
    /// 魔法陣を消し、カメラと操作を戻して完了を通知する。
    /// </summary>
    private void Finish() {

        PlaceCircle(outerCircle, 0.0f, 0.0f, 0.0f);
        PlaceCircle(innerCircle, 0.0f, 0.0f, 0.0f);
        ReleaseCameraAndControl();
        phase = WarpIntroPhase.Finished;
        if (!announced) {

            announced = true;
            Completed?.Invoke();

        }

    }
    /// <summary>
    /// 登場用のカメラを外し、プレイヤーの操作と妖精を戻す。
    /// </summary>
    private void ReleaseCameraAndControl() {

        if (director is not null) {

            rig?.ReleaseDirector(director);
            director = null;

        }
        if (cinematic) {

            controller?.SetControlLocked(false);

        }
        else if (controller is not null) {

            controller.SetInputSuspended(false);
            controller.ExternallyInvulnerable = false;

        }

        if (cinematic) {

            CinematicRequests.For(Scene).Release(this);

        }
        foreach (FairyCompanion fairy in hiddenFairies) {

            fairy.GameObject.Active = true;
            fairy.ResetPosition();

        }
        hiddenFairies.Clear();

    }
    /// <summary>
    /// 魔法陣の投影を作る。最初は表示しない。
    /// </summary>
    /// <param name="materialPath">投影に使うMaterial</param>
    /// <returns>作った投影</returns>
    private Decal CreateCircle(string materialPath) {

        Material material = Assets.LoadMaterial(materialPath);
        material.PrepareForDecal(Core);
        return new Decal(Core, material) { Visible = false };

    }
    /// <summary>
    /// 魔法陣を足元へ、指定の半径・回転・濃さで投影する。
    /// </summary>
    /// <param name="decal">対象の魔法陣</param>
    /// <param name="radius">半径（m）</param>
    /// <param name="yawDegrees">回転角（度）</param>
    /// <param name="opacity">濃さ（0から1）</param>
    private void PlaceCircle(Decal? decal, float radius, float yawDegrees, float opacity) {

        if (decal is null) {

            return;

        }
        decal.Visible = radius > 0.001f && opacity > 0.0f;
        decal.Opacity = Math.Clamp(opacity, 0.0f, 1.0f);
        decal.Transform.Position = [feet.X, feet.Y, feet.Z];
        decal.Transform.Rotation = [0.0f, yawDegrees, 0.0f];
        decal.Transform.Scale = [MathF.Max(radius * 2.0f, 0.001f), 1.0f, MathF.Max(radius * 2.0f, 0.001f)];

    }
    /// <summary>
    /// 足元でEffectを再生し、後でフェードさせるために覚えておく。
    /// </summary>
    /// <param name="effect">再生するEffect</param>
    private void Play(string effect) {

        NativeParticleEffect? played = spawner?.Spawn(effect, feet);
        if (played is not null) {

            playing.Add(played);

        }

    }
    /// <summary>
    /// 再生中の光の線と螺旋の粒をフェード状態へ移す。消え終わったEffectはEffectSpawnerが片付ける。
    /// </summary>
    /// <param name="flag">フェード状態へ移るフラグ名</param>
    private void FadeEffects(string flag) {

        foreach (NativeParticleEffect effect in playing) {

            effect.SetFlag(flag, true);

        }
        playing.Clear();

    }

}
