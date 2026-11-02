using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.Assets;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// Playerの表示部品の更新・解除・解放だけをまとめる。
/// </summary>
internal sealed class PlayerPresentation : IDisposable, IAssetPreparation {

    /// <summary>
    /// 顔の合成を保持する。
    /// </summary>
    private readonly FaceController _face;
    /// <summary>
    /// Stateの表情通知を保持する。
    /// </summary>
    private readonly PlayerExpressionSource _expressions;
    /// <summary>
    /// 固定残像のPoolを保持する。
    /// </summary>
    private readonly AfterimageTrail _afterimages;
    /// <summary>
    /// Actorの色保護を保持する。
    /// </summary>
    private readonly FocusTargetController _focus;
    /// <summary>
    /// 床の波紋を保持する。
    /// </summary>
    private readonly TimeStopStageEffect _stage;
    /// <summary>
    /// 溜めの演出を保持する。
    /// </summary>
    private readonly PlayerHeavyChargeVisuals _charge;

    /// <summary>
    /// Stateの表情通知を取得する。演出が表情を上書きする時に使う。
    /// </summary>
    internal PlayerExpressionSource Expressions => _expressions;

    /// <summary>
    /// 検証済みBuilderの値を、このPlayerPresentationへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private PlayerPresentation(Builder builder) {

