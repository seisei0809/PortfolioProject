using Seisei3DActionGame.Native;

namespace Seisei3DActionGame.Rendering;

/// <summary>
/// 1つのModelのパス（番号0の本体と、重ねて描くパス）の一覧を持ち、値の変更を描画側のModelへ渡す。
/// 重ねて描くパスは使う部品ごとにAddで借り、要らなくなったらRemoveで返す（同じModelに輪郭・シルエット・強調を同時に付けられる）。
/// 描画側のModelがまだ無い間の変更は保持し、Modelができた時にまとめて渡す。
/// </summary>
public sealed class ModelPassSet {

    /// <summary>
    /// 1つのModelで使えるパスの数（番号0の本体＋重ねて描くパス）。描画側の上限と同じ。
    /// </summary>
    public const int MaxPasses = 17;

    /// <summary>
    /// 番号ごとのパスを保持する。番号0は本体で常にある。借りていない番号はnull。
    /// </summary>
    private readonly ModelPass?[] _passes = new ModelPass?[MaxPasses];
    /// <summary>
    /// MaterialをBindするCoreを返す処理を保持する。
    /// </summary>
    private readonly Func<CoreRuntime> _core;
    /// <summary>
    /// 骨で変形するModelかを保持する。
    /// </summary>
    private readonly bool _usesSkinning;
    /// <summary>
    /// 値を渡す描画側のModelを保持する。まだ無ければnull。
    /// </summary>
    private NativeModel? _model;

    /// <summary>
    /// 本体のパス（番号0）を取得する。
    /// </summary>
    public ModelPass Main { get; }

    /// <summary>
    /// MaterialをBindするCoreと、骨で変形するかを受け取る。
    /// </summary>
    /// <param name="core">MaterialをBindするCoreを返す処理</param>
    /// <param name="usesSkinning">骨で変形するModelか</param>
    internal ModelPassSet(Func<CoreRuntime> core, bool usesSkinning) {

        _core = core;
        _usesSkinning = usesSkinning;
        Main = new ModelPass(this, 0);
        _passes[0] = Main;

    }

    /// <summary>
    /// 重ねて描くパスを1つ借りる。最初は描かない（Enabledをtrueにすると描く）。
    /// </summary>
    /// <returns>借りたパス</returns>
    public ModelPass Add() {

        for (uint index = 1; index < MaxPasses; ++index) {

            if (_passes[index] is null) {

                ModelPass pass = new(this, index);
                _passes[index] = pass;
                Apply(pass);
                return pass;

            }

        }

        throw new InvalidOperationException($"1つのモデルで重ねて描けるパスは{MaxPasses - 1}個までです。");

    }
    /// <summary>
    /// 借りたパスを返す。描画側では描かない状態に戻す。
    /// </summary>
    /// <param name="pass">返すパス</param>
    public void Remove(ModelPass pass) {

        ArgumentValidation.NotNull(pass);
        if (pass.Index == 0 || !ReferenceEquals(_passes[pass.Index], pass)) {

            throw new ArgumentException("このモデルから借りた、本体以外のパスを指定してください。", nameof(pass));

        }

        _passes[pass.Index] = null;
        if (_model is not null) {

            // 番号を次に借りる部品のために、描かない既定の状態へ戻す。
            ModelPass reset = new(this, pass.Index);
            _model.SetPass(reset.Index, reset.ToNative(_core(), _usesSkinning));
            _model.SetPassHiddenSourceSlots(reset.Index, []);

        }

    }
    /// <summary>
    /// 描画側のModelができた時に、保持していた全パスの値を渡す。
    /// </summary>
    /// <param name="model">描画側のModel</param>
    internal void Attach(NativeModel model) {

        _model = model;
        foreach (ModelPass? pass in _passes) {

            // 既定のままの本体はInstancingのModelでも渡さない（重ねるパスはInstancingのModelでは使えない）。
            if (pass is not null && !pass.IsDefault) {

                Apply(pass);
                if (pass.HiddenSourceSlots.Count > 0) {

                    ApplyHiddenSourceSlots(pass);

                }

            }

        }

    }
    /// <summary>
    /// 描画側のModelを解放する前に、つなぎを外す。以後の変更は保持だけする。
    /// </summary>
    internal void Detach() => _model = null;
    /// <summary>
    /// パスの値を描画側へ渡す。Modelがまだ無ければ何もしない（Attachの時に渡す）。
    /// </summary>
    /// <param name="pass">渡すパス</param>
    internal void Apply(ModelPass pass) => _model?.SetPass(pass.Index, pass.ToNative(_core(), _usesSkinning));
    /// <summary>
    /// パスで描かない元Slotを描画側へ渡す。
    /// </summary>
    /// <param name="pass">渡すパス</param>
    internal void ApplyHiddenSourceSlots(ModelPass pass) => _model?.SetPassHiddenSourceSlots(pass.Index, pass.HiddenSourceSlots);

}
