#include "pch.h"

#include <Core/CoreAPI.h>

#include "ExportSupport.h"
#include "AssetPack.h"
#include "CoreBuildSettings.h"
#include "CoreRuntime.h"
#include "CoreUtilities.h"
#include "SceneTypes.h"

/// <summary>
/// CoreのCameraを設定する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="camera">描画とAudio Listenerへ反映するCamera Data</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_SetCamera(CoreHandle coreHandle, const CoreCameraData *camera) {

	if (camera == nullptr) {

		SetLastError("cameraにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [camera](CoreRuntime &core) {

		core.SetCamera(*camera);

	});

}

/// <summary>
/// Main Thread上で環境設定を検証し描画担当へ配送する。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="environment">SkyboxとFogの設定</param>
/// <returns>成功時はCoreResult_Success。</returns>
CoreResult CORE_CALL Core_SetEnvironment(CoreHandle coreHandle, const CoreEnvironmentData *environment) {

	if (environment == nullptr) {

		SetLastError("environmentにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [environment](CoreRuntime &core) {

		core.Rendering().SetEnvironment(*environment);

	});

}

/// <summary>
/// 呼出し元のMaterialを同じCoreのIDへ解決し、一覧を原子的に置き換える。
/// </summary>
/// <param name="coreHandle">描画先Core</param>
/// <param name="decals">呼出し中だけ参照する配列</param>
/// <param name="count">最大128件の要素数</param>
/// <returns>処理の成否</returns>
CoreResult CORE_CALL Core_SetDecals(CoreHandle coreHandle, const CoreDecalData *decals, uint32_t count) {

	if (count > 128 || (count > 0 && decals == nullptr)) {

		SetLastError("デカールの数は1個から128個とし、配列にはnullを指定しないでください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [decals, count](CoreRuntime &core) {

		std::vector<DecalDrawData> resolved;
		resolved.reserve(count);
		for (uint32_t index = 0; index < count; ++index) {

			const auto &source = decals[index];
			const auto *material = FindMaterialHandle(source.material);
			if (material == nullptr || material->core != &core) {

				throw std::invalid_argument("対象のCoreに属する有効なデカールマテリアルを指定してください。");

			}
			resolved.push_back({material->id, ToNativeTransform(source.transform), source.opacity,
			                    source.normalThreshold, source.shape, source.sectorAngleDegrees,
			                    source.sectorDirectionDegrees, source.layers, source.useLayerDepth != 0});

		}
		core.Rendering().SetDecals(resolved);

	});

}

/// <summary>
/// CoreのRender Settingsを設定する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="renderSettings">描画へ反映する設定Data</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_SetRenderSettings(CoreHandle coreHandle, const CoreRenderSettingsData *renderSettings) {

	if (renderSettings == nullptr) {

		SetLastError("描画の設定にはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [renderSettings](CoreRuntime &core) {

		core.Rendering().SetRenderSettings(*renderSettings);

	});

}

/// <summary>
/// 0/1を検証して垂直同期へ反映する。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="enabled">0か1</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_SetVSync(CoreHandle coreHandle, int32_t enabled) {

	if (enabled != 0 && enabled != 1) {

		SetLastError("VSyncには0または1を指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [=](CoreRuntime &core) {

		core.Rendering().SetVSync(enabled != 0);

	});

}

/// <summary>
/// 番号を検証して場面の表示へ反映する。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="view">表示</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_SetSceneView(CoreHandle coreHandle, CoreSceneView view) {

	if (view < CoreSceneView_Lit || view > CoreSceneView_ShadowCascade) {

		SetLastError("場面の表示の番号が正しくありません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [=](CoreRuntime &core) {

		core.Rendering().SetSceneView(view);

	});

}

/// <summary>
/// 今の場面の表示を返す。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="outView">表示</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_GetSceneView(CoreHandle coreHandle, CoreSceneView *outView) {

	if (outView == nullptr) {

		SetLastError("場面の表示の出力先が必要です。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [=](CoreRuntime &core) {

		*outView = core.Rendering().GetSceneView();

	});

}

/// <summary>
/// 描画パイプラインのパスの並びを設定する。次のFrameから、この順にパスを実行して描く。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="passes">パスの並び</param>
/// <param name="count">パスの数</param>
/// <returns>引数・Handle・Main Thread・並びの検証の結果</returns>
CoreResult CORE_CALL Core_SetRenderPasses(CoreHandle coreHandle, const CoreRenderPassData *passes, uint32_t count) {

	if (passes == nullptr || count == 0) {

		SetLastError("描画パイプラインのパスを1つ以上指定してください。");
		return CoreResult_InvalidArgument;

	}
	// C APIのHandleを、そのCoreの実行時IDへ直す。別のCoreの物や破棄済みの物は受け付けない。
	std::vector<RenderPassCommand> commands(count);
	for (std::uint32_t index = 0; index < count; ++index) {

		const CoreRenderPassData &source = passes[index];
		RenderPassCommand &command = commands[index];
		command.type = source.type;
		command.argument = source.argument;
		command.flags = source.flags;
		command.camera = source.camera;
		const std::string position = "描画パイプラインの" + std::to_string(index) + "番目のパス";
		if (source.material != nullptr) {

			const MaterialHandleState *material = FindMaterialHandle(source.material);
			if (material == nullptr || material->core != coreHandle) {

				SetLastError(position + "のMaterialが不正です。");
				return CoreResult_InvalidHandle;

			}
			command.material = material->id;

		}
		// 描画先のHandleを実行時IDへ直す。nullは0のまま。
		auto resolveTarget = [coreHandle](CoreRenderTextureHandle handle, std::uint64_t &id) {

			if (handle == nullptr) {

				return true;

			}
			const RenderTextureHandleState *target = FindRenderTextureHandle(handle);
			if (target == nullptr || target->core != coreHandle) {

				return false;

			}
			id = target->id;
			return true;

		};
		bool valid = resolveTarget(source.source, command.source) && resolveTarget(source.depthTarget, command.depthTarget);
		for (std::uint32_t slot = 0; slot < command.targets.size(); ++slot) {

			valid = valid && resolveTarget(source.targets[slot], command.targets[slot]);

		}
		if (!valid) {

			SetLastError(position + "の描画先が不正です。");
			return CoreResult_InvalidHandle;

		}

	}
	return InvokeCore(coreHandle, [&commands, count](CoreRuntime &core) {

		core.Rendering().SetRenderPasses(commands.data(), count);

	});

}

/// <summary>
/// 現在の垂直同期を返す。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="outEnabled">有効なら1</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_GetVSync(CoreHandle coreHandle, int32_t *outEnabled) {

	if (outEnabled == nullptr) {

		SetLastError("VSyncの出力先が必要です。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [=](CoreRuntime &core) {

		*outEnabled = core.Rendering().GetVSync() ? 1 : 0;

	});

}
