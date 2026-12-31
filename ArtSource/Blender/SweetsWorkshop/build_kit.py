# お菓子工房の設備を作る。単位はメートル。実行: blender --background --factory-startup --python build_kit.py
import bpy, math, os, sys
from mathutils import Vector, Matrix
HERE=os.path.dirname(os.path.abspath(__file__)); OUT=os.path.join(HERE,'..','..','..','Assets','GirlsFall','S1_B2_Workshop','Models','WorkshopKit.fbx')
bpy.ops.wm.read_factory_settings(use_empty=True)
COL={'Chocolate':(.22,.09,.05),'Biscuit':(.85,.55,.25),'Cream':(1,.9,.76),'White':(1,.97,.91),'Pink':(.97,.28,.46),'Berry':(.95,.45,.6),'Mint':(.39,.78,.66),'Glow':(1,.5,.1),'Metal':(.7,.7,.75),'Leaf':(.3,.6,.25),'Glass':(1,.8,.9)}
def mat(n):
    m=bpy.data.materials.get('K_'+n)
    if not m: m=bpy.data.materials.new('K_'+n); m.diffuse_color=(*COL[n],1)
    return m
parts=[]
def keep(o,m,smooth=True,bevel=0,seg=2):
    o.data.materials.clear(); o.data.materials.append(mat(m))
    if bevel:
        b=o.modifiers.new('b','BEVEL'); b.width=bevel; b.segments=seg; b.limit_method='ANGLE'
    bpy.context.view_layer.objects.active=o
    for x in bpy.context.selected_objects: x.select_set(False)
    o.select_set(True); bpy.ops.object.transform_apply(location=True,rotation=True,scale=True)
    for mod in list(o.modifiers): bpy.ops.object.modifier_apply(modifier=mod.name)
    for p in o.data.polygons: p.use_smooth=smooth
    o.data.use_auto_smooth=True; o.data.auto_smooth_angle=math.radians(42)
    parts.append(o); return o
def box(c,s,m,bevel=.05,rot=(0,0,0)):
    bpy.ops.mesh.primitive_cube_add(size=1,location=c,rotation=rot); o=bpy.context.object; o.scale=s; bpy.ops.object.transform_apply(location=False,rotation=False,scale=True); return keep(o,m,bevel=min(bevel,min(s)*.45))
def ball(c,s,m,seg=12,ring=8,rot=(0,0,0)):
    bpy.ops.mesh.primitive_uv_sphere_add(segments=seg,ring_count=ring,radius=1,location=c,rotation=rot); o=bpy.context.object; o.scale=s if hasattr(s,'__len__') else (s,s,s); return keep(o,m)
def cyl(a,b,r,m,v=12,r2=None):
    a,b=Vector(a),Vector(b); d=b-a
    bpy.ops.mesh.primitive_cone_add(vertices=v,radius1=r,radius2=r if r2 is None else r2,depth=d.length,location=(a+b)/2); o=bpy.context.object; o.rotation_euler=d.to_track_quat('Z','Y').to_euler(); return keep(o,m)
def lathe(prof,m,sides=24,at=(0,0,0),rot=(0,0,0)):
    vs=[];fs=[]
    for r,z in prof:
        for i in range(sides):
            a=2*math.pi*i/sides; vs.append((r*math.cos(a),r*math.sin(a),z))
    for k in range(len(prof)-1):
        for i in range(sides):
            j=(i+1)%sides; fs.append((k*sides+i,k*sides+j,(k+1)*sides+j,(k+1)*sides+i))
    me=bpy.data.meshes.new('l'); me.from_pydata(vs,[],fs); me.validate(); o=bpy.data.objects.new('l',me); bpy.context.collection.objects.link(o)
    o.location=at; o.rotation_euler=rot; bpy.context.view_layer.objects.active=o
    for x in bpy.context.selected_objects: x.select_set(False)
    o.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.remove_doubles(threshold=.0005); bpy.ops.object.mode_set(mode='OBJECT')
    return keep(o,m)
def poly(pts,depth,m,origin=(0,0,0),bevel=.04):
    # XZ平面の輪郭をYの負方向へ厚みdepthで押し出す
    n=len(pts); vs=[(x,0,z) for x,z in pts]+[(x,-depth,z) for x,z in pts]
    fs=[tuple(range(n)),tuple(range(2*n-1,n-1,-1))]+[(i,i+n,(i+1)%n+n,(i+1)%n) for i in range(n)]
    me=bpy.data.meshes.new('p'); me.from_pydata(vs,[],fs); o=bpy.data.objects.new('p',me); bpy.context.collection.objects.link(o); o.location=origin
    bpy.context.view_layer.objects.active=o
    for x in bpy.context.selected_objects: x.select_set(False)
    o.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT')
    return keep(o,m,bevel=bevel)
def heart(w,n=20):
    out=[]
    for i in range(n):
        t=2*math.pi*i/n; out.append((16*math.sin(t)**3/32*w,(13*math.cos(t)-5*math.cos(2*t)-2*math.cos(3*t)-math.cos(4*t))/32*w))
    return out
