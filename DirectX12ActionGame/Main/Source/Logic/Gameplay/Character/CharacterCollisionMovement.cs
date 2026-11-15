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

}
