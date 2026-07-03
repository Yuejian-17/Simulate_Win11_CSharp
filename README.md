# Simulate_Win11

一个基于 WPF（.NET Framework 4.7.2）的 Windows 11 桌面模拟器，提供了完整的桌面环境、任务栏、开始菜单以及多个内置应用程序。

---

## 目录

- [功能特性](#功能特性)
- [运行环境](#运行环境)
- [快速开始](#快速开始)
- [项目文件结构](#项目文件结构)
- [内置应用说明](#内置应用说明)
- [核心模块说明](#核心模块说明)
- [使用说明](#使用说明)
- [配置与数据持久化](#配置与数据持久化)

---

## 功能特性

- **开机动画**：水滴飞过并带有十字光芒的启动动画，支持按任意键/点击鼠标进入桌面
- **桌面环境**：支持壁纸设置、桌面图标（拖拽移动、双击打开、右键删除）
- **任务栏**：白色任务栏，显示应用图标按钮、系统时钟、系统托盘区域
- **开始菜单**：弹出式开始菜单，包含固定应用图标、所有应用列表、用户头像和用户名
- **窗口管理**：多窗口支持，可拖拽移动、最小化/最大化/关闭，窗口 Z 轴排序
- **虚拟文件系统（VFS）**：在内存中模拟文件系统，支持文件和文件夹的增删改查，数据持久化到 JSON 文件
- **用户设置**：用户名和头像的记忆功能，支持切换头像并持久化

---

## 运行环境

| 项目 | 要求 |

| 操作系统 | Windows 10 / 11 |
| 开发框架 | .NET Framework 4.7.2 |
| IDE | Visual Studio 2019+ |
| 外部依赖 | Microsoft.Web.WebView2（用于浏览器应用） |

---

## 快速开始

1. 使用 Visual Studio 打开项目解决方案文件 `Simulate_Win11.slnx`
2. 还原 NuGet 包（WebView2 依赖）
3. 按 `F5` 或点击"启动"运行项目
4. 等待开机动画播放完毕，按任意键或点击鼠标进入桌面
5. 双击桌面图标或点击任务栏应用按钮启动应用

---

## 项目文件结构

```shell
Simulate_Win11/
├── Icon/                          # 应用图标资源
│   ├── 记事本.png
│   ├── 终端.png
│   ├── 浏览器.png
│   ├── 计算器.png
│   ├── 地图生成器.png
│   ├── 迷宫游戏.png
│   ├── 设置.png
│   ├── 此电脑.png
│   ├── 文件管理器.png
│   ├── 回收站.png
│   └── 天气.png
│
├── MapTile/                       # 地图生成器瓦片集
│   ├── Tile0.jpg ~ Tile9.jpg
│
├── OtherFile/
│   ├── 开始菜单/                   # 用户头像图片
│   │   ├── user_1.jpg
│   │   └── user_01.jpg ~ user_08.jpg
│   └── 开机动画/                   # 开机动画素材
│       ├── association.png
│       ├── background.png
│       └── 圆环.png
│
├── Properties/                    # 项目属性
│   ├── AssemblyInfo.cs
│   ├── Resources.Designer.cs
│   ├── Resources.resx
│   ├── Settings.Designer.cs
│   └── Settings.settings
│
├── TestFile/                      # 测试文件
│   └── 光效测试.html
│
├── TextFile/                      # 文档目录
│   ├── README.md                  # 本使用说明文档
│   ├── Requirements_Document.md
│   ├── Task.md
│   └── KF.md
│
├── App.config                     # 应用配置文件
├── Simulate_Win11.csproj          # 项目文件
├── Simulate_Win11.slnx            # 解决方案文件
│
│   # === 核心模块 ===
├── App.xaml / App.xaml.cs         # 应用程序入口，启动流程控制
├── AppStatic.cs                   # 全局虚拟文件系统访问入口
├── AppExtensions.cs               # VFS 持久化与文件操作扩展
├── AppRegistry.cs                 # 应用注册表（应用列表与元数据）
├── IApp.cs                        # 应用接口定义
│
│   # === 桌面与窗口 ===
├── MainWindow.xaml / .cs          # 主窗口（桌面、任务栏、开始菜单）
├── AppWindow.xaml / .cs           # 应用窗口模板（标题栏、拖拽、动画）
├── DesktopIcon.xaml / .cs         # 桌面图标控件（拖拽、双击、右键菜单）
├── WindowManager.cs               # 窗口管理器（Z轴排序、激活跟踪）
├── DesktopSettingsStore.cs        # 桌面设置持久化存储
├── IconLayoutData.cs              # 图标布局数据模型
├── BootScreen.xaml / .cs          # 开机动画（水滴飞行、光芒、涟漪）
│
│   # === 内置应用 ===
├── NotepadApp.xaml / .cs          # 记事本（文本编辑、菜单栏、状态栏）
├── TerminalApp.xaml / .cs         # 终端（命令行模拟、VFS集成）
├── BrowserApp.xaml / .cs          # 浏览器（WebView2、网络状态检测）
├── CalculatorApp.xaml / .cs       # 计算器（MVVM模式、四则运算）
├── MapGeneratorApp.xaml / .cs     # 地图生成器（WFC算法、瓦片地图）
├── MazeGameApp.xaml / .cs         # 迷宫游戏（DFS生成、键盘控制）
├── FileExplorer.xaml / .cs        # 文件浏览器（目录树、文件列表、导航）
├── RecycleBinApp.xaml / .cs       # 回收站（文件还原、清空）
├── SettingsWindow.xaml / .cs      # 设置窗口（头像、用户名、壁纸）
│
│   # === 对话框 ===
├── ConfirmationDialog.xaml / .cs  # 确认对话框（关机/删除确认）
├── TextInputDialog.xaml / .cs     # 文本输入/保存对话框
├── FileOpenDialog.xaml / .cs      # 文件打开对话框
│
│   # === 虚拟文件系统 ===
├── VirtualFileSystem.cs           # 虚拟文件系统核心
├── VFSItem.cs                     # 文件系统项基类
├── VFSFile.cs                     # 文件节点
├── VFSFolder.cs                   # 文件夹节点
├── VFSListItem.cs                 # 文件列表项（用于UI绑定）
│
│   # === 地图生成（WFC算法） ===
├── WaveFunctionCollapse.cs        # WFC算法实现
├── TileSetLoader.cs               # 瓦片集加载与邻接规则生成
├── TileSet.cs                     # 瓦片集数据模型
│
│   # === 辅助工具 ===
├── ResourceGenerator.cs           # 图标资源自动生成
├── UserSettings.cs                 # 用户设置（用户名、头像）管理
├── NetworkManager.cs              # 网络状态检测
├── FileAssociationManager.cs      # 文件扩展名关联管理
├── AcrylicGlassHelper.cs          # 亚克力玻璃效果辅助
└── UserSettings.cs                # 用户设置（用户名、头像）
```

---

## 内置应用说明

| 应用名称 | 功能描述 |

| **记事本** | 文本编辑器，支持新建、打开、保存、另存为，菜单栏（File/Edit），底部状态栏显示行列信息，与 VFS 集成 |
| **终端** | 命令行模拟器，支持 `dir`/`ls`、`cd`、`mkdir`、`del`、`echo`、`cls`/`clear`、`help` 命令，支持命令历史（上下箭头）和 Tab 自动补全 |
| **浏览器** | 基于 Microsoft Edge WebView2 控件，支持地址栏导航、前进/后退、刷新，实时监测网络状态 |
| **计算器** | 标准四则运算计算器，支持数字输入、运算符、等号、清除（C）、正负号切换（±）、百分比（%） |
| **地图生成器** | 基于波函数坍缩（WFC）算法生成程序化瓦片地图，支持加载瓦片集、逐步动画生成、导出 PNG |
| **迷宫游戏** | DFS 算法随机生成迷宫，键盘方向键控制角色移动，四种难度（Easy/Normal/Hard/Hell） |
| **文件浏览器** | 虚拟文件系统浏览器，左侧目录树 + 右侧文件列表，支持前进/后退/向上导航，右键菜单（打开/删除） |
| **回收站** | 显示已删除的文件，支持还原到原位置或彻底清空 |
| **设置** | 用户设置窗口，可修改用户名、选择头像、设置桌面壁纸 |

---

## 核心模块说明

### 启动流程（App.xaml.cs）

```shell
1. ResourceGenerator.EnsureResourcesExist() → 确保图标资源存在
2. 显示 BootScreen 开机动画 → 水滴飞行 + 光芒动画
3. 等待动画结束（用户按任意键/点击鼠标）
4. 创建 MainWindow 主窗口 → 加载桌面、任务栏、开始菜单
```

### 虚拟文件系统（VFS）

- 在内存中以树形结构模拟文件系统（`VFSFolder` / `VFSFile`）
- 支持回收站机制（移动到 `$Recycle.Bin` 而非物理删除）
- 通过 `AppExtensions` 实现 JSON 序列化持久化
- 终端、记事本、文件浏览器等应用均通过 VFS 进行文件操作

### 窗口管理（WindowManager）

- 维护所有打开的应用窗口列表
- 跟踪当前激活窗口（最上层）
- 提供最小化/还原动画（缩放至任务栏 / 从任务栏放大还原）
- Z 轴排序：点击窗口时自动置顶

### 波函数坍缩算法（WFC）

- 用于地图生成器的程序化地图生成
- 支持自动边缘匹配生成邻接规则
- 支持重试机制（生成矛盾时自动重新生成）
- 可视化逐步生成过程

### 用户设置持久化

- `UserSettings`：懒加载用户数据（用户名、头像），修改后自动持久化
- `DesktopSettingsStore`：桌面图标布局、壁纸路径的 JSON 读写
- 默认头像：`user_00.jpg`（位于 `OtherFile/开始菜单/`）

---

## 使用说明

### 桌面操作

- **打开应用**：双击桌面图标，或点击任务栏上的应用按钮
- **移动图标**：拖拽桌面图标到目标位置
- **删除图标**：右键点击桌面图标 → 选择"删除"
- **开始菜单**：点击任务栏左下角开始按钮，或按 `Win` 键模拟
- **切换壁纸**：打开"设置"应用 → 选择壁纸 → 点击"应用"

### 终端命令

| 命令 | 说明 |

| `dir` / `ls` | 列出当前目录的文件和文件夹 |
| `cd <路径>` | 切换当前目录 |
| `mkdir <文件夹名>` | 创建新文件夹 |
| `del <文件名>` | 删除文件 |
| `echo <文本>` | 输出文本 |
| `cls` / `clear` | 清屏 |
| `help` | 显示帮助信息 |
| 上下箭头 | 浏览命令历史 |
| Tab | 自动补全文件名 |

### 记事本操作

- **File 菜单**：新建（New）、打开（Open）、保存（Save）、另存为（Save As）、退出（Exit）
- **Edit 菜单**：使用虚拟文件系统的文件操作
- 底部状态栏：显示当前光标所在行、列和总字符数

### 浏览器操作

- 在地址栏输入 URL 后按回车导航
- 使用前进/后退按钮浏览历史
- 点击刷新按钮重新加载页面
- 网络断开时自动显示"网络已断开"提示

### 迷宫游戏

- 使用键盘方向键（↑↓←→）控制角色移动
- 从左上角出发，到达右下角出口即为胜利
- 可在顶部选择难度（Easy/Normal/Hard/Hell）

### 地图生成器

1. 点击"加载瓦片集"按钮，选择 `MapTile` 文件夹
2. 点击"逐步生成"观看动画生成过程，或点击"生成"直接完成
3. 使用滑块调整动画速度
4. 调整地图宽度/高度后点击"生成"重新生成
5. 点击"导出 PNG"保存当前地图

---

## 配置与数据持久化

### 配置文件

- **desktop_layout.json**：自动生成在应用程序目录下，存储：
  - 桌面图标位置（Title、Left、Top、IconFile）
  - 壁纸路径
  - 用户名和头像文件名

### 资源文件

- 图标文件：`Icon/` 目录，首次运行时会自动生成缺失的图标
- 用户头像：`OtherFile/开始菜单/` 目录
- 开机动画素材：`OtherFile/开机动画/` 目录
- 瓦片集：`MapTile/` 目录

---

## 技术栈

- **UI 框架**：WPF（Windows Presentation Foundation）
- **语言**：C#
- **目标框架**：.NET Framework 4.7.2
- **浏览器引擎**：Microsoft Edge WebView2
- **设计模式**：MVVM（计算器）、事件驱动
- **算法**：波函数坍缩（WFC）、深度优先搜索（DFS）迷宫生成