def arch(w,h,n=10):
    r=w/2; return [(-r,0),(r,0)]+[(r*math.cos(math.pi*i/n),h-r+r*math.sin(math.pi*i/n)) for i in range(n+1)]
def ring(outer,inner,depth,m,origin):
    n=len(outer); vs=[]
    for y in (0,-depth): vs+=[(x,y,z) for x,z in outer]+[(x,y,z) for x,z in inner]
    fs=[]
    for i in range(n):
        j=(i+1)%n; a,b=i,j; c,d=i+n,j+n; e=2*n
        fs+=[(a,b,d,c),(a+e,c+e,d+e,b+e),(a,a+e,b+e,b),(c,d,d+e,c+e)]
    me=bpy.data.meshes.new('r'); me.from_pydata(vs,[],fs); o=bpy.data.objects.new('r',me); bpy.context.collection.objects.link(o); o.location=origin
    bpy.context.view_layer.objects.active=o
    for x in bpy.context.selected_objects: x.select_set(False)
    o.select_set(True); bpy.ops.object.mode_set(mode='EDIT'); bpy.ops.mesh.select_all(action='SELECT'); bpy.ops.mesh.normals_make_consistent(inside=False); bpy.ops.object.mode_set(mode='OBJECT')
    return keep(o,m)
def cookie(c,r=.4,h=.12,rot=(0,0,0)):
    M=Matrix.Translation(c)@__import__('mathutils').Euler(rot).to_matrix().to_4x4()
    lathe([(0,0),(r*.9,0),(r,h*.5),(r*.85,h),(0,h*1.1)],'Biscuit',12,c,rot)
    for a,q in ((.3,.5),(1.6,.35),(2.7,.6),(3.9,.4),(5.1,.62)): ball(M@Vector((math.cos(a)*r*q,math.sin(a)*r*q,h)),(r*.13,r*.13,r*.09),'Chocolate',6,4)
def finish(name):
    global parts
    for x in bpy.context.selected_objects: x.select_set(False)
    for o in parts: o.select_set(True)
    bpy.context.view_layer.objects.active=parts[0]; bpy.ops.object.join(); o=bpy.context.object; o.name=name; o.data.name=name
    me=o.data
    while me.uv_layers: me.uv_layers.remove(me.uv_layers[0])
    uv=me.uv_layers.new(name='UVMap')
    for p in me.polygons:
        n=p.normal; k=max(range(3),key=lambda i:abs(n[i]))
        for li in p.loop_indices:
            v=me.vertices[me.loops[li].vertex_index].co; uv.data[li].uv=[(v.y,v.z),(v.x,v.z),(v.x,v.y)][k][0]*.35,[(v.y,v.z),(v.x,v.z),(v.x,v.y)][k][1]*.35
    o.data.calc_loop_triangles(); d=o.dimensions; print('KIT %-14s tris=%5d size=%.2f %.2f %.2f'%(name,len(o.data.loop_triangles),d.x,d.y,d.z)); parts=[]; return o

# 巨大オーブン 正面は-Y。幅8.9 奥行7 高さ4.8（上面が足場）
box((0,0,2.3),(8.7,6.8,4.6),'Chocolate',.22); box((0,0,4.65),(8.9,7,.3),'Cream',.12)
for i in range(9):
    x=-4+i; l=.5+.35*((i*7)%3)/2; ball((x,-3.42,4.5-l*.5),(.5,.12,l*.62),'Cream',10,6)
A=arch(4.6,3.2); B=arch(3.7,2.7)
ring(A,[(x,z+.22) for x,z in B],.42,'Cream',(-.6,-3.35,.75))
poly([(x,z+.22) for x,z in arch(3.72,2.72)],.05,'Glow',(-.6,-3.38,.75),0)
for z in (1.55,2.35): box((-.6,-3.6,z),(3.5,.36,.07),'Metal',.02)
for z in (1.6,2.4):
    for x in (-1.8,-.6,.6): cookie((x,-3.58,z),.36,.13)
poly(heart(.9),.16,'Pink',(-.6,-3.4,4.2),.05)
for z in (1.2,2.2,3.2): lathe([(0,0),(.3,0),(.3,.14),(.2,.22),(0,.22)],'Biscuit',14,(3.2,-3.4,z),(math.pi/2,0,0))
box((-.6,-3.62,.62),(5,.5,.26),'Biscuit',.08); finish('Oven')
# ボウルと泡立て器
lathe([(0,0),(.75,0),(.8,.12),(1.35,.75),(1.55,1.45),(1.62,1.5),(1.55,1.58),(1.46,1.5),(1.25,.8),(.7,.25),(0,.2)],'White',28)
lathe([(1.545,1.18),(1.6,1.2),(1.62,1.32),(1.56,1.36)],'Berry',28); lathe([(0,1.1),(.7,1.12),(1.36,1.16)],'Berry',20)
for a in range(6):
    t=a*math.pi/3; o=poly(heart(.55,16),.07,'Pink',(0,0,0),.02); o.data.transform(Matrix.Rotation(t,4,'Z')@Matrix.Translation((0,-1.38,.82))@Matrix.Rotation(-.42,4,'X'))
