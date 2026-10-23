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
            // 中心と両側、足寄りと胴体の高さを調べ、角と薄い壁も拾う。
            for (int lateral = -1; lateral <= 1; ++lateral) {

                for (int level = 0; level < 2; ++level) {

                    float height = level == 0 ? _radius : _height;
                    Vector3 origin = position + side * (lateral * _radius) + Vector3.UnitY * (height - _footOffset);
                    if (_raycast.Cast(origin, direction, length + _radius, out RaycastHit hit)
                        && (lateral == 0 || hit.Distance > float.Epsilon)) {

                        // 両端のRayが壁面上から始まる時のinside Hitは接線移動を妨げない。
                        Vector3 planar = new(hit.Normal.X, 0, hit.Normal.Z);
                        if (planar.LengthSquared() > float.Epsilon && Vector3.Dot(planar, direction) < 0) {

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
