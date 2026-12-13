#include "pch.h"

#include "ModelPrimitives.h"

namespace ModelPrimitives {

namespace {

/// <summary>
/// 箱の1頂点を、位置・法線・UVから作る。
/// </summary>
/// <param name="x">X成分</param>
/// <param name="y">Y成分</param>
/// <param name="z">Z成分</param>
/// <param name="normalX">頂点NormalのX成分</param>
/// <param name="normalY">頂点NormalのY成分</param>
/// <param name="normalZ">頂点NormalのZ成分</param>
/// <param name="tangentX">頂点TangentのX成分</param>
/// <param name="tangentY">頂点TangentのY成分</param>
/// <param name="tangentZ">頂点TangentのZ成分</param>
/// <param name="u">Texture UVのU成分</param>
/// <param name="v">Texture UVのV成分</param>
/// <returns>箱の頂点</returns>
Vertex CreateCubeVertex(float x, float y, float z, float normalX, float normalY, float normalZ, float tangentX,
                        float tangentY, float tangentZ, float u, float v) {

	Vertex vertex{};
	vertex.position[0] = x;
	vertex.position[1] = y;
	vertex.position[2] = z;
	vertex.color[0] = 1.0f;
	vertex.color[1] = 1.0f;
	vertex.color[2] = 1.0f;
	vertex.color[3] = 1.0f;
	vertex.normal[0] = normalX;
	vertex.normal[1] = normalY;
	vertex.normal[2] = normalZ;
	vertex.tangent[0] = tangentX;
	vertex.tangent[1] = tangentY;
	vertex.tangent[2] = tangentZ;
	vertex.tangent[3] = 1.0f;
	vertex.texcoord[0] = u;
	vertex.texcoord[1] = v;
	vertex.boneIndices[0] = 0;
	vertex.boneWeights[0] = 1.0f;

	return vertex;

}

/// <summary>
/// Capsuleの1頂点を、位置・法線・UVから作る。
/// </summary>
/// <param name="x">X成分</param>
/// <param name="y">Y成分</param>
/// <param name="z">Z成分</param>
/// <param name="normalX">頂点NormalのX成分</param>
/// <param name="normalY">頂点NormalのY成分</param>
/// <param name="normalZ">頂点NormalのZ成分</param>
/// <param name="tangentX">頂点TangentのX成分</param>
/// <param name="tangentZ">頂点TangentのZ成分</param>
/// <param name="u">Texture UVのU成分</param>
/// <param name="v">Texture UVのV成分</param>
/// <returns>Capsuleの頂点</returns>
Vertex CreateCapsuleVertex(float x, float y, float z, float normalX, float normalY, float normalZ, float tangentX,
                           float tangentZ, float u, float v) {

	Vertex vertex{};
	vertex.position[0] = x;
	vertex.position[1] = y;
	vertex.position[2] = z;
	vertex.color[0] = 1.0f;
	vertex.color[1] = 1.0f;
	vertex.color[2] = 1.0f;
	vertex.color[3] = 1.0f;
	vertex.normal[0] = normalX;
	vertex.normal[1] = normalY;
	vertex.normal[2] = normalZ;
	vertex.tangent[0] = tangentX;
	vertex.tangent[1] = 0.0f;
	vertex.tangent[2] = tangentZ;
	vertex.tangent[3] = 1.0f;
	vertex.texcoord[0] = u;
	vertex.texcoord[1] = v;
	vertex.boneIndices[0] = 0;
	vertex.boneWeights[0] = 1.0f;

	return vertex;

}

} // namespace

/// <summary>
/// 組み込みの箱のMeshを作る。
/// </summary>
/// <returns>箱のMesh Data</returns>
MeshData CreateCubeMeshData() {

	MeshData meshData;
	meshData.vertices = {CreateCubeVertex(-0.5f, 0.5f, -0.5f, 0.0f, 0.0f, -1.0f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f),
	                     CreateCubeVertex(0.5f, 0.5f, -0.5f, 0.0f, 0.0f, -1.0f, 1.0f, 0.0f, 0.0f, 1.0f, 0.0f),
	                     CreateCubeVertex(0.5f, -0.5f, -0.5f, 0.0f, 0.0f, -1.0f, 1.0f, 0.0f, 0.0f, 1.0f, 1.0f),
	                     CreateCubeVertex(-0.5f, -0.5f, -0.5f, 0.0f, 0.0f, -1.0f, 1.0f, 0.0f, 0.0f, 0.0f, 1.0f),

	                     CreateCubeVertex(0.5f, 0.5f, 0.5f, 0.0f, 0.0f, 1.0f, -1.0f, 0.0f, 0.0f, 0.0f, 0.0f),
	                     CreateCubeVertex(-0.5f, 0.5f, 0.5f, 0.0f, 0.0f, 1.0f, -1.0f, 0.0f, 0.0f, 1.0f, 0.0f),
	                     CreateCubeVertex(-0.5f, -0.5f, 0.5f, 0.0f, 0.0f, 1.0f, -1.0f, 0.0f, 0.0f, 1.0f, 1.0f),
	                     CreateCubeVertex(0.5f, -0.5f, 0.5f, 0.0f, 0.0f, 1.0f, -1.0f, 0.0f, 0.0f, 0.0f, 1.0f),

	                     CreateCubeVertex(-0.5f, 0.5f, 0.5f, -1.0f, 0.0f, 0.0f, 0.0f, 0.0f, -1.0f, 0.0f, 0.0f),
	                     CreateCubeVertex(-0.5f, 0.5f, -0.5f, -1.0f, 0.0f, 0.0f, 0.0f, 0.0f, -1.0f, 1.0f, 0.0f),
	                     CreateCubeVertex(-0.5f, -0.5f, -0.5f, -1.0f, 0.0f, 0.0f, 0.0f, 0.0f, -1.0f, 1.0f, 1.0f),
	                     CreateCubeVertex(-0.5f, -0.5f, 0.5f, -1.0f, 0.0f, 0.0f, 0.0f, 0.0f, -1.0f, 0.0f, 1.0f),

	                     CreateCubeVertex(0.5f, 0.5f, -0.5f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f, 1.0f, 0.0f, 0.0f),
	                     CreateCubeVertex(0.5f, 0.5f, 0.5f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f, 1.0f, 1.0f, 0.0f),
	                     CreateCubeVertex(0.5f, -0.5f, 0.5f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f, 1.0f, 1.0f, 1.0f),
	                     CreateCubeVertex(0.5f, -0.5f, -0.5f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f, 1.0f, 0.0f, 1.0f),

	                     CreateCubeVertex(-0.5f, 0.5f, 0.5f, 0.0f, 1.0f, 0.0f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f),
	                     CreateCubeVertex(0.5f, 0.5f, 0.5f, 0.0f, 1.0f, 0.0f, 1.0f, 0.0f, 0.0f, 1.0f, 0.0f),
	                     CreateCubeVertex(0.5f, 0.5f, -0.5f, 0.0f, 1.0f, 0.0f, 1.0f, 0.0f, 0.0f, 1.0f, 1.0f),
	                     CreateCubeVertex(-0.5f, 0.5f, -0.5f, 0.0f, 1.0f, 0.0f, 1.0f, 0.0f, 0.0f, 0.0f, 1.0f),

	                     CreateCubeVertex(-0.5f, -0.5f, -0.5f, 0.0f, -1.0f, 0.0f, 1.0f, 0.0f, 0.0f, 0.0f, 0.0f),
	                     CreateCubeVertex(0.5f, -0.5f, -0.5f, 0.0f, -1.0f, 0.0f, 1.0f, 0.0f, 0.0f, 1.0f, 0.0f),
	                     CreateCubeVertex(0.5f, -0.5f, 0.5f, 0.0f, -1.0f, 0.0f, 1.0f, 0.0f, 0.0f, 1.0f, 1.0f),
	                     CreateCubeVertex(-0.5f, -0.5f, 0.5f, 0.0f, -1.0f, 0.0f, 1.0f, 0.0f, 0.0f, 0.0f, 1.0f)};
	meshData.indices = {0,  1,  2,  0,  2,  3,  4,  5,  6,  4,  6,  7,  8,  9,  10, 8,  10, 11,
	                    12, 13, 14, 12, 14, 15, 16, 17, 18, 16, 18, 19, 20, 21, 22, 20, 22, 23};

	Material material;
	material.constants.diffuseColor[0] = 1.0f;
	material.constants.diffuseColor[1] = 1.0f;
	material.constants.diffuseColor[2] = 1.0f;
	material.constants.diffuseColor[3] = 1.0f;
	material.constants.ambientColor[0] = 0.25f;
	material.constants.ambientColor[1] = 0.25f;
	material.constants.ambientColor[2] = 0.25f;
	material.constants.ambientColor[3] = 1.0f;
	meshData.materials.push_back(material);

	SubMesh subMesh{};
	subMesh.startIndex = 0;
	subMesh.indexCount = static_cast<UINT>(meshData.indices.size());
	subMesh.materialIndex = 0;
	meshData.subMeshes.push_back(subMesh);
	meshData.boundsMinY = -0.5f;

	return meshData;

}

/// <summary>
/// 組み込みのCapsuleのMeshを作る。
/// </summary>
/// <returns>CapsuleのMesh Data</returns>
MeshData CreateCapsuleMeshData() {

	constexpr UINT CapsuleSliceCount = 24;
	constexpr float CapsuleRadius = 0.5f;
	constexpr UINT CapsuleHemisphereStackCount = 8;
	constexpr float CapsuleHalfHeight = 0.5f;
	constexpr UINT CapsuleRingCount = (CapsuleHemisphereStackCount + 1) * 2;

	MeshData meshData;
	meshData.vertices.reserve(static_cast<size_t>(CapsuleRingCount) * static_cast<size_t>(CapsuleSliceCount + 1));

	const auto appendRing = [&](float angle, float centerY, UINT ringIndex) {

		const float ringRadius = std::sin(angle) * CapsuleRadius;
		const float normalY = std::cos(angle);
		const float y = centerY + normalY * CapsuleRadius;
		const float v = static_cast<float>(ringIndex) / static_cast<float>(CapsuleRingCount - 1);

		for (UINT sliceIndex = 0; sliceIndex <= CapsuleSliceCount; ++sliceIndex) {

			const float u = static_cast<float>(sliceIndex) / static_cast<float>(CapsuleSliceCount);
			const float azimuth = u * DirectX::XM_2PI;
			const float azimuthCos = std::cos(azimuth);
			const float azimuthSin = std::sin(azimuth);
			const float normalRadius = std::sin(angle);

			meshData.vertices.push_back(CreateCapsuleVertex(azimuthCos * ringRadius, y, azimuthSin * ringRadius,
			                                                azimuthCos * normalRadius, normalY,
			                                                azimuthSin * normalRadius, -azimuthSin, azimuthCos, u, v));

		}

	};

	UINT ringIndex = 0;
	for (UINT stackIndex = 0; stackIndex <= CapsuleHemisphereStackCount; ++stackIndex) {

		const float stackT = static_cast<float>(stackIndex) / static_cast<float>(CapsuleHemisphereStackCount);
		appendRing(DirectX::XM_PIDIV2 * stackT, CapsuleHalfHeight, ringIndex);
		++ringIndex;

	}

	for (UINT stackIndex = 0; stackIndex <= CapsuleHemisphereStackCount; ++stackIndex) {

		const float stackT = static_cast<float>(stackIndex) / static_cast<float>(CapsuleHemisphereStackCount);
		appendRing(DirectX::XM_PIDIV2 + DirectX::XM_PIDIV2 * stackT, -CapsuleHalfHeight, ringIndex);
		++ringIndex;

	}

	for (UINT currentRing = 0; currentRing + 1 < CapsuleRingCount; ++currentRing) {

		const UINT currentRingStart = currentRing * (CapsuleSliceCount + 1);
		const UINT nextRingStart = (currentRing + 1) * (CapsuleSliceCount + 1);
		for (UINT sliceIndex = 0; sliceIndex < CapsuleSliceCount; ++sliceIndex) {

			const uint32_t topLeft = currentRingStart + sliceIndex;
			const uint32_t topRight = topLeft + 1;
			const uint32_t bottomLeft = nextRingStart + sliceIndex;
			const uint32_t bottomRight = bottomLeft + 1;

			meshData.indices.insert(meshData.indices.end(),
			                        {topLeft, topRight, bottomRight, topLeft, bottomRight, bottomLeft});

		}

	}

	Material material;
	meshData.materials.push_back(material);

	SubMesh subMesh{};
	subMesh.startIndex = 0;
	subMesh.indexCount = static_cast<UINT>(meshData.indices.size());
	subMesh.materialIndex = 0;
	meshData.subMeshes.push_back(subMesh);
	meshData.boundsMinY = -1.0f;

	return meshData;

}


} // namespace ModelPrimitives
