using R3;
using UnityEngine;
using UnityEngine.UI;
using Zenject;

public class MobileInputController : MonoBehaviour
{
	[SerializeField] 
	private Button			_leftButton;
	[SerializeField] 
	private Button			_rightButton;
	[SerializeField] 
	private Button			_jumpButton;

	private IInputService	_inputService;
	private bool			_leftPressed			= false;
	private bool			_rightPressed			= false;

	private ReactiveButton	_leftReactiveButton;
	private ReactiveButton	_rightReactiveButton;
	private ReactiveButton	_jumpReactiveButton;

	[Inject]
	public void Construct(IInputService inputService)
	{
		_inputService = inputService;
	}

	private void Start()
	{
		_leftReactiveButton = _leftButton.gameObject.GetComponent<ReactiveButton>();
		if (_leftReactiveButton == null)
			_leftReactiveButton = _leftButton.gameObject.AddComponent<ReactiveButton>();

		_rightReactiveButton = _rightButton.gameObject.GetComponent<ReactiveButton>();
		if (_rightReactiveButton == null)
			_rightReactiveButton = _rightButton.gameObject.AddComponent<ReactiveButton>();

		_jumpReactiveButton = _jumpButton.gameObject.GetComponent<ReactiveButton>();
		if (_jumpReactiveButton == null)
			_jumpReactiveButton = _jumpButton.gameObject.AddComponent<ReactiveButton>();

		SetupButtons();
	}

	private void SetupButtons()
	{
		_leftReactiveButton.OnPointerDownAsObservable
			.Subscribe(this, (_, unit) =>
			{
				_leftPressed = true;
				UpdateMovementDirection();
			});

		_leftReactiveButton.OnPointerUpAsObservable
			.Subscribe(this, (_, unit) =>
			{
				_leftPressed = false;
				UpdateMovementDirection();
			});

		_rightReactiveButton.OnPointerDownAsObservable
			.Subscribe(this, (_, unit) =>
			{
				_rightPressed = true;
				UpdateMovementDirection();
			});

		_rightReactiveButton.OnPointerUpAsObservable
			.Subscribe(this, (_, unit) =>
			{
				_rightPressed = false;
				UpdateMovementDirection();
			});

		_jumpButton.onClick.AddListener(() => _inputService.TriggerUIJump());
	}

	private void UpdateMovementDirection()
	{
		Vector2 direction = Vector2.zero;

		if (_leftPressed && !_rightPressed)
		{
			direction = Vector2.left;
		}
		else if (_rightPressed && !_leftPressed)
		{
			direction = Vector2.right;
		}

		_inputService.SetUIMoveDirection(direction);
	}

	private void OnDestroy()
	{
		if (_jumpButton != null)
			_jumpButton.onClick.RemoveAllListeners();
	}
}
