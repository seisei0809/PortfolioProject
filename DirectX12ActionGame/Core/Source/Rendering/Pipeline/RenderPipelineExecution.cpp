#include "pch.h"

#include "Renderer.h"

namespace {

// パスを実行する関数の型
using RenderPassHandler = void (*)(D3D12Renderer &renderer, const RenderPassStep &step);

} // namespace

/// <summary>
/// ゲーム側が並べたパスを順に実行して1Frameを描く。
/// </summary>
void D3D12Renderer::ExecuteRenderPasses() {

	// CoreRenderPassTypeの番号の順の実行関数。新しいパスはenumと名前の表とここへ1行ずつ足す。
	static constexpr std::array<RenderPassHandler, RenderPassTypeCount> Handlers = {
	    [](D3D12Renderer &renderer, const RenderPassStep &step) {

		    renderer.m_shadowLayers = step.argument;
		    renderer.DrawShadowMapPass();

	    },
	    [](D3D12Renderer &renderer, const RenderPassStep &step) { renderer.RunBeginScenePass(step); },
	    [](D3D12Renderer &renderer, const RenderPassStep &step) { renderer.RunSkyPass(step); },
	    [](D3D12Renderer &renderer, const RenderPassStep &step) { renderer.RunOpaqueModelsPass(step); },
	    [](D3D12Renderer &renderer, const RenderPassStep &step) { renderer.CaptureLayerDepth(step.argument); },
	    [](D3D12Renderer &renderer, const RenderPassStep &step) { renderer.RunDecalsPass(step); },
	    [](D3D12Renderer &renderer, const RenderPassStep &) { renderer.DrawFogPass(); },
	    [](D3D12Renderer &renderer, const RenderPassStep &step) { renderer.RunTransparentModelsPass(step); },
	    [](D3D12Renderer &renderer, const RenderPassStep &) { renderer.DrawEffekseerPass(); },
	    [](D3D12Renderer &renderer, const RenderPassStep &) { renderer.DrawParticlePass(); },
	    [](D3D12Renderer &renderer, const RenderPassStep &step) { renderer.RunEndScenePass(step); },
	    [](D3D12Renderer &renderer, const RenderPassStep &) {

		    if (renderer.BloomActive()) {

			    renderer.DrawBloomPass();
			    renderer.m_bloomDrawn = true;

		    }

	    },
	    [](D3D12Renderer &renderer, const RenderPassStep &step) { renderer.RunBeginScreenPass(step); },
	    [](D3D12Renderer &renderer, const RenderPassStep &step) { renderer.RunComposeScenePass(step); },
	    [](D3D12Renderer &renderer, const RenderPassStep &) {

		    const D3D12_CPU_DESCRIPTOR_HANDLE target = renderer.GetCurrentBackBufferRtvHandle();
		    renderer.m_commandList->OMSetRenderTargets(1, &target, FALSE, nullptr);
		    renderer.DrawPhysicsDebugPass();

	    },
	    [](D3D12Renderer &renderer, const RenderPassStep &step) { renderer.RunSpritesPass(step); },
	    [](D3D12Renderer &renderer, const RenderPassStep &step) { renderer.RunDebugUiPass(step); },
	    [](D3D12Renderer &renderer, const RenderPassStep &step) { renderer.RunEndScreenPass(step); },
	    [](D3D12Renderer &renderer, const RenderPassStep &step) { renderer.RunSetRenderTargetPass(step); },
	    [](D3D12Renderer &renderer, const RenderPassStep &step) { renderer.RunBlitPass(step); },
	    [](D3D12Renderer &renderer, const RenderPassStep &step) { renderer.RunDrawRenderersPass(step); },
	};
	// 影の段の投影はModelの陰影が毎Frame読むため、影のパスを並べない手順でもここで結び付ける。
	m_materialConstants.BindData(m_commandList.Get(), &m_shadowFrame.constants, sizeof(m_shadowFrame.constants),
	                             12);
	m_bloomDrawn = false;
	m_genericTarget = {};
	m_genericTargetActive = false;
	m_scenePhase = false;
	m_drawCamera.reset();
	for (const RenderPassStep &step : m_renderPasses.Steps()) {

		// 汎用の命令の描画先は、次に標準のパスが来たら既定へ戻す。標準のパスは既定の描画先へ描く。
		if (m_genericTargetActive && !RenderPassSequence::IsGeneric(step.type)) {

			EndGenericRenderTarget();
			BindCurrentRenderTarget();

		}
		Handlers[step.type](*this, step);

	}

}

