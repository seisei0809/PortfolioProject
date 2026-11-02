using Seisei3DActionGame.Data;
using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 各ボーダー突破後の強化。真正面の顔アップから、気と衝撃波の放出と同時に全身へ引く。
/// </summary>
internal sealed class OrcEmpowerState : IOrcBossState {

    /// <summary>
    /// カットインの経過秒数を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 咆哮の後の待ち残り秒数を保持する。
    /// </summary>
    private float _holdRemaining;
    /// <summary>
    /// 咆哮が終わったかを保持する。
    /// </summary>
    private bool _roared;
    /// <summary>
    /// 放出の合図を伝える専用カメラを保持する。
    /// </summary>
    private OrcEmpowerCameraShot? _shot;

    /// <summary>
    /// 表示用の状態名を取得する。
    /// </summary>
    public string DisplayName => "Empower";
    /// <summary>
    /// 強化カットインの最中は被弾の反応を受けない。
    /// </summary>
    public bool ReactsToDamage => false;
    /// <summary>
    /// 放出の後にだけオーラを出し、それまでは出さない。
    /// </summary>
    public BossAuraMode AuraMode => IsReleased ? BossAuraMode.Follow : BossAuraMode.Hidden;

    /// <summary>
    /// 気を放出して持続オーラが有効になったかを取得する。
    /// </summary>
    internal bool IsReleased { get; private set; }

    /// <summary>
    /// 操作と被弾を止め、真正面の顔アップで強化の構えを始める。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Enter(OrcBossController owner) {

        owner.Strikes.Clear();
        owner.BannerRemaining = 0.0f;
        owner.ScriptedInvulnerable = true;
        owner.Player.ExternallyInvulnerable = true;
        owner.Player.SetControlLocked(true);
        IsReleased = false;
        _elapsed = 0.0f;
        _roared = false;
        _holdRemaining = owner.Profile.Empower.HoldSeconds;
        Vector3 axis = GameMath.FlatDirection(owner.Target.Position - owner.Position, 1.0e-4f, owner.Forward);
        owner.Motor.FaceImmediately(axis);
        _shot = new OrcEmpowerCameraShot(owner.Profile.Empower.Camera,
            () => EffekseerSpawner.TryGetBoneWorldPosition(owner, owner.Profile.Model.FaceBone,
            out Vector3 head) ? head : owner.AimPoint, () => owner.Position, axis);
        owner.CameraRig?.SetDirector(_shot);
        owner.Timeline.Start(ActionTimeline.Load(owner.AssetManager, owner.Profile.Empower.Timeline));

    }
    /// <summary>
    /// 放出・引きの合図を一度だけ出し、咆哮が終わったら戦闘へ戻る。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="deltaSeconds">このFrameで進める秒数</param>
    public void Tick(OrcBossController owner, float deltaSeconds) {

        _elapsed += deltaSeconds;
        // 同じ合図で一度だけ気・衝撃波・引きのカメラを開始し、段階ごとの見た目を選ぶ。
        if (!IsReleased && _elapsed >= owner.Profile.Empower.ReleaseSeconds) {

            IsReleased = true;
            BossPhaseEmpowerSettings effects = DataValidation.Required(owner.Phase.Empower, "強化状態にはphase.empowerの設定が必要です。");
            _shot?.Release();
            owner.Effects.Spawn(effects.Burst, owner.Position, scale: effects.BurstScale);
            owner.UpdateAura();

        }

        if (!_roared) {

            if (owner.Timeline.Tick(deltaSeconds)) {

                _roared = true;
                owner.Timeline.Stop();

            }

            return;

        }

        _holdRemaining -= deltaSeconds;
        if (_holdRemaining <= 0.0f) {

            owner.NextRecovery = owner.Phase.RecoverySeconds;
            owner.ChangeState(owner.IdleState);

        }

    }
    /// <summary>
    /// 無敵・操作制限・カメラを解除する。持続する気は段階の更新担当へ引き継ぐ。
    /// </summary>
    /// <param name="owner">ボス</param>
    public void Exit(OrcBossController owner) {

        owner.Timeline.Stop();
        owner.ScriptedInvulnerable = false;
        owner.Player.ExternallyInvulnerable = false;
        owner.Player.SetControlLocked(false);
        owner.ReleaseCameraDirector();
        _shot = null;

    }

}
