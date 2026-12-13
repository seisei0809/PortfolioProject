using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// PlayerのAnimation再生をRiggedModelRendererから切り離し、未導入Clipの代用とHit Stop中の停止を扱う。
/// </summary>
internal sealed class PlayerAnimator {

    /// <summary>
    /// Animationを再生するRendererを保持する。
    /// </summary>
    private readonly RiggedModelRenderer _renderer;
    /// <summary>
    /// 空のClip名を指定された時に代用する待機Clip名を保持する。
    /// </summary>
    private readonly string _fallbackClip;
    /// <summary>
    /// Clipを切り替える時に前のClipから補間する秒数を保持する。
    /// </summary>
    private readonly float _crossfadeSeconds;
    /// <summary>
    /// 繰り返さないClipが最後まで再生し終えた後に切り替える時の補間秒数を保持する。終わりの姿勢が次のClipの始めと一致する素材で、止まった姿勢から長く補間しないために使う。
    /// </summary>
    private readonly float _finishedCrossfadeSeconds;
    /// <summary>
    /// 補間秒数をNativeへ渡したかを保持する。
    /// </summary>
    private bool _crossfadeApplied;
    /// <summary>
    /// 直前の切り替えで、その切り替えだけの補間秒数をNativeへ渡したかを保持する。次の切り替えで通常の秒数へ戻す。
    /// </summary>
    private bool _crossfadeOverridden;
    /// <summary>
    /// 現在再生しているClip名を保持する。
    /// </summary>
    private string _currentClip = string.Empty;
    /// <summary>
    /// 現在のLoop設定を保持する。
    /// </summary>
    private bool _loop;
    /// <summary>
    /// Hit Stop前の再生倍率を保持する。
    /// </summary>
    private float _speed = 1.0f;
    /// <summary>
    /// Hit Stopで停止中かを保持する。
    /// </summary>
    private bool _paused;
    /// <summary>
    /// このCharacterの時間倍率を保持する。再生倍率に掛ける。
    /// </summary>
    private float _timeScale = 1.0f;

    /// <summary>
    /// 非LoopのAnimationが終了したかを取得する。
    /// </summary>
    public bool IsFinished => IsReady && !_loop && _renderer.IsAnimationFinished();

    /// <summary>
    /// Model読み込みが終わり、Animationを操作できるかを取得する。
    /// </summary>
    internal bool IsReady => _renderer.IsReady;
    /// <summary>
    /// 再生中のClip名を取得する。空Clipを代用した場合は代用先の名前。
    /// </summary>
    internal string CurrentClip => _currentClip;
    /// <summary>
    /// このCharacterの時間倍率を取得または設定する。再生倍率へ掛け、変わったら再生中のClipへ反映する。
    /// </summary>
    internal float TimeScale {

        get => _timeScale;
        set {

            if (value == _timeScale) {

                return;

            }

            _timeScale = value;
            if (IsReady && !_paused && _currentClip.Length > 0) {

                _renderer.SetAnimationPlayback(loop: _loop, speed: _speed * _timeScale);

            }

        }

    }
    /// <summary>
    /// PlayerAnimatorをRendererと代用Clipで初期化する。
    /// </summary>
    /// <param name="renderer">PoseまたはAnimationを操作するModel Renderer</param>
    /// <param name="fallbackClip">行動Clipがないときに再生する登録済みClip</param>
    /// <param name="crossfadeSeconds">Animation切替時の補間秒数</param>
    /// <param name="finishedCrossfadeSeconds">再生し終えたClipから切り替える時の補間秒数。nullならcrossfadeSecondsと同じ</param>
    internal PlayerAnimator(RiggedModelRenderer renderer, string fallbackClip, float crossfadeSeconds, float? finishedCrossfadeSeconds = null) {

        _crossfadeSeconds = crossfadeSeconds;
        _finishedCrossfadeSeconds = finishedCrossfadeSeconds ?? crossfadeSeconds;
        _renderer = renderer ?? throw new ArgumentNullException(nameof(renderer), "参照にはnullを指定できません。");
        _fallbackClip = string.IsNullOrWhiteSpace(fallbackClip) ? throw new ArgumentException("代替アニメーション名は空にできません。",
            nameof(fallbackClip)) : fallbackClip;

    }