/// <summary>
/// HDRの場面の描画先と深度を消して描画先にする。
/// </summary>
/// <param name="step">実行するパス</param>
void D3D12Renderer::RunBeginScenePass(const RenderPassStep &) {

	m_scenePhase = true;
	TransitionResource(m_sceneColor.texture.Get(), D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
	                   D3D12_RESOURCE_STATE_RENDER_TARGET);
	D3D12_CPU_DESCRIPTOR_HANDLE dsvHandle = m_dsvHeap->GetCPUDescriptorHandleForHeapStart();
	BindCurrentRenderTarget();
	m_commandList->ClearRenderTargetView(m_sceneColor.rtv, m_clearColor.data(), 0, nullptr);

	// DepthBufferは前フレームの深度値が残るので、毎フレーム1.0でクリアする。ステンシルは0にする。
	// DirectX12では、1.0が一番奥、0.0が一番手前として扱われる。
	m_commandList->ClearDepthStencilView(dsvHandle, D3D12_CLEAR_FLAG_DEPTH | D3D12_CLEAR_FLAG_STENCIL, 1.0f, 0, 0,
	                                     nullptr);

}

/// <summary>
/// 空（Skybox）を場面へ描く。空の画像が無い環境では何もしない。
/// </summary>
/// <param name="step">実行するパス</param>
void D3D12Renderer::RunSkyPass(const RenderPassStep &) {

	if (m_skyboxTextureIndex == InvalidTextureIndex) {

		return;

	}
	// 空は深度を書かずに一番奥へ描き、後の面で覆われるようにする。
	D3D12_CPU_DESCRIPTOR_HANDLE dsvHandle = m_dsvHeap->GetCPUDescriptorHandleForHeapStart();
	m_commandList->OMSetRenderTargets(1, &m_sceneColor.rtv, FALSE, nullptr);
	m_commandList->SetPipelineState(m_environment.SkyPipeline());
	auto texture = m_srvHeap->GetGPUDescriptorHandleForHeapStart();
	texture.ptr += static_cast<UINT64>(m_skyboxTextureIndex) * m_srvDescriptorSize;
	m_commandList->SetGraphicsRootDescriptorTable(1, texture);
	const auto constants = m_environment.SkyConstants(m_camera, static_cast<float>(m_clientWidth) / m_clientHeight);
	m_materialConstants.Bind(m_commandList.Get(), constants);
	DrawFullscreenQuad();
	m_commandList->OMSetRenderTargets(1, &m_sceneColor.rtv, FALSE, &dsvHandle);

}

/// <summary>
/// パスの段に属する不透明のModelを描く。段の無いパスは、どの段にも入らない残りのModelを描く。
/// </summary>
/// <param name="step">実行するパス</param>
void D3D12Renderer::RunOpaqueModelsPass(const RenderPassStep &step) {

	m_commandList->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
	m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);
	m_commandList->IASetIndexBuffer(&m_indexBufferView);
	// 段のパスは段の仕組みで描く物を選ぶので全レイヤー、残りを描くパスは指定のレイヤーだけを描く。
	DrawModelPass(BlendMode::Opaque, step.stage, step.stage >= 0 ? AllRenderLayers : step.argument);

}

/// <summary>
/// 半透明・加算のModelを、奥から順に場面へ描く。
/// </summary>
/// <param name="step">実行するパス</param>
void D3D12Renderer::RunTransparentModelsPass(const RenderPassStep &step) {

	m_commandList->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
	m_commandList->IASetVertexBuffers(0, 1, &m_vertexBufferView);
	m_commandList->IASetIndexBuffer(&m_indexBufferView);
	DrawModelPass(BlendMode::Transparent, -1, step.argument);

}

/// <summary>
/// パスのレイヤーのデカールを、区間の既定の描画先（場面の色、画面ならBack Buffer）へ投影する。
/// </summary>
/// <param name="step">実行するパス</param>
void D3D12Renderer::RunDecalsPass(const RenderPassStep &step) {

	DrawDecalPass(step.argument, m_scenePhase ? m_sceneColor.rtv : GetCurrentBackBufferRtvHandle(), m_scenePhase);
	if (!m_scenePhase) {

		BindCurrentRenderTarget();

	}

}

/// <summary>
/// 場面の描画を終え、Bloomと合成で場面の色を読める状態にする。
/// </summary>
/// <param name="step">実行するパス</param>
void D3D12Renderer::RunEndScenePass(const RenderPassStep &) {

	EndGenericRenderTarget();
	m_scenePhase = false;
	TransitionResource(m_sceneColor.texture.Get(), D3D12_RESOURCE_STATE_RENDER_TARGET,
	                   D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);

}

