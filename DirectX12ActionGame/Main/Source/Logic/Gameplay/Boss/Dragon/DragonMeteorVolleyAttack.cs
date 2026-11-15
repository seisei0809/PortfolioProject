using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 小さな噴火。羽ばたいたまま力を溜め、炎を空へ噴き上げてから、プレイヤーの周りへ隕石を数発落とす。
/// 溜め・噴き上げの見た目と時間窓はTimeline、隕石の着弾点と予告はDragonMeteorShowerが受け持つ。
/// </summary>
internal sealed class DragonMeteorVolleyAttack : DragonAttack {

    /// <summary>
    /// 小さな噴火の設定を保持する。
    /// </summary>
    private readonly DragonMeteorVolleySettings _volley;
    /// <summary>
    /// 溜めと噴き上げのTimelineを保持する。
    /// </summary>
    private readonly ActionTimeline _timeline;
    /// <summary>
    /// 隕石の雨を保持する。
    /// </summary>
    private readonly DragonMeteorShower _shower;
    /// <summary>
    /// 攻撃の開始からの秒数を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 噴き上げのClipへ切り替えたかを保持する。
    /// </summary>
    private bool _released;
    /// <summary>
    /// 隕石が全部落ちてからの秒数を保持する。
    /// </summary>
    private float _tail;
    /// <summary>
    /// 噴き上げの後の繰り返しのClipへ切り替えたかを保持する。
    /// </summary>
    private bool _after;

    /// <summary>
    /// 噴き上げた後は被弾で中断しない。
    /// </summary>
    internal override bool IsUninterruptible => _released;
    /// <summary>
    /// 設定・Timeline・隕石の雨を読み込む。
    /// </summary>
    /// <param name="owner">攻撃を行うボス（ドラゴン）</param>
    /// <param name="settings">攻撃のProfile上の設定</param>
    internal DragonMeteorVolleyAttack(DragonBossController owner, BossAttackSettings settings) : base(owner, settings) {

        _volley = DragonMeteorVolleySettings.Load(owner.AssetManager, settings.Settings);
        _timeline = ActionTimeline.Load(owner.AssetManager, settings.Timeline);
        _shower = new DragonMeteorShower(owner, DragonMeteorSettings.Load(owner.AssetManager, _volley.Meteors), Dragon.Lanes, new Random());

    }
    /// <summary>
    /// この攻撃だけの必須設定を検証する。
    /// </summary>
    /// <param name="settings">技の定義</param>
    /// <param name="path">設定元</param>
    internal static void Validate(BossAttackSettings settings, string path) => SettingsValidation.Require(settings.Settings.Length > 0 && settings.Leap is null
        && settings.FlyingSlash is null, path, "settingsに小さな噴火の設定のPathを指定してください。leapとflyingSlashは使えません。");
    /// <summary>
    /// 溜めのTimelineを始める。
    /// </summary>
    internal override void Enter() {

        _elapsed = 0.0f;
        _tail = 0.0f;
        _released = false;
        _after = false;
        _shower.Restart();
        Owner.Timeline.Start(_timeline, Owner.Phase.SpeedScale);

    }
    /// <summary>
    /// 溜め・噴き上げ・隕石の雨を進める。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進めるボスの行動秒数</param>
    /// <returns>隕石が全部落ちて待ち終えた場合はtrue</returns>
    internal override bool Tick(float deltaSeconds) {

        _elapsed += deltaSeconds;
        Owner.Timeline.Tick(deltaSeconds);
        if (!_released) {

            Owner.FaceTarget(Owner.Profile.Movement.AttackTurnSpeed * deltaSeconds);
            if (_elapsed >= _volley.ReleaseTime) {

                _released = true;
                Owner.Animator.Play(new AnimationPlayback() { Clip = _volley.ReleaseClip, Restart = true, Loop = false, Speed = 1.0f });

            }

            return false;

        }

        // 噴き上げのClipが終わって止まる前に、羽ばたき続ける繰り返しのClipへ移る。
        if (!_after && _elapsed >= _volley.AfterTime) {

            _after = true;
            Owner.Animator.Play(new AnimationPlayback() { Clip = _volley.AfterClip, Restart = true, Loop = true, Speed = 1.0f });

        }

        if (_elapsed >= _volley.ReleaseTime + _volley.MeteorDelay) {

            _shower.Tick(deltaSeconds);

        }

        if (!_shower.AllLaunched || Owner.Projectiles.ActiveCount > 0) {

            return false;

        }

        _tail += deltaSeconds;
        return _tail >= _volley.TailSeconds;

    }
    /// <summary>
    /// Timelineを止める。落ちている隕石はそのまま着弾させる。
    /// </summary>
    internal override void Exit() => Owner.Timeline.Stop();

}
