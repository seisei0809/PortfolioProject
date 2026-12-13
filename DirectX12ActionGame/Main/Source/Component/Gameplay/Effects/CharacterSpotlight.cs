using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 周りを暗くして、このキャラクターだけを浮かび上がらせる（覚醒の演出など）。暗くする画面効果の後に、同じ姿勢のモデルをパス1つで描き直す。
/// 輪郭（CharacterOutline）が付いていれば、点いている間は輪郭も画面効果の後へ移す。パスはロード中に借りておく。
/// </summary>
[SceneComponent("CharacterSpotlight")]
public sealed class CharacterSpotlight : Component, IScenePreparation {

    /// <summary>
    /// 周りを暗くする画面効果のPath（進み具合0〜1で暗さを決める）。
    /// </summary>
    [SerializeField]
    private string screenEffect = string.Empty;
    /// <summary>
    /// 暗くなり切るまでの秒数。
    /// </summary>
    [SerializeField]
    private float fadeInSeconds = 0.2f;
    /// <summary>
    /// 明るさが戻り切るまでの秒数。0なら消した瞬間にぱっと明るく戻す。
    /// </summary>
    [SerializeField]
    private float fadeOutSeconds = 0.2f;

    /// <summary>
    /// 元の骨付きモデルを保持する。
    /// </summary>
    private RiggedModelRenderer? _source;
    /// <summary>
    /// 画面効果の後に描き直す、元のモデルに重ねるパスを保持する。ロード中に借りる。
    /// </summary>
    private ModelPass? _pass;
    /// <summary>
    /// 同じGameObjectの輪郭を保持する。無ければnull。
    /// </summary>
    private CharacterOutline? _outline;
    /// <summary>
    /// 点けるよう指示されているかを保持する。
    /// </summary>
    private bool _lit;
    /// <summary>
    /// 今の暗さ（0〜1）を保持する。
    /// </summary>
    private float _amount;

    /// <summary>
    /// 写しの準備ができたかを取得する。
    /// </summary>
    bool IScenePreparation.IsPrepared => _pass is not null;

    /// <summary>
    /// 設定を確かめ、画面効果を先に読み込む。
    /// </summary>
    public override void Start() {

        SettingsValidation.Text(screenEffect, "CharacterSpotlight.screenEffect");
        SettingsValidation.Number(fadeInSeconds, "CharacterSpotlight.fadeInSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Number(fadeOutSeconds, "CharacterSpotlight.fadeOutSeconds", 0.0f, float.PositiveInfinity);
        _source = GameObject.RequireComponent<RiggedModelRenderer>("CharacterSpotlightには同じGameObjectの骨付きモデルが必要です。");
        _outline = GameObject.GetComponent<CharacterOutline>();
        Context.ScreenEffects?.Prepare(screenEffect);

    }
    /// <summary>
    /// パスを準備し、点け消しに合わせて暗さを進める。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (_pass is null && _source is { IsReady: true } source) {

            _pass = source.Passes.Add();
            _pass.SetScreenLayer(ScreenLayer.Overlay);
            // 輪郭（描く順番1）と同じく画面効果の後へ移し、輪郭の後に体を描き直す。
            _pass.DrawOrder = 2;

        }

        float target = _lit ? 1.0f : 0.0f;
        if (_amount == target) {

            return;

        }

        float seconds = _lit ? fadeInSeconds : fadeOutSeconds;
        float step = seconds > 0.0f ? deltaSeconds / seconds : 1.0f;
        _amount = _lit ? MathF.Min(1.0f, _amount + step) : MathF.Max(0.0f, _amount - step);
        if (Context.ScreenEffects is { } effects) {

            if (_amount > 0.0f) {

                effects.SetProgress(screenEffect, GameMath.SmoothStep(_amount), GameObject);

            } else {

                effects.Stop(screenEffect);

            }

        }

        if (_outline is not null) {

            _outline.OverScreenEffects = _amount > 0.0f;

        }

    }
    /// <summary>
    /// 点いている間だけパスを描く。
    /// </summary>
    public override void Render() {

        if (_pass is null) {

            return;

        }

        _pass.Enabled = _amount > 0.0f && _source is { IsReady: true, Enabled: true };

    }
    /// <summary>
    /// パスを返し、暗さと輪郭の描画層を戻す。
    /// </summary>
    public override void OnDestroy() {

        if (_amount > 0.0f) {

            Context.ScreenEffects?.Stop(screenEffect);

        }

        if (_outline is not null) {

            _outline.OverScreenEffects = false;

        }

        if (_pass is not null && _source is not null) {

            _source.Passes.Remove(_pass);

        }
        _pass = null;
        _amount = 0.0f;

    }

    /// <summary>
    /// 周りを暗くしてこのキャラクターを浮かび上がらせるか（false で明るさを戻す）。暗くなる速さはfadeInSeconds、戻る速さはfadeOutSeconds。
    /// </summary>
    /// <param name="lit">浮かび上がらせるならtrue</param>
    internal void SetLit(bool lit) => _lit = lit;

}
