using R3;
using UnityEngine;

public interface IInputService
{
	ReadOnlyReactiveProperty<Vector2>	Move { get; }
	Observable<Unit>					Jump { get; }

	void SetUIMoveDirection(Vector2 direction);
	void TriggerUIJump();
}