        FaceController face = builder.Face;
        PlayerExpressionSource expressions = builder.Expressions;
        AfterimageTrail afterimages = builder.Afterimages;
        FocusTargetController focus = builder.Focus;
        TimeStopStageEffect stage = builder.Stage;
        PlayerHeavyChargeVisuals charge = builder.Charge;
        _face = face;
        _expressions = expressions;
        _afterimages = afterimages;
        _focus = focus;
        _stage = stage;
        _charge = charge;

    }

    /// <summary>
    /// 各表示部品のPoolと描画設定を操作開始前に用意する。
    /// </summary>
    /// <returns>全表示部品が準備済みか</returns>
    public bool TryPrepare() {

        bool afterimages = _afterimages.TryPrepare();
        bool focus = _focus.TryPrepare();
        bool stage = _stage.TryPrepare();
        return afterimages && focus && stage;

    }
    /// <summary>
    /// 所有するNative表示を解放する。
    /// </summary>
    public void Dispose() {

        Clear();
        _expressions.ExpressionRequested -= _face.OnExpressionRequested;
        _focus.Dispose();
        _stage.Dispose();
        _afterimages.Dispose();

    }

    /// <summary>
    /// 表示の時間を実時間で進める。
    /// </summary>
    /// <param name = "deltaSeconds">経過秒数</param>
    internal void Update(float deltaSeconds) {

        _charge.Update();
        _expressions.Update();
        _face.Update(deltaSeconds);
        _afterimages.Update(deltaSeconds);
        _focus.Update(deltaSeconds);
        _stage.Update(deltaSeconds);

    }
    /// <summary>
    /// 描画直前のPoseと床演出を同期する。
    /// </summary>
    internal void Render() {

        _afterimages.Render();
        _focus.Refresh();
        _stage.Render();

    }
    /// <summary>
    /// 死亡・無効化・再戦で表示を残さない。
    /// </summary>
    internal void Clear() {

        _charge.EndHeavyChargeVisual();
        _focus.Clear();
        _stage.Stop();
        _afterimages.Clear();
        _expressions.Reset();
        _face.Reset();

    }

    /// <summary>
    /// PlayerPresentationの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// Morphを合成して表情とまばたきを適用する部品を保持する。
        /// </summary>
        private FaceController? _face;
        /// <summary>
        /// Stateの変更を表情要求へ変換する通知元を保持する。
        /// </summary>
        private PlayerExpressionSource? _expressions;
        /// <summary>
        /// 描画済みPoseを固定しフェードする残像Poolを保持する。
        /// </summary>
        private AfterimageTrail? _afterimages;
        /// <summary>
        /// 対象Actorの表示コピーを選別する描画部品を保持する。
        /// </summary>
        private FocusTargetController? _focus;
        /// <summary>
        /// 床の波紋の準備・表示・解除を行う部品を保持する。
        /// </summary>
        private TimeStopStageEffect? _stage;
        /// <summary>
        /// 強攻撃の溜め時間・倍率・演出設定を保持する。
        /// </summary>
        private PlayerHeavyChargeVisuals? _charge;

        /// <summary>
        /// Morphを合成して表情とまばたきを適用する部品を保持する。
        /// </summary>
        internal FaceController Face => BuilderValidation.Required(_face, nameof(Face));
        /// <summary>
        /// Stateの変更を表情要求へ変換する通知元を保持する。
        /// </summary>
        internal PlayerExpressionSource Expressions => BuilderValidation.Required(_expressions, nameof(Expressions));
        /// <summary>
        /// 描画済みPoseを固定しフェードする残像Poolを保持する。
        /// </summary>
        internal AfterimageTrail Afterimages => BuilderValidation.Required(_afterimages, nameof(Afterimages));
        /// <summary>
        /// 対象Actorの表示コピーを選別する描画部品を保持する。
        /// </summary>
        internal FocusTargetController Focus => BuilderValidation.Required(_focus, nameof(Focus));
        /// <summary>
        /// 床の波紋の準備・表示・解除を行う部品を保持する。
        /// </summary>
        internal TimeStopStageEffect Stage => BuilderValidation.Required(_stage, nameof(Stage));
        /// <summary>
        /// 強攻撃の溜め時間・倍率・演出設定を保持する。
        /// </summary>
        internal PlayerHeavyChargeVisuals Charge => BuilderValidation.Required(_charge, nameof(Charge));

        /// <summary>
        /// Morphを合成して表情とまばたきを適用する部品を指定する。
        /// </summary>
        /// <param name = "value">Morphを合成して表情とまばたきを適用する部品</param>
        /// <returns>このBuilder</returns>
        public Builder WithFace(FaceController value) {

            _face = value;
            return this;

        }
        /// <summary>
        /// Stateの変更を表情要求へ変換する通知元を指定する。
        /// </summary>
        /// <param name = "value">Stateの変更を表情要求へ変換する通知元</param>
        /// <returns>このBuilder</returns>
        public Builder WithExpressions(PlayerExpressionSource value) {

            _expressions = value;
            return this;

        }
        /// <summary>
        /// 描画済みPoseを固定しフェードする残像Poolを指定する。
        /// </summary>
        /// <param name = "value">描画済みPoseを固定しフェードする残像Pool</param>
        /// <returns>このBuilder</returns>
        public Builder WithAfterimages(AfterimageTrail value) {

            _afterimages = value;
            return this;

        }
        /// <summary>
        /// 対象Actorの表示コピーを選別する描画部品を指定する。
        /// </summary>
        /// <param name = "value">対象Actorの表示コピーを選別する描画部品</param>
        /// <returns>このBuilder</returns>
        public Builder WithFocus(FocusTargetController value) {

            _focus = value;
            return this;

        }
        /// <summary>
        /// 床の波紋の準備・表示・解除を行う部品を指定する。
        /// </summary>
        /// <param name = "value">床の波紋の準備・表示・解除を行う部品</param>
        /// <returns>このBuilder</returns>
        public Builder WithStage(TimeStopStageEffect value) {

            _stage = value;
            return this;

        }
        /// <summary>
        /// 強攻撃の溜め時間・倍率・演出設定を指定する。
        /// </summary>
        /// <param name = "value">強攻撃の溜め時間・倍率・演出設定</param>
        /// <returns>このBuilder</returns>
        public Builder WithCharge(PlayerHeavyChargeVisuals value) {

            _charge = value;
            return this;

        }
        /// <summary>
        /// 不足項目をまとめて検証し、構築値を固定する。
        /// </summary>
        /// <returns>検証済みのPlayerPresentation</returns>
        public PlayerPresentation Build() {

            List<string> missing = [];
            if (_face is null) {

                missing.Add(nameof(Face));

            }

            if (_expressions is null) {

                missing.Add(nameof(Expressions));

            }

            if (_afterimages is null) {

                missing.Add(nameof(Afterimages));

            }

            if (_focus is null) {

                missing.Add(nameof(Focus));

            }

            if (_stage is null) {

                missing.Add(nameof(Stage));

            }

            if (_charge is null) {

                missing.Add(nameof(Charge));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("PlayerPresentation.Builderの必須設定が不足しています: " + string.Join(", ", missing));

            }

            return new PlayerPresentation(this);

        }

    }

}

