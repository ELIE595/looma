"""LOOMA · Texture d'un personnage 3D à partir de sa planche (face + dos), pour les modèles IA livrés sans couleur.

Utilisation : python3 looma_texture_from_planche.py CHR_xx.png tex.png [part_cheveux=0.165] [érosion_px=8]
  - gauche de la texture : la planche (contour noir retiré, couleurs étendues vers l'extérieur) ;
  - droite : la même en miroir pour le dos, tête remplie de la couleur des cheveux ;
  - sortie 1024 x 1024 (mobile). Puis : blender -b --python looma_project_texture.py -- modele.fbx tex.png sortie.fbx
"""
import sys, numpy as np
from PIL import Image
src, out, hairfrac = sys.argv[1], sys.argv[2], float(sys.argv[3]) if len(sys.argv)>3 else 0.13
im = Image.open(src).convert("RGBA")
bb = im.split()[3].getbbox(); im = im.crop(bb)
W, H = 1024, 2048
k = H / im.height
im = im.resize((max(1,int(im.width*k)), H), Image.LANCZOS)
canvas = Image.new("RGBA", (W, H), (0,0,0,0))
canvas.paste(im, ((W-im.width)//2, 0))
a = np.asarray(canvas).astype(np.float32)
rgb, al = a[...,:3], (a[...,3] > 128)
al0 = al.copy()
for _ in range(int(sys.argv[4]) if len(sys.argv)>4 else 8):
    al = al & np.roll(al,1,0) & np.roll(al,-1,0) & np.roll(al,1,1) & np.roll(al,-1,1)
# dilatation des couleurs vers l'extérieur (évite les bords blancs)
filled = al.copy(); col = rgb * al[...,None]
for _ in range(60):
    acc = np.zeros_like(col); cnt = np.zeros(al.shape, np.float32)
    for dy,dx in ((1,0),(-1,0),(0,1),(0,-1)):
        acc += np.roll(np.roll(col*filled[...,None], dy, 0), dx, 1)
        cnt += np.roll(np.roll(filled, dy, 0), dx, 1)
    new = (~filled) & (cnt > 0)
    col[new] = acc[new] / cnt[new][:,None]; filled |= new
col[~filled] = col[filled].mean(0)
front = col.copy()
# dos : miroir ; tête remplie de la couleur des cheveux (haut du crâne)
back = front[:, ::-1].copy()
top = int(np.argmax(al0.any(1))); hh = int(H*hairfrac)
sample = front[top+5:top+40][al[top+5:top+40]]
hair = np.median(sample, 0) if len(sample) else np.array([30,20,15.])
back[top:top+hh][al0[top:top+hh, ::-1]] = hair
tex = np.concatenate([front, back], 1).clip(0,255).astype(np.uint8)
Image.fromarray(tex).resize((1024,1024), Image.LANCZOS).save(out)
# infos de cadrage : largeur utile en px sur la moitié, pour la projection
print("TEX", out, "silhouette_w_px", im.width, "hair", hair.round())
