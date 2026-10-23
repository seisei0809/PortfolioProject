using System.Numerics;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 素材側で揃えた共通接地面とRootの横ずれを、表示用のOffsetで論理位置へ合わせる。
/// 再生中の足の関節位置を接地面として学習せず、跳躍やCrossfadeの姿勢で基準を変えない。
/// 論理位置（Collider、移動、接地）は動かさず、Modelの見た目だけをずらす。
/// </summary>
internal sealed class PlayerModelGrounding {

    /// <summary>
    /// Rootの位置を読むModel Rendererを保持する。
    /// </summary>
    private readonly RiggedModelRenderer _renderer;
    /// <summary>
    /// 素材の共通接地面とRootの設定を保持する。
    /// </summary>
    private readonly PlayerGroundingSettings _settings;
    /// <summary>
    /// 最初に読んだRoot NodeのModel空間位置を保持する。水平方向のずれをこの位置からの差で求める。
    /// </summary>
    private Vector3? _rootBase;
    /// <summary>
    /// 現在の表示用Offsetを保持する。
    /// </summary>
    private Vector3 _offset;
    /// <summary>
    /// 表示用Offsetを一度でも決めたかを保持する。
    /// </summary>
    private bool _hasOffset;

    /// <summary>
    /// 地面から持ち上げる高さ（m）を取得または設定する。閃光で妖精に乗っている間に使う。
    /// </summary>
    public float ExtraHeight { get; set; }

    /// <summary>
    /// ジャンプ中は足の位置を地面へ引き戻さず、離陸時の表示補正を保つかを取得または設定する。
    /// </summary>
    internal bool PreserveVerticalOffset { get; set; }
    /// <summary>
    /// PlayerModelGroundingを読み取り先と設定で初期化する。
    /// </summary>
    /// <param name = "renderer">Rootの位置を読むModel Renderer</param>
    /// <param name = "settings">素材の共通接地面とRootの設定</param>
    internal PlayerModelGrounding(RiggedModelRenderer renderer, PlayerGroundingSettings settings) {

        _renderer = renderer ?? throw new ArgumentNullException(nameof(renderer));
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));

    }
    /// <summary>
    /// 素材の共通接地面とModel Scaleから、論理位置に対する表示原点を求める。
    /// </summary>
    /// <param name = "motor">Motor</param>
    /// <param name = "footOffset">Model原点から足元までの高さ</param>
    /// <param name = "scale">表示するModelのScale</param>
    /// <param name = "displayYaw">Model表示のY回転角度</param>
    /// <param name = "deltaSeconds">このFrameで進める実時間の秒数</param>
    internal void Apply(CharacterMotor motor, float footOffset, Vector3 scale, float displayYaw, float deltaSeconds) {

        if (!_renderer.IsReady) {

            return;

        }

        // 靴底の基準面は素材で共通化済み。足を上げても表示原点を下げず、論理位置からの固定差だけを合わせる。
        float offsetY = PreserveVerticalOffset && _hasOffset ? _offset.Y : ExtraHeight - footOffset - _settings.ReferenceGroundHeight * scale.Y;
        // Root Nodeの水平移動はTimelineのmove窓が担当するため、Modelの中では元の位置へ戻す。
        Vector3 horizontal = Vector3.Zero;
        if (!string.IsNullOrWhiteSpace(_settings.RootNode) && _renderer.TryGetNodePosition(_settings.RootNode, out Vector3 root)) {

            _rootBase ??= root;
            Vector3 drift = root - _rootBase.Value;
            Vector3 local = new(-drift.X * scale.X, 0.0f, -drift.Z * scale.Z);
            horizontal = Vector3.Transform(local, Matrix4x4.CreateRotationY(GameMath.DegreesToRadians(displayYaw)));

        }

        // 乗る演出などの追加高さは滑らかに変える。水平方向は毎FrameのRoot移動をそのまま打ち消す。
        Vector3 target = new(horizontal.X, offsetY, horizontal.Z);
        float blend = _hasOffset ? GameMath.ExpBlend(_settings.OffsetSharpness, deltaSeconds) : 1.0f;
        _offset = new Vector3(target.X, _offset.Y + (target.Y - _offset.Y) * blend, target.Z);
        _hasOffset = true;
        motor.VisualOffset = _offset;

    }
    /// <summary>
    /// 再戦時にRootの基準と表示補正を初期状態へ戻す。
    /// </summary>
    internal void Reset() {

        _rootBase = null;
        _offset = Vector3.Zero;
        _hasOffset = false;
        ExtraHeight = 0.0f;
        PreserveVerticalOffset = false;

    }

}
