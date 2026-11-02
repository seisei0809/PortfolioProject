#include "pch.h"

#include "FpsCounter.h"

/// <summary>
/// 1Frame分の状態を更新する。
/// </summary>
/// <param name="deltaSeconds">前Frameからの経過秒数</param>
void FpsCounter::Update(double deltaSeconds) {

	++m_frameCount;
	m_elapsedSeconds += deltaSeconds;

	if (m_elapsedSeconds < 1.0) {

		return;

	}

	m_currentFps = static_cast<double>(m_frameCount) / m_elapsedSeconds;
	m_frameCount = 0;
	m_elapsedSeconds = 0.0;

}

/// <summary>
/// 直近計測区間のFrames Per Secondを返す。
/// </summary>
/// <returns>現在のFrames Per Secondを返す。</returns>
double FpsCounter::Fps() const {

	return m_currentFps;

}
