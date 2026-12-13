using System.Text.Json;
using Seisei3DActionGame.Application;
using Seisei3DActionGame.Data;
using Seisei3DActionGame.Framework;
using Seisei3DActionGame.Native;
using Seisei3DActionGame.Rendering;
using Seisei3DActionGame.Editor;

namespace Seisei3DActionGame.Gameplay;

internal sealed partial class EditorSession {

    /// <summary>
    /// 選択した攻撃を編集対象と再試行の両方に使う。
    /// </summary>
    /// <param name="index">Profile内の攻撃番号</param>
    private void SelectAttack(int index) {

        attackIndex = index;
        repeat = false;
        SelectEditFile(0);

    }
    /// <summary>
    /// 名前が一致する攻撃を、読み直した設定で先頭から試す。
    /// </summary>
    private void RetryAttack() {

        string attackId = availableAttacks[attackIndex].Id;
        Validate();
        afterReload = () => PlayAttack(attackId);
        Reload();

    }
    /// <summary>
    /// 選んだファイルの先頭へ表示位置を移す。
    /// </summary>
    /// <param name="index">候補のファイル番号</param>
    private void SelectEditFile(int index) {

        EndAttackTimelinePreview();
        fileIndex = index;
        fieldPage = 0;
        attackTimelineTime = 0.0f;

    }
    /// <summary>
    /// 候補を行動タイムラインの正規のローダーと同じ条件で検証し、プレビューに反映する。
    /// </summary>
    /// <param name="path">対象のタイムライン</param>
    /// <param name="text">編集候補</param>
    /// <param name="time">編集したキーの時刻</param>
    private void ApplyAttackTimeline(string path, string text, float? time) {

        workspace.Edit(path, _ => text, candidate => {

            using JsonAssetResolver resolver = new(source => source == path ? candidate : workspace.ReadSource(source));
            ActionTimeline timeline = DataSerializer.Deserialize<ActionTimeline>(new DataNode(resolver.Read(path)))
                ?? throw new InvalidDataException($"行動タイムラインが空です。{path}");
            timeline.Validate(path);

        });
        context.Assets.InvalidateDataCache();
        message = "未保存の変更: " + path;
        attackTimelineTime = time ?? attackTimelineTime;
        GetAttackTimelinePreview(path)?.Refresh(ActionTimeline.Load(context.Assets, path), attackTimelineTime,
            AttackEventIndex(attackTimeline.Selected), time.HasValue);

    }
    /// <summary>
    /// バーを移動し、その時刻の姿勢・判定と通過したイベントを表示する。
    /// </summary>
    /// <param name="path">確認する行動タイムライン</param>
    /// <param name="time">行動上の時刻</param>
    private void SeekAttackTimeline(string path, float time) {

        attackTimelineTime = time;
        GetAttackTimelinePreview(path)?.Seek(time);

    }
    /// <summary>
    /// キーを選んだ時刻へ移動して、そのイベントを試す。
    /// </summary>
    /// <param name="path">元の攻撃タイムライン</param>
    /// <param name="key">選択したキー</param>
    private void SelectAttackTimelineKey(string path, EditorTimelineKey key) {

        attackTimelineTime = key.Start;
        GetAttackTimelinePreview(path)?.Select(key.Start, AttackEventIndex(key));

    }
    /// <summary>
    /// 再生中のプレビューを取得し、開いていない時だけ同じSceneのボスへ接続する。
    /// </summary>
    /// <param name="path">開くタイムラインのパス</param>
    /// <returns>操作できるボスがいる場合のプレビュー</returns>
    private EditorAttackTimelinePreview? GetAttackTimelinePreview(string path) {

        if (!CanPreviewAttackTimeline || boss is not { } actor || actor.GameObject.GetComponent<RiggedModelRenderer>() is not { } renderer) {

            return null;
        }
        if (attackTimelinePreview?.Path == path) {

            return attackTimelinePreview;

        }
        ActionTimeline timeline = ActionTimeline.Load(context.Assets, path);
        StopPreview();
        preview!.PrepareAttack(availableAttacks[attackIndex]);
        attackTimelinePreview = new EditorAttackTimelinePreview(path, actor, renderer, timeline);
        return attackTimelinePreview;

    }
    /// <summary>
    /// 選んだ攻撃を、バーの位置から再生または一時停止する。
    /// </summary>
    /// <param name="path">再生するタイムラインのパス</param>
    private void ToggleAttackTimelinePlayback(string path) {

        if (GetAttackTimelinePreview(path) is { } playing) {

            if (playing.Time != attackTimelineTime) {

                playing.Select(attackTimelineTime, null);

            }
            playing.TogglePlayback();

        }

    }
    /// <summary>
    /// 攻撃の試写を片付け、待機へ戻す。
    /// </summary>
    private void EndAttackTimelinePreview() {

        if (attackTimelinePreview is not { } playing) {

            return;

        }
        attackTimelinePreview = null;
        playing.Dispose();
        preview?.Stop();

    }
    /// <summary>
    /// イベント用の列を選んでいる時だけ、イベント配列の番号を返す。
    /// </summary>
    /// <param name="key">時間軸で選んだキー</param>
    /// <returns>イベントの配列番号。区間を選んだ場合はnull</returns>
    private static int? AttackEventIndex(EditorTimelineKey? key) => key?.Track.ArrayName == "events" ? key.Index : null;
    /// <summary>
    /// 自動行動と攻撃を止め、効果を片付けてから手動の待機へ戻す。
    /// </summary>
    private void StopPreview() {

        repeat = automatic = false;
        if (attackTimelinePreview is not null) {

            EndAttackTimelinePreview();
            return;

        }
        if (boss is not { IsRuntimeReady: true }) {

            return;

        }
        preview!.Stop();

    }
    /// <summary>
    /// 攻撃から切り離した状態へ移し、再生中のClipと時刻を引き継ぐ。
    /// </summary>
    /// <returns>時刻と再生速度を調整できる表示部品</returns>
    private RiggedModelRenderer PrepareAnimationPreview() {

        RiggedModelRenderer renderer = boss!.GameObject.GetComponent<RiggedModelRenderer>()!;
        string clip = renderer.CurrentAnimation;
        double time = renderer.GetAnimationClock().TimeSeconds;
        StopPreview();
        boss.Animator.Play(new AnimationPlayback { Clip = clip, Loop = loop, Speed = 0, Restart = true });
        renderer.SetAnimationTime((float)time);
        return renderer;

    }
    /// <summary>
    /// 属性が既に持つ充填操作を使い、スキルをすぐ試せるようにする。
    /// </summary>
    private void PrepareSkill() {

        PlayerController? player = connected?.GetComponents<PlayerController>().SingleOrDefault();
        if (player is not { IsRuntimeReady: true }) {

            return;

        }

        switch (player.CurrentSkill) {
            case RideSkill ride:
                ride.SetCooldownProgress(1);
                break;
            case OrbSkill orb:
                orb.SetGaugeRatio(1);
                break;
            case BlackHoleSkill hole:
                hole.Field.SetCooldownProgress(1);
                break;
            default:
                message = "熱は敵に攻撃を当てて炎を蓄積してください。";
                break;
        }

    }

}
