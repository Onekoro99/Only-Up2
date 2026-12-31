import bpy, math, json, pathlib
from mathutils import Vector
root=pathlib.Path('C:/Users/9shun/UnityProjects/Only-Up2/ArtSource/ChocolateBridgePilot_20261206');root.mkdir(parents=True,exist_ok=True)
if 'GF_ChocolateBridge_20261206' in bpy.data.scenes:raise RuntimeError('Art scene already exists; do not overwrite')
bpy.ops.wm.save_as_mainfile(filepath=str(root/'BeforeBridgeArt.blend'),copy=True)
scene=bpy.data.scenes.new('GF_ChocolateBridge_20261206');bpy.context.window.scene=scene
collection=bpy.data.collections.new('ChocolateBridge_Modules');scene.collection.children.link(collection)
mats={}
for name,color,rough in [('Milk',(.29,.105,.042,1),.27),('Dark',(.10,.026,.012,1),.30),('White',(.94,.79,.56,1),.30),('Cream',(1,.93,.79,1),.43),('Pink',(.96,.19,.39,1),.19),('Cherry',(.65,.018,.036,1),.20),('Mint',(.20,.60,.45,1),.28),('Gold',(.64,.35,.10,1),.28),('Amber',(1,.47,.085,1),.23)]:
 m=bpy.data.materials.new('CB_'+name);m.diffuse_color=color;m.use_nodes=True;p=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED');p.inputs['Base Color'].default_value=color;p.inputs['Roughness'].default_value=rough
 if name=='Amber':p.inputs['Emission'].default_value=(1,.25,.025,1);p.inputs['Emission Strength'].default_value=2.0
 mats[name]=m
groups={};active=[]
def track(o,mat):
 for c in list(o.users_collection):c.objects.unlink(o)
 collection.objects.link(o);o.data.materials.append(mats[mat]);active.append(o)
 return o
def bevel(o,r=.04):
 bpy.context.view_layer.objects.active=o;o.select_set(True);mod=o.modifiers.new('Soft confectionery bevel','BEVEL');mod.width=r;mod.segments=3;bpy.ops.object.modifier_apply(modifier=mod.name)
 for p in o.data.polygons:p.use_smooth=True
 mod=o.modifiers.new('Weighted corner normals','WEIGHTED_NORMAL');mod.keep_sharp=True;bpy.ops.object.modifier_apply(modifier=mod.name);o.select_set(False)
 return o
def box(name,loc,size,mat,r=.04):
 bpy.ops.mesh.primitive_cube_add(size=1,location=loc);o=bpy.context.object;o.name=name;o.dimensions=size;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);track(o,mat);return bevel(o,r)
def sphere(name,loc,scale,mat):
 bpy.ops.mesh.primitive_uv_sphere_add(segments=20,ring_count=12,location=loc);o=bpy.context.object;o.name=name;o.scale=scale;bpy.ops.object.transform_apply(location=False,rotation=False,scale=True);track(o,mat)
 for p in o.data.polygons:p.use_smooth=True
 return o
def tube(name,pts,r,mat,sides=8):
 c=bpy.data.curves.new(name,'CURVE');c.dimensions='3D';c.resolution_u=1;c.bevel_depth=r;c.bevel_resolution=2;c.resolution_u=2
 spl=c.splines.new('POLY');spl.points.add(len(pts)-1)
 for p,v in zip(spl.points,pts):p.co=(*v,1)
 o=bpy.data.objects.new(name,c);collection.objects.link(o);c.materials.append(mats[mat]);active.append(o);return o
def lathe(name,profile,mat,n=24,flutes=0):
 verts=[];faces=[]
 for z,r in profile:
  for j in range(n):
   a=j*2*math.pi/n;rr=r*(1+flutes*math.cos(a*8));verts.append((rr*math.cos(a),rr*math.sin(a),z))
 for i in range(len(profile)-1):
  for j in range(n):a=i*n+j;b=i*n+(j+1)%n;faces.append((a,b,b+n,a+n))
 faces.extend([tuple(range(n-1,-1,-1)),tuple((len(profile)-1)*n+j for j in range(n))]);me=bpy.data.meshes.new(name);me.from_pydata(verts,[],faces);me.update();o=bpy.data.objects.new(name,me);collection.objects.link(o);o.data.materials.append(mats[mat]);active.append(o)
 for p in me.polygons:p.use_smooth=True
 return o
