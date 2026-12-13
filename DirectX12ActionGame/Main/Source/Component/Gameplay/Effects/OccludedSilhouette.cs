using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 柱などの小物に隠れた人物を、隠れた所だけ単色のシルエットで描く。どこを塗るかはShaderが小物だけの深度と比べて決める。
/// 敵に付ける時はplayerを指定し、そのプレイヤーがこの敵をロックオンしている間だけ描く。
/// </summary>
[SceneComponent("OccludedSilhouette")]
public sealed class OccludedSilhouette : Component, IScenePreparation {

    /// <summary>
    /// シルエットを描くMaterialのPathを保持する。
    /// </summary>
    [SerializeField]
    private string material = "Materials/OccludedSilhouette.material.json";
    /// <summary>
    /// 敵に付ける時の、ロックオンしているかを見るプレイヤーを保持する。指定した時は、そのプレイヤーがこの敵をロックオンしている間だけ描く。
    /// 空なら常に描く（プレイヤー自身に付ける時）。
    /// </summary>
    [SerializeField]
    private GameObject? player = null;

    /// <summary>
    /// 姿勢を写す元の骨付きモデルを保持する。
    /// </summary>
    private RiggedModelRenderer? _source;
    /// <summary>
    /// シルエットのMaterialを保持する。
    /// </summary>
    private Material? _material;
    /// <summary>
    /// シルエットを描く、元のモデルに重ねるパスを保持する。元のモデルの準備ができてから借りる。
    /// </summary>
    private ModelPass? _pass;
    /// <summary>
    /// ロックオンしているかを見るプレイヤーを保持する。playerが空ならnull。
    /// </summary>
    private PlayerController? _player;
    /// <summary>
    /// この敵のロックオンの的を保持する。playerを指定した時に使う。
    /// </summary>
    private LockOnTarget? _lockOnTarget;

    /// <summary>
    /// パスを借り終えたかを取得する。ロードの待ちに使う。
    /// </summary>
    bool IScenePreparation.IsPrepared => _pass is not null;

    /// <summary>
    /// Materialと元のモデルを確かめる。
    /// </summary>
    public override void Start() {

        SettingsValidation.Text(material, "OccludedSilhouette.material");
        _material = Assets.LoadMaterial(material);
        _source = GameObject.RequireComponent<RiggedModelRenderer>("OccludedSilhouetteには同じGameObjectの骨付きモデルが必要です。");
        if (player is not null) {

            _player = player.RequireComponent<PlayerController>("OccludedSilhouette.playerにはPlayerControllerが必要です。");
            _lockOnTarget = GameObject.RequireComponent<LockOnTarget>("ロックオン中だけ描くOccludedSilhouetteには、同じGameObjectのLockOnTargetが必要です。");

        }

    }
    /// <summary>
    /// 元のモデルの準備ができたら、表示する前（ロード中）にパスとMaterialを用意する。
    /// </summary>
    /// <param name="deltaSeconds">経過秒数</param>
    public override void Update(float deltaSeconds) {

        if (_pass is not null || _material is null || _source is not { IsReady: true } source) {

            return;

        }

        _pass = source.Passes.Add();
        _pass.SetScreenLayer(ScreenLayer.Overlay);
        _pass.Material = _material;

    }
    /// <summary>
    /// 元のモデルが見えている間（敵はロックオン中だけ）パスを描く。
    /// </summary>
    public override void Render() {

        if (_pass is null) {

            return;

        }

        // 敵はプレイヤーがロックオンしている間だけ描く。
        bool lockedOn = _player is null || (_lockOnTarget is not null && ReferenceEquals(_player.LockOnTarget, _lockOnTarget));
        bool shown = Enabled && lockedOn && _source is { IsReady: true, Enabled: true } && GameObject.ActiveInHierarchy;
        _pass.Enabled = shown;

    }
    /// <summary>
    /// 無効にされたらパスを描かない。
    /// </summary>
    /// <param name="active">有効になったならtrue</param>
    protected override void OnActiveStateChanged(bool active) {

        base.OnActiveStateChanged(active);
        if (!active) {

            if (_pass is not null) {

                _pass.Enabled = false;

            }

        }

    }
    /// <summary>
    /// 借りたパスを返す。
    /// </summary>
    public override void OnDestroy() {

        if (_pass is not null && _source is not null) {

            _source.Passes.Remove(_pass);

        }
        _pass = null;

    }

}
