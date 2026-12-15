"""LOOMA · Projette la texture face/dos (looma_texture_from_planche.py) sur un modèle nettoyé qui regarde -Y.
Utilisation : blender -b --python looma_project_texture.py -- propre.fbx tex.png sortie.fbx [-Y|+Y]
Faces tournées vers l'avant : moitié gauche de la texture ; vers l'arrière : moitié droite. Texture intégrée au FBX.
"""
import bpy, sys, os
argv = sys.argv[sys.argv.index("--")+1:]
src, tex, dst, front = argv[0], argv[1], argv[2], (argv[3] if len(argv)>3 else "-Y")
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
obj = [o for o in bpy.context.scene.objects if o.type=="MESH"][0]
me = obj.data
H = max(v.co.z for v in me.vertices) - min(v.co.z for v in me.vertices)
z0 = min(v.co.z for v in me.vertices)
# l'import FBX remet souvent une échelle 0.01 : on travaille en coordonnées monde
mw = obj.matrix_world
img = bpy.data.images.load(tex); TW, TH = img.size
ppm = TH / ((mw @ __import__("mathutils").Vector((0,0,H))).z - (mw @ __import__("mathutils").Vector((0,0,0))).z)
uv = me.uv_layers.new(name="LOOMA_proj") if not me.uv_layers else me.uv_layers[0]
me.uv_layers.active = uv
sgn = -1 if front == "-Y" else 1
zmin = min((mw @ v.co).z for v in me.vertices)
for p in me.polygons:
    n = (mw.to_3x3() @ p.normal)
    isfront = (n.y * sgn) > 0
    for li in p.loop_indices:
        co = mw @ me.vertices[me.loops[li].vertex_index].co
        xs = co.x if front == "-Y" else -co.x
        if isfront: px = TW*0.25 + xs*ppm
        else:       px = TW*0.75 - 1 - xs*ppm
        uv.data[li].uv = (px/TW, (co.z - zmin)*ppm/TH)
mat = bpy.data.materials.new("LOOMA_skin"); mat.use_nodes = True
bsdf = mat.node_tree.nodes["Principled BSDF"]; bsdf.inputs["Roughness"].default_value = 0.75
t = mat.node_tree.nodes.new("ShaderNodeTexImage"); t.image = img
mat.node_tree.links.new(t.outputs["Color"], bsdf.inputs["Base Color"])
me.materials.clear(); me.materials.append(mat)
img.pack()
bpy.ops.export_scene.fbx(filepath=dst, use_selection=False, apply_scale_options="FBX_SCALE_ALL",
    axis_forward="-Z", axis_up="Y", path_mode="COPY", embed_textures=True, mesh_smooth_type="FACE")
print("PROJ ok", dst, "ppm", round(ppm,1), "front", front)
