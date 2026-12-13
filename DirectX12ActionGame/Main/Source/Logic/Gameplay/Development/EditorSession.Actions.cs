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
    /// 編集対象の参照先とClip一覧を作り直す。
    /// </summary>
    /// <param name="value">選んだボスの番号</param>
    private void SelectBoss(int value) {

        EndAttackTimelinePreview();
        repeat = automatic = false;
        selected = value;
        EditorBossDefinition item = definition.Bosses[value];
        catalog = new EditorFieldCatalog(workspace, item, definition.EditableFields);
        EditorBossPreviewFactory.EnsureAttacksRegistered();
        availableAttacks = BossProfile.Load(context.Assets, item.Profile).Attacks.ToArray();
        attackTimelineTime = 0.0f;
        attackIndex = clipIndex = fileIndex = fieldPage = 0;

    }
    /// <summary>
    /// 一つの値を編集し、必要なら新しい設定で攻撃を試す。
    /// </summary>
    /// <param name="path">Assetsからの相対JSONパス</param>
    /// <param name="field">書き換える値の位置と型</param>
    /// <param name="value">新しい値</param>
    /// <param name="isTimeline">時間軸と同じ検証・履歴を使うか</param>
    private void Edit(string path, EditorField field, double value, bool isTimeline) {

        if (isTimeline) {

            string updated = EditorJsonDocument.Patch(workspace.ReadSource(path), field, value);
            attackTimeline.Commit(updated, null, (text, time) => ApplyAttackTimeline(path, text, time));
            return;

        }
        workspace.Set(path, field, value);
        message = "未保存の変更: " + path;
        if (retryOnChange && editingAttack && spawned == selected) {

            RetryAttack();

        }

    }
    /// <summary>
    /// 既存のProfile検証とTimeline検証へ、編集内容を渡す。
    /// </summary>
    private void Validate() {

        workspace.Validate();
        context.Assets.InvalidateDataCache();
        _ = PlayerProfile.Load(context.Assets, "Characters/Player.profile.json");
        EditorBossPreviewFactory.EnsureAttacksRegistered();
        foreach (EditorBossDefinition item in definition.Bosses) {

            BossProfile profile = BossProfile.Load(context.Assets, item.Profile);
            if (boss is { IsRuntimeReady: true } && spawned >= 0 && definition.Bosses[spawned].Profile == item.Profile) {

                preview!.Validate(profile);

            }

            foreach (BossAttackSettings attack in profile.Attacks) {

                foreach (string path in attack.TimelinePaths().Where(path => !string.IsNullOrWhiteSpace(path))) {

                    _ = ActionTimeline.Load(context.Assets, path);

                }

            }

        }

    }
    /// <summary>
    /// 検証した変更を元JSONへ保存し、保存したファイルの数を表示する。
    /// </summary>
    private void Save() {

        try {

            Validate();
            cinematics.Validate();
            int saved = workspace.Save();
            message = saved == 0 ? "保存する変更はありません。" : "保存しました（" + saved + " ファイル）。";

        }
        catch (Exception exception) when (exception is IOException or InvalidDataException or UnauthorizedAccessException or JsonException or ArgumentException or InvalidOperationException or AggregateException) {

            context.Notifications.Show("保存に失敗しました");
            throw;

        }

    }
    /// <summary>
    /// ボスの攻撃を、実際の状態機械と攻撃の実装から一回実行する。
    /// </summary>
    private void PlayAttack() => PlayAttack(null);
    /// <summary>
    /// 読込後のProfileから対象の攻撃を選び、既存の攻撃処理で再生する。
    /// </summary>
    /// <param name="id">指定した攻撃ID。nullなら現在の選択</param>
    private void PlayAttack(string? id) {

        if (boss is not { IsRuntimeReady: true } target || !target.Animator.IsReady || target.Profile.Attacks.Count == 0) {

            return;

        }

        BossAttackSettings settings = id is null ? target.Profile.Attacks[attackIndex] : target.Profile.GetAttack(id);
        EndAttackTimelinePreview();
        preview!.PlayAttack(settings);
        automatic = false;

    }
    /// <summary>
    /// 設定キャッシュと調整Sceneを作り直し、残った効果をそのSceneとともに解放する。
    /// </summary>
    private void Reload() {

        if (flow.DevelopmentServices is not { } services) {

            return;

        }

        context.Assets.InvalidateDataCache();
        EndAttackTimelinePreview();
        boss = null;
        preview = null;
        previewInitialized = false;
        connected = null;
        services.Router.Begin(EditorWorkshopPage.ScenePath);
        services.Navigate(FrontEndPage.Workshop);

    }
    /// <summary>
    /// 試遊を終え、編集内容と選択を保って調整ワールドへ戻る。
    /// </summary>
    private void ReturnToWorkshop() {

        cinematics.Close();
        context.Core.CursorLocked = false;
        repeat = automatic = false;
        afterReload = null;
        Reload();

    }
    /// <summary>
    /// 編集・保存・再生の失敗をツール内へ表示し、作業を継続できるようにする。
    /// </summary>
    /// <param name="action">実行する処理</param>
    private void Run(Action action) {

        try {

            action();

        }
        catch (Exception exception)when (exception is IOException or InvalidDataException or UnauthorizedAccessException or JsonException or ArgumentException or InvalidOperationException or AggregateException or CoreException) {

            repeat = false;
            if (exception is CoreException || attackTimelinePreview is { IsPlaying: true }) {

                EndAttackTimelinePreview();

            }
            message = "操作に失敗しました: " + exception.Message;
            Console.Error.WriteLine(message);

        }

    }

}
