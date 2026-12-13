using System.Numerics;
using Seisei3DActionGame.Framework;

namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 魔王の登場の演出部品。プレイヤーは大階段の下から歩いて上り、大扉の前の判定へ入ると扉が勢いよく開いて登場の台本が始まる。
/// 台本では玉座で顔を上げ、立ち上がって刺さった剣を引き抜いて名乗る。剣を握る合図で刺さった剣を消し（手の剣はTakeの中で同じ時刻に現れる）、
/// 名乗りの合図でボス名を出す。台本の終わりに扉を閉じ、再戦はプレイヤーを大広間の中、魔王を玉座の前から始める。
/// </summary>
[SceneComponent("DemonKingIntro")]
public sealed class DemonKingIntro : BossSequence<DemonKingBossController>, IBossIntroSequence {

    /// <summary>
    /// 登場の台本のPathを保持する。
    /// </summary>
    [SerializeField]
    private string script = string.Empty;
    /// <summary>
    /// 刺さった剣を消す合図の名前を保持する。
    /// </summary>
    [SerializeField]
    private string grabMarker = "grab";
    /// <summary>
    /// ボス名を出す合図の名前を保持する。
    /// </summary>
    [SerializeField]
    private string nameMarker = "name";
    /// <summary>
    /// 開く大扉（左右）を保持する。扉の原点は蝶番の位置。
    /// </summary>
    [SerializeField]
    private GameObject[] doors = [];
    /// <summary>
    /// 開いた時の各扉の向き（度、扉ごと）を保持する。
    /// </summary>
    [SerializeField]
    private float[] doorOpenYaw = [];
    /// <summary>
    /// 扉が開き始める台本の時刻（秒）を保持する。
    /// </summary>
    [SerializeField]
    private float doorOpenAt = 0.4f;
    /// <summary>
    /// 扉が開き切るまでの秒数を保持する。
    /// </summary>
    [SerializeField]
    private float doorOpenSeconds = 0.45f;
    /// <summary>
    /// 扉を閉め始める台本の時刻（秒）を保持する。
    /// </summary>
    [SerializeField]
    private float doorCloseAt = 3.4f;
    /// <summary>
    /// 扉が閉じ切るまでの秒数を保持する。
    /// </summary>
    [SerializeField]
    private float doorCloseSeconds = 0.6f;
    /// <summary>
    /// 登場を始める判定の箱の最小の角（World）を保持する。大扉の前。
    /// </summary>
    [SerializeField]
    private float[] gateMin = [];
    /// <summary>
    /// 登場を始める判定の箱の最大の角（World）を保持する。
    /// </summary>
    [SerializeField]
    private float[] gateMax = [];
    /// <summary>
    /// 合図を待つ間に魔王が座る位置（World）を保持する。
    /// </summary>
    [SerializeField]
    private float[] seat = [];
    /// <summary>
    /// 合図を待つ間に魔王が向く向き（度）を保持する。
    /// </summary>
    [SerializeField]
    private float seatYaw = 180.0f;
    /// <summary>
    /// 合図を待つ間の座ったClipを保持する。
    /// </summary>
    [SerializeField]
    private string seatClip = "ThroneSitIdle";
    /// <summary>
    /// 再戦でプレイヤーを戻す位置（World、足元）を保持する。
    /// </summary>
    [SerializeField]
    private float[] playerRestart = [];

    /// <summary>
    /// 登場の台本の状態を保持する。
    /// </summary>
    private DemonScriptState? _script;
    /// <summary>
    /// 合図を待つ状態を保持する。
    /// </summary>
    private DemonKingThroneWaitState? _wait;

    /// <summary>
    /// 最初の開始で登場を再生する。
    /// </summary>
    bool IBossIntroSequence.PlaysOnStart => true;
    /// <summary>
    /// 再戦では登場を再生しない。
    /// </summary>
    bool IBossIntroSequence.PlaysOnRestart => false;

    /// <summary>
    /// 共通のStateMachineへ渡す登場の状態を取得する。最初は玉座で合図を待つ。
    /// </summary>
    internal override IBossState State => _wait ??= new DemonKingThroneWaitState(Script, PlayerAtGate, Vector(seat), seatYaw, seatClip);

