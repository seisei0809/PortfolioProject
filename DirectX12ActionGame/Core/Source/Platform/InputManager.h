#pragma once

/// <summary>
/// InputManagerが担当するResource一覧とLifecycleを一元管理する。
/// </summary>
class InputManager {
public:
	/// <summary>
	/// 1Frame分の状態を更新する。
	/// </summary>
	static void Update();
	/// <summary>
	/// Key Downかどうかを確認する。
	/// </summary>
	/// <param name="virtualKey">Win32 Virtual-Key Code</param>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	static bool IsKeyDown(int virtualKey);
	/// <summary>
	/// Key Pressedかどうかを確認する。
	/// </summary>
	/// <param name="virtualKey">Win32 Virtual-Key Code</param>
	/// <returns>条件を満たす場合はtrueを返す。</returns>
	static bool IsKeyPressed(int virtualKey);
	/// <summary>
	/// Mouse Deltaを取得する。
	/// </summary>
	/// <returns>現在状態から求めたベクトル値を返す。</returns>
	static DirectX::XMFLOAT2 GetMouseDelta();

private:
	// current Keysかどうかを保持する。
	static std::array<bool, 256> s_currentKeys;
	// previous Keysかどうかを保持する。
	static std::array<bool, 256> s_previousKeys;
	// previous Cursor Positionを保持する。
	static POINT s_previousCursorPosition;
	// mouse Deltaを保持する。
	static DirectX::XMFLOAT2 s_mouseDelta;
	// has Previous Cursor Positionかどうかを保持する。
	static bool s_hasPreviousCursorPosition;

};
