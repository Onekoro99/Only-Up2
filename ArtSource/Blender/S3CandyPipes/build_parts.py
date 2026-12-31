# S3 キャンディパイプ部品の生成。blender -b --factory-startup -P build_parts.py -- <出力フォルダー>
# 形はUnityの座標（X右、Y上、Z前）で書き、最後にBlenderの座標へ直す。歩く部品は上面をY=0にする。
import bpy, sys, math, random, os
from mathutils import Vector
import numpy as np
OUT = sys.argv[sys.argv.index('--')+1]; HERE = os.path.dirname(os.path.abspath(__file__))
bpy.ops.wm.read_factory_settings(use_empty=True); random.seed(4)
COL = dict(S3_Pipe=(1,.6,.6), CN_Cream=(.98,.90,.70), CN_Pink=(.98,.52,.72), CN_White=(1,.97,.95), CN_Choco=(.30,.14,.08), CN_Dark=(.1,.04,.03), CN_Cookie=(.80,.52,.27), CN_Wafer=(.92,.68,.38), CN_Gold=(1,.78,.28), CN_Cherry=(.85,.05,.12))
MAT = {}
for n, c in COL.items(): MAT[n] = bpy.data.materials.new(n); MAT[n].diffuse_color = (*c, 1)
R, F = 1.1, .85; tau = 2*math.pi

class M:
    def __init__(s): s.v, s.f, s.m, s.uv = [], [], [], []
    def add(s, v, f, mat, uv=None):
        b = len(s.v); s.v += [tuple(p) for p in v]
        for i, q in enumerate(f): s.f.append([b+k for k in q]); s.m.append(mat[i] if isinstance(mat, list) else mat); s.uv.append(uv[i] if uv else [(0, 0)]*len(q))
    def make(s, name, smooth=38):
        me = bpy.data.meshes.new(name); me.from_pydata([(-x, -z, y) for x, y, z in s.v], [], s.f); names = sorted(set(s.m))
        for n in names: me.materials.append(MAT[n])
        lay = me.uv_layers.new(name='UV')
        for p, n, uv in zip(me.polygons, s.m, s.uv):
            p.material_index = names.index(n); p.use_smooth = smooth > 0
            for li, q in zip(p.loop_indices, uv): lay.data[li].uv = q
        ob = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(ob); bpy.context.view_layer.objects.active = ob; ob.select_set(True)
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=.0004); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT')
        me.use_auto_smooth = True; me.auto_smooth_angle = math.radians(max(1, smooth)); ob.select_set(False); me.calc_loop_triangles(); print('TRIS', name, len(me.loop_triangles))

def walk_section(r=R, f=F, k=14, lift=0):         # (x, y, u) 上が平らな断面。上面がY=lift
    a0 = math.acos(f); out = [(0, 0, 0)]+[(r*math.sin(a), r*math.cos(a)-r*f, a/tau) for a in [a0+(tau-2*a0)*i/k for i in range(k+1)]]+[(0, 0, 1)]
    return [(x, y+lift, u) for x, y, u in out]
def round_section(r=1, k=16, du=0): return [(r*math.sin(tau*i/k), r*math.cos(tau*i/k), i/k+du) for i in range(k+1)]
def sweep(ms, sec, frames, mat='S3_Pipe', caps=False):   # frames: (中心, 右, 上, v)
    v = []; f = []; uv = []; n = len(sec)
    for c, r, u, t in frames: v += [tuple(c[i]+r[i]*x+u[i]*y for i in range(3)) for x, y, _ in sec]
    for j in range(len(frames)-1):
        for i in range(n-1): f.append((j*n+i, j*n+i+1, (j+1)*n+i+1, (j+1)*n+i)); uv.append([(sec[i][2], frames[j][3]), (sec[i+1][2], frames[j][3]), (sec[i+1][2], frames[j+1][3]), (sec[i][2], frames[j+1][3])])
    if caps:
        for j in (0, len(frames)-1): f.append(tuple(j*n+i for i in range(n-1))); uv.append([(0, 0)]*(n-1))
    ms.add(v, f, mat, uv)
