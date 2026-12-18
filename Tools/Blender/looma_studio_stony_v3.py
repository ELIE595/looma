"""LOOMA Studio Stony v3. Blender 5.3, background mode.

Run with -- --part character|frog|home --root <project checkout>.
Creates only versioned sources and exports. No existing LOOMA asset is changed.
"""
import argparse
import math
import os
import random
import struct
import sys
import zlib
from mathutils import Vector, Euler
import bpy

parser = argparse.ArgumentParser()
parser.add_argument("--part", choices=("character", "frog", "home"), required=True)
parser.add_argument("--root", required=True)
args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
ROOT = os.path.abspath(args.root)
SOURCE = os.path.join(ROOT, "Tools", "Blender", "Source")
EXPORT = os.path.join(ROOT, "Assets", "LOOMA", "Resources", "StudioStonyV3")
os.makedirs(SOURCE, exist_ok=True)
os.makedirs(EXPORT, exist_ok=True)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
scene = bpy.context.scene
scene.unit_settings.system = "METRIC"
scene.unit_settings.scale_length = 1.0
scene.render.engine = "CYCLES"
scene.cycles.samples = 32
scene.cycles.use_denoising = True
scene.view_settings.view_transform = "AgX"
scene.render.image_settings.file_format = "PNG"
scene.world.color = (0.18, 0.18, 0.18)
bpy.context.preferences.filepaths.save_version = 0
random.seed(117)
PI = math.pi
V = Vector
MATS = {}
WEIGHTED = []

PALETTE = {
    "Skin": "995D40", "SkinLight": "B47753", "SkinShade": "693C30",
    "Lip": "784238", "LipLower": "915447", "Hair": "211D20", "HairLight": "382D2D",
    "EyeWhite": "EADDCF", "Iris": "4A3024", "Pupil": "181718", "Glint": "FFF3DB",
    "Jacket": "A9713E", "JacketEdge": "80502E", "Stitch": "D69B58",
    "Shirt": "E8E1CE", "Pants": "303C3C", "PantsEdge": "435151",
    "Shoe": "B67A39", "Sole": "D8CCAE", "Lace": "79654C",
    "Metal": "B58B48", "Gem": "32A99C",
    "FrogBack": "548D37", "FrogLight": "91AD50", "FrogDark": "355D31",
    "FrogBelly": "CEB87A", "FrogStripe": "C0A652", "FrogEye": "B9903D",
    "FrogWet": "698F45", "FrogPupil": "241D16",
    "Rock": "53675A", "RockLight": "78836C", "Earth": "795535",
    "Moss": "52814A", "Leaf": "3F8652", "LeafLight": "8EB956",
    "Water": "30A8A0", "Foam": "9CDCD0", "Gold": "C9994F",
}

def linear(n):
    v = n / 255.0
    return v / 12.92 if v <= .04045 else ((v + .055) / 1.055) ** 2.4

def rgba(hexstr):
    return tuple(linear(int(hexstr[i:i+2], 16)) for i in (0, 2, 4)) + (1,)

def material(name):
    if name in MATS:
        return MATS[name]
    m = bpy.data.materials.new("LS3_" + name)
    m.diffuse_color = rgba(PALETTE[name])
    m.use_nodes = True
    nodes=m.node_tree.nodes
    nodes.clear()
    bs=nodes.new("ShaderNodeBsdfPrincipled")
    bs.name="Principled BSDF"
    output=nodes.new("ShaderNodeOutputMaterial")
    m.node_tree.links.new(bs.outputs["BSDF"],output.inputs["Surface"])
    bs.inputs["Base Color"].default_value = m.diffuse_color
    wet = name in ("Water", "FrogWet", "FrogEye", "Gem", "Iris", "Glint")
    bs.inputs["Roughness"].default_value = .22 if wet else (.50 if name in ("Skin", "SkinLight", "Shoe") else .73)
    if name.startswith("Skin") or name in ("Jacket","JacketEdge","Pants","PantsEdge","Shirt","Hair"):
        nt=m.node_tree
        noise=nt.nodes.new("ShaderNodeTexNoise")
        noise.inputs["Scale"].default_value=180 if name.startswith("Skin") else 125
        noise.inputs["Detail"].default_value=2
        bump=nt.nodes.new("ShaderNodeBump")
        bump.inputs["Strength"].default_value=.12
        bump.inputs["Distance"].default_value=.002
        nt.links.new(noise.outputs["Fac"],bump.inputs["Height"])
        nt.links.new(bump.outputs["Normal"],bs.inputs["Normal"])
    if name in ("Metal", "Gold"):
        bs.inputs["Metallic"].default_value = .55
    if name == "Glint":
        bs.inputs["Emission Color"].default_value = rgba("FFF0D0")
        bs.inputs["Emission Strength"].default_value = .25
    MATS[name] = m
    return m

def finish(obj, name, mat, weight=None):
    obj.name = name
    obj.data.materials.clear()
    obj.data.materials.append(material(mat))
    if obj.type == "MESH":
        for p in obj.data.polygons:
            p.use_smooth = True
        if weight is not None:
            for v in obj.data.vertices:
                point = obj.matrix_world @ v.co
                w = {weight: 1.0} if isinstance(weight, str) else weight(point)
                for bone, value in w.items():
                    if value <= .001:
                        continue
                    group = obj.vertex_groups.get(bone) or obj.vertex_groups.new(name=bone)
                    group.add([v.index], value, "REPLACE")
            WEIGHTED.append(obj)
    return obj

def sphere(name, center, scale, mat, weight=None, rotation=None, seg=24, rings=14):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg, ring_count=rings, location=center)
    o = bpy.context.object
    o.scale = scale
    if rotation:
        o.rotation_euler = rotation
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return finish(o, name, mat, weight)

def ellipsoid_between(name, a, b, width, depth, mat, weight=None):
    a, b = V(a), V(b)
    bpy.ops.mesh.primitive_uv_sphere_add(segments=24, ring_count=14, location=(a+b)*.5)
    o = bpy.context.object
    o.rotation_euler = (b-a).to_track_quat("Z", "Y").to_euler()
    o.scale = (width, depth, (b-a).length*.5)
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    return finish(o, name, mat, weight)

def surface(name, verts, faces, mat, weight=None):
    mesh = bpy.data.meshes.new(name)
    mesh.from_pydata(verts, [], faces)
    mesh.update()
    # Projection par face sur l'axe dominant pour les matières répétées dans Unity.
    uv=mesh.uv_layers.new(name="UVMap")
    for p in mesh.polygons:
        n=p.normal
        axis=max(range(3),key=lambda i: abs(n[i]))
        axes=((1,2),(0,2),(0,1))[axis]
        for li in p.loop_indices:
            co=mesh.vertices[mesh.loops[li].vertex_index].co
            uv.data[li].uv=(co[axes[0]]*5,co[axes[1]]*5)
    o = bpy.data.objects.new(name, mesh)
    bpy.context.collection.objects.link(o)
    return finish(o, name, mat, weight)

