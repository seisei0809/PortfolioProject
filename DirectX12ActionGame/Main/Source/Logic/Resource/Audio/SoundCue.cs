using System.Diagnostics;
using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Audio;

/// <summary>
/// 一つの音素材の再生Sourceを事前確保し、同時発音と持続音の所有元を保持する。
/// </summary>
internal sealed class SoundCue : IDisposable {

    /// <summary>
    /// Sourceと音量の生成先を保持する。
    /// </summary>
    private readonly GameContext context;
    /// <summary>
    /// 次に使うSource番号を保持する。
    /// </summary>
    private int next;
    /// <summary>
    /// 最後に受理した単発音の実時間を保持する。未再生ならnull。
    /// </summary>
    private long? lastStarted;
    /// <summary>
    /// 再利用中のSourceごとの発音地点を保持し、音量更新でも維持する。
    /// </summary>
    private readonly Vector3[] positions;

    /// <summary>
    /// 素材と再生設定を取得する。
    /// </summary>
    internal SoundCueSettings Settings { get; }
    /// <summary>
    /// 再利用するNative Sourceを取得する。
    /// </summary>
    internal List<NativeAudioSource> Sources { get; } = [];
    /// <summary>
    /// 持続音を開始した所有元をSourceと同じIndexで取得する。
    /// </summary>
    internal object?[] Owners { get; }

    /// <summary>
    /// 素材と再生先を保持して非同期読込を要求する。
    /// </summary>
    /// <param name="context">共有実行環境</param>
    /// <param name="settings">検証済みの素材と再生設定</param>
    internal SoundCue(GameContext context, SoundCueSettings settings) {

        this.context = context;
        Settings = settings;
        Owners = new object?[settings.Voices];
        positions = new Vector3[settings.Voices];
        context.Assets.LoadAudioAsync(settings.Path, settings.Spatial);

    }
    /// <summary>
    /// Decode完了後に再生Sourceを一つずつ準備する。
    /// </summary>
    /// <returns>全Sourceの準備ができたか</returns>
    internal bool TryPrepare() {

        if (Sources.Count == Settings.Voices) {

            return true;

        }
        context.Assets.ThrowIfAudioLoadFailed(Settings.Path, Settings.Spatial);
        if (context.Assets.IsAudioLoaded(Settings.Path, Settings.Spatial)) {

            Sources.Add(context.Core.CreateAudioSource(Settings.Path, Settings.Data(context.Audio)));

        }
        return Sources.Count == Settings.Voices;

    }
    /// <summary>
    /// 最も古いSourceを先頭から再生し、短い音を重ねる。
    /// </summary>
    /// <param name="position">今回の発音地点</param>
    internal void Play(Vector3 position = default) {

        if (Sources.Count == 0) {

            return;

        }
        long now = Stopwatch.GetTimestamp();
        if (lastStarted is long previous && Stopwatch.GetElapsedTime(previous, now).TotalSeconds < Settings.MinimumInterval) {

            return;

        }
        lastStarted = now;
        int index = next % Sources.Count;
        NativeAudioSource source = Sources[index];
        next = (next + 1) % Settings.Voices;
        source.Stop();
        positions[index] = position;
        source.SetData(Settings.Data(context.Audio, position));
        source.Play();

    }
    /// <summary>
    /// 所有元ごとの持続音を一度だけ開始し、解除時にその音だけ停止する。
    /// </summary>
    /// <param name="owner">持続音の寿命を持つ対象</param>
    /// <param name="active">再生を維持するか</param>
    /// <param name="paused">一時停止中か</param>
    /// <param name="position">持続音の現在の発音地点</param>
    internal void SetOwned(object owner, bool active, bool paused, Vector3 position = default) {

        int index = -1;
        for (int candidate = 0; candidate < Owners.Length; ++candidate) {

            if (ReferenceEquals(Owners[candidate], owner)) {

                index = candidate;
                break;

            }

        }
        if (!active) {

            if (index >= 0) {

                Sources[index].Stop();
                Owners[index] = null;

            }
            return;

        }
        if (index >= 0) {

            positions[index] = position;
            Sources[index].SetData(Settings.Data(context.Audio, position));
            return;

        }
        if (Sources.Count != Settings.Voices) {

            return;

        }
        index = Array.FindIndex(Owners, value => value is null);
        if (index < 0) {

            throw new InvalidOperationException($"所有者付きSEの同時再生数が上限に達しました: {Settings.Path}");

        }
        Owners[index] = owner;
        positions[index] = position;
        Sources[index].SetData(Settings.Data(context.Audio, position));
        Sources[index].Stop();
        if (!paused) {

            Sources[index].Play();

        }

    }
    /// <summary>
    /// 所有元がある持続音だけを一時停止または再開する。
    /// </summary>
    /// <param name="paused">一時停止するか</param>
    internal void PauseLoops(bool paused) {

        for (int index = 0; index < Sources.Count; ++index) {

            if (Owners[index] is not null) {

                if (paused) {

                    Sources[index].Pause();

                }
                else {

                    Sources[index].Play();

                }

            }

        }

    }
    /// <summary>
    /// 準備済みSourceへ現在の共通音量を反映する。
    /// </summary>
    internal void RefreshGain() {

        for (int index = 0; index < Sources.Count; ++index) {

            Sources[index].SetData(Settings.Data(context.Audio, positions[index]));

        }

    }
    /// <summary>
    /// 全Sourceと持続音の所有権を解放する。
    /// </summary>
    public void Dispose() {

        foreach (NativeAudioSource source in Sources) {

            source.Dispose();

        }
        Sources.Clear();
        Array.Clear(Owners);

    }

}
