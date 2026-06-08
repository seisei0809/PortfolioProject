#pragma once

class TimeManager{

public:
	static double DeltaTime();

	static double FixedDeltaTime();

	static double Time();

	static void Update(double deltaTime);

	static void SetFixedDeltaTime(double fixedDeltaTime);

	static void Reset();

private:
	static double s_deltaTime;
	static double s_elapsedTime;
	static double s_fixedDeltaTime;

};

