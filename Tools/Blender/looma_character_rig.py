"""LOOMA · Squelette automatique + animations Idle / Wave / Cheer (sans Mixamo).

Utilisation : blender -b --python looma_character_rig.py -- CHR_xx.fbx (sortie du nettoyage) CHR_xx_rigge.fbx
Pour un personnage debout bras le long du corps, 1,75 m, regard -Y (ce que produit looma_character_cleanup.py).
Les os portent les noms Unity (Hips, Spine, Chest, LeftUpperArm...), poids automatiques Blender.
Les trois animations sont dans le FBX ; le jeu les joue seul (LoomaCharacterView) : Idle en boucle, Wave / Cheer au toucher.
"""

import bpy, sys, math
from mathutils import Vector
argv=sys.argv[sys.argv.index("--")+1:]
src,dst=argv[0],argv[1]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
mesh=[o for o in bpy.context.scene.objects if o.type=='MESH'][0]
vs=[mesh.matrix_world@v.co for v in mesh.data.vertices]
H=max(v.z for v in vs); W=max(v.x for v in vs)-min(v.x for v in vs)
def at(z,band=0.02):
    sl=[v for v in vs if abs(v.z-z)<band*H]; return sl
# largeur des épaules : points les plus à l'extérieur vers 0.80H
sh=[v for v in vs if 0.74*H<v.z<0.82*H]
xs=sorted(v.x for v in sh); shx=min(abs(xs[0]),abs(xs[-1]))*0.62
# bras pendants : main la plus basse côté gauche/droit
handz=min(v.z for v in vs if abs(v.x)>shx*0.9 and v.z>0.3*H) if any(abs(v.x)>shx*0.9 and v.z>0.3*H for v in vs) else 0.45*H
armx_out=max(abs(x) for x in xs)
P=lambda x,z,y=0.0: Vector((x,y,z))
J={
 'Hips':(P(0,0.53*H),P(0,0.60*H)),
 'Spine':(P(0,0.60*H),P(0,0.68*H)),
 'Chest':(P(0,0.68*H),P(0,0.79*H)),
 'Neck':(P(0,0.82*H),P(0,0.87*H)),
 'Head':(P(0,0.87*H),P(0,1.0*H)),
}
for s,sg in (('Left',1),('Right',-1)):
    # Unity : « Left » = gauche du personnage. Le personnage regarde -Y, sa gauche est +X.
    ex=sg*armx_out*0.92
    J[s+'Shoulder']=(P(sg*0.03*H,0.80*H),P(sg*shx,0.80*H))
    J[s+'UpperArm']=(P(sg*shx,0.80*H),P(ex,0.63*H))
    J[s+'LowerArm']=(P(ex,0.63*H),P(ex,max(handz+0.07*H,0.48*H)))
    J[s+'Hand']=(P(ex,max(handz+0.07*H,0.48*H)),P(ex,max(handz,0.40*H)))
    lx=sg*0.055*H
    J[s+'UpperLeg']=(P(lx,0.52*H),P(lx,0.28*H))
    J[s+'LowerLeg']=(P(lx,0.28*H),P(lx,0.05*H))
    J[s+'Foot']=(P(lx,0.05*H),P(lx,0.01*H,-0.07*H))
parent={'Spine':'Hips','Chest':'Spine','Neck':'Chest','Head':'Neck'}
for s in ('Left','Right'):
    parent.update({s+'Shoulder':'Chest',s+'UpperArm':s+'Shoulder',s+'LowerArm':s+'UpperArm',s+'Hand':s+'LowerArm',s+'UpperLeg':'Hips',s+'LowerLeg':s+'UpperLeg',s+'Foot':s+'LowerLeg'})
arm=bpy.data.armatures.new('Armature'); rig=bpy.data.objects.new('Armature',arm); bpy.context.scene.collection.objects.link(rig)
bpy.context.view_layer.objects.active=rig; bpy.ops.object.mode_set(mode='EDIT')
for n,(h,t) in J.items():
    b=arm.edit_bones.new(n); b.head=h; b.tail=t
for n,p in parent.items():
    arm.edit_bones[n].parent=arm.edit_bones[p]
    arm.edit_bones[n].use_connect=False
