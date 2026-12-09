using UnityEngine;

/// <summary>
/// Minimal race system: validates that checkpoints are hit in order,
/// counts laps, flags wrong-way driving and can respawn the car at the
/// last checkpoint it passed. Attach to any GameObject and assign the
/// checkpoint array (auto-found in Start if left empty).
/// </summary>
public class RaceManager : MonoBehaviour
{
	public Checkpoint[] checkpoints;
	public int totalLaps = 3;
	public float wrongWayGraceSeconds = 3f;

	[Tooltip("The car this race tracks. Leave empty to auto-use RCC's active player vehicle.")]
	public Rigidbody playerCar;

	[Header("Runtime (read only)")]
	public int targetIndex;
	public int lapsCompleted;
	public int lastPassedIndex = -1;
	public bool wrongWay;
	public bool raceFinished;
	public float raceTime;

	public System.Action<int> onLapCompleted;
	public System.Action onRaceFinished;

	bool firstPassDone;
	float startTime;
	float graceUntil;

	void Awake()
	{
		if (checkpoints == null || checkpoints.Length == 0)
		{
			checkpoints = FindObjectsByType<Checkpoint>(FindObjectsSortMode.None);
			// FindObjectsByType returns an arbitrary order; validation needs index order.
			System.Array.Sort(checkpoints, delegate(Checkpoint a, Checkpoint b) { return a.index.CompareTo(b.index); });
		}

		for (int i = 0; i < checkpoints.Length; i++)
			checkpoints[i].raceManager = this;
	}

	void Start()
	{
		BeginRace();
	}

	public void BeginRace()
	{
		targetIndex = 0;
		lastPassedIndex = -1;
		lapsCompleted = 0;
		wrongWay = false;
		raceFinished = false;
		raceTime = 0f;
		firstPassDone = false;
		startTime = Time.time;
		graceUntil = Time.time + wrongWayGraceSeconds;
	}

	void Update()
	{
		if (!raceFinished) raceTime = Time.time - startTime;
	}

	/// <summary>Lazily binds playerCar to whichever vehicle RCC registered as the player.</summary>
	void ResolvePlayer()
	{
		if (playerCar != null) return;

		RCC_SceneManager mgr = RCC_SceneManager.Instance;
		if (mgr != null && mgr.activePlayerVehicle != null)
			playerCar = mgr.activePlayerVehicle.GetComponent<Rigidbody>();
	}

	public void OnCheckpointEntered(Checkpoint cp, Collider other)
	{
		if (raceFinished || cp == null) return;
		if (other == null || other.attachedRigidbody == null) return;

		// Only the player's car counts - the AI opponents drive through these
		// same triggers, and their laps must not be added to the player's total.
		ResolvePlayer();
		if (playerCar == null || other.attachedRigidbody != playerCar) return;

		int n = checkpoints.Length;
		if (n == 0) return;

		// Reject passes made while travelling against this checkpoint's direction.
		// Grace period covers cars that spawn straddling two boxes.
		if (Time.time > graceUntil)
		{
			Vector3 fwd = other.attachedRigidbody.transform.forward;
			Vector3 dir = new Vector3(cp.travelDirection.x, 0f, cp.travelDirection.z);
			if (dir.sqrMagnitude > 0.001f && Vector3.Dot(fwd, dir.normalized) < -0.1f)
			{
				wrongWay = true;
				return;
			}
		}
		wrongWay = false;

		// Only the expected next checkpoint advances progress.
		if (cp.index != targetIndex) return;

		lastPassedIndex = cp.index;
		targetIndex = (cp.index + 1) % n;

		if (cp.index == 0)
		{
			if (!firstPassDone)
			{
				// First crossing of the line just starts lap 1, it is not a lap.
				firstPassDone = true;
			}
			else
			{
				lapsCompleted++;
				if (onLapCompleted != null) onLapCompleted(lapsCompleted);
				if (lapsCompleted >= totalLaps)
				{
					raceFinished = true;
					if (onRaceFinished != null) onRaceFinished();
				}
			}
		}
	}

	/// <summary>Teleport the car back onto the track at the last checkpoint passed.</summary>
	public bool RespawnAtLastCheckpoint(Rigidbody car)
	{
		if (car == null || checkpoints == null || lastPassedIndex < 0) return false;
		if (lastPassedIndex >= checkpoints.Length) return false;

		Checkpoint cp = checkpoints[lastPassedIndex];
		Vector3 dir = new Vector3(cp.travelDirection.x, 0f, cp.travelDirection.z);
		if (dir.sqrMagnitude < 0.001f) dir = cp.transform.forward;

		car.linearVelocity = Vector3.zero;
		car.angularVelocity = Vector3.zero;
		car.position = cp.transform.position + Vector3.up * 1.5f;
		car.rotation = Quaternion.LookRotation(dir, Vector3.up);
		return true;
	}
}
