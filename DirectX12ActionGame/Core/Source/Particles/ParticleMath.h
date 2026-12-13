#pragma once

// 自前のParticleの位置計算で使う、ベクトルと揺らぎの小さな計算。
namespace ParticleMath {

// 位相から、散らす向きの水平の角度を作る倍率。
constexpr float ScatterYawMultiplier = 3.0f;
// 位相から、散らす向きの上下の角度を作る倍率。
constexpr float ScatterPitchMultiplier = 2.0f;
// 揺らぎのX成分が時間で変わる速さの倍率。
constexpr float NoiseXTimeScale = 1.7f;
// 揺らぎのY成分が時間で変わる速さの倍率。
constexpr float NoiseYTimeScale = 2.3f;
// 揺らぎのZ成分が時間で変わる速さの倍率。
constexpr float NoiseZTimeScale = 1.3f;
// 揺らぎのX成分を粒ごとにずらす倍率。
constexpr float NoiseXPhaseScale = 3.0f;
// 揺らぎのY成分を粒ごとにずらす倍率。
constexpr float NoiseYPhaseScale = 5.0f;
// 揺らぎのZ成分を粒ごとにずらす倍率。
constexpr float NoiseZPhaseScale = 7.0f;
// これより短い向きは長さ0とみなす。
constexpr float DirectionLengthEpsilon = 0.0001f;
// 回る軸がほぼ真上と平行とみなす内積の値。基準の向きを変える判定に使う。
constexpr float DirectionParallelThreshold = 0.99f;
// 往復の動きの1周期が、片道の長さの何倍か。
constexpr float PingPongPeriodScale = 2.0f;

/// <summary>
/// 軸の周りを回る動きに使う、軸と、回る面の2つの向き。
/// </summary>
struct OrbitBasis {

