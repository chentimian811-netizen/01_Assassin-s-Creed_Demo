from pathlib import Path
import bpy

folder = Path(__file__).resolve().parent
source = folder / "Courtyard.blend"
target = folder.parents[1] / "Assets/GameMain/Art/Blockout/Courtyard.fbx"
if source.exists():
    bpy.ops.wm.open_mainfile(filepath=str(source))
else:
    if target.exists():
        raise RuntimeError('Restore Courtyard.blend before replacing existing FBX')
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.context.scene.unit_settings.system = "METRIC"
    def box(name, center, size):
        bpy.ops.mesh.primitive_cube_add(size=1, location=center)
        obj = bpy.context.object
        obj.name = name
        obj.dimensions = size
        bpy.ops.object.transform_apply(location=False, rotation=False, scale=True)

    box("Floor", (0, 0, -.1), (16, 12, .2))
    for sign in (-1, 1):
        box("GateWall", (sign*4.75, 5.5, 2), (6.5, 1, 4))
        box("SideWall", (sign*7.75, -.5, 1), (.5, 11, 2))
    box("Lintel", (0, 5.5, 3.5), (3, 1, 1))
    box("Scale_1m", (-4, -3, .5), (1, 1, 1))
    bpy.ops.object.select_all(action="DESELECT")
    bpy.ops.wm.save_as_mainfile(filepath=str(source))


target.parent.mkdir(parents=True, exist_ok=True)
if not any(o.type == "MESH" and o.visible_get() for o in bpy.context.scene.objects):
    raise RuntimeError("No visible meshes")
result = bpy.ops.export_scene.fbx(filepath=str(target), object_types={"MESH"},
    use_visible=True, axis_forward="-Z", axis_up="Y", apply_unit_scale=True,
    apply_scale_options="FBX_SCALE_ALL", bake_anim=False)
if "FINISHED" not in result:
    raise RuntimeError(result)

