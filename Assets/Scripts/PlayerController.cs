using R3;
using System.Collections.Generic;
using UnityEngine;
using Zenject;

public class PlayerController : MonoBehaviour, IGravityReceiver
{
	[SerializeField]
	private float						moveSpeed						= 5f;
	[SerializeField]
	private float						jumpForce						= 10f;
	[SerializeField]
	private float						groundCheckRadius				= 0.2f;
	[SerializeField]
	private float						centerGravityForce				= 5f;
	[SerializeField]
	private float						transitionSpeed					= 2f;

	private Rigidbody2D					_rb;
	private IInputService				_inputService;
	private CompositeDisposable			_disposables					= new CompositeDisposable();

	private bool						_isGrounded						= false;
	private bool						_wasGrounded					= false;
	private bool						_ignoreGroundedUntilAirborne	= false;
	private GravityZone					_currentGravityZone;
	private ReactiveProperty<Vector2>	_currentGravity					= new ReactiveProperty<Vector2>(Vector2.down);
	private Vector2						_currentMoveInput;

	private List<GravityZone>			_activeGravityZones				= new List<GravityZone>();
	private bool						_isJumping						= false;
	private bool						_isInTransition					= false;

	private bool						_isInSmoothTransition			= false;
	private Vector3						_transitionStartPosition;
	private Vector3						_transitionEndPosition;
	private float						_transitionProgress				= 0f;
	private GravityZone					_transitionFromZone;
	private GravityZone					_transitionToZone;
	private Quaternion					_transitionStartRotation;
	private Quaternion					_transitionEndRotation;
	private List<GravityZone>			_zonesToRemoveAfterTransition	= new List<GravityZone>();

	[Inject]
	public void Construct(IInputService inputService)
	{
		_inputService = inputService;
	}

	private void Start()
	{
		_rb = GetComponent<Rigidbody2D>();
		_rb.gravityScale = 0;

		SetupInputSubscriptions();
		SetupGravitySubscriptions();
	}

	private void SetupInputSubscriptions()
	{
		_inputService.Move
			.Subscribe(moveDirection =>
			{
				_currentMoveInput = moveDirection;
			})
			.AddTo(_disposables);

		_inputService.Jump
			.Subscribe(_ =>
			{
				if (!_isJumping && !_isInSmoothTransition)
				{
					PerformJump();
				}
			})
			.AddTo(_disposables);
	}

	private void SetupGravitySubscriptions()
	{
		_currentGravity
			.Subscribe(gravity =>
			{
				if (!_isInSmoothTransition)
					UpdatePlayerOrientation();
			})
			.AddTo(_disposables);
	}

	private void FixedUpdate()
	{
		if (!_isInSmoothTransition)
		{
			CheckGrounded();
		}

		_isInTransition = _activeGravityZones.Count >= 2;

		if (_isInSmoothTransition)
		{
			HandleSmoothTransition();
		}
		else if (_isInTransition)
		{
			if (_activeGravityZones.Count == 2 && _currentGravityZone != null && _currentMoveInput.x != 0)
			{
				DetermineTransition();
			}

			_rb.linearVelocity = Vector2.zero;
		}
		else
		{
			HandleMovement();
			ApplyCustomGravity();
			ApplyCenterGravity();
		}

		UpdateCurrentGravityZone();

		bool justLeftGround = _wasGrounded && !_isGrounded;

		if (justLeftGround && _ignoreGroundedUntilAirborne)
		{
			_ignoreGroundedUntilAirborne = false;
		}

		if (_isGrounded && !_ignoreGroundedUntilAirborne && !_isInSmoothTransition)
		{
			_isJumping = false;
		}

		_wasGrounded = _isGrounded;
	}

	private void HandleSmoothTransition()
	{
		_transitionProgress += Time.fixedDeltaTime * transitionSpeed;

		Vector3 newPosition = CalculateArcPosition(_transitionStartPosition, _transitionEndPosition, _transitionProgress);
		transform.position = newPosition;

		transform.rotation = Quaternion.Lerp(_transitionStartRotation, _transitionEndRotation, _transitionProgress);

		Vector2 fromGravity = _transitionFromZone.GravityDirection;
		Vector2 toGravity = _transitionToZone.GravityDirection;
		Vector2 interpolatedGravity = Vector2.Lerp(fromGravity, toGravity, _transitionProgress);
		_currentGravity.Value = interpolatedGravity;

		if (_transitionProgress >= 1f)
		{
			CompleteSmoothTransition();
		}
	}

