# ECREVIA

妖精を操って戦う、3Dボスバトルアクションです。個人で制作しています。

既製のゲームエンジンは使っていません。
C++20 / DirectX12 で作ったエンジンの上で、C# のゲームが動きます。

| 項目 | 内容 |
|---|---|
| ジャンル | 3Dボスバトルアクション |
| 言語 | C++20 ／ C#（.NET 10）／ HLSL |
| グラフィックス | DirectX 12 |
| 主なライブラリ | PhysX、Assimp、Effekseer、OpenAL Soft、SDL3、Dear ImGui |
| 動作環境 | Windows 10 / 11（x64）、DirectX 12 対応のGPU |

## ゲームの内容

チュートリアルと3つのステージがあり、各ステージに1体ずつボスがいます。
ボスによって行動パターンが違うので、それぞれに合った戦い方で倒します。

| ステージ | ボス | 特徴 |
|---|---|---|
| 森林 | ヨトヴァルド | 見てから反応できる近接攻撃や、ジャンプで越える波など、操作の基本を覚えられるボス |
| 空中神殿 | ソルイグニス | 回る回廊の上を飛び回る竜。間合いや駆け引きが他のボスと大きく違う |
| 魔王城 | アンブラディス | 剣と素手の構え、第2形態、プレイヤーの覚醒と、演出の多い戦い |

プレイヤーは4つの属性から1つを選んで戦います。
属性によって攻撃の速さ・射程・スタミナ・スキルが変わります。
敵の攻撃をぎりぎりで避けるとジャスト回避になり、周りの時間がゆっくりになります。

## 見てほしいところ

最初に見てほしいファイルを、アクション・敵AI・演出・描画・開発用の機能に分けて並べました。
パスはすべてこのリポジトリのルートからの相対パスです。

### 全体の構成

- [DirectX12ActionGame/DirectX12ActionGame.slnx](DirectX12ActionGame/DirectX12ActionGame.slnx)
  - ソリューションです。下の4つのプロジェクトをまとめています。
- [DirectX12ActionGame/Core/](DirectX12ActionGame/Core/)
  - C++20 / DirectX12 のエンジン（描画・物理・音・入力・エフェクト）です。`Seisei3DActionCore.dll` になります。
  - [Include/Core/CoreAPI.h](DirectX12ActionGame/Core/Include/Core/CoreAPI.h) が C# との境界で、C言語の関数とPOD構造体だけを公開しています。
  - `Source/` がエンジン本体で、Rendering・Physics・Audio・Assets・Runtime/Exports（C APIの実装）など役割ごとに分けています。
- [DirectX12ActionGame/Main/](DirectX12ActionGame/Main/)
  - C# のゲームです。`ECREVIA.exe` になります。
  - `Source/Application/` が起動と画面の進行、`Source/Base/` が GameObject / Component・入力などの基盤です。
  - `Source/Component/` が GameObject に付ける部品、`Source/Logic/` が状態・設定・計算などの部品以外の処理です。
  - `Source/Native/` が DLL の呼び出しをまとめた層です。
  - `Assets/` がシーン・攻撃・ボス・属性のJSONと、ゲーム固有のシェーダーです。
- [DirectX12ActionGame/MainShaders/](DirectX12ActionGame/MainShaders/)
  - ゲーム側のHLSLをビルド時に .cso へコンパイルするだけのプロジェクトです。
- [DirectX12ActionGame/Tools/SceneComponentGenerator/](DirectX12ActionGame/Tools/SceneComponentGenerator/)
  - ビルド時に動くソースジェネレーターです。
  - `[SceneComponent]` 属性の付いたクラスから、シーンのJSONで使う部品の登録コードを生成します。
  - 名前の重複などはビルドエラーにし、起動時に全クラスを走査しません。
- [DirectX12ActionGame/CoreBindings.clangsharp](DirectX12ActionGame/CoreBindings.clangsharp) / [dotnet-tools.json](DirectX12ActionGame/dotnet-tools.json)
  - CoreAPI.h から C# の呼び出しコード（`NativeMethods.cs`）をビルド時に自動生成するための設定です。手書きしないので、C++とC#の宣言がずれません。

### アクション

- [Timeline/ActionTimeline.cs](DirectX12ActionGame/Main/Source/Logic/Gameplay/Timeline/ActionTimeline.cs)
  ・[Timeline/TimelineEventRegistry.cs](DirectX12ActionGame/Main/Source/Logic/Gameplay/Timeline/TimelineEventRegistry.cs)
  - 攻撃と回避を「時間区間（無敵・移動・中断）」と「時刻イベント（妖精の発射・音・カメラ）」のJSONで組み立てます。
  - イベントは type ごとのクラスを登録して読み分けるので、種類を足しても再生側は変わりません。
