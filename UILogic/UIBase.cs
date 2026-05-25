using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;



public enum UIPanelType
{
	Normal,// 全屏
	Fix,   // 固定
	Pop,   // 弹窗
}

// 补充：事件解绑工具（解决内存泄漏）
public class UIEventHelper
{




	public static void RemoveButtonListener(Button btn)
	{
		if (btn != null) btn.onClick.RemoveAllListeners();
	}

	public static void RemoveSliderListener(Slider slider)
	{
		if (slider != null) slider.onValueChanged.RemoveAllListeners();
	}

	public static void RemoveToggleListener(Toggle toggle)
	{
		if (toggle != null) toggle.onValueChanged.RemoveAllListeners();
	}

	public static void RemoveInputFieldListener(InputField input)
	{
		if (input != null)
		{
			input.onEndEdit.RemoveAllListeners();
			input.onValueChanged.RemoveAllListeners();
		}
	}

	public static void RemoveDropdownListener(Dropdown dropdown)
	{
		if (dropdown != null) dropdown.onValueChanged.RemoveAllListeners();
	}
}

/// <summary>
/// UI基类：保留原有能力 + 空引用防护 + Mono兼容 + 事件自动解绑
/// </summary>
public abstract class UIBase : MonoBehaviour // 改为继承MonoBehaviour，解决空引用核心问题
{
	private string m_panelName = "";
	public string panelName
	{
		get => m_panelName;
		set
		{
			if (m_panelName == value) return;
			m_panelName = value;
		}
	}

	private UIPanelType type;
	public UIPanelType panelType { get => type; set => type = value; }

	private List<string> obj_name;
	public List<string> gameObject_name
	{
		get => obj_name;
		set
		{
			if (obj_name == value) return;
			obj_name = value;
		}
	}

	// 兼容原有逻辑：优先使用Mono的transform，避免手动赋值
	private Transform m_transform;
	public Transform GetTransform
	{
		get => m_transform ? m_transform : transform;
		set
		{
			if (m_transform == value) return;
			m_transform = value;
		}
	}

	// 兼容原有逻辑：优先使用Mono的gameObject
	public GameObject m_gameObject
	{
		get => gameObject;
		set { } // 空实现，兼容原有赋值逻辑
	}

	// 存储已绑定的事件组件，用于自动解绑
	private List<Component> m_eventComponents = new List<Component>();



	// 新增：附属面板列表（仅 Normal 面板使用）
	private List<UIBase> attachedPanels = new List<UIBase>();

	// 新增：注册附属面板
	public void AttachPanel(UIBase panel)
	{
		if (panel == null || attachedPanels.Contains(panel)) return;
		attachedPanels.Add(panel);
		// 确保附属面板类型为 Fix（避免干扰 Normal/Pop 逻辑）
		panel.panelType = UIPanelType.Fix;
		// 如果当前面板已经处于显示状态，立即显示附属面板
		if (gameObject.activeSelf && panel.gameObject != null && !panel.gameObject.activeSelf)
		{
			UIManager.Instance.Show(panel.GetType());
		}
	}

	// 新增：移除附属面板
	public void DetachPanel(UIBase panel)
	{
		if (panel != null && attachedPanels.Contains(panel))
		{
			attachedPanels.Remove(panel);
			// 如果当前面板已隐藏，附属面板也隐藏（可选）
			if (!gameObject.activeSelf && panel.gameObject.activeSelf)
				UIManager.Instance.Hide(panel);
		}
	}

	// 修改 OnShow：显示时同时显示所有附属面板
	/// <summary>
	/// 显示所有附属面板（子类可在 OnShow 中调用）
	/// </summary>
	protected void ShowAttachedPanels()
	{
		foreach (var panel in attachedPanels)
		{
			if (panel != null && !panel.gameObject.activeSelf)
			{
				UIManager.Instance.Show(panel.GetType());
			}
		}
	}

	/// <summary>
	/// 隐藏所有附属面板（子类可在 OnHide 中调用）
	/// </summary>
	protected void HideAttachedPanels()
	{
		foreach (var panel in attachedPanels)
		{
			if (panel != null && panel.gameObject.activeSelf)
			{
				UIManager.Instance.Hide(panel);
			}
		}
	}








	#region 生命周期（兼容原有逻辑 + 新增Mono生命周期）
	protected virtual void Awake()
	{
		// 自动初始化面板名称（兼容原有构造函数赋值）
		if (string.IsNullOrEmpty(panelName))
			panelName = gameObject.name;

		// 空引用防护：初始化Transform
		GetTransform = transform;
	}

	protected virtual void Start()
	{
		// 在Start中触发（确保组件已加载）
		OnLoad();
	}

