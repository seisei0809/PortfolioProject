using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 完成した部品の所有と再戦・停止・破棄を接続する。
/// </summary>
internal sealed class PlayerRuntime : IDisposable {

    /// <summary>
    /// 構築済みの部品と所有関係を保持する。
    /// </summary>
    private readonly PlayerRuntimeParts _parts;
    /// <summary>
    /// Frameの更新順を調整する部品を保持する。
    /// </summary>
    private readonly PlayerFrameUpdate _frames;
    /// <summary>
    /// 被弾・回避成立のState遷移を調整する部品を保持する。
    /// </summary>
    private readonly PlayerDamageResponse _damage;

    /// <summary>
    /// 表示窓口を取得する。
    /// </summary>
    internal PlayerStatusPresenter Status => _parts.Status;
    /// <summary>
    /// Animationを操作できるかを取得する。
    /// </summary>
    internal bool IsReady => _parts.Animator.IsReady;
    /// <summary>
    /// 非LoopのAnimationが最後まで再生されたかを取得する。
    /// </summary>
    internal bool IsPoseFinished => _parts.Animator.IsFinished;
    /// <summary>
    /// 現在の行動名を取得する。
    /// </summary>
    internal string StateName => _parts.Machine.Current?.DisplayName ?? _parts.Profile.States[nameof(PlayerLocomotionState)].DisplayName;
    /// <summary>
    /// 現在の属性IDを取得する。
    /// </summary>
    internal string Element => _parts.Elements.Current.Id;
    /// <summary>
    /// 現在選択している独立スキルを取得する。
    /// </summary>
    internal PlayerSkill CurrentSkill => _parts.Skills.Current(Element);
    /// <summary>
    /// スキル固有の行動を実行中かを取得する。
    /// </summary>
    internal bool SkillActionActive => _parts.Machine.Current?.IsSkill == true;
    /// <summary>
    /// ジャスト回避の世界演出が有効かを取得する。
    /// </summary>
    internal bool JustDodgeActive => _parts.JustDodge.Active;
    /// <summary>
    /// チュートリアルへ、現在の行動と実際のコンボ受付だけを読み取り専用で渡す。
    /// </summary>
    internal PlayerTrainingSnapshot TrainingSnapshot {

        get {

            PlayerTrainingTraits traits = _parts.Machine.Current is PlayerState state ? state.TrainingTraits : default;
            return new(IsReady, traits.Locomotion, _parts.Actor.Motor.IsGrounded,
                traits.NormalAttack, traits.HeavyAttack, traits.Dodge, _parts.Airborne.JumpCount,
                _parts.Actions.AttackSerial, traits.ComboAttack && _parts.Timeline.CanCancelInto("attack"));

        }

    }
    /// <summary>
    /// 出撃前に選択した属性を表示と戦闘の部品へ設定する。
    /// </summary>
    /// <param name="id">Profileへ登録された属性ID</param>
    internal void SelectElement(string id) {

        _parts.Elements.Set(id);
        _parts.Stamina.Refill();

    }
    /// <summary>
    /// 無敵時間窓の中、またはジャスト回避の演出（ウィッチタイム）が有効な間かを取得する。演出の有効判定と同じ述語なので、終了と同時に無敵も終わる。
    /// </summary>
    internal bool Invulnerable => _parts.Timeline.Active(TimelineWindowType.Invincible) is not null || _parts.JustDodge.Active;
    /// <summary>
    /// 未消費の行動入力だけを破棄する。
    /// </summary>
    internal void ClearActionInput() => _parts.Input.Clear();
    /// <summary>
    /// 完成した部品を受け取り、更新と被弾の窓口を組み立てる。
    /// </summary>
    /// <param name="parts">Composition Rootで完成した部品</param>
    internal PlayerRuntime(PlayerRuntimeParts parts) {

        _parts = parts;
        _frames = new(parts);
        _damage = new(parts);

    }

    /// <summary>
    /// 行動を終了し、所有する表示Resourceを解放する。
    /// </summary>
    public void Dispose() {

        _parts.Skills.EndEncounter();
        _parts.Machine.Stop();
        _parts.Actions.EndAirPlatform();
        _parts.JustDodge.Reset();
        _parts.Presentation.Dispose();
        _parts.Skills.CancelJustDodgeBonuses();

    }

