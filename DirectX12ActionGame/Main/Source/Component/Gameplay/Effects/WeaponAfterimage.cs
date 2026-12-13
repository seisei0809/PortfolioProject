using System.Numerics;
using Seisei3DActionGame.Assets;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 武器だけの残像。同じGameObjectの骨付きモデルの姿勢を、武器を速く振っている間だけ一定の間隔で写し取り、
/// 体の材質Slotを隠した光るコピーとして置いて薄れさせる。写し取りの仕組みはプレイヤーのジャスト回避の残像と同じ。
/// </summary>
[SceneComponent("WeaponAfterimage")]
public sealed class WeaponAfterimage : Component {

    /// <summary>
    /// 残像の設定のPathを保持する。
    /// </summary>
    [SerializeField]
    private string settings = string.Empty;

    /// <summary>
    /// 読み込んだ設定を保持する。
    /// </summary>
    private WeaponAfterimageSettings? _settings;
    /// <summary>
    /// 写し取る元の骨付きモデルを保持する。
    /// </summary>
    private RiggedModelRenderer? _source;
    /// <summary>
    /// 残像の材質を保持する。
    /// </summary>
    private Material? _material;
    /// <summary>
    /// 使い回す残像のコピーを保持する。
    /// </summary>
    private ModelPoseSnapshot[] _pool = [];
    /// <summary>
    /// 各コピーを置いてからの秒数を保持する。
    /// </summary>
    private float[] _ages = [];
    /// <summary>
    /// 次に置くコピーの番号を保持する。
    /// </summary>
    private int _slot;
    /// <summary>
    /// 前のFrameの武器の位置を保持する。まだ測っていなければnull。
    /// </summary>
    private Vector3? _previous;
    /// <summary>
    /// 今の武器の速さ（m/秒）を保持する。
    /// </summary>
    private float _speed;
    /// <summary>
    /// 前のコピーを置いてからの秒数を保持する。
    /// </summary>
    private float _sinceCapture;
    /// <summary>
    /// 同じGameObjectのボスを保持する。ボスなら武器を振る区間だけ残像を出す。
    /// </summary>
    private BossController? _boss;

    /// <summary>
    /// 設定を読み、材質へ色と光り方を一度だけ設定する。
    /// </summary>
    public override void Start() {

        SettingsValidation.Text(settings, "WeaponAfterimage.settings");
        WeaponAfterimageSettings loaded = DataSerializer.Load<WeaponAfterimageSettings>(Assets, settings);
        loaded.Validate(settings);
        _settings = loaded;
        _source = GameObject.RequireComponent<RiggedModelRenderer>("WeaponAfterimageには同じGameObjectの骨付きモデルが必要です。");
        _boss = GameObject.GetComponent<BossController>();
        _material = Assets.LoadMaterial(loaded.Material);
        _material.SetVector4(MaterialParameterNames.DiffuseColor, new Vector4(loaded.NeonColor[0], loaded.NeonColor[1], loaded.NeonColor[2], loaded.BodyOpacity));
        _material.SetVector4(MaterialParameterNames.CustomVector0, new Vector4(loaded.RimStrength, loaded.RimPower, loaded.FadeSeconds, loaded.BodyOpacity));
        _material.SetVector4(MaterialParameterNames.CustomVector1, new Vector4(loaded.StripeSpacingPixels, loaded.StripeSpeedPixelsPerSecond, 0, 0));
        _material.SetBlendMode(loaded.BlendMode);
        _ages = new float[loaded.MaximumCount];
        Array.Fill(_ages, loaded.FadeSeconds);

    }
    /// <summary>
    /// 武器の速さを測り、残像を薄れさせる。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (_settings is not { } config || !TryPrepare(config)) {

            return;

        }

        _sinceCapture += deltaSeconds;
        for (int index = 0; index < _pool.Length; ++index) {

            if (_ages[index] >= config.FadeSeconds) {

                continue;

            }

            _ages[index] += deltaSeconds;
            float alpha = MathF.Max(0.0f, 1.0f - _ages[index] / config.FadeSeconds);
            _pool[index].Passes.Main.SetTint(new Vector4(1, 1, 1, alpha * alpha), config.BlendMode);
            if (alpha <= 0.0f) {

                _pool[index].SetEnabled(false);

            }

        }

        if (deltaSeconds <= 0.0f || _source is null || !_source.TryGetNodePosition(config.Node, out Vector3 position)) {

            return;

        }

        _speed = _previous is { } previous ? Vector3.Distance(previous, position) / deltaSeconds : 0.0f;
        _previous = position;

    }
    /// <summary>
    /// 描画の直前、武器を速く振っていれば今の姿勢を写し取ってコピーを置く。
    /// </summary>
    public override void Render() {

        if (_settings is not { } config || _source is null || _pool.Length == 0 || !_source.Enabled) {

            return;

        }

        if (_speed < config.MinimumSpeed || _sinceCapture < config.IntervalSeconds || _boss is { WeaponTrailActive: false }) {

            return;

        }

        _sinceCapture = 0.0f;
        _pool[_slot].CaptureFrom(_source);
        _pool[_slot].Passes.Main.SetTint(Vector4.One, config.BlendMode);
        _pool[_slot].SetEnabled(true);
        _ages[_slot] = 0.0f;
        _slot = (_slot + 1) % _pool.Length;

    }
    /// <summary>
    /// 残像を解放する。
    /// </summary>
    public override void OnDestroy() {

        foreach (ModelPoseSnapshot snapshot in _pool) {

            snapshot.Dispose();

        }

        _pool = [];

    }

    /// <summary>
    /// 無効化した時は残像を消す。
    /// </summary>
    /// <param name="active">有効か</param>
    protected override void OnActiveStateChanged(bool active) {

        base.OnActiveStateChanged(active);
        if (active || _settings is not { } config) {

            return;

        }

        Array.Fill(_ages, config.FadeSeconds);
        _previous = null;
        foreach (ModelPoseSnapshot snapshot in _pool) {

            snapshot.SetEnabled(false);

        }

    }

    /// <summary>
    /// 元のモデルの準備ができたら、残像のコピーを一度だけ作る。
    /// </summary>
    /// <param name="config">残像の設定</param>
    /// <returns>コピーを使えるならtrue</returns>
    private bool TryPrepare(WeaponAfterimageSettings config) {

        if (_pool.Length > 0) {

            return true;

        }

        if (_source is not { IsReady: true } || _material is null) {

            return false;

        }

        _pool = new ModelPoseSnapshot[config.MaximumCount];
        for (int index = 0; index < _pool.Length; ++index) {

            ModelPoseSnapshot snapshot = _source.CreatePoseSnapshot($"{GameObject.Name}WeaponAfterimage{index}");
            snapshot.Passes.Main.SetScreenLayer(ScreenLayer.Scene);
            snapshot.Passes.Main.Material = _material;
            snapshot.Passes.Main.SetHiddenSourceSlots(config.HiddenSlots);
            snapshot.Passes.Main.SetTint(new Vector4(1, 1, 1, 0), config.BlendMode);
            snapshot.SetEnabled(false);
            _pool[index] = snapshot;

        }

        return false;

    }

}
