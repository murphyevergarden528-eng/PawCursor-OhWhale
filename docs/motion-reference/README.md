# PawCursor v1.5.4 原版动作参考

- [下载完整参考包](PawCursor-v1.5.4-Original-Motion-Reference.zip)（在 GitHub 点 **Download raw file**）
- [查看原版猫的 12 个动作分解图](PawCursor-Original-12-Actions.png)
- [返回可复制的自动化提示词](../PAWCURSOR-PET-PROMPT.md)
- 上游：[miniongk/PawCursor v1.5.4](https://github.com/miniongk/PawCursor/releases/tag/v1.5.4)，提交 `8d8e380b4392d17c9580b846b4dd4954952fc6e9`；上游 C# 源码保留原 MIT 许可证。

## 参考包有什么
- `PawCursor-Original-12-Actions.png`：用原版程序化猫模型渲染的原版动作分解图。画面按角色居中，因此不会显示桌面上的完整位移。
- `original-joints-120Hz.csv`：12 个原版预览动作在固定鼠标输入下的姿势采样，含朝向、跳跃位置、前后四肢关节、触发标记和尾巴采样点。模拟采样频率为 120 Hz，不是实测帧率。
- `upstream-src/`：精确版本原版 C#。从 `Desktop.cs` 和 `StudioWindow.cs` 查触发与预览；`Kitten.cs` 查状态切换；`Posture.cs`、`Movement.cs`、`Gestures.cs` 查姿势；`Pursuit.cs`、`Footwork.cs`、`Cat.cs` 查追踪、接地与关节计算；`MotionChecks.cs` 查回归约束。
- `OriginalRef.cs`、`Export-OriginalReference.ps1`：在 Windows 用原版 C# 重新导出轨迹和图，不启动桌宠，不更改本机设置。
- `README.txt`、`LICENSE`：坐标说明、借鉴方法和许可证。

原版猫是程序计算的，不是一个能直接复制的 Blender 骨架文件。CSV 给出 12 个场景的参考，不等于原程序所有鼠标输入下的运动，也不应作为新角色的固定播放片段。包中没有第三方角色模型、派生动画、贴图、音频或 exe。
