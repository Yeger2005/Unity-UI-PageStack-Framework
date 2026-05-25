using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using YooAsset;


public class UIManager : ManagerBase<UIManager>
{
    //是否使用热更资源
	public bool UseYooAssetHotUpdate = true;
	private Canvas m_Canvas;
    public Canvas canvas
    {
        get { return m_Canvas; }
        set { m_Canvas = value; }
    }
    public List<UIBase> views = new List<UIBase>();
    public List<UIBase> cachedViews = new List<UIBase>();
	//层级栈，记录活跃面板的层级
	public Deque<UIBase> LayerStack = new Deque<UIBase>();
	// 历史栈（记录20个，只记录顺序）
	public Deque<UIBase> HistoryStack = new Deque<UIBase>();
	private Button mask;

	/// <summary>
	/// 创建遮罩
	/// </summary>
    public void CreateMask()
    {
        mask = Mask();
        mask.gameObject.SetActive(false);
        mask.onClick.AddListener(OnMaskClick);
    }
    private Button Mask()
    {
        var mask = new GameObject("Mask").AddComponent<Button>();
        mask.transform.SetParent(m_Canvas.transform, false);
        mask.transition = Selectable.Transition.None;
        var image = mask.gameObject.AddComponent<Image>();
        image.color = new Color(0f, 0f, 0f, 0.5f);
        mask.targetGraphic = image;
        var rt = (RectTransform)mask.transform;
        rt.anchorMax = Vector2.one;
        rt.anchorMin = Vector2.zero;
        rt.sizeDelta = new Vector2(200, 0);
        mask.gameObject.layer = LayerMask.NameToLayer("UI");
        return mask;
    }
    private void OnMaskClick()
    {
        if (LayerStack.Count == 0) return;

        //退出最上层的窗口
        Hide(LayerStack.Last);
    }


    private T Create<T>() where T : UIBase
    {
		// 1. 获取面板名称（通过反射或约定：T的类名 = Prefab名）
		string panelName = typeof(T).Name;
		if (string.IsNullOrEmpty(panelName))
		{
			Debug.LogError($"Create<T> 失败：面板名称为空，类型={typeof(T)}");
			return null;
		}

		T uiInstance = null;
		try
		{
            
			GameObject PanelPre =  LoadPanelPrefab(panelName);

			if (PanelPre == null)
				{
					Debug.LogError($"UIManager：找不到UI预制体 {panelName}");
                return null;
				}

				GameObject viewObj = GameObject.Instantiate(PanelPre, m_Canvas.transform, false);

				uiInstance = viewObj.GetComponent<T>();

				if (uiInstance == null)
				{
					Debug.LogError($"Prefab {panelName} 未挂载 {typeof(T)}");
					GameObject.Destroy(viewObj);
				return null;
				}

				uiInstance.panelName = panelName;
				uiInstance.GetTransform = viewObj.transform;
				uiInstance.m_gameObject = viewObj;

				Debug.Log($"UIManager Create 成功：{panelName}");
			

			
		}
		catch (Exception e)
		{
			Debug.LogException(e);
			return null;
		}

		return uiInstance;
	}





	private async Task<T> CreateAsync<T>() where T : UIBase
	{
		string panelName = typeof(T).Name;

		if (string.IsNullOrEmpty(panelName))
		{
			Debug.LogError($"Create<T> 失败：面板名称为空，类型={typeof(T)}");
			return null;
		}

		T uiInstance = null;

		try
		{
			// 调用异步加载预制体方法
			GameObject prefab = await LoadPanelPrefabAsync(panelName);

			if (prefab == null)
			{
				Debug.LogError($"UIManager：找不到UI预制体 {panelName}");
				return null;
			}

			// 实例化（主线程执行，无卡顿）
			GameObject viewObj = GameObject.Instantiate(prefab, m_Canvas.transform, false);

			uiInstance = viewObj.GetComponent<T>();

			if (uiInstance == null)
			{
				Debug.LogError($"Prefab {panelName} 未挂载 {typeof(T)}");
				GameObject.Destroy(viewObj);
				return null;
			}

			uiInstance.panelName = panelName;
			uiInstance.GetTransform = viewObj.transform;
			uiInstance.m_gameObject = viewObj;

			Debug.Log($"UIManager Create 成功：{panelName}");
		}
		catch (Exception e)
		{
			Debug.LogException(e);
			return null;
		}

		return uiInstance;
	}











