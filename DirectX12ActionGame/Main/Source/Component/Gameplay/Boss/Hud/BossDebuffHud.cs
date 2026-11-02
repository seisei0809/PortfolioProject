using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.UI;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 設定した基準位置から有効なデバフを右へ並べ、蓄積型だけアイコンの右に個数を表示する。
/// </summary>
[SceneComponent("BossDebuffHud")]
public sealed class BossDebuffHud : BossHudPart {

    /// <summary>
    /// アイコンと子の個数表示を持つ、非表示の見本を保持する。
    /// </summary>
    [SerializeField]
    private GameObject? slotTemplate = null;
    /// <summary>
    /// アイコン間の間隔を保持する。
    /// </summary>
    [SerializeField]
    private float spacing = 60;

    /// <summary>
    /// 見本から生成した表示を所有する。
    /// </summary>
    private UIElementPool? pool;
    /// <summary>
    /// 見本が指定する先頭の配置位置を保持する。
    /// </summary>
    private Vector2 origin;
    /// <summary>
    /// 種類ごとに作ったアイコンと個数の表示を保持する。読込中に作り、使い回す。
    /// </summary>
    private readonly Dictionary<string, (SpriteRenderer Icon, TextRenderer Count)> _slots = [];

    /// <summary>
    /// 所有分の表示を解放する。
    /// </summary>
    public override void OnDestroy() {

        pool?.Dispose();
        pool = null;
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

        PlayerController source = BattleHudSources.For(Scene).Player;
        SettingsValidation.Number(spacing, "BossDebuffHud.spacing", inclusiveMinimum: false);
        GameObject template = slotTemplate ?? throw new InvalidDataException("BossDebuffHud.slotTemplateを指定してください。");
        RectTransform layout = template.RequireComponent<RectTransform>("デバフのひな形にはRectTransformが必要です。");
        template.RequireComponent<SpriteRenderer>("デバフのひな形にはアイコンが必要です。");
        template.Children.Single().RequireComponent<TextRenderer>("デバフのひな形には個数表示用の子を一つ配置してください。");
        origin = layout.Position;
        pool = new UIElementPool(template, layout.Parent
            ?? throw new InvalidDataException("デバフのひな形には配置の基準となる親が必要です。"));
        foreach (DebuffDefinition definition in source.DebuffDefinitions.GroupBy(d => d.Id).Select(g => g.First())
            .OrderBy(d => d.Order).ThenBy(d => d.Id, StringComparer.Ordinal)) {

            pool.Add(item => {

                SpriteRenderer icon = item.GetComponent<SpriteRenderer>()!;
                icon.ConfigureTexture(definition.Icon);
                icon.Color = new Vector4(definition.Color[0], definition.Color[1], definition.Color[2], 1);
                TextRenderer count = item.Children.Single().GetComponent<TextRenderer>()!;
                icon.Visible = false;
                count.Visible = false;
                _slots.Add(definition.Id, (icon, count));

            });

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

        int index = 0;
        foreach (DebuffStatus debuff in status.Debuffs) {

            if (!_slots.TryGetValue(debuff.Definition.Id, out (SpriteRenderer Icon, TextRenderer Count) slot)) {

                continue;

            }
            Vector2 iconPosition = origin + new Vector2(index++ * spacing, 0);
            slot.Icon.Position = iconPosition;
            slot.Icon.Visible = true;
            // 個数はアイコンの右側の中央に置く。
            slot.Count.Text = debuff.Stacks > 0 ? "×" + debuff.Stacks : string.Empty;
            slot.Count.Visible = debuff.Stacks > 0;

        }

    }

    /// <summary>
    /// 個々の表示状態を解除する。
    /// </summary>
    private void Hide() {

        foreach ((SpriteRenderer Icon, TextRenderer Count) slot in _slots.Values) {

            slot.Icon.Visible = false;
            slot.Count.Visible = false;

        }

    }

}
