using System.Numerics;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// RiggedModelRendererの描画状態と対応するNative Resourceを管理する。
/// </summary>
[SceneComponent("RiggedModelRenderer")]
public sealed class RiggedModelRenderer : ModelRenderer {

    /// <summary>
    /// 初期Animation名を保持する。
    /// </summary>
    [SerializeField]
    private string animation = string.Empty;
    /// <summary>
    /// Morph Targetを使用するかを保持する。
    /// </summary>
    [SerializeField]
    private bool morphTargets = false;
    /// <summary>
    /// Swayを使用するかを保持する。
    /// </summary>
    [SerializeField]
    private bool sway = false;

    /// <summary>
    /// 最後に指定したClipの繰り返しを保持する。時間の速さを変えた時に同じ値で渡し直す。
    /// </summary>
    private bool _playbackLoop = true;
    /// <summary>
    /// 最後に指定したClipの基準の再生倍率を保持する。時間の速さはこの値へ掛ける。
    /// </summary>
    private float _playbackSpeed = 1.0f;
    /// <summary>
    /// Clipの再生倍率へ掛ける時間の速さを保持する。
    /// </summary>
    private float _animationTimeScale = 1.0f;

    /// <summary>
    /// Uses Skinningを取得する。
    /// </summary>
    protected override bool UsesSkinning => true;
    /// <summary>
    /// Morph Target付きで読み込むかを取得する。
    /// </summary>
    protected override bool UsesMorphTargets => morphTargets;
    /// <summary>
    /// Uses Swayを取得する。
    /// </summary>
    protected override bool UsesSway => sway;
    /// <summary>
    /// Initial Animationを取得する。
    /// </summary>
    protected override string? InitialAnimation => string.IsNullOrWhiteSpace(animation) ? null : animation;

    /// <summary>
    /// 最後に開始したClip名を取得する。
    /// </summary>
    internal string CurrentAnimation { get; private set; } = string.Empty;
    /// <summary>
    /// Clipの開始・再開・明示Seekを識別する番号を取得する。
    /// </summary>
    internal int AnimationRevision { get; private set; }
    /// <summary>
    /// 最後の開始またはSeekで指定した秒を取得する。
    /// </summary>
    internal double AnimationStartTime { get; private set; }
    /// <summary>
    /// Clipの再生倍率へ掛ける時間の速さ（演出のスローなど）を取得または設定する。Nativeのアニメーションは実時間で進むので、
    /// 演出の時間の伸び縮みに体の動きを合わせる時に使う。変えるとすぐ今のClipの速さへ反映する。
    /// </summary>
    internal float AnimationTimeScale {

        get => _animationTimeScale;
        set {

            ArgumentOutOfRangeException.ThrowIfNegative(value);
            if (!float.IsFinite(value) || value == _animationTimeScale) {

                return;

            }

            _animationTimeScale = value;
            if (CurrentAnimation.Length > 0) {

                RequireNativeModel().SetAnimationPlayback(_playbackLoop, _playbackSpeed * _animationTimeScale);

            }

        }

    }

