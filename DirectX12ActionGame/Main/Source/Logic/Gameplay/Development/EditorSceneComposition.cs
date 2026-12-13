using System.Text.Json;
using System.Text.Json.Nodes;

using Seisei3DActionGame.Editor;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 調整用の床と、戦闘Sceneにあるボスの定義を読み込む直前に組み合わせる。ファイルへ書き出さない。
/// </summary>
internal static class EditorSceneComposition {

    /// <summary>
    /// 既存の部品と参照IDを保ったまま、選んだボスを調整用Sceneへ追加する。
    /// </summary>
    /// <param name="text">調整用Scene</param>
    /// <param name="workspace">元の戦闘Sceneの読込先</param>
    /// <param name="boss">選んだボス。nullならプレイヤーだけ</param>
    /// <returns>SceneLoaderへ渡す実行時の構成</returns>
    internal static string Compose(string text, EditorAssetWorkspace workspace, EditorBossDefinition? boss) {

        if (boss is null) {

            return text;

        }

        using var baseDocument = EditorJsonDocument.Parse(text);
        using var sourceDocument = EditorJsonDocument.Parse(workspace.ReadSource(boss.Scene));
        JsonObject root = JsonNode.Parse(baseDocument.RootElement.GetRawText(), null, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })!.AsObject();
        JsonArray objects = root["gameObjects"]!.AsArray();
        JsonNode source = JsonNode.Parse(sourceDocument.RootElement.GetRawText(), null, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })!;
        foreach (JsonNode? node in source["gameObjects"]!.AsArray()) {

            if (node is not JsonObject original || !boss.Objects.Contains(original["id"]?.GetValue<string>())) {

                continue;

            }

            JsonObject copy = original.DeepClone().AsObject();
            JsonArray components = copy["components"]!.AsArray();
            foreach (JsonNode? component in components.ToArray()) {

                if (boss.ExcludeComponents.Contains(component?["type"]?.GetValue<string>())) {

                    components.Remove(component);

                }

            }

            if (boss.Activate.Contains(copy["id"]!.GetValue<string>())) {

                copy.Remove("active");

            }

            if (copy["id"]!.GetValue<string>() == boss.Actor) {

                copy["transform"]!["position"] = new JsonArray(boss.Position.Select(value => (JsonNode? )JsonValue.Create(value)).ToArray());

            }

            int hud = objects.ToList().FindIndex(item => item?["components"]?.AsArray().Any(component => component?["type"]?.GetValue<string>() == "BattleHudScene") == true);
            objects.Insert(hud >= 0 ? hud : objects.Count, copy);

        }

        // 同じデカール部品へ、選んだ敵の定義を渡す。
        foreach (JsonNode? node in objects) {

            foreach (JsonNode? component in node?["components"]?.AsArray() ?? []) {

                if (component?["type"]?.GetValue<string>() == "BattleHudScene") {

                    component["enemy"] = boss.Actor;

                }

                if (component?["type"]?.GetValue<string>() == "SurfaceDecalSpawner") {

                    component["settings"] = boss.Decals;

                }

            }

        }

        return root.ToJsonString();

    }

    /// <summary>
    /// 元の地形・カメラ・Actorを残し、戦闘開始や決着へ進める部品を台本プレビューのSceneから外す。
    /// </summary>
    /// <param name="text">元のステージのJSON</param>
    /// <param name="entry">台本と舞台の初期状態</param>
    /// <param name="actor">今回動かすボスの構成</param>
    /// <param name="bosses">同じSceneに登場する別のボスも含む一覧</param>
    /// <returns>SceneLoaderへ一度だけ渡す構成</returns>
    internal static string ComposeCinematic(string text, EditorCinematicDefinition entry, EditorBossDefinition actor, IEnumerable<EditorBossDefinition> bosses) {

        JsonObject root = JsonNode.Parse(text, documentOptions: new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true })!.AsObject();
        HashSet<string> hide = new(entry.Hide, StringComparer.Ordinal);
        foreach (EditorBossDefinition other in bosses.Where(item => item.Scene == actor.Scene && item.Actor != actor.Actor)) {

            hide.UnionWith(other.Objects.Except(actor.Objects, StringComparer.Ordinal));

        }

        HashSet<string> exclude = new(actor.ExcludeComponents, StringComparer.Ordinal) {
            "CombatSession", "PlayerWarpIntro", "DragonIntroCinematic", "FallRespawn"
        };
        foreach (JsonObject item in root["gameObjects"]!.AsArray().OfType<JsonObject>()) {

            string? id = item["id"]?.GetValue<string>();
            if (id is not null && hide.Contains(id)) {

                item["active"] = false;

            }
            if (id == actor.Actor || actor.Activate.Contains(id) || entry.Show.Contains(id)) {

                item.Remove("active");

            }
            foreach (JsonNode? component in item["components"]?.AsArray().ToArray() ?? []) {

                string type = component!["type"]!.GetValue<string>();
                if (exclude.Contains(type)) {

                    item["components"]!.AsArray().Remove(component);

                }
                else if (type == "BattleHudScene") {

                    component["enemy"] = actor.Actor;

                }

            }

        }
        return root.ToJsonString();

    }

}