bpy.ops.object.mode_set(mode='OBJECT')
bpy.ops.object.select_all(action='DESELECT'); mesh.select_set(True); rig.select_set(True); bpy.context.view_layer.objects.active=rig
bpy.ops.object.parent_set(type='ARMATURE_AUTO')
# ---- séparation bras / corps. Les modèles IA sont d'un seul tenant : bras collés aux flancs,
# mains collées aux cuisses. On cherche, tranche par tranche, l'écart entre le corps et le bras
# (le plus grand vide en X), puis : les sommets côté corps perdent l'influence des bras, ceux côté
# bras ne suivent que le bras, et les faces qui enjambent la frontière sont coupées (invisible au repos).
import bmesh
armset=[s_+n for s_ in ('Left','Right') for n in ('UpperArm','LowerArm','Hand')]
ztop=0.74*H; step=0.03*H
bands={}
z=0.30*H
while z<ztop:
    for sg in (1,-1):
        xs=sorted(sg*v.x for v in vs if abs(v.z-z)<0.012*H and sg*v.x>0)
        best=None
        if not xs or xs[-1]<shx*1.55: bands[(round(z,4),sg)]=None; continue
        for i in range(len(xs)-1):
            g=xs[i+1]-xs[i]
            if xs and xs[i]>max(0.45*xs[-1],shx*1.12) and g>=0.006*H and (best is None or g>best[0]): best=(g,(xs[i]+xs[i+1])/2)
        bands[(round(z,4),sg)]=best[1] if best else None
    z+=step