def tube(name, pts, radius, mat, weight=None, cyclic=False):
    curve = bpy.data.curves.new(name, "CURVE")
    curve.dimensions = "3D"
    curve.resolution_u = 8
    curve.bevel_depth = radius
    curve.resolution_u = 8
    curve.bevel_resolution = 2
    spl = curve.splines.new("BEZIER")
    spl.bezier_points.add(len(pts)-1)
    for p, co in zip(spl.bezier_points, pts):
        p.co = co
        p.handle_left_type = p.handle_right_type = "AUTO"
    spl.use_cyclic_u = cyclic
    o = bpy.data.objects.new(name, curve)
    bpy.context.collection.objects.link(o)
    bpy.ops.object.select_all(action="DESELECT")
    o.select_set(True)
    bpy.context.view_layer.objects.active = o
    bpy.ops.object.convert(target="MESH")
    return finish(bpy.context.object, name, mat, weight)

def loft(name, rows, mat, weight=None, n=36, opening=0):
    # Rows are (z, x radius, y radius, center x, center y).
    if len(rows)>3:
        original=rows
        rows=[]
        subdivisions=6 if name=="Visage" else 3
        for j in range(len(original)-1):
            p0=original[max(0,j-1)];p1=original[j]
            p2=original[j+1];p3=original[min(len(original)-1,j+2)]
            for step in range(subdivisions):
                t=step/subdivisions
                row=tuple(.5*((2*b)+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t)
                          for a,b,c,d in zip(p0,p1,p2,p3))
                rows.append(row)
        rows.append(original[-1])
    verts, faces = [], []
    count = n+1 if opening else n
    for z, rx, ry, cx, cy in rows:
        for i in range(count):
            a = opening + (2*PI-2*opening)*i/n if opening else 2*PI*i/n
            x=cx+rx*math.sin(a);y=cy-ry*math.cos(a)
            if name=="Visage" and math.cos(a)>0:
                front=math.cos(a)**2
                def g(xc,zc,wx,wz):
                    return math.exp(-((x-xc)/wx)**2-((z-zc)/wz)**2)
                relief=.014*g(0,1.697,.016,.040)+.014*g(0,1.673,.021,.015)
                relief+=.005*(g(.053,1.675,.028,.025)+g(-.053,1.675,.028,.025))
                relief+=.004*g(0,1.600,.040,.018)
                y-=front*relief
            if name=="Pantalon cargo":
                fold=1+.018*math.sin(36*z+3*a)*math.exp(-((z-.48)/.25)**2)
                x=cx+(x-cx)*fold;y=cy+(y-cy)*fold
            verts.append((x,y,z))
    for j in range(len(rows)-1):
        for i in range(n):
            k = j*count+i
            q = j*count+(i+1 if opening else (i+1)%n)
            faces.append((k, q, q+count, k+count))
    if not opening:
        faces.append(tuple(range(n-1, -1, -1)))
        faces.append(tuple((len(rows)-1)*count+i for i in range(n)))
    return surface(name, verts, faces, mat, weight)

def sweep(name, centers, radii, mat, weight=None, n=18):
    if len(centers)>2:
        original=centers;oldr=radii;centers=[];radii=[]
        for j in range(len(original)-1):
            a,b,c,d=[V(original[k]) for k in (max(0,j-1),j,j+1,min(len(original)-1,j+2))]
            for step in range(4):
                t=step/4
                centers.append(.5*(2*b+(-a+c)*t+(2*a-5*b+4*c-d)*t*t+(-a+3*b-3*c+d)*t*t*t))
                radii.append(tuple(oldr[j][k]*(1-t)+oldr[j+1][k]*t for k in range(2)))
        centers.append(original[-1]);radii.append(oldr[-1])
    verts, faces = [], []
    for j, center in enumerate(centers):
        tangent = V(centers[min(j+1, len(centers)-1)]) - V(centers[max(0, j-1)])
        tangent.normalize()
        u = tangent.cross(V((0, 1, 0))).normalized()
        v = tangent.cross(u).normalized()
        rx, ry = radii[j]
        for i in range(n):
            a = 2*PI*i/n
            verts.append(V(center) + u*(rx*math.cos(a)) + v*(ry*math.sin(a)))
    for j in range(len(centers)-1):
        for i in range(n):
            k = j*n+i
            q = j*n+(i+1)%n
            faces.append((k, q, q+n, k+n))
    faces.extend((tuple(range(n-1, -1, -1)), tuple((len(centers)-1)*n+i for i in range(n))))
    return surface(name, verts, faces, mat, weight)

def box(name, center, size, mat, weight=None, bevel=.015, rotation=None):
    bpy.ops.mesh.primitive_cube_add(size=1, location=center)
    o = bpy.context.object
    o.scale = size
    if rotation:
        o.rotation_euler = rotation
    bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
    mod = o.modifiers.new("Rounded edges", "BEVEL")
    mod.width, mod.segments = bevel, 3
    bpy.ops.object.modifier_apply(modifier=mod.name)
    return finish(o, name, mat, weight)

def export_fbx(path, objects=None, animated=False, ratio=1):
    bpy.ops.object.select_all(action="DESELECT")
    items = objects if objects is not None else [o for o in scene.objects if o.type in ("MESH", "ARMATURE")]
    if ratio<1:
        for o in items:
            if o.type!="MESH": continue
            bpy.ops.object.select_all(action="DESELECT")
            o.select_set(True);bpy.context.view_layer.objects.active=o
            dec=o.modifiers.new("Maillage de jeu","DECIMATE")
            dec.ratio=ratio
            if len(o.modifiers)>1:
                bpy.ops.object.modifier_move_to_index(modifier=dec.name,index=0)
            bpy.ops.object.modifier_apply(modifier=dec.name)
        bpy.ops.object.select_all(action="DESELECT")
    for o in items:
        o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, axis_forward="-Z", axis_up="Y",
        apply_scale_options="FBX_SCALE_ALL", add_leaf_bones=False, bake_anim=animated,
        bake_anim_use_all_actions=animated, bake_anim_use_nla_strips=False,
        bake_anim_simplify_factor=0.0, mesh_smooth_type="FACE")

def save_source(name):
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(SOURCE, name + ".blend"), compress=True)

def save_png(path, width, height, rows):
    def chunk(t, data):
        return struct.pack(">I", len(data)) + t + data + struct.pack(">I", zlib.crc32(t+data) & 0xffffffff)
    raw = b"".join(b"\0" + bytes(row) for row in rows)
    with open(path, "wb") as f:
        f.write(b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", width, height, 8, 2, 0, 0, 0)) +
                chunk(b"IDAT", zlib.compress(raw, 8)) + chunk(b"IEND", b""))

def make_textures():
    folder = os.path.join(EXPORT, "Textures")
    os.makedirs(folder, exist_ok=True)
    for name, hexstr in PALETTE.items():
        base = [int(hexstr[i:i+2], 16) for i in (0, 2, 4)]
        rng = random.Random(name)
        rows = []
        for y in range(128):
            row = []
            for x in range(128):
                noise = rng.uniform(-.018, .018)
                if name in ("Jacket", "JacketEdge", "Pants", "PantsEdge", "Shirt"):
                    noise += .022*math.sin(x*PI/2)*math.cos(y*PI/2)
                if name.startswith("Skin"):
                    noise *= .45
                row.extend(max(0, min(255, round(c*(1+noise)))) for c in base)
            rows.append(row)
        save_png(os.path.join(folder, "LS3_" + name + ".png"), 128, 128, rows)