	private void CompleteSmoothTransition()
	{
		_isInSmoothTransition = false;

		_rb.bodyType = RigidbodyType2D.Kinematic;

		_currentGravityZone = _transitionToZone;
		_currentGravity.Value = _transitionToZone.GravityDirection;

		_activeGravityZones.Clear();
		_activeGravityZones.Add(_transitionToZone);

		foreach (var zone in _zonesToRemoveAfterTransition)
		{
			_activeGravityZones.Remove(zone);
			if (_currentGravityZone == zone)
			{
				_currentGravityZone = null;
			}
		}
		_zonesToRemoveAfterTransition.Clear();

		UpdatePlayerOrientation();

		_rb.linearVelocity = Vector2.zero;
		_rb.angularVelocity = 0f;

		_isGrounded = true;
		_ignoreGroundedUntilAirborne = false;
	}

	private Vector3 CalculateArcPosition(Vector3 start, Vector3 end, float progress)
	{
		Vector3 controlPoint = (start + end) / 2;

		Vector2 fromGravity = _transitionFromZone.GravityDirection;
		Vector2 toGravity = _transitionToZone.GravityDirection;

		Vector3 direction = (end - start).normalized;
		Vector3 perpendicular = Vector3.zero;

		if ((fromGravity == Vector2.down && toGravity == Vector2.left) ||
			(fromGravity == Vector2.left && toGravity == Vector2.up) ||
			(fromGravity == Vector2.up && toGravity == Vector2.right) ||
			(fromGravity == Vector2.right && toGravity == Vector2.down))
		{
			perpendicular = new Vector3(-direction.y, direction.x, 0);
		}
		else
		{
			perpendicular = new Vector3(direction.y, -direction.x, 0);
		}

		float arcHeight = Vector3.Distance(start, end) * 0.5f;
		controlPoint += perpendicular * arcHeight;

		float t = progress;
		float u = 1 - t;
		return u * u * start + 2 * u * t * controlPoint + t * t * end;
	}

	private void DetermineTransition()
	{
		GravityZone otherZone = _activeGravityZones[0] == _currentGravityZone ? _activeGravityZones[1] : _activeGravityZones[0];

		bool isMovingRight = _currentMoveInput.x > 0;

		StartSmoothTransition(_currentGravityZone, otherZone, isMovingRight);
	}

	private void StartSmoothTransition(GravityZone fromZone, GravityZone toZone, bool isMovingRight)
	{
		Vector3 entryPoint = isMovingRight ?
			(toZone.leftEntryPoint != null ? toZone.leftEntryPoint.position : toZone.transform.position) :
			(toZone.rightEntryPoint != null ? toZone.rightEntryPoint.position : toZone.transform.position);

		if (entryPoint == toZone.transform.position)
		{
			return;
		}

		_rb.bodyType = RigidbodyType2D.Kinematic;

		_isInSmoothTransition = true;
		_transitionProgress = 0f;
		_transitionFromZone = fromZone;
		_transitionToZone = toZone;

		_transitionStartPosition = transform.position;
		_transitionEndPosition = entryPoint;

		_transitionStartRotation = transform.rotation;
		_transitionEndRotation = CalculateTargetRotation(toZone.GravityDirection);

		_isGrounded = false;
		_ignoreGroundedUntilAirborne = true;
	}

	private Quaternion CalculateTargetRotation(Vector2 gravityDirection)
	{
		float angle = gravityDirection switch
		{
			Vector2 v when v == Vector2.down => 0f,
			Vector2 v when v == Vector2.up => 180f,
			Vector2 v when v == Vector2.left => -90f,
			Vector2 v when v == Vector2.right => 90f,
			_ => 0f
		};
		return Quaternion.Euler(0, 0, angle);
	}

	private void HandleMovement()
	{
		if (_isGrounded && !_ignoreGroundedUntilAirborne)
		{
			if (_currentMoveInput != Vector2.zero)
			{
				Vector2 movement = ConvertInputToMovement(_currentMoveInput.x) * moveSpeed;
				_rb.linearVelocity = movement;
			}
			else
			{
				Vector2 currentVelocity = _rb.linearVelocity;

				if (_currentGravity.Value == Vector2.left || _currentGravity.Value == Vector2.right)
				{
					_rb.linearVelocity = new Vector2(currentVelocity.x, 0);
				}
				else
				{
					_rb.linearVelocity = new Vector2(0, currentVelocity.y);
				}
			}
		}
	}

