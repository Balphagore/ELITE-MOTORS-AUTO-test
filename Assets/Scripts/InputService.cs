using R3;
using System;
using UnityEngine;
using UnityEngine.InputSystem;
using Zenject;

public class InputService : IInputService, IInitializable, IDisposable
{
	private readonly CompositeDisposable		_disposables	= new CompositeDisposable();
	private PlayerInputActions					_inputActions;

	private readonly ReactiveProperty<Vector2>	_moveInternal	= new ReactiveProperty<Vector2>();
	private readonly Subject<Unit>				_jumpInternal	= new Subject<Unit>();

	private readonly Subject<Vector2>			_uiMoveSubject	= new Subject<Vector2>();
	private readonly Subject<Unit>				_uiJumpSubject	= new Subject<Unit>();

	public ReadOnlyReactiveProperty<Vector2>	Move			{ get; private set; }
	public Observable<Unit>						Jump			{ get; private set; }

	public InputService()
	{

	}

	public void Initialize()
	{

		Move = _moveInternal.ToReadOnlyReactiveProperty();
		Jump = _jumpInternal.AsObservable();

		_inputActions = new PlayerInputActions();
		_inputActions.Enable();

		SetupKeyboardInput();

		SetupUIInput();
	}

	private void SetupKeyboardInput()
	{
		Observable.EveryValueChanged(_inputActions.Player.Move, x => x.ReadValue<float>())
				  .Subscribe(moveInput =>
				  {
					  _moveInternal.Value = new Vector2(moveInput, 0);
				  })
				  .AddTo(_disposables);

		_inputActions.Player.Jump.performed += OnJumpPerformed;
	}

	private void SetupUIInput()
	{
		_uiMoveSubject
			.Subscribe(moveInput =>
			{
				_moveInternal.Value = moveInput;
			})
			.AddTo(_disposables);

		_uiJumpSubject
			.Subscribe(_ =>
			{
				_jumpInternal.OnNext(Unit.Default);
			})
			.AddTo(_disposables);
	}

	private void OnJumpPerformed(InputAction.CallbackContext context)
	{
		_jumpInternal.OnNext(Unit.Default);
	}

	public void SetUIMoveDirection(Vector2 direction)
	{
		_uiMoveSubject.OnNext(direction);
	}

	public void TriggerUIJump()
	{
		_uiJumpSubject.OnNext(Unit.Default);
	}

	public void Dispose()
	{
		if (_inputActions != null)
		{
			_inputActions.Player.Jump.performed -= OnJumpPerformed;
			_inputActions.Dispose();
		}
		_disposables.Dispose();
		Move?.Dispose();
	}
}
