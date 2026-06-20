#include "pch.h"

#include "TimeManager.h"

double TimeManager::s_deltaTime = 0.0;
double TimeManager::s_elapsedTime = 0.0;
double TimeManager::s_fixedDeltaTime = 1.0 / 60.0;

double TimeManager::DeltaTime(){

	return s_deltaTime;

}

double TimeManager::FixedDeltaTime(){

	return s_fixedDeltaTime;

}

double TimeManager::Time(){

	return s_elapsedTime;

}

void TimeManager::Update(double deltaTime){

	s_deltaTime = deltaTime;
	s_elapsedTime += deltaTime;

}

void TimeManager::SetFixedDeltaTime(double fixedDeltaTime){

	s_fixedDeltaTime = fixedDeltaTime;

}

void TimeManager::Reset(){

	s_deltaTime = 0.0;
	s_elapsedTime = 0.0;

}

