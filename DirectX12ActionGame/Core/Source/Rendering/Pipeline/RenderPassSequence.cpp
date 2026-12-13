#include "pch.h"

#include "RenderPassSequence.h"

namespace {

// パスを置ける区間
enum class RenderPassPhase {
	// 場面の前（影）
	BeforeScene,
	// 場面の区切りの間
	Scene,
	// 場面の後、画面の前（Bloom）
	BetweenSceneAndScreen,
	// 画面の区切りの間
	Screen,
	// 区切り自身
	Boundary,
	// 場面と画面のどちらの区切りの間にも置ける汎用の命令
	SceneOrScreen
};

// パスの種類ごとの名前と所属
struct RenderPassTraits {
	// 失敗理由に出す名前
	const char *name;
	// 置ける区間
	RenderPassPhase phase;
};

// CoreRenderPassTypeの番号の順の名前と所属
constexpr std::array<RenderPassTraits, RenderPassTypeCount> PassTraits = {{
    {"影", RenderPassPhase::BeforeScene},
    {"場面の開始", RenderPassPhase::Boundary},
    {"空", RenderPassPhase::Scene},
    {"不透明のModel", RenderPassPhase::Scene},
    {"レイヤーの深度の写し", RenderPassPhase::Scene},
    {"デカール", RenderPassPhase::SceneOrScreen},
    {"霧", RenderPassPhase::Scene},
    {"半透明のModel", RenderPassPhase::Scene},
    {"Effekseer", RenderPassPhase::Scene},
    {"粒子", RenderPassPhase::Scene},
    {"場面の終了", RenderPassPhase::Boundary},
    {"Bloom", RenderPassPhase::BetweenSceneAndScreen},
    {"画面の開始", RenderPassPhase::Boundary},
    {"場面の合成", RenderPassPhase::Screen},
    {"物理のDebug線", RenderPassPhase::Screen},
    {"SpriteとText", RenderPassPhase::Screen},
    {"Debug UI", RenderPassPhase::Screen},
    {"画面の終了", RenderPassPhase::Boundary},
    {"描画先の切り替え", RenderPassPhase::SceneOrScreen},
    {"全画面のMaterial", RenderPassPhase::SceneOrScreen},
    {"Modelの描き直し", RenderPassPhase::SceneOrScreen},
}};

/// <summary>
/// パスが置ける区間を返す。
/// </summary>
/// <param name="pass">調べるパス</param>
/// <returns>置ける区間</returns>
RenderPassPhase PhaseOf(const RenderPassCommand &pass) {

	return PassTraits[pass.type].phase;

}

/// <summary>
/// 何番目のどのパスが不正かを、失敗理由の文に組み立てる。
/// </summary>
/// <param name="index">並びの中の番号</param>
/// <param name="type">パスの種類</param>
/// <param name="reason">不正の理由</param>
/// <returns>例外の文</returns>
std::string PassError(std::uint32_t index, CoreRenderPassType type, const char *reason) {

	return "描画パイプラインの" + std::to_string(index) + "番目のパス（" + RenderPassSequence::Name(type) + "）は" +
	       reason;

}

} // namespace

