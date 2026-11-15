namespace Seisei3DActionGame.Application;

/// <summary>
/// メニューボタンで開くメニューに並べる項目。複数をOrで組み合わせて渡す。
/// </summary>
[Flags]
internal enum MenuItems : byte {

    // 何も出さない。
    None = 0,
    // 開く前の画面へ戻る。
    Resume = 1 << 0,
    // 戦闘をやり直す。
    Restart = 1 << 1,
    // 設定を開く。
    Settings = 1 << 2,
    // 操作方法を開く。
    Controls = 1 << 3,
    // 戦闘を離れて属性選択へ戻る。
    Elements = 1 << 4,
    // 戦闘を離れてステージ選択へ戻る。
    Stages = 1 << 5,
    // 戦闘を離れてタイトルへ戻る。
    Leave = 1 << 6,
    // プレイ中以外で出す、戻る・設定・操作方法。
    Basic = Resume | Settings | Controls,
    // プレイ中に出す全ての項目。
    Gameplay = Basic | Restart | Elements | Stages | Leave

}
