using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 魔王の第1形態（王）。共通のボス戦闘へ、玉座の前に刺さった剣と、左右の向き直りの技の判定を接続する。
/// 1段目は剣、2段目は素手（段ごとの構えは段階の設定で切り替える）。撃破の代わりに覚醒の演出部品へ委ね、第2形態（God）へ交代する。
/// </summary>
[SceneComponent("DemonKingBossController")]
public sealed class DemonKingBossController : BossController {

    /// <summary>
    /// 玉座の前の段に刺さった剣のGameObjectを保持する。登場で魔王が握る瞬間に消す。
    /// </summary>
    [SerializeField]
    private GameObject? plantedSword = null;
    /// <summary>
    /// 剣を吹き飛ばす演出で飛ばす剣のGameObjectを保持する（握りを原点にした剣のモデル）。
    /// </summary>
    [SerializeField]
    private GameObject? flyingSword = null;
    /// <summary>
    /// 登場を飛ばす再戦で、戦闘を始める足元の位置を保持する。
    /// </summary>
    [SerializeField]
    private float[] battleStart = [];
    /// <summary>
    /// 戦闘広場（床の魔法陣）の中央の足元（World）を保持する。剣を吹き飛ばす演出と覚醒の座標系の原点に使う。
    /// </summary>
    [SerializeField]
    private GameObject? arenaFrame = null;

    /// <summary>
    /// 剣を吹き飛ばす演出で飛ばす剣を取得する。
    /// </summary>
    internal GameObject? FlyingSword => flyingSword;
    /// <summary>
    /// 戦闘広場の中央の足元を取得する。
    /// </summary>
    internal Vector3 ArenaCenter => ArenaFrame.Transform.GetPosition();
    /// <summary>
    /// 演出の座標系の正面を取得する。
    /// </summary>
    internal Vector3 ArenaForward => GameMath.DirectionFromYaw(ArenaFrame.Transform.Rotation[1]);

    /// <summary>
    /// Sceneで指定された戦闘広場の基準を取得する。
    /// </summary>
    private GameObject ArenaFrame => arenaFrame ?? throw new InvalidOperationException("戦闘広場の基準がありません。");

    /// <summary>
    /// 設定値を検証してから共通の部品を組み立てる。
    /// </summary>
    public override void Start() {

        SettingsValidation.Require(battleStart is { Length: 3 } && battleStart.All(float.IsFinite), "DemonKingBossController.battleStart",
            "戦闘を始める足元の位置を3個の有限の数値で指定してください。");
        SettingsValidation.NotNull(arenaFrame, "DemonKingBossController.arenaFrame", "戦闘広場の基準を指定してください。");
        base.Start();

    }
    /// <summary>
    /// 刺さった剣を出す・消す。
    /// </summary>
    /// <param name="visible">出すならtrue</param>
    internal void SetPlantedSwordVisible(bool visible) {

        if (plantedSword is not null) {

            plantedSword.Active = visible;

        }

    }

    /// <summary>
    /// 左右の向き直りの技を相手の側で選ぶ動き方を作る。
    /// </summary>
    /// <returns>魔王の動き方</returns>
    private protected override BossLocomotion CreateLocomotion() => new DemonKingLocomotion();
    /// <summary>
    /// 再戦では登場を飛ばすので、剣を持った状態で戦闘の開始位置へ置き、刺さった剣と飛ばした剣を消す。
    /// </summary>
    protected override void OnBossReset() {

        SetPlantedSwordVisible(false);
        if (flyingSword is not null) {

            flyingSword.Active = false;

        }

        SetBodyRendering(true);
        Motor.Teleport(new Vector3(battleStart[0], battleStart[1], battleStart[2]) + Vector3.UnitY * FootOffset);
        Motor.FaceImmediately(GameMath.FlatDirection(Target.Position - Position, 1.0e-3f, Forward));

    }

}
