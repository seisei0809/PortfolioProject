using System.Numerics;
using Seisei3DActionGame.Assets;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 期限付き速度補正と追従するオーラを、同じ有効期間で開始・更新・解除する。
/// </summary>
internal sealed class TimedSpeedBoost {

    /// <summary>
    /// 所有者・速度補正・演出の取得口を保持する。
    /// </summary>
    private readonly PlayerSkillContext _context;
    /// <summary>
    /// 検証済みの秒数と倍率を保持する。
    /// </summary>
    private readonly SpeedBoostSettings _settings;
    /// <summary>
    /// この補正が所有するオーラの再生を保持する。
    /// </summary>
    private EffekseerInstance? _aura;
    /// <summary>
    /// 有効時間の残り秒数を保持する。
    /// </summary>
    private float _remaining;

    /// <summary>
    /// 部品と設定を受け取る。
    /// </summary>
    /// <param name="context">所有者と演出の取得口</param>
    /// <param name="settings">検証済みの速度上昇設定</param>
    internal TimedSpeedBoost(PlayerSkillContext context, SpeedBoostSettings settings) {

        _context = context;
        _settings = settings;

    }
    /// <summary>
    /// 倍率を重ねずに有効時間を更新し、オーラを1つだけ再生する。
    /// </summary>
    internal void Activate() {

        _remaining = _settings.Duration;
        _context.Motion.SpeedModifiers.Set(this, _settings.AttackSpeedMultiplier, _settings.MoveSpeedMultiplier);
        _aura ??= _context.Presentation.Effekseer?.Spawn(new EffekseerSpawnRequest { Effect = _settings.AuraEffect,
            Position = _context.Motion.Position, RotationDegrees = Vector3.Zero, Scale = _settings.AuraScale, Speed = 1.0f,
            Owner = _context.Combat.Source, Attach = true });

    }
    /// <summary>
    /// 残り時間を実時間で進め、終了時に補正とオーラを同時に消す。
    /// </summary>
    /// <param name="deltaSeconds">このFrameの実時間秒数</param>
    internal void Update(float deltaSeconds) {

        if (_remaining <= 0.0f) {

            return;

        }
        _remaining = Math.Max(0.0f, _remaining - deltaSeconds);
        if (_remaining <= 0.0f) {

            Cancel();

        }

    }
    /// <summary>
    /// 自分の速度補正だけを取り除き、死亡・再戦・無効化でもオーラを残さない。
    /// </summary>
    internal void Cancel() {

        _remaining = 0.0f;
        _context.Motion.SpeedModifiers.Remove(this);
        if (_aura is not null) {

            _context.Presentation.Effekseer?.Stop(_aura);
            _aura = null;

        }

    }

}
