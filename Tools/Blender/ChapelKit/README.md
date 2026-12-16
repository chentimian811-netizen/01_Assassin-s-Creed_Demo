# 礼拜堂白盒

在 Unity 2022.3.62f2c1 中打开 `Assets/GameMain/Scenes/ChapelWhitebox.unity`。这是单独的空间测试场景，未加入 Build Settings。Game 视图使用固定的 PreviewCamera。在 Scene 视图选中 ChapelWhitebox 后按 F 可以查看全景。

场景未放入玩家、Boss、篝火、交互脚本或 UI。两个触发器只提供范围，默认不会启动战斗或关闭门。需要接入正式相机时，先停用 PreviewCamera。

![空间总览](Overview.png)

## 模块与接口

在 `Assets/GameMain/Art/Blockout/ChapelKit/Prefabs` 中取用预制体。每块的根节点位于入口地面中心，朝向 Unity +Z，按米制作，保持缩放 (1, 1, 1)。各块下的 Architecture 是关联 FBX，Collision 是简化的实体边界，Sockets 是拼接点，Gameplay 是以后绑定玩法的节点。

| 预制体 | 宽 × 长 | 示例根节点 Z | 用途 |
| --- | --- | --- | --- |
| Hearth | 14 × 14 m | 0 | 出生小堂。PlayerSpawn 位于地面罗盘中心，RestSocket 在左侧 |
| Gallery | 8 × 6 m | 14、20 | 同一段回廊的两次实例。可增减，也可用于前庭连廊 |
| Threshold | 12 × 4 m | 26 | 门框净通行宽约 4.4 m。Approach 在门前，FogPlane 是雾幕定位点 |
| Sanctum | 26 × 26 m | 30 | 八角战斗场。InsideGate 是进门落点，BossSpawn 面向入口，ArenaCenter 是地面中心 |

### 缩短测试路线

删除场景中的 03_Gallery_B 实例，把 04_Threshold 与 05_Sanctum 一起沿 Z 移动 −6 m。还想缩短时可移除另一段回廊。每次拼接都将前一块 Sockets/Exit 和后一块 Sockets/Entry 的位置、朝向对齐。Sanctum 是末端模块，没有出口。移动后在 ChapelWhitebox 根节点的 NavMeshSurface 重新 Bake。复制到其他场景时，为新布局单独烘焙导航。

### 预留战斗边界

- 当前布局中 PlayerSpawn 在 (0, 0.05, 5.5)，FogPlane 在 (0, 0, 28)，InsideGate 在 (0, 0.05, 31.65)，BossSpawn 在 (0, 0.05, 43)。接入时引用节点，避免把世界坐标写死。
- GateTrigger 是门槛感应区。GateBlocker 是默认停用的实体碰撞体。EngageTrigger 位于门后，适合确认角色完全进入战斗场。门槛本身没有雾效和行为。
- 当前 NavMesh 按开门状态烘焙。将来启用 GateBlocker 时还需要处理 AI 的通行限制，并在复活或战斗结束时复位。若用脚本把角色直接放到 InsideGate，务必同步确认入场，不依赖单帧触发。
- 接入第一个敌人时可以先放在 BossSpawn。入场落点到中心相距 11.35 m。先看锁定镜头和场地边界，再微调敌人的位置或朝向。

## Blender 复用与回导

打开同目录的 `ChapelKit.blend`。Hearth、Gallery、Threshold、Sanctum 是分别标记为资产的集合，沿 Blender −Y 排列。Layout 仅供全景、参考点和相机预览，第二段回廊是 Gallery 的集合实例，编辑第一段可同步更新。相机 Overview、GalleryView 和 BossView 对应三张预览。

保存源文件后双击 `Export.cmd`。脚本会使用本机 Blender 5.3 后台读取已保存的版本，分别用四个集合的实例偏移作为局部原点，只更新四个 FBX。保留 .meta、原有网格名称、材质槽顺序和集合原点。新增网格放在对应集合内，保持无父级。更换材质槽时检查 Unity 预制体的材质覆盖。

导出不会自动移动 Unity 碰撞体和定位点。修改建筑尺寸后同步调整对应预制体，再重新烘焙导航。八角场地仅使用地板网格作为地面碰撞，地面装饰不参与物理。

[门前视角](GalleryView.png) · [场内视角](BossView.png)

预览使用 Blender 离线渲染，Unity 使用共享 URP/Lit 材质与单独日光，光影会有区别。
