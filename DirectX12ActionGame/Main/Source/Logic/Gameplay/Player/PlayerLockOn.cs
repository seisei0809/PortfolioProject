using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// PlayerのLock-on対象を選び、設定された解除条件を判定する。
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

        _settings = settings ?? throw new ArgumentNullException(nameof(settings), "参照にはnullを指定できません。");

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
    /// 対象の死亡・無効化を確認し、解除距離が指定されている場合だけ距離も調べる。
    /// </summary>
    /// <param name = "origin">Playerの位置</param>
    internal void Validate(Vector3 origin) {

        if (Target is not null && (!Target.IsTargetable || (_settings.BreakRange is float limit && Vector3.Distance(origin,
            Target.Character.Position) > limit))) {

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
    /// Lock-on中の相手を優先し、未Lock時は水平の射程と左右の許容角に入る相手を射撃対象に選ぶ。
    /// </summary>
    /// <param name = "candidates">Candidates</param>
    /// <param name = "origin">Rayまたは照準検索を始めるWorld位置</param>
    /// <param name = "forward">World空間の正面単位方向</param>
    /// <param name = "range">対象検索に使う最大距離</param>
    /// <param name = "coneDegrees">正面から左右それぞれに許容する水平角（度）。上下の角度は制限しない</param>
    /// <returns>射撃対象。条件に入る相手がいなければnull</returns>
    internal Character? FindShotTarget(IEnumerable<LockOnTarget> candidates, Vector3 origin, Vector3 forward,
        float range, float coneDegrees) {

        if (Target is not null) {

            return Target.Character;

        }

        // 高さを除いた正面との角度で絞り、水平距離が一番近い候補を選ぶ。
        Vector3 flatForward = GameMath.Flat(forward);
        flatForward = flatForward.LengthSquared() > float.Epsilon ? Vector3.Normalize(flatForward) : Vector3.UnitZ;
        float minimumDot = MathF.Cos(GameMath.DegreesToRadians(coneDegrees));
        Character? best = null;
        float bestDistance = range;
        foreach (LockOnTarget candidate in candidates) {

            if (!candidate.IsTargetable) {

                continue;

            }

            Vector3 toTarget = GameMath.Flat(candidate.Character.Position - origin);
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
    /// 対象を直接決める。狙えない対象やnullなら解除する。
    /// </summary>
    /// <param name="target">新しい対象</param>
    internal void Lock(LockOnTarget? target) => Target = target is { IsTargetable: true } ? target : null;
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

        Vector3 flatForward = GameMath.Flat(forward);
        flatForward = flatForward.LengthSquared() > float.Epsilon ? Vector3.Normalize(flatForward) : Vector3.UnitZ;
        // 正面にいるほど1に近い向きの一致度から、遠さを少し引いた値で比べる。
        float distanceWeight = _settings.DistanceWeight;
        LockOnTarget? best = null;
        float bestScore = float.NegativeInfinity;
        foreach (LockOnTarget candidate in candidates) {

            if (!candidate.IsTargetable) {

                continue;

            }

            Vector3 toTarget = GameMath.Flat(candidate.Character.Position - origin);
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
