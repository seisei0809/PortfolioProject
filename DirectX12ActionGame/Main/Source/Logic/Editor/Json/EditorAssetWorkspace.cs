using System.Text;

namespace Seisei3DActionGame.Editor;

/// <summary>
/// Editorだけが所有するJSONの読込・未保存の変更・安全な保存を担当する。
/// </summary>
internal sealed class EditorAssetWorkspace {

    /// <summary>
    /// 編集対象のAssetsの絶対パスを保持する。
    /// </summary>
    private readonly string assetRoot;
    /// <summary>
    /// 読込WorkerとGUIの間で編集中の文書を保護する。
    /// </summary>
    private readonly object gate = new();
    /// <summary>
    /// 一度開いたJSONの編集内容を保持する。
    /// </summary>
    private readonly Dictionary<string, EditorSourceDocument> documents = new(StringComparer.OrdinalIgnoreCase);
    /// <summary>
    /// 読込時だけ利用側がJSONを組み替える処理を取得または設定する。
    /// </summary>
    internal Func<string, string, string>? TransformForRead { get; set; }
    /// <summary>
    /// 開発用Assetsの場所を取得する。
    /// </summary>
    internal string AssetRoot => assetRoot;

    /// <summary>
    /// 保存していないファイルの数を取得する。
    /// </summary>
    internal int DirtyCount {
        get {

            lock (gate) {

                return documents.Values.Count(item => item.IsDirty);

            }

        }
    }

    /// <summary>
    /// 編集する開発元のJSONの場所を受け取る。
    /// </summary>
    /// <param name="assetDirectory">編集するファイルのディレクトリ</param>
    internal EditorAssetWorkspace(string assetDirectory) => assetRoot = Path.GetFullPath(assetDirectory);

    /// <summary>
    /// テキストの差替えが可能なJSONだけを読む。他の素材はPackに任せる。
    /// </summary>
    /// <param name="path">Assetsからの相対パス</param>
    /// <returns>開発側のJSON。対象外はnull</returns>
    internal string? ReadText(string path) {

        if (!path.EndsWith(".json", StringComparison.OrdinalIgnoreCase)) {

            return null;

        }

        string text = ReadSource(path);
        return TransformForRead?.Invoke(path, text) ?? text;

    }

    /// <summary>
    /// 読込時の組み替えを適用せず、書き戻し先のJSONを読む。
    /// </summary>
    /// <param name="path">Assetsからの相対パス</param>
    /// <returns>編集中または保存済みのJSON</returns>
    internal string ReadSource(string path) {

        lock (gate) {

            return Document(path).Text;

        }

    }

    /// <summary>
    /// 選んだ一項目の編集内容を保持する。ここではディスクへ書かない。
    /// </summary>
    /// <param name="path">保存先の元JSON</param>
    /// <param name="field">編集対象</param>
    /// <param name="value">新しい値</param>
    /// <param name="validate">候補のJSONを採用する前に行う検証</param>
    internal void Set(string path, EditorField field, double value, Action<string>? validate = null)
        => Edit(path, text => EditorJsonDocument.Patch(text, field, value), validate);
    /// <summary>
    /// ひとまとまりの変更を検証し、すべての値が有効な場合だけメモリに反映する。
    /// </summary>
    /// <param name="path">元JSONの相対パス</param>
    /// <param name="change">現在の内容から新しい内容を作る処理</param>
    /// <param name="validate">候補の検証</param>
    internal void Edit(string path, Func<string, string> change, Action<string>? validate) {

        lock (gate) {

            EditorSourceDocument document = Document(path);
            string candidate = change(document.Text);
            validate?.Invoke(candidate);
            document.Text = candidate;

        }

    }

    /// <summary>
    /// 編集中のファイルを読み直す。外部エディタの変更も次の読込へ反映する。
    /// </summary>
    internal void Revert() {

        lock (gate) {

            documents.Clear();

        }

    }

    /// <summary>
    /// 変更した全JSONの時刻関係を確認する。
    /// </summary>
    internal void Validate() {

        lock (gate) {

            foreach (EditorSourceDocument document in documents.Values.Where(value => value.IsDirty)) {

                EditorJsonDocument.ValidateTimes(document.Text);

            }

        }

    }

    /// <summary>
    /// 元ファイルが外部で変わっていないことを確認してから、変更したJSONを元のファイルへ書く。
    /// 退避ファイルは作らない。途中で失敗した時は、書き終えた分をメモリに持つ読込時の内容へ戻す。
    /// </summary>
    /// <returns>保存したファイルの数</returns>
    internal int Save() {

        lock (gate) {

            Validate();
            var changes = documents.Where(pair => pair.Value.IsDirty).ToArray();
            foreach (var pair in changes) {

                if (!File.ReadAllBytes(Resolve(pair.Key)).AsSpan().SequenceEqual(pair.Value.Original)) {

                    throw new IOException("外部で変更されたJSONがあります。保存せず読み直してください: " + pair.Key);

                }

            }

            List<string> written = [];
            try {

                foreach (var pair in changes) {

                    File.WriteAllBytes(Resolve(pair.Key), pair.Value.Bytes());
                    written.Add(pair.Key);

                }

            }
            catch (Exception failure) {

                List<Exception> failures = [failure];
                foreach (string path in written) {

                    try {

                        File.WriteAllBytes(Resolve(path), documents[path].Original);

                    }
                    catch (Exception restoreFailure) {

                        failures.Add(restoreFailure);

                    }

                }

                throw new AggregateException("JSONの保存に失敗しました。書き終えたファイルは読込時の内容へ戻しました。", failures);

            }

            foreach (var pair in changes) {

                pair.Value.Accept();

            }

            return changes.Length;

        }

    }

    /// <summary>
    /// 一度だけJSONを開いて、保存前の内容を保持する。
    /// </summary>
    /// <param name="path">Assetsからの相対JSONパス</param>
    /// <returns>保存前の内容と編集内容を持つ文書</returns>
    private EditorSourceDocument Document(string path) {

        if (!documents.TryGetValue(path, out EditorSourceDocument? value)) {

            value = new EditorSourceDocument(File.ReadAllBytes(Resolve(path)));
            using var parsed = EditorJsonDocument.Parse(value.Text);
            documents.Add(path, value);

        }

        return value;

    }

    /// <summary>
    /// 編集先が開発側Assets内のJSONであることを確認する。
    /// </summary>
    /// <param name="path">Assetsからの相対JSONパス</param>
    /// <returns>Assets内であることを確認した絶対パス</returns>
    private string Resolve(string path) {

        string result = Path.GetFullPath(Path.Combine(assetRoot, path));
        if (!path.EndsWith(".json", StringComparison.OrdinalIgnoreCase) || !result.StartsWith(assetRoot + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase)) {

            throw new InvalidDataException("編集先は開発側Assets内のJSONにしてください。");

        }

        return result;

    }

}
