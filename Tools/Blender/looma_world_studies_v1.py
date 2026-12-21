"""Études visuelles LOOMA, sans modification des scènes de jeu.

Blender 5.3 : blender -b -t 4 --python-exit-code 1 -P ce_script -- --root PROJET
Les deux images sont des concepts à valider, pas des assets de production.
"""
import argparse
import math
import os
import random
import sys
from collections import defaultdict

import bpy
from mathutils import Vector, noise


parser = argparse.ArgumentParser()
parser.add_argument("--root", required=True)
parser.add_argument("--samples", type=int, default=24)
parser.add_argument("--study", choices=("both", "frozen", "city"), default="both")
args = parser.parse_args(sys.argv[sys.argv.index("--") + 1:])
out = os.path.join(os.path.abspath(args.root), "docs", "design", "expansion_v1")
os.makedirs(out, exist_ok=True)
bpy.context.preferences.filepaths.save_version = 0
PI = math.pi
V = Vector


def linear(c):
    c /= 255
    return c / 12.92 if c < .04045 else ((c + .055) / 1.055) ** 2.4


def col(h):
    return tuple(linear(int(h[i:i+2], 16)) for i in (0, 2, 4)) + (1,)


def mix(a, b, t):
    return tuple(x + (y-x)*t for x, y in zip(a, b))


def smooth(a, b, x):
    t = max(0, min(1, (x-a)/(b-a)))
    return t*t*(3-2*t)


def ns(x, y, z=0):
    return noise.noise(V((x, y, z)), noise_basis="PERLIN_ORIGINAL")


def reset():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete(use_global=False)
    for data in (bpy.data.meshes, bpy.data.materials, bpy.data.cameras, bpy.data.lights):
        for item in list(data):
            if item.users == 0:
                data.remove(item)


def mat(name, hexcolor, rough=.72, metal=0, bump=0, glow=0):
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nodes = m.node_tree.nodes
    nodes.clear()
    bs = nodes.new("ShaderNodeBsdfPrincipled")
    output = nodes.new("ShaderNodeOutputMaterial")
    m.node_tree.links.new(bs.outputs["BSDF"], output.inputs["Surface"])
    bs.inputs["Base Color"].default_value = col(hexcolor)
    bs.inputs["Roughness"].default_value = rough
    bs.inputs["Metallic"].default_value = metal
    if glow:
        bs.inputs["Emission Color"].default_value = col(hexcolor)
        bs.inputs["Emission Strength"].default_value = glow
    if bump:
        tex = nodes.new("ShaderNodeTexNoise")
        tex.inputs["Scale"].default_value = 5
        tex.inputs["Detail"].default_value = 3
        bn = nodes.new("ShaderNodeBump")
        bn.inputs["Strength"].default_value = bump
        bn.inputs["Distance"].default_value = .045
        m.node_tree.links.new(tex.outputs["Fac"], bn.inputs["Height"])
        m.node_tree.links.new(bn.outputs["Normal"], bs.inputs["Normal"])
    return m


