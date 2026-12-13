#if DEBUG
using System.Numerics;
using Seisei3DActionGame.Debugging;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 開発用：今いる敵の状態と、攻撃の抽選の候補と重みを見るパネル。DebugとEditorのビルドだけにあり、F4で出し入れする。
/// 敵は毎回読み込み中のSceneから探す。ボスは戦闘ごとにSceneと一緒に作り直されるため、参照を持ち越さない。
/// </summary>
internal sealed class BossAiPanel {

    /// <summary>
    /// 出し入れの操作を保持する。
    /// </summary>
    private readonly InputAction _toggle;
    /// <summary>
    /// パネルを出しているかを保持する。
    /// </summary>
    private bool _visible;

    /// <summary>
    /// 出し入れの操作を受け取る。
    /// </summary>
    /// <param name="input">入力</param>
    internal BossAiPanel(Input input) => _toggle = input.GetActionMap("System").GetAction("ToggleAiPanel");

    /// <summary>
    /// F4で出し入れし、出している間は敵ごとの情報を並べる。Core.Updateの後、EndFrameの前に呼ぶ。
    /// </summary>
    /// <param name="context">共有の実行環境</param>
    internal void Draw(GameContext context) {

        if (_toggle.WasPressedThisFrame()) {

            _visible = !_visible;

        }

        if (!_visible) {

            return;

        }

        List<ToolUiItem> items = [];
        void Line(string text) => items.Add(new ToolUiItem { Kind = ToolUiKind.Text, Label = text });
        foreach (Scene scene in context.SceneManager.Scenes) {

            foreach (BossController boss in scene.GetComponents<BossController>()) {

                if (!boss.IsRuntimeReady || !boss.GameObject.ActiveInHierarchy) {

                    continue;

                }
                Describe(boss, Line);

            }

        }

        if (items.Count == 0) {

            Line("敵がいません。");

        }

        context.Core.DrawToolPanel("敵AI / F4", items);

    }

    /// <summary>
    /// 敵1体分の状態・待っている攻撃・抽選の候補を書き出す。
    /// </summary>
    /// <param name="boss">敵</param>
    /// <param name="line">1行を追加する処理</param>
    private static void Describe(BossController boss, Action<string> line) {

        line($"■ {boss.Profile.DisplayName}  HP {boss.Health.Current:0}/{boss.Health.Maximum:0}  段階 {boss.StageIndex + 1}");
        line($"状態: {boss.StateName}  動き方: {boss.Locomotion.DisplayName}  姿勢: {(boss.Locomotion.Stance.Length > 0 ? boss.Locomotion.Stance : "-")}");
        if (!boss.Target.IsRuntimeReady) {

            return;

        }

        float distance = boss.DistanceToTarget;
        Vector3 toTarget = GameMath.Flat(boss.Target.Position - boss.Position);
        float angle = toTarget.LengthSquared() > 1.0e-4f
            ? GameMath.RadiansToDegrees(MathF.Acos(Math.Clamp(Vector3.Dot(boss.Forward, Vector3.Normalize(toTarget)), -1.0f, 1.0f))) : 0.0f;
        bool restricted = boss.IsMovementRestricted;
        line($"距離 {distance:0.0}m  角度 {angle:0}°  拘束 {(restricted ? "あり" : "なし")}");
        if (boss.CurrentState is BossIdleState idle) {

            line($"待っている攻撃: {(idle.PendingAttack.Length > 0 ? idle.PendingAttack : "-")}  構えの残り {idle.RecoverySeconds:0.00}秒");

        }

        BossSelectionPreview preview = boss.Selector.Preview(boss.StageIndex, distance, restricted, boss.Locomotion.Stance, angle);
        line($"距離の帯: {preview.Band}" + (preview.Override.Length > 0 ? $"  優先: {preview.Override}" : string.Empty));
        float total = preview.Weights.Sum(pair => pair.Value);
        if (preview.Weights.Count == 0) {

            line("  候補なし（その場で待つ）");

        }

        // 重みの大きい順に、抽選で選ばれる割合と並べる。
        foreach ((string id, float weight) in preview.Weights.OrderByDescending(pair => pair.Value)) {

            line($"  {id,-18} 重み {weight,6:0.00}  {(total > 0.0f ? weight / total : 0.0f),6:P0}");

        }

        if (preview.Cooldowns.Count > 0) {

            line("再使用待ち: " + string.Join("  ", preview.Cooldowns.Select(pair => $"{pair.Key} {pair.Value:0.0}秒")));

        }

        line("最近: " + (preview.History.Count > 0 ? string.Join(" ← ", preview.History) : "-"));
        line($"張り付き {preview.ClingSeconds:0.0}秒  遠い {preview.FarSeconds:0.0}秒  当てていない {preview.SinceHitSeconds:0.0}秒");
        line(string.Empty);

    }

}
#endif