def line(L, v1=None): return [((0, 0, 0), (1, 0, 0), (0, 1, 0), 0), ((0, 0, L), (1, 0, 0), (0, 1, 0), L/2 if v1 is None else v1)]
def curve(rad, n, periods): return [((rad-rad*math.cos(a), 0, rad*math.sin(a)), (math.cos(a), 0, -math.sin(a)), (0, 1, 0), periods*i/n) for i, a in [(i, math.pi/2*i/n) for i in range(n+1)]]
def hill(fn, L, n):
    pts = [(L*i/n, fn(i/n)) for i in range(n+1)]; s = [0]
    for a, b in zip(pts, pts[1:]): s.append(s[-1]+math.hypot(b[0]-a[0], b[1]-a[1]))
    per = round(s[-1]/2); out = []
    for i, (z, y) in enumerate(pts):
        e = 1e-3; g = 0 if i in (0, n) else (fn(i/n+e)-fn(i/n-e))/(2*e*L); l = math.hypot(1, g); out.append(((0, y, z), (1, 0, 0), (0, 1/l, -g/l), per*s[i]/s[-1]))
    return out
def one(name, fn, smooth=38): m = M(); fn(m); m.make(name, smooth)
for L in (2, 4, 8):
    one('Walk_%d' % L, lambda m: sweep(m, walk_section(), line(L))); one('Round_%d' % L, lambda m: sweep(m, round_section(), line(L)))
one('WalkBend', lambda m: sweep(m, walk_section(), curve(4, 9, 3)))
for n, du in (('A', 0), ('B', .25)): one('RoundBend'+n, lambda m: sweep(m, round_section(du=du), curve(3.8197, 9, 3)))
one('Ramp_14', lambda m: sweep(m, walk_section(), hill(lambda t: 2.5*(1-math.cos(math.pi*t)), 14, 16)))
one('Hump_14', lambda m: sweep(m, walk_section(), hill(lambda t: 1.3*(1-math.cos(tau*t)), 14, 18)))
one('Col_Walk', lambda m: sweep(m, walk_section(k=10), line(1), 'CN_Choco', True), 0); one('Col_Round', lambda m: sweep(m, round_section(k=12), line(1), 'CN_Choco', True), 0)
def collar(m):
    big = walk_section(R*1.13, F, 14); big = [(x, y+.03, u) for x, y, u in big]; fr = [((0, 0, z), (1, 0, 0), (0, 1, 0), 0) for z in (-.08, .42)]; sweep(m, big, fr, 'CN_Choco', True)
    b2 = walk_section(R*1.19, F, 14); b2 = [(x, y+.02, u) for x, y, u in b2]; sweep(m, b2, [((0, 0, z), (1, 0, 0), (0, 1, 0), 0) for z in (.06, .26)], 'CN_Cream', True)
one('Collar', collar)
def lathe(m, prof, n, wob=None):                   # prof: (r, y, 次の面の材質)
    v = []; f = []; mt = []
    for r, y, _ in prof: v += [(r*(wob(i/n*tau) if wob else 1)*math.sin(tau*i/n), y, r*(wob(i/n*tau) if wob else 1)*math.cos(tau*i/n)) for i in range(n)]
    for j in range(len(prof)-1):
        for i in range(n): k = (i+1) % n; f.append((j*n+i, j*n+k, (j+1)*n+k, (j+1)*n+i)); mt.append(prof[j][2])
    m.add(v, f, mt)
def ring(m):                                       # 丸パイプの付け根
    v = []; f = []; mt = []; prof = [(.9, -.02), (1.32, -.02), (1.36, .2), (1.2, .38), (1.12, .4), (1.1, .52), (.9, .54)]; n = 16
    for r, z in prof: v += [(r*math.sin(tau*i/n), r*math.cos(tau*i/n), z) for i in range(n)]
    for j in range(len(prof)-1):
        for i in range(n): k = (i+1) % n; f.append((j*n+i, j*n+k, (j+1)*n+k, (j+1)*n+i)); mt.append('CN_Choco' if j < 3 else 'CN_Cream')
    m.add(v, f, mt)
