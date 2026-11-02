using System.Numerics;
using Seisei3DActionGame.Gameplay;
using Seisei3DActionGame.Rendering;

namespace Seisei3DActionGame.Application;

/// <summary>
/// 待機姿勢の近景に、作品名と開始項目だけを重ねる。
/// </summary>
internal sealed class TitlePage : MenuPage {

    /// <summary>
    /// この画面で開始するBGMを取得する。
    /// </summary>
    internal override string? Music => "menu";

    /// <summary>
    /// タイトルの共有情報を受け取る。
    /// </summary>
    /// <param name="services">画面の共有情報</param>
    internal TitlePage(FrontEndServices services) : base(services, "title") {

    }
    /// <summary>
    /// 固定した人物の近景と縦の選択項目を表示する。
    /// </summary>
    internal override void Enter() {

        Services.Router.Current?.GetComponents<BattlePreviewDirector>().SingleOrDefault()?.SetSequence("title");
        Canvas.Rectangle("Shade");
        Canvas.Rectangle("Logo");
        AddButton("Start", () => Services.Navigate(FrontEndPage.Stages));
        AddButton("Controls", () => Services.Navigate(FrontEndPage.Controls));
        AddButton("Settings", OpenSettings);
        AddButton("Quit", () => Services.Navigate(FrontEndPage.Quit));
        Focus();

    }
    /// <summary>
    /// タイトルでは戻る操作で終了しない。
    /// </summary>
    protected override void Back() {

    }

}

/// <summary>
/// 人物を映さない風景に、ステージ名と個別の難易度を表示する。
/// </summary>
internal sealed class StageSelectPage : MenuPage {

    /// <summary>
    /// 難易度の表示先を保持する。
    /// </summary>
    private TextRenderer? difficulty;
    /// <summary>
    /// 未設定の枠では隠す難易度の見出しを保持する。
    /// </summary>
    private TextRenderer? difficultyLabel;
    /// <summary>
    /// 難易度と同じパネル内のステージ名を保持する。
    /// </summary>
    private TextRenderer? stageTitle;
    /// <summary>
    /// ステージ情報の背景・罫線・段階表示を保持する。
    /// </summary>
    private readonly List<SpriteRenderer> details = [];
    /// <summary>
    /// 各属性と、その名前・最速記録の表示先を対応付けて保持する。
    /// </summary>
    private readonly List<(ElementDefinition Element, TextRenderer Name, TextRenderer Time)> records = [];
    /// <summary>
    /// 未設定の枠で風景を全面黒に隠す表示を保持する。
    /// </summary>
    private SpriteRenderer? backgroundMask;
    /// <summary>
    /// 最後に反映したステージ番号を保持する。
    /// </summary>
    private int lastIndex = -1;

    /// <summary>
    /// この画面で開始するBGMを取得する。
    /// </summary>
    internal override string? Music => "menu";

