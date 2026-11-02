using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 被弾とジャスト回避の通知から、開始するStateと表示の解除を決める。
/// </summary>
internal sealed class PlayerDamageResponse {

    /// <summary>
    /// 被弾時に必要な完成済み部品を保持する。
    /// </summary>
    private readonly PlayerRuntimeParts _parts;

    /// <summary>
    /// 被弾と回避を接続する部品を受け取る。
    /// </summary>
    /// <param name = "parts">生成・演出・状態遷移の部品</param>
    internal PlayerDamageResponse(PlayerRuntimeParts parts) {

        _parts = parts;

    }
    /// <summary>
    /// 被弾情報を新しいStateへ固定する。
    /// </summary>
    /// <param name = "damage">被弾情報</param>
    internal void OnDamaged(DamageInfo damage) {

        if (!_parts.Actor.IsAlive) {

            _parts.Skills.EndEncounter();
            _parts.ClearPresentation();
            _parts.Actions.ChangeState(_parts.Dead);
            return;

        }

        if (damage.Flinch && _parts.Timeline.Active(TimelineWindowType.SuperArmor) is null && _parts.Machine.Current?.PreventsFlinch != true) {

            _parts.Actions.ChangeState(_parts.States.Create<PlayerHitState, HitArguments>(new(damage, _parts.HitTimeline)));

        }

    }
    /// <summary>
    /// 回避中の実命中から成立を配信し、固定方向へ跳ぶ。
    /// </summary>
    /// <param name = "attacker">回避した相手</param>
    internal void OnAttackEvaded(Character attacker) {

        if (_parts.Machine.Current is not PlayerState { AllowsJustDodge: true }) {

            return;

        }

        // 展開中の無敵で避けた通知は、新しい後退動作や属性ボーナスへつなげない。
        if (!_parts.JustDodge.TryTrigger(attacker)) {

            return;

        }
        Vector3 direction = GameMath.FlatDirection(_parts.Actor.Position - attacker.Position,
            PlayerThresholds.DegenerateDirectionSquared, -_parts.Actor.Forward);
        _parts.Actions.ChangeState(_parts.States.Create<JustDodgeState, JustDodgeArguments>(new(_parts.JustDodgeTimeline,
            direction, -direction)));

    }

}
