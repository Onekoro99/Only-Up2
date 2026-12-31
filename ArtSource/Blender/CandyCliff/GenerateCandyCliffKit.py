import bpy, math, random, os, json
from mathutils import Vector, noise
random.seed(2710)
base=r'C:/Users/9shun/UnityProjects/Only-Up2'
out=base+'/Assets/GirlsFall/Stages/CandyCliff'
source=base+'/ArtSource/Blender/CandyCliff'
os.makedirs(source,exist_ok=True)
bpy.ops.wm.save_as_mainfile(filepath=source+'/BeforeCandyCliff.blend',copy=True)
if bpy.data.collections.get('GF_CandyCliff_Kit'):raise RuntimeError('Kit already exists; preserve prior work')
col=bpy.data.collections.new('GF_CandyCliff_Kit');bpy.context.scene.collection.children.link(col)
mats={}
def material(key,color,rough):
 m=bpy.data.materials.new('CC_'+key);m.use_nodes=True
 p=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED');p.inputs['Base Color'].default_value=(*color,1);p.inputs['Roughness'].default_value=rough
 mats[key]=m;return m
material('Chocolate',(.23,.08,.042),.32);material('Sponge',(.86,.58,.29),.8)
material('Cream',(1,.92,.82),.38);material('Pink',(.96,.48,.65),.45)
material('Blue',(.40,.75,.86),.4);material('Berry',(.83,.045,.095),.32)
material('Leaf',(.18,.43,.20),.62);material('Cloud',(.99,.90,.92),.85);material('Gold',(.96,.72,.30),.42)
# Shared, seamless 512px texture maps, no Blender-only shading dependency.
for kind in ['Chocolate','Sponge']:
 n=512;h=[];c=[]
 for y in range(n):
  for x in range(n):
   # Periodic trigonometric domain ensures matching tile borders.
   a=2*math.pi*x/n;b=2*math.pi*y/n
   v=noise.noise(Vector((math.cos(a)*11+math.cos(b)*3,math.sin(a)*11+math.sin(b)*3,2.3)))
   micro=noise.noise(Vector((math.cos(a)*39,math.sin(a)*39,math.sin(b)*39)))
   if kind=='Sponge':
    pore=max(0,(v-.27)*2.2);hh=-pore*.5+micro*.045;variation=v*.10+micro*.018-pore*.11
    rgb=(.89+variation,.66+variation,.37+variation*.7)
   else:
    crack=max(0,.055-abs(v))/.055;hh=v*.25-crack*.13+micro*.025;variation=v*.045-crack*.035
    rgb=(.34+variation,.145+variation*.7,.078+variation*.5)
   h.append(hh);c.extend((*[max(0,min(1,t)) for t in rgb],1))
 normals=[]
 for y in range(n):
  for x in range(n):
   dx=h[y*n+(x+1)%n]-h[y*n+(x-1)%n];dy=h[((y+1)%n)*n+x]-h[((y-1)%n)*n+x]
   v=Vector((-dx,-dy,1)).normalized();normals.extend((v.x*.5+.5,v.y*.5+.5,v.z*.5+.5,1))
 for suffix,pixels in [('BaseColor',c),('Normal',normals)]:
  im=bpy.data.images.new('CC_'+kind+'_'+suffix,width=n,height=n,alpha=False)
  if suffix=='Normal':im.colorspace_settings.name='Non-Color'
  im.pixels.foreach_set(pixels);im.filepath_raw=out+'/Textures/'+im.name+'.png';im.file_format='PNG';im.save();im.pack()
  nodes=mats[kind].node_tree.nodes;links=mats[kind].node_tree.links;p=next(nd for nd in nodes if nd.type=='BSDF_PRINCIPLED');nd=nodes.new('ShaderNodeTexImage');nd.image=im
  if suffix=='BaseColor':links.new(nd.outputs['Color'],p.inputs['Base Color'])
  else:
   nm=nodes.new('ShaderNodeNormalMap');nm.inputs['Strength'].default_value=.4;links.new(nd.outputs['Color'],nm.inputs['Color']);links.new(nm.outputs['Normal'],p.inputs['Normal'])
