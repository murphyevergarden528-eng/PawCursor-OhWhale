# PawCursor OhWhale Edition

一个非官方的 Windows 桌宠改版，基于 PawCursor v1.5.4，保留原版小猫。此仓库只发布源码、构建说明及出处，不包含第三方角色素材和可执行文件。

## 功能

- 原版 12 种小猫花色及动作预览保留；在有本地角色素材时，“哦鲸鲸”是外观网格中的第 13 张卡片。
- 鲸鱼角色使用原版实时姿势与朝向，结合独立的四肢、头和躯干映射；特殊动作和表情需要另备兼容素材。
- 鼠标变成系统 I 形文字光标时，宠物渐淡至约 18% 不透明度，移开后恢复；开关在「鼠标指针」页。不会识别或读取文档内容。
- 这是独立改版，不安装到上游原程序目录，不复用其设置；没有 120 FPS 保证。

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