    /// <summary>
    /// 設定値を検証する。
    /// </summary>
    public override void Start() {

        SettingsValidation.Text(script, "DemonKingIntro.script");
        SettingsValidation.Text(grabMarker, "DemonKingIntro.grabMarker");
        SettingsValidation.Text(nameMarker, "DemonKingIntro.nameMarker");
        SettingsValidation.Require(doorOpenYaw.Length == doors.Length && doors.All(door => door is not null), "DemonKingIntro.doors",
            "扉と開いた時の向きを同じ数だけ指定してください。");
        foreach ((float[] value, string name) in new[] { (gateMin, "gateMin"), (gateMax, "gateMax"), (seat, "seat"), (playerRestart, "playerRestart") }) {

            SettingsValidation.Require(value is { Length: 3 } && value.All(float.IsFinite), "DemonKingIntro." + name, "3個の有限の数値を指定してください。");

        }

    }

    /// <summary>
    /// 登場の台本の状態を取得する。最初に使う時に台本を読んで作る。
    /// </summary>
    private DemonScriptState Script => _script ??= new DemonScriptState("Intro",
        _ => BossCinematicScript.Load(Boss.AssetManager, script),
        owner => (Vector3.Zero, Vector3.UnitZ),
        (owner, cinematic) => {

            UpdateDoors(cinematic.Time);
            if (cinematic.Passed(grabMarker)) {

                Boss.SetPlantedSwordVisible(false);

            }

            if (cinematic.Passed(nameMarker)) {

                owner.TitleCardShown = true;

            }

        },
        owner => {

            UpdateDoors(float.MaxValue);
            owner.TitleCardShown = false;
            owner.StatusPresenter.ShowHud();
            owner.NextRecovery = owner.Phase.RecoverySeconds;
            // 再戦は登場を繰り返さず、大広間の中から始める。
            owner.SetRestartPoint(owner.Position + Vector3.UnitY * owner.FootOffset, owner.Yaw);
            PlayerController player = owner.Player;
            player.SetRestartPoint(Vector(playerRestart) + Vector3.UnitY * player.FootOffset, 0.0f);
            owner.ChangeState(owner.IdleState);

        });

    /// <summary>
    /// プレイヤーが大扉の前の判定の箱へ入り、床に着地しているかを調べる。跳んで入った時は着地を待って始め、演出の間は着地した位置で止める。
    /// </summary>
    /// <returns>入って着地していればtrue</returns>
    private bool PlayerAtGate() {

        if (!Boss.Player.Motor.IsGrounded) {

            return false;

        }

        Vector3 feet = Boss.Player.Position;
        Vector3 min = Vector(gateMin);
        Vector3 max = Vector(gateMax);
        return feet.X >= min.X && feet.X <= max.X && feet.Y >= min.Y && feet.Y <= max.Y && feet.Z >= min.Z && feet.Z <= max.Z;

    }
    /// <summary>
    /// 台本の時刻に合わせて扉を開け閉めする。開く間は当たり判定を外し、閉じ切ったら戻す。
    /// </summary>
    /// <param name="time">台本の時刻（秒）</param>
    private void UpdateDoors(float time) {

        float open = Math.Clamp((time - doorOpenAt) / doorOpenSeconds, 0.0f, 1.0f);
        float close = Math.Clamp((time - doorCloseAt) / doorCloseSeconds, 0.0f, 1.0f);
        // 勢いよく開いて少し跳ね返り、閉じる時はゆっくり重く閉じる。
        float swing = open <= 0.0f ? 0.0f : 1.0f + 0.12f * MathF.Sin(MathF.Min(open, 1.0f) * MathF.PI) - MathF.Pow(1.0f - open, 3.0f);
        float amount = Math.Clamp(swing, 0.0f, 1.12f) * (1.0f - GameMath.SmoothStep(close));
        bool closed = amount <= 0.0f;
        for (int index = 0; index < doors.Length; ++index) {

            doors[index].Transform.Rotation = [0.0f, doorOpenYaw[index] * amount, 0.0f];
            if (doors[index].GetComponent<Seisei3DActionGame.Physics.Rigidbody>() is { } body) {

                body.Enabled = closed;

            }

        }

    }
    /// <summary>
    /// 3個の数値をベクトルにする。
    /// </summary>
    /// <param name="value">3個の数値</param>
    /// <returns>ベクトル</returns>
    private static Vector3 Vector(float[] value) => new(value[0], value[1], value[2]);

}
