# 設計を、部品の配置と検査用の形へ展開する。座標はUnity（Y上、m）。
import json, math, sys, collections
from layout import *
R, F = 1.1, .85; DEPTH = R*F                      # 歩くパイプの半径、平らな上面から中心までの深さ
GAP = dict(g=1.5, d=3.3); STAIR = dict(C=[(2.4,1.75),(2.4,3.4),(2.4,5.0)], J=[(1.6,1.0),(1.6,2.0),(1.6,3.0),(1.6,4.0),(1.6,5.0)])
def add(a, b, s=1): return tuple(x+y*s for x, y in zip(a, b))
def sub(a, b): return tuple(x-y for x, y in zip(a, b))
def ln(a): return math.sqrt(sum(x*x for x in a))
def mul(a, s): return tuple(x*s for x in a)
def dot(a, b): return sum(x*y for x, y in zip(a, b))
def cross(a, b): return (a[1]*b[2]-a[2]*b[1], a[2]*b[0]-a[0]*b[2], a[0]*b[1]-a[1]*b[0])
def unit(a): l = ln(a); return mul(a, 1/l)
UP = (0,1,0)
GOAL_A = (6,2,4)                                   # 導入区間の終点
P = []; S = []          # P=部品 S=検査用の形
own = None; band = 0; walk = 0; pl = 0             # pl: 0=共通 1=試作だけ 2=全体だけ
def put(model, p, f=(0,0,1), u=UP, s=(1,1,1)): P.append(dict(m=model, p=[round(x,4) for x in p], f=[round(x,4) for x in f], u=[round(x,4) for x in u], s=[round(x,4) for x in s], b=band, o=str(own), w=walk, pl=pl))
def cap(a, b, r, tag): S.append(('c', a, b, r, own, tag))
def box(c, h, tag): S.append(('b', c, h, 0, own, tag))
def split(n):               # 2の倍数の長さを 8/4/2 に分ける
    out = []
    for k in (8, 4, 2):
        while n >= k: out.append(k); n -= k
    return out
def straight(kind, a, b, u=UP, s=1.0):
    L = ln(sub(b, a));
    if L < .05: return
    d = unit(sub(b, a)); n = max(1, round(L/(2*s)))*2; k = L/n; q = a
    for m in split(n): put('%s_%d' % (kind, m), q, d, u, (s, s, k)); q = add(q, d, m*k)
def walkpipe(a, b, s=1.0, ends=(1, 1)):          # a,bは上面の高さ
    global walk; walk = 1; d = unit(sub(b, a)); straight('Walk', a, b, UP, s); walk = 0
    cap(add(a, UP, -DEPTH*s), add(b, UP, -DEPTH*s), R*s, 'walk')
    if ends[0]: put('Collar', a, d, UP, (s, s, 1))
    if ends[1]: put('Collar', b, mul(d, -1), UP, (s, s, 1))
RB = 3.8197                                        # 丸パイプの曲げ半径（太さ1のとき）
def roundpath(pts, r, rings=(1, 1), tag='deco'):
    d0 = unit(sub(pts[1], pts[0])); u = UP if abs(d0[1]) < .5 else (1,0,0); q = pts[0]
    if rings[0]: put('Ring', q, d0, u, (r, r, r))
    for i in range(1, len(pts)):
        d = unit(sub(pts[i], pts[i-1])); last = i == len(pts)-1; e = pts[i] if last else add(pts[i], d, -RB*r)
        assert dot(sub(e, q), d) > -.01, ('曲げが入らない', pts, r)
        straight('Round', q, e, u, r); cap(q, e, r, tag)
        if last: 
            if rings[1]: put('Ring', e, mul(d, -1), u, (r, r, r))
            break
        d2 = unit(sub(pts[i+1], pts[i])); y = cross(d, mul(d2, -1)); y = mul(y, 1)     # d->d2へ曲がる面の法線。d2がローカル+Xになる上方向
        y = cross(d, d2); phase = 'A' if abs(dot(y, u)) > .5 else 'B'
        put('RoundBend'+phase, e, d, y, (r, r, r)); c = add(e, d2, RB*r); prev = e
        for k in range(1, 5):
            t = k/4*math.pi/2; w = add(add(c, d2, -RB*r*math.cos(t)), d, RB*r*math.sin(t)); cap(prev, w, r, tag); prev = w
        # 上方向を曲げに合わせて回す
        if phase == 'B': u = mul(d, -1) if dot(u, d2) > 0 else d
        q = add(pts[i], d2, RB*r)
