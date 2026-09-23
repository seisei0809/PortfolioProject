#pragma once

/// <summary>
/// TimeManagerが担当するResource一覧とLifecycleを一元管理する。
/// </summary>
class TimeManager {
public:
	/// <summary>
	/// 前Frameからの経過時間を秒単位で取得する。
	/// </summary>
	/// <returns>現在FrameのDelta Timeを返す。</returns>
	static double DeltaTime();
	/// <summary>
	/// Physics固定更新間隔を秒単位で取得する。
	/// </summary>
	/// <returns>Physicsの固定更新間隔を返す。</returns>
	static double FixedDeltaTime();
	/// <summary>
	/// Core起動後の累積時間を秒単位で取得する。
	/// </summary>
	/// <returns>起動後の経過時間を返す。</returns>
	static double Time();
	/// <summary>
	/// 1Frame分の状態を更新する。
	/// </summary>
	/// <param name="deltaTime">更新に使用する経過時間（秒）</param>
	static void Update(double deltaTime);
	/// <summary>
	/// Fixed Delta Timeを設定する。
	/// </summary>
	/// <param name="fixedDeltaTime">PhysX 1 Stepの固定時間（秒）</param>
	static void SetFixedDeltaTime(double fixedDeltaTime);
	/// <summary>
	/// 対象を初期状態へ戻す。
	/// </summary>
	static void Reset();

private:
	// delta Timeを保持する。
	static double s_deltaTime;
	// elapsed Timeを保持する。
	static double s_elapsedTime;
	// fixed Delta Timeを保持する。
	static double s_fixedDeltaTime;

};
