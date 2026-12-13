#pragma once

#include <Core/CoreAPI.h>

// 全てのレイヤー
constexpr std::uint32_t AllRenderLayers = 0xFFFFFFFFu;
// 不透明のModelのパスを段にせず、残りを描く指定
constexpr std::uint32_t OpaqueRemainingFlag = 1u;
// DrawRenderersで不透明を描く指定
constexpr std::uint32_t DrawRenderersOpaqueFlag = 1u;
// DrawRenderersで半透明・加算を描く指定
constexpr std::uint32_t DrawRenderersTransparentFlag = 2u;
// DrawRenderersでInstancingの配置も描く指定
constexpr std::uint32_t DrawRenderersInstancedFlag = 4u;
// SetRenderTargetで色を消す指定
constexpr std::uint32_t ClearColorFlag = 1u;
// SetRenderTargetで深度を消す指定
constexpr std::uint32_t ClearDepthFlag = 2u;
// SetRenderTargetでステンシルを消す指定。消す値はbit8〜15
constexpr std::uint32_t ClearStencilFlag = 4u;
// 場面以外から描けるCameraの数
constexpr std::uint32_t MaxRenderCameras = 8;

// パスの種類の数
constexpr std::uint32_t RenderPassTypeCount = 21;

/// <summary>
/// C APIのHandleを実行時IDへ直した1つのパス。
/// </summary>
struct RenderPassCommand {
	// パスの種類
	CoreRenderPassType type = CoreRenderPass_Shadows;
	// 種類ごとの引数
	std::uint32_t argument = 0;
	// 種類ごとの指定のビット
	std::uint32_t flags = 0;
	// DrawRenderersのCameraの番号。0なら場面のCamera
	std::uint32_t camera = 0;
	// 使うMaterialの実行時ID。使わなければ0
	std::uint64_t material = 0;
	// Blitが読む描画先の実行時ID。場面の色なら0
	std::uint64_t source = 0;
	// 描画先（色）の実行時ID。既定なら全て0
	std::array<std::uint64_t, 4> targets{};
	// 深度の描画先の実行時ID。0ならtargets[0]の深度
	std::uint64_t depthTarget = 0;
};

/// <summary>
/// 検証済みの1つのパスと、実行時に使う派生情報を保持する。
/// </summary>
struct RenderPassStep : RenderPassCommand {
	// 不透明のパスが描く段の番号。残りを描くパスと他の種類は-1
	int stage = -1;
};

/// <summary>
/// ゲーム側から受け取ったパスの並びを検証し、不透明の段とレイヤーの深度の数を導く。
/// 場面のパスは場面の区切りの間、画面のパスは画面の区切りの間にあるかを、パスの種類ごとの所属から調べる。
/// </summary>
class RenderPassSequence {
public:
	/// <summary>
	/// パスの並びを検証して置き換える。並びが不正なら例外を投げ、前の並びを保つ。
	/// </summary>
	/// <param name="passes">パスの並び</param>
	/// <param name="count">パスの数</param>
	/// <param name="maximumLayerDepths">レイヤーの深度のSlotの数</param>
	void Assign(const RenderPassCommand *passes, std::uint32_t count, std::uint32_t maximumLayerDepths);
	/// <summary>
	/// パスの並びが設定済みかを返す。
	/// </summary>
	/// <returns>1度でも設定されていればtrue</returns>
	[[nodiscard]] bool IsAssigned() const noexcept;
	/// <summary>
	/// 検証済みのパスの並びを返す。
	/// </summary>
	/// <returns>実行する順のパス</returns>
	[[nodiscard]] const std::vector<RenderPassStep> &Steps() const noexcept;
	/// <summary>
	/// 段ごとの不透明のパスが描くレイヤーを返す。
	/// </summary>
	/// <returns>段の順のレイヤー（ビットの組）</returns>
	[[nodiscard]] const std::vector<std::uint32_t> &StageLayers() const noexcept;
	/// <summary>
	/// 使うレイヤーの深度のSlotの数を返す。段の数と、写すSlotの番号の大きい方。
	/// </summary>
	/// <returns>Slotの数</returns>
	[[nodiscard]] std::uint32_t LayerDepthCount() const noexcept;
	/// <summary>
	/// 指定の種類のパスが並びに含まれるかを返す。
	/// </summary>
	/// <param name="type">パスの種類</param>
	/// <returns>含まれていればtrue</returns>
	[[nodiscard]] bool Contains(CoreRenderPassType type) const noexcept;
	/// <summary>
	/// パスの種類の日本語名を返す。検証の失敗理由とDebug表示で使う。
	/// </summary>
	/// <param name="type">パスの種類</param>
	/// <returns>名前</returns>
	[[nodiscard]] static const char *Name(CoreRenderPassType type) noexcept;
	/// <summary>
	/// ゲーム側が描画先や処理を指定する汎用の命令かを返す。
	/// </summary>
	/// <param name="type">パスの種類</param>
	/// <returns>汎用の命令ならtrue</returns>
	[[nodiscard]] static bool IsGeneric(CoreRenderPassType type) noexcept;

private:
	// 検証済みのパスの並び
	std::vector<RenderPassStep> m_steps;
	// 段ごとの不透明のパスが描くレイヤー
	std::vector<std::uint32_t> m_stageLayers;
	// 使うレイヤーの深度のSlotの数
	std::uint32_t m_layerDepthCount = 0;
	// 1度でも設定されたか
	bool m_assigned = false;
};
