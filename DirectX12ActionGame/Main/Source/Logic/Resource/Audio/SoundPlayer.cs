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
        try {

            foreach ((string id, SoundCueSettings value) in settings) {

                value.Validate(context.Assets.Exists);
                cues.Add(id, new SoundCue(context, value));

            }
            mixer.Changed += RefreshGain;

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
    public void Play(string id, Vector3 position) {

        ValidatePosition(position);
        SoundCue cue = cues[id];
        if (cue.Settings.Loop) {

            throw new InvalidOperationException($"{id}には所有者付きのループ再生を使ってください。");

        }
        cue.Play(position);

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
    public void SetOwned(string id, object owner, bool active, Vector3 position) {

        ValidatePosition(position);
        ArgumentValidation.NotNull(owner);
        SoundCue cue = cues[id];
        if (cue.Settings.Music) {

            throw new InvalidOperationException($"所有者付きのSEにBGMは指定できません: {id}");

        }
        cue.SetOwned(owner, active, paused, position);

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