one('Ring', ring)
def cube(m, c, h, mat, bevel=0):
    (x, y, z), (a, b, d) = c, h
    if not bevel: m.add([(x+i*a, y+j*b, z+k*d) for i in (-1, 1) for j in (-1, 1) for k in (-1, 1)], [(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)], mat); return
    lv = [(-b, bevel), (-b+bevel, 0), (b-bevel, 0), (b, bevel)]; v = []; f = []
    for yy, q in lv: v += [(x+i*(a-q), y+yy, z+k*(d-q)) for i, k in ((-1,-1),(1,-1),(1,1),(-1,1))]
    for j in range(3): f += [(j*4+i, j*4+(i+1) % 4, j*4+4+(i+1) % 4, j*4+4+i) for i in range(4)]
    m.add(v, f+[(0,1,2,3),(12,13,14,15)], mat)
def wafer(m, h, tiles):                            # 四角いウエハース。上面はY=0
    cube(m, (0, -1.0, 0), (h-.06, .2, h-.06), 'CN_Choco', .07); cube(m, (0, -.72, 0), (h+.03, .1, h+.03), 'CN_White', .04); cube(m, (0, -.34, 0), (h, .305, h), 'CN_Wafer', .05)
    s = 2*h/tiles
    for i in range(tiles):
        for k in range(tiles): cube(m, (-h+s*(i+.5), -.02, -h+s*(k+.5)), (s/2-.07, .02, s/2-.07), 'CN_Cookie' if (i+k) % 2 else 'CN_Wafer')
one('Platform_6', lambda m: wafer(m, 3, 5), 20); one('Platform_9', lambda m: wafer(m, 4.5, 7), 20)
def biscuit(m, r, h, n, chips):
    w = lambda a: 1+.018*math.sin(5*a+1)+.012*math.sin(9*a); lathe(m, [(.001, 0, 'CN_Cookie'), (r*.93, 0, 'CN_Cookie'), (r, -.12, 'CN_Cookie'), (r, -h*.62, 'CN_Choco'), (r*1.015, -h*.66, 'CN_Choco'), (r*.9, -h, 'CN_Choco'), (.001, -h, 'CN_Choco')], n, w)
    for i in range(chips):
        a = i*2.4+.3; q = r*.82*math.sqrt((i+.7)/chips); s = random.uniform(.09, .16)*min(1.5, r); b = len(m.v); m.add([(q*math.sin(a)+s*math.sin(t*tau/6), .012, q*math.cos(a)+s*math.cos(t*tau/6)) for t in range(6)]+[(q*math.sin(a)+s*1.15*math.sin(t*tau/6), -.01, q*math.cos(a)+s*1.15*math.cos(t*tau/6)) for t in range(6)], [tuple(range(6))]+[(t, (t+1) % 6, 6+(t+1) % 6, 6+t) for t in range(6)], 'CN_Dark')
one('Cookie', lambda m: biscuit(m, 2.6, .9, 28, 14)); one('StepCookie', lambda m: biscuit(m, 1.0, .6, 18, 6))
def hub(m):
    lathe(m, [(.001, 0, 'CN_Cookie'), (1.55, 0, 'CN_White'), (1.62, .0, 'CN_White'), (1.9, -.06, 'CN_White'), (1.97, -.25, 'CN_White'), (1.9, -.42, 'CN_Choco'), (1.88, -1.75, 'CN_White'), (1.96, -1.82, 'CN_White'), (1.9, -2.0, 'CN_Choco'), (1.6, -2.3, 'CN_Choco'), (.001, -2.3, 'CN_Choco')], 24)
