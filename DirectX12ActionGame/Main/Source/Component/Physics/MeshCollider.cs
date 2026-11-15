using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;
using System.Runtime.InteropServices;

namespace Seisei3DActionGame.Physics;

/// <summary>
/// Model設定JSONが指すFBXの三角形をそのままPhysXの三角形メッシュとして使う。StaticかKinematicのRigidbodyと組み合わせる。
/// </summary>
[SceneComponent("MeshCollider")]
public sealed class MeshCollider : PhysicsCollider {

    /// <summary>
    /// 三角形を読むModel設定JSONのPack内Pathを保持する。描画と同じ単位変換と軸変換で読み込む。
    /// </summary>
    [SerializeField]
    private string model = string.Empty;

    /// <summary>
    /// Nativeへ渡すUTF-8のPathを保持する。Componentの破棄まで同じ領域を使い、設定の比較を安定させる。
    /// </summary>
    private IntPtr _modelUtf8;

    /// <summary>
    /// Nativeの三角形メッシュ形状を取得する。
    /// </summary>
    internal override CorePhysicsShapeType ShapeType => CorePhysicsShapeType.CorePhysicsShapeType_TriangleMesh;

    /// <summary>
    /// Nativeへ渡したPathの領域を解放する。Native側は生成時にPathを複製しているため、解放後も形状は残る。
    /// </summary>
    public override void OnDestroy() {

        if (_modelUtf8 != IntPtr.Zero) {

            Marshal.FreeCoTaskMem(_modelUtf8);
            _modelUtf8 = IntPtr.Zero;

        }

    }

    /// <summary>
    /// 三角形を読むModel設定JSONのPathをNative用のUTF-8で返す。初回だけ領域を確保する。
    /// </summary>
    /// <returns>Componentの破棄まで有効なUTF-8文字列の先頭</returns>
    internal override unsafe sbyte* GetMeshAssetPath() {

        SettingsValidation.Require(!string.IsNullOrWhiteSpace(model), "MeshCollider.model", "三角形を読むModel設定JSONを指定してください。");
        if (_modelUtf8 == IntPtr.Zero) {

            _modelUtf8 = Marshal.StringToCoTaskMemUTF8(model);

        }
        return (sbyte*)_modelUtf8;

    }

}
