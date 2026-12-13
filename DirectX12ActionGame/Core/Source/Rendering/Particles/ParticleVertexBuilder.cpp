#include "pch.h"

#include "ParticleVertexBuilder.h"

/// <summary>
/// 描画のまとまりを空にする。
/// </summary>
void ParticleVertexBuilder::Clear() {

	m_batches.clear();

}

/// <summary>
/// 粒の一覧から頂点を書き込み、描画のまとまりを作り直す。合成の異なる尾を先に、本体を後に書く。
/// </summary>
/// <param name="particles">描画する粒の一覧</param>
/// <param name="forward">Cameraの正面</param>
/// <param name="right">Cameraの右</param>
/// <param name="up">Cameraの上</param>
/// <param name="trailEnabled">尾を描くならtrue</param>
/// <param name="vertices">書き込み先の頂点の並び</param>
/// <param name="resolveTexture">TextureのPathから描画に使う番号を返す関数</param>
/// <param name="maximumVertexCount">書ける頂点の数。超える粒は描かない</param>
/// <returns>書き込んだ頂点数</returns>
UINT ParticleVertexBuilder::Build(const std::vector<ParticleDrawData> &particles, DirectX::XMVECTOR forward, DirectX::XMVECTOR right,
                                  DirectX::XMVECTOR up, bool trailEnabled, ParticleVertex *vertices,
                                  const std::function<UINT(const std::string &)> &resolveTexture,
                                  UINT maximumVertexCount) {

	m_batches.clear();
	m_vertices = vertices;
	m_count = 0;
	m_maximumCount = maximumVertexCount;
	const std::vector<ParticleDrawData> &drawParticles = particles;
	// 本体と合成が異なる尾だけ先に描き、本体の輪郭を後から光の帯で覆わない。
	for (int pass = 0; pass < 2; ++pass) {

		const bool trailPass = pass == 0;
		for (const ParticleDrawData &particle : drawParticles) {

			const bool separateTrail = particle.trailBlend != particle.blend;
			if (trailPass && !separateTrail) {

				continue;

			}
			const UINT textureIndex = resolveTexture(particle.texture);
			const UINT batchStartVertex = m_count;
			const bool drawTrail = trailPass || !separateTrail;

			if (drawTrail && trailEnabled && particle.trailEnabled && particle.trailSampleCount > 0) {

				const UINT trailSampleCount = std::min(particle.trailSampleCount, ParticleEffectTrailSampleCount);
				for (int trailIndex = static_cast<int>(trailSampleCount) - 1; trailIndex >= 0; --trailIndex) {

					const float fade = 1.0f - static_cast<float>(trailIndex) / static_cast<float>(trailSampleCount);
					const float alpha = ParticleTrailBaseAlpha + fade * ParticleTrailFadeAlphaScale;
					const float brightness = particle.trailBrightness * fade;
					const DirectX::XMFLOAT2 trailFade = Fade(particle.trailBlend, particle.opacity);
					const float size =
					    particle.trailSize * (ParticleTrailBaseSizeScale + fade * ParticleTrailFadeSizeScale);
					DirectX::XMFLOAT4 color{particle.baseColor.x * brightness * trailFade.x,
					                        particle.baseColor.y * brightness * trailFade.x,
					                        particle.baseColor.z * brightness * trailFade.x, alpha * trailFade.y};

					if (particle.trailRibbon) {

						const DirectX::XMFLOAT3 &newer =
						    trailIndex == 0 ? particle.position : particle.trailPositions[trailIndex - 1];
						AppendRibbon(
						    particle.trailPositions[trailIndex], newer, color, particle.trailSize * fade,
						    particle.trailSize * std::min(fade + 1.0f / static_cast<float>(trailSampleCount), 1.0f),
						    forward, right);

					} else {

						AppendQuad(particle.trailPositions[trailIndex], color, size, right, up);

					}

				}

			}

			if (!trailPass) {

				const DirectX::XMFLOAT2 headFade = Fade(particle.blend, particle.opacity);
				const float headBrightness = particle.headBrightness * headFade.x;
				DirectX::XMFLOAT4 headColor{particle.baseColor.x * headBrightness, particle.baseColor.y * headBrightness,
				                            particle.baseColor.z * headBrightness, 0.9f * headFade.y};
				AppendQuad(particle.position, headColor, particle.headSize, right, up);

			}

			AppendDrawBatch(textureIndex, batchStartVertex, trailPass ? particle.trailBlend : particle.blend);

		}

	}
	return m_count;

}

