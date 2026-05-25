using Cysharp.Threading.Tasks;
using System;
using UnityEngine;

public abstract class Singleton<T> where T : Singleton<T>, new()
{
	private static Lazy<T> instance = new Lazy<T>();
	public static T Instance => instance.Value;
}

public abstract class MonoSingleton<T> : MonoBehaviour where T : MonoSingleton<T>
{
	private static T instance;
	private static bool isDestroyed = false;


	public static T Instance
	{
		get
		{
			if (instance == null)
			{
				instance = FindObjectOfType<T>();

				if (instance == null)
				{
					Debug.LogError($"[Singleton] {typeof(T).Name} 不存在，请确保场景中已放置！");
					return null;
				}
			}
			return instance;
		}
	}


	protected virtual void Awake()
	{
		if (instance != null && instance != this)
		{
			Debug.LogWarning($"{typeof(T).Name} 重复实例，已销毁");
			Destroy(gameObject);
			return;
		}

		instance = this as T;
		DontDestroyOnLoad(gameObject);
	}

	// 新增：重写 OnDestroy，同步标记状态
	protected virtual void OnDestroy()
	{
		if (instance == this)
		{
			instance = null;
			isDestroyed = true;
			Debug.Log($"{typeof(T).Name} 全局实例已销毁");
		}
	}
}

public abstract class ManagerBase<T> : MonoSingleton<T> where T : ManagerBase<T>
{
	private AsyncLazy asyncLazy;
	public bool IsInitialized { get; private set; }

	public async UniTask Initialize()
	{
		if (IsInitialized)
		{
			Debug.LogWarning($"{GetType().Name} has already initialized");
			return;
		}

		await (asyncLazy ??= UniTask.Lazy(OnInit));
		asyncLazy = null;
		IsInitialized = true;
		print($"{GetType().Name} initialized.");
	}

	protected virtual UniTask OnInit() => UniTask.CompletedTask;
}