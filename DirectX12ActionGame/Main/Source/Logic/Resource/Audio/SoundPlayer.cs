using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Audio;

/// <summary>
/// 登録名から準備済み音を再生し、持続SEとBGMの寿命を分ける。
/// </summary>
public sealed class SoundPlayer : IDisposable {

    /// <summary>
    /// 登録名と再生Sourceの組を保持する。
    /// </summary>
    private readonly Dictionary<string, SoundCue> cues = [];
    /// <summary>
    /// 音量変更の通知元を保持する。
    /// </summary>
    private readonly AudioMixer mixer;
    /// <summary>
    /// 持続SEを一時停止しているかを保持する。
    /// </summary>
    private bool paused;
    /// <summary>
    /// 演出のスキップの状態を保持する。スキップ中は単発のSEを鳴らさない。
    /// </summary>
    private readonly CinematicSkip skip;
    /// <summary>
    /// 段階ごとのBGMを保持している戦闘Sceneを記録する。
    /// </summary>
    private Scene? musicScene;

    /// <summary>
    /// 現在のBGMの登録名を取得する。無音なら空文字。
    /// </summary>
    public string CurrentMusic { get; private set; } = string.Empty;

    /// <summary>
    /// 全素材を検証し、再利用するSourceの読込を開始する。
    /// </summary>
    /// <param name="context">共有実行環境</param>
    /// <param name="settings">音の登録名と設定</param>
    internal SoundPlayer(GameContext context, Dictionary<string, SoundCueSettings> settings) {

        mixer = context.Audio;
        skip = context.CinematicSkip;
        try {

            foreach ((string id, SoundCueSettings value) in settings) {

                value.Validate(context.Assets.Exists);
                cues.Add(id, new SoundCue(context, value));

            }
            mixer.Changed += RefreshGain;
            skip.Started += StopOneShots;

        }
        catch {

            Dispose();
            throw;

        }

    }
    /// <summary>
    /// Loaderの進捗として一度に一つのSourceだけを確定する。
    /// </summary>
    /// <returns>全Sourceを準備できたか</returns>
    internal bool TryPrepare() {

        foreach (SoundCue cue in cues.Values) {

            if (!cue.TryPrepare()) {

                return false;

            }

        }
        return true;

    }
    /// <summary>
    /// 短いSEを一度鳴らす。
    /// </summary>
    /// <param name="id">登録したSEの識別子</param>
    public void Play(string id) {

        if (cues[id].Settings.Spatial) {

            throw new InvalidOperationException($"{id}にはワールド座標が必要です。");

        }
        Play(id, Vector3.Zero);

    }
    /// <summary>
    /// 発生位置を固定して単発SEを鳴らす。UIの2D音にも使える。
    /// </summary>
    /// <param name="id">登録したSEの識別子</param>
    /// <param name="position">発音地点のWorld座標</param>
    public void Play(string id, Vector3 position) => PlayOneShot(id, position, null);
    /// <summary>
    /// 消音解除と同時に鳴る単発音を、通常の設定音量で再生する。
    /// </summary>
    /// <param name="id">効果音の識別子</param>
    /// <param name="position">発音地点のWorld座標</param>
    internal void PlayRecoveryAccent(string id, Vector3 position) => PlayOneShot(id, position, AudioMixer.RecoveryAccent);
    /// <summary>
    /// 再生を許可された単発音を、指定された消音時の扱いで鳴らす。
    /// </summary>
    /// <param name="id">効果音の識別子</param>
    /// <param name="position">発音地点のWorld座標</param>
    /// <param name="foreground">演出用の音量を適用する条件</param>
    private void PlayOneShot(string id, Vector3 position, object? foreground) {

        ValidatePosition(position);
        SoundCue cue = cues[id];
        // 早送りで飛ばしている間の単発の音は鳴らさない。飛ばし終えた後に途中から聞こえないようにする。
        if (skip.Skipping) {

            return;

        }
        if (cue.Settings.Loop) {

            throw new InvalidOperationException($"{id}には所有者付きのループ再生を使ってください。");

        }
        cue.Play(position, foreground: foreground);

    }
    /// <summary>
    /// 同じ所有元の持続SEを重複させず維持または停止する。
    /// </summary>
    /// <param name="id">登録した持続SEの識別子</param>
    /// <param name="owner">停止まで寿命を持つ対象</param>
    /// <param name="active">再生を維持するか</param>
    public void SetLoop(string id, object owner, bool active) {

        if (active && cues[id].Settings.Spatial) {

            throw new InvalidOperationException($"{id}にはワールド座標が必要です。");

        }
        SetLoop(id, owner, active, Vector3.Zero);

    }
    /// <summary>
    /// 持続SEの開始・停止と現在の発音地点を渡す。同じ所有元は再始動しない。
    /// </summary>
    /// <param name="id">持続SEの識別子</param>
    /// <param name="owner">停止まで寿命を持つ対象</param>
    /// <param name="active">再生を維持するか</param>
    /// <param name="position">持続音の現在のWorld座標</param>
    public void SetLoop(string id, object owner, bool active, Vector3 position) {

        ValidatePosition(position);
        ArgumentValidation.NotNull(owner);
        SoundCue cue = cues[id];
        if (!cue.Settings.Loop || cue.Settings.Music) {

            throw new InvalidOperationException($"継続再生するエフェクトではありません: {id}");

        }
        SetOwned(id, owner, active, position);

    }
    /// <summary>
    /// 繰返しの有無にかかわらず、所有者付きSEを開始・停止する。
    /// </summary>
    /// <param name="id">SEの登録名</param>
    /// <param name="owner">音の寿命を持つ対象</param>
    /// <param name="active">再生を維持するか</param>
    /// <param name="position">現在の発音地点</param>
    /// <param name="gain">音源の設定に掛ける今回の音量（0〜1）</param>
    public void SetOwned(string id, object owner, bool active, Vector3 position, float gain = 1.0f) {

        ValidatePosition(position);
        ArgumentValidation.NotNull(owner);
        SoundCue cue = cues[id];
        if (cue.Settings.Music) {

            throw new InvalidOperationException($"所有者付きのSEにBGMは指定できません: {id}");

        }
        if (!float.IsFinite(gain) || gain < 0.0f || gain > 1.0f) {

            throw new ArgumentOutOfRangeException(nameof(gain), "再生ごとの音量は0から1で指定してください。");

        }
        cue.SetOwned(owner, active, paused, position, gain);

    }
    /// <summary>
    /// 音源の実際の再生位置を取得する。
    /// </summary>
    /// <param name="id">音の識別子</param>
    /// <param name="owner">音の所有元</param>
    /// <returns>素材内の秒数。該当する再生がなければnull</returns>
    internal float? PlaybackSeconds(string id, object owner) => cues[id].PlaybackSeconds(owner);
    /// <summary>
    /// 専用の単発音を鳴らす瞬間に、ほかの効果音とBGMの音量を抑える。
    /// </summary>
    /// <param name="owner">消音を所有する演出</param>
    /// <param name="id">消音中に鳴らす識別子</param>
    /// <param name="position">発音地点</param>
    /// <param name="holdSeconds">ほかの音を抑える秒数</param>
    /// <param name="fadeSeconds">元の音量に戻す秒数</param>
    /// <param name="backgroundGain">ほかの音に掛ける倍率</param>
    internal void PlayWithFocus(object owner, string id, Vector3 position, float holdSeconds, float fadeSeconds, float backgroundGain) {

        if (skip.Skipping) {

            return;

        }
        ValidatePosition(position);
        SoundCue cue = cues[id];
        if (cue.Settings.Loop || cue.Settings.Music) {

            throw new InvalidOperationException($"消音中に鳴らす音には単発の効果音を指定してください: {id}");

        }
        mixer.BeginFocus(owner, holdSeconds, fadeSeconds, backgroundGain);
        cue.Play(position, foreground: owner);

    }
    /// <summary>
    /// 中断された演出の消音を解除する。
    /// </summary>
    /// <param name="owner">消音を所有する演出</param>
    internal void EndFocus(object owner) => mixer.EndFocus(owner);
    /// <summary>
    /// 演出を飛ばし始めた時に、鳴っている単発のSEを止める。所有者付きのSEとBGMは状態の一部なので続ける。
    /// </summary>
    private void StopOneShots() {

        foreach (SoundCue cue in cues.Values) {

            if (!cue.Settings.Music) {

                cue.StopUnowned();

            }

        }

    }
    /// <summary>
    /// 指定所有元の全持続SEを停止する。BGMは継続する。
    /// </summary>
    /// <param name="owner">終了した行動やCharacter</param>
    public void StopOwner(object owner) {

        foreach (SoundCue cue in cues.Values) {

            if (!cue.Settings.Music) {

                cue.SetOwned(owner, false, paused);

            }

        }

    }
    /// <summary>
    /// BGMを切り替える。同じ曲なら再生位置を保ち、空文字なら無音にする。
    /// </summary>
    /// <param name="id">BGMの識別子。空なら停止</param>
    public void SetMusic(string id) {

        musicScene = null;
        if (CurrentMusic == id) {

            return;

        }
        SoundCue? next = id.Length == 0 ? null : cues[id];
        if (next is not null && !next.Settings.Music) {

            throw new InvalidOperationException($"BGM用の音ではありません: {id}");

        }
        if (CurrentMusic.Length > 0) {

            cues[CurrentMusic].Sources[0].Stop();

        }
        next?.Play();
        CurrentMusic = id;

    }
    /// <summary>
    /// 同じSceneへ戻る時は現在の曲を維持し、台本で指示された時に曲を変更する。
    /// </summary>
    /// <param name="scene">BGMを使用するScene</param>
    /// <param name="id">ループ再生する曲</param>
    /// <param name="replace">同じSceneでも曲を変更するか</param>
    internal void SetSceneMusic(Scene scene, string id, bool replace = false) {

        if (replace || !ReferenceEquals(scene, musicScene)) {

            SetMusic(id);
            musicScene = scene;

        }

    }
    /// <summary>
    /// 戦闘停止時の持続SEだけを止め、BGMをそのまま進める。
    /// </summary>
    /// <param name="value">一時停止するか</param>
    public void PauseLoops(bool value) {

        if (paused == value) {

            return;

        }
        paused = value;
        foreach (SoundCue cue in cues.Values) {

            cue.PauseLoops(value);

        }

    }
    /// <summary>
    /// 通知と全Native Sourceを解放する。
    /// </summary>
    public void Dispose() {

        mixer.Changed -= RefreshGain;
        skip.Started -= StopOneShots;
        foreach (SoundCue cue in cues.Values) {

            cue.Dispose();

        }
        cues.Clear();

    }
    /// <summary>
    /// Nativeへ渡す発音地点の有限値を検証する。
    /// </summary>
    /// <param name="position">発音地点</param>
    private static void ValidatePosition(Vector3 position) {

        if (!float.IsFinite(position.X) || !float.IsFinite(position.Y) || !float.IsFinite(position.Z)) {

            throw new ArgumentOutOfRangeException(nameof(position), "指定された値が許容範囲外です。");

        }

    }
    /// <summary>
    /// 音量変更を再生中と待機中の全Sourceへ反映する。
    /// </summary>
    private void RefreshGain() {

        foreach (SoundCue cue in cues.Values) {

            cue.RefreshGain();

        }

    }

}
