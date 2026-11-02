using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Physics;

/// <summary>
/// Scene Objectに依存せず所有できる、実体を持つKinematic Trigger。
/// </summary>
public sealed class PhysicsTrigger : IDisposable {

    /// <summary>
    /// 所有するPhysX Bodyを保持する。
    /// </summary>
    private readonly NativePhysicsBody _body;
    /// <summary>
    /// 最新の中心と向きを保持する。
    /// </summary>
    private readonly Transform _transform = new();
    /// <summary>
    /// 最後に反映した全寸法を保持する。
    /// </summary>
    private Vector3 _size = Vector3.One;

    /// <summary>
    /// 作成済みのNative Triggerを包む。
    /// </summary>
    /// <param name="body">このResourceへ所有権を渡すBody</param>
    internal PhysicsTrigger(NativePhysicsBody body) {

        _body = body;
        _body.SetEnabled(false);

    }

    /// <summary>
    /// Coreと同じSceneへ独立したTriggerを作る。
    /// </summary>
    /// <param name="core">所有するCore</param>
    /// <param name="shape">基本形状</param>
    /// <param name="settings">Filterと表示設定</param>
    /// <returns>呼び出し元が破棄するTrigger</returns>
    public static PhysicsTrigger Create(CoreRuntime core, PhysicsShape shape,
        PhysicsTriggerSettings settings) => new(core.CreatePhysicsBody(new Transform(), settings.CreateData(shape)));
    /// <summary>
    /// 同じActorの位置・Yaw・寸法を設定する。
    /// </summary>
    /// <param name="center">World中心</param>
    /// <param name="size">全寸法</param>
    /// <param name="yawDegrees">Y回転（度）</param>
    public void Place(Vector3 center, Vector3 size, float yawDegrees = 0.0f) {

        if (_size != size) {

            _body.SetSize(size);
            _size = size;

        }
        _transform.Position = [center.X, center.Y, center.Z];
        _transform.Rotation = [0.0f, yawDegrees, 0.0f];
        _body.SetTransform(_transform);

    }
    /// <summary>
    /// 判定・Simulation・Debug Drawの参加を切り替える。
    /// </summary>
    /// <param name="enabled">参加する場合はtrue</param>
    public void SetEnabled(bool enabled) => _body.SetEnabled(enabled);
    /// <summary>
    /// 最新PoseのPhysX形状同士の重なりを調べる。
    /// </summary>
    /// <param name="other">被判定Body</param>
    /// <returns>重なっているか</returns>
    public bool Overlaps(Rigidbody other) => _body.IsTriggerOverlapping(other.NativeBody);
    /// <summary>
    /// 移動前の中心から現在までをPhysXで掃引する。
    /// </summary>
    /// <param name="other">被判定Body</param>
    /// <param name="previous">移動前の中心</param>
    /// <param name="fraction">最初の接触割合</param>
    /// <returns>移動区間で接触したか</returns>
    public bool Sweep(Rigidbody other, Vector3 previous, out float fraction) => _body.Sweep(other.NativeBody, previous, out fraction);
    /// <summary>
    /// 所有するNative Bodyを解放する。
    /// </summary>
    public void Dispose() => _body.Dispose();

}