one('Hub', hub)
one('Stick', lambda m: lathe(m, [(.14, 0, 'CN_White'), (.14, 1, 'CN_White')], 8))
def base(m):
    lathe(m, [(.001, 0, 'CN_Cookie'), (2.25, 0, 'CN_White'), (2.4, -.12, 'CN_White'), (2.45, -.5, 'CN_White'), (2.3, -.75, 'CN_Cookie'), (2.15, -1.5, 'CN_Pink'), (2.05, -1.75, 'CN_Cookie'), (1.7, -2.6, 'CN_Choco'), (1.1, -3.6, 'CN_Choco'), (.45, -4.4, 'CN_Choco'), (.001, -4.7, 'CN_Choco')], 20, lambda a: 1+.03*math.sin(4*a))
one('Base', base)
def stair(steps, m, plain):                        # 手前の下がY=0,Z=0。幅3m
    z = 0; W = 1.5; prev = -.1; N = len(steps); L = sum(d for d, _ in steps); under = lambda q: -2.12+5*q/L
    for i, (d, h) in enumerate(steps):
        z1 = z+d; lo0, lo1 = under(z), under(z1); v = [(x, y, q) for x in (-W, W) for y, q in ((lo0, z), (h-(.0 if plain else .3), z), (h-(.0 if plain else .3), z1), (lo1, z1))]; F6 = [(0,1,2,3),(4,7,6,5),(0,4,5,1),(1,5,6,2),(2,6,7,3),(0,3,7,4)]
        m.add(v, F6, 'CN_Wafer')
        if not plain:
            c = (z+z1)/2; cube(m, (0, h-.24, c), (W+.05, .07, d/2+.045), 'CN_White', .03); cube(m, (0, h-.085, c), (W, .085, d/2), 'CN_Choco', .035)
            lo = max(prev, lo0)
            for y in [lo+.45+k*.62 for k in range(6)]:
                if y < h-.5 and lo1 < y-.1: cube(m, (0, y, c), (W+.025, .045, d/2+.02), 'CN_Cream')
        prev = h; z = z1
C = [(2.4,1.75),(2.4,3.4),(2.4,5.0)]; J = [(1.6,i) for i in (1.,2.,3.,4.,5.)]
one('Stair_Climb', lambda m: stair(C, m, 0), 20); one('Stair_Jump', lambda m: stair(J, m, 0), 20)
for n, st in (('Col_Climb', C), ('Col_Jump', J)): one(n, lambda m: stair(st, m, 1), 0)

# 縞のテクスチャ 512px。横1周で2本、縦2mで1周期。t=0で左右対称
N = 512; y, x = np.mgrid[0:N, 0:N]; t = (2*(x+.5)/N+(y+.5)/N) % 1; d = np.abs(t-.5); s = lambda e, w=.006: np.clip((e-d)/w+.5, 0, 1)[..., None]
img = np.array([1., .965, .94])*np.ones((N, N, 1)); line2 = np.clip((.03-np.minimum(t, 1-t))/.006+.5, 0, 1)[..., None]; img = img*(1-line2)+np.array([.98, .55, .66])*line2; a = s(.262); img = img*(1-a)+np.array([.87, .10, .19])*a; a = s(.15)*.35; img = img*(1-a)+np.array([.95, .22, .30])*a
im = bpy.data.images.new('S3_CandyStripe', N, N); im.pixels = np.concatenate([img, np.ones((N, N, 1))], 2).astype(np.float32).ravel(); os.makedirs(OUT+'/../Textures', exist_ok=True); im.filepath_raw = OUT+'/../Textures/S3_CandyStripe.png'; im.file_format = 'PNG'; im.save()
bpy.ops.wm.save_as_mainfile(filepath=HERE+'/S3CandyPipes.blend'); os.makedirs(OUT, exist_ok=True)
for ob in list(bpy.context.scene.objects):
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True)
    bpy.ops.export_scene.fbx(filepath=OUT+'/'+ob.name+'.fbx', use_selection=True, axis_forward='-Z', axis_up='Y', bake_space_transform=True, apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False)