	private bool IsType<T>(UIBase view) where T : UIBase
    {
        return view?.GetType() == typeof(T);
    }
    private T GetFromCache<T>() where T : UIBase
    {
        var view = (T)cachedViews.Find(IsType<T>);
        if (view != null)
        {
           cachedViews.Remove(view);
        }
        return view;
    }
    public void ClearCached()
    {
        foreach (var view in cachedViews)
        {
            if (view != null)
            {
                Destroy(view.GetTransform.gameObject);
            }
        }
        cachedViews.Clear();
    }
    public T Find<T>() where T : UIBase
    {
        return (T)views.Find(IsType<T>) ?? (T)LayerStack.FirstOrDefault(IsType<T>);
    }





    public void Show<T>() where T : UIBase
    {
		// 1. 优先查找已经存在且活跃的面板
		T existingPanel = Find<T>();
		if (existingPanel != null) {
			existingPanel.OnShow();
			return;
		}

		//查找缓存（隐藏）面板/创建面板
		var view = GetFromCache<T>() ?? Create<T>();
        if (view == null) return;
        BeforeShow(view);
        try
        {
            view.OnShow();
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
         
        }

    }



    public void Show<T, TArg>(TArg arg) where T : UIBase<TArg>, new()
    {
        var view = GetFromCache<T>() ?? Create<T>();
        if (view == null) return;
        BeforeShow(view);
        try
        {
            view.OnShow(arg);
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
        }
    }


    public void UpdateOrShow<T>() where T : UIBase, new()
    {
        var view = Find<T>() ?? GetFromCache<T>() ?? Create<T>();
        if (view == null) return;
        if (!view.GetTransform.gameObject.activeSelf)
        {
            BeforeShow(view);
        }
        try
        {
            view.OnShow();
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
        }

    }
    public void UpdateOrShow<T, TArg>(TArg arg) where T : UIBase<TArg>, new()
    {
        var view = Find<T>() ?? GetFromCache<T>() ?? Create<T>();
        if (view == null) return;
        if (!view.GetTransform.gameObject.activeSelf)
        {
            BeforeShow(view);
        }        
        try
        {
            view.OnShow(arg);
        }
        catch (System.Exception e)
        {
            Debug.LogException(e);
        }
    }
    private void BeforeShow(UIBase view)
    {
		
		switch (view.panelType)
        {
            case UIPanelType.Normal:

				// 隐藏其他面板（从倒数第一个开始，隐藏面板）
				for (int i = LayerStack.Count - 1; i >= 0; i--)
				{
					if(LayerStack[i].panelType==UIPanelType.Normal) Hide(LayerStack[i]);
				}
				// 把新面板加入栈
				LayerStack.AddLast(view);


				mask.gameObject.SetActive(false);
                view.GetTransform.SetAsLastSibling();
                views.Add(view);
                break;
            case UIPanelType.Pop:
                LayerStack.AddLast(view);
                //遮罩显示在窗口下一层
                mask.transform.SetAsLastSibling();
                mask.gameObject.SetActive(true);
                view.GetTransform.SetAsLastSibling();
                views.Add(view);
                break;
            case UIPanelType.Fix:
                views.Add(view);
                view.GetTransform.SetAsLastSibling();
                break;

        }
        view.GetTransform.gameObject.SetActive(true);
    }

    /// <summary>
    /// 隐藏UI
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public void Hide<T>() where T : UIBase
    {
        var view=   views.Find(view => view.GetType() == typeof(T));
		if (view == null)
		{
			Debug.LogWarning($"Hide<T> 失败：未找到活跃面板 {typeof(T).Name}");
			return;
		}
		Hide(view);
	}
    public void HideViews(UIPanelType viewType)
    {
        for (int i = views.Count - 1; i >= 0; i--)
        {
            if (views[i].panelType == viewType)
            {
                Hide(views[i]);
            }
        }
    }
    public void HideAll()
    {
        foreach (var view in views)
        {
            view.OnHide();
            view.GetTransform.gameObject.SetActive(false);
            cachedViews.Add(view);
        }
        views.Clear();
        LayerStack.Clear();
        mask.gameObject.SetActive(false);
    }


