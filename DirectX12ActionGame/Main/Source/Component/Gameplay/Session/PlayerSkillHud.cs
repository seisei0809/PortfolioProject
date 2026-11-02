using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 黒い円盤の紋章を表示し、中央の属性色のひし形と外周の輪でスキルの充填を示す。使用可能になった瞬間は薄い枠を広げて消し、その後はひし形と輪をゆっくり脈打たせる。
/// </summary>
[SceneComponent("PlayerSkillHud")]
public sealed class PlayerSkillHud : Component {

    /// <summary>
    /// 黒い円盤のスプライトの参照を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? disc = null;
    /// <summary>
    /// 充填の輪の下地（全周の薄い輪）のスプライトの参照を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? ringTrack = null;
    /// <summary>
    /// 充填の割合だけ円形に表示する輪のスプライトの参照を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? ringFill = null;
    /// <summary>
    /// 円盤の中央に置く属性色のひし形のスプライトの参照を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? diamond = null;
    /// <summary>
    /// 使用可能の瞬間だけ広がる薄い輪の参照を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? readyEcho = null;
    /// <summary>
    /// 使用可能な時に輪が1回膨らんで戻るまでの周期（秒）を保持する。
    /// </summary>
    [SerializeField]
    private float pulseSeconds = 1.2f;
    /// <summary>
    /// 使用可能な時の輪の拡大量の最大値（1.0に加える割合）を保持する。拡大率は1.0から1.06の間を行き来する。
    /// </summary>
    [SerializeField]
    private float pulseAmplitude = 0.03f;
    /// <summary>
    /// 充填途中の輪の明るさ（属性色に掛ける値、0から1）を保持する。
    /// </summary>
    [SerializeField]
    private float partialDimming = 0.5f;

    /// <summary>
    /// 準備完了の残像が消えるまでの秒数を保持する。
    /// </summary>
    private const float ReadyEchoSeconds = 0.5f;
    /// <summary>
    /// 残像の最大拡大率を保持する。68pxの枠なら最大680pxとなる（ユーザー決定）。
    /// </summary>
    private const float ReadyEchoScale = 10.0f;
    /// <summary>
    /// 残像の開始時の不透明度を保持する。
    /// </summary>
    private const float ReadyEchoOpacity = 0.3f;
    /// <summary>
    /// 現在表示している属性を保持し、切替を新しい充填と区別する。
    /// </summary>
    private string? _observedElement;
    /// <summary>
    /// 前回の使用可能状態を保持する。
    /// </summary>
    private bool _wasReady;
    /// <summary>
    /// 残像を開始してからの経過秒を保持する。尺以上なら停止中。
    /// </summary>
    private float _echoElapsed = ReadyEchoSeconds;

    /// <summary>
    /// Start時に解決したプレイヤーとスプライトをまとめる。
    /// </summary>
    private PlayerSkillHudBindings? _bound;
    /// <summary>
    /// 脈打ちに使う実時間の経過秒数を保持する。
    /// </summary>
    private float _time;

