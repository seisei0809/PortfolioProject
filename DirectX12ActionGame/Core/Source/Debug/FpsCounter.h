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
	// 今の計測区間の経過秒数。
	double m_elapsedSeconds = 0.0;
	// 直前の計測区間の1秒あたりのFrame数。
	double m_currentFps = 0.0;
	// 今の計測区間で数えたFrameの数。
	uint32_t m_frameCount = 0;

};
