#pragma once

// 位置・回転・拡大縮小の変換の型。

/// <summary>
/// Transformで受け渡すDataをまとめる構造体。
/// </summary>
struct Transform {

	// World座標の位置（m）。
	DirectX::XMFLOAT3 position = {0.0f, 0.0f, 0.0f};
	// X・Y・Z軸の回転（ラジアン）。useQuaternionがfalseの時に使う。
	DirectX::XMFLOAT3 rotation = {0.0f, 0.0f, 0.0f};
	// 回転のQuaternion。useQuaternionがtrueの時に使う。
	DirectX::XMFLOAT4 rotationQuaternion = {0.0f, 0.0f, 0.0f, 1.0f};
	// 各軸の拡大率。
	DirectX::XMFLOAT3 scale = {1.0f, 1.0f, 1.0f};
	// 回転をEuler角ではなくQuaternionで持つか。
	bool useQuaternion = false;

};
