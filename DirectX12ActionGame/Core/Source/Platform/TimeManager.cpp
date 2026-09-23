#include "pch.h"

#include "TimeManager.h"

// Delta Timeを保持する。
double TimeManager::s_deltaTime = 0.0;
// Elapsed Timeを保持する。
double TimeManager::s_elapsedTime = 0.0;
// Fixed Delta Timeを保持する。
double TimeManager::s_fixedDeltaTime = 1.0 / 60.0;

/// <summary>
/// 前Frameからの経過時間を秒単位で取得する。
/// </summary>
/// <returns>現在FrameのDelta Timeを返す。</returns>
double TimeManager::DeltaTime() {

	return s_deltaTime;

}

/// <summary>
/// Physics固定更新間隔を秒単位で取得する。
/// </summary>
/// <returns>Physicsの固定更新間隔を返す。</returns>
double TimeManager::FixedDeltaTime() {

	return s_fixedDeltaTime;

}

/// <summary>
/// Core起動後の累積時間を秒単位で取得する。
/// </summary>
/// <returns>起動後の経過時間を返す。</returns>
double TimeManager::Time() {

	return s_elapsedTime;

}

/// <summary>
/// 1Frame分の状態を更新する。
/// </summary>
/// <param name="deltaTime">更新に使用する経過時間（秒）</param>
void TimeManager::Update(double deltaTime) {

	s_deltaTime = deltaTime;
	s_elapsedTime += deltaTime;

}

/// <summary>
/// Fixed Delta Timeを設定する。
/// </summary>
/// <param name="fixedDeltaTime">PhysX 1 Stepの固定時間（秒）</param>
void TimeManager::SetFixedDeltaTime(double fixedDeltaTime) {

	if (!std::isfinite(fixedDeltaTime) || fixedDeltaTime <= 0.0) {

		throw std::invalid_argument("Fixed delta time must be finite and greater than zero.");

	}
	s_fixedDeltaTime = fixedDeltaTime;

}

/// <summary>
/// 対象を初期状態へ戻す。
/// </summary>
void TimeManager::Reset() {

	s_deltaTime = 0.0;
	s_elapsedTime = 0.0;

}