class Batch:
    def __init__(self):
        self.parts = defaultdict(lambda: ([], []))

    def mesh(self, vertices, faces, material):
        vs, fs = self.parts[material]
        offset = len(vs)
        vs.extend(tuple(v) for v in vertices)
        fs.extend(tuple(offset+i for i in f) for f in faces)

    def box(self, center, size, material):
        x, y, z = center
        a, b, c = [v*.5 for v in size]
        vs = [(x+sx*a, y+sy*b, z+sz*c) for sz in (-1, 1) for sy in (-1, 1) for sx in (-1, 1)]
        fs = [(0, 2, 3, 1), (4, 5, 7, 6), (0, 1, 5, 4), (2, 6, 7, 3),
              (0, 4, 6, 2), (1, 3, 7, 5)]
        self.mesh(vs, fs, material)

    def cone(self, a, b, r1, r2, material, n=10):
        a, b = V(a), V(b)
        axis = (b-a).normalized()
        u = axis.cross(V((0, 0, 1)) if abs(axis.z) < .9 else V((0, 1, 0))).normalized()
        v = axis.cross(u).normalized()
        pts = [p + r*(u*math.cos(2*PI*i/n) + v*math.sin(2*PI*i/n))
               for p, r in ((a, r1), (b, r2)) for i in range(n)]
        faces = [(i, (i+1) % n, (i+1) % n+n, i+n) for i in range(n)]
        faces += [tuple(range(n-1, -1, -1)), tuple(range(n, n*2))]
        self.mesh(pts, faces, material)

    def oval(self, center, scale, material, n=10, rings=5, crag=0):
        c = V(center)
        vs = []
        for j in range(rings+1):
            t = PI*j/rings
            for i in range(n):
                a = 2*PI*i/n
                q = 1 + crag*math.sin(3*a+1.7*j)*math.sin(t)
                vs.append(c + V((scale[0]*math.sin(t)*math.cos(a)*q,
                                  scale[1]*math.sin(t)*math.sin(a)*q, scale[2]*math.cos(t))))
        fs = [(j*n+i, j*n+(i+1) % n, (j+1)*n+(i+1) % n, (j+1)*n+i)
              for j in range(rings) for i in range(n)]
        self.mesh(vs, fs, material)

    def ring(self, center, radius, thickness, material, n=32, m=6):
        x, y, z = center
        vs = []
        for i in range(n):
            a = 2*PI*i/n
            for j in range(m):
                b = 2*PI*j/m
                r = radius + thickness*math.cos(b)
                vs.append((x+r*math.cos(a), y+thickness*math.sin(b), z+r*math.sin(a)))
        fs = [(i*m+j, ((i+1) % n)*m+j, ((i+1) % n)*m+(j+1) % m, i*m+(j+1) % m)
              for i in range(n) for j in range(m)]
        self.mesh(vs, fs, material)

    def emit(self, prefix):
        for material, (vs, fs) in self.parts.items():
            mesh = bpy.data.meshes.new(prefix + "_" + material.name)
            mesh.from_pydata(vs, [], fs)
            mesh.update()
            obj = bpy.data.objects.new(mesh.name, mesh)
            bpy.context.collection.objects.link(obj)
            mesh.materials.append(material)


def dist_segment(x, y, a, b):
    dx, dy = b[0]-a[0], b[1]-a[1]
    t = max(0, min(1, ((x-a[0])*dx+(y-a[1])*dy)/(dx*dx+dy*dy)))
    return math.hypot(x-a[0]-t*dx, y-a[1]-t*dy)


def curved_path(points, steps=6):
    """Spline de Catmull-Rom pour garder des berges continues."""
    result = []
    extended = [points[0], *points, points[-1]]
    for i in range(1, len(extended)-2):
        a, b, c, d = (V(p) for p in extended[i-1:i+3])
        for j in range(steps):
            t = j/steps
            p = .5*((2*b) + (-a+c)*t + (2*a-5*b+4*c-d)*t*t + (-a+3*b-3*c+d)*t*t*t)
            result.append(tuple(p))
    return result + [points[-1]]


river = curved_path([(0.2, 2.8), (-.9, 1.1), (.2, -.6), (-.7, -2.4), (-1.7, -4.4)])


def river_dist(x, y):
    return min(dist_segment(x, y, a, b) for a, b in zip(river, river[1:]))


def frozen_height(x, y):
    h = .43 + .11*ns(x*.48, y*.48)
    peaks = [(-4.5, 4.0, 4.8, 4.0, 3.7), (-1.0, 5.0, 6.3, 4.4, 4.3),
             (3.6, 4.6, 5.0, 4.6, 3.6), (6.4, 2.8, 2.9, 2.7, 3.3)]
    mountains = 0
    for px, py, high, rx, ry in peaks:
        dx, dy = (x-px)/rx, (y-py)/ry
        d = math.hypot(dx, dy)
        ridge = 1 + .13*math.sin(5*math.atan2(dy, dx)+d*6)
        mountains = max(mountains, high*max(0, 1-d*ridge)**1.18)
    h += mountains*(.96 + .14*ns(x*1.15, y*1.15) + .06*ns(x*2.9, y*2.9))
    d = river_dist(x, y)
    river_mask = 1-smooth(.27, .78, d)
    pool = math.hypot((x+1.7)/2.25, (y+4.45)/1.5)
    cut = max(river_mask, 1-smooth(.76, 1.12, pool))
    return h*(1-cut) - .24*cut


