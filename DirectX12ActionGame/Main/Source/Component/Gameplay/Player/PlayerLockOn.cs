using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// PlayerのLock-on対象を選び、距離や撃破による自動解除を判定する。
/// </summary>
internal sealed class PlayerLockOn {

    /// <summary>
    /// 距離の設定を保持する。
    /// </summary>
    private readonly PlayerLockOnSettings _settings;

    /// <summary>
    /// 現在のLock-on対象を取得する。未Lock時はnull。
    /// </summary>
    internal LockOnTarget? Target { get; private set; }

    /// <summary>
    /// PlayerLockOnを距離設定で初期化する。
    /// </summary>
    /// <param name = "settings">Lock-onの距離設定</param>
    internal PlayerLockOn(PlayerLockOnSettings settings) {

        _settings = settings ?? throw new ArgumentNullException(nameof(settings));

    }
    /// <summary>
    /// Lock-onを切り替える。Lock中なら解除し、未Lockなら最適な候補を選ぶ。
    /// </summary>
    /// <param name = "candidates">Scene内のLock-on候補</param>
    /// <param name = "origin">Playerの位置</param>
    /// <param name = "viewForward">CameraのForward。画面中央に近い敵を優先する</param>
    internal void Toggle(IEnumerable<LockOnTarget> candidates, Vector3 origin, Vector3 viewForward) {

        Target = Target is null ? FindBest(candidates: candidates, origin: origin, forward: viewForward, range: _settings.Range) : null;

    }
    /// <summary>
    /// 対象が倒れた・無効になった・離れすぎた場合にLock-onを解除する。
    /// </summary>
    /// <param name = "origin">Playerの位置</param>
    internal void Validate(Vector3 origin) {

        if (Target is not null && (!Target.IsTargetable || Vector3.Distance(origin, Target.Character.Position) > _settings.BreakRange)) {

            Target = null;

        }

    }
    /// <summary>
    /// 攻撃開始時に向く相手を求める。Lock中は対象、未Lock時は近くの敵を自動で選ぶ。
    /// </summary>
    /// <param name = "candidates">Scene内のLock-on候補</param>
    /// <param name = "origin">Playerの位置</param>
    /// <param name = "preferredDirection">入力方向、または現在のForward</param>
    /// <returns>向く相手。いなければnull</returns>
    internal Character? FindAttackTarget(IEnumerable<LockOnTarget> candidates, Vector3 origin, Vector3 preferredDirection) {

        if (Target is not null) {

            return Target.Character;

        }

        return FindBest(candidates: candidates, origin: origin, forward: preferredDirection, range: _settings.SoftLockRange)?.Character;

    }
    /// <summary>
    /// Lock-onまたは射程と視野角に入る相手を射撃対象に選ぶ。
    /// </summary>
    /// <param name = "candidates">Candidates</param>
    /// <param name = "origin">Rayまたは照準検索を始めるWorld位置</param>
    /// <param name = "forward">World空間の正面単位方向</param>
    /// <param name = "range">対象検索に使う最大距離</param>
    /// <param name = "coneDegrees">ConeDegrees</param>
    /// <returns>FindShotTargetの処理結果</returns>
    internal Character? FindShotTarget(IEnumerable<LockOnTarget> candidates, Vector3 origin, Vector3 forward, float range, float coneDegrees) {

        if (Target is not null) {

            return Target.Character;

        }

        // 正面との角度が円錐の内側にある候補のうち、水平距離が一番近いものを選ぶ。
        Vector3 flatForward = new(forward.X, 0.0f, forward.Z);
        flatForward = flatForward.LengthSquared() > float.Epsilon ? Vector3.Normalize(flatForward) : Vector3.UnitZ;
        float minimumDot = MathF.Cos(coneDegrees * MathF.PI / 180.0f);
        Character? best = null;
        float bestDistance = range;
        foreach (LockOnTarget candidate in candidates) {

            if (!candidate.IsTargetable) {

                continue;

            }

            Vector3 toTarget = candidate.Character.Position - origin;
            toTarget.Y = 0.0f;
            float distance = toTarget.Length();
            if (distance > bestDistance || distance <= float.Epsilon || Vector3.Dot(toTarget / distance, flatForward) < minimumDot) {

                continue;

            }

            bestDistance = distance;
            best = candidate.Character;

        }

        return best;

    }
    /// <summary>
    /// Lock-onを解除する。
    /// </summary>
    internal void Clear() {

        Target = null;

    }

    /// <summary>
    /// 指定位置と向きから候補の距離・正面度を比較して選ぶ。
    /// </summary>
    /// <param name = "candidates">Candidates</param>
    /// <param name = "origin">Rayまたは照準検索を始めるWorld位置</param>
    /// <param name = "forward">World空間の正面単位方向</param>
    /// <param name = "range">対象検索に使う最大距離</param>
    /// <returns>FindBestの処理結果</returns>
    private LockOnTarget? FindBest(IEnumerable<LockOnTarget> candidates, Vector3 origin, Vector3 forward, float range) {

        Vector3 flatForward = new(forward.X, 0.0f, forward.Z);
        flatForward = flatForward.LengthSquared() > float.Epsilon ? Vector3.Normalize(flatForward) : Vector3.UnitZ;
        // 正面にいるほど1に近い向きの一致度から、遠さを少し引いた値で比べる。
        float distanceWeight = _settings.DistanceWeight;
        LockOnTarget? best = null;
        float bestScore = float.NegativeInfinity;
        foreach (LockOnTarget candidate in candidates) {

            if (!candidate.IsTargetable) {

                continue;

            }

            Vector3 toTarget = candidate.Character.Position - origin;
            toTarget.Y = 0.0f;
            float distance = toTarget.Length();
            if (distance > range) {

                continue;

            }

            float facing = distance > float.Epsilon ? Vector3.Dot(toTarget / distance, flatForward) : 1.0f;
            float score = facing - distance / range * distanceWeight;
            if (score > bestScore) {

                bestScore = score;
                best = candidate;

            }

        }

        return best;

    }

}
