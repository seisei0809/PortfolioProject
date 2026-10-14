using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 重力領域内の敵の位置を所有権付きで保持し、実時間の周期でダメージを与える。
/// </summary>
internal sealed class GravityBindingField {

    /// <summary>
    /// 所有者と戦闘サービスを保持する。
    /// </summary>
    private readonly PlayerSkillContext _owner;
    /// <summary>
    /// 型付きのスキル設定を保持する。
    /// </summary>
    private readonly BlackHoleSkillSettings _skill;
    /// <summary>
    /// 再利用する領域の描画層を保持する。
    /// </summary>
    private readonly GravityBindingVisuals _visuals;
    /// <summary>
    /// 敵ごとに、この領域が所有する位置拘束を保持する。
    /// </summary>
    private readonly Dictionary<Character, CharacterMotor.PositionHold> _holds = [];
    /// <summary>
    /// 同じ領域で再戦した敵を再拘束しないための捕捉履歴を保持する。
    /// </summary>
    private readonly HashSet<Character> _captured = [];
    /// <summary>
    /// 展開時点に固定した領域の中心を保持する。
    /// </summary>
    private Vector3 _center;
    /// <summary>
    /// 展開からの実時間を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 適用済みのダメージ周期数を保持する。
    /// </summary>
    private int _ticks;
    /// <summary>
    /// 領域を展開中かを保持する。
    /// </summary>
    private bool _active;

    /// <summary>
    /// 領域の所有元・設定・表示プールへ接続する。
    /// </summary>
    /// <param name="owner">スキルを使うプレイヤー</param>
    /// <param name="skill">検証済みのスキル設定</param>
    internal GravityBindingField(PlayerSkillContext owner, BlackHoleSkillSettings skill) {

        _owner = owner;
        _skill = skill;
        _visuals = new GravityBindingVisuals(skill, owner.Visuals);

    }
    /// <summary>
    /// 以前の領域を解除し、現在位置に新しい領域を即時展開する。
    /// </summary>
    internal void Activate() {

        Reset();
        _center = _owner.Position;
        _visuals.Show(_center);
        _active = true;

        CaptureEnemies();

    }
    /// <summary>
    /// 侵入した敵を捕らえ、期限内の周期だけを適用してから拘束を解除する。
    /// </summary>
    /// <param name="deltaSeconds">減速やHit Stopに左右されない実時間</param>
    internal void Tick(float deltaSeconds) {

        if (!_active) {

            return;

        }

        GravityBindingSettings settings = _skill.JustDodgeGravity;
        ReleaseInvalidEnemies();
        CaptureEnemies();
        _elapsed = MathF.Min(settings.Duration, _elapsed + deltaSeconds);
        if (_visuals.Update(_elapsed)) {

            foreach (TimelineEvent pressEvent in settings.PressEvents) {

                _owner.Dispatch(new TimelineDispatch { TimelineEvent = pressEvent, Target = null });

            }

        }
        int dueTicks = (int)Math.Floor((double)_elapsed / settings.TickSeconds);
        while (_ticks < dueTicks) {

            ++_ticks;
            foreach (Character enemy in _holds.Keys) {

                if (enemy.CanReceiveDamage) {

                    DamageApplicator.Apply(source: _owner.DamageSource, target: enemy, damage: _owner.Damage.Skill(_skill.Id, BlackHoleDamageKeys.GravityTick), knockback: Vector3.Zero, hitStop: 0, stagger: 0, flinch: false);

                }

            }

        }

        // 最後の周期も期限内に適用し、減速Layerの復帰中でも4秒で解除する。
        if (_elapsed >= settings.Duration) {

            Reset();

        }

    }
    /// <summary>
    /// 自身の位置拘束だけを解除し、領域の表示と履歴を消す。
    /// </summary>
    internal void Reset() {

        foreach (CharacterMotor.PositionHold hold in _holds.Values) {

            hold.Dispose();

        }

        _holds.Clear();
        _captured.Clear();
        _visuals.Hide();

        _active = false;
        _elapsed = 0;
        _ticks = 0;

    }

    /// <summary>
    /// 生存中の敵を水平範囲で選び、入った時点の位置へ固定する。
    /// </summary>
    private void CaptureEnemies() {

        float radius = _skill.JustDodgeGravity.Radius;
        foreach (Character enemy in _owner.Combatants) {

            if (enemy.Team == _owner.Team || !enemy.IsCombatActive || _captured.Contains(enemy)) {

                continue;

            }

            Vector3 offset = enemy.Position - _center;
            if (offset.X * offset.X + offset.Z * offset.Z <= radius * radius) {

                _holds.Add(enemy, enemy.Motor.HoldPosition());
                _captured.Add(enemy);

            }

        }

    }
    /// <summary>
    /// 死亡・無効化・破棄・再戦した敵を周期ダメージと拘束から外す。
    /// </summary>
    private void ReleaseInvalidEnemies() {

        foreach ((Character enemy, CharacterMotor.PositionHold hold) in _holds.ToArray()) {

            if (!enemy.IsCombatActive || !hold.IsActive) {

                hold.Dispose();
                _holds.Remove(enemy);

            }

        }

    }

}