    /// <summary>
    /// 演出中の入力ロックを切り替える。ロックする時は、進行中の行動を止めて地上の待機へ戻す。
    /// </summary>
    /// <param name="locked">入力を受け付けないか</param>
    /// <param name="preserveAirborne">ジャンプと空中行動の使用履歴を保つか</param>
    internal void SetInputLocked(bool locked, bool preserveAirborne = false) {

        _frames.InputLocked = locked;
        if (!locked || !IsReady) {

            return;

        }

        StopActionState(preserveAirborne);
        _parts.Timeline.Stop();
        _parts.Actions.EnterLocomotion();

    }
    /// <summary>
    /// 空中攻撃や回避で使う足場と重力を切り替える。
    /// </summary>
    /// <param name="active">足場を出すか</param>
    internal void SetAirPlatform(bool active) {

        if (active) {

            _parts.Actions.ShowAirPlatform();

        }
        else {

            _parts.Actions.EndAirPlatform();

        }

    }
    /// <summary>
    /// 更新部品へこのFrameの実時間とHit Stopを渡す。
    /// </summary>
    /// <param name="deltaSeconds">実時間の秒数</param>
    /// <param name="consumeHitStop">Hit Stopを差し引く関数</param>
    internal void Update(float deltaSeconds, Func<float, float> consumeHitStop) => _frames.Update(deltaSeconds, consumeHitStop);
    /// <summary>
    /// 描画直前の表示同期を行う。
    /// </summary>
    internal void Render() => _parts.Presentation.Render();
    /// <summary>
    /// 状態と一時表示を解除する。
    /// </summary>
    internal void ClearPresentation() {

        _parts.ClearPresentation();

    }
    /// <summary>
    /// HP・ゲージ・再使用待ちを維持し、蓄積・領域・回避特典・時間演出を解除する。
    /// </summary>
    internal void ClearEncounterEffects() {

        _parts.Skills.EndEncounter();
        _parts.Skills.CancelJustDodgeBonuses();
        _parts.JustDodge.Reset();

    }
    /// <summary>
    /// 敵を止める・引き寄せるスキルの領域だけを解除する。蓄積・回避特典・時間演出は残す。
    /// </summary>
    internal void ReleaseRestraints() => _parts.Skills.ReleaseRestraints();
    /// <summary>
    /// 受けたDamageを被弾応答へ渡す。
    /// </summary>
    /// <param name="damage">受けたDamage</param>
    internal void OnDamaged(DamageInfo damage) => _damage.OnDamaged(damage);
    /// <summary>
    /// 回避した攻撃者を被弾応答へ渡す。
    /// </summary>
    /// <param name="attacker">回避した相手</param>
    internal void OnAttackEvaded(Character attacker) => _damage.OnAttackEvaded(attacker);
    /// <summary>
    /// 演出のために、行動の表情より優先する表情を指定または解除する。
    /// </summary>
    /// <param name="expression">face.expressionsに登録された表情id。解除する時はnull</param>
    internal void SetExpressionOverride(string? expression) => _parts.Presentation.Expressions.SetOverride(expression);
    /// <summary>
    /// Lock-on対象を直接決める。演出の後に、演出の前の対象へ戻すために使う。nullなら解除する。
    /// </summary>
    /// <param name="target">新しいLock-on対象</param>
    internal void SetLockOnTarget(LockOnTarget? target) => _parts.LockOn.Lock(target);
    /// <summary>
    /// 演出用のClipを一度再生し、終了した姿勢を保持する。
    /// </summary>
    /// <param name="clip">再生するClip名</param>
    /// <param name="loop">終了後も繰り返すか</param>
    /// <param name="speed">再生速度の倍率（1で通常速度）</param>
    internal void PlayPose(string clip, bool loop = false,
        float speed = 1.0f) => _parts.Animator.Play(new AnimationPlayback() { Clip = clip, Loop = loop, Restart = true, Speed = speed });
    /// <summary>
    /// 台本の途中開始の指定を、合図を通過してからの経過も含めて再生位置に反映する。
    /// </summary>
    /// <param name="cue">Clipの再生条件と開始位置</param>
    /// <param name="time">現在の台本時刻</param>
    /// <param name="seek">合図の始点から指定時刻までの再生位置を直接求めるか</param>
    internal void PlayCinematicPose(CinematicAnimationCue cue, float time, bool seek = false) {

        // 先頭からの再生では通常のブレンドを保ち、途中開始の時だけ台本の姿勢へ合わせる。
        if (!seek && cue.StartTime <= 0.0f) {

            PlayPose(cue.Clip, cue.Loop, cue.Speed);
            return;

        }

        float seconds = cue.StartTime + (time - cue.Time) * cue.Speed;
        _parts.Animator.PlayFrom(new AnimationPlayback { Clip = cue.Clip, Loop = cue.Loop, Speed = cue.Speed, Restart = seek }, seconds);

    }
    /// <summary>
    /// 演出の合図で変更した時間グループをAnimatorへ渡す。
    /// </summary>
    internal void RefreshAnimationTimeScale() => _parts.Animator.TimeScale = _parts.Actor.TimeScale;
    /// <summary>
    /// 演出用に再生中のClipの再生速度だけを変える。
    /// </summary>
    /// <param name="speed">再生速度</param>
    internal void SetPoseSpeed(float speed) => _parts.Animator.SetSpeed(speed);
    /// <summary>
    /// 既存Clipの指定時刻の構えを演出用に保持する。
    /// </summary>
    /// <param name="clip">使用する既存Clip</param>
    /// <param name="seconds">Clip内の実秒数</param>
    internal void HoldPose(string clip, float seconds) => _parts.Animator.HoldPose(clip, seconds);
    /// <summary>
    /// 通常Stateとの競合を止め、解除時は現在位置から通常の行動へ戻す。
    /// </summary>
    /// <param name="active">専用Poseを所有するか</param>
    internal void SetCinematicPose(bool active) {

        _frames.CinematicPose = active;
        _parts.Actor.Motor.SuspendWallRecovery = active;
        if (!active && IsReady) {

            _parts.Animator.SetPaused(false);
            if (_parts.Actor.IsAlive) {

                _parts.Actions.EnterLocomotion();

            }
            else {

                _parts.Actions.ChangeState(_parts.Dead);

            }

        }

    }
    /// <summary>
    /// 自動回避に既存の画面効果と時間演出を適用または解除する。
    /// </summary>
    /// <param name="attacker">開始時の相手。nullは解除</param>
    internal void ShowCinematicDodge(Character? attacker) {

        if (attacker is null) {

            _parts.JustDodge.Reset();

        }
        else {

            _parts.JustDodge.TriggerPresentation(attacker);

        }

    }
    /// <summary>
    /// Hit Stopに合わせてClipを一時停止する。
    /// </summary>
    /// <param name="stopped">停止中か</param>
    internal void SetPaused(bool stopped) => _parts.Animator.SetPaused(stopped);
    /// <summary>
    /// 再戦で操作と行動の履歴を戻す。
    /// </summary>
    internal void Reset() {

        _frames.InputLocked = false;
        _frames.CinematicPose = false;
        _parts.Actor.Motor.SuspendWallRecovery = false;
        StopActionState();
        _parts.Grounding.Reset();
        _parts.LockOn.Clear();
        _parts.Animator.Reset();
        _parts.Skills.Reset();
        _parts.Stamina.Refill();
        _parts.Timeline.Stop();
        if (IsReady) {

            _parts.Actions.EnterLocomotion();

        }

    }

    /// <summary>
    /// 進行中の行動・入力・コンボ・空中の状態を止める。地上の待機への移動と時間停止は呼び出し元が行う。
    /// </summary>
    /// <param name="preserveAirborne">ジャンプと空中行動の使用履歴を保つか</param>
    private void StopActionState(bool preserveAirborne = false) {

        ClearPresentation();
        _parts.Machine.Stop();
        _parts.Input.Clear();
        _parts.Combo.Reset();
        if (!preserveAirborne) {

            _parts.Airborne.Reset();

        }
        _parts.ActionContext.StopHorizontalMotion();
        _parts.Actions.EndAirPlatform();

    }

}