assets=[];parts=[];root=None
def begin(name):
 global root,parts
 root=bpy.data.objects.new(name,None);col.objects.link(root);root.location=((len(assets)%5)*15,(len(assets)//5)*18,0);parts=[];assets.append(root)
def mesh(name,v,f,key,smooth=True):
 me=bpy.data.meshes.new(name);me.from_pydata(v,[],f);me.update();o=bpy.data.objects.new(name,me);col.objects.link(o);o.parent=root;o.data.materials.append(mats[key])
 for p in me.polygons:p.use_smooth=smooth
 uv=me.uv_layers.new(name='UVMap')
 for p in me.polygons:
  axis=max(range(3),key=lambda a:abs(p.normal[a]))
  for li in p.loop_indices:
   co=me.vertices[me.loops[li].vertex_index].co
   uv.data[li].uv=((co.y,co.z) if axis==0 else ((co.x,co.z) if axis==1 else (co.x,co.y)))
 parts.append(o);return o
def column(name,profile,key,n=24,rect=False,irregular=.025,shift=(0,0,0)):
 v=[];f=[]
 for j,(z,rx,ry) in enumerate(profile):
  for i in range(n):
   a=math.tau*i/n;ca=math.cos(a);sa=math.sin(a)
   if rect:ca=math.copysign(abs(ca)**.48,ca);sa=math.copysign(abs(sa)**.48,sa)
   r=1+irregular*(math.sin(a*5+j*.9)+.5*math.sin(a*9-j*.7))
   v.append((shift[0]+ca*rx*r,shift[1]+sa*ry*r,shift[2]+z))
 for j in range(len(profile)-1):
  for i in range(n):f.append((j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i))
 f.extend([tuple(reversed(range(n))),tuple((len(profile)-1)*n+i for i in range(n))])
 return mesh(name,v,f,key)
def sphere(name,center,radii,key,n=12,rings=8):
 v=[];f=[]
 for j in range(rings+1):
  t=math.pi*j/rings
  for i in range(n):
   a=math.tau*i/n;v.append((center[0]+radii[0]*math.sin(t)*math.cos(a),center[1]+radii[1]*math.sin(t)*math.sin(a),center[2]+radii[2]*math.cos(t)))
 for j in range(rings):
  for i in range(n):f.append((j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i))
 return mesh(name,v,f,key)
def drips(rx,ry,z,depth,key='Cream',n=64,rect=False):
 v=[];f=[]
 for j in range(5):
  t=j/4
  for i in range(n):
   a=math.tau*i/n;ca=math.cos(a);sa=math.sin(a)
   if rect:ca=math.copysign(abs(ca)**.48,ca);sa=math.copysign(abs(sa)**.48,sa)
   down=depth*(.24+.76*(.5+.5*math.sin(a*11+.6))**6)
   rr=1+.012*math.sin(math.pi*t);v.append((ca*rx*rr,sa*ry*rr,z-down*t))
 for j in range(4):
  for i in range(n):f.append((j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i))
 mesh('SoftCreamDrips',v,f,key)
def whip(cx,cy,z=.0,s=1):
 v=[];f=[];n=24;nr=12
 for j in range(nr):
  t=j/(nr-1);r=.25*s*(1-t)**.8+.002
  for i in range(n):
   a=math.tau*i/n;rr=r*(1+.19*math.cos(6*a-7*t));v.append((cx+rr*math.cos(a)+.08*s*t*t,cy+rr*math.sin(a),z+.5*s*t))
 for j in range(nr-1):
  for i in range(n):f.append((j*n+i,j*n+(i+1)%n,(j+1)*n+(i+1)%n,(j+1)*n+i))
 mesh('WhipFlutes',v,f,'Cream')
def berry(cx,cy,z=0,s=1):
 prof=[]
 for j in range(14):
  t=j/13;r=.22*s*math.sin(math.pi*(.1+.9*t))**.8;prof.append((z+.5*s*t,r,r))
 column('StrawberrySkin',prof,'Berry',20,False,.014,(cx,cy,0))
 for k in range(5):
  a=math.tau*k/5
  mesh('Calyx',[(cx,cy,z+.46*s),(cx+.07*s*math.cos(a-.5),cy+.07*s*math.sin(a-.5),z+.49*s),(cx+.19*s*math.cos(a),cy+.19*s*math.sin(a),z+.42*s),(cx+.07*s*math.cos(a+.5),cy+.07*s*math.sin(a+.5),z+.49*s)],[(0,1,2),(0,2,3)],'Leaf')
 for row in range(1,5):
  t=row/6;r=.22*s*math.sin(math.pi*(.1+.9*t))**.8
  for i in range(8):
   a=math.tau*(i+.5*(row%2))/8;sphere('Seed',(cx+(r+.001)*math.cos(a),cy+(r+.001)*math.sin(a),z+.5*s*t),(.008*s,.008*s,.014*s),'Gold',4,3)
def finish(collision=None):
 bpy.ops.object.select_all(action='DESELECT')
 for o in parts:o.select_set(True)
 bpy.context.view_layer.objects.active=parts[0];bpy.ops.object.join();hi=bpy.context.object;hi.name=root.name+'_LOD0'
 bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.remove_doubles(threshold=.00001);bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.object.mode_set(mode='OBJECT')
 lo=hi.copy();lo.data=hi.data.copy();col.objects.link(lo);lo.name=root.name+'_LOD1';bpy.context.view_layer.objects.active=lo;hi.select_set(False);lo.select_set(True);m=lo.modifiers.new('DistanceDecimation','DECIMATE');m.ratio=.42;bpy.ops.object.modifier_apply(modifier=m.name);lo.hide_set(True)
 if collision:
  # Flat 16-sided landing prism, collider independent from icing and toppings.
  radius,depth,rect=collision
  old=list(parts);parts.clear();c=column(root.name+'_COL',[(-depth,radius,radius),(0,radius,radius)],'Chocolate',16,rect,0);c.name=root.name+'_COL';c.hide_render=True;c.hide_set(True)
 return hi
for variant in range(3):
 begin('ChocolateRock_'+chr(65+variant))
 profile=[(z,5*(.97+.025*math.sin(j*2+variant)),7*(.96+.025*math.cos(j*3+variant))) for j,z in enumerate([0,.15,1.8,3.5,5.5,7.7,9.8,10])]
 column('RoundedFracturedChocolate',profile,'Chocolate',24,True,.04);finish()
begin('SpongeLayer');column('BakedSpongeStratum',[(0,5,7),(.08,5.1,7.1),(1.8,5.1,7.1),(2,5,7)],'Sponge',32,True,.025);finish()
begin('CreamLayer');column('CreamCap',[(0,5,7),(.15,5.2,7.2),(.38,5.1,7.1)],'Cream',40,True,.008);drips(5.15,7.15,.23,1.0,n=80,rect=True);finish()
begin('ChocolateLedge');column('RockLedge',[(-.55,.9,.9),(-.44,1,1),(-.08,1.02,1.02),(0,.98,.98)],'Chocolate',24,True,.02);finish((.93,.5,True))
begin('CakePlatform');column('LowerSponge',[(-.50,.98,.98),(-.46,1,1),(-.28,1,1)],'Sponge',32,False,.012);column('BerryFilling',[(-.28,.99,.99),(-.24,1,1),(-.20,.99,.99)],'Pink',32,False,.006);column('UpperSponge',[(-.20,1,1),(-.05,1,1)],'Sponge',32,False,.01);column('Icing',[(-.06,1,1),(0,1.03,1.03)],'Cream',40,False,.005);drips(1.015,1.015,-.025,.18);whip(.75,.38,0,.35);berry(-.71,.43,0,.45);finish((.96,.50,False))
begin('CookiePlatform');column('BakedCookie',[(-.24,.93,.93),(-.19,1,1),(-.04,1.02,1.02),(0,.99,.99)],'Sponge',32,False,.02)
for i in range(10):
 a=i*2.4;r=.25+.55*((i*7)%11)/11;sphere('ChocolateChip',(math.cos(a)*r,math.sin(a)*r,-.012),(.06,.07,.028),'Chocolate',6,4)
finish((.96,.24,False))
begin('MacaronPlatform');column('LowerShell',[(-.42,.86,.86),(-.38,.97,.97),(-.25,1,1),(-.22,.95,.95)],'Pink',32,False,.015);column('VanillaFilling',[(-.24,.94,.94),(-.16,.98,.98),(-.13,.94,.94)],'Cream',32,False,.015);column('UpperShell',[(-.15,.95,.95),(-.10,1,1),(-.03,.98,.98),(0,.92,.92)],'Blue',32,False,.01);finish((.92,.40,False))
begin('WhippedCream');whip(0,0,0,1);finish()
begin('Strawberry');berry(0,0,0,1);finish()
begin('CandyTree');column('CandyStick',[(0,.055,.055),(2,.055,.055)],'Cream',12,False,0)
sphere('CandyDisk',(0,0,2),(.47,.15,.47),'Pink',20,12)
# Raised spiral on the front face.
v=[];f=[]
for j in range(90):
 t=j/89;a=t*math.pi*5;r=.04+.34*t;cx=r*math.cos(a);cz=2+r*math.sin(a)
 for k in range(6):
  b=math.tau*k/6;v.append((cx+.024*math.cos(b),-.15+.024*math.sin(b),cz))
for j in range(89):
 for k in range(6):f.append((j*6+k,j*6+(k+1)%6,(j+1)*6+(k+1)%6,(j+1)*6+k))
mesh('CandySpiral',v,f,'Cream');finish()
begin('CloudCluster')
for i in range(7):
 a=i*2.4;r=1.5 if i else 0;sphere('SoftCloud',(math.cos(a)*r,math.sin(a)*r*.6,math.sin(i*2)*.2),(1.5,1.15,.8+random.random()*.4),'Cloud',16,10)
finish()
begin('FloatingIsland');column('TaperedChocolateIsland',[(-8,.25,.25),(-6,1.8,1.8),(-3,3.7,3.7),(-.4,5,5),(0,5,5)],'Chocolate',32,False,.055);column('IslandSponge',[(-.5,5,5),(.5,5,5)],'Sponge',32,False,.015);column('IslandCream',[(.5,5,5),(.7,5.1,5.1)],'Cream',40,False,.008);drips(5.05,5.05,.6,1.5);finish()
begin('RainbowBridge')
keys=['Pink','Gold','Cream','Leaf','Blue'];n=48
for k,key in enumerate(keys):
 v=[];f=[]
 for j in range(n):
  t=j/(n-1);x=(t-.5)*30;z=math.sin(math.pi*t)*8
  for i in range(6):
   a=math.tau*i/6;v.append((x,(k-2)*.23+.10*math.cos(a),z+.10*math.sin(a)))
 for j in range(n-1):
  for i in range(6):f.append((j*6+i,j*6+(i+1)%6,(j+1)*6+(i+1)%6,(j+1)*6+i))
 mesh('Rainbow_'+key,v,f,key)
finish()
begin('SugarCastle')
column('CastleKeep',[(0,2.4,1.6),(.18,2.5,1.7),(4,2.5,1.7)],'Cream',24,True,.005)
for i,(x,y,h) in enumerate([(-3,-1.8,6),(3,-1.8,6),(-3,1.8,7),(3,1.8,7),(0,0,10)]):
 column('PastelTower',[(0,.7,.7),(h,.7,.7)],'Pink' if i%2 else 'Blue',16,False,.006,(x,y,0))
 column('CreamCrown',[(h,.9,.9),(h+.3,1,1),(h+2.3,.03,.03)],'Cream',20,False,.008,(x,y,0))
 column('GoldFlagpole',[(h+2.2,.025,.025),(h+3.2,.025,.025)],'Gold',8,False,0,(x,y,0))
 mesh('Flag',[(x,y,h+3.2),(x+.8,y,h+2.95),(x,y,h+2.75)],[(0,1,2),(2,1,0)],'Pink',False)
 for j in range(3):
  sphere('SugarWindow',(x,y-.705,h*(.3+j*.22)),(.16,.04,.27),'Gold',8,6)
column('ChocolateDoor',[(0,.5,.12),(1.5,.5,.12),(1.8,.1,.12)],'Chocolate',12,False,0,(0,-1.71,0));finish()
# Export entire reusable kit, roots retain their gallery positions; Unity importer normalizes each module.
bpy.ops.object.select_all(action='DESELECT')
for r in assets:
 r.select_set(True)
 for o in r.children:o.hide_set(False);o.select_set(True)
bpy.ops.export_scene.fbx(filepath=out+'/Models/CandyCliffKit.fbx',use_selection=True,object_types={'MESH','EMPTY'},global_scale=1,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False,path_mode='STRIP',use_mesh_modifiers=True)
stats=[]
for r in assets:
 rec={'name':r.name}
 for o in r.children:
  o.data.calc_loop_triangles();rec[o.name.rsplit('_',1)[-1]]=len(o.data.loop_triangles)
  if o.name.endswith('_LOD1') or o.name.endswith('_COL'):o.hide_set(True)
 stats.append(rec)
bpy.ops.wm.save_as_mainfile(filepath=source+'/CandyCliffKit.blend',copy=True)
with open(source+'/MeshBudget.json','w',encoding='utf-8') as f:json.dump(stats,f,indent=2)
print(json.dumps({'modules':stats,'fbx':out+'/Models/CandyCliffKit.fbx','textures':4,'resolution':512,'existing_objects_preserved':True}))
