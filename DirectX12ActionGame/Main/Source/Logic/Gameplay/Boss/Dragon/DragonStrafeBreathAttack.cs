using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 相手の手前でブレスを溜め、直線の滑空と真下への放射を進めてホバーへ戻る。
/// </summary>
internal sealed class DragonStrafeBreathAttack : DragonAttack {

    /// <summary>
    /// 設定を保持する。
    /// </summary>
    private readonly DragonStrafeBreathSettings _breath;
    /// <summary>
    /// 今滑空している段階ならtrueを保持する。
    /// </summary>
    private bool _sweeping;
    /// <summary>
    /// 段階の経過秒数を保持する。
    /// </summary>
    private float _elapsed;
    /// <summary>
    /// 溜めの秒数を保持する。始める位置までの距離が遠ければ、滑空と同じ速さで間に合う秒数まで延ばす。
    /// </summary>
    private float _chargeSeconds;
    /// <summary>
    /// 次の炎を出すまでの秒数を保持する。
    /// </summary>
    private float _nextFlame;
    /// <summary>
    /// 溜めの始めの位置を保持する。
    /// </summary>
    private Vector3 _from;
    /// <summary>
    /// 溜めの移動を_fromから始めた時の進み具合（0〜1）を保持する。拘束から再開した時だけ0より大きい。
    /// </summary>
    private float _approachStart;
    /// <summary>
    /// 滑空の直線を保持する。Centerはプレイヤーの真上の水平位置、Directionは進む水平の向き、Floorはなめる床の高さ。
    /// </summary>
    private (Vector3 Center, Vector3 Direction, float Floor) _line;
    /// <summary>
    /// 溜めの口のEffekseerを保持する。
    /// </summary>
    private EffekseerInstance? _charge;

    /// <summary>
    /// 滑空している間は被弾で中断しない。
    /// </summary>
    internal override bool IsUninterruptible => _sweeping;
    /// <summary>
    /// ドラゴンは重力を使わない。
    /// </summary>
    internal override bool UsesGravity => false;
    /// <summary>
    /// 炎を吐きながら滑空する区間は、決まった直線を進む前提なので、拘束されたら中断する。
    /// </summary>
    internal override bool CancelsWhenRestricted => _sweeping;
    /// <summary>
    /// 始める位置へ移る溜めの間は、拘束されたら止め、解放後に今の位置から始める位置へ向かう。
    /// </summary>
    internal override bool PausesWhenRestricted => !_sweeping;

    /// <summary>
    /// 設定を読む。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="settings">攻撃の設定</param>
    internal DragonStrafeBreathAttack(DragonBossController owner, BossAttackSettings settings) : base(owner, settings) {

        _breath = DragonStrafeBreathSettings.Load(owner.AssetManager, settings.Settings);

    }

