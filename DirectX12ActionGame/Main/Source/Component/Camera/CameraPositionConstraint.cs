using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// 同じGameObjectのCameraへ付け、求められた視点の位置だけを制限する。
/// </summary>
public abstract class CameraPositionConstraint : Component {

    /// <summary>
    /// 開始時に登録したカメラを保持する。
    /// </summary>
    private Camera? camera;

    /// <summary>
    /// この部品を現在の位置補正へ使えるかを取得する。
    /// </summary>
    internal bool CanApply => IsEffectivelyActive;
    /// <summary>
    /// 準備が完了した補正をカメラへ登録する。
    /// </summary>
    public sealed override void Start() {

        camera = GameObject.RequireComponent<Camera>("カメラの位置補正には同じGameObjectのCameraが必要です。");
        Prepare();
        camera.RegisterConstraint(this);

    }
    /// <summary>
    /// 破棄時に自分の登録だけを解除する。
    /// </summary>
    public sealed override void OnDestroy() {

        camera?.UnregisterConstraint(this);
        camera = null;

    }
    /// <summary>
    /// 視点の希望位置へ制限を適用する。注視点は変更しない。
    /// </summary>
    /// <param name="origin">補正の基準となる位置</param>
    /// <param name="position">補正前の視点</param>
    /// <param name="deltaSeconds">前回からの経過秒数</param>
    /// <param name="smoothReturn">制限が弱まるときの復帰を平滑化するか</param>
    /// <returns>補正後の視点</returns>
    public abstract Vector3 ResolvePosition(Vector3 origin, Vector3 position, float deltaSeconds, bool smoothReturn);
    /// <summary>
    /// 指定方向へ視点を引ける距離を返す。距離の問い合わせを扱わない補正はfalseを返す。
    /// </summary>
    /// <param name="origin">距離を調べる基準位置</param>
    /// <param name="direction">調べる向き</param>
    /// <param name="maximum">調べる最大距離</param>
    /// <param name="allowedDistance">許容される距離</param>
    /// <returns>制限が見つかった場合はtrue</returns>
    public virtual bool TryGetAllowedDistance(Vector3 origin, Vector3 direction, float maximum, out float allowedDistance) {

        allowedDistance = maximum;
        return false;

    }
    /// <summary>
    /// カットや再開へ補間の履歴を持ち越さないよう初期化する。
    /// </summary>
    public virtual void ResetState() {

    }

    /// <summary>
    /// カメラへ登録する前に、派生した部品の参照と設定を準備する。
    /// </summary>
    protected virtual void Prepare() {

    }
    /// <summary>
    /// 無効にした部品を再開するとき、前の補正量を持ち越さない。
    /// </summary>
    /// <param name="active">新しい実効有効状態</param>
    protected sealed override void OnActiveStateChanged(bool active) => ResetState();

}