def whip(z,size=1):
 n=32;verts=[];faces=[]
 for i in range(13):
  t=i/12;rr=.34*(1-t)**.72;cx=.09*t*t;cy=.055*math.sin(t*3)
  for j in range(n):a=2*math.pi*j/n;rad=rr*(1+.16*math.cos(6*a-9*t));verts.append((size*(cx+rad*math.cos(a)),size*(cy+rad*math.sin(a)),z+size*.63*t))
 for i in range(12):
  for j in range(n):a=i*n+j;b=i*n+(j+1)%n;faces.append((a,b,b+n,a+n))
 faces.append(tuple(range(n-1,-1,-1)));me=bpy.data.meshes.new('Piped_cream');me.from_pydata(verts,[],faces);me.update();o=bpy.data.objects.new('Piped_cream',me);collection.objects.link(o);o.data.materials.append(mats['Cream']);active.append(o)
 for p in me.polygons:p.use_smooth=True
def finish(name):
 global active
 bpy.ops.object.select_all(action='DESELECT')
 for o in active:
  o.select_set(True);bpy.context.view_layer.objects.active=o
 bpy.ops.object.convert(target='MESH');bpy.ops.object.join();o=bpy.context.object;o.name=name
 bpy.context.scene.cursor.location=(0,0,0);bpy.ops.object.origin_set(type='ORIGIN_CURSOR');groups[name]=o;active=[]
 # Keep real asset geometry at its origin; display spacing is applied only after export.
 return o
# Slab: top is exactly zero, shallow modeled grooves do not change gameplay collision.
box('Thick chocolate base',(0,0,-.37),(3.6,.985,.60),'Milk',.065)
for i in range(3):
 for j in range(2):box('Rounded chocolate square',((i-1)*1.18,(j-.5)*.475,-.040),(1.13,.438,.080),'Milk',.035)
for side in [-1,1]:tube('Ivory side inlay',[(side*1.795,y,-.24) for y in [-.47,-.25,0,.25,.47]],.018,'White')
finish('DeckSlab')
# Richly turned main tower, piped cream and cherry.
lathe('Turned fluted chocolate pier',[(0,.34),(.09,.43),(.18,.43),(.24,.34),(.38,.26),(3.35,.25),(3.48,.34),(3.58,.36),(3.72,.27)],'Milk',32,.045)
for z in [.18,.35,3.40,3.57]:tube('Raised collar',[(.325*math.cos(a*math.pi/24),.325*math.sin(a*math.pi/24),z) for a in range(49)],.035,'Dark')
tube('Spiral white chocolate',[(.273*math.cos(t*8*math.pi),.273*math.sin(t*8*math.pi),.42+t*2.90) for t in [i/180 for i in range(181)]],.045,'White')
whip(3.64,1.15);sphere('Glazed cherry',(.09,0,4.39),(.18,.18,.17),'Cherry');tube('Cherry stem',[(.09,0,4.53),(.11,0,4.65),(.18,.01,4.69)],.016,'Dark')
whip(.03,.85);finish('MajorPost')
lathe('Small carved pier',[(0,.20),(.10,.25),(.18,.17),(1.16,.14),(1.27,.22),(1.36,.20)],'Milk',24,.04)
tube('Small ivory twist',[(.16*math.cos(t*4*math.pi),.16*math.sin(t*4*math.pi),.2+t*.94) for t in [i/80 for i in range(81)]],.028,'White');whip(1.32,.55);finish('MinorPost')
whip(0,1);finish('WhippedCream')
sphere('Cherry',(0,0,.17),(.18,.18,.17),'Cherry');tube('Stem',[(0,0,.32),(.02,0,.45),(.08,0,.49)],.014,'Dark');finish('Cherry')
# Thick beveled heart candy, face towards Blender -Y / Unity -Z.
outline=[]
for i in range(48):
 a=2*math.pi*i/48;outline.append((16*math.sin(a)**3/32, (13*math.cos(a)-5*math.cos(2*a)-2*math.cos(3*a)-math.cos(4*a)+2)/32))
verts=[]
for y,s in [(-.075,.87),(-.045,1),(.045,1),(.075,.87)]:verts.extend([(x*s,y,z*s) for x,z in outline])
faces=[]
for k in range(3):
 for j in range(48):faces.append((k*48+j,k*48+(j+1)%48,(k+1)*48+(j+1)%48,(k+1)*48+j))
