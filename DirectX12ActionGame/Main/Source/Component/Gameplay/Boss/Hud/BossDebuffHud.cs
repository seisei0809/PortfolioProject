using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// ボスゲージの左下から有効なデバフを右へ並べ、蓄積型だけアイコンの下に個数を表示する。
/// </summary>
[SceneComponent("BossDebuffHud")]
public sealed class BossDebuffHud : BossHudPart {

    /// <summary>
    /// デバフ定義を持つプレイヤーを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? definitionsFrom = null;
    /// <summary>
    /// 配置の基準となるゲージを保持する。
    /// </summary>
    [SerializeField]
    private GameObject? gauge = null;
    /// <summary>
    /// ゲージ左下からのXYのずれを保持する。
    /// </summary>
    [SerializeField]
    private float[] offset = [0, 24];
    /// <summary>
    /// アイコンの辺の長さを保持する。
    /// </summary>
    [SerializeField]
    private float iconSize = 28;
    /// <summary>
    /// アイコン間の間隔を保持する。
    /// </summary>
    [SerializeField]
    private float spacing = 36;
    /// <summary>
    /// 個数の文字サイズを保持する。
    /// </summary>
    [SerializeField]
    private float countSize = 18;

    /// <summary>
    /// OnStart時に解決した表示部品をまとめて保持する。
    /// </summary>
    private DebuffBound? _bound;
    /// <summary>
    /// 自身で生成した表示用Objectを保持する。
    /// </summary>
    private readonly List<GameObject> _objects = [];

    /// <summary>
    /// 破棄時に自身が作った表示を解放する。
    /// </summary>
    public override void OnDestroy() {

        foreach (GameObject item in _objects) {

            Scene.RemoveGameObject(item);

        }
        _objects.Clear();
        _slots.Clear();

    }

    /// <summary>
    /// 無効化時に動的な表示をその場で隠す。
    /// </summary>
    /// <param name="active">実効Active状態</param>
    protected override void OnActiveStateChanged(bool active) {

        base.OnActiveStateChanged(active);
        if (!active) {

            Hide();

        }

    }

    /// <summary>
    /// スキルから定義を列挙し、戦闘開始前にアイコンと文字を準備する。
    /// </summary>
    internal override void OnStart() {

        SpriteRenderer gaugeSprite = Require<SpriteRenderer>(gauge, nameof(gauge));
        _bound = new DebuffBound { Gauge = gaugeSprite };
        PlayerController source = Require<PlayerController>(definitionsFrom, nameof(definitionsFrom));
        SettingsValidation.Require(offset is { Length: 2 } && offset.All(float.IsFinite), "BossDebuffHud.offset", "finite XY required");
        SettingsValidation.Number(iconSize, "BossDebuffHud.iconSize", inclusiveMinimum: false);
        SettingsValidation.Number(spacing, "BossDebuffHud.spacing", minimum: iconSize);
        SettingsValidation.Number(countSize, "BossDebuffHud.countSize", inclusiveMinimum: false);
        foreach (DebuffDefinition definition in source.DebuffDefinitions.GroupBy(d => d.Id).Select(g => g.First())) {

            GameObject item = Scene.CreateGameObject("Debuff-" + definition.Id);
            _objects.Add(item);
            SpriteRenderer icon = item.AddComponent<SpriteRenderer>(s => {

                s.Configure(definition.Icon, UIAnchor.TopCenter, 14);
                s.Size = new Vector2(iconSize);
                s.Color = new Vector4(definition.Color[0], definition.Color[1], definition.Color[2], 1);
                s.Visible = false;

            });
            TextRenderer count = item.AddComponent<TextRenderer>(t => {

                t.Configure(UIAnchor.TopCenter, TextHorizontalAlignment.Center, 15);
                t.FontSize = countSize;
                t.Visible = false;

            });
            _slots.Add(definition.Id, (icon, count));

        }

    }
    /// <summary>
    /// 有効な種類だけ詰めて並べる。種類名による分岐は持たない。
    /// </summary>
    /// <param name="status">読み取り専用の表示状態</param>
    /// <param name="deltaSeconds">実時間</param>
    internal override void Refresh(BossStatusSnapshot status, float deltaSeconds) {

        Hide();
        if (!status.Visible) {

            return;

        }
        if (_bound is not { } bound) {

            return;

        }

        Vector2 origin = bound.Gauge.Position + new Vector2(offset[0], bound.Gauge.Size.Y + offset[1]);
        int index = 0;
        foreach (DebuffStatus debuff in status.Debuffs) {

            if (!_slots.TryGetValue(debuff.Definition.Id, out (SpriteRenderer Icon, TextRenderer Count) slot)) {

                continue;

            }
            Vector2 position = origin + new Vector2(index++ * spacing, 0);
            slot.Icon.Position = position;
            slot.Icon.Visible = true;
            slot.Count.Position = position + new Vector2(iconSize * 0.5f, iconSize);
            slot.Count.Text = debuff.Stacks > 0 ? "×" + debuff.Stacks : string.Empty;
            slot.Count.Visible = debuff.Stacks > 0;

        }

    }

    /// <summary>
    /// 読込中に作成して使い回す種類別の表示を保持する。
    /// </summary>
    private readonly Dictionary<string, (SpriteRenderer Icon, TextRenderer Count)> _slots = [];
    /// <summary>
    /// 個々の表示状態を解除する。
    /// </summary>
    private void Hide() {

        foreach ((SpriteRenderer Icon, TextRenderer Count) slot in _slots.Values) {

            slot.Icon.Visible = false;
            slot.Count.Visible = false;

        }

    }

    /// <summary>
    /// OnStart時に解決した状態表示の枠をまとめる。
    /// </summary>
    private sealed class DebuffBound {

        /// <summary>
        /// 状態表示の基準となるゲージを取得する。
        /// </summary>
        internal required SpriteRenderer Gauge { get; init; }

    }

}
