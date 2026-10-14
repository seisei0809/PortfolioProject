namespace Seisei3DActionGame.Data;

/// <summary>
/// 設定自身が値と参照を検証する契約。
/// </summary>
public interface IValidatable {

    /// <summary>
    /// 不正な値の設定Pathを含む例外を返す。
    /// </summary>
    /// <param name = "path">設定元のPath</param>
    void Validate(string path);

}


