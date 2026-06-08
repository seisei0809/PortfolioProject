#pragma once

#include <cstdint>

class FpsCounter{

public:
	bool Update(double deltaSeconds);

	double Fps() const;

	uint64_t TotalFrameCount() const;

private:
	double m_elapsedSeconds = 0.0;
	double m_currentFps = 0.0;
	uint32_t m_frameCount = 0;
	uint64_t m_totalFrameCount = 0;

};

