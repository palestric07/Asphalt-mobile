using UnityEngine;

/// <summary>
/// Global frame budget, applied before the first scene loads.
/// Left uncapped, a laptop GPU runs flat out, heats up, and then
/// thermal-throttles into visible stutter - so the game asks for a
/// fixed budget up front instead.
/// </summary>
public static class PerformanceBootstrap
{
	[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
	static void ApplyFrameBudget()
	{
		Application.targetFrameRate = 60;
		QualitySettings.vSyncCount = 0;
	}
}
