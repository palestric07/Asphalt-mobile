using UnityEngine;

/// <summary>
/// A single track checkpoint. One trigger box per track cell, placed so its
/// footprint covers the whole cell - the car always passes through it when
/// it drives through that cell. RaceManager validates that they are hit in
/// index order (which blocks shortcuts) and counts laps.
/// </summary>
[RequireComponent(typeof(BoxCollider))]
public class Checkpoint : MonoBehaviour
{
	[Tooltip("Sequential index around the circuit. 0 = start/finish line.")]
	public int index;

	[Tooltip("True for the start/finish line checkpoint.")]
	public bool isStartFinish;

	[Tooltip("World-space XZ direction of travel when leaving this checkpoint. Set at placement.")]
	public Vector3 travelDirection = Vector3.forward;

	[System.NonSerialized] public RaceManager raceManager;

	void Reset()
	{
		BoxCollider box = GetComponent<BoxCollider>();
		if (box == null) box = gameObject.AddComponent<BoxCollider>();
		box.isTrigger = true;
		box.size = new Vector3(90f, 16f, 90f);
		box.center = new Vector3(0f, 6f, 0f);
	}

	void OnTriggerEnter(Collider other)
	{
		if (raceManager == null) return;
		raceManager.OnCheckpointEntered(this, other);
	}

	void OnDrawGizmos()
	{
		Gizmos.matrix = Matrix4x4.TRS(transform.position, Quaternion.identity, Vector3.one);
		Gizmos.color = isStartFinish
			? new Color(1f, 0.85f, 0.1f, 0.95f)
			: new Color(0.1f, 0.75f, 1f, 0.7f);
		Gizmos.DrawWireCube(new Vector3(0f, 6f, 0f), new Vector3(90f, 16f, 90f));

		Gizmos.matrix = Matrix4x4.identity;
		Gizmos.color = Color.green;
		Vector3 origin = transform.position + Vector3.up * 6f;
		Vector3 dir = new Vector3(travelDirection.x, 0f, travelDirection.z);
		if (dir.sqrMagnitude > 0.001f) Gizmos.DrawLine(origin, origin + dir.normalized * 30f);
	}
}
