using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.Assets;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// スキル中だけ表示するParticleの塊。位置はスキルの処理が毎Frame指定し、見た目は同じGameObjectのParticleEmitterが描く。
/// 閃光で乗る妖精の群れ、紅炎で敵に宿る炎に使う。
/// </summary>
[SceneComponent("SkillVisual")]
public sealed class SkillVisual : Component, IAssetPreparation {

    /// <summary>
    /// どのスキルの見た目かを表す名前（ride / orb / burn）を保持する。
    /// </summary>
    [SerializeField]
    private string group = string.Empty;

    /// <summary>
    /// 見た目を描くParticleEmitterを保持する。
    /// </summary>
    private ParticleEmitter? _emitter;
    /// <summary>
    /// 表示プールのNative初期化をロード中に済ませたかを保持する。
    /// </summary>
    private bool _prepared;

    /// <summary>
    /// どのスキルの見た目かを表す名前を取得する。
    /// </summary>
    public string Group => group;
    /// <summary>
    /// 表示中かを取得する。
    /// </summary>
    public bool IsShown { get; private set; }
    /// <summary>
    /// 現在の表示位置を取得する。
    /// </summary>
    public Vector3 Position => GameObject.Transform.GetPosition();

    /// <summary>
    /// 作成元の表示プールの識別子を開始前に接続する。
    /// </summary>
    /// <param name="value">用途を表すグループ</param>
    internal void Configure(string value) {

        if (IsRuntimeStarted) {

            throw new InvalidOperationException("SkillVisualの設定はStartより前に行ってください。");

        }
        ArgumentException.ThrowIfNullOrWhiteSpace(value);
        group = value;

    }
    /// <summary>
    /// 参照を解決する。
    /// </summary>
    public override void Start() {

        if (string.IsNullOrWhiteSpace(group)) {

            throw new InvalidDataException("SkillVisual.groupは空にできません。");

        }

        _emitter = GameObject.RequireComponent<ParticleEmitter>("SkillVisualと同じGameObjectへParticleEmitterを付けてください。");
        Scene.GetComponents<AssetPreloader>().FirstOrDefault()?.RegisterPreparation(this);

    }
    /// <summary>
    /// 指定位置で表示を始める。
    /// </summary>
    /// <param name = "position">表示するWorld位置</param>
    public void Show(Vector3 position) {

        MoveTo(position);
        if (!IsShown) {

            IsShown = true;
            _emitter?.Play();

        }

    }
    /// <summary>
    /// 初回Effect定義とNative生成をロード中に確定し、非表示で待機する。
    /// </summary>
    /// <returns>見た目の準備が完了したか</returns>
    public bool TryPrepare() {

        if (_prepared) {

            return true;

        }

        if (_emitter?.IsReady != true) {

            return false;

        }

        if (!IsShown) {

            _emitter.Play();
            _emitter.Stop();

        }

        _prepared = true;
        return true;

    }
    /// <summary>
    /// 表示位置を動かす。
    /// </summary>
    /// <param name = "position">World位置</param>
    public void MoveTo(Vector3 position) {

        float[] values = GameObject.Transform.Position;
        values[0] = position.X;
        values[1] = position.Y;
        values[2] = position.Z;

    }
    /// <summary>
    /// 表示位置を中心に、見た目の大きさを変える。
    /// </summary>
    /// <param name = "scale">倍率（1で元の大きさ）</param>
    public void SetScale(float scale) {

        _emitter?.SetScale(scale);

    }
    /// <summary>
    /// 見た目のEffectを差し替える。同じEffectなら何もしない。
    /// </summary>
    /// <param name = "effectPath">Effect JSONのPack内Path</param>
    public void SetEffect(string effectPath) {

        _emitter?.SetEffect(effectPath);

    }
    /// <summary>
    /// 表示をやめる。
    /// </summary>
    public void Hide() {

        if (IsShown) {

            IsShown = false;
            _emitter?.Stop();

        }

    }
    /// <summary>
    /// Effectへ状態切り替えのFlagを送る。表示中でなければ送らない。
    /// </summary>
    /// <param name = "flag">Flag名</param>
    public void SendFlag(string flag) {

        if (IsShown && _emitter?.IsPlaying == true) {

            _emitter.SetFlag(flag, true);

        }

    }

}