- [Player/JustDodge/](DirectX12ActionGame/Main/Source/Logic/Gameplay/Player/JustDodge/)
  - ジャスト回避の成立時の反応（時間の減速・画面効果・残像・床の波紋・属性ボーナス）を部品に分けて登録します。
  - 成立の判定は1か所で、反応を足しても判定は変わりません。
- [Character/Character.cs](DirectX12ActionGame/Main/Source/Component/Gameplay/Character/Character.cs)
  ・[Character/CharacterHitStop.cs](DirectX12ActionGame/Main/Source/Logic/Gameplay/Character/CharacterHitStop.cs)
  - 命中すると、攻撃側と被弾側のキャラクターの時計だけを止めます。
  - ゲーム全体は止めないので、周りのエフェクトやカメラは動いたまま攻撃の重みを出せます。
- [Character/GroundSupportQuery.cs](DirectX12ActionGame/Main/Source/Logic/Gameplay/Character/GroundSupportQuery.cs)
  ・[Character/GroundLandingSearch.cs](DirectX12ActionGame/Main/Source/Logic/Gameplay/Character/GroundLandingSearch.cs)
  - 足元へのレイキャストで床を調べ、回避や攻撃の踏み込みを崖の手前で止めます。
  - 演出の開始時に空中にいれば、縁から離れた最寄りの床へ下ろします。
- [Character/PlatformCarry.cs](DirectX12ActionGame/Main/Source/Logic/Gameplay/Character/PlatformCarry.cs)
  - 回る回廊に乗っている者を一緒に運び、跳んだ時は回転の速さを慣性として残します。
- [Character/CharacterCollisionMovement.cs](DirectX12ActionGame/Main/Source/Logic/Gameplay/Character/CharacterCollisionMovement.cs)
  - 足先とかかとのレイキャストで低い段差を見分け、大階段などを止まらずに上ります。
  - 当たり判定は段の上へすぐ移し、見た目だけを追従させて体が段に沈まないようにしています。
- [Time/WorldTime.cs](DirectX12ActionGame/Main/Source/Component/Gameplay/Time/WorldTime.cs)
  - 減速・時間停止をグループ単位で掛けます。
  - プレイヤーだけ通常の速さのまま、敵とエフェクトだけを遅くしたり止めたりできます。

### 敵AI

- [Boss/BossController.cs](DirectX12ActionGame/Main/Source/Component/Gameplay/Boss/BossController.cs)
  - 3体（4形態）のボスの共通の基底です。攻撃の選択・予兆・怯みとBreak・形態の区切りを持ちます。
  - 登場・QTE・とどめは、各ボスに付ける部品へ任せます。共通側は個別のボスの型を参照しないので、ボスを増やしても共通側を直さずに済みます。
- [DemonKing/DemonKingBossController.cs](DirectX12ActionGame/Main/Source/Component/Gameplay/Boss/DemonKing/DemonKingBossController.cs)
  ・[DemonKing/DemonGodBossController.cs](DirectX12ActionGame/Main/Source/Component/Gameplay/Boss/DemonKing/DemonGodBossController.cs)
  ・[DemonKing/DemonGodLocomotion.cs](DirectX12ActionGame/Main/Source/Logic/Gameplay/Boss/DemonKing/DemonGodLocomotion.cs)
  - 第1形態（王）を倒すと、勝利の構えに割り込んで覚醒し、第2形態（神）になります。
  - 神は歩かず、攻撃の合間に瞬間移動します。張り付かれるほど移りやすく、数回攻撃するまでは移らないので、攻撃の流れを見る余地を残しています。
- [Combat/BossActionSelector.cs](DirectX12ActionGame/Main/Source/Logic/Gameplay/Boss/Combat/BossActionSelector.cs)
  - 予約された大技、張り付き対策、間合い詰め、距離ごとの重み表、の順で次の攻撃を選びます。
  - 直前の技は選ばれにくくし、拘束されている間はその場で出せる技だけを選びます。
- [State/BossIdleState.cs](DirectX12ActionGame/Main/Source/Logic/Gameplay/Boss/State/BossIdleState.cs)
  ・[State/BossAttackState.cs](DirectX12ActionGame/Main/Source/Logic/Gameplay/Boss/State/BossAttackState.cs)
  - 攻撃の間の待機と、攻撃の実行です。
  - 周りを回られて選んだ技を始められない時は、今の距離と角度で出せる技へ選び直します。
