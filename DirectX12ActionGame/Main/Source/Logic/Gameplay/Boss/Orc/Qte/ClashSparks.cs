using Seisei3DActionGame.Assets;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 押し合いの接点に出す火花と衝撃波のEffect。押し合いの間の継続する火花と、衝撃波の拍ごとの単発の演出を担当する。
/// </summary>
internal sealed class ClashSparks {

    /// <summary>
    /// 拍の火花を、押し合いの火花の大きさの何倍で出すかを保持する。
    /// </summary>
    private const float PressMultiplier = 1.6f;
    /// <summary>
    /// 拍の衝撃波を、設定の大きさの何倍で出すかを保持する。
    /// </summary>
    private const float ShockMultiplier = 1.0f;
    /// <summary>
    /// 接点に出している継続する火花のEffectを保持する。
    /// </summary>
    private EffekseerInstance? _sparks;
    /// <summary>
    /// 押し合いの間、入力と独立して衝撃波の拍を出しているかを保持する。
    /// </summary>
    private bool _shockRhythm;
    /// <summary>
    /// 次の衝撃波を出すまでの残り秒数を保持する。
    /// </summary>
    private float _shockCountdown;
    /// <summary>
    /// 押し合いの開始時に継続する火花と最初の衝撃波・音を出し、一定間隔の拍を始める。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="geometry">押し合いの位置関係</param>
    internal void Start(OrcBossController owner, ClashGeometry geometry) {

        ClashEffectSettings effects = owner.Encounter.Effects;
        _sparks = owner.Effects.Spawn(effects.Sparks, geometry.Contact(owner), geometry.ToBossRotation(), scale: effects.SparksScale);
        _shockRhythm = true;
        _shockCountdown = owner.Encounter.Qte.ShockwaveIntervalSeconds;
        Beat(owner, geometry);

    }
    /// <summary>
    /// 継続する火花を、現在の接点とボスの向きへ合わせる。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="geometry">押し合いの位置関係</param>
    internal void Move(OrcBossController owner, ClashGeometry geometry) => owner.Effects.Move(_sparks,
        geometry.Contact(owner), geometry.ToBossRotation());
    /// <summary>
    /// 継続する火花を止めて、保持を外す。
    /// </summary>
    /// <param name="owner">ボス</param>
    internal void Stop(OrcBossController owner) {

        owner.Effects.Stop(_sparks);
        _sparks = null;
        _shockRhythm = false;

    }
    /// <summary>
    /// 衝撃波の拍を1回打つ。衝撃波と火花と音を接点から同時に出す。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="geometry">押し合いの位置関係</param>
    private void Beat(OrcBossController owner, ClashGeometry geometry) {

        owner.Sounds?.Play("qte_clash_loop", geometry.Contact(owner));
        Shock(owner, geometry);
        Press(owner, geometry);

    }
    /// <summary>
    /// 拍に合わせて、接点に火花を出す。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="geometry">押し合いの位置関係</param>
    private void Press(OrcBossController owner,
        ClashGeometry geometry) => owner.Effects.Spawn(owner.Encounter.Effects.Press, geometry.Contact(owner),
        geometry.ToBossRotation(), scale: owner.Encounter.Effects.SparksScale * PressMultiplier);
    /// <summary>
    /// 衝撃波を接点から1回広げる。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="geometry">押し合いの位置関係</param>
    private void Shock(OrcBossController owner,
        ClashGeometry geometry) => owner.Effects.Spawn(owner.Encounter.Effects.Shock, geometry.Contact(owner),
        geometry.ToBossRotation(), scale: owner.Encounter.Effects.ShockScale * ShockMultiplier);
    /// <summary>
    /// 入力の有無にかかわらず一定間隔で拍を打つ。遅延Frameでは余りを次の周期へ渡す。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="geometry">押し合いの位置関係</param>
    /// <param name="deltaSeconds">このFrameの実時間</param>
    /// <returns>このFrameで拍を打った時はtrue</returns>
    internal bool TickShockwaves(OrcBossController owner, ClashGeometry geometry, float deltaSeconds) {

        if (!_shockRhythm) {

            return false;

        }

        float interval = owner.Encounter.Qte.ShockwaveIntervalSeconds;
        _shockCountdown -= deltaSeconds;
        if (_shockCountdown > 0.0f) {

            return false;

        }

        // 遅延の累積と同一Frameへの音の集中を避け、拍の位相だけを保つ。
        _shockCountdown = interval - (-_shockCountdown % interval);
        Beat(owner, geometry);
        return true;

    }
    /// <summary>
    /// 押し勝った時に、接点で破裂の演出を出す。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="geometry">押し合いの位置関係</param>
    internal void Burst(OrcBossController owner,
        ClashGeometry geometry) => owner.Effects.Spawn(owner.Encounter.Effects.Burst, geometry.Contact(owner),
        scale: owner.Encounter.Effects.SparksScale);

}