	/// <summary>
	/// 隐藏面板（放入缓存列表）
	/// </summary>
	/// <param name="view"></param>
    public void Hide(UIBase view)
    {
        if (view == null) return;

        view.OnHide();
		view.gameObject.SetActive(false);
		AfterHide(view);
    }



    public virtual void AfterHide(UIBase view)
    {
        // 无论什么类型，先从views移除、加入缓存
        if (views.Contains(view))
        {
            views.Remove(view);
        }
        if (!cachedViews.Contains(view))
        {
            cachedViews.Add(view);
        }
		Debug.Log($"【UIManager】{view}已经关闭/隐藏");
		switch (view.panelType)
        {
            case UIPanelType.Normal:
                // 非栈顶Normal面板也处理
                if (LayerStack.Contains(view))
                {
                    LayerStack.Remove(view);
                    // 显示下一个Normal面板(因为我目前设置的是只显示一个Normal,所以这个目前基本不会用到)
                    for (int i = LayerStack.Count - 1; i >= 0; i--)
                    {
                        if (LayerStack[i].panelType == UIPanelType.Normal)
                        {
                            LayerStack[i].m_gameObject.SetActive(true);
                            LayerStack[i].OnShow();
                            views.Add(LayerStack[i]);
                            break;
                        }
                    }
                }
                break;
            case UIPanelType.Pop:
				// 非栈顶Pop面板也处理
				if (LayerStack.Contains(view))
				{
					LayerStack.Remove(view);
				}

				// 2. 判断栈中是否还有其他 Pop 面板
				bool hasOtherPop = HasPopPanelInLayerStack();
				if (!hasOtherPop)
				{
					// 没有其他 Pop 面板 → 隐藏 Mask
					mask.gameObject.SetActive(false);

					// 3. 恢复被 Mask 遮挡的 Normal 面板（栈中最后一个 Normal 面板）
					var lastNormalPanel = LayerStack.LastOrDefault(v => v.panelType == UIPanelType.Normal);
					if (lastNormalPanel != null && !lastNormalPanel.m_gameObject.activeSelf)
					{
						lastNormalPanel.m_gameObject.SetActive(true);
						lastNormalPanel.OnShow();
						views.Add(lastNormalPanel);
					}
				}
				break;
            case UIPanelType.Fix:
                // Fix面板不入栈，仅移除views、加入缓存
                break;
        }
    }


	// UIManager 类中新增辅助方法：判断栈中是否还有 Pop 面板
	private bool HasPopPanelInLayerStack()
	{
		return LayerStack.Any(view => view != null && view.panelType == UIPanelType.Pop);
	}


    public void UIBaseDestroy(UIBase view)
    {
		if (views.Contains(view))
		{
			views.Remove(view);
		}
        if (LayerStack.Contains(view))
        {
            LayerStack.Remove(view);

		}
		if (cachedViews.Contains(view))
		{
			cachedViews.Remove(view);
		}
	}












	#region 跟随面板新增

	/// <summary>
	/// 非泛型创建面板（供内部使用）
	/// </summary>
	public UIBase Create(Type panelType)
	{
		if (!typeof(UIBase).IsAssignableFrom(panelType))
		{
			Debug.LogError($"Create 失败：{panelType.Name} 不是 UIBase 的子类");
			return null;
		}

		// 通过反射调用泛型私有方法 Create<T>()
		var method = typeof(UIManager).GetMethod("Create", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance);
		if (method == null) return null;
		var genericMethod = method.MakeGenericMethod(panelType);
		return genericMethod.Invoke(this, null) as UIBase;
	}