	/// <summary>
	/// 加载回调（兼容原有逻辑）
	/// </summary>
	public abstract void OnLoad();

	/// <summary>
	/// 显示回调（兼容原有逻辑）
	/// </summary>
	public abstract void OnShow();

	/// <summary>
	/// 隐藏回调（兼容原有逻辑）
	/// </summary>
	public abstract void OnHide();

	/// <summary>
	/// 关闭当前界面（兼容原有逻辑）
	/// </summary>
	public virtual void Close()
	{

		if (panelType == UIPanelType.Pop)
		{
			UIManager.Instance.Hide(this);
			Destroy(gameObject);
		}
		else
		{
			UIManager.Instance.Hide(this);
		}


		Debug.Log($"面板 {panelName} 已关闭");
	}

	/// <summary>
	/// 销毁回调：自动解绑所有事件，解决内存泄漏
	/// </summary>
	public virtual void OnDestroy()
	{
		// 1. 解绑当前面板的所有事件（
		UnbindAllEvents();
		UIManager.Instance.UIBaseDestroy(this);


		//// 2. 确保当前面板从 UIManager 的活跃列表/栈中移除
		//UIManager.Instance.Hide(this);

		//// 3. 【关键】仅从缓存中移除当前面板
		//if (UIManager.Instance.cachedViews.Contains(this))
		//{
		//	UIManager.Instance.cachedViews.Remove(this);
		//}

		// 4. 日志提示
		Debug.Log($"面板 {panelName} 被销毁，已清理自身资源");
	}

	protected virtual void OnDestroyGameObject()
	{
		OnDestroy();
		if (gameObject != null)
			Destroy(gameObject);
	}

	public virtual void Hidden()
	{
		if (GetTransform != null && GetTransform.parent != null)
		{
			GetTransform.parent = null;
			Destroy(gameObject);
		}
	}
	#endregion

	#region 核心优化：空引用防护 + 组件查找增强
	public GameObject GetGameObject()
	{
		return gameObject; // 直接返回Mono的gameObject，避免空引用
	}

	public void SetActive(bool isActive)
	{
		if (gameObject != null) // 空引用防护
			gameObject.SetActive(isActive);
	}

	public GameObject GetGameObjectByName(string name, Transform rootTrans = null)
	{
		var trans = GetTransformByName(name, rootTrans);
		return trans ? trans.gameObject : null;
	}

	public Transform GetTransformByName(string name, Transform rootTrans = null)
	{
		// 空引用防护
		if (string.IsNullOrEmpty(name))
		{
			Debug.LogError($"UIBase.GetTransformByName: 名称为空！面板={panelName}");
			return null;
		}

		rootTrans = rootTrans ? rootTrans : GetTransform;
		if (rootTrans == null)
		{
			Debug.LogError($"UIBase.GetTransformByName: 根节点为空！面板={panelName}，查找名称={name}");
			return null;
		}

		return SeekTransformByName(rootTrans, name);
	}

	// 保留原有SeekTransformByName逻辑，新增日志
	public Transform SeekTransformByName(Transform root, string name)
	{
		if (!root || string.IsNullOrEmpty(name))
		{
			Debug.LogWarning($"UIBase.SeekTransformByName: 根节点/名称为空！面板={panelName}，查找名称={name}");
			return null;
		}

		if (root.name == name) return root;

		Transform findResult = root.Find(name);
		if (findResult != null) return findResult;

		for (int i = 0; i < root.childCount; i++)
		{
			var child = root.GetChild(i);
			var res = SeekTransformByName(child, name);
			if (res != null) return res;
		}

		Debug.LogWarning($"UIBase.SeekTransformByName: 未找到节点！面板={panelName}，查找名称={name}");
		return null;
	}
	#endregion

	#region 组件查找（保留原有逻辑 + 空引用防护）
	public void SetToLayer(int layer)
	{
		if (gameObject != null) // 空引用防护
			CommonFunctions.SetLayer(gameObject, layer);
	}

	public void SetParent(GameObject parentObj)
	{
		if (parentObj == null)
		{
			transform.SetParent(null, false);
		}
		else
		{
			int parentLayer = parentObj.layer;
			SetToLayer(parentLayer);
			transform.SetParent(parentObj.transform, false);
		}
	}

	public void SetParent(GameObject childObj, GameObject parentObj)
	{
		if (childObj != null && parentObj != null) // 空引用防护
			childObj.transform.SetParent(parentObj.transform, false);
	}

