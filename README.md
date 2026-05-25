UI 框架说明文档
基于 Unity 的 UI 管理框架，提供面板生命周期管理、事件自动解绑、层级栈管理、资源加载等功能。

功能特性
面板类型支持：全屏面板（Normal）、固定面板（Fix）、弹窗面板（Pop）

生命周期管理：OnLoad、OnShow、OnHide、Close

事件自动解绑：防止内存泄漏，自动清理 UI 事件监听

层级栈管理：支持面板历史栈，自动处理面板显示/隐藏逻辑

附属面板：支持面板附加子面板功能

资源加载：支持 YooAsset 热更新 + Resources 双重加载机制

空引用防护：增强的组件查找和空引用检查

文件结构
text
├── UIBase.cs          # UI 基类，所有 UI 面板需继承此类
└── UIManager.cs       # UI 管理器，负责面板的创建、显示、隐藏、缓存
快速开始
1. 创建 UI 面板
csharp
public class MainPanel : UIBase
{
    private Button startBtn;
    private Text scoreText;

    public override void OnLoad()
    {
        // 获取 UI 组件
        startBtn = GetButtonByName("StartBtn");
        scoreText = GetTextByName("ScoreText");
        
        // 注册事件
        RegisterButtonEvent("StartBtn", OnStartClick);
    }

    public override void OnShow()
    {
        // 面板显示时调用
        Debug.Log("MainPanel Show");
    }

    public override void OnHide()
    {
        // 面板隐藏时调用
        Debug.Log("MainPanel Hide");
    }

    private void OnStartClick(string btnName)
    {
        Debug.Log("Start Button Clicked");
    }
}
2. 显示面板
csharp
// 无参数显示
UIManager.Instance.Show<MainPanel>();

// 带参数显示（需继承 UIBase<T>）
UIManager.Instance.Show<DetailPanel, int>(100);
3. 隐藏面板
csharp
// 隐藏指定类型面板
UIManager.Instance.Hide<MainPanel>();

// 隐藏所有面板
UIManager.Instance.HideAll();

// 按类型隐藏
UIManager.Instance.HideViews(UIPanelType.Pop);
4. 面板类型设置
csharp
public class SettingPanel : UIBase
{
    private void Awake()
    {
        panelType = UIPanelType.Pop;  // 设置为弹窗类型
    }
}
面板类型说明
类型	说明
Normal	全屏面板，同时只会显示一个，新面板会隐藏上一个
Fix	固定面板，不参与层级栈管理，始终可见（如顶部状态栏）
Pop	弹窗面板，带遮罩层，支持多个叠加显示
附属面板功能
csharp
// 在当前面板附加一个固定面板
UIManager.Instance.Show<MainPanel>();
var tipPanel = UIManager.Instance.Show<TipPanel>();
AttachPanel(tipPanel);

// 显示/隐藏附属面板
ShowAttachedPanels();
HideAttachedPanels();

// 移除附属面板
DetachPanel(tipPanel);
组件查找 API
csharp
// 获取组件
Button btn = GetButtonByName("BtnName");
Text text = GetTextByName("TextName");
Image img = GetImageByName("ImgName");
Slider slider = GetSliderByName("SliderName");
Toggle toggle = GetToggleByName("ToggleName");
InputField input = GetInputFieldByName("InputName");
Dropdown dropdown = GetDropdownByName("DropdownName");

// 获取 Transform/GameObject
Transform trans = GetTransformByName("ObjName");
GameObject obj = GetGameObjectByName("ObjName");
事件注册
csharp
// Button 事件
RegisterButtonEvent("BtnName", (btnName) => { });

// Slider 事件
RegisterSliderEvent("SliderName", (value) => { });

// Toggle 事件
RegisterToggleEvent("ToggleName", (isOn) => { });
RegisterToggleEvent("ToggleName", (name, isOn) => { });

// InputField 事件
RegisterInputFieldOnEditEvent("InputName", (value) => { });
RegisterInputFieldOnChangedEvent("InputName", (value) => { });

// Dropdown 事件
RegisterDropdownEvent("DropdownName", (index) => { });
生命周期
方法	调用时机
Awake	MonoBehaviour 初始化
Start	第一次启用前
OnLoad	Start 中调用，用于组件初始化
OnShow	面板显示时调用
OnHide	面板隐藏时调用
Close	关闭面板，根据类型决定销毁或隐藏
OnDestroy	销毁时自动解绑所有事件
泛型面板（带参数）
csharp
public class DetailPanel : UIBase<int>
{
    public override void OnLoad() { }
    public override void OnShow() { }
    public override void OnHide() { }
    
    public override void OnShow(int id)
    {
        Debug.Log($"显示详情，ID: {id}");
    }
}

// 使用
UIManager.Instance.Show<DetailPanel, int>(100);
资源加载配置
csharp
// 切换资源加载方式
UIManager.Instance.UseYooAssetHotUpdate = true;  // 使用 YooAsset 热更新
UIManager.Instance.UseYooAssetHotUpdate = false; // 使用 Resources 加载
预制体路径规范：

Resources 模式：Resources/Pre/UI/{PanelName}.prefab

YooAsset 模式：包名为 {PanelName}

注意事项
所有 UI 面板必须继承 UIBase 或其泛型版本

预制体名称必须与类名一致

预制体必须挂载对应的 UI 脚本组件

事件会自动解绑，无需手动清理

弹窗类型面板关闭时会自动销毁 GameObject

请确保 Canvas 组件已正确设置到 UIManager

依赖
YooAsset（可选，用于热更新）

Unity.VisualScripting

自定义 ManagerBase<T> 单例基类

自定义 Deque<T> 双端队列