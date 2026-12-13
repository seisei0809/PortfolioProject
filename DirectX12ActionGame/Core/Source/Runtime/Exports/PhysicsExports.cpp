#include "pch.h"

#include <Core/CoreAPI.h>

#include "ExportSupport.h"
#include "AssetPack.h"
#include "CoreBuildSettings.h"
#include "CoreRuntime.h"
#include "CoreUtilities.h"
#include "EffekseerSystem.h"
#include "Transform.h"
#include "InputManager.h"

/// <summary>
/// Physics Bodyの対象を生成する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="transform">物体を置く位置・向き・大きさ</param>
/// <param name="bodyData">Physics Bodyへ適用する設定Data</param>
/// <param name="outBodyHandle">生成したPhysics Body Handleを書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL PhysicsBody_Create(CoreHandle coreHandle, const CoreTransformData *transform,
                                        const CorePhysicsBodyData *bodyData, CorePhysicsBodyHandle *outBodyHandle) {

	if (transform == nullptr || bodyData == nullptr || outBodyHandle == nullptr) {

		SetLastError("PhysicsBodyのTransform、作成データ、ハンドルの出力先を正しく指定してください。");
		return CoreResult_InvalidArgument;

	}
	CoreRuntime *core = FindCore(coreHandle);
	if (core == nullptr) {

		SetLastError("Coreのハンドルが不正か、すでに破棄されています。");
		return CoreResult_InvalidHandle;

	}
	try {

		auto body = std::make_unique<PhysicsBodyHandleState>();
		body->core = core;
		body->id = core->Physics().CreatePhysicsBody(ToNativeTransform(*transform), *bodyData);
		PhysicsBodyHandleState *bodyPointer = body.get();
		{

			std::scoped_lock lock(g_handleMutex);
			g_physicsBodyHandles.insert(bodyPointer);

		}
		*outBodyHandle = body.release();
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		*outBodyHandle = nullptr;
		return TranslateCurrentException();

	}

}

/// <summary>
/// Physics Body Handleの所有Coreを検証してから指定Native操作を実行する。
/// </summary>
/// <param name="handle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="function">Core Handle検証後に実行するNative操作</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
template <typename Function> CoreResult InvokePhysicsBody(CorePhysicsBodyHandle handle, Function &&function) {

	return InvokeHandle(handle, g_physicsBodyHandles, "PhysicsBodyのハンドルが不正です。", std::forward<Function>(function));

}