	private Vector2 ConvertInputToMovement(float inputX)
	{
		return _currentGravity.Value switch
		{
			Vector2 v when v == Vector2.down => new Vector2(inputX, 0),
			Vector2 v when v == Vector2.up => new Vector2(-inputX, 0),
			Vector2 v when v == Vector2.left => new Vector2(0, -inputX),
			Vector2 v when v == Vector2.right => new Vector2(0, inputX),
			_ => new Vector2(inputX, 0)
		};
	}

	private void PerformJump()
	{
		if (_isInTransition || _isInSmoothTransition) return;

		if (_isGrounded)
		{
			Vector2 jumpDirection = -_currentGravity.Value;
			Vector2 currentVelocity = _rb.linearVelocity;
			Vector2 gravityVelocity = GetGravityVelocity();
			_rb.linearVelocity = currentVelocity - gravityVelocity;

			_rb.AddForce(jumpDirection * jumpForce, ForceMode2D.Impulse);
			_isJumping = true;
			_ignoreGroundedUntilAirborne = true;
		}
	}

	private Vector2 GetGravityVelocity()
	{
		return Vector2.Dot(_rb.linearVelocity, _currentGravity.Value) * _currentGravity.Value;
	}

	private void UpdatePlayerOrientation()
	{
		float angle = _currentGravity.Value switch
		{
			Vector2 v when v == Vector2.down => 0f,
			Vector2 v when v == Vector2.up => 180f,
			Vector2 v when v == Vector2.left => -90f,
			Vector2 v when v == Vector2.right => 90f,
			_ => 0f
		};
		transform.rotation = Quaternion.Euler(0, 0, angle);
	}

	private void CheckGrounded()
	{
		Vector2 gravityDirection = _currentGravity.Value;
		Vector2 checkPosition = (Vector2)transform.position + gravityDirection * groundCheckRadius;
		Collider2D[] colliders = Physics2D.OverlapCircleAll(checkPosition, groundCheckRadius);

		_isGrounded = false;
		foreach (var collider in colliders)
		{
			if (collider.gameObject != gameObject && !collider.isTrigger)
			{
				_isGrounded = true;
				break;
			}
		}
	}

	private void ApplyCustomGravity()
	{
		if (_currentGravityZone != null && !_isGrounded && !_isInSmoothTransition)
		{
			Vector2 gravity = _currentGravityZone.GravityDirection * _currentGravityZone.GravityForce;
			_rb.AddForce(gravity);
		}
	}

	private void ApplyCenterGravity()
	{
		if (_currentGravityZone == null && !_isGrounded && !_isInSmoothTransition)
		{
			Vector2 toCenter = Vector2.zero - (Vector2)transform.position;
			if (toCenter.magnitude > 0.1f)
			{
				Vector2 centerGravity = toCenter.normalized * centerGravityForce;
				_rb.AddForce(centerGravity);
			}
		}
	}

	private void UpdateCurrentGravityZone()
	{
		if (_activeGravityZones.Count == 1 && !_isInSmoothTransition)
		{
			GravityZone newZone = _activeGravityZones[0];
			if (_currentGravityZone != newZone)
			{
				_currentGravityZone = newZone;
				_currentGravity.Value = newZone.GravityDirection;
			}
		}
		else if (_activeGravityZones.Count == 0 && !_isInSmoothTransition)
		{
			_currentGravityZone = null;
		}
	}

	public void SetGravityZone(GravityZone zone)
	{
		if (!_activeGravityZones.Contains(zone))
		{
			_activeGravityZones.Add(zone);
		}
	}

	public void ClearGravityZone(GravityZone zone)
	{
		if (_isInSmoothTransition)
		{
			if (!_zonesToRemoveAfterTransition.Contains(zone))
			{
				_zonesToRemoveAfterTransition.Add(zone);
			}
		}
		else
		{
			_activeGravityZones.Remove(zone);

			if (_currentGravityZone == zone)
			{
				_currentGravityZone = null;
			}
		}
	}

	public Vector2 GetCurrentGravityDirection()
	{
		return _currentGravity.Value;
	}

	private void OnDestroy()
	{
		_disposables.Dispose();
	}
}