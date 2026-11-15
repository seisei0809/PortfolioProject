#pragma once

#include "PhysicsSystem.h"
#include "RendererResources.h"

/// <summary>
/// 頂点へ書き込んだ結果。
/// </summary>
struct PhysicsDebugVertices {

	// 書き込んだ後の頂点数を保持する。
	UINT vertexCount = 0;
	// 描画するDebug表示の最初の頂点を保持する。
	UINT debugStartVertex = 0;
	// 描画するDebug表示の頂点数を保持する。表示していない時は0。
	UINT debugVertexCount = 0;

};

/// <summary>
/// 物理世界のDebug形状と、記録されたRayの線を、粒子の頂点Bufferへ線の頂点として書き込む。
/// </summary>
class PhysicsDebugLineBuilder final {
public:
	/// <summary>
	/// 記録されたRayの線と、表示中なら形状の輪郭を頂点へ書き込む。
	/// </summary>
	/// <param name="physics">線と形状を取り出す物理世界</param>
	/// <param name="shapesEnabled">形状の輪郭を表示するならtrue</param>
	/// <param name="vertices">書き込み先の頂点の並び</param>
	/// <param name="vertexCount">書き込み済みの頂点数</param>
	/// <param name="capacity">書き込める頂点数の上限</param>
	/// <returns>書き込んだ後の頂点数と、そのうち描画するDebug表示の範囲</returns>
	PhysicsDebugVertices Build(PhysicsSystem &physics, bool shapesEnabled, ParticleVertex *vertices, UINT vertexCount, UINT capacity);

private:
	/// <summary>
	/// 描画と同じMeshの三角形を、物理形状の倍率とTransformで線にする。
	/// </summary>
	/// <param name="shape">描画するMeshColliderの形状</param>
	void AppendMesh(const PhysicsDebugShape &shape);
	/// <summary>
	/// 箱の12辺を線として加える。
	/// </summary>
	/// <param name="debugShape">1件のPhysics Debug Shape</param>
	void AppendBox(const PhysicsDebugShape &debugShape);
	/// <summary>
	/// Capsuleの輪郭を線として加える。
	/// </summary>
	/// <param name="debugShape">1件のPhysics Debug Shape</param>
	void AppendCapsule(const PhysicsDebugShape &debugShape);
	/// <summary>
	/// SphereとCylinderの実際の外周を線で描く。
	/// </summary>
	/// <param name="shape">描画するShape</param>
	void AppendRoundShape(const PhysicsDebugShape &shape);
	/// <summary>
	/// 線を1本加える。
	/// </summary>
	/// <param name="localStart">補間開始Local Position</param>
	/// <param name="localEnd">補間終了Local Position</param>
	/// <param name="world">描画またはPhysicsへ適用するWorld Matrix</param>
	/// <param name="color">RGBA Color 4成分</param>
	void AppendLine(const DirectX::XMFLOAT3 &localStart, const DirectX::XMFLOAT3 &localEnd,
	                            const DirectX::XMMATRIX &world, const DirectX::XMFLOAT4 &color);

	// 物理世界から取り出した形状を、Frameをまたいで再利用して保持する。
	std::vector<PhysicsDebugShape> m_shapes;
	// 物理世界から取り出した線を、Frameをまたいで再利用して保持する。
	std::vector<PhysicsDebugLine> m_lines;
	// Build中の書き込み先を保持する。
	ParticleVertex *m_vertices = nullptr;
	// Build中の書き込み済みの頂点数を保持する。
	UINT m_count = 0;
	// Build中の書き込める頂点数の上限を保持する。
	UINT m_capacity = 0;

};
