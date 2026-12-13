#include "pch.h"

#include "Renderer.h"
#include "RuntimeTable.h"

/// <summary>
/// 明るい所の抜き出し・横と縦のぼかしを描く。
/// </summary>
void D3D12Renderer::DrawBloomPass() {

	MaterialConstants fullscreenConstants{};
	fullscreenConstants.diffuseColor[0] = m_bloomThreshold;
	fullscreenConstants.diffuseColor[1] = m_bloomKnee;

	DrawPostEffectPass(m_bloomExtract.texture.Get(), m_bloomExtract.rtv,
	                   m_pipelineStateManager.GetBloomExtractPipelineState(), m_sceneColor.srv, {},
	                   fullscreenConstants);

	fullscreenConstants = {};
	fullscreenConstants.diffuseColor[0] = 1.0f / static_cast<float>(m_clientWidth);
	fullscreenConstants.diffuseColor[1] = 1.0f / static_cast<float>(m_clientHeight);
	fullscreenConstants.diffuseColor[2] = m_bloomBlurScale;
	fullscreenConstants.diffuseColor[3] = 0.0f;

	DrawPostEffectPass(m_bloomHorizontalBlur.texture.Get(), m_bloomHorizontalBlur.rtv,
	                   m_pipelineStateManager.GetBloomBlurPipelineState(), m_bloomExtract.srv, {},
	                   fullscreenConstants);

	fullscreenConstants.diffuseColor[2] = 0.0f;
	fullscreenConstants.diffuseColor[3] = m_bloomBlurScale;

	DrawPostEffectPass(m_bloomVerticalBlur.texture.Get(), m_bloomVerticalBlur.rtv,
	                   m_pipelineStateManager.GetBloomBlurPipelineState(), m_bloomHorizontalBlur.srv, {},
	                   fullscreenConstants);

}

/// <summary>
/// 1つの全画面効果を、描画先へ描く。
/// </summary>
/// <param name="renderTarget">Resource Barrier対象のRender Target</param>
/// <param name="rtvHandle">描き込む先のRender Target View</param>
/// <param name="pipelineState">DrawでBindするPipeline State Object</param>
/// <param name="sourceSrvHandle">読む元のTextureのView</param>
/// <param name="secondSourceSrvHandle">2つ目に読む元のTextureのView</param>
/// <param name="fullscreenConstants">Fullscreen Passへ渡すRoot Constant値</param>
void D3D12Renderer::DrawPostEffectPass(ID3D12Resource *renderTarget, D3D12_CPU_DESCRIPTOR_HANDLE rtvHandle,
                        ID3D12PipelineState *pipelineState, D3D12_GPU_DESCRIPTOR_HANDLE sourceSrvHandle,
                        D3D12_GPU_DESCRIPTOR_HANDLE secondSourceSrvHandle,
                        const MaterialConstants &fullscreenConstants) {

	TransitionResource(renderTarget, D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE,
	                   D3D12_RESOURCE_STATE_RENDER_TARGET);

	const float clearColor[] = {0.0f, 0.0f, 0.0f, 1.0f};
	m_commandList->OMSetRenderTargets(1, &rtvHandle, FALSE, nullptr);
	m_commandList->ClearRenderTargetView(rtvHandle, clearColor, 0, nullptr);
	m_commandList->SetPipelineState(pipelineState);
	m_commandList->SetGraphicsRootDescriptorTable(1, sourceSrvHandle);
	if (secondSourceSrvHandle.ptr != 0) {

		m_commandList->SetGraphicsRootDescriptorTable(2, secondSourceSrvHandle);

	}
	m_materialConstants.Bind(m_commandList.Get(), fullscreenConstants);
	DrawFullscreenQuad();

	TransitionResource(renderTarget, D3D12_RESOURCE_STATE_RENDER_TARGET,
	                   D3D12_RESOURCE_STATE_PIXEL_SHADER_RESOURCE);

}

/// <summary>
/// 画面全体を覆う三角形を描く。
/// </summary>
/// <param name="scissor">部分描画の矩形。nullは描画範囲の全体</param>
/// <param name="viewport">描画範囲。nullは画面全体</param>
void D3D12Renderer::DrawFullscreenQuad(const D3D12_RECT *scissor, const D3D12_VIEWPORT *viewport) {

	m_commandList->IASetVertexBuffers(0, 0, nullptr);
	m_commandList->IASetIndexBuffer(nullptr);
	m_commandList->IASetPrimitiveTopology(D3D_PRIMITIVE_TOPOLOGY_TRIANGLELIST);
	const D3D12_VIEWPORT &area = viewport != nullptr ? *viewport : m_viewport;
	const D3D12_RECT whole{0, 0, static_cast<LONG>(area.Width), static_cast<LONG>(area.Height)};
	m_commandList->RSSetViewports(1, &area);
	m_commandList->RSSetScissorRects(1, scissor != nullptr ? scissor : (viewport != nullptr ? &whole : &m_scissorRect));
	m_commandList->DrawInstanced(6, 1, 0, 0);

}
