#pragma once

#include "PhysicsTypes.h"

/// <summary>
/// Scene内でカプセルと重なる各接触面の解消方向を求める。
/// </summary>
/// <param name="scene">問い合わせ先の物理世界</param>
/// <param name="query">カプセルと衝突条件</param>
/// <param name="hits">結果の書き込み先。容量を超えた分も総数へ含める</param>
/// <returns>解消方向を求めた接触面の総数</returns>
[[nodiscard]] std::uint32_t QueryCapsulePenetrations(const physx::PxScene &scene,
    const CorePhysicsCapsuleQuery &query, std::span<CorePhysicsPenetration> hits);