    /// <summary>
    /// ステージ選択の共有情報を受け取る。
    /// </summary>
    /// <param name="services">画面の共有情報</param>
    internal StageSelectPage(FrontEndServices services) : base(services, "stages") {

    }
    /// <summary>
    /// ステージの項目と難易度を作る。
    /// </summary>
    internal override void Enter() {

        backgroundMask = Canvas.Rectangle("Mask");
        Canvas.Rectangle("Shade");
        Canvas.Text("Heading");
        for (int index = 0; index < Services.Catalog.Stages.Count; ++index) {

            StageDefinition stage = Services.Catalog.Stages[index];
            AddButton($"Stage.stage-{index}", () => {

                if (!stage.Available) {

                    return;

                }

                Services.Stage = stage;
                Services.Navigate(FrontEndPage.Elements);

            }).Caption = stage.Available ? stage.Name : "ComingSoon...";

        }
        // 風景を残した一つの情報枠へ、ステージ名と難易度の大小の差をつけて収める。
        details.Add(Canvas.Rectangle("Panel"));
        details.Add(Canvas.Rectangle("Rule"));
        stageTitle = Canvas.Text("StageName");
        difficultyLabel = Canvas.Text("DifficultyLabel");
        difficultyLabel.Color = new Vector4(1, 1, 1, 0.5f);
        difficulty = Canvas.Text("Difficulty");
        Canvas.Object("Records");
        foreach (ElementDefinition element in Services.Profile.Elements) {

            string row = "Record." + element.Id;
            records.Add((element, Canvas.Text(row + ".Name"), Canvas.Text(row + ".Time")));
            Canvas.Rectangle(row + ".NoDamage");

        }
        AddButton("Back", Back);
        Focus(Math.Max(0, Services.Catalog.Stages.IndexOf(Services.Stage)));
        Refresh();

    }
    /// <summary>
    /// 選択したステージの風景と難易度へ切り替える。
    /// </summary>
    /// <param name="input">このFrameの入力</param>
    /// <param name="deltaSeconds">実時間の経過秒数</param>
    internal override void Update(MenuInputFrame input, float deltaSeconds) {

        base.Update(input, deltaSeconds);
        Refresh();

    }
    /// <summary>
    /// 選択が変わった時だけ背景と難易度を反映する。
    /// </summary>
    private void Refresh() {

        if (SelectedIndex < 0 || SelectedIndex >= Services.Catalog.Stages.Count || lastIndex == SelectedIndex || difficulty is null) {

            return;

        }
        lastIndex = SelectedIndex;
        StageDefinition stage = Services.Catalog.Stages[SelectedIndex];
        difficulty.Text = stage.Available ? stage.Difficulty : string.Empty;
        difficulty.Color = AttributeRatings.Color(stage.Difficulty);
        if (difficultyLabel is not null && backgroundMask is not null) {

            difficultyLabel.Text = stage.Available ? "難易度" : string.Empty;
            if (stageTitle is not null) {

                stageTitle.Text = stage.Available ? stage.Name : string.Empty;
                stageTitle.FontSize = stage.Name.Length > 4 ? 36 : 46;

            }
            RefreshRecords(stage);
            for (int index = 0; index < details.Count; ++index) {

                details[index].Visible = stage.Available;
                if (index > 0) {

                    Vector4 tint = AttributeRatings.Color(stage.Difficulty);
                    details[index].Color = new Vector4(tint.X, tint.Y, tint.Z, 1);

                }

            }
            backgroundMask.Color = new Vector4(0, 0, 0, stage.Available ? 0 : 1);

        }
        Services.Router.Current?.GetComponents<BattlePreviewDirector>().SingleOrDefault()?.SetSequence(stage.Available ? stage.Preview : string.Empty);

    }
    /// <summary>
    /// 記録欄は親で一括切り替えし、表示する場合だけ各属性の記録を更新する。
    /// </summary>
    /// <param name="stage">現在選択しているステージ</param>
    private void RefreshRecords(StageDefinition stage) {

        bool showRecords = stage.Available && stage.Kind == "battle";
        Canvas.SetActive("Records", showRecords);
        if (!showRecords) {

            return;

        }
        foreach (var row in records) {

            StageClearRecord? record = Services.Records.Find(stage.Id, row.Element.Id);
            row.Name.Text = row.Element.DisplayName;
            row.Time.Text = record is null ? "--:--" : BattleTimeText.Format(record.Seconds);
            Canvas.SetActive("Record." + row.Element.Id + ".NoDamage", record?.NoDamage == true);

        }

    }

}

/// <summary>
/// 左に属性を縦に並べ、右半分に選択中の属性名・スキル・能力ランクを表示する。切り替え時は属性名と線がふわっと現れる。
/// </summary>
internal sealed class ElementSelectPage : MenuPage {

    /// <summary>
    /// 属性の表示順を保持する。
    /// </summary>
    private readonly List<ElementDefinition> elements;
    /// <summary>
    /// 一覧と右側パネルの位置・大きさ・色・時間の設定を保持する。
    /// </summary>
    private readonly ElementPanelLayout layout;
    /// <summary>
    /// 属性名の表示先を保持する。
    /// </summary>
    private TextRenderer? title;
    /// <summary>
    /// 短いスキル説明の表示先を保持する。
    /// </summary>
    private TextRenderer? skill;
    /// <summary>
    /// 選択中の属性のジャスト回避ボーナスを表示する文字を保持する。
    /// </summary>
    private TextRenderer? justDodge;
    /// <summary>
    /// 属性名の下の属性色の線を保持する。
    /// </summary>
    private SpriteRenderer? underline;
    /// <summary>
    /// 左の一覧の各行の属性色のひし形を保持する。行の番号と対応する。
    /// </summary>
    private readonly List<SpriteRenderer> diamonds = [];
    /// <summary>
    /// 左の一覧の各行の属性色（RGB）を保持する。ひし形の色に使う。
    /// </summary>
    private readonly List<Vector4> diamondColors = [];
    /// <summary>
    /// 左の一覧の各行の選択の強さ（0から1）を保持する。ひし形の大きさと不透明度を滑らかに変える。
    /// </summary>
    private readonly List<float> diamondFocus = [];
    /// <summary>
    /// Scene配置から取得したひし形の初期の辺長を保持する。
    /// </summary>
    private readonly List<float> diamondSizes = [];

