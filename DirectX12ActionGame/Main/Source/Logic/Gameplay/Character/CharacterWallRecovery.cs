using System.Numerics;
using Seisei3DActionGame.Native;
using Seisei3DActionGame.Physics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 地形との浅い重なりを調べ、床の高さを変えずに壁の外へ戻す。
/// </summary>
internal sealed class CharacterWallRecovery {

    /// <summary>
    /// 足元の装飾や接地面を重なり検査へ含めない余白を保持する。
    /// </summary>
    private const float FootClearance = 0.05f;
    /// <summary>
    /// 床と天井を除外する法線の上下成分の上限を保持する。
    /// </summary>
    private const float WallNormalY = 0.7f;
    /// <summary>
    /// 壁の表面に残る計算誤差を避ける余白を保持する。
    /// </summary>
    private const float Skin = 0.001f;
    /// <summary>
    /// 角で複数の壁へ順に当たる場合の反復上限を保持する。
    /// </summary>
    private const int MaximumPasses = 4;
    /// <summary>
    /// Nativeの形状問い合わせ先を保持する。
    /// </summary>
    private readonly CoreRuntime _core;
    /// <summary>
    /// 既存の壁Raycastと同じ対象を調べる設定を保持する。
    /// </summary>
    private readonly Raycast _raycast;
    /// <summary>
    /// 水平移動で使う身体半径を保持する。
    /// </summary>
    private readonly float _radius;
    /// <summary>
    /// 論理中心からカプセルの下端の球の中心までの高さを保持する。
    /// </summary>
    private readonly float _bottom;
    /// <summary>
    /// 論理中心からカプセルの上端の球の中心までの高さを保持する。
    /// </summary>
    private readonly float _top;
    /// <summary>
    /// 重なりの結果配列を生成時に確保し、次のFrameでも再利用する。
    /// </summary>
    private PhysicsPenetration[] _hits = new PhysicsPenetration[16];

