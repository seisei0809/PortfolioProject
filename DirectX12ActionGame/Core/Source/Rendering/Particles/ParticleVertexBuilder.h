#pragma once

#include "ParticleEffectSystem.h"
#include "RendererResources.h"

/// <summary>
/// 自前Particleの本体（Cameraへ向けた板）と尾（板か帯）の頂点を書き込み、同じTextureと合成の続く頂点を1回の描画にまとめる。
/// </summary>
class ParticleVertexBuilder final {
public:
	/// <summary>
	/// 描画のまとまりを空にする。
	/// </summary>
	void Clear();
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
	UINT Build(const std::vector<ParticleDrawData> &particles, DirectX::XMVECTOR forward, DirectX::XMVECTOR right, DirectX::XMVECTOR up,
	           bool trailEnabled, ParticleVertex *vertices, const std::function<UINT(const std::string &)> &resolveTexture,
	           UINT maximumVertexCount);
	/// <summary>
	/// 描画のまとまりを返す。
	/// </summary>
	/// <returns>Textureと合成ごとの頂点の範囲</returns>
	const std::vector<ParticleDrawBatch> &Batches() const;

private:
	/// <summary>
	/// 消えていく粒の薄め方を合成方法ごとに決める。加算は明るさを落とし、通常合成は不透明度を落とす。
	/// 通常合成で明るさを落とすと、背景を隠したまま黒い粒になるため。
	/// </summary>
	/// <param name="blend">粒の合成方法</param>
	/// <param name="opacity">消えていく割合（1で不透明）</param>
	/// <returns>xが明るさ、yが不透明度に掛ける値</returns>
	static DirectX::XMFLOAT2 Fade(ParticleBlendMode blend, float opacity);
	/// <summary>
	/// 連続する同じ描画設定の頂点をまとめ、合成を分けても不要なDraw Callを増やさない。
	/// </summary>
	/// <param name="textureIndex">使用するテクスチャ</param>
	/// <param name="startVertex">今回追加した頂点の開始位置</param>
	/// <param name="blend">今回の合成方法</param>
	void AppendDrawBatch(UINT textureIndex, UINT startVertex, ParticleBlendMode blend);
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
	void AppendRibbon(const DirectX::XMFLOAT3 &older, const DirectX::XMFLOAT3 &newer,
	                          const DirectX::XMFLOAT4 &color, float olderWidth, float newerWidth,
	                          DirectX::FXMVECTOR cameraForward, DirectX::FXMVECTOR cameraRight);
	/// <summary>
	/// 粒1つを、Cameraへ向けた四角形の頂点として加える。
	/// </summary>
	/// <param name="center">四角形の中心のWorld位置</param>
	/// <param name="color">RGBA Color 4成分</param>
	/// <param name="size">四角形の一辺の長さ</param>
	/// <param name="right">UI / Camera計算に使う右方向Vector</param>
	/// <param name="up">四角形の上方向（Cameraの上方向）</param>
	void AppendQuad(const DirectX::XMFLOAT3 &center, const DirectX::XMFLOAT4 &color, float size,
	                        DirectX::XMVECTOR right, DirectX::XMVECTOR up);

	// Textureと合成ごとの頂点の範囲を保持する。
	std::vector<ParticleDrawBatch> m_batches;
	// Build中の書き込み先を保持する。
	ParticleVertex *m_vertices = nullptr;
	// Build中の書き込み済みの頂点数を保持する。
	UINT m_count = 0;
	// Build中に書ける頂点の数を保持する。
	UINT m_maximumCount = 0;

};
