
import bpy, math, os, json, bmesh
from mathutils import Vector
base=r'C:/Users/9shun/UnityProjects/Only-Up2'
src=base+'/ArtSource/Blender/CandyDreamWorld_Connected'
out=base+'/Assets/GirlsFall/Stages/CandyDreamWorld/Connected/Models'
os.makedirs(src,exist_ok=True);os.makedirs(out,exist_ok=True)
col=bpy.data.collections.get('DW_ConnectedLand')
if col:
 for o in list(col.objects):bpy.data.objects.remove(o,do_unlink=True)
 bpy.data.collections.remove(col)
bpy.ops.wm.save_as_mainfile(filepath=src+'/BeforeConnectedLayout.blend',copy=True)
col=bpy.data.collections.new('DW_ConnectedLand');bpy.context.scene.collection.children.link(col)
colors={'Chocolate':(.32,.13,.085,1),'Sponge':(.88,.62,.34,1),'Cream':(1,.94,.84,1),'Pink':(.97,.67,.78,1),'Blue':(.62,.82,.91,1)}
mats={}
for key,color in colors.items():
 m=bpy.data.materials.new('CL_'+key);m.use_nodes=True
 p=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
 p.inputs['Base Color'].default_value=color;p.inputs['Roughness'].default_value=.55
 mats[key]=m
roots=[];budget=[]
def mesh(name,v,f,keys):
 me=bpy.data.meshes.new(name);me.from_pydata(v,[],f);me.update()
 o=bpy.data.objects.new(name,me);col.objects.link(o)
 for key in colors:me.materials.append(mats[key])
 lookup=list(colors)
 for p,key in zip(me.polygons,keys):p.material_index=lookup.index(key);p.use_smooth=True
 bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(me);bm.free();me.update()
 uv=me.uv_layers.new(name='UVMap')
 for p in me.polygons:
  ax=max(range(3),key=lambda k:abs(p.normal[k]))
  for li in p.loop_indices:
   c=me.vertices[me.loops[li].vertex_index].co
   uv.data[li].uv=(c.y/20,c.z/20) if ax==0 else ((c.x/20,c.z/20) if ax==1 else (c.x/20,c.y/20))
 roots.append(o);me.calc_loop_triangles();budget.append({'name':name,'triangles':len(me.loop_triangles)})
 return o
nodes=[(-230,-230,20,70,70),(-185,-50,80,90,105),(-80,135,115,105,105),(95,95,140,100,100),(155,-75,160,88,100),(245,-15,185,80,90),(230,125,215,85,90),(100,225,240,100,80),(-70,225,240,105,85)]
bridges=[
 {'id':'B1','center':[-205,-135],'direction':[1,.08],'length':46,'depth':26,'width':5},
 {'id':'B2','center':[5,115],'direction':[1,-.23],'length':52,'depth':44,'width':4.5},
 {'id':'B3','center':[130,15],'direction':[.35,-1],'length':48,'depth':50,'width':4},
 {'id':'B4','center':[20,225],'direction':[-1,0],'length':50,'depth':62,'width':4}]
for b in bridges:
 d=Vector(b['direction']).normalized();b['direction']=list(d)
def smooth(t):t=max(0,min(1,t));return t*t*(3-2*t)
def raw_h(x,y):
 h=7+2*math.sin(x*.018)*math.cos(y*.015)
 for cx,cy,peak,rx,ry in nodes:
  r=math.sqrt(((x-cx)/rx)**2+((y-cy)/ry)**2)
  h=max(h,8+(peak-8)*(1-smooth((r-.24)/1.05)))
 # broad connected shoulders along the landscape route
 for i in range(len(nodes)-1):
  a=Vector(nodes[i][:2]);bb=Vector(nodes[i+1][:2]);p=Vector((x,y))
  t=max(0,min(1,(p-a).dot(bb-a)/(bb-a).length_squared))
  d=(p-(a+(bb-a)*t)).length
  peak=(nodes[i][2]*(1-t)+nodes[i+1][2]*t)-24
  h=max(h,8+(max(15,peak)-8)*(1-smooth(d/83)))
 # side ridge connects mountains, offering room for a later safer detour
 a=Vector((-80,135));bb=Vector((155,-75));p=Vector((x,y));t=max(0,min(1,(p-a).dot(bb-a)/(bb-a).length_squared));d=(p-(a+(bb-a)*t)).length
 h=max(h,8+(70+35*t)*(1-smooth(d/70)))
 edge=min(300-abs(x),300-abs(y))
 h=max(h,8+36*(1-smooth(edge/32)))
 return h
def height(x,y):
 h=raw_h(x,y)
 for b in bridges:
  dx=x-b['center'][0];dy=y-b['center'][1];ux,uy=b['direction'];u=dx*ux+dy*uy;v=-dx*uy+dy*ux
  cut=b['depth']*math.exp(-(u/(b['length']*.30))**6-(v/40)**6) if abs(u)<100 and abs(v)<130 else 0
  h-=cut
 return max(3,h)
# one watertight terrain, every playable horizontal position has a surface below
n=150;step=600/n;v=[];f=[];keys=[]
for j in range(n+1):
 for i in range(n+1):
  x=-300+i*step;y=-300+j*step;v.append((x,y,height(x,y)))
