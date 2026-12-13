using System.Numerics;
using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 地形への複数RayでKinematic水平移動の壁抜けを防ぎ、壁沿いへ滑らせる。
/// </summary>
internal sealed class CharacterCollisionMovement {

    /// <summary>
    /// 地形専用の問い合わせ先を保持する。
    /// </summary>
    private readonly Raycast _raycast;
    /// <summary>
    /// 水平接触の余白に使う身体半径を保持する。
    /// </summary>
    private readonly float _radius;
    /// <summary>
    /// 身体の中心高さを保持する。
    /// </summary>
    private readonly float _height;
    /// <summary>
    /// 論理原点から足元までの高さを保持する。
    /// </summary>
    private readonly float _footOffset;
    /// <summary>
    /// 上れる段差の高さ（m）を保持する。0なら段差を上らない。
    /// </summary>
    private readonly float _stepHeight;
    /// <summary>
    /// 足元すれすれの段差を調べる高さ（足元から）を保持する。
    /// </summary>
    private const float FootClearance = 0.05f;
    /// <summary>
    /// 足元すれすれのRayで壁とみなす面の傾きの上限（法線の上向き成分）を保持する。これより緩い坂は止めない。
    /// </summary>
    private const float SteepNormalY = 0.7f;

    /// <summary>
    /// 同じProfileの身体寸法と既存の地形Queryを使う。
    /// </summary>
    /// <param name="raycast">TriggerとCharacterを除外した地形Query</param>
    /// <param name="settings">身体寸法を持つ検証済み設定</param>
    public CharacterCollisionMovement(Raycast raycast, CharacterSettings settings) {

        _raycast = raycast;
        _radius = settings.BodyRadius;
        _height = settings.HurtboxHeight;
        _footOffset = settings.FootOffset;
        _stepHeight = settings.StepHeight;

    }
    /// <summary>
    /// 移動距離全体を問い合わせ、衝突後の残りを壁の接線方向へ投影する。
    /// </summary>
    /// <param name="position">現在の論理位置</param>
    /// <param name="displacement">水平変位</param>
    /// <returns>地形を突き抜けない移動先</returns>
    public Vector3 Resolve(Vector3 position, Vector3 displacement) {

        for (int pass = 0; pass < 2; ++pass) {

            float length = displacement.Length();
            if (length <= float.Epsilon) {

                break;

            }
            Vector3 direction = displacement / length;
            Vector3 side = GameMath.LeftOf(direction);
            float allowed = length;
            Vector3 normal = Vector3.Zero;
            // 中心と両側、足元すれすれ・足寄り・胴体の高さを調べ、角と薄い壁も拾う。
            // 足元すれすれは、重力を止めた空中移動で足が段差の上面より低い時に側面へ埋まらないようにする。
            for (int lateral = -1; lateral <= 1; ++lateral) {

                for (int level = 0; level < 3; ++level) {

                    float height = level switch { 0 => FootClearance, 1 => _radius, _ => _height };
                    Vector3 origin = position + side * (lateral * _radius) + Vector3.UnitY * (height - _footOffset);
                    if (_raycast.Cast(origin, direction, length + _radius, out RaycastHit hit)
                        && (lateral == 0 || hit.Distance > float.Epsilon)) {

                        // 両端のRayが壁面上から始まる時のinside Hitは接線移動を妨げない。
                        Vector3 planar = GameMath.Flat(hit.Normal);
                        bool wall = level != 0 || MathF.Abs(hit.Normal.Y) < SteepNormalY;
                        if (wall && height <= _stepHeight && IsStep(position + side * (lateral * _radius), direction, hit)) {

                            continue;

                        }
                        if (wall && planar.LengthSquared() > float.Epsilon && Vector3.Dot(planar, direction) < 0) {

                            float distance = Math.Max(0, hit.Distance - _radius);
                            if (distance < allowed) {

                                allowed = distance;
                                normal = Vector3.Normalize(planar);

                            }

                        }

                    }

                }

            }
            position += direction * allowed;
            displacement -= direction * allowed;
            if (normal == Vector3.Zero) {

                break;

            }
            displacement -= normal * Math.Min(0, Vector3.Dot(displacement, normal));

        }
        return position;

    }

    /// <summary>
    /// 足元の高さで当たった面が、上れる低い段差かを調べる。
    /// 進む向きの前へ、足元から上れる高さでRayを撃って当たらないことを確かめ、当たった面の少し先の上から下へRayを撃って段の上面を探す。
    /// 上面が上れる高さ以内で、平らなら段差として扱う。上った高さは地面探しが次の接地で合わせる。
    /// </summary>
    /// <param name="foot">Rayを撃った位置の足元（論理位置、Yは足元からfootOffsetを引く前）</param>
    /// <param name="direction">進む水平の向き</param>
    /// <param name="hit">足元の高さのRayが当たった面</param>
    /// <returns>上れる段差ならtrue</returns>
    private bool IsStep(Vector3 foot, Vector3 direction, in RaycastHit hit) {

        float feet = foot.Y - _footOffset;
        // 上れる高さの少し上を前へ撃ち、同じ距離付近で当たるなら壁（段差より高い）。
        Vector3 high = new(foot.X, feet + _stepHeight + 0.02f, foot.Z);
        if (_raycast.Cast(high, direction, hit.Distance + _radius, out RaycastHit upper) && upper.Distance <= hit.Distance + 0.25f) {

            return false;

        }
        // 当たった面の少し先の上から下へ撃ち、段の上面を探す。
        Vector3 above = new(hit.Position.X + direction.X * 0.08f, feet + _stepHeight + 0.02f, hit.Position.Z + direction.Z * 0.08f);
        if (!_raycast.Cast(above, -Vector3.UnitY, _stepHeight + 0.1f, out RaycastHit top) || top.Normal.Y < SteepNormalY) {

            return false;

        }
        float rise = top.Position.Y - feet;
        return rise > -0.05f && rise <= _stepHeight;

    }

}
