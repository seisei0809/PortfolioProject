#include "pch.h"

#include <Core/CoreAPI.h>

#include "ExportSupport.h"
#include "AssetPack.h"
#include "CoreBuildSettings.h"
#include "CoreRuntime.h"
#include "CoreUtilities.h"
#include "EffekseerSystem.h"
#include "InputManager.h"

/// <summary>
/// C ABIから現在のKeyboard押下状態をInputManagerへ問い合わせる。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="virtualKey">Win32の仮想キーコード</param>
/// <param name="outIsDown">IsDownの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_InputIsKeyDown(CoreHandle coreHandle, int32_t virtualKey, int32_t *outIsDown) {

	if (outIsDown == nullptr) {

		SetLastError("outIsDownにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [virtualKey, outIsDown](CoreRuntime &core) {

		*outIsDown = InputManager::IsKeyDown(virtualKey) ? 1 : 0;

	});

}

/// <summary>
/// C ABIからこのFrameのKeyboard押下開始をInputManagerへ問い合わせる。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="virtualKey">Win32の仮想キーコード</param>
/// <param name="outIsPressed">IsPressedの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_InputIsKeyPressed(CoreHandle coreHandle, int32_t virtualKey, int32_t *outIsPressed) {

	if (outIsPressed == nullptr) {

		SetLastError("outIsPressedにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [virtualKey, outIsPressed](CoreRuntime &core) {

		*outIsPressed = InputManager::IsKeyPressed(virtualKey) ? 1 : 0;

	});

}

/// <summary>
/// C ABIからこのFrameのKeyboard押下終了をInputManagerへ問い合わせる。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="virtualKey">Win32の仮想キーコード</param>
/// <param name="outIsReleased">IsReleasedの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_InputIsKeyReleased(CoreHandle coreHandle, int32_t virtualKey, int32_t *outIsReleased) {

	if (outIsReleased == nullptr) {

		SetLastError("outIsReleasedにはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [virtualKey, outIsReleased](CoreRuntime &core) {

		*outIsReleased = InputManager::IsKeyReleased(virtualKey) ? 1 : 0;

	});

}

/// <summary>
/// C ABIから前Frame比のMouse移動量をInputManagerへ問い合わせる。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="outDeltaX">DeltaXの取得結果を書き込む出力先</param>
/// <param name="outDeltaY">DeltaYの取得結果を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_InputGetMouseDelta(CoreHandle coreHandle, float *outDeltaX, float *outDeltaY) {

	if (outDeltaX == nullptr || outDeltaY == nullptr) {

		SetLastError("マウスの移動量の出力先にはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [outDeltaX, outDeltaY](CoreRuntime &core) {

		const DirectX::XMFLOAT2 mouseDelta = InputManager::GetMouseDelta();
		*outDeltaX = mouseDelta.x;
		*outDeltaY = mouseDelta.y;

	});

}

/// <summary>
/// 指定Gamepad Slotの現在状態とこのFrameのButton変化を取得する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="gamepadIndex">0始まりのGamepad Slot</param>
/// <param name="outState">Gamepad状態を書き込む出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_InputGetGamepadState(CoreHandle coreHandle, int32_t gamepadIndex,
                                               CoreGamepadState *outState) {

	if (outState == nullptr || gamepadIndex < 0 || gamepadIndex >= InputManager::MaxGamepadCount) {

		SetLastError("コントローラー状態の出力先にはnullを指定せず、gamepadIndexは0から3の範囲で指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [gamepadIndex, outState](CoreRuntime &core) {

		*outState = InputManager::GetGamepadState(gamepadIndex);

	});

}

/// <summary>
/// 接続中の全Gamepadを指定の強さで振動させる。強さ0で止まる。Main Threadで呼ぶ。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="lowFrequency">低周波モーターの強さ。0から1までの有限値</param>
/// <param name="highFrequency">高周波モーターの強さ。0から1までの有限値</param>
/// <param name="durationMilliseconds">振動の持続時間（ミリ秒）</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_InputSetGamepadRumble(CoreHandle coreHandle, float lowFrequency, float highFrequency,
                                                uint32_t durationMilliseconds) {

	const bool lowValid = std::isfinite(lowFrequency) && lowFrequency >= 0.0f && lowFrequency <= 1.0f;
	const bool highValid = std::isfinite(highFrequency) && highFrequency >= 0.0f && highFrequency <= 1.0f;
	if (!lowValid || !highValid) {

		SetLastError("コントローラーの振動の強さには0から1の有限値を指定してください。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [lowFrequency, highFrequency, durationMilliseconds](CoreRuntime &core) {

		InputManager::SetGamepadRumble(lowFrequency, highFrequency, durationMilliseconds);

	});

}

/// <summary>
/// Client領域の左上を基準にしたマウス位置を取得する。
/// </summary>
/// <param name="coreHandle">操作対象CoreのOpaque Handle</param>
/// <param name="outX">X座標の書込先</param>
/// <param name="outY">Y座標の書込先</param>
/// <returns>成功時はSuccess、null出力時はInvalidArgument</returns>
CoreResult CORE_CALL Core_InputGetMousePosition(CoreHandle coreHandle, float *outX, float *outY) {

	if (outX == nullptr || outY == nullptr) {

		SetLastError("マウスの位置の出力先にはnullを指定できません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [outX, outY](CoreRuntime &core) {

		const auto position = InputManager::GetMousePosition();
		*outX = position.x;
		*outY = position.y;

	});

}

/// <summary>
/// 物理Slotの機器情報を検証して返す。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="gamepadIndex">物理Slot</param>
/// <param name="outInfo">機器情報の出力先</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_InputGetGamepadInfo(CoreHandle coreHandle, int32_t gamepadIndex, CoreGamepadInfo *outInfo) {

	if (outInfo == nullptr || gamepadIndex < 0 || gamepadIndex >= 4) {

		SetLastError("有効なコントローラー番号と情報の出力先が必要です。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [=](CoreRuntime &core) {

		*outInfo = InputManager::GetGamepadInfo(gamepadIndex);

	});

}

/// <summary>
/// 物理的な識別子で選択を維持し、接続順の変化による乗っ取りを防ぐ。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="identityUtf8">UTF-8識別子</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_InputSelectGamepad(CoreHandle coreHandle, const char *identityUtf8) {

	if (identityUtf8 == nullptr || std::strlen(identityUtf8) >= 1024) {

		SetLastError("コントローラーの識別子がUTF-8の識別子バッファに収まりません。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [=](CoreRuntime &core) {

		InputManager::SelectGamepad(identityUtf8);

	});

}

/// <summary>
/// 選択中の機器の接続先だけを返す。
/// </summary>
/// <param name="coreHandle">操作対象Core</param>
/// <param name="outIndex">現在のSlotまたは-1</param>
/// <returns>成功時はCoreResult_Success、失敗時は対応するCoreResultを返す。</returns>
CoreResult CORE_CALL Core_InputGetSelectedGamepadIndex(CoreHandle coreHandle, int32_t *outIndex) {

	if (outIndex == nullptr) {

		SetLastError("選択中のコントローラー番号の出力先が必要です。");
		return CoreResult_InvalidArgument;

	}
	return InvokeCore(coreHandle, [=](CoreRuntime &core) {

		*outIndex = InputManager::GetSelectedGamepadIndex();

	});

}