/// <summary>
/// Back Bufferを消して描画先にする。
/// </summary>
/// <param name="step">実行するパス</param>
void D3D12Renderer::RunBeginScreenPass(const RenderPassStep &) {

	TransitionResource(m_renderTargets[m_frameIndex].Get(), D3D12_RESOURCE_STATE_PRESENT,
	                   D3D12_RESOURCE_STATE_RENDER_TARGET);
	D3D12_CPU_DESCRIPTOR_HANDLE rtvHandle = GetCurrentBackBufferRtvHandle();
	m_commandList->OMSetRenderTargets(1, &rtvHandle, FALSE, nullptr);
	m_commandList->ClearRenderTargetView(rtvHandle, m_clearColor.data(), 0, nullptr);
	BindCurrentRenderTarget();

}

/// <summary>
/// 場面の色にBloomを重ねて、描画先（無ければBack Buffer）へ描く。画面効果はゲーム側がこの後のBlitで重ねる。
/// </summary>
/// <param name="step">実行するパス</param>
void D3D12Renderer::RunComposeScenePass(const RenderPassStep &step) {

	RenderTextureResource *target = step.targets[0] != 0 ? FindRenderTexture(step.targets[0]) : nullptr;
	if (step.targets[0] != 0 && target == nullptr) {

		return;

	}
	RenderTargetLayout layout = ScreenTargetLayout();
	layout.depthFormat = DXGI_FORMAT_UNKNOWN;
	D3D12_CPU_DESCRIPTOR_HANDLE rtv = GetCurrentBackBufferRtvHandle();
	D3D12_VIEWPORT viewport = m_viewport;
	if (target != nullptr) {

		layout = LayoutOf(*target);
		layout.depthFormat = DXGI_FORMAT_UNKNOWN;
		rtv = target->rtvHeap->GetCPUDescriptorHandleForHeapStart();
		viewport = ViewportOf(*target);
		TransitionResource(target->color.Get(), D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
		                   D3D12_RESOURCE_STATE_RENDER_TARGET);

	}
	m_commandList->OMSetRenderTargets(1, &rtv, FALSE, nullptr);
	MaterialConstants constants{};
	m_commandList->SetPipelineState(ResolveComposePipelineState(m_bloomDrawn, layout));
	m_commandList->SetGraphicsRootDescriptorTable(1, m_sceneColor.srv);
	if (m_bloomDrawn) {

		constants.diffuseColor[0] = m_bloomStrength;
		m_commandList->SetGraphicsRootDescriptorTable(2, m_bloomVerticalBlur.srv);

	}
	m_materialConstants.Bind(m_commandList.Get(), constants);
	DrawFullscreenQuad(nullptr, &viewport);
	if (target != nullptr) {

		TransitionResource(target->color.Get(), D3D12_RESOURCE_STATE_RENDER_TARGET,
		                   D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);

	}
	BindCurrentRenderTarget();

}

/// <summary>
/// SpriteとTextを画面へ描く。
/// </summary>
/// <param name="step">実行するパス</param>
void D3D12Renderer::RunSpritesPass(const RenderPassStep &) {

	const D3D12_CPU_DESCRIPTOR_HANDLE rtvHandle = GetCurrentBackBufferRtvHandle();
	m_commandList->OMSetRenderTargets(1, &rtvHandle, FALSE, nullptr);
	m_spriteRenderer.Render(m_commandList.Get(), m_frameIndex, m_srvHeap.Get(),
	                        m_srvHeap->GetGPUDescriptorHandleForHeapStart(), m_srvDescriptorSize);

}

/// <summary>
/// Debug UIを表示中なら画面へ描く。
/// </summary>
/// <param name="step">実行するパス</param>
void D3D12Renderer::RunDebugUiPass(const RenderPassStep &) {

	if (m_debugUiEnabled) {

		const D3D12_CPU_DESCRIPTOR_HANDLE rtvHandle = GetCurrentBackBufferRtvHandle();
		m_commandList->OMSetRenderTargets(1, &rtvHandle, FALSE, nullptr);
		m_debugUi.Render(m_commandList.Get());

	}

}

/// <summary>
/// 画面の描画を終え、表示できる状態にする。
/// </summary>
/// <param name="step">実行するパス</param>
void D3D12Renderer::RunEndScreenPass(const RenderPassStep &) {

	EndGenericRenderTarget();
	TransitionResource(m_renderTargets[m_frameIndex].Get(), D3D12_RESOURCE_STATE_RENDER_TARGET,
	                   D3D12_RESOURCE_STATE_PRESENT);

}
