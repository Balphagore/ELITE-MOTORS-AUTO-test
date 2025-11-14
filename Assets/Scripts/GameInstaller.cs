using UnityEngine;
using Zenject;

public class GameInstaller : MonoInstaller
{
	[SerializeField]
	private PlayerController _playerController;

	public override void InstallBindings()
	{
		Container.BindInterfacesAndSelfTo<InputService>().AsSingle().NonLazy();

		if (_playerController != null)
		{
			Container.Bind<PlayerController>().FromInstance(_playerController).AsSingle();
		}
	}
}
