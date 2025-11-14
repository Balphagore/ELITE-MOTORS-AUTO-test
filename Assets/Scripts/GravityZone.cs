using UnityEngine;

public class GravityZone : MonoBehaviour
{
	[SerializeField] 
	private Vector2		_gravityDirection	= Vector2.down;
	[SerializeField] 
	private float		_gravityForce		= 9.81f;
	[SerializeField] 
	private Transform	_leftEntryPoint;
	[SerializeField] 
	private Transform	_leftExitPoint;
	[SerializeField] 
	private Transform	_rightEntryPoint;
	[SerializeField] 
	private Transform	_rightExitPoint;

	public Vector2		GravityDirection	=> _gravityDirection.normalized;
	public float		GravityForce		=> _gravityForce;
	public Transform	leftEntryPoint		=> _leftEntryPoint;
	public Transform	leftExitPoint		=> _leftExitPoint;
	public Transform	rightEntryPoint		=> _rightEntryPoint;
	public Transform	rightExitPoint		=> _rightExitPoint;

	private void OnTriggerEnter2D(Collider2D other)
	{
		var gravityReceiver = other.GetComponent<IGravityReceiver>();
		if (gravityReceiver != null)
		{
			gravityReceiver.SetGravityZone(this);
		}
	}

	private void OnTriggerExit2D(Collider2D other)
	{
		var gravityReceiver = other.GetComponent<IGravityReceiver>();
		if (gravityReceiver != null)
		{
			gravityReceiver.ClearGravityZone(this);
		}
	}
}
