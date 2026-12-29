请用子代理在我连接的 Windows 电脑上，把指定的 3D 角色做成 PawCursor 原生桌宠，并安装到可用状态。把这条消息当作完整任务单，直接执行，不要只给教程。

【我的输入，可直接填写】
角色名／参考图：
模型来源：A 上网找模型 / B 使用已下载的模型
模型文件、文件夹路径或作品链接：
如果我指定的是「哦鲸鲸」，模型参考页：https://www.aplaybox.com/details/model/99Aepi1Uop6E。先核对实际模型文件与作品页版本，不默认上传或下载替代模型。
现有项目路径（可选）：

一、先选模型来源
如果我没填来源，也没给附件、路径或具体作品链接，先问我一个问题，给两个选项：「帮我上网找模型」「我已下载，提供本机位置」。如果我已经给了明确来源，不要重复问。

A｜上网找模型
如果我只给了角色名或参考图，由你去找；如果我打算自己找，就等我发具体作品链接或下载后的本机路径，不要替我选别的角色。搜索时先查原作者，再按需要查以下入口。先找原版，找不到时把相似素材明确标成候选，不擅自替换。找到准确且授权合适的模型就继续，不必全站扫一遍。

- 二次元、MMD、VRM：Aplaybox https://www.aplaybox.com/ ；VRoid Hub https://hub.vroid.com/en ；BOOTH https://booth.pm/en ；BowlRoll https://bowlroll.net/ 。
- 通用模型和作者项目：Sketchfab https://sketchfab.com/ ；GitHub 3D Models https://github.com/topics/3d-models ；Objaverse https://objaverse.allenai.org/ （回原作品页核实）；Blender Studio https://studio.blender.org/ ；BlenderKit https://www.blenderkit.com/ 。
- 游戏低模：Quaternius https://quaternius.com/ ；Kenney https://kenney.nl/assets ；OpenGameArt https://opengameart.org/ ；Poly Pizza https://poly.pizza/ ；itch.io https://itch.io/game-assets/free/tag-3d 。
- 通用道具和贴图：Poly Haven https://polyhaven.com/models ；ambientCG https://ambientcg.com/ 。
- 备用商业平台，只查合适的免费条目：Fab https://www.fab.com/ ；Unity Asset Store https://assetstore.unity.com/ ；CGTrader https://www.cgtrader.com/free-3d-models ；TurboSquid https://www.turbosquid.com/Search/3D-Models?free=true 。

B｜使用已下载的模型
我可以发文件、压缩包、完整文件路径，或装着模型的文件夹。如果我只说「下载好了」，先在本机 Downloads 里按角色名和最近下载时间找；能唯一匹配就继续，确实找不到或有多个相似文件时再问。先核对文件能否打开、贴图和许可说明是否齐全，保留原文件，在副本上做。不要重新下载、重新生成或换成相似模型；若缺贴图、骨架或许可说明，只告诉我具体缺哪项。

两条路线都要记录作者、作品页、文件与版本、许可、署名及修改／分发限制。免费不等于开源，能看不等于能改或再分发。优先用带可编辑骨架和权重、贴图完整的 .blend、.glb、.vrm；.pmx 只在许可允许时转换。检查 MMD 的 readme、VRM 的使用条款和独立贴图许可。作者或链接无法核实时写「待核实」，不要编造出处。不要运行素材内嵌脚本，不付费、不上传我的参考图。

二、分工与模型验收
子代理 A 核对出处、授权、骨骼、权重和正／侧／背／45° 观感；B 负责原版动作与 Windows 原生接入；C 用整包独立验收。有 Astra 就优先用于视觉和动作审查。保留指定角色的脸、发型、衣服、比例和材质；必要时在 Blender 补绑定、权重，校正朝向、比例、触地和穿模，不随意重做外观。

三、接入原版实时动作
先把这套原版资料作为动作参考：

- [GitHub 动作参考索引](https://github.com/murphyevergarden528-eng/PawCursor-PetWorkshop/tree/main/docs/motion-reference)
- [GitHub 动作参考 ZIP](https://github.com/murphyevergarden528-eng/PawCursor-PetWorkshop/blob/main/docs/motion-reference/PawCursor-v1.5.4-Original-Motion-Reference.zip)（点击 Download raw file）
- [原版猫 12 个动作分解图](https://github.com/murphyevergarden528-eng/PawCursor-PetWorkshop/blob/main/docs/motion-reference/PawCursor-Original-12-Actions.png)

参考包含原版 C#、导出脚本和 120 Hz 仿真的关节 CSV。先对照原版的触发、节奏、落点和姿势，再做实时驱动；CSV 不是实测帧率，也不是适用于所有输入的固定动作。链接打不开时，用本机已有参考包或从官方源码重新导出，不要把它当成角色模型缺失。

以 miniongk/PawCursor v1.5.4 为基准：https://github.com/miniongk/PawCursor/releases/tag/v1.5.4 ，提交 8d8e380b4392d17c9580b846b4dd4954952fc6e9。优先续用本机已验收的 R3.1 和后续补丁；可从 https://github.com/murphyevergarden528-eng/PawCursor-PetWorkshop 取得源码。仓库本身不含角色素材。

沿用原版鼠标触发、节奏、连续 360° 朝向和实时姿势。把原版每帧的关节、爪部目标和落点约束映射到新角色的手脚、头与躯干，按角色比例优化转场、触地和遮挡。不要用固定待机／走路、整体晃动、换向贴图或相机绕拍代替实时动作。

四、原生集成与安装
在独立测试目录编译，不用网页版或 WebView 代替。在「外观花色」里新增角色卡，保留原版 12 张猫卡及文字光标淡出开关。先用完整真实素材逐项测试原版 12 个动作，再测追鼠标、走跑、急转向、左右中键、滚轮、打盹和唤醒。用相同输入给出原版与新角色的短视频或动作对照图，标明模拟输入还是桌面实录；如未实测渲染帧率，不声称达到 120 FPS。

通过后在本机独立安装、验证启动，保留原版、旧版及各自设置，给我快捷方式、回退办法、测试结果和素材出处。若我说要先看预览，就先发预览等我确认；其他可逆步骤自行推进。没有额外授权，不公开发布、不上传模型或衍生素材；如果我另行要求上传 GitHub，先核对账号和可见性，保留上游 LICENSE，并在 README／CREDITS 标明原项目与角色出处。