    /// <summary>
    /// 表示元とスプライトを解決し、初期状態では描画しない。
    /// </summary>
    public override void Start() {

        PlayerStatusPresenter presenter = BattleHudSources.For(Scene).Player.Status;
        SpriteRenderer discSprite = disc.RequireComponent<SpriteRenderer>("PlayerSkillHud.discにはSpriteRendererが必要です。");
        SpriteRenderer track = ringTrack.RequireComponent<SpriteRenderer>("PlayerSkillHud.ringTrackにはSpriteRendererが必要です。");
        SpriteRenderer fill = ringFill.RequireComponent<SpriteRenderer>("PlayerSkillHud.ringFillにはSpriteRendererが必要です。");
        SpriteRenderer diamondSprite = diamond.RequireComponent<SpriteRenderer>("PlayerSkillHud.diamondにはSpriteRendererが必要です。");
        SpriteRenderer echo = readyEcho.RequireComponent<SpriteRenderer>("PlayerSkillHud.readyEchoにはSpriteRendererが必要です。");
        SpriteRenderer[] parts = [discSprite, track, fill, diamondSprite, echo];
        if (parts.Distinct().Count() != parts.Length) {

            throw new InvalidDataException("PlayerSkillHudの円盤、外周、塗り、菱形、拡大残像にはそれぞれ別のSpriteを指定してください。");

        }
        SettingsValidation.Number(pulseSeconds, "PlayerSkillHud.pulseSeconds", 0.0f, inclusiveMinimum: false);
        SettingsValidation.Number(pulseAmplitude, "PlayerSkillHud.pulseAmplitude", 0.0f, 1.0f);
        SettingsValidation.Number(partialDimming, "PlayerSkillHud.partialDimming", 0.0f, 1.0f);

        fill.RadialFillEnabled = true;
        _bound = new PlayerSkillHudBindings {
            Player = presenter,
            Disc = discSprite,
            Track = track,
            Fill = fill,
            Diamond = diamondSprite,
            Echo = echo,
            TrackSize = track.Size,
            FillSize = fill.Size,
            DiamondSize = diamondSprite.Size
        };
        discSprite.Visible = false;
        track.Visible = false;
        fill.Visible = false;
        diamondSprite.Visible = false;
        echo.Visible = false;

    }
    /// <summary>
    /// 行動更新後の充填を円形の割合へ反映し、属性色を付け、使用可能な時は輪を脈打たせる。
    /// </summary>
    /// <param name="deltaSeconds">実経過秒</param>
    public override void LateUpdate(float deltaSeconds) {

        _time += deltaSeconds;
        if (_bound is not { } bound) {

            return;

        }

        if (!bound.Player.IsRuntimeReady) {

            bound.Disc.Visible = false;
            bound.Track.Visible = false;
            bound.Fill.Visible = false;
            bound.Diamond.Visible = false;
            bound.Echo.Visible = false;
            _observedElement = null;
            _echoElapsed = ReadyEchoSeconds;
            return;

        }

        PlayerStatusSnapshot status = bound.Player.Snapshot;
        float gauge = Math.Clamp(status.SkillGauge, 0.0f, 1.0f);
        bool ready = gauge >= 1.0f;
        Vector4 color = status.ElementColor;
        UpdateReadyEcho(bound, status.ElementId, ready, color, deltaSeconds);
        // 円盤の色はSceneの黒の設定のまま、ひし形と輪だけ属性色にする。輪は充填の割合だけ見せ、途中は暗くし、使用可能になると明るい属性色にする。
        bound.Disc.Visible = true;
        bound.Diamond.Color = color;
        bound.Diamond.Visible = true;
        bound.Track.Visible = true;
        bound.Fill.RadialFill = gauge;
        bound.Fill.Visible = gauge > 0.0f;
        bound.Fill.Color = ready ? color : new Vector4(color.X * partialDimming, color.Y * partialDimming, color.Z * partialDimming, 1.0f);
        // 使用可能の時だけ輪とひし形を中心から拡大・縮小して脈打たせる。
        float scale = ready ? 1.0f + pulseAmplitude + pulseAmplitude * MathF.Sin(_time * MathF.PI * 2.0f / pulseSeconds) : 1.0f;
        Vector2 diamondSize = bound.DiamondSize * scale;
        bound.Diamond.Size = diamondSize;
        Vector2 size = bound.TrackSize * scale;
        bound.Track.Size = size;
        Vector2 fillSize = bound.FillSize * scale;
        bound.Fill.Size = fillSize;

    }

    /// <summary>
    /// 使用可能へ変わった瞬間だけ薄い枠を開始し、中心を保って滑らかに広げながら消す。
    /// </summary>
    /// <param name="bound">解決済みの表示部品</param>
    /// <param name="element">現在属性のID</param>
    /// <param name="ready">現在使用可能か</param>
    /// <param name="color">現在属性の色</param>
    /// <param name="deltaSeconds">実経過秒</param>
    private void UpdateReadyEcho(PlayerSkillHudBindings bound, string element, bool ready, Vector4 color, float deltaSeconds) {

        bool changed = _observedElement != element;
        bool start = !changed && !_wasReady && ready && bound.Track.GameObject.Active;
        if (changed || !bound.Track.GameObject.Active) {

            _echoElapsed = ReadyEchoSeconds;

        }
        else {

            _echoElapsed = start ? 0.0f : MathF.Min(ReadyEchoSeconds, _echoElapsed + deltaSeconds);

        }
        _observedElement = element;
        _wasReady = ready;
        float progress = Math.Clamp(_echoElapsed / ReadyEchoSeconds, 0.0f, 1.0f);
        float blend = GameMath.SmoothStep(progress);
        Vector2 size = bound.TrackSize * (1.0f + (ReadyEchoScale - 1.0f) * blend);
        bound.Echo.Size = size;
        bound.Echo.Color = new Vector4(color.X, color.Y, color.Z, ReadyEchoOpacity * (1.0f - blend));
        bound.Echo.Visible = progress < 1.0f;

    }

}
