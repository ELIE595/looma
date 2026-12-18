"""Render review views and print mesh diagnostics for the versioned LOOMA sources."""
import argparse
import os
import sys
import bmesh
import bpy
from mathutils import Vector

parser = argparse.ArgumentParser()
parser.add_argument("--part", choices=("character", "frog"), required=True)
parser.add_argument("--root", required=True)
args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
root = os.path.abspath(args.root)
source = "CHR_11_Stony_v3" if args.part == "character" else "Stony_Frog_v3"
bpy.ops.wm.open_mainfile(filepath=os.path.join(root, "Tools", "Blender", "Source", source + ".blend"))
scene = bpy.context.scene
out = os.path.join(root, "docs", "captures", "stony_v3")
os.makedirs(out, exist_ok=True)
tris = boundaries = unweighted = 0
for obj in scene.objects:
    if obj.type != "MESH":
        continue
    obj.data.calc_loop_triangles()
    tris += len(obj.data.loop_triangles)
    bm = bmesh.new()
    bm.from_mesh(obj.data)
    boundaries += sum(1 for e in bm.edges if not e.is_manifold)
    bm.free()
    if args.part == "character":
        unweighted += sum(1 for v in obj.data.vertices if not v.groups)
print(f"LOOMA_QA {source} triangles={tris} non_manifold_edges={boundaries} unweighted_vertices={unweighted}")
if args.part == "character" and unweighted:
    raise RuntimeError("Character has unweighted vertices")

def point(obj, target):
    obj.rotation_euler = (Vector(target)-obj.location).to_track_quat("-Z","Y").to_euler()
def area(name, location, target, color, power, size):
    data=bpy.data.lights.new(name,"AREA");data.energy=power;data.color=color;data.shape="DISK";data.size=size
    ob=bpy.data.objects.new(name,data);scene.collection.objects.link(ob);ob.location=location;point(ob,target)
scene.render.engine="CYCLES";scene.cycles.samples=12;scene.cycles.use_denoising=True
scene.render.resolution_percentage=100
scene.view_settings.view_transform="AgX"
scene.world.color=(.15,.15,.15)
if args.part=="character":
    target=(0,0,.95)
    area("Key",(-2.5,-4,4),target,(1,.82,.65),400,3)
    area("Fill",(3,-2,2.5),target,(.58,.80,1),240,3)
    area("Rim",(1,3,3.3),target,(.55,1,.82),350,2.5)
    views=[("stony_character_front",(0,-5,1.2),target,2.12),
           ("stony_character_quarter",(2.8,-4.7,1.8),target,2.12),
           ("stony_character_face",(1.1,-3,1.9),(0,0,1.69),.49),
           ("stony_character_wave",(2.8,-4.7,1.8),target,2.12)]
else:
    target=(0,-.07,.18)
    area("Key",(-2,-3,4),target,(1,.84,.65),260,3)
    area("Fill",(3,0,2.5),target,(.55,.80,1),130,3)
    area("Rim",(0,3,3),target,(.6,1,.8),180,2)
    views=[("stony_frog_quarter",(1.6,-2.4,1.6),target,1.65),
           ("stony_frog_top",(1,-1.5,3),target,1.65)]
mat=bpy.data.materials.new("Review floor");mat.diffuse_color=(.045,.075,.066,1)
bpy.ops.mesh.primitive_plane_add(size=200,location=(0,0,-.025))
bpy.context.object.data.materials.append(mat)
cam=bpy.data.objects.new("Review camera",bpy.data.cameras.new("Review camera"))
scene.collection.objects.link(cam);scene.camera=cam;cam.data.type="ORTHO"
for name, position, target, scale in views:
    if name.endswith("_wave"):
        rig=next(o for o in scene.objects if o.type=="ARMATURE")
        rig.animation_data.action=bpy.data.actions["Wave"]
        scene.frame_set(18)
    cam.location=position;point(cam,target);cam.data.ortho_scale=scale
    scene.render.resolution_x,scene.render.resolution_y=(720,900) if args.part=="character" and "face" not in name else (800,650)
    scene.render.filepath=os.path.join(out,name+"_v3.png")
    bpy.ops.render.render(write_still=True)