	public GameObject SeekGameObjectByName(GameObject root, string name)
	{
		if (root == null)
		{
			Debug.LogError($"UIBase.SeekGameObjectByName: 根节点为空！面板={panelName}，查找名称={name}");
			return null;
		}

		Transform seekTrans = SeekTransformByName(root.transform, name);
		return seekTrans ? seekTrans.gameObject : null;
	}

	public Component GetComponentByName(string objName, string componentName, Transform rootTrans = null)
	{
		// 空引用防护
		if (string.IsNullOrEmpty(objName) || string.IsNullOrEmpty(componentName))
		{
			Debug.LogError($"UIBase.GetComponentByName: 参数为空！面板={panelName}，对象名={objName}，组件名={componentName}");
			return null;
		}

		rootTrans = rootTrans ? rootTrans : GetTransform;
		Transform objTrans = Find(objName, rootTrans);
		if (objTrans == null)
		{
			Debug.LogError($"UIBase.GetComponentByName: 未找到对象！面板={panelName}，对象名={objName}");
			return null;
		}

		GameObject obj = objTrans.gameObject;
		var component = obj.GetComponent(componentName);
		if (component == null)
			Debug.LogError($"UIBase.GetComponentByName: 未找到组件！面板={panelName}，对象名={objName}，组件名={componentName}");

		return component;
	}

	public Transform Find(string name, Transform rootTrans = null)
	{
		rootTrans = rootTrans ? rootTrans : GetTransform;
		return Find(rootTrans, name);
	}

	public static Transform Find(Transform root, string path)
	{
		if (root == null) return null;

		string[] arr = path.Split('/');
		return _Find(root, arr, 0);
	}

	private static Transform _Find(Transform trans, string[] path, int index)
	{
		if (trans.name == path[index])
		{
			index++;
			if (index >= path.Length) return trans;
		}

		int count = trans.childCount;
		for (int i = 0; i < count; i++)
		{
			Transform tmp = _Find(trans.GetChild(i), path, index);
			if (tmp != null) return tmp;
		}

		return null;
	}
	#endregion

	#region UI组件获取（保留原有逻辑 + 空引用防护 + 事件记录）
	public BoxCollider GetBoxColliderByName(string objName, Transform rootTrans = null)
	{
		var comp = GetComponentByName(objName, "BoxCollider", rootTrans) as BoxCollider;
		return comp;
	}

	public Rigidbody GetRigidbodyByName(string objName, Transform rootTrans = null)
	{
		var comp = GetComponentByName(objName, "Rigidbody", rootTrans) as Rigidbody;
		return comp;
	}

	public Text GetTextByName(string objName, Transform rootTrans = null)
	{
		var comp = GetComponentByName(objName, "Text", rootTrans) as Text;
		return comp;
	}

	public Button GetButtonByName(string objName, Transform rootTrans = null)
	{
		var comp = GetComponentByName(objName, "Button", rootTrans) as Button;
		if (comp != null) m_eventComponents.Add(comp); // 记录事件组件
		return comp;
	}
	public Scrollbar GetScrollbarByName(string objName, Transform rootTrans = null)
	{
		var comp = GetComponentByName(objName, "Scrollbar", rootTrans) as Scrollbar;
		return comp;
	}


	public Image GetImageByName(string objName, Transform rootTrans = null)
	{
		var comp = GetComponentByName(objName, "Image", rootTrans) as Image;
		return comp;
	}

	public Toggle GetToggleByName(string objName, Transform rootTrans = null)
	{
		var comp = GetComponentByName(objName, "Toggle", rootTrans) as Toggle;
		if (comp != null) m_eventComponents.Add(comp); // 记录事件组件
		return comp;
	}

	public ToggleGroup GetToggleGroupByName(string objName, Transform rootTrans = null)
	{
		var comp = GetComponentByName(objName, "ToggleGroup", rootTrans) as ToggleGroup;
		return comp;
	}

	public Slider GetSliderByName(string objName, Transform rootTrans = null)
	{
		var comp = GetComponentByName(objName, "Slider", rootTrans) as Slider;
		if (comp != null) m_eventComponents.Add(comp); // 记录事件组件
		return comp;
	}

	public RectTransform GetRectTransformByName(string objName, Transform rootTrans = null)
	{
		var comp = GetComponentByName(objName, "RectTransform", rootTrans) as RectTransform;
		return comp;
	}

	public Animation GetAnimationByName(string objName, Transform rootTrans = null)
	{
		var comp = GetComponentByName(objName, "Animation", rootTrans) as Animation;
		return comp;
	}

	public AudioSource GetAudioSourceByName(string objName, Transform rootTrans = null)
	{
		var comp = GetComponentByName(objName, "AudioSource", rootTrans) as AudioSource;
		return comp;
	}