def city_height(x, y):
    h = .45 + .045*ns(x*.7, y*.7)
    if y < 3.7:
        d = min(abs(x-c) for c in (-3, 0, 3))
        mask = (1-smooth(.27, .62, d)) * (1-smooth(3.1, 3.7, y))
        h = h*(1-mask)-.20*mask
    return h


def terrain(height, colors, stone_layers):
    n, half = 161, 7
    vs, fs, cs = [], [], []
    for j in range(n):
        y = -half + 2*half*j/(n-1)
        for i in range(n):
            x = -half + 2*half*i/(n-1)
            h = height(x, y)
            dx = (height(x+.06, y)-height(x-.06, y))/.12
            dy = (height(x, y+.06)-height(x, y-.06))/.12
            vs.append((x, y, h))
            cs.append(colors(x, y, h, math.hypot(dx, dy)))
    for j in range(n-1):
        for i in range(n-1):
            a = j*n+i
            fs.append((a, a+1, a+n+1, a+n))
    m = mat("Sol naturel", "FFFFFF", bump=.16)
    bs = next(t for t in m.node_tree.nodes if t.type == "BSDF_PRINCIPLED")
    vc = m.node_tree.nodes.new("ShaderNodeVertexColor")
    vc.layer_name = "Couleur"
    m.node_tree.links.new(vc.outputs["Color"], bs.inputs["Base Color"])
    mesh = bpy.data.meshes.new("Terrain")
    mesh.from_pydata(vs, [], fs)
    mesh.update()
    att = mesh.color_attributes.new(name="Couleur", type="FLOAT_COLOR", domain="POINT")
    att.data.foreach_set("color", [v for c in cs for v in c])
    for p in mesh.polygons:
        p.use_smooth = True
    obj = bpy.data.objects.new("Terrain", mesh)
    bpy.context.collection.objects.link(obj)
    mesh.materials.append(m)
    edge = list(range(n)) + [j*n+n-1 for j in range(1, n)]
    edge += [(n-1)*n+i for i in range(n-2, -1, -1)] + [j*n for j in range(n-2, 0, -1)]
    batch = Batch()
    for k, material in enumerate(stone_layers):
        verts = []
        for level in (k, k+1):
            t = level / len(stone_layers)
            for index in edge:
                x, y, z = vs[index]
                shrink = 1 - .10*t + .014*math.sin(x*2+y*1.4+level)
                zz = z*(1-t) + (-2.0)*t + .10*math.sin(x*.9+y*.8+level)*math.sin(PI*t)
                verts.append((x*shrink, y*shrink, zz))
        count = len(edge)
        batch.mesh(verts, [(i, (i+1) % count, (i+1) % count+count, i+count) for i in range(count)], material)
    batch.emit("Strate")


def water_strip(batch, points, width, z, material):
    vs = []
    for i, (x, y) in enumerate(points):
        a, b = points[max(0, i-1)], points[min(len(points)-1, i+1)]
        d = V((b[0]-a[0], b[1]-a[1])).normalized()
        vs += [(x-d.y*width, y+d.x*width, z), (x+d.y*width, y-d.x*width, z)]
    batch.mesh(vs, [(i*2, i*2+1, i*2+3, i*2+2) for i in range(len(points)-1)], material)