for ring,y in [(0,-.075),(3,.075)]:
 idx=len(verts);verts.append((0,y,0))
 for j in range(48):faces.append((idx,ring*48+j,ring*48+(j+1)%48) if ring==3 else (idx,ring*48+(j+1)%48,ring*48+j))
me=bpy.data.meshes.new('Heart candy');me.from_pydata(verts,[],faces);me.update();o=bpy.data.objects.new('Heart candy',me);collection.objects.link(o);o.data.materials.append(mats['Pink']);active.append(o)
for p in me.polygons:p.use_smooth=True
tube('Cream piped heart edge',[(x*.88,-.084,z*.88) for x,z in outline+[outline[0]]],.015,'White');finish('HeartCandy')
# Lantern with a real frame, flared cap, chain and inset luminous panels.
box('Amber candy window',(0,0,-.45),(.31,.31,.36),'Amber',.035)
for x in [-.19,.19]:
 for y in [-.19,.19]:box('Chocolate frame',(x,y,-.45),(.035,.035,.46),'Dark',.012)
for z in [-.68,-.23]:box('Beveled lantern rim',(0,0,z),(.46,.46,.08),'Milk',.035)
hat=lathe('Mint lantern crown',[(-.23,.25),(-.14,.18),(-.08,.11)],'Mint',8);sphere('Gold suspension eye',(0,0,-.05),(.065,.065,.065),'Gold')
tube('Chocolate hanger',[(0,0,0),(0,0,.19),(.04,0,.25),(.12,0,.25)],.025,'Dark');finish('CandyLantern')
# One metre of braided rope; sections repeat with exactly matching phase.
for j,mat in enumerate(['Milk','Milk','White']):
 tube('Braided chocolate strand',[(.055*math.cos(6*math.pi*t+2*math.pi*j/3),t,.055*math.sin(6*math.pi*t+2*math.pi*j/3)) for t in [i/72 for i in range(73)]],.038,mat)
finish('BraidedRope')
tube('Piped cream scallop',[(0,t,-.12-.20*math.sin(math.pi*t)) for t in [i/32 for i in range(33)]],.065,'Cream')
for t in [.22,.5,.78]:sphere('Soft cream drip',(0,t,-.17-.19*math.sin(math.pi*t)),(.055,.065,.11),'Cream')
finish('CreamSwag')
box('Chocolate connection shoe',(0,0,-.14),(.55,.65,.28),'Dark',.07)
for x in [-.16,.16]:sphere('Ivory candy rivet',(x,-.335,-.12),(.055,.025,.055),'White')
finish('ConnectionShoe')
# Triangulated JSON avoids exporter version/axis ambiguity. Unity swaps Y/Z and reverses winding.
data={'materials':[],'meshes':[]}
for name,m in mats.items():
 p=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED');data['materials'].append(dict(name='CB_'+name,color=list(p.inputs['Base Color'].default_value),roughness=p.inputs['Roughness'].default_value,emission=2 if name=='Amber' else 0))
for name,o in groups.items():
 mesh=o.data;mesh.calc_loop_triangles();vs=[list(o.matrix_world@v.co) for v in mesh.vertices];tri=[dict(indices=list(t.vertices),material=mesh.materials[t.material_index].name) for t in mesh.loop_triangles];data['meshes'].append(dict(name=name,vertices=vs,triangles=tri))
(root/'ChocolateBridgeMeshes.json').write_text(json.dumps(data,separators=(',',':')),encoding='utf-8')
for i,o in enumerate(groups.values()):o.location=(i%4*5,i//4*6,0)
scene.world=bpy.data.worlds.new('CandyBridgePreviewWorld');scene.world.use_nodes=True;bg=next(n for n in scene.world.node_tree.nodes if n.type=='BACKGROUND');bg.inputs[0].default_value=(.28,.20,.32,1);bg.inputs[1].default_value=.8
bpy.ops.wm.save_as_mainfile(filepath=str(root/'ChocolateBridge_Modules.blend'),copy=True)
print(json.dumps({'assets':list(groups),'triangles':{n:len(o.data.loop_triangles) for n,o in groups.items()},'file':str(root/'ChocolateBridgeMeshes.json')}))
