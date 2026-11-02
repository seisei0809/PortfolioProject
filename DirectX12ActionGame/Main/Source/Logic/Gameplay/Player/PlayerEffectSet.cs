using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// プレイヤー専用の妖精と表示プールを一度生成し、所有者とともに解放する。
/// </summary>
internal sealed class PlayerEffectSet : IDisposable {

    /// <summary>
    /// 生成先と親階層になる所有者を保持する。
    /// </summary>
    private readonly GameObject owner;
    /// <summary>
    /// 部分的な構築失敗も含めて解放するObjectを保持する。
    /// </summary>
    private readonly List<GameObject> objects = [];
    /// <summary>
    /// 番号順の妖精を保持する。
    /// </summary>
    private readonly List<FairyCompanion> fairies = [];
    /// <summary>
    /// 設定順に確保したスキル表示を保持する。
    /// </summary>
    private readonly List<SkillVisual> visuals = [];

    /// <summary>
    /// 所有者専用の単発Particle生成先を取得する。
    /// </summary>
    internal EffectSpawner Spawner { get; }
    /// <summary>
    /// この所有者だけの妖精を取得する。
    /// </summary>
    internal IReadOnlyList<FairyCompanion> Fairies => fairies;
    /// <summary>
    /// この所有者だけの表示プールを取得する。
    /// </summary>
    internal IReadOnlyList<SkillVisual> Visuals => visuals;

    /// <summary>
    /// 設定数の複製をロード中に作り、スキルへ直接渡せる形で保持する。
    /// </summary>
    /// <param name="actor">表示を所有するプレイヤー</param>
    /// <param name="settings">検証済みの表示設定</param>
    internal PlayerEffectSet(PlayerController actor, PlayerVisualSettings settings) {

        owner = actor.GameObject;
        try {

            GameObject emitterHost = NewObject("effects");
            Spawner = emitterHost.AddComponent<EffectSpawner>(part => part.Configure(settings.Preload, settings.MaximumActive));
            Attach(emitterHost);
            for (int index = 0; index < settings.Companions.Slots.Count; ++index) {

                GameObject item = NewObject($"fairy-{index}");
                item.Transform.Position = (float[])settings.Companions.Slots[index].Offset.Clone();
                FairyCompanion companion = item.AddComponent<FairyCompanion>(part => part.Configure(owner, index, settings.Companions));
                item.AddComponent<ParticleEmitter>(part => part.Configure(settings.Companions.Effect, autoPlay: true));
                Attach(item);
                fairies.Add(companion);

            }
            foreach (PlayerVisualPoolSettings pool in settings.Pools) {

                for (int index = 0; index < pool.Count; ++index) {

                    GameObject item = NewObject($"visual-{visuals.Count}");
                    item.Transform.Position = (float[])settings.PoolPosition.Clone();
                    SkillVisual visual = item.AddComponent<SkillVisual>(part => part.Configure(pool.Group));
                    item.AddComponent<ParticleEmitter>(part => part.Configure(pool.Effect, autoPlay: false));
                    Attach(item);
                    visuals.Add(visual);

                }

            }

        }
        catch {

            Dispose();
            throw;

        }

    }
    /// <summary>
    /// 所有者だけの表示をSceneから外す。Scene終了や親削除後の再呼出しも許可する。
    /// </summary>
    public void Dispose() {

        List<Exception> failures = [];
        for (int index = objects.Count - 1; index >= 0; --index) {

            GameObject item = objects[index];
            try {

                item.Scene?.RemoveGameObject(item);

            }
            catch (Exception exception) {

                failures.Add(exception);

            }

        }
        objects.Clear();
        visuals.Clear();
        fairies.Clear();
        if (failures.Count > 0) {

            throw new AggregateException("プレイヤーのエフェクトの解放に失敗しました。", failures);

        }

    }
    /// <summary>
    /// 所有するComponentの有効状態を、生成済みの全表示へ伝える。
    /// </summary>
    /// <param name="active">プレイヤーが実効有効か</param>
    internal void SetActive(bool active) {

        foreach (GameObject item in objects) {

            item.Active = active;

        }

    }
    /// <summary>
    /// Componentを揃えてから開始できる未所属Objectを作る。
    /// </summary>
    /// <param name="name">所有者の内部で一意となる名前</param>
    /// <returns>未開始の表示Object</returns>
    private GameObject NewObject(string name) {

        GameObject item = new GameObject.Builder()
            .WithName(name)
            .WithId($"{owner.Id}/presentation/{name}")
            .Build();
        return item;

    }
    /// <summary>
    /// 設定を終えたObjectを開始し、親のActiveと削除へ接続する。
    /// </summary>
    /// <param name="item">開始する表示Object</param>
    private void Attach(GameObject item) {

        Scene scene = owner.Scene ?? throw new InvalidOperationException("プレイヤーのエフェクトにはSceneが必要です。");
        objects.Add(item);
        scene.AddGameObject(item);
        item.SetHierarchyParent(owner);

    }

}