/// <summary>
/// Physics BodyのTransformを設定する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="transform">新しい位置と向き</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL PhysicsBody_SetTransform(CorePhysicsBodyHandle bodyHandle, const CoreTransformData *transform) {

	if (transform == nullptr) {

		SetLastError("PhysicsBodyのTransformにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	const Transform nativeTransform = ToNativeTransform(*transform);
	return InvokePhysicsBody(bodyHandle, [&nativeTransform](CoreRuntime &core, std::uint64_t id) {

		core.Physics().SetPhysicsBodyTransform(id, nativeTransform);

	});

}

/// <summary>
/// Physics BodyのDataを設定する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="bodyData">Physics Bodyへ適用する設定Data</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL PhysicsBody_SetData(CorePhysicsBodyHandle bodyHandle, const CorePhysicsBodyData *bodyData) {

	if (bodyData == nullptr) {

		SetLastError("PhysicsBodyのデータにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	const CorePhysicsBodyData data = *bodyData;
	return InvokePhysicsBody(bodyHandle, [&data](CoreRuntime &core, std::uint64_t id) {

		core.Physics().SetPhysicsBodyData(id, data);

	});

}

/// <summary>
/// Physics BodyのEnabledを設定する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="enabled">有効にする場合はtrue</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL PhysicsBody_SetEnabled(CorePhysicsBodyHandle bodyHandle, int32_t enabled) {

	return InvokePhysicsBody(bodyHandle, [enabled](CoreRuntime &core, std::uint64_t id) {

		core.Physics().SetPhysicsBodyEnabled(id, enabled != 0);

	});

}

/// <summary>
/// Physics BodyのKinematic Targetを設定する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="transform">次のStepで向かう位置と向き</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL PhysicsBody_SetKinematicTarget(CorePhysicsBodyHandle bodyHandle,
                                                    const CoreTransformData *transform) {

	if (transform == nullptr) {

		SetLastError("PhysicsBodyのKinematicの移動先にはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	const Transform nativeTransform = ToNativeTransform(*transform);
	return InvokePhysicsBody(bodyHandle, [&nativeTransform](CoreRuntime &core, std::uint64_t id) {

		core.Physics().SetPhysicsBodyKinematicTarget(id, nativeTransform);

	});

}

/// <summary>
/// Physics BodyのDynamicを初期状態へ戻す。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="transform">戻す位置と向き</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL PhysicsBody_ResetDynamic(CorePhysicsBodyHandle bodyHandle, const CoreTransformData *transform) {

	if (transform == nullptr) {

		SetLastError("PhysicsBodyの復元先Transformにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	const Transform nativeTransform = ToNativeTransform(*transform);
	return InvokePhysicsBody(bodyHandle, [&nativeTransform](CoreRuntime &core, std::uint64_t id) {

		core.Physics().ResetDynamicPhysicsBody(id, nativeTransform);

	});

}

/// <summary>
/// Physics BodyのLinear Velocityを設定する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="x">X成分</param>
/// <param name="y">Y成分</param>
/// <param name="z">Z成分</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL PhysicsBody_SetLinearVelocity(CorePhysicsBodyHandle bodyHandle, float x, float y, float z) {

	if (!std::isfinite(x) || !std::isfinite(y) || !std::isfinite(z)) {

		SetLastError("PhysicsBodyの直線速度には有限値を指定してください。");
		return CoreResult_InvalidArgument;

	}
	const DirectX::XMFLOAT3 velocity = {x, y, z};
	return InvokePhysicsBody(bodyHandle, [&velocity](CoreRuntime &core, std::uint64_t id) {

		core.Physics().SetPhysicsBodyLinearVelocity(id, velocity);

	});

}

/// <summary>
/// Physics BodyのLinear Velocityを取得する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="outX">Xの取得結果を書き込む出力先</param>
/// <param name="outY">Yの取得結果を書き込む出力先</param>
/// <param name="outZ">Zの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL PhysicsBody_GetLinearVelocity(CorePhysicsBodyHandle bodyHandle, float *outX, float *outY,
                                                   float *outZ) {

	if (outX == nullptr || outY == nullptr || outZ == nullptr) {

		SetLastError("PhysicsBodyの直線速度の出力先にはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokePhysicsBody(bodyHandle, [outX, outY, outZ](CoreRuntime &core, std::uint64_t id) {

		const DirectX::XMFLOAT3 velocity = core.Physics().GetPhysicsBodyLinearVelocity(id);
		*outX = velocity.x;
		*outY = velocity.y;
		*outZ = velocity.z;

	});

}

/// <summary>
/// Physics BodyのImpulseを追加する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="x">X成分</param>
/// <param name="y">Y成分</param>
/// <param name="z">Z成分</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL PhysicsBody_AddImpulse(CorePhysicsBodyHandle bodyHandle, float x, float y, float z) {

	if (!std::isfinite(x) || !std::isfinite(y) || !std::isfinite(z)) {

		SetLastError("PhysicsBodyの衝撃には有限値を指定してください。");
		return CoreResult_InvalidArgument;

	}
	const DirectX::XMFLOAT3 impulse = {x, y, z};
	return InvokePhysicsBody(bodyHandle, [&impulse](CoreRuntime &core, std::uint64_t id) {

		core.Physics().AddPhysicsBodyImpulse(id, impulse);

	});

}

