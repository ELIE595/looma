"""Inspect the exported, mobile-reduced FBX files in a fresh Blender scene."""
import os
import sys
import bpy

root=os.path.abspath(sys.argv[sys.argv.index("--")+1])
folder=os.path.join(root,"Assets","LOOMA","Resources","StudioStonyV3")
for filename in ("CHR_11_Stony_v3.fbx","Stony_Frog_v3.fbx"):
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for action in list(bpy.data.actions):
        bpy.data.actions.remove(action)
    bpy.ops.import_scene.fbx(filepath=os.path.join(folder,filename))
    meshes=[o for o in bpy.context.scene.objects if o.type=="MESH"]
    rigs=[o for o in bpy.context.scene.objects if o.type=="ARMATURE"]
    triangles=sum(sum(len(p.vertices)-2 for p in o.data.polygons) for o in meshes)
    unweighted=sum(sum(not v.groups for v in o.data.vertices) for o in meshes) if rigs else 0
    actions=[a.name for a in bpy.data.actions]
    print("LOOMA_FBX",filename,"triangles",triangles,"meshes",len(meshes),
          "rigs",len(rigs),"unweighted",unweighted,"actions",actions)
    if not meshes or (filename.startswith("CHR") and (not rigs or unweighted)):
        raise RuntimeError("Export incomplet "+filename)