- [Movement/BossLocomotion.cs](DirectX12ActionGame/Main/Source/Logic/Gameplay/Boss/Movement/BossLocomotion.cs)
  ・[Dragon/DragonFlightLocomotion.cs](DirectX12ActionGame/Main/Source/Logic/Gameplay/Boss/Dragon/DragonFlightLocomotion.cs)
  ・[Dragon/Movement/](DirectX12ActionGame/Main/Source/Logic/Gameplay/Boss/Dragon/Movement/)
  - 攻撃の位置へどう動くか（歩く・飛ぶ）を差し替えられる部品です。
  - 飛ぶボスは、ホバー・飛び移り・着地・地上戦・飛び立ちを段階ごとのクラスに分けています。
- [Movement/ResumableSegment.cs](DirectX12ActionGame/Main/Source/Logic/Gameplay/Boss/Movement/ResumableSegment.cs)
  - ブラックホールなどで動かされても、解けた後に今の位置から同じ終点・同じ到着時刻へ動き直します。
- [Combat/BossStrikeTracker.cs](DirectX12ActionGame/Main/Source/Logic/Gameplay/Boss/Combat/BossStrikeTracker.cs)
  - 床の予兆と当たり判定（PhysXのトリガー）を同じ形・高さで作り、見た予告どおりに避けられるようにしています。
- [Combat/BossProjectileTracker.cs](DirectX12ActionGame/Main/Source/Logic/Gameplay/Boss/Combat/BossProjectileTracker.cs)
  - 火球・闇の弾・飛ぶ斬撃などの飛び道具です。地形に当たると爆発し、柱の裏に隠れれば避けられます。

### 演出

- [Cinematic/BossCinematicPlayer.cs](DirectX12ActionGame/Main/Source/Logic/Gameplay/Boss/Cinematic/BossCinematicPlayer.cs)
  ・[Cinematic/Tracks/CinematicTrackRegistry.cs](DirectX12ActionGame/Main/Source/Logic/Gameplay/Boss/Cinematic/Tracks/CinematicTrackRegistry.cs)
  - 登場・形態の区切り・QTE・とどめの演出を、JSONの台本から再生します。
  - カメラ・キャラクターの移動とアニメーション・エフェクト・時間の伸縮・妖精の連射などを「トラック」に分け、種類ごとのクラスを登録して読み分けます。
- [DemonKing/AwakenBlade.cs](DirectX12ActionGame/Main/Source/Logic/Gameplay/Boss/DemonKing/AwakenBlade.cs)
  ・[Shaders/BladeSlashPixelShader.hlsl](DirectX12ActionGame/Main/Assets/Shaders/BladeSlashPixelShader.hlsl)
  - 覚醒したプレイヤーの光の刃です。振り下ろした瞬間に画面を白黒に反転して時間を止め、画面の切れ目に重なった敵を斬ります。
  - 見えた切れ目をそのまま当たり判定に使うので、見た目と判定がずれません。
- [Base/CinematicSkip.cs](DirectX12ActionGame/Main/Source/Base/CinematicSkip.cs)
  - 演出のスキップです。飛ばせる演出の間だけ案内を出し、早送りしながら単発の効果音を止めます。

### 描画

- [Pipeline/StandardRenderPipeline.cs](DirectX12ActionGame/Main/Source/Logic/Renderer/Pipeline/StandardRenderPipeline.cs)
  ・[Rendering/GameRenderPipeline.cs](DirectX12ActionGame/Main/Source/Logic/Gameplay/Rendering/GameRenderPipeline.cs)
  - UnityのSRPと同じ考え方で、1フレームの描く順番をC#で組みます。
  - エンジンの標準の手順（影→空→不透明→霧→半透明→Bloom→画面→UI）を、ゲームが区切りごとに差し替えます。
  - このゲームは小物→床・壁→デカール→人物の順に描き、途中の深度を柱の裏のシルエットとデカールに使います。
- [Pipeline/RenderContext.cs](DirectX12ActionGame/Main/Source/Logic/Renderer/Pipeline/RenderContext.cs)
  ・[Pipeline/RenderPassSequence.cpp](DirectX12ActionGame/Core/Source/Rendering/Pipeline/RenderPassSequence.cpp)
  - C#が並べたパスは、並びが変わった時だけCoreへ送ります。Coreは区間・順番・描画先を検証してから実行します。
  - Coreには描画先・Blit・別カメラ・ステンシルなどの汎用の命令だけを置き、ゲーム固有の処理は入れていません。
- [Rendering/ModelPassSet.cs](DirectX12ActionGame/Main/Source/Logic/Resource/Rendering/ModelPassSet.cs)
  ・[Layers/GameLayers.cs](DirectX12ActionGame/Main/Source/Logic/Utility/Layers/GameLayers.cs)
  - 1つのモデルに、本体とは別の「重ねて描くパス」（輪郭・隠れた所のシルエット・強調）を部品ごとに借りて足せます。
  - 物理の当たり判定と描画で同じレイヤーの表を使います。
