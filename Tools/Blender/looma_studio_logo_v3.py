"""Build a bevelled 3D version of the original Stony AI logo from Logo_v3.png.

Run in Blender with --python-exit-code 1 --python this_file -- --root PROJECT.
The original texture supplies the outline and the front-face colour.
"""
import argparse
import os
import sys
from array import array

import bpy

parser=argparse.ArgumentParser()
parser.add_argument("--root",required=True)
args=parser.parse_args(sys.argv[sys.argv.index("--")+1:])
root=os.path.abspath(args.root)
resource=os.path.join(root,"Assets","LOOMA","Resources","StudioStonyV3")
source=os.path.join(root,"Tools","Blender","Source")
os.makedirs(source,exist_ok=True)
bpy.ops.object.select_all(action="SELECT")
bpy.ops.object.delete(use_global=False)
bpy.context.preferences.filepaths.save_version=0

image=bpy.data.images.load(os.path.join(resource,"Logo_v3.png"),check_existing=False)
width,height=image.size
pixels=array("f",[0.0])*(width*height*4)
image.pixels.foreach_get(pixels)
image.pack()
resolution=256
def alpha(x,y):
    ix=max(0,min(width-1,round(x*(width-1))))
    iy=max(0,min(height-1,round(y*(height-1))))
    return pixels[4*(iy*width+ix)+3]

field=[[alpha(x/resolution,y/resolution) for x in range(resolution+1)]
       for y in range(resolution+1)]
verts=[];faces=[];uvs=[];materials=[];indices={};boundary={}
depth=.045
threshold=.5

def vertex(point,front):
    u,v,_=point
    key=(round(u,7),round(v,7),front)
    if key not in indices:
        indices[key]=len(verts)
        verts.append((u-.5,-depth if front else depth,v-.5))
        uvs.append((u,v))
    return indices[key]

def face(ids,material):
    if len(set(ids))>=3:
        faces.append(ids);materials.append(material)

def clip(triangle):
    result=[]
    previous=triangle[-1]
    for current in triangle:
        a,b=previous[2]>=threshold,current[2]>=threshold
        if a!=b:
            t=(threshold-previous[2])/(current[2]-previous[2])
            result.append((previous[0]+t*(current[0]-previous[0]),
                           previous[1]+t*(current[1]-previous[1]),threshold))
        if b: result.append(current)
        previous=current
    if len(result)<3: return
    front=[vertex(p,True) for p in result]
    back=[vertex(p,False) for p in result]
    for i in range(1,len(result)-1):
        face((front[0],front[i],front[i+1]),0)
        face((back[0],back[i+1],back[i]),1)
    for i,p in enumerate(result):
        j=(i+1)%len(result)
        if abs(p[2]-threshold)<1e-5 and abs(result[j][2]-threshold)<1e-5:
            face((front[j],front[i],back[i],back[j]),1)
            for side in (front,back):
                a,b=side[i],side[j]
                boundary.setdefault(a,set()).add(b)
                boundary.setdefault(b,set()).add(a)

for y in range(resolution):
    for x in range(resolution):
        points=[(xx/resolution,yy/resolution,field[yy][xx])
                for xx,yy in ((x,y),(x+1,y),(x+1,y+1),(x,y+1))]
        clip((points[0],points[1],points[2]))
        clip((points[0],points[2],points[3]))

# Adoucir légèrement les contours échantillonnés sans arrondir les angles du logo.
for _ in range(2):
    updated={}
    for i,neighbors in boundary.items():
        if len(neighbors)!=2: continue
        a,b=neighbors
        updated[i]=tuple(.70*verts[i][k]+.15*(verts[a][k]+verts[b][k]) for k in range(3))
    for i,co in updated.items(): verts[i]=co

mesh=bpy.data.meshes.new("Stony_AI_logo_v3")
mesh.from_pydata(verts,[],faces);mesh.update()
obj=bpy.data.objects.new("Logo Stony AI v3",mesh)
bpy.context.collection.objects.link(obj)
def material(name,color,metal):
    m=bpy.data.materials.new(name);m.use_nodes=True
    nodes=m.node_tree.nodes;nodes.clear()
    bs=nodes.new("ShaderNodeBsdfPrincipled");out=nodes.new("ShaderNodeOutputMaterial")
    m.node_tree.links.new(bs.outputs["BSDF"],out.inputs["Surface"])
    bs.inputs["Base Color"].default_value=color
    bs.inputs["Metallic"].default_value=metal
    bs.inputs["Roughness"].default_value=.28
    return m,bs
front,bs=material("LS3_LogoFace",(.02,.30,.85,1),.25)
tex=front.node_tree.nodes.new("ShaderNodeTexImage");tex.image=image
front.node_tree.links.new(tex.outputs["Color"],bs.inputs["Base Color"])
edge,_=material("LS3_LogoEdge",(.015,.11,.30,1),.65)
mesh.materials.append(front);mesh.materials.append(edge)
uv=mesh.uv_layers.new(name="UVMap")
for poly,mat in zip(mesh.polygons,materials):
    poly.material_index=mat
    for li in poly.loop_indices:
        uv.data[li].uv=uvs[mesh.loops[li].vertex_index]
bevel=obj.modifiers.new("Biseau","BEVEL");bevel.width=.004;bevel.segments=3
bevel.limit_method="ANGLE";bevel.angle_limit=.4
bpy.ops.object.select_all(action="DESELECT");obj.select_set(True)
bpy.context.view_layer.objects.active=obj
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(source,"Stony_Logo_v3.blend"),compress=True)
bpy.ops.export_scene.fbx(filepath=os.path.join(resource,"LogoMesh_v3.fbx"),use_selection=True,
                         axis_forward="-Z",axis_up="Y",add_leaf_bones=False,
                         bake_anim=False,mesh_smooth_type="FACE")
print("LOOMA_LOGO",len(verts),"vertices",len(faces),"faces")