def inset(n): return {'big': 4.05, 'plat': 2.55, 'bend': 4.0, 'hub': 1.6, 'cookie': 2.1}[KIND[n]]

for n in nodes:                                    # --- 節点
    own = n; p = pos(n); band = 0 if n == GOAL_A else BAND(p[1]); k = KIND[n]
    if k == 'big': put('Platform_9', add(p, UP, .08)); box(add(p, UP, -.6), (4.5, .6, 4.5), 'node')
    elif k == 'plat': put('Platform_6', add(p, UP, .08)); box(add(p, UP, -.6), (3, .6, 3), 'node')
    elif k == 'cookie': put('Cookie', add(p, UP, .08)); box(add(p, UP, -.45), (2.6, .45, 2.6), 'node')
    elif k == 'hub': put('Hub', add(p, UP, .08)); box(add(p, UP, -1.1), (1.9, 1.1, 1.9), 'node')
    else:
        (a, _), (b, _) = deg[n]; da = unit((pos(a)[0]-p[0], 0, pos(a)[2]-p[2])); db = unit((pos(b)[0]-p[0], 0, pos(b)[2]-p[2]))
        d, e = mul(da, -1), db                     # aから来てbへ出る
        if dot(cross(UP, d), e) > .5: put('WalkBend', add(p, da, 4), d)
        else: put('WalkBend', add(p, db, 4), mul(db, -1))
        c = add(add(p, da, 4), db, 4); prev = None
        for i in range(5):
            t = i/4*math.pi/2; w = add(add(c, db, -4*math.cos(t)), d, 4*math.sin(t)); w = (w[0], p[1]-DEPTH, w[2])
            if prev: cap(prev, w, R, 'walk')
            prev = w