def pine(batch, x, y, z, h, bark, needles, snow, rng):
    batch.cone((x, y, z-.04), (x, y, z+h*.68), h*.043, h*.022, bark, 7)
    for j in range(4):
        bottom = z + h*(.18+j*.15)
        radius = h*(.28-j*.044)*rng.uniform(.9, 1.08)
        top = bottom+h*(.39-j*.025)
        n = 14
        phase = rng.uniform(0, 2*PI)
        rim, shoulder = [], []
        for k in range(n):
            a = phase+2*PI*k/n
            q = rng.uniform(.90, 1.10) * (1 if k % 2 == 0 else .79)
            rim.append((x+radius*q*math.cos(a), y+radius*q*math.sin(a),
                        bottom + h*(.015 if k % 2 else -.035)))
            shoulder.append((x+radius*.50*math.cos(a), y+radius*.50*math.sin(a),
                             bottom+(top-bottom)*.58))
        faces = [(k, (k+1) % n, (k+1) % n+n, k+n) for k in range(n)]
        faces += [(n+k, n+(k+1) % n, 2*n) for k in range(n)]
        batch.mesh(rim+shoulder+[(x,y,top)], faces, needles)
        if j > 1 or rng.random() < .4:
            batch.mesh([(x+(p[0]-x)*.92, y+(p[1]-y)*.92, p[2]+.025*h) for p in shoulder]
                       + [(x,y,top+.025*h)], [(k,(k+1) % n,n) for k in range(n)], snow)


def frozen():
    reset()
    rng = random.Random(452)
    rock = mat("Schiste", "596D81", bump=.25)
    strata = [mat("Tourbe", "64735E"), rock, mat("Roche profonde", "394D62")]
    snow = mat("Neige", "D9E9F1", .83, bump=.10)
    needles = mat("Aiguilles", "245B59", .79)
    bark = mat("Écorce", "694B3C")
    water = mat("Eau glacée", "40AFC3", .19, .20, .15)
    lightwater = mat("Reflets", "A8E3E5", .3, .08)
    grass, moss, stone, ice = map(col, ("779584", "487665", "687C91", "D5E6EF"))

    def colors(x, y, h, slope):
        a = mix(moss, grass, max(0, min(1, .55+ns(x*.8, y*.8)*.7)))
        a = mix(a, stone, max(smooth(.32, .95, slope), smooth(1.6, 2.8, h)))
        snow_cover = smooth(2.1, 3.4, h+ns(x*1.2, y*1.2)*.7) * (1-.72*smooth(1.1, 2.5, slope))
        return mix(a, ice, snow_cover)
    terrain(frozen_height, colors, strata)
    b = Batch()
    # Le terrain masque ce plan hors de la rivière et du bassin. Les rives
    # suivent ainsi leur intersection réelle avec le relief.
    b.mesh([(-4.5,-6.4,.18),(1.2,-6.4,.18),(1.2,3.6,.18),(-4.5,3.6,.18)], [(0,1,2,3)], water)
    for i in range(28):
        x, y = rng.uniform(-3.4, .2), rng.uniform(-5.5, -3.4)
        if ((x+1.7)/1.9)**2+((y+4.45)/1.2)**2 < 1:
            b.oval((x, y, .195), (rng.uniform(.09, .23), .018, .009), lightwater, 8, 3)
    for _ in range(115):
        x, y = rng.uniform(-6.6, 6.6), rng.uniform(-5.8, 3.0)
        z = frozen_height(x, y)
        if .23 < z < 1.75 and river_dist(x, y) > .95 and ((x+1.7)/2.6)**2+((y+4.45)/1.8)**2 > 1:
            if rng.random() < .70:
                pine(b, x, y, z, rng.uniform(.65, 1.55), bark, needles, snow, rng)
            else:
                b.oval((x, y, z), (.35, .31, .27), rock, 8, 4, .20)
    # Dalles de rive, chacune posée sur la hauteur locale.
    for i in range(22):
        x, y = -4.9+i*.22, -2.5+.22*math.sin(i*.43)
        b.oval((x, y, frozen_height(x, y)+.035), (.19, .14, .07), rock, 8, 3, .12)
    # Éboulis au pied des parois, au-delà de la zone de rive.
    for _ in range(85):
        x, y = rng.uniform(-6.5, 6.5), rng.uniform(.4, 5.8)
        z = frozen_height(x, y)
        if .75 < z < 3.5 and river_dist(x,y) > .85:
            r = rng.uniform(.06, .25)
            b.oval((x,y,z+.02), (r*1.3,r,r*.65), rock, 8, 4, .3)
    b.emit("Haute terre")


