"""从已保存的源文件导出四个独立模型。只在 Blender 后台进程执行。"""
from pathlib import Path
import sys
import bpy

folder = Path(__file__).resolve().parent
if not bpy.app.background:
    raise RuntimeError("Use Export.cmd to keep the current file untouched")
target = folder.parents[2] / "Assets/GameMain/Art/Blockout/ChapelKit/Models"
if "--" in sys.argv:
    target = Path(sys.argv[sys.argv.index("--") + 1])
target.mkdir(parents=True, exist_ok=True)
bpy.ops.wm.open_mainfile(filepath=str(folder / "ChapelKit.blend"))
for name in ("Hearth", "Gallery", "Threshold", "Sanctum"):
    group = bpy.data.collections[name]
    meshes = [obj for obj in group.all_objects if obj.type == "MESH"]
    if not meshes or any(m.parent for m in meshes):
        raise ValueError(f"{name}: expected unparented meshes")
    bpy.ops.object.select_all(action="DESELECT")
    for obj in meshes:
        obj.location -= group.instance_offset
        obj.select_set(True)
    bpy.context.view_layer.update()
    result = bpy.ops.export_scene.fbx(
        filepath=str(target / (name + ".fbx")), use_selection=True,
        object_types={"MESH"}, axis_forward="-Z", axis_up="Y",
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        bake_anim=False, use_mesh_modifiers=True, use_triangles=True)
    if "FINISHED" not in result:
        raise RuntimeError(f"Failed to export {name}")