PATHS = []                                         # 検査とテストに使う歩行点
for a, b, t, k in LINKS:                           # --- 渡り
    own = (a, b); band = min(BAND(pos(a)[1]), BAND(pos(b)[1])); A, B = pos(a), pos(b); d = unit((B[0]-A[0], 0, B[2]-A[2])); L = ln((B[0]-A[0], 0, B[2]-A[2]))
    at_ = lambda s, y=0: (A[0]+d[0]*s, A[1]+y, A[2]+d[2]*s)
    s0, s1 = inset(a), L-inset(b); ea, eb = KIND[a] != 'bend', KIND[b] != 'bend'; mid = (s0+s1)/2; pts = []
    if t in 'wn':
        s = .6 if t == 'n' else 1; walkpipe(at_(s0), at_(s1), s, (ea or s < 1, eb or s < 1)); pts = [(at_(s0), 'w'), (at_(s1), 'w')]
    elif t in 'gd':
        g = GAP[t]; walkpipe(at_(s0), at_(mid-g/2), 1, (ea, 1)); walkpipe(at_(mid+g/2), at_(s1), 1, (1, eb)); pts = [(at_(s0), 'w'), (at_(mid-g/2), 'w'), (at_(mid+g/2), t), (at_(s1), 'w')]
    elif t == 'k':
        n = max(2, round((s1-s0-5)/3.5)); span = (n-1)*3.5; c0 = mid-span/2; walkpipe(at_(s0), at_(c0-2.5), 1, (ea, 1)); walkpipe(at_(c0+span+2.5), at_(s1), 1, (1, eb)); pts = [(at_(s0), 'w'), (at_(c0-2.5), 'w')]
        roundpath([at_(c0-3.1, -3.2), at_(c0+span+3.1, -3.2)], .45)
        for q in (c0-3.1, c0+span+3.1): put('Stick', at_(q, -3.2), d, UP, (1.6, 1.4, 1.6))
        for i in range(n):
            y = .45 if i % 2 else 0; q = c0+i*3.5; put('StepCookie', at_(q, y), d); put('Stick', at_(q, -3.0), d, UP, (1, 2.5+y, 1)); box(at_(q, y-.3), (1, .3, 1), 'step'); pts.append((at_(q, y), 'k'))
        pts += [(at_(c0+span+2.5), 'k'), (at_(s1), 'w')]
    elif t in 'hr':
        rise = B[1]-A[1]; walkpipe(at_(s0), at_(mid-7), 1, (ea, 0)); walkpipe(at_(mid+7, rise), at_(s1, rise), 1, (0, eb)); prev = None
        if t == 'r' and rise < 0: put('Ramp_14', at_(mid+7, rise), mul(d, -1))
        else: put('Ramp_14' if t == 'r' else 'Hump_14', at_(mid-7), d)
        for i in range(9):
            x = i/8; y = rise*(1-math.cos(math.pi*x))/2 if t == 'r' else 1.3*(1-math.cos(2*math.pi*x)); w = at_(mid-7+14*x, y); pts.append((w, 'w')); w = add(w, UP, -DEPTH)
            if prev: cap(prev, w, R, 'walk')
            prev = w
        pts = [(at_(s0), 'w')]+pts+[(at_(s1, rise), 'w')]
    elif t in 'JC':
        st = STAIR[t]; ln_ = sum(x for x, _ in st); q = mid-ln_/2; walkpipe(at_(s0), at_(q+.3), 1, (ea, 0)); walkpipe(at_(q+ln_-.3, 5), at_(s1, 5), 1, (0, eb)); put('Stair_Climb' if t == 'C' else 'Stair_Jump', at_(q, .02), d); pts = [(at_(s0), 'w'), (at_(q), 'w')]
        for x, h in st:
            c = at_(q+x/2, h-1.7); box(c, (x/2, 1.7, 1.5) if abs(d[0]) > .5 else (1.5, 1.7, x/2), 'stair'); pts.append((at_(q+x/2, h), t)); q += x
        pts.append((at_(s1, 5), 'w'))
    elif t == 'D':
        e = mid-1.5; walkpipe(at_(s0), at_(e), 1, (ea, 1)); walkpipe(at_(e+2.2, -5), at_(s1, -5), 1, (0, eb)); put('Cookie', at_(e+2.2, -4.92), d); box(at_(e+2.2, -5.4), (2.6, .45, 2.6), 'step'); pts = [(at_(s0), 'w'), (at_(e), 'w'), (at_(e+2.2, -5), 'D'), (at_(s1, -5), 'w')]
    PATHS.append(dict(a=a, b=b, t=t, k=k, band=band, p=[dict(x=q[0], y=q[1], z=q[2], t=m) for q, m in pts]))
BASE = 133.0
def column(c, r, lo, y0, y1):
    x, _, z = pos((c, r, 0)); put('Ring', (x, y0+(.1 if lo is not None else 2.02), z), UP, (1,0,0), (1.2,)*3); put('Ring', (x, y1, z), (0,-1,0), (1,0,0), (1.2,)*3); straight('Round', (x, y0, z), (x, y1, z), (1,0,0), 1.2)
    if lo is None: put('Base', (x, 135, z))
for (c, r), lo, hi in COLUMNS:                     # --- 柱
    own = ('col', (c, r), lo, hi); x, _, z = pos((c, r, 0)); y0 = BASE if lo is None else 135+5*lo; y1 = 135+5*hi-1.1; band = BAND(max(y0, 135)); tall = band == 0 and (hi > 4 or (hi == 4 and (c, r, 4) != GOAL_A)); pl = 2 if tall else 0
    column(c, r, lo, y0, y1); pl = 0; cap((x, y0, z), (x, y1, z), 1.2, 'col')
    if lo is None: box((x, 134, z), (2.4, 1, 2.4), 'base')
for n in nodes:                                    # いちばん下の階の足場にも土台を付ける
    if n[2] == 0 and KIND[n] != 'bend': own = n; band = 0; q = {'plat': 1.3, 'big': 1.7, 'cookie': .9, 'hub': .7}[KIND[n]]; put('Base', add(pos(n), UP, -{'hub': 2.1, 'cookie': .75}.get(KIND[n], 1.05)), s=(q, 1, q))
for a, b, h in ARCHES:                             # --- アーチ
    own = ('arch', a, b); A, B = pos(a), pos(b); band = BAND(A[1]); roundpath([A, add(A, UP, h), (B[0], A[1]+h, B[2]), B], .8)
