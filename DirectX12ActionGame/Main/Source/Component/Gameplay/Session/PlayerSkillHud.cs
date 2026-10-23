using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// プレイヤーの現在属性のスキルの充填を、属性色の細い残量バーで表示する。
/// </summary>
[SceneComponent("PlayerSkillHud")]
public sealed class PlayerSkillHud : Component {

    /// <summary>
    /// 表示元のプレイヤーを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? player = null;
    /// <summary>
    /// スキルの充填を描く塗りのスプライトの参照を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? fill = null;
    /// <summary>
    /// 塗りの背景のスプライトの参照を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? back = null;

    /// <summary>
    /// Start時に解決した表示元・スプライト・満タン時の幅を保持する。
    /// </summary>
    private SkillBound? _bound;

    /// <summary>
    /// 表示元とスプライトを解決し、満タン時の幅をSceneから取得する。
    /// </summary>
    public override void Start() {

        PlayerStatusPresenter presenter = player.RequireComponent<PlayerController>("PlayerSkillHud.player requires PlayerController.").Status;
        SpriteRenderer fillSprite = fill.RequireComponent<SpriteRenderer>("PlayerSkillHud.fill requires SpriteRenderer.");
        SpriteRenderer backSprite = back.RequireComponent<SpriteRenderer>("PlayerSkillHud.back requires SpriteRenderer.");
        if (ReferenceEquals(fillSprite, backSprite)) {

            throw new InvalidDataException("PlayerSkillHud requires a separate fill and back sprite.");

        }

        _bound = new SkillBound {
            Player = presenter,
            Fill = fillSprite,
            Back = backSprite,
            FullSize = fillSprite.Size
        };
        fillSprite.Visible = false;
        backSprite.Visible = false;

    }
    /// <summary>
    /// 行動更新後の充填を幅へ反映し、使用可能になったら色を明るくする。
    /// </summary>
    /// <param name="deltaSeconds">実経過秒</param>
    public override void LateUpdate(float deltaSeconds) {

        if (_bound is not { } bound) {

            return;

        }

        if (!bound.Player.IsRuntimeReady) {

            bound.Fill.Visible = false;
            bound.Back.Visible = false;
            return;

        }

        PlayerStatusSnapshot status = bound.Player.Snapshot;
        // 充填の割合で幅を決め、0のときは描画しない。
        bound.Fill.Size = new Vector2(bound.FullSize.X * status.SkillGauge, bound.FullSize.Y);
        bound.Fill.Visible = status.SkillGauge > 0.0f;
        // 溜め中は色を暗くし、使用可能になると属性色そのままで表示する。
        Vector4 color = status.ElementColor;
        bound.Fill.Color = status.SkillGauge >= 1.0f ? color : new Vector4(color.X * 0.5f, color.Y * 0.5f, color.Z * 0.5f, 1.0f);
        bound.Back.Visible = true;

    }

    /// <summary>
    /// Start時に解決した表示部品と満タン時の幅をまとめる。
    /// </summary>
    private sealed class SkillBound {

        /// <summary>
        /// 読み取り専用のプレイヤーの表示窓口を取得または設定する。
        /// </summary>
        internal required PlayerStatusPresenter Player { get; init; }
        /// <summary>
        /// 解決済みの塗りのスプライトを取得または設定する。
        /// </summary>
        internal required SpriteRenderer Fill { get; init; }
        /// <summary>
        /// 解決済みの背景のスプライトを取得または設定する。
        /// </summary>
        internal required SpriteRenderer Back { get; init; }
        /// <summary>
        /// Sceneに設定された満タン時のサイズを取得または設定する。
        /// </summary>
        internal required Vector2 FullSize { get; init; }

    }

}
