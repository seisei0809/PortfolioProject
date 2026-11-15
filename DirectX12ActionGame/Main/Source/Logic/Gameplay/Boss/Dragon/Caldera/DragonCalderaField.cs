using System.Numerics;
using Seisei3DActionGame.Assets;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 中央の予告・隕石・残留マグマを所有する。攻撃Stateが終わっても残留を進め、再戦や演出で解放する。
/// </summary>
internal sealed class DragonCalderaField : IDisposable {

    /// <summary>
    /// 攻撃元を保持する。
    /// </summary>
    private readonly DragonBossController _owner;
    /// <summary>
    /// 時間・判定・効果の設定を保持する。
    /// </summary>
    private readonly DragonCalderaSettings _settings;
    /// <summary>
    /// 中央の床に固定する基準点を保持する。
    /// </summary>
    private readonly Vector3 _center;
    /// <summary>
    /// 着弾の瞬間判定を保持する。
    /// </summary>
    private readonly StrikeTimelineEvent _impact;
    /// <summary>
    /// マグマの瞬間判定を保持する。間隔ごとに一度だけ使う。
    /// </summary>
    private readonly StrikeTimelineEvent _burn;
    /// <summary>
    /// 予告の間に短く繰り返すカメラの揺れを保持する。
    /// </summary>
    private readonly CameraTimelineEvent _warningShake;
    /// <summary>
    /// 始めてからの秒数を保持する。負なら停止中。
    /// </summary>
    private float _elapsed = -1.0f;
    /// <summary>
    /// 次の残留判定までの秒数を保持する。
    /// </summary>
    private float _tickRemaining;
    /// <summary>
    /// 次の揺れまでの秒数を保持する。
    /// </summary>
    private float _shakeRemaining;
    /// <summary>
    /// 隕石が着弾したかを保持する。
    /// </summary>
    private bool _impacted;
    /// <summary>
    /// 大きな円の予告を保持する。
    /// </summary>
    private BossAreaVisual? _visual;
    /// <summary>
    /// 落下する隕石を保持する。
    /// </summary>
    private EffekseerInstance? _meteor;
    /// <summary>
    /// 残留するマグマを保持する。
    /// </summary>
    private EffekseerInstance? _lava;
    /// <summary>
    /// 着弾の爆発を保持する。
    /// </summary>
    private EffekseerInstance? _blast;

    /// <summary>
    /// 予告中かを取得する。
    /// </summary>
    internal bool Warning => _elapsed >= 0.0f && !_impacted;
    /// <summary>
    /// 着弾済みかを取得する。
    /// </summary>
    internal bool Impacted => _impacted;
    /// <summary>
    /// 設定を取得する。
    /// </summary>
    internal DragonCalderaSettings Settings => _settings;

    /// <summary>
    /// この攻撃の予告と効果を解放する。複数回呼べる。
    /// </summary>
    public void Dispose() {

        _elapsed = -1.0f;
        _impacted = false;
        _visual?.Dispose();
        _visual = null;
        _owner.Effects.Stop(_meteor);
        _owner.Sounds?.StopOwner(this);
        _owner.Effects.Stop(_lava);
        _owner.Effects.Stop(_blast);
        _meteor = null;
        _lava = null;
        _blast = null;

    }

