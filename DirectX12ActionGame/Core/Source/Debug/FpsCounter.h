#pragma once

/// <summary>
/// Frame時刻からFPSを計測する。
/// </summary>
class FpsCounter {
public:
	/// <summary>
	/// 1Frame分の状態を更新する。
	/// </summary>
	/// <param name="deltaSeconds">前Frameからの経過秒数</param>
	void Update(double deltaSeconds);
	/// <summary>
	/// 直近計測区間のFrames Per Secondを返す。
	/// </summary>
	/// <returns>現在のFrames Per Secondを返す。</returns>
	double Fps() const;

private:
	// elapsed Secondsを保持する。
	double m_elapsedSeconds = 0.0;
	// current Fpsを保持する。
	double m_currentFps = 0.0;
	// frame Countを保持する。
	uint32_t m_frameCount = 0;

};