# lissage : médiane sur 3 tranches voisines (les tranches fines d'un maillage réduit sont bruitées)
for sg_ in (1,-1):
    ks=sorted(k for k in bands if k[1]==sg_)
    vals={k:bands[k] for k in ks}
    for i,k in enumerate(ks):
        win=[vals[ks[j]] for j in range(max(0,i-1),min(len(ks),i+2)) if vals[ks[j]] is not None]
        if vals[k] is not None and len(win)>=2: bands[k]=sorted(win)[len(win)//2]
zlow={sg:min([k[0] for k in bands if k[1]==sg and bands[k] is not None],default=ztop) for sg in (1,-1)}
def bound(zv,sg):
    ks=sorted(k for k in bands if k[1]==sg and bands[k] is not None)
    if not ks: return 10.0
    near=min(ks,key=lambda k:abs(k[0]-zv)); return bands[near]
gidx={g.name:g.index for g in mesh.vertex_groups}
armidx={gidx[n] for n in armset if n in gidx}
bm=bmesh.new(); bm.from_mesh(mesh.data); dl=bm.verts.layers.deform.verify()
mw=mesh.matrix_world
def is_arm_pt(co):
    sg=1 if co.x>0 else -1
    if co.z>=ztop or co.z<zlow.get(sg,ztop)-0.015*H: return False
    return abs(co.x)>bound(co.z,sg)
fcls={f.index:is_arm_pt(mw@f.calc_center_median()) for f in bm.faces}
def neighbours(f): return {g for e in f.edges for g in e.link_faces if g is not f}
for _ in range(3):  # vote à la majorité des faces voisines : bord plus net, moins d'éclats
    new_={}
    for f in bm.faces:
        nb=neighbours(f)
        if not nb: new_[f.index]=fcls[f.index]; continue
        votes=sum(fcls[g.index] for g in nb)+fcls[f.index]
        new_[f.index]=votes*2>len(nb)+1
    fcls=new_
# îlots : on ne garde que les gros morceaux de bras (un bras par côté), le reste retourne au corps
seen=set()
for f in bm.faces:
    if not fcls[f.index] or f.index in seen: continue
    comp=[]; stack=[f]; seen.add(f.index)
    while stack:
        h=stack.pop(); comp.append(h)
        for g in neighbours(h):
            if fcls[g.index] and g.index not in seen: seen.add(g.index); stack.append(g)
    if len(comp)<60:
        for h in comp: fcls[h.index]=False
seams=[e for e in bm.edges if len(e.link_faces)==2 and fcls[e.link_faces[0].index]!=fcls[e.link_faces[1].index]]
# on décolle le bras du corps le long de la frontière : rien ne manque au repos, rien ne s'étire en mouvement
bmesh.ops.split_edges(bm,edges=seams)
bm.faces.ensure_lookup_table()
# split_edges garde les faces (mêmes index) : le classement lissé reste valable
for v in bm.verts:
    if not v.link_faces: continue
    arm_v=sum(fcls[f.index] for f in v.link_faces)*2>len(v.link_faces)
    co=mw@v.co; sg=1 if co.x>0 else -1; sd='Left' if sg>0 else 'Right'
    dv=v[dl]
    if arm_v:
        for k in [k for k in dv.keys() if k not in armidx]: del dv[k]
        if not dv: dv[gidx[sd+('LowerArm' if co.z<0.62*H else 'UpperArm')]]=1.0
    elif co.z<ztop:
        for k in [k for k in dv.keys() if k in armidx]: del dv[k]
        if sum(dv.values())<0.05:
            dv[gidx['Chest' if co.z>0.68*H else ('Spine' if co.z>0.60*H else ('Hips' if co.z>0.50*H else sd+'UpperLeg'))]]=1.0
cut=seams
bm.to_mesh(mesh.data); bm.free()
print("RIG frontière bras/corps :",{k:(round(v,3) if v else None) for k,v in bands.items() if k[1]==1},"arêtes décollées",len(cut))
ok=len(mesh.vertex_groups)
# ---- animations (rotations locales des os, en degrés)
bpy.context.view_layer.objects.active=rig; bpy.ops.object.mode_set(mode='POSE')
pb=rig.pose.bones
for b in pb: b.rotation_mode='XYZ'
def key(action,frames):
    rig.animation_data_create(); act=bpy.data.actions.new(action); rig.animation_data.action=act
    for f,pose in frames:
        for b in pb: b.rotation_euler=(0,0,0); b.location=(0,0,0)
        for n,rot in pose.items():
            if n=='_hipsz': pb['Hips'].location=(0,rot,0); continue
            pb[n].rotation_euler=[math.radians(a) for a in rot]
        for b in pb:
            b.keyframe_insert('rotation_euler',frame=f); 
        pb['Hips'].keyframe_insert('location',frame=f)
    act.use_fake_user=True
    t=bpy.data.objects['Armature'].animation_data.action
    track=rig.animation_data.nla_tracks.new(); track.name=action; track.strips.new(action,1,act)
    rig.animation_data.action=None
# axes : bras « UpperArm » orienté vers le bas-extérieur ; rotation Y locale = torsion, X/Z = levée.
# Les bras des modèles IA sont collés au corps et décollés le long d'une couture : toute rotation du buste ou des bras
# ouvre la couture. On anime donc seulement la tête et le bassin (Hips, racine : tout le corps suit d'un bloc),
# plus de petits sauts. Résultat : aucune déchirure, et un personnage qui reste vivant.
idle=[(1,{'Head':(1.5,0,0)}),(31,{'Head':(-1,0,2),'_hipsz':0.006}),(61,{'Head':(1.5,0,0)})]
wave=[(1,{}),(8,{'Hips':(0,0,-3),'Head':(0,0,-10)}),
      (16,{'Hips':(0,0,3),'Head':(0,0,8)}),
      (24,{'Hips':(0,0,-3),'Head':(0,0,-10)}),
      (32,{'Hips':(0,0,3),'Head':(0,0,8)}),
      (40,{'Hips':(0,0,-1),'Head':(0,0,-4)}),(52,{})]
cheer=[(1,{}),(6,{'Head':(-6,0,0),'_hipsz':0.12}),
       (12,{'Head':(3,0,0),'_hipsz':0.0}),
       (18,{'Head':(-6,0,0),'_hipsz':0.12}),
       (24,{'Head':(3,0,0),'_hipsz':0.0}),(34,{})]
key('Idle',idle); key('Wave',wave); key('Cheer',cheer)
bpy.ops.object.mode_set(mode='OBJECT')
print("RIG vgroups",ok,"H",round(H,2),"shx",round(shx,3),"handz",round(handz,3))
bpy.ops.export_scene.fbx(filepath=dst, use_selection=False, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
    path_mode='COPY', embed_textures=True, add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True)