    /// <summary>
    /// 能力ランクの文字の表示先を保持する。
    /// </summary>
    private readonly List<TextRenderer> ratings = [];
    /// <summary>
    /// 属性名の基準位置を保持する。現れる動きの基準にする。
    /// </summary>
    private Vector2 titleBase;
    /// <summary>
    /// 下線の基準位置を保持する。現れる動きの基準にする。
    /// </summary>
    private Vector2 underlineBase;
    /// <summary>
    /// 現在選択中の属性色（RGBA）を保持する。下線の色に使う。
    /// </summary>
    private Vector4 elementColor = Vector4.One;
    /// <summary>
    /// 最後に反映した選択番号を保持する。
    /// </summary>
    private int lastIndex = -1;
    /// <summary>
    /// 属性名と線が現れる進み具合（0から1）を保持する。
    /// </summary>
    private float reveal = 1.0f;

    /// <summary>
    /// この画面で開始するBGMを取得する。
    /// </summary>
    internal override string? Music => "menu";

    /// <summary>
    /// 属性の正本と表示設定から表示順を作る。
    /// </summary>
    /// <param name="services">画面の共有情報</param>
    internal ElementSelectPage(FrontEndServices services) : base(services, "elements") {

        elements = services.Profile.Elements.ToList();
        layout = services.Catalog.ElementPanel ?? throw new InvalidDataException("画面カタログにはelementPanelの設定が必要です。");

    }
    /// <summary>
    /// 左の属性一覧と、右側パネルの表示を作る。
    /// </summary>
    internal override void Enter() {

        Services.Router.Current?.GetComponents<BattlePreviewDirector>().SingleOrDefault()?.SetSequence(Services.Stage.Preview);
        Canvas.Rectangle("Shade");
        Canvas.Text("Heading");
        for (int index = 0; index < elements.Count; ++index) {

            ElementDefinition element = elements[index];
            ButtonUI view = AddButton("Element." + element.Id, () => {

                Services.Element = element;
                Services.Navigate(Services.Stage.Kind == "tutorial" ? FrontEndPage.Tutorial : FrontEndPage.Battle);

            });
            view.Caption = element.DisplayName;
            // 選択中の下線の色と文字の右ずらしは属性色と設定値で決める。下線は選択枠の幅いっぱいに伸びる。
            view.Accent = ElementColor(element);
            view.Indent = layout.RowIndent;
            // 行の左のひし形は属性色で染め、大きさと不透明度は選択に合わせて変える。
            diamondColors.Add(ElementColor(element));
            diamondFocus.Add(0.0f);
            SpriteRenderer diamond = Canvas.Rectangle("Diamond." + element.Id);
            diamonds.Add(diamond);
            diamondSizes.Add(diamond.Size.X);

        }
        AddButton("Back", Back);
        BuildPanel();
        Focus(Math.Max(0, elements.FindIndex(element => element.Id == Services.Element.Id)));
        Refresh();

    }
    /// <summary>
    /// 選択の変化を属性の詳細へ反映し、属性名と線を現れる動きで出す。ひし形は実時間で大きさと不透明度を変える。
    /// </summary>
    /// <param name="input">このFrameの入力</param>
    /// <param name="deltaSeconds">実時間の経過秒数</param>
    internal override void Update(MenuInputFrame input, float deltaSeconds) {

        base.Update(input, deltaSeconds);
        Refresh();
        UpdateDiamonds(deltaSeconds);
        if (reveal < 1.0f) {

            reveal = MathF.Min(1.0f, reveal + deltaSeconds / layout.RevealSeconds);

        }
        ApplyReveal();

    }
    /// <summary>
    /// 右側パネルの背景・罫線・属性名・線・説明・能力ランクの部品を作る。
    /// </summary>
    private void BuildPanel() {

        Canvas.Rectangle("Panel");
        Canvas.Rectangle("TopRule");
        Canvas.Rectangle("BottomRule");
        title = Canvas.Text("Title");
        titleBase = title.Position;
        underline = Canvas.Rectangle("Underline");
        underlineBase = underline.Position;
        Canvas.Text("SkillLabel");
        skill = Canvas.Text("Skill");
        Canvas.Text("JustDodgeLabel");
        justDodge = Canvas.Text("JustDodge");
        for (int index = 0; index < 5; ++index) {

            Canvas.Text($"Rating.{index}.Label");
            ratings.Add(Canvas.Text($"Rating.{index}.Value"));
            Canvas.Rectangle($"Rating.{index}.Rule");

        }

    }
    /// <summary>
    /// スキルと、現在の設定値を比較したランクを表示する。選択が変わった時だけ反映し、現れる動きを最初からやり直す。
    /// </summary>
    private void Refresh() {

        if (SelectedIndex < 0 || SelectedIndex >= elements.Count || lastIndex == SelectedIndex || title is null || skill is null) {

            return;

        }
        lastIndex = SelectedIndex;
        ElementDefinition element = elements[SelectedIndex];
        Services.Element = element;
        elementColor = ElementColor(element);
        title.Text = element.DisplayName;
        skill.Text = element.SkillDescription;
        if (justDodge is not null) {

            justDodge.Text = element.JustDodgeDescription;

        }
        string[] grades = [AttributeRatings.Relative(element.DamageScale, elements.Select(item => item.DamageScale)),
            AttributeRatings.Relative(element.Stamina, elements.Select(item => item.Stamina)),
            AttributeRatings.Relative(element.AttackSpeed, elements.Select(item => item.AttackSpeed)),
            AttributeRatings.Relative(element.ResolveAimRange(Services.Profile.Fairy.Reach),
            elements.Select(item => item.ResolveAimRange(Services.Profile.Fairy.Reach))), element.UsageDifficulty];
        for (int index = 0; index < grades.Length; ++index) {

            Vector4 gradeColor = AttributeRatings.Color(grades[index]);
            ratings[index].Text = grades[index];
            ratings[index].Color = gradeColor;

        }
        reveal = 0.0f;
        ApplyReveal();

    }
    /// <summary>
    /// 一覧の各行のひし形を、選択の強さに合わせて実時間で大きくし、不透明度を変える。選択中は大きく明るく、他は薄くする。
    /// </summary>
    /// <param name="deltaSeconds">実時間の経過秒数</param>
    private void UpdateDiamonds(float deltaSeconds) {

        float blend = GameMath.ExpBlend(14.0f, deltaSeconds);
        for (int index = 0; index < diamonds.Count; ++index) {

            float target = index == SelectedIndex ? 1.0f : 0.0f;
            diamondFocus[index] += (target - diamondFocus[index]) * blend;
            float focus = diamondFocus[index];
            float size = diamondSizes[index] + (layout.DotSelectedSize - diamondSizes[index]) * focus;
            // Sceneの中央ピボットを保ち、大きさだけ変える。
            float alpha = layout.UnselectedAlpha + (1.0f - layout.UnselectedAlpha) * focus;
            Vector4 color = diamondColors[index];
            diamonds[index].Size = new Vector2(size);
            diamonds[index].Color = new Vector4(color.X, color.Y, color.Z, alpha);

        }

    }
    /// <summary>
    /// 現れる進み具合に合わせて、属性名と線の不透明度と位置を決める。ひし形と能力ランクは切り替えた時点で表示する。
    /// </summary>
    private void ApplyReveal() {

        if (underline is null || title is null) {

            return;

        }
        // 下から上へ少し動きながら、不透明度を0から1へ上げる。
        Vector2 lift = new(0, layout.RevealRise * (1.0f - reveal));
        underline.Position = underlineBase + lift;
        underline.Color = new Vector4(elementColor.X, elementColor.Y, elementColor.Z, reveal * layout.UnderlineAlpha);
        title.Position = titleBase + lift;
        title.Color = new Vector4(1, 1, 1, reveal);

    }
    /// <summary>
    /// 属性の光の色をアルファ1のRGBAとして返す。
    /// </summary>
    /// <param name="element">色を取る属性</param>
    /// <returns>属性色</returns>
    private static Vector4 ElementColor(ElementDefinition element) => new(element.LightColor[0], element.LightColor[1],
        element.LightColor[2], 1.0f);
    /// <summary>
    /// ステージ選択へ戻る。
    /// </summary>
    protected override void Back() => Services.Navigate(FrontEndPage.Stages);

}
