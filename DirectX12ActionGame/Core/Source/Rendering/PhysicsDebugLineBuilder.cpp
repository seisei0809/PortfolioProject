#include "pch.h"

#include "PhysicsDebugLineBuilder.h"
#include "ModelAnimation.h"

/// <summary>
/// 記録されたRayの線と、表示中なら形状の輪郭を頂点へ書き込む。
/// </summary>
/// <param name="physics">線と形状を取り出す物理世界</param>
/// <param name="shapesEnabled">形状の輪郭を表示するならtrue</param>
/// <param name="vertices">書き込み先の頂点の並び</param>
/// <param name="vertexCount">書き込み済みの頂点数</param>
/// <param name="capacity">書き込める頂点数の上限</param>
/// <returns>書き込んだ後の頂点数と、そのうち描画するDebug表示の範囲</returns>
PhysicsDebugVertices PhysicsDebugLineBuilder::Build(PhysicsSystem &physics, bool shapesEnabled, ParticleVertex *vertices,
                                                     UINT vertexCount, UINT capacity) {

	m_vertices = vertices;
	m_count = vertexCount;
	m_capacity = capacity;
	const UINT start = vertexCount;

	// 表示を切り替えた直後のFrameに残った線を先に消費する。描画するのは表示中だけ。
	physics.TakeDebugLines(m_lines);
	for (const PhysicsDebugLine &line : m_lines) {

		AppendLine(line.start, line.end, DirectX::XMMatrixIdentity(), line.color);

	}
	physics.SetDebugDrawEnabled(shapesEnabled);
	if (!shapesEnabled) {

		return {m_count, start, 0};

	}

	physics.GetDebugShapes(m_shapes);
	for (const PhysicsDebugShape &debugShape : m_shapes) {

		if (debugShape.shapeType == PhysicsShapeType::TriangleMesh) {

			AppendMesh(debugShape);

		} else if (debugShape.shapeType == PhysicsShapeType::Box) {

			AppendBox(debugShape);

		} else if (debugShape.shapeType == PhysicsShapeType::Capsule) {

			AppendCapsule(debugShape);

		} else {

			AppendRoundShape(debugShape);

		}

	}
	physics.TakeDebugLines(m_lines);
	for (const PhysicsDebugLine &line : m_lines) {

		AppendLine(line.start, line.end, DirectX::XMMatrixIdentity(), line.color);

	}
	return {m_count, start, m_count - start};

}

/// <summary>
/// 描画と同じMeshの三角形を、物理形状の倍率とTransformで線にする。
/// </summary>
/// <param name="shape">描画するMeshColliderの形状</param>
void PhysicsDebugLineBuilder::AppendMesh(const PhysicsDebugShape &shape) {

	if (shape.triangleMesh == nullptr) {

		return;

	}
	const auto &mesh = *shape.triangleMesh;
	const auto world = CreateWorldMatrix(shape.transform);
	const DirectX::XMFLOAT4 color = shape.isTrigger ? DirectX::XMFLOAT4{1, 1, 0, 1} : DirectX::XMFLOAT4{0, 1, 0, 1};
	for (size_t index = 0; index + 2 < mesh.indices.size(); index += 3) {

		const auto &a = mesh.positions[mesh.indices[index]];
		const auto &b = mesh.positions[mesh.indices[index + 1]];
		const auto &c = mesh.positions[mesh.indices[index + 2]];
		AppendLine(a, b, world, color);
		AppendLine(b, c, world, color);
		AppendLine(c, a, world, color);

	}

}

