using R3;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ReactiveButton : MonoBehaviour, IPointerDownHandler, IPointerUpHandler
{
	private readonly Subject<Unit>	_onPointerDown				= new Subject<Unit>();
	private readonly Subject<Unit>	_onPointerUp				= new Subject<Unit>();

	public Observable<Unit>			OnPointerDownAsObservable	=> _onPointerDown;
	public Observable<Unit>			OnPointerUpAsObservable		=> _onPointerUp;

	private Button					_button;

	private void Awake()
	{
		_button = GetComponent<Button>();
	}

	public void OnPointerDown(PointerEventData eventData)
	{
		if (_button == null || _button.interactable)
		{
			_onPointerDown.OnNext(Unit.Default);
		}
	}

	public void OnPointerUp(PointerEventData eventData)
	{
		if (_button == null || _button.interactable)
		{
			_onPointerUp.OnNext(Unit.Default);
		}
	}

	private void OnDestroy()
	{
		_onPointerDown.Dispose();
		_onPointerUp.Dispose();
	}
}