    /// <summary>
    /// 中央の座標と、表示・判定に共通の範囲を決める。
    /// </summary>
    /// <param name="owner">攻撃元</param>
    /// <param name="settings">検証済みの設定</param>
    internal DragonCalderaField(DragonBossController owner, DragonCalderaSettings settings) {

        _owner = owner;
        _settings = settings;
        _center = new Vector3(owner.Lanes.Center[0], owner.Flight.Landing.FloorHeight, owner.Lanes.Center[1]);
        _impact = new StrikeTimelineEvent { Type = "strike", Shape = "circle", Radius = settings.Radius, MaxHeight = settings.Height,
            Duration = 0.0f, DamageKey = settings.ImpactDamageKey, Knockback = settings.ImpactKnockback,
            Flinch = settings.ImpactKnockback > 0.0f, AreaIndicatorId = "caldera", ShowAreaByDefault = true };
        _burn = new StrikeTimelineEvent { Type = "strike", Shape = "circle", Radius = settings.Radius, MaxHeight = settings.Height,
            Duration = 0.0f, DamageKey = settings.LavaDamageKey, Knockback = settings.LavaKnockback,
            Flinch = settings.LavaKnockback > 0.0f };
        _warningShake = new CameraTimelineEvent { Type = "camera", Duration = settings.WarningShakeSeconds, Shake = settings.WarningShake };

    }
    /// <summary>
    /// 前の残留を片付け、新しい円形予告を中央へ出す。
    /// </summary>
    internal void Begin() {

        Dispose();
        _elapsed = 0.0f;
        _impacted = false;
        _owner.Sounds?.SetOwned(_settings.MeteorSound, this, true, _center + Vector3.UnitY * _settings.MeteorHeight);
        _shakeRemaining = 0.0f;
        if (_owner.Areas.IsVisible(null, _impact)) {

            _visual = BossAreaRegistry.Create(_owner, _impact, _owner.Areas.Style(_impact));
            _visual?.Update(new StrikeVolume(_center, Vector3.UnitZ, 1.0f), 0.0f);

        }

    }
    /// <summary>
    /// 予告から着弾と残留へ進める。Actorの攻撃後も独立して進む。
    /// </summary>
    /// <param name="deltaSeconds">Sceneの経過秒数</param>
    internal void Tick(float deltaSeconds) {

        if (_elapsed < 0.0f || deltaSeconds <= 0.0f) {

            return;

        }
        if (!_owner.IsAlive || !_owner.Target.IsAlive || _owner.ScriptedInvulnerable) {

            Dispose();
            return;

        }
        float actionDelta = deltaSeconds * _owner.TimeScale;
        _elapsed += actionDelta;
        if (!_impacted) {

            // カメラの短い揺れを重ね、解除後に長い揺れを残さない。
            _shakeRemaining -= deltaSeconds;
            if (_shakeRemaining <= 0.0f) {

                _owner.CameraRig?.Play(_warningShake);
                _shakeRemaining += _settings.WarningShakeInterval;

            }
            _visual?.Update(new StrikeVolume(_center, Vector3.UnitZ, 1.0f), Math.Clamp(_elapsed / _settings.WarningSeconds, 0.0f, 1.0f));
            float fall = (_elapsed - (_settings.WarningSeconds - _settings.MeteorSeconds)) / _settings.MeteorSeconds;
            if (fall >= 0.0f) {

                _meteor ??= _owner.Effects.Spawn(_settings.MeteorEffect, _center + Vector3.UnitY * _settings.MeteorHeight);
                float progress = Math.Clamp(fall, 0.0f, 1.0f);
                Vector3 position = _center + Vector3.UnitY * (_settings.MeteorHeight * (1.0f - progress * progress));
                _owner.Effects.Move(_meteor, position, Vector3.Zero);
                _owner.Sounds?.SetOwned(_settings.MeteorSound, this, true, position);

            }
            if (_elapsed >= _settings.WarningSeconds) {

                Impact();

            }
            return;

        }
        if (_settings.LavaSeconds > 0.0f && _elapsed >= _settings.WarningSeconds + _settings.LavaSeconds) {

            Dispose();
            return;

        }
        _tickRemaining -= actionDelta;
        if (_tickRemaining <= 0.0f) {

            _tickRemaining = _settings.TickSeconds;
            _owner.Strikes.BeginAt(_burn, _center, Vector3.UnitZ);

        }

    }
    /// <summary>
    /// 予告を消し、着弾の判定・音・爆発と床のマグマを同時に始める。
    /// </summary>
    private void Impact() {

        _impacted = true;
        _owner.Sounds?.SetOwned(_settings.MeteorSound, this, false, _center);
        _owner.Sounds?.SetOwned(_settings.LavaSound, this, true, _center);
        _tickRemaining = _settings.TickSeconds;
        _visual?.Dispose();
        _visual = null;
        _owner.Effects.Stop(_meteor);
        _meteor = null;
        _owner.Strikes.BeginAt(_impact, _center, Vector3.UnitZ);
        _blast = _owner.Effects.Spawn(_settings.ImpactEffect, _center);
        _lava = _owner.Effects.Spawn(_settings.LavaEffect, _center + Vector3.UnitY * _settings.LavaSurfaceOffset);
        _owner.Sounds?.Play(_settings.ImpactSound, _center);
        _owner.CameraRig?.Play(new CameraTimelineEvent { Type = "camera", Duration = _settings.ImpactShakeSeconds, Shake = _settings.ImpactShake });

    }
}
