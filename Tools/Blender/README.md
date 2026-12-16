# 庭院灰盒

用 Blender 5.3 打开 Courtyard.blend，按米建模并保存。双击 Export.cmd，后台 Blender 会读取磁盘上的版本，覆盖 Assets/GameMain/Art/Blockout/Courtyard.fbx。请保留 Unity 生成的 .meta 文件以维持引用。

脚本只导出可见网格，忽略灯光、相机和动画。仅当源文件和 FBX 均不存在时才生成示例。若只缺源文件，导出会停止。

在 Unity 中将 Courtyard 拖入测试场景，根缩放保持 (1, 1, 1)。地面顶面位于 Y=0，尺寸 16 × 12 米。门洞宽高各 3 米。Scale_1m 是尺寸参照，可在 Blender 中隐藏后重新导出。进行角色测试前给地面和各段墙体分别添加 Box Collider，保持门洞畅通。