	/// <summary>
	/// 非泛型显示面板（无参数）
	/// </summary>
	public void Show(Type panelType)
	{
		var view = GetFromCache(panelType) ?? Create(panelType);
		if (view == null) return;
		BeforeShow(view);
		try
		{
			view.OnShow();
		}
		catch (System.Exception e)
		{
			Debug.LogException(e);
		}
	}

	/// <summary>
	/// 非泛型显示面板（带参数，用于 UIBase<T>）
	/// </summary>
	public void Show(Type panelType, object arg)
	{
		var view = GetFromCache(panelType) ?? Create(panelType);
		if (view == null) return;
		BeforeShow(view);
		try
		{
			// 尝试调用泛型 OnShow(T)
			var method = view.GetType().GetMethod("OnShow", new[] { arg.GetType() });
			if (method != null)
				method.Invoke(view, new[] { arg });
			else
				view.OnShow(); // fallback 到无参
		}
		catch (System.Exception e)
		{
			Debug.LogException(e);
		}
	}

	/// <summary>
	/// 从缓存中查找面板（非泛型）
	/// </summary>
	private UIBase GetFromCache(Type panelType)
	{
		return cachedViews.Find(v => v != null && v.GetType() == panelType);
	}



	#endregion














	/// <summary>
	/// 加载界面Prefab
	/// </summary>
	/// <param name="panelName">界面名称</param>
	/// <param name="finishCallback">加载完成回调</param>
	public virtual void Load(string panelName, Action<GameObject> finishCallback)
    {
        GameObject prefab = Resources.Load("Pre/UI/" + panelName) as GameObject;
       // GameObject prefab = YooAssetManager.LoadAsset<GameObject>(panelName);
        GameObject instantiatePrefab = GameObject.Instantiate<GameObject>(prefab);
        if (finishCallback != null)
            finishCallback(instantiatePrefab);

      

	}


	/// <summary>
	/// 检测指定面板是否已加载
	/// <summary>
	public bool IsPanelLoaded<T>() where T : UIBase, new()
	{
		T panel = new T();
		var loadedPanel = views.FirstOrDefault(v => v is T);
		return loadedPanel != null;
	}




	//同步加载（加载完成前主线程不动）
	private GameObject LoadPanelPrefab(string panelName)
	{
		GameObject prefab = null;

		// 优先 YooAssets
		if (UseYooAssetHotUpdate && Launch.Instance.IsYooAssetsInitialized)
		{
			try
			{
               
				var handle = YooAssets.LoadAssetSync<GameObject>(panelName);

				if (handle.Status == EOperationStatus.Succeed)
				{
					prefab = handle.AssetObject as GameObject;

					if (prefab != null)
					{
						Debug.Log($"[UIManager] YooAssets加载UI成功：{panelName}");
						return prefab;
					}
				}
			}
			catch (Exception e)
			{
				Debug.LogWarning($"YooAssets加载失败：{panelName}  -> {e.Message}");
			}
		}

		// fallback Resources
		prefab = Resources.Load<GameObject>($"Pre/UI/{panelName}");

		if (prefab != null)
		{
			Debug.Log($"[UIManager] Resources加载UI：{panelName}");
		}

		return prefab;
	}


    //异步加载
	private async Task<GameObject> LoadPanelPrefabAsync(string panelName)
	{
		GameObject prefab = null;

		// YooAssets
		if (UseYooAssetHotUpdate && Launch.Instance.IsYooAssetsInitialized)
		{
			var handle = YooAssets.LoadAssetAsync<GameObject>(panelName);

			await handle.Task;

			if (handle.Status == EOperationStatus.Succeed)
			{
				prefab = handle.AssetObject as GameObject;

				if (prefab != null)
				{
					Debug.Log($"[UIManager] YooAssets加载UI成功：{panelName}");
					return prefab;
				}
			}
		}

	
		ResourceRequest request =  Resources.LoadAsync<GameObject>($"Pre/UI/{panelName}");
	
        while (!request.isDone)
			await Task.Yield();

		prefab = request.asset as GameObject;

		if (prefab != null)
		{
			Debug.Log($"[UIManager] Resources加载UI：{panelName}");
		}

		return prefab;
	}








}
