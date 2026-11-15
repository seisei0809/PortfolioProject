using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 飛んでいる弾の真下の地形へ丸い影を投影する。高い所を飛ぶほど薄く大きく、地面へ近づくほど濃く小さくする。
/// 着弾点の予告ではなく、弾が今どこの上を飛んでいるかを示すので、床の予告を隠す設定でも出す。
/// </summary>
internal sealed class ProjectileShadow : IDisposable {

    /// <summary>
    /// 地形へ投影する影を保持する。
    /// </summary>
    private readonly Decal _decal;
    /// <summary>
    /// 地面の近くでの影の半径（m）を保持する。
    /// </summary>
    private readonly float _radius;
    /// <summary>
    /// 影の見え方の設定を保持する。
    /// </summary>
    private readonly ProjectileShadowSettings _look;

    /// <summary>
    /// 影のMaterialを読み、投影を作る。最初は隠しておき、地面が見つかったFrameから出す。
    /// </summary>
    /// <param name="owner">弾を撃ったボス</param>
    /// <param name="value">飛び道具の設定</param>
    /// <param name="look">影の見え方の共通設定</param>
    internal ProjectileShadow(BossController owner, ProjectileTimelineEvent value, ProjectileShadowSettings look) {

        _radius = value.ShadowRadius;
        _look = look;
        _decal = owner.CreateAreaDecal(owner.AssetManager.LoadMaterial(value.ShadowMaterial));
        _decal.NormalThreshold = look.NormalThreshold;
        _decal.Visible = false;

    }
    /// <summary>
    /// 弾の位置と真下の地面の高さから、影の位置・大きさ・濃さを更新する。地面が無ければ隠す。
    /// </summary>
    /// <param name="position">弾の今の位置</param>
    /// <param name="groundY">真下の地面の上面の高さ。地面が無ければnull</param>
    internal void Update(Vector3 position, float? groundY) {

        if (groundY is not float ground || position.Y < ground) {

            _decal.Visible = false;
            return;

        }

        // 高さの割合で濃さと大きさを決める。
        float t = Math.Clamp((position.Y - ground) / _look.FarHeight, 0.0f, 1.0f);
        float size = _radius * 2.0f * float.Lerp(1.0f, _look.FarScale, t);
        _decal.Visible = true;
        _decal.Opacity = float.Lerp(_look.NearOpacity, _look.FarOpacity, t);
        _decal.Transform.Position[0] = position.X;
        _decal.Transform.Position[1] = ground;
        _decal.Transform.Position[2] = position.Z;
        _decal.Transform.Scale[0] = size;
        _decal.Transform.Scale[1] = _look.ProjectionHeight;
        _decal.Transform.Scale[2] = size;

    }
    /// <summary>
    /// 影の投影を解放する。
    /// </summary>
    public void Dispose() {

        _decal.Dispose();

    }

}
