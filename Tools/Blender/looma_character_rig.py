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
idle=[(1,{'Chest':(1.5,0,0)}),(31,{'Chest':(-1,0,0),'Head':(0,0,2),'LeftUpperArm':(0,0,-2),'RightUpperArm':(0,0,2)}),(61,{'Chest':(1.5,0,0)})]
wave=[(1,{}),(10,{'RightUpperArm':(0,0,150),'RightLowerArm':(0,0,20),'Head':(0,0,-6)}),
      (18,{'RightUpperArm':(0,0,150),'RightLowerArm':(0,0,45),'Head':(0,0,-6)}),
      (26,{'RightUpperArm':(0,0,150),'RightLowerArm':(0,0,5),'Head':(0,0,-6)}),
      (34,{'RightUpperArm':(0,0,150),'RightLowerArm':(0,0,45),'Head':(0,0,-6)}),
      (42,{'RightUpperArm':(0,0,150),'RightLowerArm':(0,0,10)}),(55,{})]
cheer=[(1,{}),(8,{'LeftUpperArm':(0,0,-155),'RightUpperArm':(0,0,155),'Chest':(-6,0,0),'_hipsz':0.04}),
       (16,{'LeftUpperArm':(0,0,-140),'RightUpperArm':(0,0,140),'_hipsz':0.0}),
       (24,{'LeftUpperArm':(0,0,-155),'RightUpperArm':(0,0,155),'Chest':(-6,0,0),'_hipsz':0.04}),(36,{})]
key('Idle',idle); key('Wave',wave); key('Cheer',cheer)
bpy.ops.object.mode_set(mode='OBJECT')
print("RIG vgroups",ok,"H",round(H,2),"shx",round(shx,3),"handz",round(handz,3))
bpy.ops.export_scene.fbx(filepath=dst, use_selection=False, apply_scale_options='FBX_SCALE_ALL', axis_forward='-Z', axis_up='Y',
    path_mode='COPY', embed_textures=True, add_leaf_bones=False, bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True)