/// <summary>
/// 箱の12辺を線として加える。
/// </summary>
/// <param name="debugShape">1件のPhysics Debug Shape</param>
void PhysicsDebugLineBuilder::AppendBox(const PhysicsDebugShape &debugShape) {

	const DirectX::XMFLOAT3 half = debugShape.boxHalfExtents;
	const std::array<DirectX::XMFLOAT3, 8> corners = {{{-half.x, -half.y, -half.z},
	                                                   {half.x, -half.y, -half.z},
	                                                   {half.x, half.y, -half.z},
	                                                   {-half.x, half.y, -half.z},
	                                                   {-half.x, -half.y, half.z},
	                                                   {half.x, -half.y, half.z},
	                                                   {half.x, half.y, half.z},
	                                                   {-half.x, half.y, half.z}}};
	const std::array<std::array<UINT, 2>, 12> edges = {

	    {{0, 1}, {1, 5}, {5, 4}, {4, 0}, {3, 2}, {2, 6}, {6, 7}, {7, 3}, {0, 3}, {1, 2}, {5, 6}, {4, 7}}};

	const DirectX::XMMATRIX world = CreateWorldMatrix(debugShape.transform);
	const DirectX::XMFLOAT4 color = debugShape.isTrigger ? DirectX::XMFLOAT4{1.0f, 1.0f, 0.0f, 1.0f}
	                                                     : DirectX::XMFLOAT4{0.0f, 1.0f, 0.0f, 1.0f};
	for (const std::array<UINT, 2> &edge : edges) {

		AppendLine(corners[edge[0]], corners[edge[1]], world, color);

	}

}

/// <summary>
/// Capsuleの輪郭を線として加える。
/// </summary>
/// <param name="debugShape">1件のPhysics Debug Shape</param>
void PhysicsDebugLineBuilder::AppendCapsule(const PhysicsDebugShape &debugShape) {

	const float radius = debugShape.capsuleRadius;
	const float halfHeight = debugShape.capsuleHalfHeight;
	const float segmentCount = static_cast<float>(PhysicsDebugCurveSegmentCount);
	const DirectX::XMMATRIX world = CreateWorldMatrix(debugShape.transform);
	const DirectX::XMFLOAT4 color = debugShape.isTrigger ? DirectX::XMFLOAT4{1.0f, 1.0f, 0.0f, 1.0f}
	                                                     : DirectX::XMFLOAT4{0.0f, 1.0f, 0.0f, 1.0f};

	for (UINT segmentIndex = 0; segmentIndex < PhysicsDebugCurveSegmentCount; ++segmentIndex) {

		const float angleA = DirectX::XM_2PI * static_cast<float>(segmentIndex) / segmentCount;
		const float angleB = DirectX::XM_2PI * static_cast<float>(segmentIndex + 1) / segmentCount;

		AppendLine({std::cos(angleA) * radius, halfHeight, std::sin(angleA) * radius},
		                       {std::cos(angleB) * radius, halfHeight, std::sin(angleB) * radius}, world, color);
		AppendLine({std::cos(angleA) * radius, -halfHeight, std::sin(angleA) * radius},
		                       {std::cos(angleB) * radius, -halfHeight, std::sin(angleB) * radius}, world, color);

		const float arcAngleA = DirectX::XM_PI * static_cast<float>(segmentIndex) / segmentCount;
		const float arcAngleB = DirectX::XM_PI * static_cast<float>(segmentIndex + 1) / segmentCount;
		const float bottomArcAngleA = DirectX::XM_PI + arcAngleA;
		const float bottomArcAngleB = DirectX::XM_PI + arcAngleB;

		AppendLine({std::cos(arcAngleA) * radius, halfHeight + std::sin(arcAngleA) * radius, 0.0f},
		                       {std::cos(arcAngleB) * radius, halfHeight + std::sin(arcAngleB) * radius, 0.0f},
		                       world, color);
		AppendLine(
		    {std::cos(bottomArcAngleA) * radius, -halfHeight + std::sin(bottomArcAngleA) * radius, 0.0f},
		    {std::cos(bottomArcAngleB) * radius, -halfHeight + std::sin(bottomArcAngleB) * radius, 0.0f}, world,
		    color);
		AppendLine({0.0f, halfHeight + std::sin(arcAngleA) * radius, std::cos(arcAngleA) * radius},
		                       {0.0f, halfHeight + std::sin(arcAngleB) * radius, std::cos(arcAngleB) * radius},
		                       world, color);
		AppendLine(
		    {0.0f, -halfHeight + std::sin(bottomArcAngleA) * radius, std::cos(bottomArcAngleA) * radius},
		    {0.0f, -halfHeight + std::sin(bottomArcAngleB) * radius, std::cos(bottomArcAngleB) * radius}, world,
		    color);

	}

	AppendLine({radius, -halfHeight, 0.0f}, {radius, halfHeight, 0.0f}, world, color);
	AppendLine({-radius, -halfHeight, 0.0f}, {-radius, halfHeight, 0.0f}, world, color);
	AppendLine({0.0f, -halfHeight, radius}, {0.0f, halfHeight, radius}, world, color);
	AppendLine({0.0f, -halfHeight, -radius}, {0.0f, halfHeight, -radius}, world, color);

}