- [Shaders/Outline.hlsli](DirectX12ActionGame/Main/Assets/Shaders/Outline.hlsli)
  ・[Effects/CharacterOutline.cs](DirectX12ActionGame/Main/Source/Component/Gameplay/Effects/CharacterOutline.cs)
  ・[Effects/OccludedSilhouette.cs](DirectX12ActionGame/Main/Source/Component/Gameplay/Effects/OccludedSilhouette.cs)
  - 覚醒したプレイヤーの光る輪郭と、柱などに隠れた人物を単色で見せるシルエットです。
  - 輪郭は画面上の距離で太さを決めて1回の描画で描くので、フードや耳の角でも途切れません。
- [Shadows/CascadedShadowMap.cpp](DirectX12ActionGame/Core/Source/Rendering/Shadows/CascadedShadowMap.cpp)
  ・[Shadows/DirectionalShadowProjection.cpp](DirectX12ActionGame/Core/Source/Rendering/Shadows/DirectionalShadowProjection.cpp)
  - 3段のカスケードシャドウです。影の位置を画素の幅にそろえて縁のちらつきを抑え、動かない物の影は再利用して変わった段だけを描き直します。
- [Models/InstanceVisibility.cpp](DirectX12ActionGame/Core/Source/Rendering/Models/InstanceVisibility.cpp)
  - 森の草木をGPUインスタンシングでまとめて描きます。
  - カメラと影の段ごとに見える個体の番号を連続した範囲にまとめ、範囲ごとに1回で描きます。
- [Decals/DecalRenderer.cpp](DirectX12ActionGame/Core/Source/Rendering/Decals/DecalRenderer.cpp)
  ・[Shaders/DecalPixelShader.hlsl](DirectX12ActionGame/Core/Shaders/DecalPixelShader.hlsl)
  - 深度から位置を復元し、攻撃の予兆や着弾の跡を地形に沿って床へ投影します。
- [Shaders/PhongLighting.hlsli](DirectX12ActionGame/Core/Shaders/PhongLighting.hlsli)
  - Phongと法線マップの共通の照明です。演出用のマテリアルも同じ照明を使います。
- [Shaders/JustDodgePixelShader.hlsl](DirectX12ActionGame/Main/Assets/Shaders/JustDodgePixelShader.hlsl)
  ・[Shaders/AfterimagePixelShader.hlsl](DirectX12ActionGame/Main/Assets/Shaders/AfterimagePixelShader.hlsl)
  - ジャスト回避の放射ブラーと色の加工、縁が光って横縞で消えていく残像です。

### 開発用の機能

- [Development/EditorSession.cs](DirectX12ActionGame/Main/Source/Logic/Gameplay/Development/EditorSession.cs)
  ・[Logic/Editor/](DirectX12ActionGame/Main/Source/Logic/Editor/)
  - ボスを呼び出して1技ずつ出させ、攻撃と演出を任意の時刻で止めて確認し、数値をその場で編集してJSONへ保存できる調整用のエディターです。
  - Visual Studio の構成で Editor を選んでビルドします（ゲームの Debug / Release には含みません）。
- [Diagnostics/BossAiPanel.cs](DirectX12ActionGame/Main/Source/Logic/Gameplay/Boss/Diagnostics/BossAiPanel.cs)
  - Debug版でF4を押すと、敵AIが次の攻撃を選ぶ時の候補と重みを表示します。
- [Diagnostics/CrashLog.cs](DirectX12ActionGame/Main/Source/Logic/Utility/Diagnostics/CrashLog.cs)
  ・[Platform/CrashReporter.cpp](DirectX12ActionGame/Core/Source/Platform/CrashReporter.cpp)
  - 続けられないエラーで落ちた時に、exeと同じフォルダーへ記録（crash-日時.txt）を残し、エラーのダイアログを出します。
  - C#側の例外はCrashLog、ネイティブ側の不正なメモリアクセスやabortはCrashReporterが受け取り、ネイティブ側はダンプ（.dmp）も書きます。

攻撃・属性・スキル・ボスの数値は [Main/Assets/Characters/](DirectX12ActionGame/Main/Assets/Characters/) と [Main/Assets/Timelines/](DirectX12ActionGame/Main/Assets/Timelines/) のJSONにあります。
読み込み時に検査して、間違ったデータでは起動しないようにしています。

## このリポジトリについて

公開しているのは、自分で書いたソースコード・シェーダー・JSON・プロジェクト設定です。

外部ライブラリ（PhysX・Assimp・Effekseer など）と、モデル・テクスチャ・音・フォントの素材は含めていません。
そのため、このリポジトリだけではビルドと実行はできません。

## ライセンス

自作のソースコードは [MIT License](LICENSE) です。
外部ライブラリと素材は、それぞれの配布元のライセンスに従います。
