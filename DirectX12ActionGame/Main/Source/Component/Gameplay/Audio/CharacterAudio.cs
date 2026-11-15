using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 実際のClip時計に音を合わせ、行動中だけの音を停止・無効化・破棄へ接続する。
/// </summary>
[SceneComponent("CharacterAudio")]
public sealed class CharacterAudio : Component {

    /// <summary>
    /// 音の設定と発音地点を持つキャラクターを保持する。
    /// </summary>
    private Character? actor;
    /// <summary>
    /// 実際に描画するClipの読み取り先を保持する。
    /// </summary>
    private RiggedModelRenderer? model;
    /// <summary>
    /// 読み込んだ音の接続を保持する。
    /// </summary>
    private AnimationSoundSettings settings = new();
    /// <summary>
    /// Clip内の印の共通時計を保持する。
    /// </summary>
    private readonly AnimationCueCursor cursor = new();
    /// <summary>
    /// Timelineの寿命で止める音を保持する。
    /// </summary>
    private readonly List<TimedSoundPlayback> timed = [];
    /// <summary>
    /// 前回の位置を保持する。
    /// </summary>
    private Vector3 previous;
    /// <summary>
    /// 所有者が無効な間の音を停止済みかを保持する。
    /// </summary>
    private bool ownerStopped;
    /// <summary>
    /// 再有効化で過去の印を再発火しないよう、最初の時計を読み捨てるかを保持する。
    /// </summary>
    private bool skipAnimationSample;

    /// <summary>
    /// 同じObjectのキャラクターと音の設定へ接続する。
    /// </summary>
    public override void Start() {

        actor = GameObject.GetComponent<Character>() ?? throw new InvalidDataException("CharacterAudioにはCharacterが必要です。");
        model = GameObject.GetComponent<RiggedModelRenderer>();
        settings = actor.Settings.AnimationSounds ?? new();
        previous = actor.Position;

    }
    /// <summary>
    /// 行動秒数で区切る音を開始する。次の行動や中断でClearを呼ぶ。
    /// </summary>
    /// <param name="cue">音の登録名</param>
    /// <param name="seconds">再生を維持する行動秒数</param>
    /// <param name="position">固定位置。nullならキャラクターへ追従</param>
    internal void PlayFor(string cue, float seconds, Vector3? position) {

        TimedSoundPlayback playback = new(cue, seconds, position);
        timed.Add(playback);
        Context.Sounds?.SetOwned(cue, playback, true, position ?? GameObject.Transform.GetPosition());

    }
    /// <summary>
    /// Native更新後の時計を使い、再生倍率やSeekに追従して音を発生させる。
    /// </summary>
    /// <param name="deltaSeconds">Sceneの経過秒数</param>
    public override void LateUpdate(float deltaSeconds) {

        if (actor is not { IsRuntimeReady: true }) {

            return;

        }
        if (!actor.Enabled || !actor.GameObject.ActiveInHierarchy) {

            if (!ownerStopped) {

                Clear();
                skipAnimationSample = true;
                ownerStopped = true;

            }
            return;

        }
        ownerStopped = false;
        if (Context.SimulationPaused || deltaSeconds <= 0) {

            return;

        }
        for (int index = timed.Count - 1; index >= 0; --index) {

            TimedSoundPlayback playback = timed[index];
            playback.Remaining -= deltaSeconds * actor.TimeScale;
            if (playback.Remaining <= 0) {

                Context.Sounds?.StopOwner(playback);
                timed.RemoveAt(index);

            }
            else {

                Context.Sounds?.SetOwned(playback.Cue, playback, true, playback.Position ?? actor.Position);

            }

        }
        bool moving = GameMath.Flat(actor.Position - previous).LengthSquared() > 0.000001f;
        previous = actor.Position;
        if (model is not { IsReady: true }) {

            cursor.Reset();
            return;

        }
        AnimationClock clock = model.GetAnimationClock();
        if (skipAnimationSample) {

            cursor.Advance(model.AnimationRevision, clock.TimeSeconds, clock);
            skipAnimationSample = false;

        }
        AnimationCueInterval interval = cursor.Advance(model.AnimationRevision, model.AnimationStartTime, clock);
        foreach (AnimationSoundTrack track in settings.Tracks) {

            bool matches = model.CurrentAnimation == track.Clip;
            if (track.Sustain) {

                bool active = matches && clock.TimeSeconds >= track.Start && (track.End == 0 || clock.TimeSeconds < track.End);
                Context.Sounds?.SetOwned(track.Cue, track, active, actor.Position);

            }
            if (!matches) {

                continue;

            }
            if (track.End > clock.DurationSeconds || track.Times.Length > 0 && track.Times[^1] >= clock.DurationSeconds) {

                throw new InvalidDataException($"音の時刻がアニメーションの尺を超えています: {track.Clip}");

            }
            foreach (float time in track.Times) {

                if ((!track.RequireMovement || moving) && interval.Crossed(time)) {

                    Context.Sounds?.Play(track.Cue, actor.Position);

                }

            }

        }

    }
    /// <summary>
    /// この部品が所有する音だけを停止する。
    /// </summary>
    internal void Clear() {

        // 攻撃の終了処理は、この部品のOnDestroyより後にも呼ばれる。
        if (!IsRuntimeStarted) {

            return;

        }
        foreach (TimedSoundPlayback playback in timed) {

            Context.Sounds?.StopOwner(playback);

        }
        timed.Clear();
        foreach (AnimationSoundTrack track in settings.Tracks) {

            Context.Sounds?.StopOwner(track);

        }
        cursor.Reset();

    }
    /// <summary>
    /// 再戦や無効化で音を残さない。
    /// </summary>
    /// <param name="active">実効Active状態</param>
    protected override void OnActiveStateChanged(bool active) {

        if (!active) {

            Clear();
            skipAnimationSample = true;

        }

    }
    /// <summary>
    /// 破棄時に所有分を解放する。
    /// </summary>
    public override void OnDestroy() => Clear();

}