	// 回る軸（長さ1）。
	DirectX::XMFLOAT3 axis = {0.0f, 1.0f, 0.0f};
	// 回る面の1つ目の向き（長さ1）。
	DirectX::XMFLOAT3 right = {1.0f, 0.0f, 0.0f};
	// 回る面の2つ目の向き（長さ1）。
	DirectX::XMFLOAT3 forward = {0.0f, 0.0f, 1.0f};

};

/// <summary>
/// 2つのベクトルを足す。
/// </summary>
/// <param name="a">足す1つ目のベクトル</param>
/// <param name="b">足す2つ目のベクトル</param>
/// <returns>和のベクトル</returns>
inline DirectX::XMFLOAT3 AddFloat3(const DirectX::XMFLOAT3 &a, const DirectX::XMFLOAT3 &b) {

	return {a.x + b.x, a.y + b.y, a.z + b.z};

}

/// <summary>
/// aからbを引いたベクトルを求める。
/// </summary>
/// <param name="a">引かれるベクトル</param>
/// <param name="b">引くベクトル</param>
/// <returns>差のベクトル</returns>
inline DirectX::XMFLOAT3 SubtractFloat3(const DirectX::XMFLOAT3 &a, const DirectX::XMFLOAT3 &b) {

	return {a.x - b.x, a.y - b.y, a.z - b.z};

}

/// <summary>
/// ベクトルの各成分へ倍率を掛ける。
/// </summary>
/// <param name="value">元のベクトル</param>
/// <param name="scale">掛ける倍率</param>
/// <returns>Scale適用後のVectorを返す。</returns>
inline DirectX::XMFLOAT3 ScaleFloat3(const DirectX::XMFLOAT3 &value, float scale) {

	return {value.x * scale, value.y * scale, value.z * scale};

}

/// <summary>
/// 2つのベクトルの外積を求める。
/// </summary>
/// <param name="a">1つ目のベクトル</param>
/// <param name="b">2つ目のベクトル</param>
/// <returns>外積のベクトル</returns>
inline DirectX::XMFLOAT3 CrossFloat3(const DirectX::XMFLOAT3 &a, const DirectX::XMFLOAT3 &b) {

	return {a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x};

}

/// <summary>
/// 2つのベクトルの内積を求める。
/// </summary>
/// <param name="a">1つ目のベクトル</param>
/// <param name="b">2つ目のベクトル</param>
/// <returns>2 VectorのDot積を返す。</returns>
inline float DotFloat3(const DirectX::XMFLOAT3 &a, const DirectX::XMFLOAT3 &b) {

	return a.x * b.x + a.y * b.y + a.z * b.z;

}

/// <summary>
/// ベクトルを長さ1にする。長さがほぼ0なら真上を返す。
/// </summary>
/// <param name="value">長さ1にするベクトル</param>
/// <returns>長さ1のベクトル（長さ0なら真上）</returns>
inline DirectX::XMFLOAT3 NormalizeFloat3(const DirectX::XMFLOAT3 &value) {

	const float lengthSquared = DotFloat3(value, value);
	if (lengthSquared <= DirectionLengthEpsilon) {

		return {0.0f, 1.0f, 0.0f};

	}

	const float inverseLength = 1.0f / std::sqrt(lengthSquared);
	return ScaleFloat3(value, inverseLength);

}

/// <summary>
/// 回る軸から、軸と直交する2つの向きを作る。軸がほぼ真上なら基準の向きを変える。
/// </summary>
/// <param name="direction">回る軸の向き</param>
/// <returns>軸と、回る面の2つの向き</returns>
inline OrbitBasis MakeOrbitBasis(const DirectX::XMFLOAT3 &direction) {

	OrbitBasis basis{};
	basis.axis = NormalizeFloat3(direction);

	const DirectX::XMFLOAT3 worldUp = {0.0f, 1.0f, 0.0f};
	if (std::abs(DotFloat3(basis.axis, worldUp)) > DirectionParallelThreshold) {

		basis.right = {1.0f, 0.0f, 0.0f};
		basis.forward =
		    basis.axis.y >= 0.0f ? DirectX::XMFLOAT3{0.0f, 0.0f, 1.0f} : DirectX::XMFLOAT3{0.0f, 0.0f, -1.0f};
		return basis;

	}

	basis.right = NormalizeFloat3(CrossFloat3(worldUp, basis.axis));
	basis.forward = NormalizeFloat3(CrossFloat3(basis.axis, basis.right));
	return basis;

}

/// <summary>
/// 2つのベクトルを線形補間する。
/// </summary>
/// <param name="a">tが0の時の値</param>
/// <param name="b">tが1の時の値</param>
/// <param name="t">0〜1の補間の割合</param>
/// <returns>線形補間したVectorを返す。</returns>
inline DirectX::XMFLOAT3 LerpFloat3(const DirectX::XMFLOAT3 &a, const DirectX::XMFLOAT3 &b, float t) {

	return {a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t};

}

/// <summary>
/// 始点・制御点・終点の2次Bezier曲線上の位置を求める。
/// </summary>
/// <param name="start">始点</param>
/// <param name="control">制御点</param>
/// <param name="end">終点</param>
/// <param name="t">0〜1の進み</param>
/// <returns>Bezier補間したVectorを返す。</returns>
inline DirectX::XMFLOAT3 BezierFloat3(const DirectX::XMFLOAT3 &start, const DirectX::XMFLOAT3 &control,
                                      const DirectX::XMFLOAT3 &end, float t) {

	const float oneMinusT = 1.0f - t;
	const float startWeight = oneMinusT * oneMinusT;
	const float controlWeight = 2.0f * oneMinusT * t;
	const float endWeight = t * t;

	return {start.x * startWeight + control.x * controlWeight + end.x * endWeight,
	        start.y * startWeight + control.y * controlWeight + end.y * endWeight,
	        start.z * startWeight + control.z * controlWeight + end.z * endWeight};

}

/// <summary>
/// 値を0〜1へ収める。
/// </summary>
/// <param name="value">0〜1へ収める値</param>
/// <returns>0.0から1.0へClampした値を返す。</returns>
inline float Clamp01(float value) {

	return std::clamp(value, 0.0f, 1.0f);

}

/// <summary>
/// 経過時間から、0→1→0と往復する進みを求める。
/// </summary>
/// <param name="time">経過時間（秒）</param>
/// <param name="duration">片道の長さ（秒）</param>
/// <returns>往復する0〜1の進み</returns>
inline float EvaluateLoopProgress(float time, float duration) {

	if (duration <= 0.0f) {

		return 1.0f;

	}

	const float loopTime = std::fmod(time, duration * PingPongPeriodScale);
	if (loopTime <= duration) {

		return loopTime / duration;

	}

	return 1.0f - (loopTime - duration) / duration;

}

/// <summary>
/// 位相から粒ごとに違う向きの単位ベクトルを作る。粒を散らす時の向きに使う。
/// </summary>
/// <param name="phase">粒ごとにずらす位相</param>
/// <returns>長さ1の向き</returns>
inline DirectX::XMFLOAT3 MakeScatterDirection(float phase) {

	const float yaw = phase * ScatterYawMultiplier;
	const float pitch = phase * ScatterPitchMultiplier;

	return {std::cos(pitch) * std::sin(yaw), std::sin(pitch), std::cos(pitch) * std::cos(yaw)};

}

/// <summary>
/// 周波数の違うsin波を重ねて、位置へ加える揺らぎを作る。同じ時刻と位相からは同じ値が出る。
/// </summary>
/// <param name="time">経過時間（秒）</param>
/// <param name="phase">粒ごとにずらす位相</param>
/// <returns>各成分が-1〜1の揺らぎ</returns>
inline DirectX::XMFLOAT3 EvaluateNoiseOffset(float time, float phase) {

	return {std::sin(time * NoiseXTimeScale + phase * NoiseXPhaseScale),
	        std::sin(time * NoiseYTimeScale + phase * NoiseYPhaseScale),
	        std::sin(time * NoiseZTimeScale + phase * NoiseZPhaseScale)};

}


} // namespace ParticleMath