/// <summary>
/// 描画のまとまりを返す。
/// </summary>
/// <returns>Textureと合成ごとの頂点の範囲</returns>
const std::vector<ParticleDrawBatch> &ParticleVertexBuilder::Batches() const {

	return m_batches;

}

/// <summary>
/// 消えていく粒の薄め方を合成方法ごとに決める。加算は明るさを落とし、通常合成は不透明度を落とす。
/// 通常合成で明るさを落とすと、背景を隠したまま黒い粒になるため。
/// </summary>
/// <param name="blend">粒の合成方法</param>
/// <param name="opacity">消えていく割合（1で不透明）</param>
/// <returns>xが明るさ、yが不透明度に掛ける値</returns>
DirectX::XMFLOAT2 ParticleVertexBuilder::Fade(ParticleBlendMode blend, float opacity) {

	return blend == ParticleBlendMode::Alpha ? DirectX::XMFLOAT2{1.0f, opacity} : DirectX::XMFLOAT2{opacity, 1.0f};

}

/// <summary>
/// 連続する同じ描画設定の頂点をまとめ、合成を分けても不要なDraw Callを増やさない。
/// </summary>
/// <param name="textureIndex">使用するテクスチャ</param>
/// <param name="startVertex">今回追加した頂点の開始位置</param>
/// <param name="blend">今回の合成方法</param>
void ParticleVertexBuilder::AppendDrawBatch(UINT textureIndex, UINT startVertex, ParticleBlendMode blend) {

	const UINT count = m_count - startVertex;
	if (count == 0) {

		return;

	}
	const bool alpha = blend == ParticleBlendMode::Alpha;
	if (!m_batches.empty()) {

		ParticleDrawBatch &previous = m_batches.back();
		if (previous.textureIndex == textureIndex && previous.alpha == alpha &&
		    previous.startVertex + previous.vertexCount == startVertex) {

			previous.vertexCount += count;
			return;

		}

	}
	m_batches.push_back({textureIndex, startVertex, count, alpha});

}

/// <summary>
/// 隣接するTrail Sample間へCameraを向く帯の四角形を追加する。
/// </summary>
/// <param name="older">古いSampleのWorld位置</param>
/// <param name="newer">新しいSampleのWorld位置</param>
/// <param name="color">フェードを反映したRGBA</param>
/// <param name="olderWidth">古い端の半幅</param>
/// <param name="newerWidth">新しい端の半幅</param>
/// <param name="cameraForward">Cameraの前方向</param>
/// <param name="cameraRight">Cameraと平行な線に使う幅方向</param>
void ParticleVertexBuilder::AppendRibbon(const DirectX::XMFLOAT3 &older, const DirectX::XMFLOAT3 &newer,
                          const DirectX::XMFLOAT4 &color, float olderWidth, float newerWidth,
                          DirectX::FXMVECTOR cameraForward, DirectX::FXMVECTOR cameraRight) {

	if (m_count + 6 > m_maximumCount) {

		return;

	}
	const DirectX::XMVECTOR start = DirectX::XMLoadFloat3(&older);
	const DirectX::XMVECTOR end = DirectX::XMLoadFloat3(&newer);
	const DirectX::XMVECTOR tangent = DirectX::XMVectorSubtract(end, start);
	if (DirectX::XMVectorGetX(DirectX::XMVector3LengthSq(tangent)) < 1.0e-8f) {

		return;

	}
	// Cameraの視線と線分に直交する方向へ幅を持たせ、遠近の向きに依存しない帯にする。
	DirectX::XMVECTOR side = DirectX::XMVector3Cross(cameraForward, tangent);
	side = DirectX::XMVectorGetX(DirectX::XMVector3LengthSq(side)) < 1.0e-8f ? cameraRight
	                                                                         : DirectX::XMVector3Normalize(side);
	const DirectX::XMVECTOR startSide = DirectX::XMVectorScale(side, olderWidth);
	const DirectX::XMVECTOR endSide = DirectX::XMVectorScale(side, newerWidth);
	const std::array<DirectX::XMVECTOR, 4> corners = {

	    DirectX::XMVectorAdd(start, startSide), DirectX::XMVectorSubtract(start, startSide),
	    DirectX::XMVectorAdd(end, endSide), DirectX::XMVectorSubtract(end, endSide)};
	const std::array<UINT, 6> indices = {0, 2, 1, 1, 2, 3};
	// RibbonのUV.xを負にし、Pixel Shaderへ幅方向の減衰を指定する。
	const std::array<DirectX::XMFLOAT2, 4> texcoords = {DirectX::XMFLOAT2{-1, 0}, {-1, 1}, {-1, 0}, {-1, 1}};
	for (UINT index : indices) {

		ParticleVertex &vertex = m_vertices[m_count++];
		DirectX::XMFLOAT3 position;
		DirectX::XMStoreFloat3(&position, corners[index]);
		vertex.position[0] = position.x;
		vertex.position[1] = position.y;
		vertex.position[2] = position.z;
		vertex.color[0] = color.x;
		vertex.color[1] = color.y;
		vertex.color[2] = color.z;
		vertex.color[3] = color.w;
		vertex.texcoord[0] = texcoords[index].x;
		vertex.texcoord[1] = texcoords[index].y;

	}

}

