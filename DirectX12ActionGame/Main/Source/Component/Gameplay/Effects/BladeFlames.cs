using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 武器を振る間、剣の刀身に沿って黒い炎を置き続ける。刃の通った所に炎が少しだけ残り、つながった炎の帯に見える。
/// 刃の位置は、再生中のTakeと時刻から、書き出した表（握りの骨から見た刃の根元と先）を引いて求める。
/// 同じGameObjectのボスの「武器を振る区間」（攻撃のTimelineのweaponTrail区間、または演出の指定）の間だけ出す。
/// </summary>
[SceneComponent("BladeFlames")]
public sealed class BladeFlames : Component {

    /// <summary>
    /// 設定のPathを保持する。
    /// </summary>
    [SerializeField]
    private string settings = string.Empty;
    /// <summary>
    /// 炎を出す再生口のGameObjectを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? effects = null;

    /// <summary>
    /// 読み込んだ設定を保持する。
    /// </summary>
    private BladeFlameSettings? _settings;
    /// <summary>
    /// 刃の位置の表を保持する。
    /// </summary>
    private BladeTrack? _track;
    /// <summary>
    /// 炎の再生口を保持する。
    /// </summary>
    private EffekseerSpawner? _spawner;
    /// <summary>
    /// 刃を振るボスを保持する。
    /// </summary>
    private BossController? _boss;
    /// <summary>
    /// 各点で最後に炎を置いた位置を保持する。まだ置いていなければnull。
    /// </summary>
    private Vector3?[] _last = [];

    /// <summary>
    /// 設定と表を読み、再生口とボスを確かめる。
    /// </summary>
    public override void Start() {

        SettingsValidation.Text(settings, "BladeFlames.settings");
        BladeFlameSettings loaded = DataSerializer.Load<BladeFlameSettings>(Assets, settings);
        loaded.Validate(settings);
        _settings = loaded;
        _track = DataSerializer.Load<BladeTrack>(Assets, loaded.Track);
        _spawner = (effects ?? throw new InvalidDataException("BladeFlames.effectsには再生口のGameObjectを指定してください。"))
            .RequireComponent<EffekseerSpawner>("BladeFlames.effectsにはEffekseerSpawnerが必要です。");
        _boss = GameObject.RequireComponent<BossController>("BladeFlamesには同じGameObjectのボスが必要です。");
        _last = new Vector3?[loaded.Points];

    }
    /// <summary>
    /// 体の移動とAnimationが決まった後で、刃に沿って炎を置く。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        if (_settings is not { } config || _boss is not { IsRuntimeReady: true } boss || _spawner is null || !boss.WeaponTrailActive
            || !TryGetBlade(boss, config, out Vector3 root, out Vector3 tip)) {

            Array.Fill(_last, null);
            return;

        }

        for (int index = 0; index < _last.Length; ++index) {

            float t = index / (float)(_last.Length - 1);
            Vector3 point = Vector3.Lerp(root, tip, t);
            if (_last[index] is { } last && Vector3.Distance(last, point) < config.Spacing) {

                continue;

            }

            _last[index] = point;
            _spawner.Spawn(new EffekseerSpawnRequest {
                Effect = config.Effect,
                Position = point,
                Scale = config.Scale * float.Lerp(1.0f, config.TipScale, t),
                Owner = boss
            });

        }

    }

    /// <summary>
    /// 再生中のTakeと時刻から、刃の根元と先のWorld位置を求める。表に無いTakeや剣が見えない時はfalse。
    /// </summary>
    /// <param name="boss">ボス</param>
    /// <param name="config">設定</param>
    /// <param name="root">刃の根元</param>
    /// <param name="tip">刃の先</param>
    /// <returns>求められればtrue</returns>
    private bool TryGetBlade(BossController boss, BladeFlameSettings config, out Vector3 root, out Vector3 tip) {

        root = tip = Vector3.Zero;
        RiggedModelRenderer model = boss.GameObject.RequireComponent<RiggedModelRenderer>("BladeFlamesには骨付きモデルが必要です。");
        if (_track is null || !_track.Clips.TryGetValue(boss.Animator.CurrentClip, out List<float[]?>? frames) || frames.Count == 0
            || !EffekseerSpawner.TryGetBoneWorldPosition(boss, config.Bone, out Vector3 grip)) {

            return false;

        }

        int frame = Math.Clamp((int)MathF.Round((float)model.GetAnimationClock().TimeSeconds * _track.FrameRate), 0, frames.Count - 1);
        if (frames[frame] is not { Length: 6 } row) {

            return false;

        }

        Vector3 forward = boss.Forward;
        Vector3 right = GameMath.RightOf(forward);
        root = grip + right * row[0] + Vector3.UnitY * row[1] + forward * row[2];
        tip = grip + right * row[3] + Vector3.UnitY * row[4] + forward * row[5];
        return true;

    }

}