/// <summary>
/// Physics BodyのTransformを取得する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
/// <param name="outTransform">Transformの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL PhysicsBody_GetTransform(CorePhysicsBodyHandle bodyHandle, CoreTransformData *outTransform) {

	if (outTransform == nullptr) {

		SetLastError("PhysicsBodyのTransformの出力先にはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokePhysicsBody(bodyHandle, [outTransform](CoreRuntime &core, std::uint64_t id) {

		*outTransform = ToCoreTransform(core.Physics().GetPhysicsBodyTransform(id));

	});

}

/// <summary>
/// Triggerが相手の物体と重なっているかを調べる。
/// </summary>
/// <param name="triggerHandle">重なりだけを調べる判定の物体</param>
/// <param name="otherHandle">重なりを調べる相手の物体</param>
/// <param name="outOverlapping">Overlap中なら1を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL PhysicsBody_IsTriggerOverlapping(CorePhysicsBodyHandle triggerHandle,
                                                      CorePhysicsBodyHandle otherHandle, int32_t *outOverlapping) {

	if (outOverlapping == nullptr) {

		SetLastError("PhysicsBodyの重なり判定の出力先にはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	PhysicsBodyHandleState *trigger = FindPhysicsBodyHandle(triggerHandle);
	PhysicsBodyHandleState *other = FindPhysicsBodyHandle(otherHandle);
	if (trigger == nullptr || other == nullptr || trigger->core != other->core || FindCore(trigger->core) == nullptr) {

		SetLastError("重なり判定のPhysicsBodyは、同じ有効なCoreに属している必要があります。");
		return CoreResult_InvalidHandle;

	}
	try {

		*outOverlapping = trigger->core->Physics().IsPhysicsBodyTriggerOverlapping(trigger->id, other->id) ? 1 : 0;
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// Actorを作り直さず全寸法を更新する。
/// </summary>
/// <param name="bodyHandle">更新するBody</param>
/// <param name="x">X全寸法</param>
/// <param name="y">Y全寸法</param>
/// <param name="z">Z全寸法</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL PhysicsBody_SetSize(CorePhysicsBodyHandle bodyHandle, float x, float y, float z) {

	PhysicsBodyHandleState *body = FindPhysicsBodyHandle(bodyHandle);
	if (body == nullptr || FindCore(body->core) == nullptr) {

		SetLastError("大きさを変更する物理ボディのハンドルが無効です。");
		return CoreResult_InvalidHandle;

	}
	try {

		body->core->Physics().ResizePhysicsBody(body->id, {x, y, z});
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// Triggerを以前の中心から現在位置まで掃引する。
/// </summary>
/// <param name="triggerHandle">移動するTrigger</param>
/// <param name="otherHandle">検査するBody</param>
/// <param name="x">以前の中心X</param>
/// <param name="y">以前の中心Y</param>
/// <param name="z">以前の中心Z</param>
/// <param name="outFraction">最初の接触割合</param>
/// <param name="outHit">接触時は1</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL PhysicsBody_Sweep(CorePhysicsBodyHandle triggerHandle, CorePhysicsBodyHandle otherHandle, float x,
                                       float y, float z, float *outFraction, int32_t *outHit) {

	if (outFraction == nullptr || outHit == nullptr || !std::isfinite(x) || !std::isfinite(y) || !std::isfinite(z)) {

		SetLastError("スイープ判定には有限の座標とnull以外の出力先が必要です。");
		return CoreResult_InvalidArgument;

	}
	*outFraction = 1.0f;
	*outHit = 0;
	PhysicsBodyHandleState *a = FindPhysicsBodyHandle(triggerHandle);
	PhysicsBodyHandleState *b = FindPhysicsBodyHandle(otherHandle);
	if (a == nullptr || b == nullptr || a->core != b->core || FindCore(a->core) == nullptr) {

		SetLastError("スイープ判定の物体は、同じ有効なCoreに属している必要があります。");
		return CoreResult_InvalidHandle;

	}
	try {

		*outHit = a->core->Physics().SweepPhysicsBody(a->id, b->id, {x, y, z}, *outFraction) ? 1 : 0;
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// PhysX SceneへRaycastし、最も近いBlocking Hitを取得する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="raycastData">RayとCollision Filter設定</param>
/// <param name="outHit">Hit結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_PhysicsRaycast(CoreHandle coreHandle, const CorePhysicsRaycastData *raycastData,
                                         CorePhysicsRaycastHit *outHit) {

	if (raycastData == nullptr || outHit == nullptr) {

		SetLastError("物理レイ判定のデータと出力先にはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	const std::array<float, 7> finiteValues = {

	    raycastData->origin[0],    raycastData->origin[1],    raycastData->origin[2], raycastData->direction[0],
	    raycastData->direction[1], raycastData->direction[2], raycastData->distance};
	if (std::any_of(finiteValues.begin(), finiteValues.end(),
	                [](float value) {

		                return !std::isfinite(value);

	                }) ||
	    raycastData->distance <= 0.0f) {

		SetLastError("物理レイ判定のデータには有限値を、距離には正の値を指定してください。");
		return CoreResult_InvalidArgument;

	}

	CoreRuntime *core = FindCore(coreHandle);
	if (core == nullptr) {

		SetLastError("Coreのハンドルが不正です。");
		return CoreResult_InvalidHandle;

	}
	try {

		CorePhysicsRaycastHit hit{};
		// 当たったかはhit.hitにも入るので、戻り値は使わない。
		static_cast<void>(core->Physics().RaycastPhysics(*raycastData, hit));
		*outHit = hit;
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// カプセルの重なりを調べ、呼出側の配列へ解消方向を書き込む。
/// </summary>
/// <param name="coreHandle">問い合わせるCore</param>
/// <param name="query">カプセルと衝突条件</param>
/// <param name="hits">結果配列。容量0ではnullを指定できる</param>
/// <param name="capacity">結果配列の要素数</param>
/// <param name="outCount">必要な要素数の出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResult</returns>
CoreResult CORE_CALL Core_PhysicsCapsulePenetrations(CoreHandle coreHandle, const CorePhysicsCapsuleQuery *query,
	CorePhysicsPenetration *hits, std::uint32_t capacity, std::uint32_t *outCount) {

	if (query == nullptr || outCount == nullptr || (capacity != 0 && hits == nullptr)) {

		SetLastError("カプセルの検索条件と件数の出力先、および容量に合う結果配列を指定してください。");
		return CoreResult_InvalidArgument;

	}
	*outCount = 0;
	CoreRuntime *core = FindCore(coreHandle);
	if (core == nullptr) {

		SetLastError("Coreのハンドルが不正です。");
		return CoreResult_InvalidHandle;

	}
	try {

		*outCount = core->Physics().CapsulePenetrations(*query, {hits, capacity});
		ClearLastError();
		return CoreResult_Success;

	} catch (...) {

		return TranslateCurrentException();

	}

}

/// <summary>
/// Physics Bodyの対象を破棄する。
/// </summary>
/// <param name="bodyHandle">操作対象Physics BodyのOpaque Handle</param>
void CORE_CALL PhysicsBody_Destroy(CorePhysicsBodyHandle bodyHandle) {

	PhysicsBodyHandleState *body = static_cast<PhysicsBodyHandleState *>(bodyHandle);
	if (body == nullptr) {

		return;

	}
	{

		std::scoped_lock lock(g_handleMutex);
		if (g_physicsBodyHandles.erase(body) == 0) {

			return;

		}

	}
	if (FindCore(body->core) != nullptr) {

		try {

			body->core->Physics().DestroyPhysicsBody(body->id);

		} catch (...) {

		}

	}
	delete body;

}