def arch(batch, x, y, z, width, height, trim, dark, glass):
    r = width/2
    spring = z+height-r
    pts = [(x-r, y, z), (x+r, y, z), (x+r, y, spring)]
    pts += [(x+r*math.cos(PI*i/12), y, spring+r*math.sin(PI*i/12)) for i in range(1, 13)]
    batch.mesh(pts, [tuple(range(len(pts)))], dark)
    for s in (-1, 1):
        batch.box((x+s*(r+.055), y-.025, (z+spring)/2), (.11, .12, spring-z+.05), trim)
    for i in range(9):
        a, c = PI*i/9, PI*(i+1)/9
        batch.cone((x+(r+.055)*math.cos(a), y-.035, spring+(r+.055)*math.sin(a)),
                   (x+(r+.055)*math.cos(c), y-.035, spring+(r+.055)*math.sin(c)), .085, .085, trim, 7)
    if glass:
        batch.box((x, y-.035, z+(spring-z)*.50), (.035, .04, spring-z), trim)
        batch.box((x, y-.038, z+(spring-z)*.57), (width, .04, .035), trim)


def city():
    reset()
    rng = random.Random(729)
    masonry = mat("Pierre calcaire", "B99F7B", bump=.2)
    trim = mat("Pierre taillée", "DDC99D", bump=.12)
    dark = mat("Ouvertures", "284A4B", .68)
    copper = mat("Bronze", "A87943", .35, .62)
    roof = mat("Cuivre patiné", "397D74", .47, .42, .12)
    roof2 = mat("Ardoise verte", "35605C", .62, .2, .1)
    wood = mat("Bois ancien", "78533B", .77, bump=.16)
    moss = mat("Mousse", "5E824B", .84)
    glass = mat("Vitre ambrée", "EBC47B", .38, .1, glow=.25)
    water = mat("Canaux", "238E91", .2, .25, .13)
    ripple = mat("Eau claire", "86C9BF", .25, .15)
    ground, lichen, bank = map(col, ("A89572", "687849", "83765F"))
    terrain(city_height, lambda x,y,h,s: mix(mix(ground, bank, .25+.18*ns(x*2,y*2)), lichen,
                                               .5*smooth(.0, .6, ns(x*.6,y*.6))),
            [moss, masonry, mat("Socle", "5F6352")])
    b = Batch()
    for x in (-3, 0, 3):
        water_strip(b, [(x, 3.4), (x, -7)], .42, .18, water)
        for y in [i*.55-6.5 for i in range(18)]:
            for s in (-1, 1):
                b.box((x+s*.58, y, .49), (.22, .52, .20), trim if int(y*10) % 3 else masonry)
            if rng.random() < .55:
                b.oval((x+rng.uniform(-.18,.18), y, .195), (.15,.025,.008), ripple, 8, 3)
    # Dalles des rues et deux ponts en pierre.
    for x in [i*.43-6.4 for i in range(31)]:
        if min(abs(x-c) for c in (-3,0,3)) < .85:
            continue
        for y in [i*.47-6.3 for i in range(15)]:
            if rng.random() > .10:
                b.box((x, y, city_height(x,y)+.018), (.39,.42,.055), masonry if rng.random()<.7 else trim)
    for y in (-4.7, .85):
        b.box((0, y, .65), (10.3, .75, .20), trim)
        for x in [i*.6-5.0 for i in range(18)]:
            for s in (-1, 1):
                b.box((x, y+s*.34, .88), (.10,.10,.42), masonry)
        for s in (-1, 1):
            b.box((0, y+s*.34, 1.07), (10.2,.12,.12), trim)
    # Trois roues, chacune reliée à un canal.
    for x in (-3, 0, 3):
        y, z, r = -1.55, 1.32, 1.08
        for dy in (-.20, .20):
            b.ring((x,y+dy,z), r, .065, copper)
            b.ring((x,y+dy,z), .20, .07, copper, 16)
            for j in range(12):
                a = 2*PI*j/12
                b.cone((x+.18*math.cos(a), y+dy, z+.18*math.sin(a)),
                       (x+r*math.cos(a), y+dy, z+r*math.sin(a)), .048, .048, wood, 7)
        for j in range(12):
            a = 2*PI*j/12
            xx, zz = x+r*math.cos(a), z+r*math.sin(a)
            b.cone((xx,y-.26,zz), (xx,y+.26,zz), .095, .095, wood, 8)
        b.cone((x,y-.39,z), (x,y+.39,z), .12,.12,copper, 12)
        for s in (-1, 1):
            b.box((x+s*1.24,y,.73), (.35,.8,.55), masonry)
    # Terrasses et maisons à arcades derrière les roues.
    b.box((0,4.7,.65), (12.3,4.0,.42), masonry)
    b.box((0,4.7,.89), (12.5,4.1,.12), trim)

    def house(x, y, base, w, d, h, roofmat, tower=False):
        b.box((x,y,base+h*.5), (w,d,h), masonry)
        b.box((x,y,base+.08), (w+.16,d+.16,.16), trim)
        b.box((x,y,base+h-.07), (w+.18,d+.18,.14), trim)
        front = y-d/2-.025
        arch(b,x,front,base+.10,min(w*.40,.72),min(h*.66,1.25),trim,dark,False)
        if h > 2.0:
            for dx in (-w*.25,w*.25):
                arch(b,x+dx,front,base+h*.67,.27,.42,trim,glass,True)
        # Fenêtres du pignon est, visibles depuis la caméra.
        for yy in (y-d*.23, y+d*.23):
            side = Batch()
            arch(side,0,0,base+h*.40,.29,.54,trim,glass,True)
            for material, (vertices, faces) in side.parts.items():
                b.mesh([(x+w/2-.01-p[1], yy+p[0], p[2]) for p in vertices], faces, material)
        b.box((x,front-.12,base+.07), (w*.65,.32,.13), trim)
        if h > 2:
            b.box((x,front-.14,base+h*.64), (w+.08,.30,.09), trim)
            for dx in (-w*.34,w*.34):
                b.cone((x+dx,front-.12,base+h*.53), (x+dx,front-.27,base+h*.62), .045,.045,copper,7)
        # Toit à deux versants, faîtage et nervures de cuivre.
        z = base+h+.03
        rise = w*.34
        vs=[(x-w*.57,y-d*.57,z),(x+w*.57,y-d*.57,z),(x,y-d*.57,z+rise),
            (x-w*.57,y+d*.57,z),(x+w*.57,y+d*.57,z),(x,y+d*.57,z+rise)]
        b.mesh(vs,[(0,3,5,2),(2,5,4,1),(0,2,1),(3,4,5)],roofmat)
        b.cone((x,y-d*.59,z+rise), (x,y+d*.59,z+rise), .055,.055,copper,8)
        for j in range(1, 5):
            yy=y-d*.55+d*1.1*j/5
            for s in (-1,1):
                b.cone((x,yy,z+rise+.012),(x+s*w*.55,yy,z+.018),.018,.018,copper,6)
        if tower:
            # Lanternon à coupole, au-dessus du pavillon central.
            top = z+rise
            b.cone((x,y,top-.05),(x,y,top+.13),.42,.42,trim,12)
            b.cone((x,y,top+.13),(x,y,top+.65),.30,.30,glass,12)
            for j in range(8):
                a = 2*PI*j/8
                xx, yy = x+.31*math.cos(a), y+.31*math.sin(a)
                b.cone((xx,yy,top+.13),(xx,yy,top+.68),.035,.035,copper,6)
            b.oval((x,y,top+.68),(.40,.40,.30),roof,14,7)
            b.cone((x,y,top+.87),(x,y,top+1.18),.055,.012,copper,8)

    for x, y, w, d, h in [(-4.8,3.9,1.6,1.6,1.7),(-2.8,4.5,1.7,1.8,2.25),
                            (0,4.7,2.4,2.2,3.3),(2.65,4.4,1.7,1.8,2.25),(4.8,3.9,1.7,1.6,1.8)]:
        house(x,y,.95,w,d,h,roof if x == 0 else roof2,tower=(x == 0))
    # Galerie de pierre ouverte devant le quartier des ateliers.
    for x in [i*1.12-5.6 for i in range(11)]:
        b.box((x,2.42,1.08),(.32,.34,.20),trim)
        b.cone((x,2.42,1.16),(x,2.42,2.12),.115,.095,trim,10)
        b.box((x,2.42,2.11),(.30,.31,.15),trim)
    for x in [i*1.12-5.04 for i in range(10)]:
        for j in range(10):
            a, c = PI*j/10, PI*(j+1)/10
            b.cone((x+.51*math.cos(a),2.42,2.10+.45*math.sin(a)),
                   (x+.51*math.cos(c),2.42,2.10+.45*math.sin(c)), .085,.085,trim,7)
    b.box((0,2.42,2.62),(11.7,.39,.15),trim)
    b.box((0,2.42,2.72),(11.9,.44,.09),copper)
    # Murets, végétation et piliers des quais.
    for x in (-6.1, 6.1):
        for y in [i*.6-5.8 for i in range(20)]:
            b.box((x,y,.69),(.33,.55,.50),masonry)
            b.box((x,y,.97),(.40,.57,.10),trim)
    for _ in range(65):
        x, y = rng.uniform(-6.7,6.7), rng.uniform(-6.6,6.5)
        if abs(x)>5.5 or y>5.9:
            b.oval((x,y,city_height(x,y)+.08),(.23,.19,.15),moss,8,4,.22)
    b.emit("Ville des canaux")