/// <summary>
/// パスの並びを検証して置き換える。並びが不正なら例外を投げ、前の並びを保つ。
/// </summary>
/// <param name="passes">パスの並び</param>
/// <param name="count">パスの数</param>
/// <param name="maximumLayerDepths">レイヤーの深度のSlotの数</param>
void RenderPassSequence::Assign(const RenderPassCommand *passes, std::uint32_t count,
                                std::uint32_t maximumLayerDepths) {

	if (passes == nullptr || count == 0) {

		throw std::invalid_argument("描画パイプラインのパスを1つ以上指定してください。");

	}
	std::vector<RenderPassStep> steps;
	std::vector<std::uint32_t> stageLayers;
	steps.reserve(count);
	std::uint32_t layerDepthCount = 0;
	// 区切りを順に通るかを、今いる区間で追う。
	RenderPassPhase current = RenderPassPhase::BeforeScene;
	for (std::uint32_t index = 0; index < count; ++index) {

		const RenderPassCommand &pass = passes[index];
		if (static_cast<std::uint32_t>(pass.type) >= PassTraits.size()) {

			throw std::invalid_argument("描画パイプラインの" + std::to_string(index) + "番目のパスの種類が不正です。");

		}
		RenderPassStep step{};
		static_cast<RenderPassCommand &>(step) = pass;
		switch (pass.type) {

		case CoreRenderPass_BeginScene:
			if (current != RenderPassPhase::BeforeScene) {

				throw std::invalid_argument(PassError(index, pass.type, "1回だけ、影の後に置いてください。"));

			}
			current = RenderPassPhase::Scene;
			break;
		case CoreRenderPass_EndScene:
			if (current != RenderPassPhase::Scene) {

				throw std::invalid_argument(PassError(index, pass.type, "場面の開始の後に1回だけ置いてください。"));

			}
			current = RenderPassPhase::BetweenSceneAndScreen;
			break;
		case CoreRenderPass_BeginScreen:
			if (current != RenderPassPhase::BetweenSceneAndScreen) {

				throw std::invalid_argument(PassError(index, pass.type, "場面の終了の後に1回だけ置いてください。"));

			}
			current = RenderPassPhase::Screen;
			break;
		case CoreRenderPass_EndScreen:
			if (current != RenderPassPhase::Screen || index + 1 != count) {

				throw std::invalid_argument(PassError(index, pass.type, "画面の開始の後、並びの最後に置いてください。"));

			}
			current = RenderPassPhase::Boundary;
			break;
		default:
			if (PhaseOf(pass) == RenderPassPhase::SceneOrScreen) {

				if (current != RenderPassPhase::Scene && current != RenderPassPhase::Screen) {

					throw std::invalid_argument(PassError(index, pass.type, "場面か画面の区切りの間に置いてください。"));

				}

			} else if (PhaseOf(pass) != current) {

				throw std::invalid_argument(PassError(index, pass.type, "置ける区間の外にあります。"));

			}
			break;

		}
		const bool needsLayers = pass.type == CoreRenderPass_Shadows || pass.type == CoreRenderPass_OpaqueModels ||
		                         pass.type == CoreRenderPass_Decals || pass.type == CoreRenderPass_TransparentModels ||
		                         pass.type == CoreRenderPass_DrawRenderers;
		if (needsLayers && pass.argument == 0) {

			throw std::invalid_argument(PassError(index, pass.type, "描くレイヤーを1つ以上指定してください。"));

		}
		if (pass.type == CoreRenderPass_SetRenderTarget) {

			if ((pass.flags & ~(ClearColorFlag | ClearDepthFlag | ClearStencilFlag | 0xFF00u)) != 0) {

				throw std::invalid_argument(PassError(index, pass.type, "消す物の指定が不正です（bit0が色、bit1が深度、bit2がステンシル）。"));

			}
			for (std::uint32_t slot = 1; slot < pass.targets.size(); ++slot) {

				if (pass.targets[slot] != 0 && pass.targets[slot - 1] == 0) {

					throw std::invalid_argument(PassError(index, pass.type, "色の描画先は先頭から詰めて指定してください。"));

				}

			}
			if (pass.targets[0] == 0 && pass.depthTarget != 0) {

				throw std::invalid_argument(PassError(index, pass.type, "深度だけの描画先は指定できません。色の描画先も指定してください。"));

			}

		}
		if (pass.type == CoreRenderPass_Blit) {

			if (pass.material == 0) {

				throw std::invalid_argument(PassError(index, pass.type, "掛けるMaterialを指定してください。"));

			}
			if (pass.source != 0 && pass.source == pass.targets[0]) {

				throw std::invalid_argument(PassError(index, pass.type, "読む描画先と書く描画先に同じRenderTextureは指定できません。"));

			}

		}
		if (pass.type == CoreRenderPass_DrawRenderers) {

			if ((pass.flags & (DrawRenderersOpaqueFlag | DrawRenderersTransparentFlag)) == 0 || pass.flags > 7u) {

				throw std::invalid_argument(PassError(index, pass.type, "描く物（不透明・半透明）を1つ以上指定してください。"));

			}
			if (pass.camera > MaxRenderCameras) {

				throw std::invalid_argument(PassError(index, pass.type, "Cameraの番号が範囲外です。"));

			}

		}
		if (pass.type == CoreRenderPass_OpaqueModels) {

			if (pass.flags > OpaqueRemainingFlag) {

				throw std::invalid_argument(PassError(index, pass.type, "指定のビットが不正です。"));

			}
			// 残りを描くパスは段に数えず、それより前のレイヤー別のパスを段として深度を写せるようにする。
			if ((pass.flags & OpaqueRemainingFlag) == 0) {

				if (stageLayers.size() >= maximumLayerDepths) {

					throw std::invalid_argument(PassError(index, pass.type, "レイヤー別に分けられる数を超えています。"));

				}
				step.stage = static_cast<int>(stageLayers.size());
				stageLayers.push_back(pass.argument);

			}

		}
		if (pass.type == CoreRenderPass_CaptureLayerDepth) {

			if (pass.argument >= maximumLayerDepths) {

				throw std::invalid_argument(PassError(index, pass.type, "写す先のSlotが範囲外です。"));

			}
			layerDepthCount = std::max(layerDepthCount, pass.argument + 1);

		}
		steps.push_back(step);

	}
	if (current != RenderPassPhase::Boundary) {

		throw std::invalid_argument("描画パイプラインは場面の開始・終了と画面の開始・終了を順に含めてください。");

	}
	m_steps = std::move(steps);
	m_stageLayers = std::move(stageLayers);
	m_layerDepthCount = std::max(layerDepthCount, static_cast<std::uint32_t>(m_stageLayers.size()));
	m_assigned = true;

}

