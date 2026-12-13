using System.Text.Json;
using Seisei3DActionGame.Application;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.Editor;

namespace Seisei3DActionGame.Gameplay;

internal sealed partial class EditorSession {

    /// <summary>
    /// 攻撃とClipの選択、再生と停止をGUIへ並べる。
    /// </summary>
    /// <param name="panel">今回のGUI項目を組み立てる先</param>
    private void BuildPlayback(EditorPanel panel) {

        BossController target = boss!;
        string[] attacks = target.Profile.Attacks.Select(item => item.Id).ToArray();
        attackIndex = Math.Clamp(attackIndex, 0, Math.Max(0, attacks.Length - 1));
        panel.Choice("攻撃", attacks, attackIndex, value => {

            attackIndex = value;
            repeat = false;

        });
        panel.Button("攻撃を一回実行", () => pending.Enqueue(PlayAttack), attacks.Length > 0);
        panel.Toggle("繰り返し実行", repeat, value => repeat = value);
        panel.Toggle("通常の自動行動", automatic, value => pending.Enqueue(() => {

            automatic = value;
            preview!.SetAutomatic(value);

        }));
        panel.Button("中断して待機", () => pending.Enqueue(StopPreview));
        string[] clips = catalog!.Clips.ToArray();
        panel.Choice("アニメーション", clips, clipIndex, value => clipIndex = value);
        panel.Toggle("アニメーションをループ", loop, value => loop = value);
        panel.Number("再生速度", speed, 0.1, value => speed = (float)Math.Clamp(value, 0, 4));
        panel.Button("アニメーション再生", () => pending.Enqueue(() => {

            StopPreview();
            target.Animator.Play(new AnimationPlayback { Clip = clips[clipIndex], Restart = true, Loop = loop, Speed = speed });

        }), clips.Length > 0);
        panel.Button("アニメーション停止", () => pending.Enqueue(() => PrepareAnimationPreview().SetAnimationPlayback(loop, 0)));
        var renderer = target.GameObject.GetComponent<RiggedModelRenderer>()!;
        panel.Number("アニメーション時刻 (秒)", renderer.GetAnimationClock().TimeSeconds, 1.0 / 30.0, value => pending.Enqueue(() => {

            RiggedModelRenderer preview = PrepareAnimationPreview();
            preview.SetAnimationPlayback(loop, 0);
            preview.SetAnimationTime((float)Math.Clamp(value, 0, 1000));

        }));
        panel.Text("現在の行動: " + target.StateName);

    }
    /// <summary>
    /// 元のJSONごとに、許可した項目だけをページ分けして表示する。
    /// </summary>
    /// <param name="panel">今回のGUI項目を組み立てる先</param>
    private void BuildEditing(EditorPanel panel) {

        panel.Choice("編集対象", ["ボスの攻撃", "ボスの設定", "プレイヤー"], editingPlayer ? 2 : editingAttack ? 0 : 1, value => pending.Enqueue(() => {

            EndAttackTimelinePreview();
            editingPlayer = value == 2;
            editingAttack = value == 0;
            fileIndex = fieldPage = 0;
            attackTimelineTime = 0.0f;

        }));
        string[] paths;
        IReadOnlyList<string> timelinePaths = [];
        BossAttackSettings? editing = null;
        if (editingAttack) {

            panel.Choice("ボス", definition.Bosses.Select(item => item.Name).ToArray(), selected,
                value => pending.Enqueue(() => SelectBoss(value)));
            attackIndex = Math.Clamp(attackIndex, 0, availableAttacks.Length - 1);
            panel.Choice("攻撃", availableAttacks.Select(item => item.Id).ToArray(), attackIndex, value => pending.Enqueue(() => SelectAttack(value)));
            editing = availableAttacks[attackIndex];
            timelinePaths = AttackTimelinePaths(editing);
            paths = editing.Settings.Length == 0 ? [.. timelinePaths] : [.. timelinePaths, editing.Settings];
            bool ready = spawned == selected && boss is { IsRuntimeReady: true } actor && actor.Animator.IsReady;
            panel.Button("このボスを出現", () => pending.Enqueue(() => {

                spawned = selected;
                Reload();

            }), spawned != selected);
            panel.Button("この攻撃を先頭から再試行", () => pending.Enqueue(RetryAttack), ready);

        }
        else {

            EditorFieldCatalog? source = editingPlayer ? playerCatalog : catalog;
            paths = source?.Files.ToArray() ?? [];

        }
        if (paths.Length == 0) {

            return;

        }
        fileIndex = Math.Clamp(fileIndex, 0, paths.Length - 1);
        if (paths.Length > 1) {

            string[] options = editing is null ? paths : paths.Select(path => AttackFileLabel(editing, path)).ToArray();
            panel.Choice(editingAttack ? "調整する段階・設定" : "編集する設定", options, fileIndex, value => pending.Enqueue(() => SelectEditFile(value)));

        }
        string path = paths[fileIndex];
        bool isTimeline = editingAttack ? timelinePaths.Contains(path, StringComparer.OrdinalIgnoreCase) : path.StartsWith("Timelines/", StringComparison.OrdinalIgnoreCase);
        string contents = workspace.ReadSource(path);
        List<EditorField> fields = EditorSettingFields.Read(contents, definition.EditableFields, EditorFieldCatalog.IsDamageFile(path));
        if (isTimeline) {

            attackTimeline.Bind(path, contents, GameplayTimelineTracks.Attack);
            void Apply(string text, float? time) => ApplyAttackTimeline(path, text, time);
            panel.DrawTimeline = core => attackTimeline.Draw(core, attackTimelineTime, time => SeekAttackTimeline(path, time), Apply,
                pending.Enqueue, key => SelectAttackTimelineKey(path, key));
            attackTimeline.BuildControls(panel, attackTimelineTime, Apply, pending.Enqueue);
            bool canPreview = CanPreviewAttackTimeline;
            panel.Button(attackTimelinePreview is { IsPlaying: true } ? "タイムラインを一時停止" : "タイムラインを再生",
                () => pending.Enqueue(() => ToggleAttackTimelinePlayback(path)), canPreview);
            if (attackTimeline.Selected is { } key) {

                panel.Button("タイムライン全体の設定", () => {

                    attackTimeline.ClearSelection();
                    fieldPage = 0;

                });
                fields = EditorAttackInspector.Read(contents, key, fields);
                if (key.Track.ArrayName == "events") {

                    panel.Button("このイベントを再生", () => pending.Enqueue(() => SelectAttackTimelineKey(path, key)), canPreview);

                }
                if (fields.Count > 0) {

                    panel.Text("値を横ドラッグ。Ctrl＋クリックで数値入力。位置はX＝右、Y＝上、Z＝前。");

                }

            }
            else {

                fields = fields.Where(field => !field.Pointer.AsSpan(1).Contains('/')).ToList();
                if (attackTimeline.HasKeys) {

                    panel.Text("下で「エフェクト」や「攻撃判定」のキーを選ぶと、ここに位置や大きさの設定が出ます。");

                }

            }
            if (editingAttack && !attackTimeline.HasKeys && availableAttacks[attackIndex].Settings.Length > 0) {

                panel.Text("このタイムラインでClipを確認できます。動きや判定は同じ攻撃の専用設定で調整します。");

            }

        }
        int pages = Math.Max(1, (fields.Count + 19) / 20);
        fieldPage = Math.Clamp(fieldPage, 0, pages - 1);
        if (pages > 1) {

            panel.Choice("項目のページ", Enumerable.Range(1, pages).Select(value => value + " / " + pages).ToArray(), fieldPage, value => fieldPage = value);

        }
        foreach (EditorField field in fields.Skip(fieldPage * 20).Take(20)) {

            if (field.IsToggle) {

                panel.Toggle(field.Label, field.Value != 0, value => pending.Enqueue(() => Edit(path, field, value ? 1 : 0, isTimeline)));

            }
            else {

                if (isTimeline && attackTimeline.Selected is not null) {

                    double step = field.Label.Contains("度", StringComparison.Ordinal) ? 0.5 : 0.02;
                    panel.DragNumber(field.Label, field.Value, step, value => pending.Enqueue(() => Edit(path, field, value, isTimeline)));

                }
                else {

                    panel.Number(field.Label, field.Value, field.Label.Contains("時刻", StringComparison.Ordinal) ? 1.0 / 30 : 0.1,
                        value => pending.Enqueue(() => Edit(path, field, value, isTimeline)));

                }

            }

        }

        if (editingAttack && !isTimeline) {

            panel.Toggle("変更時にこの攻撃を再試行", retryOnChange, value => retryOnChange = value);

        }
        panel.Button("変更を適用して初期化", () => pending.Enqueue(() => {

            Validate();
            Reload();

        }));
        panel.Text("時間軸を選ぶとボスのClipをその時刻で確認できます。判定や移動は攻撃を再試行して確認します。");

    }
    /// <summary>
    /// 複数の編集先がある攻撃では、ファイルパスの代わりに用途を表示する。
    /// </summary>
    /// <param name="attack">現在の攻撃</param>
    /// <param name="path">攻撃から参照するJSON</param>
    /// <returns>選択欄に表示する用途</returns>
    private static string AttackFileLabel(BossAttackSettings attack, string path) {

        if (path == attack.Settings) {

            return "専用設定";

        }
        if (path == attack.Leap?.SlamTimeline) {

            return "着地攻撃";

        }
        if (path == attack.FlyingSlash?.WindupTimeline) {

            return "斬撃の予備動作";

        }
        return attack.Leap is not null ? "跳躍開始" : attack.FlyingSlash is not null ? "斬撃の発射" : "攻撃タイムライン";

    }
    /// <summary>
    /// 現在の攻撃の定義が参照するタイムラインを、重複を除いて取得する。
    /// </summary>
    /// <param name="attack">Profileで選んだ攻撃</param>
    /// <returns>発動や着地などに使用するJSON</returns>
    internal static string[] AttackTimelinePaths(BossAttackSettings attack)
        => attack.TimelinePaths().Where(path => !string.IsNullOrWhiteSpace(path)).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();

}
