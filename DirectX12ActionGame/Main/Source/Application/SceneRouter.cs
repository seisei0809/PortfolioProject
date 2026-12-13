using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Application;

/// <summary>
/// DefaultSceneを残したまま表示用Sceneだけを差し替え、準備完了まで進行を止める。
/// </summary>
internal sealed class SceneRouter : IDisposable {

    /// <summary>
    /// Sceneの所有とAssetの読込口を保持する。
    /// </summary>
    private readonly GameContext context;
    /// <summary>
    /// 次に読み込むSceneのPathを保持する。
    /// </summary>
    private string? pending;
    /// <summary>
    /// Workerで構築している未開始のManaged Sceneを保持する。
    /// </summary>
    private Task<Scene>? preparation;
    /// <summary>
    /// ロード画面を先に表示するための待機秒数を保持する。
    /// </summary>
    private float delay;

    /// <summary>
    /// 現在表示するSceneを取得する。
    /// </summary>
    internal Scene? Current { get; private set; }
    /// <summary>
    /// 現在表示するSceneのAsset Pathを取得する。
    /// </summary>
    internal string CurrentPath { get; private set; } = string.Empty;
    /// <summary>
    /// 差し替えと描画準備が進行中かを取得する。
    /// </summary>
    internal bool IsLoading { get; private set; }
    /// <summary>
    /// ロードに失敗した場合の例外を取得する。
    /// </summary>
    internal Exception? Failure { get; private set; }
    /// <summary>
    /// 新しいSceneのManaged初期化後に設定を渡すため通知する。
    /// </summary>
    internal event Action<Scene>? Loaded;
    /// <summary>
    /// 共通Sceneへ依存せず、SceneManagerの差し替え操作を保持する。
    /// </summary>
    /// <param name="context">アプリ全体で共有する実行環境</param>
    internal SceneRouter(GameContext context) {

        this.context = context;

    }
    /// <summary>
    /// ルーターが所有する停止要求を解除する。
    /// </summary>
    public void Dispose() {

        Current?.TimePause.Release(this);
        context.SimulationPause.Release(this);

    }
    /// <summary>
    /// 次Frame以降に差し替えるSceneを予約する。
    /// </summary>
    /// <param name="path">Pack内のScene Asset</param>
    internal void Begin(string path) {

        // 表示Sceneを替える区切りで、前の演出の画面効果と音量補正を解除する。
        context.ScreenEffects?.Stop();
        context.Audio.ResetFocus();
        pending = path;
        preparation = context.SceneManager.PrepareAsync(path);
        delay = 0.1f;
        IsLoading = true;
        Failure = null;
        context.SimulationPause.Set(this, true);

    }
    /// <summary>
    /// ロード画面の表示後にSceneを構築し、すべての表示Resourceが準備できるまで待つ。
    /// </summary>
    /// <param name="deltaSeconds">実時間の経過秒数</param>
    internal void Update(float deltaSeconds) {

        if (!IsLoading) {

            return;

        }
        try {

            delay -= deltaSeconds;
            if (delay > 0.0f) {

                return;

            }
            if (pending is { } path) {

                if (preparation is not { IsCompleted: true } ready) {

                    return;

                }
                Scene scene = ready.GetAwaiter().GetResult();

                if (Current is not null) {

                    context.SceneManager.Unload(Current);
                    Current = null;

                }
                CurrentPath = string.Empty;
                Current = context.SceneManager.Load(scene);
                Current.TimePause.Set(this, true);
                CurrentPath = path;
                pending = null;
                preparation = null;
                Loaded?.Invoke(Current);
                return;

            }
            if (Current is null || !context.Assets.AllRequestedAssetsLoaded || !Current.IsPrepared) {

                return;

            }
            Current.TimePause.Release(this);
            IsLoading = false;
            context.SimulationPause.Release(this);

        }
        catch (Exception exception) {

            Console.Error.WriteLine(exception);
            Current?.TimePause.Release(this);
            Failure = exception;
            IsLoading = false;
            pending = null;
            preparation = null;
            context.SimulationPause.Release(this);

        }

    }

}