def limb_weights(a, b, start, end, axis=2):
    def weights(p):
        t = max(0, min(1, (p[axis]-start)/(end-start)))
        t = t*t*(3-2*t)
        return {a: 1-t, b: t}
    return weights

def character():
    head = "Head"
    torso = limb_weights("Hips", "Chest", 1.06, 1.38)
    loft("T-shirt", [(1.015,.195,.116,0,0),(1.07,.20,.117,0,0),(1.27,.194,.113,0,0),
                      (1.45,.22,.12,0,0),(1.51,.105,.082,0,0)], "Shirt", torso)
    jacket_rows = [(1.06,.218,.135,0,.006),(1.10,.225,.139,0,.004),(1.25,.212,.132,0,.004),
                   (1.40,.239,.137,0,.003),(1.47,.243,.129,0,.004),(1.51,.135,.093,0,.003)]
    loft("Veste ouverte", jacket_rows, "Jacket", torso, 44, .38)
    for s in (-1, 1):
        edge = [(s*rx*math.sin(.38), cy-ry*math.cos(.38)-.003, z) for z,rx,ry,cx,cy in jacket_rows]
        tube("Bord de veste", edge, .006, "JacketEdge", torso)
        tube("Surpiqure", [(x+s*.006,y-.002,z) for x,y,z in edge], .0015, "Stitch", torso)
        # Revers, poches poitrine et poches obliques.
        surface("Revers", [(s*.050,-.094,1.51),(s*.112,-.080,1.52),(s*.168,-.105,1.46),
                           (s*.080,-.133,1.435)], [(0,1,2,3)], "JacketEdge", "Chest")
        box("Poche poitrine", (s*.138,-.118,1.377), (.077,.012,.025), "JacketEdge", "Chest", .007)
        tube("Poche latérale", [(s*.164,-.101,1.18),(s*.144,-.114,1.22),(s*.131,-.123,1.25)],
             .003, "JacketEdge", torso)
    loft("Ourlet veste", [(1.061,.220,.138,0,.006),(1.077,.224,.140,0,.005)], "JacketEdge", torso, 44, .38)
    loft("Cou", [(1.475,.064,.066,0,.004),(1.54,.061,.063,0,.002),(1.60,.065,.063,0,0)], "Skin", "Neck")
    tube("Col du tee", [( .076*math.sin(a),-.075*math.cos(a),1.504) for a in [2*PI*i/24 for i in range(24)]],
         .005, "Shirt", "Neck", True)
    # Face modelée par sections, avec mâchoire et pommettes.
    face_rows=[(1.557,.035,.045,0,-.010),(1.568,.055,.062,0,-.008),
                     (1.60,.074,.075,0,-.004),(1.65,.088,.086,0,0),
                     (1.70,.100,.093,0,.002),(1.75,.102,.094,0,.003),
                     (1.79,.094,.087,0,.007),(1.82,.064,.062,0,.009),(1.835,.012,.015,0,.008)]
    loft("Visage", face_rows, "Skin", head, 96)
    def face_y(x,z):
        a,b=face_rows[0],face_rows[-1]
        for j in range(len(face_rows)-1):
            if face_rows[j][0]<=z<=face_rows[j+1][0]:
                a,b=face_rows[j],face_rows[j+1];break
        t=max(0,min(1,(z-a[0])/(b[0]-a[0])))
        rx=a[1]+(b[1]-a[1])*t;ry=a[2]+(b[2]-a[2])*t;cy=a[4]+(b[4]-a[4])*t
        return cy-ry*math.sqrt(max(0,1-(x/rx)**2))
    for s in (-1, 1):
        sphere("Oreille", (s*.103,.003,1.691), (.022,.018,.038), "Skin", head)
        sphere("Conque", (s*.112,-.010,1.693), (.010,.008,.023), "SkinShade", head)
        tube("Hélix", [(s*.110,-.014,1.720),(s*.121,-.013,1.705),(s*.118,-.013,1.684)], .003, "SkinLight", head)
        x = s*.043
        ev,ef=[],[]
        for i in range(17):
            t=i/16
            xx=x+(t-.5)*.053
            zz=1.707+s*(t-.5)*.002
            h=.0105*math.sin(PI*t)**.8
            for j in range(5):
                v=j/2-1
                z=zz+v*h
                ev.append((xx,face_y(xx,z)-.003-.006*math.sin(PI*t)*(1-v*v),z))
        for i in range(16):
            for j in range(4):
                k=i*5+j;ef.append((k,k+5,k+6,k+1))
        surface("Sclère en amande",ev,ef,"EyeWhite",head)
        fy=face_y(x,1.707)
        sphere("Iris", (x,fy-.0095,1.707), (.009,.0025,.009), "Iris", head, rotation=(0,0,s*.28))
        sphere("Pupille", (x,fy-.0115,1.707), (.0045,.002,.0065), "Pupil", head, rotation=(0,0,s*.28))
        sphere("Reflet", (x-.002,fy-.014,1.711), (.002,.0013,.002), "Glint", head, seg=12, rings=8)
        upper=[];lower=[]
        for i in range(5):
            t=i/4;xx=x+(t-.5)*.054
            h=.0105*math.sin(PI*t)**.8
            zu=1.707+s*(t-.5)*.002+h
            zl=1.707+s*(t-.5)*.002-h
            upper.append((xx,face_y(xx,zu)-.0035,zu))
            lower.append((xx,face_y(xx,zl)-.0035,zl))
        tube("Paupière supérieure",upper,.0024,"SkinShade",head)
        tube("Paupière inférieure",lower,.0017,"SkinLight",head)
        brow=[]
        for t in (0,.25,.55,.8,1):
            xx=s*(.018+.058*t);zz=1.739+.006*math.sin(PI*t)-.002*t
            brow.append((xx,face_y(xx,zz)-.004,zz))
        sweep("Sourcil",brow,[(.002,.002),(.004,.003),(.0045,.003),(.0035,.0025),(.001,.001)],
              "Hair",head,12)
    for s in (-1,1):
        sphere("Narine", (s*.012,-.104,1.665), (.004,.002,.0025), "SkinShade", head)
    # Lèvres souples raccordées au visage.
    for upper,mat in ((True,"Lip"),(False,"LipLower")):
        lv,lf=[],[]
        for i in range(21):
            t=i/20;xx=(t-.5)*.050;fade=math.sin(PI*t)**.8
            seam=1.636+.0012*fade
            cupid=1-.32*math.exp(-(xx/.006)**2)
            for j in range(5):
                v=j/4
                zz=seam+(1 if upper else -1)*v*(.0065 if upper else .0085)*fade*(cupid if upper else 1)
                yy=face_y(xx,zz)-.002-.006*fade*math.sin(PI*(.15+.80*v))
                lv.append((xx,yy,zz))
        for i in range(20):
            for j in range(4):
                k=i*5+j
                lf.append((k,k+5,k+6,k+1) if upper else (k+1,k+6,k+5,k))
        surface("Lèvre supérieure" if upper else "Lèvre inférieure",lv,lf,mat,head)
    # Coiffure courte avec ligne frontale et dégradé aux tempes.
    def hair_point(a,z):
        if z>=1.775:
            # Un dôme arrondi au sommet de la tête, avec les vagues de la coupe.
            t=max(0,min(.9999,(z-1.775)/.078))
            dome=math.sqrt(max(.0001,1-t*t))
            rx=.108*dome;ry=.100*dome;cy=.007
        elif z<=1.775:
            lo,hi=face_rows[0],face_rows[-1]
            for j in range(len(face_rows)-1):
                if face_rows[j][0]<=z<=face_rows[j+1][0]:
                    lo,hi=face_rows[j],face_rows[j+1];break
            t=max(0,min(1,(z-lo[0])/(hi[0]-lo[0])))
            rx=lo[1]+(hi[1]-lo[1])*t;ry=lo[2]+(hi[2]-lo[2])*t;cy=lo[4]+(hi[4]-lo[4])*t
            rx+=.007;ry+=.008
        wave=.0012*math.sin(2*PI*((z-1.78)/.012 + .34*math.sin(2*a)+.15*math.sin(5*a)))
        wave*=min(1,max(0,(1.853-z)/.012))
        return ((rx+wave)*math.sin(a),cy-(ry+wave)*math.cos(a),z)
    verts,faces=[],[]
    for j in range(25):
        for i in range(96):
            a=2*PI*i/96
            edge=1.737+.052*math.cos(a)+.004*math.cos(2*a)
            z=edge+(1.853-edge)*j/24
            verts.append(hair_point(a,z))
    for j in range(24):
        for i in range(96):
            k=j*96+i;q=j*96+(i+1)%96
            faces.append((k,q,q+96,k+96))
    faces.append(tuple(24*96+i for i in range(96)))
    surface("Cheveux courts", verts, faces, "Hair", head)
    for j in range(9):
        pts=[]
        for i in range(15):
            a=-1.20+2.40*i/14
            z=1.801+j*.0053+.003*math.sin(2*a+j*.35)
            pts.append(hair_point(a,z))
        tube("Vagues de la coupe",pts,.00085,"HairLight",head)
    # Chaîne et pendentif.
    tube("Chaîne", [(-.058,-.066,1.502),(-.049,-.098,1.466),(0,-.120,1.438),
                     (.049,-.098,1.466),(.058,-.066,1.502)], .0026, "Metal", "Chest")
    sphere("Pendentif", (0,-.121,1.43), (.012,.004,.016), "Gem", "Chest")
    loft("Bassin pantalon", [(.875,.060,.063,0,.004),(.905,.141,.094,0,.004),(.94,.184,.105,0,.004),
                            (1.025,.186,.110,0,.002),(1.06,.178,.104,0,.002)], "Pants", "Hips")
    for s in (-1, 1):
        side = ".L" if s == 1 else ".R"
        upper, lower, foot = "Thigh"+side, "Shin"+side, "Foot"+side
        knee = limb_weights(lower, upper, .48, .63)
        # Jambe fuselée avec plis et poches latérales.
        loft("Pantalon cargo", [(.17,.060,.061,s*.135,.012),(.20,.072,.067,s*.134,.012),
                               (.26,.068,.074,s*.130,.012),(.40,.074,.080,s*.125,.009),
                               (.53,.080,.084,s*.118,.003),(.66,.088,.091,s*.110,.002),
                               (.81,.093,.099,s*.099,.003),(.95,.093,.100,s*.091,.004)],
             "Pants", knee, 32)
        box("Poche cargo", (s*.190,.001,.77), (.039,.119,.164), "PantsEdge", upper, .016)
        box("Rabat cargo", (s*.205,-.005,.837), (.030,.122,.048), "Pants", upper, .009)
        sphere("Bouton cargo", (s*.222,-.012,.826), (.006,.007,.007), "Metal", upper, seg=12, rings=8)
        loft("Bord de cheville", [(.155,.064,.065,s*.135,.012),(.182,.066,.065,s*.135,.012)],
             "PantsEdge", lower, 28)
        tube("Couture pantalon", [(s*.203,.008,.23),(s*.201,.008,.44),(s*.207,.008,.66),(s*.185,.008,.94)],
             .0015, "PantsEdge", knee)
        # Semelles, empeignes, languettes et lacets.
        loft("Semelle", [(.018,.073,.146,s*.135,-.054),(.030,.077,.150,s*.135,-.054),
                        (.049,.077,.149,s*.135,-.054)], "Sole", foot, 36)
        loft("Basket", [(.047,.073,.145,s*.135,-.054),(.064,.073,.143,s*.135,-.054),
                       (.091,.071,.126,s*.135,-.048),(.127,.063,.090,s*.135,-.025),
                       (.170,.055,.057,s*.135,.005)], "Shoe", foot, 36)
        tube("Piping semelle", [(s*.135+.076*math.sin(a),-.054-.149*math.cos(a),.050)
                                for a in [2*PI*i/32 for i in range(32)]], .0024, "JacketEdge", foot, True)
        for j in range(4):
            y = -.125+j*.022
            z = .123+j*.012
            tube("Lacet", [(s*.135-.032,y,z),(s*.135,y-.004,z+.006),(s*.135+.032,y,z)],
                 .0031, "Lace", foot)
            for side_x in (-1,1):
                sphere("Œillet",(s*.135+side_x*.034,y,z),(.005,.005,.0035),"Metal",foot,seg=12,rings=8)
        sphere("Languette",(s*.135,-.072,.144),(.032,.063,.011),"JacketEdge",foot,rotation=(.47,0,0))
        for side_x in (-1,1):
            tube("Couture basket",[(s*.135+side_x*.070,-.12,.064),
                 (s*.135+side_x*.070,-.045,.090),(s*.135+side_x*.055,.024,.135)],
                 .0025,"Stitch",foot)
        ua, fa, hand = "UpperArm"+side, "ForeArm"+side, "Hand"+side
        armweight = limb_weights(fa, ua, 1.18, 1.29)
        def sleeve_weight(p):
            if p.z <= 1.34: return armweight(p)
            t=max(0,min(1,(p.z-1.34)/.15))*.85
            return {"Chest":t,ua:1-t}
        loft("Manche",[(1.065,.051,.052,s*.368,-.015),(1.10,.056,.058,s*.361,-.012),
                       (1.19,.061,.063,s*.343,-.007),(1.25,.065,.065,s*.322,-.003),
                       (1.34,.070,.074,s*.284,0),(1.41,.071,.080,s*.247,.002),
                       (1.45,.065,.082,s*.222,.003),(1.48,.043,.063,s*.203,.004),
                       (1.495,.015,.033,s*.193,.004)], "Jacket", sleeve_weight, 32)
        sweep("Poignet veste", [(s*.367,-.015,1.085),(s*.373,-.018,1.036)],
              [(.052,.053),(.049,.050)], "JacketEdge", fa, 24)
        sphere("Main", (s*.375,-.020,.998), (.044,.031,.069), "Skin", hand,
               rotation=(0,s*.10,0))
        sphere("Pouce", (s*.342,-.044,1.006), (.018,.022,.044), "Skin", hand,
               rotation=(0,s*.22,0))
        for j in range(4):
            x = s*(.353+j*.015)
            sphere("Doigt", (x,-.021,.953- .006*math.sin(j*PI/3)), (.011,.020,.039),
                   "Skin", hand, seg=16, rings=10)

    armdata = bpy.data.armatures.new("Stony_v3_Skeleton")
    arm = bpy.data.objects.new("Stony_v3_Rig", armdata)
    bpy.context.collection.objects.link(arm)
    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    bpy.ops.object.mode_set(mode="EDIT")
    bones = armdata.edit_bones
    def bone(name, a, b, parent=None):
        eb = bones.new(name)
        eb.head, eb.tail = a, b
        if parent:
            eb.parent = bones[parent]
        eb.align_roll(V((0,-1,0)))
    bone("Hips",(0,0,.91),(0,0,1.10))
    bone("Chest",(0,0,1.10),(0,0,1.49),"Hips")
    bone("Neck",(0,0,1.49),(0,0,1.58),"Chest")
    bone("Head",(0,0,1.58),(0,0,1.84),"Neck")
    for s in (-1,1):
        side = ".L" if s==1 else ".R"
        bone("Thigh"+side,(s*.09,0,.94),(s*.118,0,.55),"Hips")
        bone("Shin"+side,(s*.118,0,.55),(s*.135,.012,.17),"Thigh"+side)
        bone("Foot"+side,(s*.135,.012,.17),(s*.135,-.15,.035),"Shin"+side)
        bone("UpperArm"+side,(s*.205,0,1.46),(s*.322,-.003,1.25),"Chest")
        bone("ForeArm"+side,(s*.322,-.003,1.25),(s*.373,-.018,1.036),"UpperArm"+side)
        bone("Hand"+side,(s*.373,-.018,1.036),(s*.375,-.02,.923),"ForeArm"+side)
    bpy.ops.object.mode_set(mode="OBJECT")
    # Regroupement par matière pour limiter les appels de rendu.
    groups = {}
    for o in WEIGHTED:
        groups.setdefault(o.data.materials[0].name, []).append(o)
    for matname, objs in groups.items():
        bpy.ops.object.select_all(action="DESELECT")
        for o in objs:
            o.select_set(True)
        bpy.context.view_layer.objects.active = objs[0]
        if len(objs)>1:
            bpy.ops.object.join()
        o = bpy.context.object
        o.name = "Stony_" + matname
        o.parent = arm
        mod = o.modifiers.new("Déformation", "ARMATURE")
        mod.object = arm
    bpy.ops.object.select_all(action="DESELECT")
    arm.select_set(True)
    bpy.context.view_layer.objects.active = arm
    def animate(name, frames, values):
        arm.animation_data_create()
        action = bpy.data.actions.new(name)
        arm.animation_data.action = action
        for f, angles in zip(frames, values):
            for pb in arm.pose.bones:
                pb.rotation_mode = "XYZ"
                pb.rotation_euler = tuple(angles.get(pb.name, (0,0,0)))
                pb.keyframe_insert(data_path="rotation_euler", frame=f, group=pb.name)
        action.name = name
        action.use_fake_user = True
        return action
    idle=animate("Idle", [1,25,49], [
        {"Head":(0,0,-.025)}, {"Head":(.018,0,.025),"Chest":(.012,0,0)}, {"Head":(0,0,-.025)}])
    animate("Wave", [1,10,18,25,32,40,49], [
        {}, {"UpperArm.L":(0,0,1.80),"ForeArm.L":(0,0,.55)},
        {"UpperArm.L":(0,0,1.92),"ForeArm.L":(0,0,.95)},
        {"UpperArm.L":(0,0,1.80),"ForeArm.L":(0,0,.48)},
        {"UpperArm.L":(0,0,1.92),"ForeArm.L":(0,0,.95)},
        {"UpperArm.L":(0,0,1.80),"ForeArm.L":(0,0,.55)}, {}])
    animate("Cheer", [1,12,24,36,49], [
        {}, {"UpperArm.L":(0,0,2.20),"UpperArm.R":(0,0,-2.20)},
        {"UpperArm.L":(0,0,2.45),"UpperArm.R":(0,0,-2.45),"Head":(.07,0,0)},
        {"UpperArm.L":(0,0,2.20),"UpperArm.R":(0,0,-2.20)}, {}])
    arm.animation_data.action = idle
    scene.frame_start, scene.frame_end = 1, 49
    scene.frame_set(1)
    save_source("CHR_11_Stony_v3")
    export_fbx(os.path.join(EXPORT, "CHR_11_Stony_v3.fbx"), animated=True, ratio=.48)