	public InputField GetInputFieldByName(string objName, Transform rootTrans = null)
	{
		var comp = GetComponentByName(objName, "InputField", rootTrans) as InputField;
		if (comp != null) m_eventComponents.Add(comp); // 记录事件组件
		return comp;
	}

	// 修复原有拼写错误：Dropdrow → Dropdown
	public Dropdown GetDropdownByName(string objName, Transform rootTrans = null)
	{
		var comp = GetComponentByName(objName, "Dropdown", rootTrans) as Dropdown;
		if (comp != null) m_eventComponents.Add(comp); // 记录事件组件
		return comp;
	}

	public RawImage GetRawImageByName(string objName, Transform rootTrans = null)
	{
		var comp = GetComponentByName(objName, "RawImage", rootTrans) as RawImage;
		return comp;
	}
	#endregion

	#region 事件绑定（保留原有逻辑 + 自动解绑）
	public void RegisterButtonEvent(string btnName, Action<string> onClick, Transform rootTrans = null)
	{
		Button _btn = GetButtonByName(btnName, rootTrans);
		if (_btn == null) return;

		_btn.onClick.RemoveAllListeners();
		_btn.onClick.AddListener(() => onClick(btnName));
	}

	public void RegisterSliderEvent(string sliderName, Action<float> onClick, Transform rootTrans = null)
	{
		Slider _slider = GetSliderByName(sliderName, rootTrans);
		if (_slider == null) return;

		_slider.onValueChanged.AddListener((float value) => onClick(value));
	}

	public void RegisterSliderEvent(Slider slider, Action<float> onClick, Transform rootTrans = null)
	{
		if (slider == null) return;

		slider.onValueChanged.AddListener((float value) => onClick(value));
		m_eventComponents.Add(slider);
	}

	public void RegisterToggleEvent(string toggleName, Action<bool> onClick, Transform rootTrans = null)
	{
		Toggle _toggle = GetToggleByName(toggleName, rootTrans);
		if (_toggle == null) return;

		_toggle.onValueChanged.AddListener((bool isOn) => onClick(isOn));
	}

	public void RegisterToggleEvent(string toggleName, Action<string, bool> onClick, Transform rootTrans = null)
	{
		Toggle _toggle = GetToggleByName(toggleName, rootTrans);
		if (_toggle == null) return;

		_toggle.onValueChanged.AddListener((bool isOn) => onClick(toggleName, isOn));
	}

	public void RegisterInputFieldOnEditEvent(string inputFieldName, Action<string> onClick, Transform rootTrans = null)
	{
		InputField _inputField = GetInputFieldByName(inputFieldName, rootTrans);
		if (_inputField == null) return;

		_inputField.onEndEdit.AddListener((string call) => onClick(call));
	}

	public void RegisterInputFieldOnChangedEvent(string inputFieldName, Action<string> onClick, Transform rootTrans = null)
	{
		InputField _inputField = GetInputFieldByName(inputFieldName, rootTrans);
		if (_inputField == null) return;

		_inputField.onValueChanged.AddListener((string call) => onClick(call));
	}

	// 修复原有拼写错误：Dropdrow → Dropdown
	public void RegisterDropdownEvent(string dropdownName, Action<int> onClick, Transform rootTrans = null)
	{
		Dropdown _dropdown = GetDropdownByName(dropdownName, rootTrans);
		if (_dropdown == null) return;

		_dropdown.onValueChanged.AddListener((int call) => onClick(call));
	}

	public void RegisterDropdownEvent(Dropdown dropdown, Action<int> onClick, Transform rootTrans = null)
	{
		if (dropdown == null) return;

		dropdown.onValueChanged.AddListener((int call) => onClick(call));
		m_eventComponents.Add(dropdown);
	}

	/// <summary>
	/// 自动解绑所有已注册的事件（解决内存泄漏核心）
	/// </summary>
	private void UnbindAllEvents()
	{
		foreach (var comp in m_eventComponents)
		{
			switch (comp)
			{
				case Button btn: UIEventHelper.RemoveButtonListener(btn); break;
				case Slider slider: UIEventHelper.RemoveSliderListener(slider); break;
				case Toggle toggle: UIEventHelper.RemoveToggleListener(toggle); break;
				case InputField input: UIEventHelper.RemoveInputFieldListener(input); break;
				case Dropdown dropdown: UIEventHelper.RemoveDropdownListener(dropdown); break;
			}
		}
		m_eventComponents.Clear();
	}
	#endregion
}

/// <summary>
/// 泛型基类（兼容原有逻辑）
/// </summary>
public abstract class UIBase<T> : UIBase
{
	public void Show(T arg)
	{
		OnShow(arg);
	}

	public virtual void OnShow(T arg) => OnShow();
}

