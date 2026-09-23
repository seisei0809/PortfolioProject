using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// RiggedModelRendererの描画状態と対応するNative Resourceを管理する。
/// </summary>
[SceneComponent("RiggedModelRenderer")]
public sealed class RiggedModelRenderer : ModelRenderer
{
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
    /// Uses Skinningを取得する。
    /// </summary>
    protected override bool UsesSkinning => true;
    /// <summary>
    /// Uses Morph Targetsを取得する。
    /// </summary>
    protected override bool UsesMorphTargets => morphTargets;
    /// <summary>
    /// Uses Swayを取得する。
    /// </summary>
    protected override bool UsesSway => sway;
    /// <summary>
    /// Initial Animationを取得する。
    /// </summary>
    protected override string? InitialAnimation =>
        string.IsNullOrWhiteSpace(animation) ? null : animation;

    /// <summary>
    /// Animationを再生する。
    /// </summary>
    /// <param name="clipName">再生するAnimation Clip名</param>
    /// <param name="restart">先頭から再開する場合はtrue</param>
    /// <param name="loop">Loop再生する場合はtrue</param>
    /// <param name="speed">Animation再生倍率</param>
    public void PlayAnimation(
        string clipName,
        bool restart = true,
        bool loop = true,
        float speed = 1.0f)
    {
        /// <summary>
        /// modelを保持する。
        /// </summary>
        NativeModel model = RequireNativeModel();
        model.SetAnimation(clipName, restart);
        model.SetAnimationPlayback(loop, speed);
    }
    /// <summary>
    /// Animation Finishedかどうかを確認する。
    /// </summary>
    /// <returns>条件を満たす場合はtrueを返す。</returns>
    public bool IsAnimationFinished() => RequireNativeModel().IsAnimationFinished();
    /// <summary>
    /// Morphを設定する。
    /// </summary>
    /// <param name="targetName">AnimationまたはMorphの対象名</param>
    /// <param name="weight">Morph Targetへ適用するWeight</param>
    public void SetMorph(string targetName, float weight) =>
        RequireNativeModel().SetMorph(targetName, weight);
    /// <summary>
    /// Morphsをクリアする。
    /// </summary>
    public void ClearMorphs() => RequireNativeModel().ClearMorphs();

}