def frog():
    # Dos continu, du museau à l'arrière-train. Le ventre repose sur le support.
    sections = [(-.53,.055,.085,.145),(-.49,.17,.12,.16),(-.40,.27,.16,.18),
                (-.29,.30,.19,.20),(-.15,.31,.21,.22),(.02,.30,.22,.23),
                (.18,.25,.19,.21),(.30,.15,.13,.18),(.35,.055,.075,.15)]
    original=sections
    sections=[]
    for j in range(len(original)-1):
        a,b,c,d=[original[k] for k in (max(0,j-1),j,j+1,min(len(original)-1,j+2))]
        for step in range(4):
            t=step/4
            sections.append(tuple(.5*(2*q+(-p+r)*t+(2*p-5*q+4*r-s)*t*t+(-p+3*q-3*r+s)*t*t*t)
                                  for p,q,r,s in zip(a,b,c,d)))
    sections.append(original[-1])
    verts, faces = [], []
    n = 40
    for y, rx, rz, cz in sections:
        for i in range(n):
            a = 2*PI*i/n
            verts.append((rx*math.sin(a),y,cz+rz*math.cos(a)))
    for j in range(len(sections)-1):
        for i in range(n):
            k=j*n+i; q=j*n+(i+1)%n
            faces.append((k,q,q+n,k+n))
    faces.extend((tuple(range(n-1,-1,-1)),tuple((len(sections)-1)*n+i for i in range(n))))
    body = surface("Corps de la grenouille", verts, faces, "FrogBack")
    # Le ventre suit la courbure du corps avec une limite régulière.
    bv,bf=[],[]
    belly_sections=sections[4:-4]
    for index,(y,rx,rz,cz) in enumerate(belly_sections):
        taper=min(1, index/4, (len(belly_sections)-1-index)/4)
        for j in range(17):
            a=PI+(j/8-1)*1.12*max(.005,taper)
            bv.append(((rx+.0015)*math.sin(a),y,cz+(rz+.0015)*math.cos(a)))
    for i in range(len(belly_sections)-1):
        for j in range(16):
            k=i*17+j;bf.append((k,k+1,k+18,k+17))
    surface("Ventre crème",bv,bf,"FrogBelly")
    for s in (-1, 1):
        # Yeux saillants et ligne tympanique.
        sphere("Relief orbital", (s*.186,-.335,.325), (.103,.109,.094), "FrogWet")
        direction=V((s*.52,-.85,.10)).normalized()
        eye=V((s*.186,-.335,.325))+direction*.098
        rot=(-.10,0,s*.55)
        sphere("Iris doré", eye, (.069,.028,.064), "FrogEye", rotation=rot)
        pupil=eye+direction*.028
        sphere("Pupille horizontale", pupil, (.042,.009,.018), "FrogPupil", rotation=rot)
        glint=pupil+direction*.009+V((-.014,0,.015))
        sphere("Reflet de l'œil", glint, (.010,.004,.008), "Glint", rotation=rot, seg=12, rings=8)
        sphere("Tympan", (s*.286,-.24,.255), (.022,.067,.065), "FrogDark")
        sphere("Centre tympan", (s*.303,-.24,.256), (.010,.045,.043), "FrogLight")
        tube("Bourrelet doré", [(s*.10,-.46,.255),(s*.26,-.30,.30),(s*.29,-.09,.33),
                               (s*.25,.12,.34),(s*.14,.28,.27)], .007, "FrogStripe")
        tube("Ligne de bouche", [(0,-.525,.145),(s*.15,-.493,.144),(s*.257,-.41,.156),
                                (s*.29,-.30,.18)], .008, "FrogDark")
        sphere("Narine", (s*.105,-.496,.216), (.024,.014,.018), "FrogDark", seg=14, rings=8)
        # Cuisse, tibia replié et patte arrière.
        ellipsoid_between("Cuisse", (s*.20,.27,.20),(s*.49,-.02,.18), .145,.135, "FrogBack")
        ellipsoid_between("Tibia replié", (s*.50,-.04,.15),(s*.38,.32,.075), .080,.085, "FrogWet")
        ellipsoid_between("Tarse", (s*.38,.32,.07),(s*.55,.04,.035), .053,.052, "FrogBack")
        for j in range(4):
            p0 = (s*(.50+j*.015),.06-j*.01,.045)
            p1 = (s*(.55+j*.043),-.09-j*.031,.021)
            tube("Doigt arrière", [p0,((p0[0]+p1[0])*.5,(p0[1]+p1[1])*.5,.036),p1],
                 .016, "FrogLight")
            sphere("Disque arrière", p1, (.025,.034,.014), "FrogStripe", seg=12, rings=8)
        sweep("Bras et avant-bras",[(s*.245,-.26,.20),(s*.32,-.31,.14),
             (s*.37,-.36,.074),(s*.39,-.42,.050),(s*.39,-.48,.042)],
             [(.060,.058),(.051,.048),(.041,.038),(.032,.028),(.030,.023)],"FrogBack",n=16)
        for j in range(3):
            end=(s*(.34+j*.055),-.57-j*.012,.022)
            tube("Doigt avant", [(s*.38,-.46,.05),(s*(.36+j*.025),-.52,.035),end], .012, "FrogLight")
            sphere("Disque avant", end, (.020,.027,.012), "FrogStripe", seg=12, rings=8)
        # Bandes sur les cuisses, visibles en vue isométrique.
        for j in range(3):
            y=.02+j*.07
            tube("Bande de patte", [(s*.38,y,.286),(s*.45,y-.02,.264),(s*.50,y-.036,.21)],
                 .006, "FrogDark")
    rng = random.Random(214)
    for j in range(28):
        y=rng.uniform(-.32,.23)
        x=rng.uniform(-.22,.22)
        # Projection des taches sur le dos.
        nearest=min(sections, key=lambda a: abs(a[0]-y))
        _,rx,rz,cz=nearest
        if abs(x) > rx*.83:
            continue
        z=cz+rz*math.sqrt(max(0,1-(x/rx)**2))
        r=rng.uniform(.010,.026)
        sphere("Moucheture", (x,y,z-.003), (r,r*rng.uniform(.75,1.7),.005),
               "FrogDark" if j%3 else "FrogLight", seg=12, rings=8)
    bpy.ops.object.select_all(action="DESELECT")
    meshes=[o for o in scene.objects if o.type=="MESH"]
    for o in meshes: o.select_set(True)
    bpy.context.view_layer.objects.active=body
    bpy.ops.object.join()
    body.name="Grenouille Stony v3"
    save_source("Stony_Frog_v3")
    export_fbx(os.path.join(EXPORT, "Stony_Frog_v3.fbx"), ratio=.40)

