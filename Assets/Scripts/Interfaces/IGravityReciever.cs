using UnityEngine;

public interface IGravityReceiver
{
	void SetGravityZone(GravityZone zone);
	void ClearGravityZone(GravityZone zone);
	Vector2 GetCurrentGravityDirection();
}