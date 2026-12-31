# S4 回転ケーキの低ポリゴンモデルと共通テクスチャ(512px)を作る。Blender MCPから実行する。
# 形はUnityの座標（X右、Y上、Z前）で書き、最後にBlenderの座標へ直す。扇形は頂点が原点、中心線が+Z、上面がY=0。
import bpy, math, random, os
import numpy as np
from mathutils import Vector
ROOT = 'C:/Users/9shun/UnityProjects/Only-Up2/'; OUT = ROOT+'Assets/GirlsFall/S4_RotatingCakes/'; HERE = ROOT+'ArtSource/Blender/S4RotatingCakes/'
T = 1.3; tau = 2*math.pi; random.seed(7)
# テクスチャ：横に繰り返せる帯を縦に積む。上10本は生地(32px)、下は表面用(16px)。
SPONGE = dict(yellow=(.93,.72,.33), cocoa=(.27,.13,.07), matcha=(.42,.55,.17), crust=(.66,.40,.18), r1=(.94,.38,.46), r2=(.97,.62,.30), r3=(.98,.85,.38), r4=(.48,.77,.47), r5=(.37,.63,.90), r6=(.62,.47,.86))
SMOOTH = dict(cream=(1,.96,.92), choco=(.22,.10,.055), mtop=(.62,.74,.34), berry=(.50,.26,.74), lemon=(.99,.85,.32), wafer=(.90,.66,.34), pink=(.97,.55,.70), mint=(.55,.88,.76), red=(.90,.12,.17), leaf=(.25,.55,.22), blue=(.20,.24,.55), mocha=(.55,.34,.22))
BAND = {}; y = 0
for n in SPONGE: BAND[n] = (y+3, y+29); y += 32
for n in SMOOTH: BAND[n] = (y+3, y+13); y += 16
def texture():
    rng = np.random.default_rng(3); img = np.ones((512, 512, 4), np.float32); y = 0
    def noise(h, cell, amp):
        g = rng.random((max(2, h//cell+2), 512//cell)); yy = np.arange(h)/cell; xx = np.arange(512)/cell; y0 = yy.astype(int); x0 = xx.astype(int) % g.shape[1]; fy = (yy-y0)[:, None]; fx = (xx-xx.astype(int))[None, :]; x1 = (x0+1) % g.shape[1]
        return ((g[y0][:, x0]*(1-fx)+g[y0][:, x1]*fx)*(1-fy)+(g[y0+1][:, x0]*(1-fx)+g[y0+1][:, x1]*fx)*fy-.5)*amp
    for n, c in SPONGE.items():
        a = 1+noise(32, 2, .22)+noise(32, 4, .20)+noise(32, 16, .12)
        for _ in range(150):                       # 気泡：横方向は端でつながる
            cx, cy, r = rng.integers(512), rng.integers(32), rng.uniform(.8, 2.4)
            for dy in range(-3, 4):
                for dx in range(-4, 5):
                    if 0 <= cy+dy < 32 and (dx/1.5)**2+dy**2 <= r*r: a[cy+dy, (cx+dx) % 512] *= .80
        img[y:y+32, :, :3] = np.clip(np.array(c)[None, None]*a[..., None], 0, 1); y += 32
    for n, c in SMOOTH.items():
        a = 1+noise(16, 8, .05)+(noise(16, 2, .12) if n in ('wafer', 'mtop', 'pink') else 0); img[y:y+16, :, :3] = np.clip(np.array(c)[None, None]*(a[..., None] if np.ndim(a) else 1), 0, 1); y += 16
    im = bpy.data.images.new('S4_CakeAtlas', 512, 512); im.pixels = img.ravel().tolist(); im.filepath_raw = OUT+'Textures/S4_CakeAtlas.png'; im.file_format = 'PNG'; im.save(); return im

class M:
    def __init__(s): s.v, s.f, s.uv = [], [], []
    def face(s, pts, mat, us=None, vs=None):
        b = len(s.v); s.v += [tuple(p) for p in pts]; s.f.append(list(range(b, b+len(pts)))); lo, hi = BAND[mat]
        us = us or [(p[0]+p[2]*.6)/3 for p in pts]; vs = vs or [.5]*len(pts); s.uv.append([(u, (lo+(hi-lo)*q)/512) for u, q in zip(us, vs)])
    def make(s, name, mat, smooth=40):
        me = bpy.data.meshes.new(name); me.from_pydata([(-x, -z, y) for x, y, z in s.v], [], s.f); me.materials.append(mat); lay = me.uv_layers.new(name='UV')
        for p, uv in zip(me.polygons, s.uv):
            p.use_smooth = True
            for li, q in zip(p.loop_indices, uv): lay.data[li].uv = q
        ob = bpy.data.objects.new(name, me); COLL.objects.link(ob)
        import bmesh; bm = bmesh.new(); bm.from_mesh(me); bmesh.ops.remove_doubles(bm, verts=bm.verts, dist=.0004); bmesh.ops.recalc_face_normals(bm, faces=bm.faces); bm.to_mesh(me); bm.free()
        me.use_auto_smooth = True; me.auto_smooth_angle = math.radians(smooth); me.calc_loop_triangles(); print(name, len(me.loop_triangles)); return ob

def outline(R, ang, inset=0):                       # 扇形の輪郭（頂点→左の切り口→円弧→右の切り口）。分割は当たり判定と同じ。
    if ang >= 360: return [((R-inset)*math.sin(tau*i/32), (R-inset)*math.cos(tau*i/32)) for i in range(32)]
    n = math.ceil(ang/9); h = math.radians(ang/2); d = inset/math.sin(h) if inset else 0; r = R-inset; a1 = h-math.asin(inset/r) if inset else h
    return [(0, d)]+[(r*math.sin(-a1+2*a1*i/n), r*math.cos(-a1+2*a1*i/n)) for i in range(n+1)]
def ring(m, lo, hi, mat, v0=0, v1=1):               # 同じ頂点数の輪郭2つの間を張る。(点列, 高さ)
    (p, y0), (q, y1) = lo, hi; k = len(p); u = 0
    for i in range(k):
        j = (i+1) % k; w = math.dist(p[i], p[j])/3; seg = max(1, 1); m.face([(p[i][0], y0, p[i][1]), (p[j][0], y0, p[j][1]), (q[j][0], y1, q[j][1]), (q[i][0], y1, q[i][1])], mat, [u, u+w, u+w, u], [v0, v0, v1, v1]); u += w
def cap(m, p, y, mat):
    for i in range(1, len(p)-1): m.face([(p[0][0], y, p[0][1]), (p[i][0], y, p[i][1]), (p[i+1][0], y, p[i+1][1])], mat)
def ball(m, c, r, mat, n=8, k=5, sy=1, tip=0, twist=0, star=0):  # 回転体。tipで先を尖らせ、twistとstarで絞り袋のひだを付ける
    rows = []
    for j in range(k+1):
        t = j/k; a = math.pi*t; rr = math.sin(a)*(1-tip*t) if j not in (0, k) else 0; yy = -math.cos(a)*sy
        rows.append([(c[0]+r*rr*(1+star*(i % 2))*math.sin(tau*i/n+twist*t), c[1]+r*yy, c[2]+r*rr*(1+star*(i % 2))*math.cos(tau*i/n+twist*t)) for i in range(n)])
    for a, b in zip(rows, rows[1:]):
        for i in range(n):
            q = [a[i], a[(i+1) % n], b[(i+1) % n], b[i]]; q = [p for z, p in enumerate(q) if p not in q[:z]]
            if len(q) > 2: m.face(q, mat)
def puff(m, x, z, r=.24, mat='cream'): ball(m, (x, r*.55, z), r, mat, 12, 5, .85, .55, 1.3, -.16)
def leaf(m, x, y, z, a, s=.26):
    d = (math.sin(a), math.cos(a)); q = (d[1], -d[0]); p = lambda t, w, h: (x+d[0]*s*t+q[0]*s*w, y+h, z+d[1]*s*t+q[1]*s*w)
    m.face([p(0, 0, 0), p(.5, .28, .05), p(1, 0, .02), p(.5, -.28, .05)], 'leaf'); m.face([p(0, 0, -.015), p(.5, -.28, .035), p(1, 0, .005), p(.5, .28, .035)], 'leaf')
def strawberry(m, x, z, r=.21):
    ball(m, (x, r*1.05+.05, z), r, 'red', 9, 6, 1.15, .45)
    for i in range(4): leaf(m, x, r*2.1+.03, z, i*tau/4+.4, .16)
def box(m, c, s, yaw, mat, tilt=0):
    cy, sy = math.cos(yaw), math.sin(yaw); P = []
    for y in (-1, 1):
        for x, z in ((-1, -1), (1, -1), (1, 1), (-1, 1)): X, Y, Z = x*s[0]/2, y*s[1]/2+x*tilt, z*s[2]/2; P.append((c[0]+X*cy+Z*sy, c[1]+Y, c[2]-X*sy+Z*cy))
    for q in ((0, 1, 2, 3), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)): m.face([P[i] for i in q], mat)

# 層は上から順に（素材, 厚さ, 内側への引っ込み）。topは上面、rimは外周の仕上げ。
LAY = dict(
 Strawberry=dict(top='cream', rim='cream', lay=[('yellow', .36, .03), ('cream', .30, .0), ('yellow', .44, .03)]),
 Chocolate=dict(top='choco', rim='choco', lay=[('cocoa', .30, .03), ('mocha', .12, 0), ('cocoa', .28, .03), ('mocha', .12, 0), ('cocoa', .28, .03)]),
 Matcha=dict(top='mtop', rim='mtop', lay=[('matcha', .42, .03), ('cream', .20, 0), ('matcha', .48, .03)]),
 Berry=dict(top='berry', rim=None, lay=[('cream', .72, .02), ('crust', .38, 0)]),
 Lemon=dict(top='lemon', rim='cream', lay=[('yellow', .36, .03), ('cream', .26, 0), ('yellow', .48, .03)]),
 Rainbow=dict(top='cream', rim='cream', lay=[('r%d' % i, .1834, .015) for i in range(1, 7)]))
def cake(name, flavor, ang, R, mat):
    m = M(); d = LAY[flavor]; e = .045; O = lambda k: outline(R, ang, k); top = .2
    cap(m, O(e), 0, d['top']); ring(m, (O(0), -e), (O(e), 0), d['top']); ring(m, (O(0), -top), (O(0), -e), d['top'])  # 平らな上面＋小さな面取り
    y = -top; last = 0
    for mt, h, inn in d['lay']:
        if inn != last: ring(m, (O(inn), y), (O(last), y), mt, .5, .5)
        ring(m, (O(inn), y-h), (O(inn), y), mt); y -= h; last = inn
    cap(m, O(last), y, d['lay'][-1][0]); h2 = math.radians(ang/2); n = math.ceil(ang/9)
    if d['rim']:                                       # 円弧側はクリームやグレーズで覆う
        r = R-.004; P = [(r*math.sin(-h2+2*h2*i/n), r*math.cos(-h2+2*h2*i/n)) for i in range(n+1)]
        for i in range(n): m.face([(P[i][0], -T+.05, P[i][1]), (P[i+1][0], -T+.05, P[i+1][1]), (P[i+1][0], -top, P[i+1][1]), (P[i][0], -top, P[i][1])], d['rim'])
    # 切り口：左右の面に沿う点。dは面からの浮き
    def cut(side, r, yy, off): a = side*h2; return (r*math.sin(a)+side*off*math.cos(a), yy, r*math.cos(a)-side*off*math.sin(a))
    if flavor == 'Strawberry':
        for side in (-1, 1):
            for r in (1.2, 1.95, 2.7, 3.4):            # 断面のいちご
                w, hh, cy = .27, .25, -top-.36-.28; arc = [cut(side, r+w*math.cos(a), cy+hh*math.sin(a)*(1 if a < math.pi else 0), -.0+.012) for a in [math.pi*i/6 for i in range(7)]]; m.face(arc, 'red')
    if flavor in ('Berry', 'Chocolate', 'Lemon'):      # 上掛けのたれ
        for side in (-1, 1):
            r = .5
            while r < R-.35:
                w = random.uniform(.13, .2); h = random.uniform(.08, .30); m.face([cut(side, r-w, -top+.01, .012), cut(side, r-w*.8, -top-h*.7, .012), cut(side, r, -top-h, .012), cut(side, r+w*.8, -top-h*.7, .012), cut(side, r+w, -top+.01, .012)], d['top']); r += random.uniform(.42, .62)
    # 飾りは頂点（回転軸）寄りにまとめ、着地に使う外側の平らな面を空ける。高さは0.5m以下。
    z0 = .55/math.sin(h2) if ang < 90 else .95; z0 = min(z0, 1.45); c2 = {'Chocolate': 'mocha'}.get(flavor, 'cream')
    if ang > 40: puff(m, -.2, z0+.12, .2, c2); puff(m, .2, z0+.12, .2, c2); puff(m, 0, z0-.24, .17, c2)
    else: puff(m, 0, z0-.1, .15, c2); puff(m, 0, z0+.2, .17, c2)   # 細いピースは1列に並べる
    if flavor == 'Strawberry': strawberry(m, 0, z0+.42, .2)
    if flavor == 'Berry':
        for x, z in ((-.12, .4), (.12, .4), (0, .58)): ball(m, (x, .12, z0+z), .125, 'blue', 8, 5)
        leaf(m, .15, .1, z0+.6, .9); leaf(m, -.15, .1, z0+.6, -.9)
    if flavor == 'Matcha': leaf(m, 0, .2, z0+.3, .4, .34); leaf(m, 0, .2, z0+.3, -.8, .34)
    if flavor == 'Chocolate': box(m, (0, .16, z0+.48), (.4, .06, .3), .5, 'choco', .1); box(m, (.1, .09, z0+.66), (.26, .05, .2), -.6, 'mocha')
    if flavor == 'Lemon':
        P = [(.24*math.cos(math.pi*i/8), .02+.24*math.sin(math.pi*i/8)) for i in range(9)]
        for s, zz in ((1, .46), (-1, .40)): m.face([(x, yy, z0+zz) for x, yy in P[::s]], 'lemon')
        for i in range(8): m.face([(P[i][0], P[i][1], z0+.40), (P[i+1][0], P[i+1][1], z0+.40), (P[i+1][0], P[i+1][1], z0+.46), (P[i][0], P[i][1], z0+.46)], 'cream')
    if flavor == 'Rainbow':
        S = [((.22 if i % 2 == 0 else .10)*math.sin(tau*i/10), .22+(.22 if i % 2 == 0 else .10)*math.cos(tau*i/10)) for i in range(10)]
        for s, zz in ((1, .5), (-1, .4)):
            for i in range(10): m.face([(0, .22, z0+zz), (S[i][0], S[i][1], z0+zz), (S[(i+1) % 10][0], S[(i+1) % 10][1], z0+zz)][::s], 'lemon')
        for i in range(10): j = (i+1) % 10; m.face([(S[i][0], S[i][1], z0+.4), (S[j][0], S[j][1], z0+.4), (S[j][0], S[j][1], z0+.5), (S[i][0], S[i][1], z0+.5)], 'lemon')
        for _ in range(16):                            # 上面とほぼ同じ高さの粒
            a = random.uniform(-h2*.75, h2*.75); r = random.uniform(1.9, R-.4); box(m, (r*math.sin(a), .008, r*math.cos(a)), (.16, .02, .05), random.uniform(0, 3), random.choice(['r1', 'r3', 'r4', 'r5', 'r6']))
    if flavor in ('Strawberry', 'Lemon', 'Matcha'):    # 外周の縁に沿う低い線。踏んでも段差にならない高さ
        n2 = n*2; c = {'Strawberry': 'pink', 'Lemon': 'cream', 'Matcha': 'cream'}[flavor]; a0 = h2*.86
        for i in range(n2):
            a, b = -a0+2*a0*i/n2, -a0+2*a0*(i+1)/n2; m.face([(r*math.sin(t), .008, r*math.cos(t)) for r, t in ((R-.42, a), (R-.42, b), (R-.30, b), (R-.30, a))], c)
    return m.make(name, mat)

def macaron(R, mat):
    m = M(); O = lambda k: outline(R, 360, k); prof = [(.28, 0, 'pink'), (.09, -.06, 'pink'), (.0, -.20, 'pink'), (.02, -.36, 'pink')]
    cap(m, O(.28), 0, 'pink')
    for a, b in zip(prof, prof[1:]): ring(m, (O(b[0]), b[1]), (O(a[0]), a[1]), 'pink')
    def foot(y0, y1):                                  # ざらざらの「ピエ」
        A = outline(R, 360, 0); k = 64; P = [((R-(.0 if i % 2 else .10))*math.sin(tau*i/k), (R-(.0 if i % 2 else .10))*math.cos(tau*i/k)) for i in range(k)]; ring(m, (P, y0), (P, y1), 'r1'); cap(m, P, y1, 'pink'); cap(m, P[::-1], y0, 'pink')
    foot(-.50, -.36); ring(m, (O(.22), -.80), (O(.12), -.65), 'mint'); ring(m, (O(.12), -.65), (O(.22), -.50), 'mint'); foot(-.94, -.80)
    ring(m, (O(.02), -1.12), (O(.02), -.94), 'pink'); ring(m, (O(.35), -T), (O(.02), -1.12), 'pink'); cap(m, O(.35)[::-1], -T, 'pink')
    # 回転の向きが分かる非対称な模様：中心の印と、後ろへ細くなる渦の腕。1本だけ色と長さを変える
    for arm in range(4):
        n = 14; L = 1.25 if arm else 1.9
        for i in range(n):
            pts = []
            for t, w in ((i/n, -1), ((i+1)/n, -1), ((i+1)/n, 1), (i/n, 1)): r = 1.0+2.7*t; a = arm*tau/4-L*t*.8; ww = .20*(1-.75*t)*w; pts.append((r*math.sin(a+ww/r*1.2), .008, r*math.cos(a+ww/r*1.2)))
            m.face(pts, 'red' if arm == 0 else 'mint' if arm % 2 else 'cream')
    n = 20
    for i in range(n): m.face([(0, .009, 0), (.45*math.sin(tau*i/n), .009, .45*math.cos(tau*i/n)), (.45*math.sin(tau*(i+1)/n), .009, .45*math.cos(tau*(i+1)/n))], 'cream')
    return m.make('Macaron', mat)

def wafer(name, deco, mat, W=5., D=6.):
    m = M(); w, d = W/2, D/2; rect = lambda k: [(-w+k, -d+k), (-w+k, d-k), (w-k, d-k), (w-k, -d+k)]
    ring(m, (rect(0), -.40), (rect(0), -.05), 'wafer'); ring(m, (rect(0), -.05), (rect(.05), -.03), 'wafer'); cap(m, rect(.05), -.03, 'crust')
    ring(m, (rect(.10), -.90), (rect(.02), -.65), 'pink'); ring(m, (rect(.02), -.65), (rect(.10), -.40), 'pink'); cap(m, rect(0)[::-1], -.40, 'wafer'); cap(m, rect(0), -.90, 'wafer'); ring(m, (rect(0), -T), (rect(0), -.90), 'wafer'); cap(m, rect(0)[::-1], -T, 'wafer')
    for i in range(9): x = -w+.12+(W-.24)*i/8; box(m, (x, -.02, 0), (.14, .04, D-.06), 0, 'wafer')
    for i in range(11): z = -d+.12+(D-.24)*i/10; box(m, (0, -.021, z), (W-.06, .04, .14), 0, 'wafer')
    x, z = w-.55, -d+.55                                # 飾りは隅の1か所だけ
    puff(m, x, z, .26); puff(m, x-.42, z+.02, .2); puff(m, x+.02, z+.42, .2)
    if deco == 'strawberry': strawberry(m, x-.36, z+.38, .2)
    if deco == 'berry':
        for a, b in ((-.3, .32), (-.5, .42), (-.34, .54)): ball(m, (x+a, .12, z+b), .125, 'blue', 8, 5)
        leaf(m, x-.4, .16, z+.6, -.3)
    if deco == 'ribbon':
        for s in (-1, 1):
            c = (x-.3+s*.24, .26, z+.38); ball(m, c, .22, 'pink', 8, 5, .7); box(m, (x-.3+s*.16, .05, z+.66), (.14, .04, .4), s*.4, 'pink')
        ball(m, (x-.3, .27, z+.38), .1, 'red', 8, 4)
    return m.make(name, mat)

old = bpy.data.scenes.get('S4_RotatingCakes')
if old:
    for o in list(old.collection.objects): bpy.data.meshes.remove(o.data)
    bpy.data.scenes.remove(old)
SC = bpy.data.scenes.new('S4_RotatingCakes'); COLL = SC.collection
if bpy.data.images.get('S4_CakeAtlas'): bpy.data.images.remove(bpy.data.images['S4_CakeAtlas'])
img = texture(); mat = bpy.data.materials.get('S4_Cake') or bpy.data.materials.new('S4_Cake'); mat.use_nodes = True; nt = mat.node_tree
tex = nt.nodes.get('Atlas') or nt.nodes.new('ShaderNodeTexImage'); tex.name = 'Atlas'; tex.image = img; nt.links.new(tex.outputs[0], next(q for q in nt.nodes if q.type=='BSDF_PRINCIPLED').inputs[0])
import json
obs = [macaron(4.2, mat), wafer('Wafer_Rest_R1', 'strawberry', mat), wafer('Wafer_Rest_R2', 'berry', mat), wafer('Wafer_End', 'ribbon', mat)]
use = sorted({(n['flavor'], n['angle']) for n in json.load(open(OUT+'Design/Layout.json', encoding='utf-8'))['nodes'] if n['kind'] == 'slice'})
for f, a in use: obs.append(cake(('Slice_%s_%g' % (f, a)).replace('.', '_'), f, a, 3.9, mat))   # 半径はUnity側の設定に合わせて伸縮する
win = bpy.context.window; prev = win.scene; win.scene = SC
try:
    for o in obs:
        for q in obs: q.select_set(q is o)
        SC.view_layers[0].objects.active = o
        bpy.ops.export_scene.fbx(filepath=OUT+'Models/'+o.name+'.fbx', use_selection=True, object_types={'MESH'}, apply_unit_scale=True, apply_scale_options='FBX_SCALE_ALL', bake_space_transform=True, axis_forward='-Z', axis_up='Y', add_leaf_bones=False, bake_anim=False, path_mode='STRIP')
    for i, o in enumerate(obs): o.location = ((i % 5)*10, (i//5)*10, 0)
    bpy.data.libraries.write(HERE+'S4RotatingCakes.blend', {SC}, fake_user=True)
finally: win.scene = prev
print('DONE', len(obs))