cyl((-.5,0,.9),(-1.65,0,2.5),.09,'Metal',8); cyl((-1.5,0,2.3),(-2.2,0,3.3),.16,'Pink',10); finish('Bowl')
# 絞り袋（横置き、先端+X）
lathe([(0,-1.5),(.25,-1.5),(.18,-1.25),(.55,-.95),(.6,-.4),(.42,.5),(.2,1.1),(0,1.1)],'White',16,(0,0,.6),(0,math.pi/2,0)); lathe([(.21,1.05),(.23,1.15),(.1,1.6),(0,1.6)],'Metal',12,(0,0,.6),(0,math.pi/2,0)); lathe([(.24,-1.32),(.3,-1.25),(.24,-1.16)],'Pink',12,(0,0,.6),(0,math.pi/2,0)); finish('PipingBag')
# キャンディの瓶
lathe([(0,0),(.55,0),(.62,.1),(.62,1.05),(.45,1.25),(.45,1.35)],'Glass',18)
for i in range(16):
    a=i*2.4; r=.36*math.sqrt((i%7)/6); ball((math.cos(a)*r,math.sin(a)*r,.18+.23*(i//5)),.19,['Pink','Mint','Berry'][i%3],8,6)
lathe([(0,1.32),(.52,1.32),(.54,1.42),(.5,1.55),(.15,1.6),(0,1.6)],'Pink',18); ball((0,0,1.72),.15,'White',10,6); finish('Jar')
# 小麦粉の袋の口
lathe([(0,0),(.7,0),(.85,.35),(.75,.9),(.35,1.15),(.3,1.25),(.5,1.5),(.4,1.52),(0,1.35)],'Cream',16); lathe([(.32,1.14),(.4,1.2),(.32,1.27)],'Pink',14); poly(heart(.6,16),.06,'Berry',(0,-.79,.55),.02); finish('FlourSack')
# 吊りランプ（上端が原点）
lathe([(0,0),(.12,0),(.16,-.15),(.5,-.35),(.85,-.8),(.95,-1.0),(.86,-1.0),(.7,-.75),(0,-.35)][::-1],'Berry',20); lathe([(.88,-1.08),(.98,-1.02),(.95,-.9),(.86,-.84)],'White',20); ball((0,0,-.85),.3,'Glow',12,8); finish('Lamp')
# 手すり1m
box((0,0,.95),(1.02,.2,.14),'White',.05); box((0,0,.09),(1.02,.18,.12),'White',.04)
for x in (-.25,.25): lathe([(.05,.14),(.09,.25),(.05,.4),(.1,.6),(.05,.8),(.07,.9)],'Biscuit',8,(x,0,0))
finish('Railing')
# 手すりの柱
box((0,0,.55),(.28,.28,1.1),'White',.05); ball((0,0,1.24),.2,'Pink',12,8); finish('RailPost')
# 波形のクリーム飾り1m（上端が原点、手前-Y）
box((0,0,-.07),(1.01,.12,.14),'Pink',0)
for i in range(3): lathe([(.168,0),(.168,.05),(.12,.09),(0,.09)],'Pink',12,(-1/3+i/3,.05,-.13),(math.pi/2,0,0))
finish('Frill')
cookie((0,0,0),.45,.15); finish('CookieSmall')
# つる草
for i in range(16):
    a=i*2.1; ball((math.cos(a)*.22,math.sin(a)*.18,-.12*i),(.2,.14,.08),'Leaf',6,4,(.6*math.cos(a),.6*math.sin(a),a))
finish('Ivy')
# めん棒
lathe([(0,-1.6),(.1,-1.6),(.13,-1.3),(.08,-1.1),(.3,-1.05),(.32,-.9),(.32,.9),(.3,1.05),(.08,1.1),(.13,1.3),(.1,1.6),(0,1.6)],'Biscuit',14,(0,0,.32),(0,math.pi/2,0)); finish('RollingPin')
# 飴の花
for i in range(6):
    a=i*math.pi/3; ball((math.cos(a)*.17,math.sin(a)*.17,.5),(.13,.13,.06),'Berry',8,5)
ball((0,0,.53),.09,'Cream',8,6); cyl((0,0,0),(0,0,.5),.03,'Leaf',6); ball((.12,0,.2),(.14,.05,.05),'Leaf',6,4); finish('Flower')
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(HERE,'SweetsWorkshopKit.blend'))
os.makedirs(os.path.dirname(OUT),exist_ok=True)
bpy.ops.object.select_all(action='SELECT')
bpy.ops.export_scene.fbx(filepath=os.path.abspath(OUT),use_selection=True,apply_unit_scale=True,apply_scale_options='FBX_SCALE_ALL',axis_forward='-Z',axis_up='Y',bake_space_transform=True,mesh_smooth_type='FACE',use_mesh_modifiers=True)
print('KIT DONE')