    /// <summary>
    /// 最後に壁との重なりがないと確認した論理中心を保持する。
    /// </summary>
    private Vector3 _clearPosition;
    /// <summary>
    /// 同じ高さで連続する移動を確かめるための位置があるかを保持する。
    /// </summary>
    private bool _hasClearPosition;
    /// <summary>
    /// 既存の移動半径と身体中心の高さから、問い合わせ用の形状を組み立てる。
    /// </summary>
    /// <param name="core">問い合わせ先</param>
    /// <param name="raycast">対象を絞り込む既存のRaycast</param>
    /// <param name="settings">身体寸法</param>
    internal CharacterWallRecovery(CoreRuntime core, Raycast raycast, CharacterSettings settings) {

        _core = core;
        _raycast = raycast;
        _radius = settings.BodyRadius;
        // 上れる段差の高さより下は段差の上りに任せ、段の角を壁として押し戻さない。
        _bottom = Math.Max(FootClearance, settings.StepHeight) + _radius - settings.FootOffset;
        _top = Math.Max(_bottom, settings.HurtboxHeight * 2.0f - FootClearance - _radius - settings.FootOffset);

    }
    /// <summary>
    /// 壁から必要な距離だけ水平に戻す。床・天井による上下方向の解消は接地へ任せる。
    /// </summary>
    /// <param name="position">現在の論理中心</param>
    /// <returns>高さを変えずに補正した論理中心</returns>
    internal Vector3 Resolve(Vector3 position) {

        if (_radius <= 0.0f) {

            return position;

        }
        if (_hasClearPosition && MathF.Abs(position.Y - _clearPosition.Y) <= Skin) {

            position = ConstrainFromClearPosition(position);
            if (_hasClearPosition) {

                // 経路上で確認済みの位置を、表裏が曖昧な接触情報で再び動かさない。
                _clearPosition = position;
                return position;

            }

        }
        else {

            _hasClearPosition = false;

        }
        for (int pass = 0; pass < MaximumPasses; ++pass) {

            int count = ReadPenetrations(position);
            // 形状全体の解消方向と各面の外側を確かめ、実際に壁の外へ戻れる近い候補を選ぶ。
            Vector3 correction = Vector3.Zero;
            for (int i = 0; i < count; ++i) {

                PhysicsPenetration hit = _hits[i];
                Vector3 flat = GameMath.Flat(hit.Direction);
                if (MathF.Abs(hit.Direction.Y) >= WallNormalY
                    || flat.LengthSquared() <= float.Epsilon) {

                    continue;

                }
                Vector3 candidate = flat * ((hit.Depth + Skin) / flat.LengthSquared());
                candidate = RefineWallCorrection(position, candidate, count);
                if (correction == Vector3.Zero || candidate.LengthSquared() < correction.LengthSquared()) {

                    correction = candidate;

                }

            }
            if (correction == Vector3.Zero && count > 0) {

                // 最小解消方向が上下でも、同じMeshの側面へ重なっている場合だけ横へ戻す。
                correction = FindNearbyWallCorrection(position, count);

            }
            if (correction == Vector3.Zero) {

                break;

            }
            position += correction;

        }
        if (!TouchesWall(position)) {

            _clearPosition = position;
            _hasClearPosition = true;

        }
        return position;

    }
    /// <summary>
    /// 直接配置や再戦の前後で、以前の場所への経路を検査しないよう履歴を捨てる。
    /// </summary>
    internal void Reset() {

        _hasClearPosition = false;

    }
    /// <summary>
    /// 同じ高さの移動経路を身体半径より細かく調べ、最初に壁へ重なる手前へ位置を戻す。
    /// </summary>
    /// <param name="position">今回の移動先</param>
    /// <returns>直前の安全な位置から連続して移動できる位置</returns>
    private Vector3 ConstrainFromClearPosition(Vector3 position) {

        Vector3 from = _clearPosition;
        if (TouchesWall(from)) {

            // 足場が動いて開始位置も壁へ入った場合は、接触面からの押し戻しへ任せる。
            _hasClearPosition = false;
            return position;

        }
        Vector3 delta = position - from;
        int steps = Math.Max(1, (int)MathF.Ceiling(delta.Length() / Math.Max(_radius * 0.5f, Skin)));
        Vector3 previous = from;
        for (int step = 1; step <= steps; ++step) {

            Vector3 next = from + delta * ((float)step / steps);
            if (TouchesWall(next)) {

                // 接触した短い区間だけを詰め、毎回前のFrameの位置まで戻してしまうのを避ける。
                Vector3 blocked = next;
                for (int search = 0; search < 10; ++search) {

                    Vector3 middle = (previous + blocked) * 0.5f;
                    if (TouchesWall(middle)) {

                        blocked = middle;

                    }
                    else {

                        previous = middle;

                    }

                }
                return previous;

            }
            previous = next;

        }
        return position;

    }
    /// <summary>
    /// 身体の位置で側面との重なりが残っているかを調べる。床と天井だけの接触は含めない。
    /// </summary>
    /// <param name="position">調べる論理中心</param>
    /// <returns>側面との重なりがあればtrue</returns>
    private bool TouchesWall(Vector3 position) {

        int count = ReadPenetrations(position);
        for (int i = 0; i < count; ++i) {

            if (_hits[i].Depth > Skin && MathF.Abs(_hits[i].Direction.Y) < WallNormalY) {

                return true;

            }

        }
        return false;

    }
    /// <summary>
    /// 身体と同じ範囲の接触候補を再利用配列へ集め、容量が足りない場合だけ拡張する。
    /// </summary>
    /// <param name="position">調べる論理中心</param>
    /// <returns>有効な接触候補数</returns>
    private int ReadPenetrations(Vector3 position) {

        PhysicsCapsuleQuery query = new() {

            Point0 = position + Vector3.UnitY * _bottom,
            Point1 = position + Vector3.UnitY * _top,
            Radius = _radius,
            Filter = _raycast.Filter

        };
        int count = _core.GetCapsulePenetrations(query, _hits);
        if (count > _hits.Length) {

            Array.Resize(ref _hits, count);
            count = _core.GetCapsulePenetrations(query, _hits);

        }
        return count;

    }
    /// <summary>
    /// 段になったMeshの別の面も外側から調べ、反対向きの接触による押し戻しの往復を防ぐ。
    /// </summary>
    /// <param name="position">補正前の論理中心</param>
    /// <param name="correction">接触面から求めた補正量</param>
    /// <param name="count">接触結果の有効件数</param>
    /// <returns>身体の高さを覆う壁の外側までの補正量</returns>
    private Vector3 RefineWallCorrection(Vector3 position, Vector3 correction, int count) {

        float distance = correction.Length();
        Vector3 outward = correction / distance;
        float reach = _radius + distance + FootClearance;
        for (int level = 0; level < 3 + count * 3; ++level) {

            float height;
            if (level < 3) {

                height = level switch { 0 => _bottom, 1 => (_bottom + _top) * 0.5f, _ => _top };

            }
            else {

                // 薄い縁は固定の高さの間へ入るため、実際に接触した高さでも確かめる。
                int index = (level - 3) / 3;
                int offset = (level - 3) % 3 - 1;
                height = _hits[index].Position.Y - position.Y + offset * Skin;
                bool duplicate = false;
                for (int previous = 0; previous < index; ++previous) {

                    if (MathF.Abs(_hits[previous].Position.Y - _hits[index].Position.Y) < Skin) {

                        duplicate = true;
                        break;

                    }

                }
                if (duplicate) {

                    continue;

                }

            }
            Vector3 origin = position + outward * reach + Vector3.UnitY * height;
            if (_raycast.Cast(origin, -outward, reach + _radius, out RaycastHit hit)
                && hit.Distance > Skin && MathF.Abs(hit.Normal.Y) < WallNormalY) {

                Vector3 normal = Vector3.Normalize(GameMath.Flat(hit.Normal));
                float projection = Vector3.Dot(normal, outward);
                if (projection > 0.1f) {

                    float gap = Vector3.Dot(position + Vector3.UnitY * height - hit.Position, normal);
                    distance = Math.Max(distance, (_radius - gap + Skin) / projection);

                }

            }

        }
        return outward * distance;

    }
    /// <summary>
    /// 接触している時だけ周囲の側面を外側から調べ、戻せる近い方向を探す。
    /// </summary>
    /// <param name="position">現在の論理中心</param>
    /// <param name="count">接触結果の有効件数</param>
    /// <returns>近い側面の外へ戻す最小の補正量。側面がなければ0</returns>
    private Vector3 FindNearbyWallCorrection(Vector3 position, int count) {

        Vector3 nearest = Vector3.Zero;
        for (int direction = 0; direction < 8; ++direction) {

            Vector3 candidate = RefineWallCorrection(position, GameMath.DirectionFromYaw(direction * 45.0f) * Skin, count);
            if (candidate.LengthSquared() <= Skin * Skin * 2.0f) {

                continue;

            }
            if (nearest == Vector3.Zero || candidate.LengthSquared() < nearest.LengthSquared()) {

                nearest = candidate;

            }

        }
        return nearest;

    }

}