/// <summary>
/// 粒1つを、Cameraへ向けた四角形の頂点として加える。
/// </summary>
/// <param name="center">四角形の中心のWorld位置</param>
/// <param name="color">RGBA Color 4成分</param>
/// <param name="size">四角形の一辺の長さ</param>
/// <param name="right">UI / Camera計算に使う右方向Vector</param>
/// <param name="up">四角形の上方向（Cameraの上方向）</param>
void ParticleVertexBuilder::AppendQuad(const DirectX::XMFLOAT3 &center, const DirectX::XMFLOAT4 &color, float size,
                        DirectX::XMVECTOR right, DirectX::XMVECTOR up) {

	const DirectX::XMVECTOR centerVector = DirectX::XMLoadFloat3(&center);
	const DirectX::XMVECTOR halfRight = DirectX::XMVectorScale(right, size);
	const DirectX::XMVECTOR halfUp = DirectX::XMVectorScale(up, size);

	const DirectX::XMVECTOR topLeft =
	    DirectX::XMVectorAdd(DirectX::XMVectorSubtract(centerVector, halfRight), halfUp);
	const DirectX::XMVECTOR topRight = DirectX::XMVectorAdd(DirectX::XMVectorAdd(centerVector, halfRight), halfUp);
	const DirectX::XMVECTOR bottomLeft =
	    DirectX::XMVectorSubtract(DirectX::XMVectorSubtract(centerVector, halfRight), halfUp);
	const DirectX::XMVECTOR bottomRight =
	    DirectX::XMVectorSubtract(DirectX::XMVectorAdd(centerVector, halfRight), halfUp);

	const std::array<DirectX::XMVECTOR, 6> positions = {topLeft,    topRight, bottomLeft,
	                                                    bottomLeft, topRight, bottomRight};

	if (m_count + static_cast<UINT>(positions.size()) > m_maximumCount) {

		return;

	}

	const std::array<DirectX::XMFLOAT2, 6> texcoords = {

	    {DirectX::XMFLOAT2{0.0f, 0.0f}, DirectX::XMFLOAT2{1.0f, 0.0f}, DirectX::XMFLOAT2{0.0f, 1.0f},
	     DirectX::XMFLOAT2{0.0f, 1.0f}, DirectX::XMFLOAT2{1.0f, 0.0f}, DirectX::XMFLOAT2{1.0f, 1.0f}}};

	for (size_t vertexIndex = 0; vertexIndex < positions.size(); ++vertexIndex) {

		ParticleVertex &vertex = m_vertices[m_count];
		DirectX::XMFLOAT3 storedPosition{};
		DirectX::XMStoreFloat3(&storedPosition, positions[vertexIndex]);
		vertex.position[0] = storedPosition.x;
		vertex.position[1] = storedPosition.y;
		vertex.position[2] = storedPosition.z;
		vertex.color[0] = color.x;
		vertex.color[1] = color.y;
		vertex.color[2] = color.z;
		vertex.color[3] = color.w;
		vertex.texcoord[0] = texcoords[vertexIndex].x;
		vertex.texcoord[1] = texcoords[vertexIndex].y;
		++m_count;

	}

}