    /// <summary>
    /// 攻撃の設定がsettingsを持つかを検証する。
    /// </summary>
    /// <param name="settings">攻撃の設定</param>
    /// <param name="path">検証結果に添えるPath</param>
    internal static void Validate(BossAttackSettings settings, string path) => SettingsValidation.Require(settings.Settings.Length > 0 && settings.Leap is null
        && settings.FlyingSlash is null, path, "settingsに滑空ブレスの設定のPathを指定してください。leapとflyingSlashは使えません。");
    /// <summary>
    /// 滑空の直線を決め、滑空を始める位置へ回り込みながら溜め始める。
    /// </summary>
    internal override void Enter() {

        DragonLaneSettings lanes = Dragon.Lanes;
        Vector3 player = GameMath.Flat(Owner.Target.Position);
        Vector3 self = GameMath.Flat(Owner.Position);
        // 自分からプレイヤーへ向かう向きに、プレイヤーの上を通り抜ける。真上にいる時は今の正面へ。
        Vector3 direction = GameMath.FlatDirection(player - self, 1.0e-4f, GameMath.FlatDirection(Owner.Forward, 1.0e-4f, Vector3.UnitZ));
        // なめる床はプレイヤーの足元の床（中央の床か、いる回廊の上面）。跳んでいてもその床を基準にする。
        float radius = player.Length();
        float floor = 0.0f;
        if (radius > lanes.CenterRadius) {

            floor = lanes.Lanes.OrderBy(item => MathF.Abs((item.Inner + item.Outer) * 0.5f - radius)).First().Top;

        }

        _line = (player, direction, floor);
        _from = Owner.Position;
        _approachStart = 0.0f;
        _sweeping = false;
        _elapsed = 0.0f;
        _chargeSeconds = MathF.Max(_breath.ChargeSeconds, Vector3.Distance(_from, Point(-_breath.LeadDistance)) / _breath.GlideSpeed);
        Owner.Animator.Play(new AnimationPlayback() { Clip = _breath.ChargeClip, Restart = true, Loop = false, Speed = 1.0f });
        if (_breath.ChargeEffect.Length > 0) {

            _charge = Owner.Effects.Spawn(_breath.ChargeEffect, Mouth(), Vector3.Zero);

        }

        if (_breath.ChargeSound.Length > 0) {

            Owner.Sounds?.SetOwned(_breath.ChargeSound, this, true, Mouth());

        }

    }
    /// <summary>
    /// 溜めと滑空を進め、抜けきったらtrueを返す。
    /// </summary>
    /// <param name="deltaSeconds">このFrameで進めるボスの行動秒数</param>
    /// <returns>攻撃が終わったらtrue</returns>
    internal override bool Tick(float deltaSeconds) {

        _elapsed += deltaSeconds;
        if (!_sweeping) {

            // 溜め：始める位置へ移りながら、進む向きへ向き直る。回廊は回るので、通る点は溜めの間だけプレイヤーを追い、滑空を始めたら固定する。
            _line.Center = GameMath.Flat(Owner.Target.Position);
            float t = Math.Clamp(_elapsed / _chargeSeconds, 0.0f, 1.0f);
            float remaining = 1.0f - _approachStart;
            float approach = remaining <= 0.0f ? 1.0f : Math.Clamp((GameMath.SmoothStep(t) - _approachStart) / remaining, 0.0f, 1.0f);
            Owner.Motor.Teleport(Vector3.Lerp(_from, Point(-_breath.LeadDistance), approach) + Vector3.UnitY * Owner.FootOffset);
            Owner.Motor.Face(_line.Direction, 360.0f * deltaSeconds);
            Owner.Effects.Move(_charge, Mouth());
            if (_breath.ChargeSound.Length > 0) {

                Owner.Sounds?.SetOwned(_breath.ChargeSound, this, true, Mouth());

            }
            if (t >= 1.0f) {

                Owner.Sounds?.StopOwner(this);
                Owner.Effects.Stop(_charge);
                _charge = null;
                _sweeping = true;
                _elapsed = 0.0f;
                _nextFlame = 0.0f;
                Owner.Animator.Play(new AnimationPlayback() { Clip = _breath.SweepClip, Restart = true, Loop = true, Speed = 1.0f });

            }

            return false;

        }

        // 滑空：直線に沿って一定の速さで進む。プレイヤーの真上からの距離sで高さが決まる。
        float total = _breath.LeadDistance + _breath.ExitDistance;
        float travelled = MathF.Min(_elapsed * _breath.GlideSpeed, total);
        float s = travelled - _breath.LeadDistance;
        Owner.Motor.Teleport(Point(s) + Vector3.UnitY * Owner.FootOffset);
        if (_breath.BreathSound.Length > 0) {

            Owner.Sounds?.SetOwned(_breath.BreathSound, this, MathF.Abs(s) <= _breath.FlameLength * 0.5f, Mouth());

        }
        _nextFlame -= deltaSeconds;
        if (_breath.Flame is { } flame && _nextFlame <= 0.0f && MathF.Abs(s) <= _breath.FlameLength * 0.5f) {

            // 進む速さを炎にも乗せ、真下やや前へ吐く。間隔は時間で決めるので、帯の点の間隔は速さ×間隔になる。
            _nextFlame = _breath.FlameInterval;
            Vector3 velocity = _line.Direction * (_breath.GlideSpeed * 0.5f) - Vector3.UnitY * flame.Speed;
            Owner.Projectiles.Launch(flame, Mouth(), velocity);

        }

        return travelled >= total;

    }
    /// <summary>
    /// 拘束で動かされた今の位置から、残りの溜めの時間で始める位置へ向かう。
    /// </summary>
    internal override void ResumeAfterHold() {

        _from = Owner.Position;
        _approachStart = GameMath.SmoothStep(Math.Clamp(_elapsed / _chargeSeconds, 0.0f, 1.0f));

    }
    /// <summary>
    /// 溜めの口のEffekseerを止める。
    /// </summary>
    internal override void Exit() {

        Owner.Sounds?.StopOwner(this);

        Owner.Effects.Stop(_charge);
        _charge = null;

    }

    /// <summary>
    /// 直線上の、プレイヤーの真上から進む向きへsだけ進んだ所の位置を返す。高さは真上で一番低く、離れるほど二次で上がる。
    /// </summary>
    /// <param name="s">プレイヤーの真上からの距離（m、手前は負）</param>
    /// <returns>ドラゴンの足元の位置</returns>
    private Vector3 Point(float s) {

        float reach = s < 0.0f ? _breath.LeadDistance : _breath.ExitDistance;
        float ratio = s / reach;
        Vector3 flat = _line.Center + _line.Direction * s;
        return new Vector3(flat.X, _line.Floor + _breath.Height + _breath.Rise * ratio * ratio, flat.Z);

    }
    /// <summary>
    /// 口の骨のWorld位置を返す。取れなければ狙い位置を返す。
    /// </summary>
    /// <returns>口の位置</returns>
    private Vector3 Mouth() => EffekseerSpawner.TryGetBoneWorldPosition(Owner, _breath.MouthBone, out Vector3 mouth) ? mouth : Owner.AimPoint;

}
