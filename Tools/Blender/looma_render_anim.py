"""LOOMA · Rendu de contrôle Idle / Wave / Cheer : blender -b --python looma_render_anim.py -- CHR_xx.fbx /chemin/prefixe"""
import bpy, sys, math
argv = sys.argv[sys.argv.index("--")+1:]
src, out = argv[0], argv[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
sc = bpy.context.scene
sc.render.engine = "CYCLES"; sc.cycles.samples = 16; sc.cycles.use_denoising = False
sc.render.resolution_x, sc.render.resolution_y = 400, 600
w = bpy.data.worlds.new("w"); sc.world = w; w.use_nodes = True
w.node_tree.nodes["Background"].inputs[0].default_value = (0.85,0.88,0.9,1)
sun = bpy.data.objects.new("sun", bpy.data.lights.new("sun","SUN")); sc.collection.objects.link(sun)
sun.data.energy = 3; sun.rotation_euler = (math.radians(50), 0, math.radians(-30))
cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam")); sc.collection.objects.link(cam); sc.camera = cam
cam.data.type = "ORTHO"; cam.data.ortho_scale = 2.2
a = math.radians(20); cam.location = (3*math.sin(a), -3*math.cos(a), 0.95); cam.rotation_euler = (math.radians(90), 0, a)
arm = [o for o in sc.objects if o.type=="ARMATURE"][0]
acts = {x.name: x for x in bpy.data.actions}; print("ACTS", list(acts))
for key, fr in (("Idle",1),("Wave",25),("Cheer",18)):
    act = next(v for k,v in acts.items() if key.lower() in k.lower())
    arm.animation_data_create(); arm.animation_data.action = act
    sc.frame_set(fr); sc.render.filepath = f"{out}_{key}.png"; bpy.ops.render.render(write_still=True)
print("ANIM done")
