# PawCursor 桌宠工坊

一个非官方的 Windows 桌宠改版，基于 PawCursor v1.5.4，保留原版小猫。此仓库只发布源码、构建说明及出处，不包含第三方角色素材和可执行文件。

## 展示视频

https://github.com/user-attachments/assets/b78ea6a7-74ca-4162-9758-742c3cb69df8

[观看或下载《PawCursor 桌宠工坊：三只桌宠》](https://github.com/murphyevergarden528-eng/PawCursor-PetWorkshop/releases/tag/demo-20261229)

26 秒竖屏演示：黍泡泡、哦鲸鲸、Carlton Snow 的原生动作和本地拖动物件，鼠标轨迹为模拟输入。视频展示的是本机定制效果；公开仓库不提供第三方模型、游戏原图、独立贴图或含这些素材的可执行文件。鸣谢见 [CREDITS.md](CREDITS.md)。

## 功能

- 保留原版 12 种小猫花色及动作预览；有已批准的本地素材时，额外角色作为独立卡片出现在外观选择列表。哦鲸鲸、黍泡泡和 Carlton 的小／中／大三档按放大后的黍泡泡对齐：同档按静止姿势的可见高度缩放，不强行拉成同宽；原版小猫尺寸不变。
- 鲸鱼角色使用原版实时姿势与朝向，结合独立的四肢、头和躯干映射；特殊动作和表情需要另备兼容素材。
- 阅读或输入时可让桌宠自动淡化，见下文。
- 这是独立改版，不安装到上游原程序目录，不复用其设置；没有 120 FPS 保证。

## 阅读或输入时淡化桌宠

打开 `Alt + P → 鼠标指针 → 阅读或输入时淡化桌宠`。开启后，连续约 90 毫秒收到阅读／输入信号，桌宠会渐变到约 **10% 不透明度**（不是隐藏或高斯模糊）；信号消失约 110 毫秒后渐渐恢复。关闭开关会恢复正常不透明度。

- **悬停在文字或控件上：** I 形文字光标和手形链接光标会触发；普通箭头下，也会尝试根据 Windows 的控件类型和屏幕范围，判断鼠标或桌宠附近是否有文字、菜单项、按钮、标签、链接等。
- **Chromium 侧栏：** 对 Chrome、Edge 等 Chromium 窗口，左侧导航区有一个按窗口 DPI 和宽度估算的回退规则，鼠标在附近停稳约 120 毫秒后才生效。它不读取网页结构，侧栏布局特殊时可能漏判，在左侧正文附近也有可能误判。
- **输入时：** 系统插入光标，或被识别为编辑框的焦点，近期有输入活动时会触发。Chromium 另用鼠标静止且系统的最近输入时间变化作回退判断；这是时机信号，不是对具体按键的识别。
- **隐私与兼容性：** 这个功能只查询指针、控件类型及外框、焦点／插入光标和系统输入时间，不读取文档、输入内容、按键或控件的名称／值。自绘窗口、游戏、不同浏览器和未暴露标准辅助功能信息的控件不保证都能识别。

## 出处与授权

- **原项目**：[miniongk/PawCursor v1.5.4](https://github.com/miniongk/PawCursor/releases/tag/v1.5.4)，提交 `8d8e380b4392d17c9580b846b4dd4954952fc6e9`。原作者 miniongk；原代码 MIT，保留 [LICENSE](LICENSE)。
- **角色模型参考**：[【DeepSeek鲸鱼娘】哦鲸鲸·大肥鱼·Q版模型](https://www.aplaybox.com/details/model/99Aepi1Uop6E)，模之屋发布者「突破次元的震震」，页面注明形象风格参考 @Y悠嗖O、@这个刀子真甜。页面标注非商用、允许修改和二次配布、需完整借物表。实际适配使用的是用户提供的 `哦鲸鲸.blend`；尚未核实它与页面配布的 FBX 是否同一文件版本。此仓库不分发模型、贴图或衍生动画。
- 角色不代表 DeepSeek 或原项目官方发布。进一步说明见 [CREDITS.md](CREDITS.md)。


## 原版动作参考与自动化提示词

- [可复制的桌宠制作提示词](docs/PAWCURSOR-PET-PROMPT.md)：支持网上找模型或使用本机文件。
- [原版动作参考](docs/motion-reference/README.md)：包含源码、导出脚本、关节轨迹与预览图。
## 构建

Windows x64，使用系统自带的 64 位 .NET Framework C# 编译器。请在本机准备同版本的官方 PawCursor 源码解压目录（含 `sounds` 与 `src/cat.ico`），然后执行：

```powershell
.\build.ps1 -UpstreamPath 'C:\path\to\PawCursor-v1.5.4' -Test
```

生成 `bin\PawCursor.exe`。不提供角色文件时，可运行原版猫花色；拥有使用权限的兼容 OhWhale 素材，则按 [assets/README.md](assets/README.md) 放在 EXE 同一目录。为避免两个程序同时接管鼠标，请不要与其他 PawCursor 版本同时运行。

---

Unofficial Windows fork of PawCursor v1.5.4. This repository is source-only. Upstream attribution, local build instructions, and the separation between MIT-licensed source and unverified third-party character assets are documented above.

