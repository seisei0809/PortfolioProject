#pragma once

#include "MeshTypes.h"

// Fileを使わない組み込みの形（箱・Capsule）のMeshを作る。
namespace ModelPrimitives {

/// <summary>
/// 一辺1mの箱のMeshを作る。
/// </summary>
/// <returns>箱のMesh Data</returns>
MeshData CreateCubeMeshData();
/// <summary>
/// 直径1m・高さ2mのCapsuleのMeshを作る。
/// </summary>
/// <returns>CapsuleのMesh Data</returns>
MeshData CreateCapsuleMeshData();

} // namespace ModelPrimitives
