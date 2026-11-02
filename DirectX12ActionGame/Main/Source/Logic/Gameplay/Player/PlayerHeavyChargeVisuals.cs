using System.Numerics;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 強攻撃の溜めの渦・満タン演出だけを管理する。
/// </summary>
internal sealed class PlayerHeavyChargeVisuals {

    /// <summary>
    /// 溜めの見た目を保持する。
    /// </summary>
    private readonly SkillVisual? _visual;
    /// <summary>
    /// 溜めの演出設定を保持する。
    /// </summary>
    private readonly PlayerHeavyChargeSettings _settings;
    /// <summary>
    /// 現在の位置の取得元を保持する。
    /// </summary>
    private readonly Func<Vector3> _position;
    /// <summary>
    /// イベントの実行先を保持する。
    /// </summary>
    private readonly TimelineEventDispatcher _dispatcher;
    /// <summary>
    /// Effectの再生先を保持する。
    /// </summary>
    private readonly Action<string, Vector3> _spawn;

    /// <summary>
    /// 検証済みBuilderの値を、このPlayerHeavyChargeVisualsへ固定する。
    /// </summary>
    /// <param name = "builder">必須項目を確認した構築設定</param>
    private PlayerHeavyChargeVisuals(Builder builder) {

        SkillVisual? visual = builder.Visual;
        PlayerHeavyChargeSettings settings = builder.Settings;
        Func<Vector3> position = builder.Position;
        TimelineEventDispatcher dispatcher = builder.Dispatcher;
        Action<string, Vector3> spawn = builder.Spawn;
        _visual = visual;
        _settings = settings;
        _position = position;
        _dispatcher = dispatcher;
        _spawn = spawn;

    }

    /// <summary>
    /// 開始属性の渦を足元に出し、Playerへ追従させる。
    /// </summary>
    /// <param name="effect">攻撃開始時に固定した溜めEffect</param>
    public void BeginHeavyChargeVisual(string effect) {

        if (_visual is null) {

            return;

        }

        _visual.SetEffect(effect);
        _visual.Show(_position());

    }
    /// <summary>
    /// 足元の渦を止める。
    /// </summary>
    public void EndHeavyChargeVisual() {

        _visual?.Hide();

    }
    /// <summary>
    /// 溜めが満タンになった瞬間の属性色のEffect、火花、Cameraイベントを出す。
    /// </summary>
    /// <param name="effect">攻撃開始時に固定した満タンEffect</param>
    public void PlayHeavyChargeFull(string effect) {

        PlayerHeavyChargeSettings charge = _settings;
        _spawn(effect, _position());
        _spawn(charge.FullSparkEffect, _position());
        foreach (TimelineEvent fullEvent in charge.FullEvents) {

            _dispatcher?.Dispatch(new TimelineDispatch() { TimelineEvent = fullEvent, Target = null });

        }

    }

    /// <summary>
    /// 表示中だけ位置を追従させる。
    /// </summary>
    internal void Update() {

        if (_visual?.IsShown == true) {

            _visual.MoveTo(_position());

        }

    }

    /// <summary>
    /// PlayerHeavyChargeVisualsの依存と開始設定を名前付きで組み立てる。
    /// </summary>
    public sealed class Builder {

        /// <summary>
        /// この行動が表示するScene Visualを保持する。
        /// </summary>
        private SkillVisual? _visual;
        /// <summary>
        /// 読み込み時に検証した行動または描画の設定を保持する。
        /// </summary>
        private PlayerHeavyChargeSettings? _settings;
        /// <summary>
        /// World空間の発生位置を保持する。
        /// </summary>
        private Func<Vector3>? _position;
        /// <summary>
        /// 構築に必要なDispatcherを保持する。
        /// </summary>
        private TimelineEventDispatcher? _dispatcher;
        /// <summary>
        /// 指定PathのParticleを発生位置へ作る関数を保持する。
        /// </summary>
        private Action<string, Vector3>? _spawn;

        /// <summary>
        /// この行動が表示するScene Visualを保持する。
        /// </summary>
        internal SkillVisual? Visual => _visual;
        /// <summary>
        /// 検証済みAssetの設定を保持する。
        /// </summary>
        internal PlayerHeavyChargeSettings Settings => BuilderValidation.Required(_settings, nameof(Settings));
        /// <summary>
        /// World空間の発生位置を保持する。
        /// </summary>
        internal Func<Vector3> Position => BuilderValidation.Required(_position, nameof(Position));
        /// <summary>
        /// Timelineイベントを登録Handlerへ配信する実行口を保持する。
        /// </summary>
        internal TimelineEventDispatcher Dispatcher => BuilderValidation.Required(_dispatcher, nameof(Dispatcher));
        /// <summary>
        /// 指定PathのParticleを発生位置へ作る関数を保持する。
        /// </summary>
        internal Action<string, Vector3> Spawn => BuilderValidation.Required(_spawn, nameof(Spawn));

        /// <summary>
        /// この行動が表示するScene Visualを指定する。
        /// </summary>
        /// <param name = "value">この行動が表示するScene Visual</param>
        /// <returns>このBuilder</returns>
        public Builder WithVisual(SkillVisual? value) {

            _visual = value;
            return this;

        }
        /// <summary>
        /// 検証済みAssetの設定を指定する。
        /// </summary>
        /// <param name = "value">検証済みAssetの設定</param>
        /// <returns>このBuilder</returns>
        public Builder WithSettings(PlayerHeavyChargeSettings value) {

            _settings = value;
            return this;

        }
        /// <summary>
        /// World空間の発生位置を指定する。
        /// </summary>
        /// <param name = "value">World空間の発生位置</param>
        /// <returns>このBuilder</returns>
        public Builder WithPosition(Func<Vector3> value) {

            _position = value;
            return this;

        }
        /// <summary>
        /// Timelineイベントを登録Handlerへ配信する実行口を指定する。
        /// </summary>
        /// <param name = "value">Timelineイベントを登録Handlerへ配信する実行口</param>
        /// <returns>このBuilder</returns>
        public Builder WithDispatcher(TimelineEventDispatcher value) {

            _dispatcher = value;
            return this;

        }
        /// <summary>
        /// 指定PathのParticleを発生位置へ作る関数を指定する。
        /// </summary>
        /// <param name = "value">指定PathのParticleを発生位置へ作る関数</param>
        /// <returns>このBuilder</returns>
        public Builder WithSpawn(Action<string, Vector3> value) {

            _spawn = value;
            return this;

        }
        /// <summary>
        /// 不足項目をまとめて検証し、構築値を固定する。
        /// </summary>
        /// <returns>検証済みのPlayerHeavyChargeVisuals</returns>
        public PlayerHeavyChargeVisuals Build() {

            List<string> missing = [];
            if (_settings is null) {

                missing.Add(nameof(Settings));

            }

            if (_position is null) {

                missing.Add(nameof(Position));

            }

            if (_dispatcher is null) {

                missing.Add(nameof(Dispatcher));

            }

            if (_spawn is null) {

                missing.Add(nameof(Spawn));

            }

            if (missing.Count > 0) {

                throw new InvalidOperationException("PlayerHeavyChargeVisuals.Builderの必須設定が不足しています: " + string.Join(", ", missing));

            }

            return new PlayerHeavyChargeVisuals(this);

        }

    }

}
