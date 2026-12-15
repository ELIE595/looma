"""LOOMA · Nettoyage d'un personnage 3D généré par IA (Tripo, Meshy…) avant Mixamo et Unity.

Utilisation (Blender 4.x / 5.x) :
    blender -b --python looma_character_cleanup.py -- entree.glb CHR_11_Stony.fbx [triangles_max]

Ce que fait le script :
  1. importe le modèle (glb, gltf, fbx ou obj) ;
  2. fusionne les morceaux, applique les transformations ;
  3. réduit à 15 000 triangles par défaut (bon pour un téléphone : un personnage à l'écran à la fois) ;
  4. met le personnage debout, regard vers -Y dans Blender (vue de face, = face à la caméra dans Unity), pieds à 0, hauteur 1,75 m ;
  5. garde la texture d'origine (réduite à 1024 px) et exporte en FBX, prêt pour Mixamo (rig + animations).
Aucun fichier source n'est écrasé.
"""
import bpy, sys, os, math

argv = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
if len(argv) < 2:
    raise SystemExit("usage : -- entree.glb sortie.fbx [triangles_max]")
src, dst = argv[0], argv[1]
max_tris = int(argv[2]) if len(argv) > 2 else 15000
HEIGHT = 1.75

bpy.ops.wm.read_factory_settings(use_empty=True)
ext = os.path.splitext(src)[1].lower()
if ext in (".glb", ".gltf"):
    bpy.ops.import_scene.gltf(filepath=src)
elif ext == ".fbx":
    bpy.ops.import_scene.fbx(filepath=src)
elif ext == ".obj":
    bpy.ops.wm.obj_import(filepath=src)
else:
    raise SystemExit("format non pris en charge : " + ext)

meshes = [o for o in bpy.context.scene.objects if o.type == "MESH"]
for o in bpy.context.scene.objects:
    o.select_set(o in meshes)
bpy.context.view_layer.objects.active = meshes[0]
# les IA livrent souvent un parent vide : on détache en gardant la position
bpy.ops.object.parent_clear(type="CLEAR_KEEP_TRANSFORM")
if len(meshes) > 1:
    bpy.ops.object.join()
obj = bpy.context.view_layer.objects.active
obj.name = os.path.splitext(os.path.basename(dst))[0]
for o in list(bpy.context.scene.objects):
    if o != obj:
        bpy.data.objects.remove(o, do_unlink=True)
bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)

# Réduction du nombre de triangles
tris = sum(len(p.vertices) - 2 for p in obj.data.polygons)
if tris > max_tris:
    mod = obj.modifiers.new("Decimate", "DECIMATE")
    mod.ratio = max_tris / tris
    mod.use_collapse_triangulate = True
    bpy.ops.object.modifier_apply(modifier=mod.name)
bpy.ops.object.shade_smooth()

# Debout, pieds à 0, centré, 1,75 m
xs = [v.co.x for v in obj.data.vertices]; ys = [v.co.y for v in obj.data.vertices]; zs = [v.co.z for v in obj.data.vertices]
size = max(zs) - min(zs)
if size < (max(ys) - min(ys)) * 0.9:  # couché (axe Y en haut à l'import) : on le redresse
    obj.rotation_euler.x = math.radians(90)
    bpy.ops.object.transform_apply(rotation=True)
    zs = [v.co.z for v in obj.data.vertices]; size = max(zs) - min(zs)
s = HEIGHT / size
obj.scale = (s, s, s)
bpy.ops.object.transform_apply(scale=True)
xs = [v.co.x for v in obj.data.vertices]; ys = [v.co.y for v in obj.data.vertices]; zs = [v.co.z for v in obj.data.vertices]
for v in obj.data.vertices:
    v.co.x -= (max(xs) + min(xs)) / 2
    v.co.y -= (max(ys) + min(ys)) / 2
    v.co.z -= min(zs)

# Textures à 1024 px maximum (mobile)
for img in bpy.data.images:
    if img.size[0] > 1024 or img.size[1] > 1024:
        k = 1024 / max(img.size)
        img.scale(int(img.size[0] * k), int(img.size[1] * k))
    if img.packed_file is None and img.source == "FILE":
        try:
            img.pack()
        except RuntimeError:
            pass

os.makedirs(os.path.dirname(os.path.abspath(dst)), exist_ok=True)
bpy.ops.export_scene.fbx(filepath=dst, use_selection=False, apply_scale_options="FBX_SCALE_ALL",
                         axis_forward="-Z", axis_up="Y", path_mode="COPY", embed_textures=True, mesh_smooth_type="FACE")
tris = sum(len(p.vertices) - 2 for p in obj.data.polygons)
print(f"[LOOMA] {dst} : {tris} triangles, {HEIGHT} m")