DEAD = [n for n in nodes if len(deg[n]) == 1 and n not in (ENTRY, EXIT) and n not in arch_leg and KIND[n] in ('cookie', 'plat', 'big')]
for n in DEAD:                                     # --- 行き止まりのキャンディケイン
    own = ('cane', n); p = pos(n); a = deg[n][0][0]; back = unit((p[0]-pos(a)[0], 0, p[2]-pos(a)[2])); band = BAND(p[1]); off = {'big': 3, 'plat': 1.9, 'cookie': 1.6}[KIND[n]]
    if n in cols_up: continue
    q = add(p, back, off); side = mul(back, -1); r = .45; roundpath([q, add(q, UP, 6), add(add(q, UP, 6), side, 2*RB*r), add(add(q, UP, 3.6), side, 2*RB*r)], r, (1, 1))

# --- 検査
def segd(p, a, b):
    ab = sub(b, a); l = dot(ab, ab); t = max(0, min(1, dot(sub(p, a), ab)/l)) if l else 0; return ln(sub(p, add(a, ab, t)))
def dist(p, s):
    if s[0] == 'c': return segd(p, s[1], s[2])-s[3]
    return ln([max(0, abs(p[i]-s[1][i])-s[2][i]) for i in range(3)])
def bounds(s, m=0):
    if s[0] == 'c': return [min(s[1][i], s[2][i])-s[3]-m for i in range(3)], [max(s[1][i], s[2][i])+s[3]+m for i in range(3)]
    return [s[1][i]-s[2][i]-m for i in range(3)], [s[1][i]+s[2][i]+m for i in range(3)]
def names(o):                                      # その部品が触れてよい節点
    if o[0] in ('col',): return {(o[1][0], o[1][1], l) for l in range(19) if (o[1][0], o[1][1], l) in KIND and (o[2] or 0) <= l <= o[3]}
    if o[0] in ('arch', 'brace'): return set(o[1:3]) | ({n for n in nodes if n[:2] == o[3]} if o[0] == 'brace' else set())
    if o[0] == 'cane': return {o[1]}
    if isinstance(o[0], tuple): return {o[0], o[1]}
    return {o}
def samples(s):
    if s[0] == 'c':
        n = max(1, int(ln(sub(s[2], s[1]))/.5)); return [add(mul(s[1], 1-i/n), mul(s[2], i/n)) for i in range(n+1)], s[3]
    c, h = s[1], s[2]; return [(c[0]+x*h[0]/3, c[1]+y*h[1], c[2]+z*h[2]/3) for x in range(-3, 4) for y in (-1, 1) for z in range(-3, 4)], 0
def clashes(shapes, against, margin=.05):
    out = {}
    for s in shapes:
        lo, hi = bounds(s, margin); ps, r = samples(s)
        for q in against:
            if q[4] == s[4] or names(q[4]) & names(s[4]): continue
            l2, h2 = bounds(q)
            if any(hi[i] < l2[i] or h2[i] < lo[i] for i in range(3)): continue
            if any(dist(p, q) < r+margin for p in ps): out[tuple(sorted((str(s[4])+s[5], str(q[4])+q[5])))] = 1
    return list(out)