/// <summary>
/// SphereとCylinderの実際の外周を線で描く。
/// </summary>
/// <param name="shape">描画するShape</param>
void PhysicsDebugLineBuilder::AppendRoundShape(const PhysicsDebugShape &shape) {

	const bool sphere = shape.shapeType == PhysicsShapeType::Sphere;
	const float radius = shape.capsuleRadius;
	const float half = shape.capsuleHalfHeight;
	const auto world = CreateWorldMatrix(shape.transform);
	const DirectX::XMFLOAT4 color = shape.isTrigger ? DirectX::XMFLOAT4{1, 1, 0, 1} : DirectX::XMFLOAT4{0, 1, 0, 1};
	for (UINT index = 0; index < PhysicsDebugCurveSegmentCount; ++index) {

		const float a = DirectX::XM_2PI * static_cast<float>(index) / PhysicsDebugCurveSegmentCount;
		const float b = DirectX::XM_2PI * static_cast<float>(index + 1) / PhysicsDebugCurveSegmentCount;
		if (sphere) {

			AppendLine({radius * std::cos(a), 0, radius * std::sin(a)},
			                       {radius * std::cos(b), 0, radius * std::sin(b)}, world, color);
			AppendLine({radius * std::cos(a), radius * std::sin(a), 0},
			                       {radius * std::cos(b), radius * std::sin(b), 0}, world, color);
			AppendLine({0, radius * std::cos(a), radius * std::sin(a)},
			                       {0, radius * std::cos(b), radius * std::sin(b)}, world, color);

		} else {

			AppendLine({radius * std::cos(a), half, radius * std::sin(a)},
			                       {radius * std::cos(b), half, radius * std::sin(b)}, world, color);
			AppendLine({radius * std::cos(a), -half, radius * std::sin(a)},
			                       {radius * std::cos(b), -half, radius * std::sin(b)}, world, color);
			if (index % (PhysicsDebugCurveSegmentCount / 4) == 0) {

				AppendLine({radius * std::cos(a), -half, radius * std::sin(a)},
				                       {radius * std::cos(a), half, radius * std::sin(a)}, world, color);

			}

		}

	}

}

/// <summary>
/// 線を1本加える。
/// </summary>
/// <param name="localStart">補間開始Local Position</param>
/// <param name="localEnd">補間終了Local Position</param>
/// <param name="world">描画またはPhysicsへ適用するWorld Matrix</param>
/// <param name="color">RGBA Color 4成分</param>
void PhysicsDebugLineBuilder::AppendLine(const DirectX::XMFLOAT3 &localStart, const DirectX::XMFLOAT3 &localEnd,
                            const DirectX::XMMATRIX &world, const DirectX::XMFLOAT4 &color) {

	if (m_count + 2 > m_capacity) {

		return;

	}

	const DirectX::XMVECTOR start = DirectX::XMVector3TransformCoord(DirectX::XMLoadFloat3(&localStart), world);
	const DirectX::XMVECTOR end = DirectX::XMVector3TransformCoord(DirectX::XMLoadFloat3(&localEnd), world);
	const std::array<DirectX::XMVECTOR, 2> positions = {start, end};
	for (DirectX::XMVECTOR position : positions) {

		ParticleVertex &vertex = m_vertices[m_count];
		DirectX::XMFLOAT3 storedPosition;
		DirectX::XMStoreFloat3(&storedPosition, position);
		vertex.position[0] = storedPosition.x;
		vertex.position[1] = storedPosition.y;
		vertex.position[2] = storedPosition.z;
		vertex.color[0] = color.x;
		vertex.color[1] = color.y;
		vertex.color[2] = color.z;
		vertex.color[3] = color.w;
		vertex.texcoord[0] = 0.0f;
		vertex.texcoord[1] = 0.0f;
		++m_count;

	}

}
