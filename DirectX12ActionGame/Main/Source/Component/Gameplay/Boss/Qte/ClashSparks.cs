using Seisei3DActionGame.Assets;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 押し合いの接点に出す火花と衝撃波のEffect。押し合いの間の継続する火花と、衝撃波の拍ごとの単発の演出を担当する。
/// </summary>
internal sealed class ClashSparks {

    /// <summary>
    /// 正解の火花を、押し合いの火花の大きさの何倍で出すかを保持する。
    /// </summary>
    private const float PressMultiplier = 1.6f;
    /// <summary>
    /// 正解の衝撃波を、設定の大きさの何倍で出すかを保持する。
    /// </summary>
    private const float ShockMultiplier = 1.0f;
    /// <summary>
    /// 接点に出している継続する火花のEffectを保持する。
    /// </summary>
    private EffekseerInstance? _sparks;
    /// <summary>
    /// 押し続けている間の衝撃波の連続を出しているかを保持する。
    /// </summary>
    private bool _shockRhythm;
    /// <summary>
    /// 次の衝撃波を出すまでの残り秒数を保持する。
    /// </summary>
    private float _shockCountdown;
    /// <summary>
    /// 最後の正解の押下からの経過秒数を保持する。連続を止めるかの判定に使う。
    /// </summary>
    private float _secondsSincePress;

    /// <summary>
    /// 押し合いの開始時に、接点へ継続する火花を出す。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="geometry">押し合いの位置関係</param>
    internal void Start(BossController owner, ClashGeometry geometry) {

        BossEffectSettings effects = owner.Profile.Effects;
        _sparks = owner.Effects.Spawn(effects.ClashSparks, geometry.Contact(owner), geometry.ToBossRotation(), scale: effects.ClashSparksScale);

    }
    /// <summary>
    /// 継続する火花を、現在の接点とボスの向きへ合わせる。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="geometry">押し合いの位置関係</param>
    internal void Move(BossController owner, ClashGeometry geometry) => owner.Effects.Move(_sparks, geometry.Contact(owner), geometry.ToBossRotation());
    /// <summary>
    /// 継続する火花を止めて、保持を外す。
    /// </summary>
    /// <param name="owner">ボス</param>
    internal void Stop(BossController owner) {

        owner.Effects.Stop(_sparks);
        _sparks = null;
        _shockRhythm = false;

    }
    /// <summary>
    /// 衝撃波の拍を1回打つ。衝撃波と正解の火花を接点から同時に出す。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="geometry">押し合いの位置関係</param>
    private void Beat(BossController owner, ClashGeometry geometry) {

        Shock(owner, geometry);
        Press(owner, geometry);

    }
    /// <summary>
    /// 拍に合わせて、接点に正解の火花を出す。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="geometry">押し合いの位置関係</param>
    private void Press(BossController owner, ClashGeometry geometry) => owner.Effects.Spawn(owner.Profile.Effects.ClashPress, geometry.Contact(owner), geometry.ToBossRotation(), scale: owner.Profile.Effects.ClashSparksScale * PressMultiplier);
    /// <summary>
    /// 衝撃波を接点から1回広げる。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="geometry">押し合いの位置関係</param>
    private void Shock(BossController owner, ClashGeometry geometry) => owner.Effects.Spawn(owner.Profile.Effects.ClashShock, geometry.Contact(owner), geometry.ToBossRotation(), scale: owner.Profile.Effects.ClashShockScale * ShockMultiplier);
    /// <summary>
    /// 正解の押下を受けて、衝撃波の連続を始める。連続が止まっていれば、すぐ1回拍を打つ。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="geometry">押し合いの位置関係</param>
    /// <returns>この押下で拍を打った時はtrue</returns>
    internal bool NotePress(BossController owner, ClashGeometry geometry) {

        _secondsSincePress = 0.0f;
        if (_shockRhythm) {

            return false;

        }

        _shockRhythm = true;
        _shockCountdown = owner.Profile.Qte.ShockwaveIntervalSeconds;
        Beat(owner, geometry);
        return true;

    }
    /// <summary>
    /// 押し続けている間、衝撃波の拍を一定間隔で打つ。最後の押下から間隔の秒数を超えて押さなければ連続を止める。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="geometry">押し合いの位置関係</param>
    /// <param name="deltaSeconds">このFrameの実時間</param>
    /// <returns>このFrameで拍を打った時はtrue</returns>
    internal bool TickShockwaves(BossController owner, ClashGeometry geometry, float deltaSeconds) {

        if (!_shockRhythm) {

            return false;

        }

        float interval = owner.Profile.Qte.ShockwaveIntervalSeconds;
        _secondsSincePress += deltaSeconds;
        if (_secondsSincePress > interval) {

            _shockRhythm = false;
            return false;

        }

        _shockCountdown -= deltaSeconds;
        if (_shockCountdown > 0.0f) {

            return false;

        }

        _shockCountdown = interval;
        Beat(owner, geometry);
        return true;

    }
    /// <summary>
    /// 押し勝った時に、接点で破裂の演出を出す。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="geometry">押し合いの位置関係</param>
    internal void Burst(BossController owner, ClashGeometry geometry) => owner.Effects.Spawn(owner.Profile.Effects.ClashBurst, geometry.Contact(owner), scale: owner.Profile.Effects.ClashSparksScale);

}
