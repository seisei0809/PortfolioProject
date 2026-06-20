#include "pch.h"

#include "FpsCounter.h"

bool FpsCounter::Update(double deltaSeconds){

	++m_frameCount;
	++m_totalFrameCount;
	m_elapsedSeconds += deltaSeconds;

	if (m_elapsedSeconds < 1.0){

		return false;

	}

	m_currentFps = static_cast<double>(m_frameCount) / m_elapsedSeconds;
	m_frameCount = 0;
	m_elapsedSeconds = 0.0;

	return true;

}

double FpsCounter::Fps() const{

	return m_currentFps;

}

uint64_t FpsCounter::TotalFrameCount() const{

	return m_totalFrameCount;

}

