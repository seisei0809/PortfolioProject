using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 1本目のHPの区切りの演出部品。プレイヤーが攻撃をかいくぐって懐へ入り、受け止めた魔王の剣を弾き飛ばす。
/// 剣は回りながら大広間の床へ突き刺さり、魔王は素手で闇をまとって構え直す（2段目の開始）。
/// 手の剣はTakeの中で放す時刻に消えるので、同じ合図で握りを原点にした剣のモデルを出して飛ばす。
/// </summary>
[SceneComponent("DemonKingDisarm")]
public sealed class DemonKingDisarm : BossSequence<DemonKingBossController>, IBossPhaseBreakSequence {

    /// <summary>
    /// 剣を吹き飛ばす台本のPathを保持する。
    /// </summary>
    [SerializeField]
    private string script = string.Empty;
    /// <summary>
    /// 剣が手を離れる合図の名前を保持する。
    /// </summary>
    [SerializeField]
    private string releaseMarker = "release";
    /// <summary>
    /// 素手で構え直す合図の名前を保持する。ここから2本目の段の飾り（手の炎）を出し、戦闘まで途切れさせない。
    /// </summary>
    [SerializeField]
    private string stanceMarker = "stance";
    /// <summary>
    /// 剣が飛ぶ秒数を保持する。
    /// </summary>
    [SerializeField]
    private float flightSeconds = 0.0f;
    /// <summary>
    /// 剣が飛ぶ間の最高点の、始点と終点を結ぶ線からの高さ（m）を保持する。
    /// </summary>
    [SerializeField]
    private float arcHeight = 9.0f;
    /// <summary>
    /// 剣が飛ぶ間に回る回数を保持する。
    /// </summary>
    [SerializeField]
    private float spins = 4.0f;
    /// <summary>
    /// 剣が突き刺さる握りの位置（World）を保持する。
    /// </summary>
    [SerializeField]
    private float[] landing = [];
    /// <summary>
    /// 剣が突き刺さった時の向き（度、World）を保持する。
    /// </summary>
    [SerializeField]
    private float[] landingRotation = [];
    /// <summary>
    /// 突き刺さった時の衝撃のエフェクトのPathを保持する。
    /// </summary>
    [SerializeField]
    private string impactEffect = string.Empty;
    /// <summary>
    /// 剣が床に刺さった位置で再生する効果音のIDを保持する。
    /// </summary>
    [SerializeField]
    private string impactSound = string.Empty;
    /// <summary>
    /// 剣を放す瞬間の位置を取るモデルの骨名を保持する。
    /// </summary>
    [SerializeField]
    private string swordBone = string.Empty;

    /// <summary>
    /// 区切りの状態を保持する。
    /// </summary>
    private DemonScriptState? _state;
    /// <summary>
    /// 剣が手を離れた台本の時刻を保持する。まだなら負。
    /// </summary>
    private float _releasedAt = -1.0f;
    /// <summary>
    /// 剣が手を離れた位置を保持する。
    /// </summary>
    private Vector3 _from;
    /// <summary>
    /// 剣が突き刺さったかを保持する。
    /// </summary>
    private bool _landed;
    /// <summary>
    /// 3連撃を振り終えたかを保持する。
    /// </summary>
    private bool _swingEnded;
    /// <summary>
    /// 飛ばす剣を読み込みの間に準備して、隠し終えたかを保持する。
    /// </summary>
    private bool _swordPrepared;

    /// <summary>
    /// 共通のStateMachineへ渡す区切りの状態を取得する。
    /// </summary>
    internal override IBossState State => _state ??= new DemonScriptState("Disarm",
        _ => {

            _releasedAt = -1.0f;
            _landed = false;
            _swingEnded = false;
            return BossCinematicScript.Load(Boss.AssetManager, script);

        },
        owner => (Boss.ArenaCenter, Boss.ArenaForward),
        (owner, cinematic) => {

            TickSword(owner, cinematic);
            if (cinematic.Passed(stanceMarker)) {

                owner.AdornmentsAhead = true;

            }

        },
        owner => {

            owner.ScriptedWeaponTrail = false;
            owner.ClearEncounterEffects();
            owner.AdornmentsAhead = false;
            owner.AdvanceStage();

        });

    /// <summary>
    /// 設定値を検証する。
    /// </summary>
    public override void Start() {

        SettingsValidation.Text(script, "DemonKingDisarm.script");
        SettingsValidation.Text(releaseMarker, "DemonKingDisarm.releaseMarker");
        SettingsValidation.Text(stanceMarker, "DemonKingDisarm.stanceMarker");
        SettingsValidation.Text(swordBone, "DemonKingDisarm.swordBone");
        SettingsValidation.Number(flightSeconds, "DemonKingDisarm.flightSeconds", 0.0f, float.PositiveInfinity, inclusiveMinimum: false);
        SettingsValidation.Require(landing is { Length: 3 } && landing.All(float.IsFinite)
            && landingRotation is { Length: 3 } && landingRotation.All(float.IsFinite),
            "DemonKingDisarm.landing", "突き刺さる位置と向きに有限の数値を3個ずつ指定してください。");

    }

    /// <summary>
    /// 飛ばす剣は表示したままロードの間に準備させ、読み込みが終わったら隠す。剣を弾く瞬間に読み込みで止まらないようにする。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (_swordPrepared || !Scene.IsPrepared || Boss.FlyingSword is not { } sword) {

            return;

        }

        _swordPrepared = true;
        sword.Active = false;

    }
    /// <summary>
    /// 剣が手を離れる合図で飛ばし始め、放物線で回しながら突き刺さる位置へ運ぶ。
    /// </summary>
    /// <param name="owner">ボス</param>
    /// <param name="cinematic">再生中の台本</param>
    private void TickSword(BossController owner, BossCinematicPlayer cinematic) {

        GameObject? sword = Boss.FlyingSword;
        if (sword is null) {

            return;

        }

        // 3連撃を振っている間（swingEndの合図まで）は剣の炎と残像を出す。
        _swingEnded |= cinematic.Passed("swingEnd");
        owner.ScriptedWeaponTrail = !_swingEnded;
        if (cinematic.Passed(releaseMarker)) {

            _releasedAt = cinematic.Script.MarkerTime(releaseMarker) ?? cinematic.Time;
            _from = EffekseerSpawner.TryGetBoneWorldPosition(owner, swordBone, out Vector3 bone) ? bone : owner.AimPoint;
            sword.Active = true;

        }

        if (_releasedAt < 0.0f || _landed) {

            return;

        }

        float t = Math.Clamp((cinematic.Time - _releasedAt) / flightSeconds, 0.0f, 1.0f);
        Vector3 to = new(landing[0], landing[1], landing[2]);
        Vector3 at = Vector3.Lerp(_from, to, t) + Vector3.UnitY * (4.0f * arcHeight * t * (1.0f - t));
        float eased = 1.0f - (1.0f - t) * (1.0f - t);
        sword.Transform.Position = [at.X, at.Y, at.Z];
        sword.Transform.Rotation = [landingRotation[0] + 360.0f * spins * (1.0f - eased), landingRotation[1], landingRotation[2]];
        if (t >= 1.0f) {

            _landed = true;
            if (impactEffect.Length > 0) {

                owner.Effects.Spawn(impactEffect, to, Vector3.Zero, 1.0f);

            }

            if (impactSound.Length > 0) {

                owner.Sounds?.Play(impactSound, to);

            }

        }

    }

}