/// <summary>
/// パスの並びが設定済みかを返す。
/// </summary>
/// <returns>1度でも設定されていればtrue</returns>
bool RenderPassSequence::IsAssigned() const noexcept {

	return m_assigned;

}

/// <summary>
/// 検証済みのパスの並びを返す。
/// </summary>
/// <returns>実行する順のパス</returns>
const std::vector<RenderPassStep> &RenderPassSequence::Steps() const noexcept {

	return m_steps;

}

/// <summary>
/// 段ごとの不透明のパスが描くレイヤーを返す。
/// </summary>
/// <returns>段の順のレイヤー（ビットの組）</returns>
const std::vector<std::uint32_t> &RenderPassSequence::StageLayers() const noexcept {

	return m_stageLayers;

}

/// <summary>
/// 使うレイヤーの深度のSlotの数を返す。段の数と、写すSlotの番号の大きい方。
/// </summary>
/// <returns>Slotの数</returns>
std::uint32_t RenderPassSequence::LayerDepthCount() const noexcept {

	return m_layerDepthCount;

}

/// <summary>
/// 指定の種類のパスが並びに含まれるかを返す。
/// </summary>
/// <param name="type">パスの種類</param>
/// <returns>含まれていればtrue</returns>
bool RenderPassSequence::Contains(CoreRenderPassType type) const noexcept {

	return std::any_of(m_steps.begin(), m_steps.end(), [type](const RenderPassStep &step) { return step.type == type; });

}

/// <summary>
/// パスの種類の日本語名を返す。検証の失敗理由とDebug表示で使う。
/// </summary>
/// <param name="type">パスの種類</param>
/// <returns>名前</returns>
const char *RenderPassSequence::Name(CoreRenderPassType type) noexcept {

	const auto index = static_cast<std::uint32_t>(type);
	return index < PassTraits.size() ? PassTraits[index].name : "不明";

}

/// <summary>
/// ゲーム側が描画先や処理を指定する汎用の命令かを返す。
/// </summary>
/// <param name="type">パスの種類</param>
/// <returns>汎用の命令ならtrue</returns>
bool RenderPassSequence::IsGeneric(CoreRenderPassType type) noexcept {

	return type == CoreRenderPass_SetRenderTarget || type == CoreRenderPass_Blit || type == CoreRenderPass_DrawRenderers;

}
