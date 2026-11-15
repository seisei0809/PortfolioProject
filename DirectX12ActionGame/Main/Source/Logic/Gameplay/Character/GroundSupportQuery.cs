using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 実際の床の高さを問い合わせ、足元を支える範囲と崖を越えない移動の終点を求める。
/// </summary>
internal sealed class GroundSupportQuery {

    /// <summary>
    /// 足元の位置と下へ探す距離から、床の高さを返す処理を保持する。
    /// </summary>
    private readonly Func<Vector3, float, float?> probe;
    /// <summary>
    /// 高速移動でも途中の欠け目を調べる、水平の検査間隔の上限（m）。
    /// </summary>
    private const float MaximumSpacing = 0.25f;

    /// <summary>
    /// 使用者の地形検索条件を持つ問い合わせ先を受け取る。
    /// </summary>
    /// <param name="groundProbe">足元のWorld位置と検索距離から床の高さを返す関数</param>
    internal GroundSupportQuery(Func<Vector3, float, float?> groundProbe) {

        ArgumentValidation.NotNull(groundProbe);
        probe = groundProbe;

    }
    /// <summary>
    /// 足元の中心と周囲に、許容する高低差の床があるかを調べる。
    /// </summary>
    /// <param name="feet">基準にする足元のWorld位置</param>
    /// <param name="margin">縁から離す距離</param>
    /// <param name="heightTolerance">支持面に許す高低差</param>
    /// <returns>指定の範囲が床に支えられている場合はtrue</returns>
    internal bool Supports(Vector3 feet, float margin, float heightTolerance) {

        if (!SupportsPoint(feet, heightTolerance)) {

            return false;

        }
        if (margin <= 0) {

            return true;

        }
        ReadOnlySpan<Vector3> offsets = [Vector3.UnitX * margin, -Vector3.UnitX * margin,
            Vector3.UnitZ * margin, -Vector3.UnitZ * margin];
        foreach (Vector3 offset in offsets) {

            if (!SupportsPoint(feet + offset, heightTolerance)) {

                return false;

            }

        }
        return true;

    }
    /// <summary>
    /// 直線上を分割して床を調べ、最初の欠け目の手前まで移動を収める。
    /// </summary>
    /// <param name="from">移動前の足元</param>
    /// <param name="to">希望する移動先の足元</param>
    /// <param name="margin">縁から離す距離</param>
    /// <param name="heightTolerance">同じ床として許す高低差</param>
    /// <returns>床が続く範囲の最後の位置</returns>
    internal Vector3 Limit(Vector3 from, Vector3 to, float margin, float heightTolerance) {

        if (!SupportsPoint(from, heightTolerance)) {

            return from;

        }
        // 縁ぎりぎりで開始した場合も、中心の支持を守りながら床の内側へ戻れるようにする。
        float effectiveMargin = Supports(from, margin, heightTolerance) ? margin : 0;
        float spacing = Math.Min(MaximumSpacing, Math.Max(margin * 0.5f, 0.025f));
        int steps = Math.Max(1, (int)MathF.Ceiling(GameMath.Flat(to - from).Length() / spacing));
        Vector3 result = from;
        for (int step = 1; step <= steps; ++step) {

            Vector3 point = Vector3.Lerp(from, to, (float)step / steps);
            if (!Supports(point, effectiveMargin, heightTolerance)) {

                break;

            }
            result = point;

        }
        return result;

    }
    /// <summary>
    /// 低い別の床を、崖の先に続く足場と取り違えないよう高さを確かめる。
    /// </summary>
    /// <param name="feet">調べる足元</param>
    /// <param name="tolerance">許容する高低差</param>
    /// <returns>近い高さに床がある場合はtrue</returns>
    private bool SupportsPoint(Vector3 feet, float tolerance) => probe(feet, tolerance) is float height
        && float.IsFinite(height) && Math.Abs(height - feet.Y) <= tolerance;

}