    /// <summary>
    /// 同じModel Assetの固定Pose描画用Instanceを作る。呼び出し側が破棄する。
    /// </summary>
    /// <param name="name">Scene ObjectまたはMaterial Parameterの識別名</param>
    /// <returns>物理・Swayなしの非表示Snapshot</returns>
    public ModelPoseSnapshot CreatePoseSnapshot(string name) => CreateModelPoseSnapshot(name);
    /// <summary>
    /// ClipとLoop・速度・再開条件をNative Animationへ渡す。
    /// </summary>
    /// <param name="request">呼び出し時に固定した実行情報</param>
    public void PlayAnimation(AnimationPlayback request) {

        string clipName = request.Clip;
        bool restart = request.Restart;
        bool loop = request.Loop;
        float speed = request.Speed;
        NativeModel model = RequireNativeModel();
        model.SetAnimation(clipName, restart);
        if (restart || CurrentAnimation != clipName) {

            AnimationRevision++;
            AnimationStartTime = restart ? 0 : model.GetAnimationClock().TimeSeconds;

        }
        CurrentAnimation = clipName;
        _playbackLoop = loop;
        _playbackSpeed = speed;
        model.SetAnimationPlayback(loop, speed * _animationTimeScale);

    }
    /// <summary>
    /// 再生中ClipのLoopと速度だけを変更する。
    /// </summary>
    /// <param name="loop">Clipを繰り返し再生するか</param>
    /// <param name="speed">Clipの基準速度に掛ける再生倍率</param>
    public void SetAnimationPlayback(bool loop = true, float speed = 1.0f) {

        _playbackLoop = loop;
        _playbackSpeed = speed;
        RequireNativeModel().SetAnimationPlayback(loop, speed * _animationTimeScale);

    }
    /// <summary>
    /// 現在Clipの指定秒へ移り、補間と揺れ物を再同期する。再生速度は変えない。
    /// </summary>
    /// <param name="seconds">0以上の有限秒。終端を超える値は終端へ収める</param>
    public void SetAnimationTime(float seconds) {

        RequireNativeModel().SetAnimationTime(seconds);
        AnimationRevision++;
        AnimationStartTime = seconds;

    }
    /// <summary>
    /// Animation Finishedかどうかを確認する。
    /// </summary>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    public bool IsAnimationFinished() => RequireNativeModel().IsAnimationFinished();
    /// <summary>
    /// 実際に描画へ使うNative Clipの現在秒と尺を取得する。
    /// </summary>
    /// <returns>繰返し後のClip内秒と全長</returns>
    public AnimationClock GetAnimationClock() => RequireNativeModel().GetAnimationClock();
    /// <summary>
    /// 現在のAnimation時刻でのSkeleton NodeのModel空間位置を取得する。Transformは含まない。
    /// </summary>
    /// <param name="nodeName">Model内のNodeを参照する名前</param>
    /// <param name="position">World空間の発生位置</param>
    /// <returns>Modelが生成済みでNodeが見つかった場合はtrueを返す。</returns>
    public bool TryGetNodePosition(string nodeName,
        out Vector3 position) => RequireNativeModel().TryGetNodePosition(nodeName, out position);
    /// <summary>
    /// Skeleton NodeのLocal回転へ、Animationの上から重ねる回転を設定する。外すまで残る。
    /// </summary>
    /// <param name="nodeName">Model内のNodeを参照する名前</param>
    /// <param name="rotation">発射時に固定するWorld回転</param>
    /// <returns>Modelが生成済みでNodeが見つかった場合はtrueを返す。</returns>
    public bool SetNodeRotationOffset(string nodeName,
        Quaternion rotation) => RequireNativeModel().SetNodeRotationOffset(nodeName, rotation);
    /// <summary>
    /// Animationの上から重ねた回転をすべて外す。
    /// </summary>
    public void ClearNodeRotationOffsets() => RequireNativeModel().ClearNodeRotationOffsets();
    /// <summary>
    /// 次のAnimation切り替えから使うCrossfadeの秒数を設定する。0ならカットで切り替える。
    /// </summary>
    /// <param name="seconds">継続する時間の秒数</param>
    public void SetAnimationCrossfade(float seconds) => RequireNativeModel().SetAnimationCrossfade(seconds);
    /// <summary>
    /// 名前で指定したMorph Targetの重みを設定する。
    /// </summary>
    /// <param name="targetName">Morph Targetを参照する名前</param>
    /// <param name="weight">Morph Targetに適用するWeight</param>
    public void SetMorph(string targetName, float weight) => RequireNativeModel().SetMorph(targetName, weight);
    /// <summary>
    /// Morphsをクリアする。
    /// </summary>
    public void ClearMorphs() => RequireNativeModel().ClearMorphs();
    /// <summary>
    /// Targetごとの独立Weightで表情を合成する。
    /// </summary>
    /// <param name="weights">Morph名と適用Weightの対応表</param>
    public void SetMorphWeights(IReadOnlyDictionary<string, float> weights) => RequireNativeModel().SetMorphWeights(weights);
    /// <summary>
    /// Import済みModelの実際のMorph名を取得する。
    /// </summary>
    /// <returns>利用可能なMorph名</returns>
    public string[] GetMorphNames() => RequireNativeModel().GetMorphNames();

}