    /// <summary>
    /// ClipとLoop・速度・再開条件をAnimation表示へ渡す。
    /// </summary>
    /// <param name="request">呼び出し時に固定した実行情報</param>
    public void Play(AnimationPlayback request) {

        string clip = request.Clip;
        bool loop = request.Loop;
        bool restart = request.Restart;
        float speed = request.Speed;
        if (!IsReady) {

            return;

        }

        // Modelの準備ができた最初の再生で、Clip切り替えの補間秒数をNativeへ渡す。
        if (!_crossfadeApplied) {

            _renderer.SetAnimationCrossfade(_crossfadeSeconds);
            _crossfadeApplied = true;

        }

        string resolved = string.IsNullOrWhiteSpace(clip) ? _fallbackClip : clip;
        // 演出がModelへ直接別のClipを再生した後もずれないよう、Modelが実際に再生しているClipとも照合する。
        bool sameClip = resolved == _currentClip && resolved == _renderer.CurrentAnimation;
        _currentClip = resolved;
        _loop = loop;
        _speed = speed;
        _paused = false;
        if (sameClip && !restart) {

            _renderer.SetAnimationPlayback(loop: loop, speed: speed * _timeScale);
            return;

        }

        // この切り替えだけの補間秒数の指定があればそれを使い、次の切り替えでは通常の秒数へ戻す。
        if (request.Crossfade is float crossfade) {

            _renderer.SetAnimationCrossfade(crossfade);
            _crossfadeOverridden = true;

        }
        // 繰り返さないClipが再生し終えて止まっている時は、止まった姿勢から長く補間せず短く切り替える。
        else if (_finishedCrossfadeSeconds != _crossfadeSeconds || _crossfadeOverridden) {

            _renderer.SetAnimationCrossfade(_renderer.IsAnimationFinished() ? _finishedCrossfadeSeconds : _crossfadeSeconds);
            _crossfadeOverridden = false;

        }

        _renderer.PlayAnimation(new AnimationPlayback() { Clip = resolved, Restart = true, Loop = loop, Speed = speed * _timeScale });

    }
    /// <summary>
    /// 現在のClipの再生倍率だけを変える。
    /// </summary>
    /// <param name="speed">Clipの基準速度に掛ける再生倍率</param>
    public void SetSpeed(float speed) {

        _speed = speed;
        if (IsReady && !_paused) {

            _renderer.SetAnimationPlayback(loop: _loop, speed: speed * _timeScale);

        }

    }
    /// <summary>
    /// Clipの指定位置から再生する。同じClipであれば再生速度を切り替えてから位置を合わせる。
    /// </summary>
    /// <param name="request">Clipの再生条件</param>
    /// <param name="seconds">Clip先頭からの実秒数</param>
    internal void PlayFrom(AnimationPlayback request, float seconds) {

        if (IsReady) {

            Play(request);
            _renderer.SetAnimationTime(seconds);

        }

    }
    /// <summary>
    /// 既存Clipの一姿勢を指定秒から取り出して保持する。
    /// </summary>
    /// <param name="clip">使用する既存Clip</param>
    /// <param name="seconds">Clip先頭からの実秒数</param>
    internal void HoldPose(string clip, float seconds) {

        Play(new AnimationPlayback { Clip = clip, Loop = false, Restart = true });
        _renderer.SetAnimationTime(seconds);
        SetPaused(true);

    }
    /// <summary>
    /// Hit Stopの開始・終了に合わせてAnimationを止める、または再開する。
    /// </summary>
    /// <param name="paused">Animationの時間更新を止めるか</param>
    internal void SetPaused(bool paused) {

        _paused = paused;
        if (IsReady) {

            _renderer.SetAnimationPlayback(loop: _loop, speed: paused ? 0.0f : _speed * _timeScale);

        }

    }
    /// <summary>
    /// 再戦時に、次のPlayで必ず先頭から再生されるよう記録を消す。
    /// </summary>
    internal void Reset() {

        _currentClip = string.Empty;
        _paused = false;

    }

}