def setup(background, name):
    scene = bpy.context.scene
    scene.render.engine = "CYCLES"
    scene.cycles.samples = args.samples
    scene.cycles.use_denoising = True
    scene.view_settings.view_transform = "AgX"
    scene.world.color = (.18,.18,.18)
    scene.render.resolution_x, scene.render.resolution_y = 900, 1050
    scene.render.resolution_percentage = 100
    scene.render.image_settings.file_format = "PNG"
    floor = mat("Fond studio", background, .95)
    bpy.ops.mesh.primitive_plane_add(size=200, location=(0,0,-2.2))
    bpy.context.object.data.materials.append(floor)

    def area(label, pos, color, power, size):
        light = bpy.data.lights.new(label, "AREA")
        light.energy, light.color, light.shape, light.size = power, color, "DISK", size
        ob = bpy.data.objects.new(label, light)
        bpy.context.collection.objects.link(ob)
        ob.location = pos
        ob.rotation_euler = (V((0,0,0))-ob.location).to_track_quat("-Z","Y").to_euler()
    area("Soleil", (-7,-10,16), (1,.84,.65), 3600, 8)
    area("Ciel", (8,4,11), (.56,.79,1), 2600, 9)
    cam = bpy.data.objects.new("Caméra", bpy.data.cameras.new("Caméra"))
    bpy.context.collection.objects.link(cam)
    target = V((0,0,.85))
    cam.location = target + V((12,-19,16))
    cam.rotation_euler = (target-cam.location).to_track_quat("-Z","Y").to_euler()
    cam.data.type, cam.data.ortho_scale = "ORTHO", 24.5
    scene.camera = cam
    scene.render.filepath = os.path.join(out, name + ".png")
    bpy.ops.render.render(write_still=True)


if args.study in ("both", "frozen"):
    frozen()
    setup("A6C4C5", "frozen_highlands_01_etude_v1")
if args.study in ("both", "city"):
    city()
    setup("C5BB9E", "forgotten_waters_02_etude_v1")
print("LOOMA_STUDIES", out)