for j in range(n):
 for i in range(n):
  a=j*(n+1)+i
  f.append((a,a+1,a+n+2,a+n+1))
  h=sum(v[k][2] for k in f[-1])/4
  # elevation bands read as layered cake, while the top remains readable
  variation=max(v[k][2] for k in f[-1])-min(v[k][2] for k in f[-1])
  key='Cream' if variation<3.8 else 'Sponge'
  if h>170 and variation<3.8:key='Pink'
  if h<16:key='Sponge'
  keys.append(key)
# perimeter, side layers, full underside
edge=list(range(n+1))+[j*(n+1)+n for j in range(1,n+1)]+[n*(n+1)+i for i in range(n-1,-1,-1)]+[j*(n+1) for j in range(n-1,0,-1)]
prev=edge
for z,key in [(0,'Sponge'),(-6,'Cream'),(-23,'Chocolate')]:
 ring=[]
 for k in edge:
  x,y,_=v[k];ring.append(len(v));v.append((x,y,z))
 for i in range(len(edge)):f.append((prev[i],ring[i],ring[(i+1)%len(edge)],prev[(i+1)%len(edge)]));keys.append(key)
 prev=ring
center=len(v);v.append((0,0,-23))
for i in range(len(prev)):f.append((center,prev[(i+1)%len(prev)],prev[i]));keys.append('Chocolate')
mesh('ConnectedCandyLand',v,f,keys)
# build suspension bridges with visible deck, two sagging hand ropes, hangers
def box(v,f,keys,center,side,forward,w,l,thick,key):
 c=Vector(center);s=Vector(side)*w/2;t=Vector(forward)*l/2;z=Vector((0,0,thick/2));a=len(v)
 v.extend([tuple(c-s-t-z),tuple(c+s-t-z),tuple(c+s+t-z),tuple(c-s+t-z),tuple(c-s-t+z),tuple(c+s-t+z),tuple(c+s+t+z),tuple(c-s+t+z)])
 for face in [(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]:f.append(tuple(a+i for i in face));keys.append(key)
def tube(v,f,keys,a,b,r,key,ns=6):
 a=Vector(a);b=Vector(b);axis=(b-a).normalized();helper=Vector((0,0,1)) if abs(axis.z)<.9 else Vector((1,0,0));u=axis.cross(helper).normalized()*r;w=axis.cross(u).normalized()*r;start=len(v)
 for p in [a,b]:
  for j in range(ns):v.append(tuple(p+u*math.cos(j*math.tau/ns)+w*math.sin(j*math.tau/ns)))
 for j in range(ns):f.append((start+j,start+(j+1)%ns,start+ns+(j+1)%ns,start+ns+j));keys.append(key)
 f.append(tuple(start+j for j in reversed(range(ns))));keys.append(key);f.append(tuple(start+ns+j for j in range(ns)));keys.append(key)
for b in bridges:
 v=[];f=[];keys=[];ux,uy=b['direction'];L=b['length'];cx,cy=b['center'];w=b['width']
 start=Vector((cx-ux*L/2,cy-uy*L/2,0));end=Vector((cx+ux*L/2,cy+uy*L/2,0))
 start.z=height(start.x,start.y)+.65;end.z=height(end.x,end.y)+.65
 side=Vector((-uy,ux,0));forward=Vector((ux,uy,0))
 def pt(t):return start.lerp(end,t)+Vector((0,0,-3.0*4*t*(1-t)))
 segments=math.ceil(L/1.1)
 for j in range(segments):
  a=pt(j/segments);bb=pt((j+1)/segments);mid=(a+bb)/2
  box(v,f,keys,mid,side,(bb-a).normalized(),w,(bb-a).length*.97,.25,'Sponge')
 for sign in [-1,1]:
  prev=None
  for j in range(segments+1):
   t=j/segments;p=pt(t)+side*(w*.51*sign);rail=p+Vector((0,0,1.35))
   if prev is not None:tube(v,f,keys,prev,rail,.11,'Chocolate')
   if j%3==0:tube(v,f,keys,p,rail,.055,'Cream')
   prev=rail
  for t in [0,1]:
   p=pt(t)+side*(w*.57*sign)
   tube(v,f,keys,p-Vector((0,0,.5)),p+Vector((0,0,2.1)),.25,'Chocolate',8)
 mesh('Suspension_'+b['id'],v,f,keys)
 b['endpoints']=[list(start),list(end)];b['center_height']=pt(.5).z
# export only new geometry, keep previous kit and user scene untouched
bpy.ops.object.select_all(action='DESELECT')
for o in roots:o.select_set(True)
bpy.context.view_layer.update()
bpy.ops.export_scene.fbx(filepath=out+'/ConnectedCandyLand_LandRevision.fbx',use_selection=True,object_types={'MESH'},global_scale=1,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False,path_mode='STRIP')
metadata={'nodes':nodes,'bridges':bridges,'terrain_extent':[-300,300],'bottom':-23,'grid_spacing':step,'budget':budget,'start':[ -240,height(-240,-240)+.1,-240],'castle':[-70,height(-70,225),225]}
with open(src+'/LayoutMetadata.json','w',encoding='utf-8') as fp:json.dump(metadata,fp,indent=2)
bpy.ops.wm.save_as_mainfile(filepath=src+'/ConnectedCandyLand_Blockout.blend',copy=True)
print(json.dumps(metadata))
