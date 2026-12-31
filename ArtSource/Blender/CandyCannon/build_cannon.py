# キャンディ大砲と地形の生成。blender -b --factory-startup -P build_cannon.py -- <出力フォルダー>
# Blenderの-Yが前方、Zが上。Unityでは+Zが前方になる。
import bpy, sys, math, random
from mathutils import Vector, Matrix
OUT = sys.argv[sys.argv.index('--') + 1]
bpy.ops.wm.read_factory_settings(use_empty=True)
random.seed(7)
COL = dict(CN_Cream=(.98,.90,.70), CN_Pink=(.98,.52,.72), CN_DeepPink=(.90,.24,.50), CN_White=(1,.97,.95), CN_Choco=(.30,.14,.08),
           CN_Dark=(.10,.04,.03), CN_Cherry=(.85,.05,.12), CN_Gold=(1,.78,.28), CN_Cookie=(.80,.52,.27), CN_Wafer=(.92,.68,.38), CN_Mint=(.55,.90,.80))
MAT = {}
for n, c in COL.items():
    m = bpy.data.materials.new(n); m.diffuse_color = (*c, 1); MAT[n] = m

class Mesh:
    def __init__(s): s.v = []; s.f = []; s.m = []
    def add(s, verts, faces, mat, M=None):
        b = len(s.v); s.v += [tuple((M @ Vector(p)) if M else Vector(p)) for p in verts]
        for i, f in enumerate(faces):
            s.f.append([b + k for k in f]); s.m.append(mat(i) if callable(mat) else mat)
    def make(s, name, smooth=40):
        me = bpy.data.meshes.new(name); me.from_pydata(s.v, [], s.f); names = sorted(set(s.m))
        for n in names: me.materials.append(MAT[n])
        for p, n in zip(me.polygons, s.m): p.material_index = names.index(n); p.use_smooth = smooth > 0
        ob = bpy.data.objects.new(name, me); bpy.context.collection.objects.link(ob)
        bpy.context.view_layer.objects.active = ob; ob.select_set(True)
        bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT')
        bpy.ops.mesh.remove_doubles(threshold=.0005); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT')
        me.use_auto_smooth = True; me.auto_smooth_angle = math.radians(smooth); ob.select_set(False)
        me.calc_loop_triangles(); print('TRIS', name, len(me.loop_triangles)); return ob

def T(x, y, z): return Matrix.Translation((x, y, z))
def R(a, ax): return Matrix.Rotation(math.radians(a), 4, ax)
# 断面(r,z)をZ軸まわりに回す
def lathe(ms, prof, n, mat, M=None, twist=None):
    v = []; f = []; mats = []
    for q, (r, z) in enumerate(prof):
        w = twist(q) if twist else 0; v += [(r*math.cos(2*math.pi*i/n+w), r*math.sin(2*math.pi*i/n+w), z) for i in range(n)]
    for j in range(len(prof)-1):
        for i in range(n):
            k = (i+1) % n; f.append((j*n+i, j*n+k, (j+1)*n+k, (j+1)*n+i)); mats.append(mat(j, i) if callable(mat) else mat)
    ms.add(v, f, lambda i: mats[i], M)
def ball(ms, r, mat, M, n=12, k=7):
    lathe(ms, [(max(.0001, r*math.sin(math.pi*j/k)), -r*math.cos(math.pi*j/k)) for j in range(k+1)], n, mat, M)
def torus(ms, R0, r, mat, M=None, a0=0, a1=360, n=36, k=8):
    v = []; f = []; mats = []; full = a1-a0 >= 360; cnt = n if full else n+1
    for i in range(cnt):
        a = math.radians(a0+(a1-a0)*i/n)
        for j in range(k):
            b = 2*math.pi*j/k; d = R0+r*math.cos(b); v.append((d*math.cos(a), d*math.sin(a), r*math.sin(b)))
    for i in range(n):
        for j in range(k):
            f.append((i*k+j, ((i+1) % cnt)*k+j, ((i+1) % cnt)*k+(j+1) % k, i*k+(j+1) % k)); mats.append(mat(i, j) if callable(mat) else mat)
    if not full: f += [tuple(range(k)), tuple(n*k+j for j in range(k))]; mats += [mats[0], mats[-1]]
    ms.add(v, f, lambda i: mats[i], M)