def home():
    rng = random.Random(941)
    def rock(name, center, scale, mat, detail=2):
        bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=detail, radius=1, location=center)
        o=bpy.context.object
        for v in o.data.vertices:
            v.co *= rng.uniform(.90,1.10)
        o.rotation_euler=(rng.uniform(-.16,.16),rng.uniform(-.14,.14),rng.uniform(-.22,.22))
        o.scale=scale
        bpy.ops.object.transform_apply(location=True, rotation=True, scale=True)
        o.name=name
        o.data.materials.clear()
        o.data.materials.append(material(mat))
        return o
    # Île stratifiée. Les anneaux irréguliers forment la tranche du diorama.
    n=64
    irregular=[1+rng.uniform(-.045,.045)+.045*math.sin(i*2*PI/n*5) for i in range(n)]
    levels=[(-2.15,.43,"Rock"),(-1.78,.67,"RockLight"),(-1.52,.73,"Rock"),
            (-1.27,.78,"Earth"),(-.91,.85,"RockLight"),(-.67,.90,"Rock"),
            (-.39,.97,"Earth"),(-.17,1.00,"Moss"),(.00,.99,"Moss")]
    verts,faces=[],[]
    for z,r,mat in levels:
        for i in range(n):
            a=2*PI*i/n
            verts.append((4.45*r*irregular[i]*math.sin(a), 3.55*r*irregular[i]*math.cos(a),
                          z+.07*math.sin(a*7+.5)*r))
    for j in range(len(levels)-1):
        for i in range(n):
            k=j*n+i;q=j*n+(i+1)%n
            faces.append((k,k+n,q+n,q))
    mesh=bpy.data.meshes.new("Strates")
    mesh.from_pydata(verts,[],faces); mesh.update()
    island=bpy.data.objects.new("Île de Stony",mesh); bpy.context.collection.objects.link(island)
    names=["Rock","RockLight","Earth","Moss"]
    for name in names: mesh.materials.append(material(name))
    for p in mesh.polygons:
        p.material_index=names.index(levels[p.index//n+1][2])
    # Plateau herbeux, bassin et chemin.
    sphere("Plateau de mousse",(0,0,-.10),(4.40,3.50,.23),"Moss",seg=64,rings=20)
    sphere("Bassin turquoise",(0,-.83,.075),(2.08,1.71,.075),"Water",seg=64,rings=16)
    for i in range(32):
        a=2*PI*i/32
        r=rng.uniform(.91,1.07)
        x=2.04*r*math.cos(a);y=-.83+1.69*r*math.sin(a)
        rock("Galet de rive",(x,y,.10),(rng.uniform(.10,.23),rng.uniform(.10,.21),rng.uniform(.08,.17)),
             "RockLight" if i%3 else "Rock",1)
    # Sources et roches du fond.
    for i in range(14):
        x=rng.uniform(-2.7,2.7);y=rng.uniform(1.1,2.8)
        rock("Roche de fond",(x,y,.16+rng.random()*.14),
             (rng.uniform(.22,.55),rng.uniform(.20,.47),rng.uniform(.23,.66)),"RockLight" if i%3 else "Rock")
    # Arche en pierre construite par voussoirs.
    for i in range(11):
        a=PI*i/10
        x=1.03*math.cos(a); z=.44+1.30*math.sin(a)
        box("Arche de pierre",(x,1.75,z),(.48,.48,.55),"RockLight" if i%3 else "Rock",
            bevel=.09,rotation=(0,PI/2-a,0))
    for s in (-1,1):
        rock("Socle de l'arche",(s*1.0,1.75,.22),(.42,.48,.31),"Rock")
        sphere("Mousse sur l'arche",(s*.65,1.73,1.61),(.35,.27,.15),"Moss",seg=20,rings=12)
    # Petite chute et rideaux d'eau vers le bassin.
    for s in (-1,1):
        tube("Filet d'eau",[(s*1.42,1.25,.69),(s*1.39,.85,.52),(s*1.36,.47,.12)],.085,"Water")
    # Cascade qui s'échappe du bord avant.
    verts,faces=[],[]
    for j in range(14):
        t=j/13
        z=.10-2.60*t
        y=-3.23-.40*math.sin(min(t*4,1)*PI/2)-.08*t
        for i in range(11):
            u=(i/10-.5)
            verts.append((u*(.92+.18*t),y+.035*math.cos(u*PI*8+t*3),z))
    for j in range(13):
        for i in range(10):
            k=j*11+i;faces.append((k,k+1,k+12,k+11))
    surface("Chute d'eau",verts,faces,"Water")
    for i in range(8):
        x=-.44+i*.125
        tube("Reflet de cascade",[(x,-3.65,-.08),(x+.02,-3.70,-.9),(x-.02,-3.75,-1.8),
                                  (x,-3.79,-2.45)],.008 if i%2 else .013,"Foam")
    for i in range(22):
        x=rng.uniform(-.58,.58)
        sphere("Écume",(x,-3.64+rng.uniform(-.06,.06),.02+rng.uniform(0,.10)),
               (rng.uniform(.035,.10),.055,rng.uniform(.025,.060)),"Foam",seg=12,rings=8)
    # Branches et feuillage en bouquets, avec feuilles recourbées.
    leafverts,leaffaces,leafmats=[],[],[]
    def leaf(start, direction, length, width, shade):
        d=V(direction).normalized()
        side=V((-d.y,d.x,0)).normalized()
        base=len(leafverts)
        for j in range(6):
            t=j/5
            c=V(start)+d*length*t+V((0,0,length*.24*math.sin(PI*t)))
            w=width*max(.015,math.sin(PI*t))**.72
            leafverts.extend((c-side*w,c+V((0,0,w*.19)),c+side*w))
        for j in range(5):
            k=base+j*3
            leaffaces.extend(((k,k+3,k+1),(k+1,k+3,k+4),(k+1,k+4,k+2),(k+2,k+4,k+5)))
            leafmats.extend([shade]*4)
    treepos=[(-3.05,.90),(-2.7,2.0),(-1.7,2.7),(1.8,2.65),(2.8,1.7),(3.3,.65),
             (-3.5,-.5),(3.5,-.6),(-2.9,-1.4),(2.9,-1.6)]
    for idx,(x,y) in enumerate(treepos):
        h=rng.uniform(1.0,1.9)
        tube("Tronc",( [(x,y,.05),(x+.07,y,.5),(x-.08,y+.04,h)] ),.092,"Earth")
        for j in range(4):
            a=j*2*PI/4+idx*.63
            bx=x+math.cos(a)*.38;by=y+math.sin(a)*.38
            tube("Branche",[(x,y,h*.56),(bx,by,h*.83),(bx,by,h)],.042,"Earth")
            sphere("Cœur du feuillage",(bx,by,h),(.25,.25,.22),
                   "Leaf" if j%2 else "Moss",seg=16,rings=10)
            for k in range(24):
                aa=2*PI*k/9+j
                tier=k//9
                origin=(bx+math.cos(aa)*tier*.045,by+math.sin(aa)*tier*.045,h+.17-tier*.13)
                leaf(origin,(math.cos(aa),math.sin(aa),.36-tier*.22),
                     rng.uniform(.34,.51),rng.uniform(.075,.115),(idx+j+k)%2)
        for k in range(7):
            a=2*PI*k/7
            leaf((x,y,.12),(math.cos(a),math.sin(a),.55),rng.uniform(.27,.50),.07,k%2)
    for i in range(210):
        a=rng.uniform(0,2*PI); r=rng.uniform(.58,.96)
        x=4.1*r*math.cos(a);y=3.25*r*math.sin(a)
        if abs(x)<2.2 and -2.5<y<.8: continue
        for j in range(5):
            aa=a+2*PI*j/5
            leaf((x,y,.11),(math.cos(aa),math.sin(aa),rng.uniform(.4,1.4)),
                 rng.uniform(.14,.38),rng.uniform(.035,.065),j%2)
    leaves=surface("Feuillage",leafverts,leaffaces,"Leaf")
    leaves.data.materials.append(material("LeafLight"))
    for p,idx in zip(leaves.data.polygons,leafmats): p.material_index=idx
    # Nénuphars et nervures.
    for i in range(14):
        x=rng.uniform(-1.5,1.5); y=rng.uniform(-1.95,.15)
        if (x/1.8)**2+((y+.83)/1.5)**2>1: continue
        sphere("Nénuphar",(x,y,.16),(.19,.17,.026),"LeafLight",seg=20,rings=8)
        tube("Nervure",[(x-.15,y,.179),(x,y,.186),(x+.15,y,.179)],.007,"Leaf")
        if i%4 == 0:
            for j in range(6):
                a=2*PI*j/6
                sphere("Pétale",(x+.052*math.sin(a),y+.052*math.cos(a),.205),
                       (.026,.032,.055),"Foam",rotation=(.45*math.cos(a),.45*math.sin(a),0),seg=12,rings=8)
            sphere("Cœur de fleur",(x,y,.24),(.028,.028,.033),"Gold",seg=12,rings=8)
    for i in range(24):
        x=rng.uniform(-1.55,1.55); y=rng.uniform(-2.10,.35)
        if (x/1.8)**2+((y+.83)/1.5)**2>1: continue
        r=rng.uniform(.065,.16)
        tube("Rides de l'eau",[(x+r*math.cos(a),y+r*.54*math.sin(a),.150)
                              for a in [j*PI/6 for j in range(10)]],.005,"Foam")
    # Petites fleurs sur les berges.
    for i in range(42):
        a=rng.uniform(0,2*PI); r=rng.uniform(.72,.94)
        x=4.05*r*math.cos(a); y=3.20*r*math.sin(a)
        tube("Tige",[(x,y,.08),(x+.02,y,.23),(x+.025,y,.30)],.008,"Leaf")
        sphere("Fleur",(x+.025,y,.30),(.045,.045,.035),"Gold" if i%3 else "Foam",seg=10,rings=6)
    for i in range(40):
        x=rng.uniform(-3.4,3.4); y=rng.uniform(-2.9,2.8)
        if (x/3.9)**2+(y/3.1)**2>1 or (x/2.2)**2+((y+.83)/1.9)**2<1: continue
        rock("Pierre du sentier",(x,y,.10),(rng.uniform(.06,.14),rng.uniform(.06,.13),.055),"RockLight",1)
    # Relief de matière sur la roche et l'eau.
    for name, scale, strength in (("Rock",5,.24),("RockLight",6,.20),("Moss",16,.20),("Water",5,.18),
                                  ("Earth",9,.28),("Leaf",14,.18),("LeafLight",14,.18)):
        m=material(name); nt=m.node_tree
        noise=nt.nodes.new("ShaderNodeTexNoise"); noise.inputs["Scale"].default_value=scale
        bump=nt.nodes.new("ShaderNodeBump"); bump.inputs["Strength"].default_value=strength
        bump.inputs["Distance"].default_value=.10 if name!="Water" else .06
        nt.links.new(noise.outputs["Fac"],bump.inputs["Height"])
        bs=nt.nodes.get("Principled BSDF")
        nt.links.new(bump.outputs["Normal"],bs.inputs["Normal"])
        ramp=nt.nodes.new("ShaderNodeValToRGB")
        base=rgba(PALETTE[name])
        ramp.color_ramp.elements[0].color=tuple(c*.62 for c in base[:3])+(1,)
        ramp.color_ramp.elements[1].color=tuple(min(1,c*1.32) for c in base[:3])+(1,)
        nt.links.new(noise.outputs["Fac"],ramp.inputs[0]);nt.links.new(ramp.outputs["Color"],bs.inputs["Base Color"])
        if name=="Water":
            bs.inputs["Roughness"].default_value=.17
            bs.inputs["Metallic"].default_value=.12
    # Réduire les appels de rendu en réunissant les objets statiques par matière.
    buckets={}
    for o in list(scene.objects):
        if o.type=="MESH" and len(o.data.materials)==1:
            buckets.setdefault(o.data.materials[0].name,[]).append(o)
    for name,items in buckets.items():
        bpy.ops.object.select_all(action="DESELECT")
        for o in items: o.select_set(True)
        bpy.context.view_layer.objects.active=items[0]
        if len(items)>1: bpy.ops.object.join()
        bpy.context.object.name="Stony_Accueil_"+name
    def area(name, location, target, color, power, size):
        data=bpy.data.lights.new(name,"AREA");data.energy=power;data.color=color;data.shape="DISK";data.size=size
        obj=bpy.data.objects.new(name,data);bpy.context.collection.objects.link(obj)
        obj.location=location;obj.rotation_euler=(V(target)-obj.location).to_track_quat("-Z","Y").to_euler()
    area("Soleil chaud",(-4,-6,10),(0,0,0),(1,.79,.53),2600,6)
    area("Ciel bleu",(4,3,8),(0,0,0),(.49,.80,1),1900,6)
    data=bpy.data.cameras.new("Caméra accueil")
    cam=bpy.data.objects.new("Caméra accueil",data);bpy.context.collection.objects.link(cam)
    cam.location=(12,-19,13.5)
    cam.rotation_euler=(V((0,0,1.65))-cam.location).to_track_quat("-Z","Y").to_euler()
    data.type="ORTHO"; data.ortho_scale=19.0; scene.camera=cam
    # Fond dégradé en retrait, orienté selon la caméra.
    bpy.ops.mesh.primitive_plane_add(size=2, location=cam.location+(cam.rotation_euler.to_quaternion()@V((0,0,-35))))
    bg=bpy.context.object; bg.name="Fond de ciel"; bg.rotation_euler=cam.rotation_euler;bg.scale=(24,24,24)
    m=bpy.data.materials.new("Ciel dégradé");m.use_nodes=True
    nt=m.node_tree;nt.nodes.clear()
    tc=nt.nodes.new("ShaderNodeTexCoord");sep=nt.nodes.new("ShaderNodeSeparateXYZ")
    ramp=nt.nodes.new("ShaderNodeValToRGB")
    ramp.color_ramp.elements[0].color=rgba("173B48")
    ramp.color_ramp.elements[1].color=rgba("659A9D")
    em=nt.nodes.new("ShaderNodeEmission");out=nt.nodes.new("ShaderNodeOutputMaterial")
    nt.links.new(tc.outputs["Generated"],sep.inputs[0]);nt.links.new(sep.outputs["Y"],ramp.inputs[0])
    cloud=nt.nodes.new("ShaderNodeTexNoise");cloud.inputs["Scale"].default_value=6
    cloud.inputs["Detail"].default_value=3
    nt.links.new(tc.outputs["Generated"],cloud.inputs["Vector"])
    cloudr=nt.nodes.new("ShaderNodeValToRGB")
    cloudr.color_ramp.elements[0].position=.53
    cloudr.color_ramp.elements[1].position=.81
    nt.links.new(cloud.outputs["Fac"],cloudr.inputs[0])
    mix=nt.nodes.new("ShaderNodeMixRGB");mix.blend_type="MIX"
    mix.inputs[2].default_value=rgba("9EBBB5")
    mul=nt.nodes.new("ShaderNodeMath");mul.operation="MULTIPLY";mul.inputs[1].default_value=.28
    nt.links.new(cloudr.outputs["Color"],mul.inputs[0]);nt.links.new(mul.outputs[0],mix.inputs[0])
    nt.links.new(ramp.outputs["Color"],mix.inputs[1]);nt.links.new(mix.outputs[0],em.inputs["Color"])
    nt.links.new(em.outputs[0],out.inputs["Surface"])
    bg.data.materials.append(m)
    scene.cycles.samples=24
    scene.render.resolution_percentage=100
    scene.render.resolution_x,scene.render.resolution_y=720,1280
    save_source("Stony_Accueil_v3")
    scene.render.filepath=os.path.join(EXPORT,"HomePortrait_v3.png")
    bpy.ops.render.render(write_still=True)
    data.ortho_scale=17
    scene.render.resolution_x,scene.render.resolution_y=1280,720
    scene.render.filepath=os.path.join(EXPORT,"HomeLandscape_v3.png")
    bpy.ops.render.render(write_still=True)

if __name__ == "__main__":
    if args.part == "character":
        make_textures()
        character()
    elif args.part == "frog":
        frog()
    else:
        home()