def headroom(shapes, need=2.05, wide=.32):
    out = {}
    for path in PATHS:
        me = {path['a'], path['b']}; pp = path['p']
        for u, v in zip(pp, pp[1:]):
            a, b = (u['x'], u['y'], u['z']), (v['x'], v['y'], v['z']); n = max(1, int(ln(sub(b, a))/.6)); jump = 1.1 if v['t'] in 'gdkJ' else 0; hi = max(a[1], b[1])
            for i in range(n+1):
                q = add(mul(a, 1-i/n), mul(b, i/n)); base = q[1]
                for s in shapes:
                    if s[4] == (path['a'], path['b']) or (s[4] in me): continue
                    l2, h2 = bounds(s, .4)
                    if not (l2[0] < q[0] < h2[0] and l2[2] < q[2] < h2[2] and l2[1] < base+need+jump and h2[1] > base+.4): continue
                    for y in (.45, 1.0, 1.5, need-wide+jump):
                        if dist((q[0], base+y, q[2]), s) < wide: out[(str(path['a'])+str(path['b'])+path['t'], str(s[4])+s[5])] = 1; break
    for n in nodes:                                # 足場の上（柱のまわりを一周できるか）
        if KIND[n] == 'bend': continue
        p = pos(n); rad = 2.1 if KIND[n] in ('plat', 'big') else .9
        for i in range(12):
            q = (p[0]+rad*math.cos(i*math.pi/6), p[1], p[2]+rad*math.sin(i*math.pi/6))
            for s in shapes:
                if s[4] == n or s[4] == ('cane', n) or (isinstance(s[4][0], tuple) and n in s[4]): continue
                if s[4][0] in ('col', 'arch') and n in names(s[4]) and s[5] != 'base': continue
                l2, h2 = bounds(s, .4)
                if not (l2[0] < q[0] < h2[0] and l2[2] < q[2] < h2[2] and l2[1] < p[1]+need and h2[1] > p[1]+.4): continue
                if any(dist((q[0], p[1]+y, q[2]), s) < wide for y in (.45, 1.0, 1.5, need-wide)): out[('足場'+str(n), str(s[4])+s[5])] = 1
    return list(out)
# --- 支え：柱のない足場は、隣の柱からL字のパイプで受ける
fixed = list(S); braces = 0; loose = []
colspan = collections.defaultdict(list)
for q, lo, hi in COLUMNS: colspan[q].append((133 if lo is None else 135+5*lo, 135+5*hi-1.2))
for n in nodes:
    if (n[0]+n[1]) % 2 == 0 or KIND[n] == 'bend' : continue
    p = pos(n); done = False
    linked = {b[:2] for b, _ in deg[n]}
    for q in sorted([(n[0]+dx, n[1]+dy) for dx, dy in ((1,0),(-1,0),(0,1),(0,-1))], key=lambda q: q in linked):
        if done or q not in colspan: continue
        for drop in (3.6, 4.4, 5.6, 6.6, 7.5):
            y = p[1]-drop
            if not any(l+1 < y < h-.6 for l, h in colspan[q]): continue
            x, _, z = pos((q[0], q[1], 0)); mark = len(S), len(P); own = ('brace', n, n, q); band = BAND(p[1]); under = {'cookie': .8, 'hub': 2.1, 'plat': 1.1, 'big': 1.1}[KIND[n]]
            if drop-under < 1.6: continue
            roundpath([add(p, UP, -under), (p[0], y, p[2]), (x, y, z)], .6 if drop-under > .6*RB else .4); mine = S[mark[0]:]
            if clashes(mine, fixed) or headroom(mine): del S[mark[0]:]; del P[mark[1]:]; continue
            fixed += mine; braces += 1; done = True; break
    if not done: loose.append(n)
used = {eval(p['o'])[3] for p in P if p['o'].startswith("('brace'") and p['b'] == 0}
for (c, r), lo, hi in COLUMNS:                     # 試作では、上の階へ続く柱を158mで止める
    y0 = BASE if lo is None else 135+5*lo
    if (hi > 4 or (hi == 4 and (c, r, 4) != GOAL_A)) and y0 < 155 and (lo is not None or (c, r) in used): own = ('col', (c, r), lo, hi); band = 0; pl = 1; column(c, r, lo, y0, 158.0); pl = 0
if __name__ == '__main__':
    c = clashes(S, S); h = headroom(S)
    print('支え', braces, '支えなし', loose); print('部品どうしの干渉', len(c)); [print('  ', x) for x in c[:40]]; print('頭上・通り道の障害', len(h)); [print('  ', x) for x in h[:40]]
    print('部品', len([p for p in P if p['m'][:3] != 'COL']), 'うち導入', len([p for p in P if p['m'][:3] != 'COL' and p['b'] == 0]))
    out = dict(pieces=P, paths=[dict(a=list(q['a']), b=list(q['b']), t=q['t'], k=q['k'], band=q['band'], p=q['p']) for q in PATHS], nodes=[dict(n=list(n), kind=KIND[n], x=pos(n)[0], y=pos(n)[1], z=pos(n)[2]) for n in nodes])
    json.dump(out, open(sys.argv[1] if len(sys.argv) > 1 else 'layout.json', 'w'), separators=(',', ':'))
