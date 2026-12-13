namespace Seisei3DActionGame.Gameplay;

/// <summary>
/// 元の戦闘Sceneから調整用の個体を作るための接続情報を保持する。
/// </summary>
internal sealed class EditorBossDefinition {

    /// <summary>
    /// 選択画面の表示名を取得または設定する。
    /// </summary>
    public string Name { get; set; } = "";
    /// <summary>
    /// 部品の正本となるSceneを取得または設定する。
    /// </summary>
    public string Scene { get; set; } = "";
    /// <summary>
    /// 本体のIDを取得または設定する。
    /// </summary>
    public string Actor { get; set; } = "";
    /// <summary>
    /// 本体と一緒に使うObjectのIDを取得または設定する。
    /// </summary>
    public string[] Objects { get; set; } = [];
    /// <summary>
    /// 調整時に使わない戦闘演出の部品を取得または設定する。
    /// </summary>
    public string[] ExcludeComponents { get; set; } = [];
    /// <summary>
    /// 編集の入口となるProfileを取得または設定する。
    /// </summary>
    public string Profile { get; set; } = "";
    /// <summary>
    /// 灰色の床での開始位置を取得または設定する。
    /// </summary>
    public float[] Position { get; set; } = [0, 0, 10];
    /// <summary>
    /// 静止中に使うClipを取得または設定する。
    /// </summary>
    public string IdleClip { get; set; } = "Idle";
    /// <summary>
    /// 床へ残すデカールの定義を取得または設定する。
    /// </summary>
    public string Decals { get; set; } = "";
    /// <summary>
    /// 元のSceneで最初は非表示にしている物のうち、調整ワールドでは表示して置く物のIDを取得または設定する（形態移行で出す第2形態など）。
    /// </summary>
    public string[] Activate { get; set; } = [];

}