def box(ms, s, mat, M):
    x, y, z = [q/2 for q in s]; v = [(a*x, b*y, c*z) for a in (-1, 1) for b in (-1, 1) for c in (-1, 1)]
    ms.add(v, [(0,1,3,2),(4,6,7,5),(0,4,5,1),(2,3,7,6),(0,2,6,4),(1,5,7,3)], mat, M)
def star(ms, r, h, mat, M):
    p = [((r if i % 2 == 0 else r*.55)*math.sin(math.pi*i/5), (r if i % 2 == 0 else r*.55)*math.cos(math.pi*i/5)) for i in range(10)]
    v = [(x, y, 0) for x, y in p]+[(x, y, h*.7) for x, y in p]+[(x*.82, y*.82, h) for x, y in p]+[(0, 0, h*1.05)]
    f = [tuple(range(9, -1, -1))]
    for i in range(10): k = (i+1) % 10; f += [(i, k, 10+k, 10+i), (10+i, 10+k, 20+k, 20+i), (20+i, 20+k, 30)]
    ms.add(v, f, mat, M)
def cane(ms, a, b, r, M=None, turns=5):
    a, b = Vector(a), Vector(b); d = b-a; q = d.to_track_quat('Z', 'Y').to_matrix().to_4x4(); n = 10; k = turns*4
    lathe(ms, [(r, d.length*j/k) for j in range(k+1)], n, lambda j, i: 'CN_DeepPink' if (j*10//4+i) % 10 < 5 else 'CN_White', (M or Matrix()) @ T(*a) @ q)
# ペロペロキャンディ形の車輪。軸はX
def wheel(ms, r, w, x, y, z, sgn):
    M = T(x, y, z) @ R(90*sgn, 'Y'); n = 40; ring = 9
    prof = [(max(.0001, r*.9*j/ring), w/2+.05*(1-(j/ring)**2)) for j in range(ring+1)]
    swirl = lambda j, i: 'CN_DeepPink' if ((i/n*4) % 1) < .499 else 'CN_White'; tw = lambda q: -q/ring*18*math.pi/20
    lathe(ms, prof, n, swirl, M, tw); lathe(ms, [(a, -b) for a, b in prof], n, swirl, M, tw)
    lathe(ms, [(r*.9, w/2), (r*.97, w/2+.03), (r, w*.25), (r, -w*.25), (r*.97, -w/2-.03), (r*.9, -w/2)], n, 'CN_Pink', M)
    ball(ms, r*.13, 'CN_Gold', M @ T(0, 0, w/2+.05), 10, 5)
def cream(ms, r, M, mat='CN_White'):
    lathe(ms, [(r, 0), (r*1.08, r*.22), (r*.86, r*.45), (r*.9, r*.6), (r*.6, r*.85), (r*.62, r*.98), (r*.25, r*1.25), (.0001, r*1.6)], 12, mat, M)

# --- 台座
b = Mesh()
for s in (-1, 1):
    wheel(b, .74, .2, s*.86, .35, .74, s)
    for i, m in enumerate(('CN_Wafer', 'CN_Pink', 'CN_Wafer')): box(b, (.16, 1.0-.12*i, .16), m, T(s*.63, .32, .70+.16*i))
box(b, (1.1, 2.1, .13), 'CN_Wafer', T(0, -.25, .50)); box(b, (1.02, 2.0, .06), 'CN_Pink', T(0, -.25, .59)); box(b, (1.1, 2.1, .1), 'CN_Wafer', T(0, -.25, .67))
cane(b, (-.95, .35, .74), (.95, .35, .74), .09)
cane(b, (0, -1.12, .28), (0, -1.12, .62), .09, turns=2)
wheel(b, .3, .15, 0, -1.12, .30, 1)
for s in (-1, 1): cream(b, .15, T(s*.36, -1.1, .72)); ball(b, .075, 'CN_Cherry', T(s*.36, -1.1, .97), 8, 5)
base = b.make('Cannon_Base')

# --- 発射筒。原点が回転軸、前方が-Y
c = Mesh(); Q = R(90, 'X')   # Z -> -Y
body = [(.0001, -.95), (.22, -.92), (.42, -.80), (.55, -.58), (.59, -.30), (.58, .2), (.54, .9), (.52, 1.5), (.54, 1.72)]
lathe(c, body, 28, 'CN_Cream', Q)
torus(c, .53, .14, 'CN_Choco', Q @ T(0, 0, 1.80), n=28)
# 内側が見えるよう、厚みのある閉じたコップ形にする
lathe(c, [(.0001, .60), (.50, .62), (.50, 1.86), (.45, 1.88), (.42, 1.7), (.42, .7), (.0001, .68)], 28, 'CN_Dark', Q)
for z, m in ((-.42, 'CN_Choco'), (.62, 'CN_Choco')): torus(c, .565, .055, m, Q @ T(0, 0, z), n=28, k=6)
def rad(z):
    for (r0, z0), (r1, z1) in zip(body, body[1:]):
        if z <= z1: return r0+(r1-r0)*max(0, (z-z0)/(z1-z0))
    return body[-1][0]
# 上からかけたピンクの糖衣。端はしずく形
n = 26; zs = [-.93, -.86, -.72, -.5, -.25, 0, .25, .5, .75, 1.0, 1.25, 1.45, 1.58]
v = []; f = []
for j, z in enumerate(zs):
    for i in range(n+1):
        t = i/n*2-1; drip = 64+20*math.sin(z*7.3+(1 if t > 0 else 2.4))+10*math.sin(z*15)
        a = math.radians(90+t*drip); e = .055*(1-abs(t)**6)*(1 if j < len(zs)-1 else .1)+.004; r = rad(z)+e
        v.append((r*math.cos(a), r*math.sin(a), z))
for j in range(len(zs)-1):
    for i in range(n): f.append((j*(n+1)+i, j*(n+1)+i+1, (j+1)*(n+1)+i+1, (j+1)*(n+1)+i))
c.add(v, f, 'CN_Pink', Q)
for i in range(30):
    z = random.uniform(-.55, 1.4); a = math.radians(90+random.uniform(-48, 48)); r = rad(z)+.062
    M = Q @ T(r*math.cos(a), r*math.sin(a), z) @ R(math.degrees(a), 'Z') @ R(random.uniform(0, 180), 'X')
    box(c, (.03, .035, .12), random.choice(['CN_Mint', 'CN_Gold', 'CN_White', 'CN_DeepPink']), M)
cream(c, .2, T(0, .62, .53)); ball(c, .15, 'CN_Cherry', T(0, .62, .90)); cane(c, (0, .62, 1.02), (.06, .66, 1.18), .014, turns=1)
for s in (-1, 1):
    star(c, .2, .07, 'CN_Gold', T(s*.55, -1.15, 0) @ R(90*s, 'Y') @ R(90, 'Z'))
    # 前方のキャンディリボン
    M = T(s*.17, -1.42, .56) @ R(s*25, 'Y'); lathe(c, [(.02, 0), (.11, .1), (.13, .22), (.0001, .26)], 8, 'CN_DeepPink', M @ R(90*s, 'Y'))
ball(c, .075, 'CN_DeepPink', T(0, -1.42, .60), 8, 5)
barrel = c.make('Cannon_Barrel')

# --- 地層の見えるクッキー台地。上面は平ら
def mesa(name, radius, depth, flare, seed, n=36):
    rnd = random.Random(seed); ph = [rnd.uniform(0, 6.28) for _ in range(6)]
    def edge(a): return 1+.035*math.sin(3*a+ph[0])+.025*math.sin(5*a+ph[1])+.012*math.sin(9*a+ph[2])
    layers = [('CN_Cookie', 1.1), ('CN_White', .35), ('CN_Wafer', 2.6), ('CN_Choco', .5), ('CN_Cookie', 3.2), ('CN_Pink', .45), ('CN_Wafer', 4.2), ('CN_Choco', .8)]
    rings = [(0, 0, 'CN_Cookie')]; z = 0; i = 0; g = Mesh()
    prof = [(.0001, 0, None), (.5, 0, 'CN_Cookie'), (.86, 0, 'CN_Cookie'), (.97, 0, 'CN_Cookie'), (1.0, -.12, 'CN_Cookie')]
    while z < depth-.01:
        m, h = layers[i % len(layers)]; h = min(h*(1 if depth < 20 else 1.6), depth-z); z0 = z; z += h; t0 = z0/depth; t1 = z/depth
        w = lambda t: (1+flare*t) if flare > 0 else max(.03, (1-t)**.6)
        out = .03 if m in ('CN_White', 'CN_Pink') else (.0 if i % 2 else -.02)
        if i: prof.append((w(t0)*(1+out), -z0-.02, m))
        prof.append((w((t0+t1)/2)*(1+out+.012), -(z0+z)/2, m)); prof.append((w(t1)*(1+out), -z, m)); i += 1
    v = []; f = []; mats = []
    for r, zz, m in prof:
        for k in range(n):
            a = 2*math.pi*k/n; q = r*radius*(edge(a) if r > .9 or zz < 0 else 1+(edge(a)-1)*r)*(1+(.025*math.sin(4*a+zz*.5+ph[3]) if zz < -1 else 0))
            v.append((q*math.cos(a), q*math.sin(a), zz))
    for j in range(len(prof)-1):
        for k in range(n): k2 = (k+1) % n; f.append((j*n+k, j*n+k2, (j+1)*n+k2, (j+1)*n+k)); mats.append(prof[j+1][2])
    f.append(tuple((len(prof)-1)*n+k for k in range(n))); mats.append(prof[-1][2])
    g.add(v, f, lambda q: mats[q]); g.make(name, 35)
    # 縁のクリームとチョコチップ（当たり判定なしの飾り。歩く面から2cmまで）
    d = Mesh(); v = []; f = []; m2 = 72; pr = [(.90, .0), (.905, .018), (.965, .02), (1.012, -.03), (1.03, -.22), (1.02, -.5), (1.0, -.52)]
    for j, (r, zz) in enumerate(pr):
        for k in range(m2):
            a = 2*math.pi*k/m2; drop = (.55+.45*math.sin(11*a+ph[4])+.3*math.sin(17*a+ph[5])) if j >= 4 else 0; inn = .018*math.sin(9*a+ph[5]) if j < 2 else 0
            q = (r+inn)*radius*edge(a); v.append((q*math.cos(a), q*math.sin(a), zz-max(0, drop)*.7))
    for j in range(len(pr)-1):
        for k in range(m2): k2 = (k+1) % m2; f.append((j*m2+k, j*m2+k2, (j+1)*m2+k2, (j+1)*m2+k))
    d.add(v, f, 'CN_White')
    for q in range(int(radius*4)):
        a = rnd.uniform(0, 6.28); r = radius*math.sqrt(rnd.uniform(.01, .72)); s = rnd.uniform(.14, .3)
        lathe(d, [(s, -.02), (s*.8, .012), (.0001, .02)], 8, 'CN_Choco', T(r*math.cos(a), r*math.sin(a), 0))
    d.make(name+'_Trim', 40)
mesa('Mesa_Finish', 8, 78, .55, 3); mesa('Mesa_Cannon', 9, 81, .5, 11); mesa('Island_Arrival', 7, 13, -1, 5)

# --- 飾り
r = Mesh(); torus(r, 7.6, .32, lambda i, j: 'CN_DeepPink' if (i+j//2) % 4 < 2 else 'CN_White', None, -65, 245, 88, 8)
for a in (-65, 245): cream(r, .55, T(7.6*math.cos(math.radians(a)), 7.6*math.sin(math.radians(a)), .1))
r.make('Candy_Ring')
s = Mesh(); star(s, 1, .28, 'CN_Cookie', None)
for i in range(6): a = i*1.05; lathe(s, [(.1, .26), (.08, .32), (.0001, .34)], 7, 'CN_Choco', T(.42*math.cos(a), .42*math.sin(a), 0))
s.make('Star_Cookie'); s = Mesh(); star(s, .5, .3, 'CN_Gold', T(0, 0, -.15)); s.make('Star_Particle', 0)

bpy.ops.wm.save_as_mainfile(filepath=OUT + '/../../../../ArtSource/Blender/CandyCannon/CandyCannon.blend')
for ob in list(bpy.context.scene.objects):
    bpy.ops.object.select_all(action='DESELECT'); ob.select_set(True)
    bpy.ops.export_scene.fbx(filepath=OUT + '/' + ob.name + '.fbx', use_selection=True, axis_forward='-Z', axis_up='Y', bake_space_transform=True,
        apply_scale_options='FBX_SCALE_ALL', mesh_smooth_type='OFF', add_leaf_bones=False, bake_anim=False)
