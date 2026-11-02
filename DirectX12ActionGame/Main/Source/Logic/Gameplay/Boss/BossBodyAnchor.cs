using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボスの胴体の中心を論理位置の真上へ合わせ、胸の骨の位置を狙う点として読む。
/// 中心は最初のFrameの待機の姿勢で一度だけ測り、以後は旋回に合わせて表示だけをずらす。
/// </summary>
internal sealed class BossBodyAnchor {

    /// <summary>
    /// 骨の位置を読む描画Modelを保持する。
    /// </summary>
    private readonly RiggedModelRenderer _renderer;
    /// <summary>
    /// 中心の骨と狙いの骨の名前を保持する設定。
    /// </summary>
    private readonly BossModelSettings _model;
    /// <summary>
    /// 表示位置と向きを読むボスのGameObjectを保持する。
    /// </summary>
    private readonly GameObject _gameObject;
    /// <summary>
    /// 表示のずれを設定するMotorを保持する。
    /// </summary>
    private readonly CharacterMotor _motor;
    /// <summary>
    /// 待機の姿勢で測った胴体の中心の、Model空間の水平位置（X, Z）を保持する。測定前はnull。
    /// </summary>
    private Vector2? _anchorLocal;
    /// <summary>
    /// 直近のFrameで読んだ胸の骨の、Model空間の位置を保持する。読めるまでnull。
    /// </summary>
    private Vector3? _aimLocal;

    /// <summary>
    /// 骨を読むModelと、表示をずらす先を受け取る。
    /// </summary>
    /// <param name="renderer">骨の位置を読む描画Model</param>
    /// <param name="model">骨の名前を持つModel設定</param>
    /// <param name="gameObject">表示位置と向きを読むボスのGameObject</param>
    /// <param name="motor">表示のずれを設定するMotor</param>
    internal BossBodyAnchor(RiggedModelRenderer renderer, BossModelSettings model, GameObject gameObject, CharacterMotor motor) {

        _renderer = renderer;
        _model = model;
        _gameObject = gameObject;
        _motor = motor;

    }
    /// <summary>
    /// 胴体の中心を論理位置の真上へ合わせ、狙う骨の位置を読む。Modelの準備前は何もしない。
    /// </summary>
    internal void Update() {

        if (!_renderer.IsReady) {

            return;

        }

        if (_anchorLocal is null && _renderer.TryGetNodePosition(_model.AnchorBone, out Vector3 anchor)) {

            _anchorLocal = new Vector2(anchor.X, anchor.Z);

        }

        if (_anchorLocal is Vector2 center) {

            // 中心の骨の水平位置を打ち消す向きへ、Modelの拡大率と旋回を掛けて表示をずらす。
            Transform transform = _gameObject.Transform;
            Vector3 shift = Vector3.Transform(new Vector3(-center.X * transform.Scale[0], 0.0f,
                -center.Y * transform.Scale[2]), Matrix4x4.CreateRotationY(GameMath.DegreesToRadians(transform.Rotation[1])));
            _motor.VisualOffset = shift;

        }

        if (_renderer.TryGetNodePosition(_model.AimBone, out Vector3 aim)) {

            _aimLocal = aim;

        }

    }
    /// <summary>
    /// 胸の骨に追従する狙いのWorld位置を求める。骨がまだ読めていなければfalse。
    /// </summary>
    /// <param name="point">狙いのWorld位置</param>
    /// <returns>求められたらtrue</returns>
    internal bool TryGetAimPoint(out Vector3 point) {

        if (_aimLocal is not Vector3 local) {

            point = default;
            return false;

        }

        Transform transform = _gameObject.Transform;
        Vector3 scaled = new(local.X * transform.Scale[0], local.Y * transform.Scale[1], local.Z * transform.Scale[2]);
        point = transform.GetPosition() + Vector3.Transform(scaled,
            Matrix4x4.CreateRotationY(GameMath.DegreesToRadians(transform.Rotation[1])));
        return true;

    }

}
