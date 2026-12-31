
import bpy, math, json, os, bmesh
from mathutils import Vector
base=r'C:/Users/9shun/UnityProjects/Only-Up2'
src=base+'/ArtSource/Blender/CandyDreamWorld_Routes';out=base+'/Assets/GirlsFall/Stages/CandyDreamWorld/Routes/Models'
os.makedirs(src,exist_ok=True);os.makedirs(out,exist_ok=True)
source=open(base+'/ArtSource/Blender/CandyDreamWorld_Connected/GenerateConnectedLand.py',encoding='utf-8').read()
exec(source[source.index('\nnodes=')+1:source.index('# one watertight')])
metadata=json.load(open(base+'/ArtSource/Blender/CandyDreamWorld_Connected/LayoutMetadata.json',encoding='utf-8'))
col=bpy.data.collections.get('DW_RouteStage')
if col:
 for o in list(col.objects):bpy.data.objects.remove(o,do_unlink=True)
 bpy.data.collections.remove(col)
col=bpy.data.collections.new('DW_RouteStage');bpy.context.scene.collection.children.link(col)
colors={'Chocolate':(.32,.13,.085,1),'Sponge':(.88,.62,.34,1),'Cream':(1,.94,.84,1),'Pink':(.97,.67,.78,1),'Blue':(.62,.82,.91,1)}
mats={}
for key,color in colors.items():
 m=bpy.data.materials.get('RT_'+key) or bpy.data.materials.new('RT_'+key);m.use_nodes=True
 p=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED');p.inputs['Base Color'].default_value=color;p.inputs['Roughness'].default_value=.55;mats[key]=m
roots=[];budget=[]
def mesh(name,v,f,keys,smooth_faces=False):
 me=bpy.data.meshes.new(name);me.from_pydata(v,[],f);me.update();o=bpy.data.objects.new(name,me);col.objects.link(o)
 for key in colors:me.materials.append(mats[key])
 lookup=list(colors)
 for p,key in zip(me.polygons,keys):p.material_index=lookup.index(key);p.use_smooth=smooth_faces
 bm=bmesh.new();bm.from_mesh(me);bmesh.ops.recalc_face_normals(bm,faces=bm.faces);bm.to_mesh(me);bm.free();me.update()
 uv=me.uv_layers.new(name='UVMap')
 for p in me.polygons:
  axis=max(range(3),key=lambda k:abs(p.normal[k]))
  for li in p.loop_indices:
   c=me.vertices[me.loops[li].vertex_index].co
   uv.data[li].uv=(c.y/6,c.z/6) if axis==0 else ((c.x/6,c.z/6) if axis==1 else (c.x/6,c.y/6))
 roots.append(o);me.calc_loop_triangles();budget.append({'name':name,'triangles':len(me.loop_triangles)})
 return o
def end(b,i):
 x,y,h=b['endpoints'][i];return (x,y,h+.125)
B={b['id']:b for b in metadata['bridges']}
sections=[]
def road(id,points,width=3.4,branch=False):
 # Chaikin rounds sharp zigzags without moving bridge endpoints.
 ps=[Vector(p) for p in points]
 for iteration in range(2):
  q=[ps[0]]
  for a,b in zip(ps,ps[1:]):q.extend([a.lerp(b,.25),a.lerp(b,.75)])
  q.append(ps[-1]);ps=q
 dense=[ps[0]]
 for a,b in zip(ps,ps[1:]):
  for j in range(1,max(1,math.ceil((Vector(b[:2])-Vector(a[:2])).length/1.6))+1):
   n=max(1,math.ceil((Vector(b[:2])-Vector(a[:2])).length/1.6));dense.append(a.lerp(b,j/n))
 sections.append({'id':id,'kind':'road','width':width,'branch':branch,'points':[tuple(p) for p in dense]})
def jump(id,start,direction,count,step,diameter,kind,depth):
 d=Vector(direction).normalized();points=[(start[0]+d.x*step*i,start[1]+d.y*step*i,start[2]) for i in range(count)]
 sections.append({'id':id,'kind':'jump','width':diameter,'branch':False,'points':points,'pad':kind,'step':step,'depth':depth})
def bridge(id):
 b=B[id];a=Vector(end(b,0));bb=Vector(end(b,1));ps=[]
 for i in range(math.ceil(b['length'])+1):
  t=i/math.ceil(b['length']);p=a.lerp(bb,t);p.z-=12*t*(1-t);ps.append(tuple(p))
 sections.append({'id':id,'kind':'bridge','width':b['width'],'branch':False,'points':ps})
road('01_Start',[(-240,-240,20),(-240,-235,20)],4)
jump('02_CookiePractice',(-240,-235,20),(0,1),7,3.5,2.6,'CookieStep',3.5)
road('03_ToBridge',[(-240,-214,20),(-247,-184,22),(-245,-165,23),(-238,-149,end(B['B1'],0)[2]),end(B['B1'],0)],3.8)
bridge('B1')
road('04_CliffSwitchbacks',[end(B['B1'],1),(-162,-115,44),(-195,-95,53),(-160,-75,62),(-192,-55,71),(-185,-35,80)],3.4)
road('05_ToCakeRidge',[(-185,-35,80),(-195,5,79),(-155,28,83),(-135,65,91),(-112,95,104),(-95,113,113),(-90,130,115)],3.4)
road('06_RidgeTerrace',[(-90,130,115),(-90,135,115)],3.6)
jump('07_MacaronTraverse',(-90,135,115),(1,0),8,3.6,2.4,'MacaronStep',8)
road('08_ToBridge',[(-64.8,135,115),(-52,132,105),(-42,132,end(B['B2'],0)[2]),(-33,126,end(B['B2'],0)[2]),end(B['B2'],0)],3.2)
bridge('B2')
road('09_CakeSwitchback',[end(B['B2'],1),(45,92,112),(65,75,122),(78,73,128),(96,80,138),(95,100,140),(116,85,139),(140,65,130),(130,51,end(B['B3'],0)[2]),end(B['B3'],0)],3)
bridge('B3')
road('10_CreamCliff',[end(B['B3'],1),(152,-25,134),(139,-42,143),(163,-58,152),(157.7,-69.5,160),(155,-75,160)],3)
road('11_EastRidge',[(155,-75,160),(185,-88,162),(215,-65,170),(230,-40,181),(245,-15,185)],3)
road('12_HighPass',[(245,-15,185),(252,23,190),(219,51,199),(246,77,207),(230,125,215)],2.8)
road('13_SummitApproach',[(230,125,215),(197,140,220),(185,178,225),(147,185,231),(130,212,238),(115,225,240)],2.8)
jump('14_SummitCookies',(115,225,240),(-1,0),7,3.5,2.2,'CookieStep',12)
road('15_ToFinalBridge',[(94,225,240),(82,242,234),(70,244,225),(58,235,end(B['B4'],0)[2]),end(B['B4'],0)],2.8)
bridge('B4')
road('16_CastleAscent',[end(B['B4'],1),(-20,205,222),(-40,214,229),(-25,235,235),(-52,240,240),(-65,220,240),(-70,195,240)],3.6)
sections.append({'id':'17_CourtyardStairs','kind':'stairs','width':3.2,'branch':False,'points':[(-70,195,240)]+[(-70,195-(i+.5)*.5,240+(i+1)*.15) for i in range(6)]+[(-70,190,240.9)]})
road('Detour_A',[(-240,-240,20),(-253,-232,20),(-254,-218,20),(-240,-214,20)],3.8,True)
road('Detour_B',[(-90,130,115),(-101,153,115),(-66,157,115),(-64.8,135,115)],3.8,True)
road('Detour_C',[(115,225,240),(125,247,240),(92,250,240),(94,225,240)],3.4,True)
# A switchback service path lets a fallen player climb back to each bridge bank.
for b in metadata['bridges']:
 ux,uy=b['direction'];cx,cy=b['center'];L=b['length'];offset=b['width']/2+1.5
 def local(u,v,h):return (cx+ux*u-uy*v,cy+uy*u+ux*v,h)
 fall=local(0,-offset,0);low=height(fall[0],fall[1]);bank=b['endpoints'][0][2]+.125;delta=bank-low
 xy=[(0,-offset),(0,15),(-L*.55,28),(-L*.95,44),(-L*.55,65),(L*.15,65),(L*.55,44),(L*.35,22),(-L*.7,12),(-L*.5,0)]
 lengths=[0]
 for aa,bb in zip(xy,xy[1:]):lengths.append(lengths[-1]+math.dist(aa,bb))
 total=lengths[-3]-lengths[1]
 rec=[local(u,v,low+delta*max(0,min(1,(lengths[i]-lengths[1])/total))) for i,(u,v) in enumerate(xy)]
 road('Recovery_'+b['id'],rec,3.8,True)
# Metadata uses Unity axes; mesh generation uses Blender's Z-up.
def unity(p):return {'x':p[0],'y':p[2],'z':p[1]}
# Spatial index for continuous road earthworks.
cell=16;grid={};segments=[]
for sec in sections:
 if sec['kind']!='road':continue
 ps=sec['points']
 for a,b in zip(ps,ps[1:]):
  index=len(segments);segments.append((a,b,sec['width']))
  loX=math.floor((min(a[0],b[0])-16)/cell);hiX=math.floor((max(a[0],b[0])+16)/cell)
  loY=math.floor((min(a[1],b[1])-16)/cell);hiY=math.floor((max(a[1],b[1])+16)/cell)
  for xx in range(loX,hiX+1):
   for yy in range(loY,hiY+1):grid.setdefault((xx,yy),[]).append(index)
def sculpt(x,y):
 h=height(x,y);best=999;target=h;w=0;low_clearance=None
 for idx in grid.get((math.floor(x/cell),math.floor(y/cell)),[]):
  a,b,width=segments[idx];dx=b[0]-a[0];dy=b[1]-a[1];den=dx*dx+dy*dy
  t=max(0,min(1,((x-a[0])*dx+(y-a[1])*dy)/den)) if den>.000001 else 0
  dist=math.hypot(x-a[0]-dx*t,y-a[1]-dy*t)
  candidate=a[2]+(b[2]-a[2])*t-.38
  if dist<width/2+3.2:low_clearance=candidate if low_clearance is None else min(low_clearance,candidate)
  if dist<best:best=dist;target=candidate;w=width
 if low_clearance is not None:h=low_clearance
 elif best<16:h=h+(target-h)*(1-smooth((best-(w/2+3.2))/(16-(w/2+3.2))))
 for sec in sections:
  if sec['kind']!='jump':continue
  a=sec['points'][0];b=sec['points'][-1];dx=b[0]-a[0];dy=b[1]-a[1];den=dx*dx+dy*dy
  t=max(0,min(1,((x-a[0])*dx+(y-a[1])*dy)/den));dist=math.hypot(x-a[0]-dx*t,y-a[1]-dy*t)
  # Leave the endpoint banks intact; outside the jump corridor is climbable recovery terrain.
  along=math.sqrt(den)*t;bank=smooth(along/3)*smooth((math.sqrt(den)-along)/3)
  if dist<24:
   floor=a[2]-sec['depth'];weight=(1-smooth((dist-3)/21))*bank
   h=h+(min(h,floor)-h)*weight
 # Keep the road earthworks from filling the suspended bridge clearance.
 for b in metadata['bridges']:
  dx=x-b['center'][0];dy=y-b['center'][1];ux,uy=b['direction'];u=dx*ux+dy*uy;side=abs(-dx*uy+dy*ux)
  if abs(u)<=b['length']/2+.6 and side<b['width']/2+5:
   t=max(0,min(1,(u+b['length']/2)/b['length']))
   deck=b['endpoints'][0][2]*(1-t)+b['endpoints'][1][2]*t+.125-12*t*(1-t)
   weight=1-smooth((side-(b['width']/2+1))/4)
   h=h+(min(h,deck-.65)-h)*weight
 return max(2,h)
n=200;step=600/n;v=[];f=[];keys=[]
for j in range(n+1):
 for i in range(n+1):
  x=-300+i*step;y=-300+j*step;v.append((x,y,sculpt(x,y)))
for j in range(n):
 for i in range(n):
  a=j*(n+1)+i;face=(a,a+1,a+n+2,a+n+1);f.append(face)
  variation=max(v[k][2] for k in face)-min(v[k][2] for k in face);h=sum(v[k][2] for k in face)/4
  keys.append('Pink' if h>170 and variation<2.8 else ('Cream' if variation<2.8 and h>=16 else 'Sponge'))
edge=list(range(n+1))+[j*(n+1)+n for j in range(1,n+1)]+[n*(n+1)+i for i in range(n-1,-1,-1)]+[j*(n+1) for j in range(n-1,0,-1)]
prev=edge
for z,key in [(0,'Sponge'),(-6,'Cream'),(-23,'Chocolate')]:
 ring=[]
 for k in edge:x,y,_=v[k];ring.append(len(v));v.append((x,y,z))
 for i in range(len(edge)):f.append((prev[i],ring[i],ring[(i+1)%len(edge)],prev[(i+1)%len(edge)]));keys.append(key)
 prev=ring
center=len(v);v.append((0,0,-23))
for i in range(len(prev)):f.append((center,prev[(i+1)%len(prev)],prev[i]));keys.append('Chocolate')
mesh('RouteSculptedCandyLand',v,f,keys,True)
def roadmesh(sec):
 ps=[Vector(p) for p in sec['points']];w=sec['width'];v=[];f=[];keys=[]
 for i,p in enumerate(ps):
  tangent=ps[min(i+1,len(ps)-1)]-ps[max(0,i-1)];tangent.z=0;tangent.normalize();side=Vector((-tangent.y,tangent.x,0))
  for d,z in [(-w/2,0),(-w/2+.18,0),(w/2-.18,0),(w/2,0),(-w/2,-.42),(w/2,-.42)]:v.append(tuple(p+side*d+Vector((0,0,z))))
 for i in range(len(ps)-1):
  a=i*6;b=a+6
  for face,key in [((a,b,b+1,a+1),'Blue' if sec['branch'] else 'Pink'),((a+1,b+1,b+2,a+2),'Cream' if sec['branch'] else 'Chocolate'),((a+2,b+2,b+3,a+3),'Blue' if sec['branch'] else 'Pink'),((a+4,b+4,b,a),'Sponge'),((a+3,b+3,b+5,a+5),'Sponge'),((a+5,b+5,b+4,a+4),'Sponge')]:f.append(face);keys.append(key)
 f.extend([(0,1,2,3,5,4),(len(v)-6,len(v)-2,len(v)-1,len(v)-3,len(v)-4,len(v)-5)]);keys.extend(['Sponge','Sponge'])
 mesh(sec['id'],v,f,keys)
for sec in sections:
 if sec['kind']=='road':roadmesh(sec)
def pad(name,diameter,macaron=False):
 n=48;v=[];f=[];keys=[]
 profile=[(-.42,.92,'Sponge'),(-.30,1,'Sponge'),(-.08,1,'Sponge'),(0,.92,'Cream')]
 if macaron:profile=[(-.60,.88,'Pink'),(-.48,1,'Pink'),(-.35,.96,'Cream'),(-.20,.96,'Cream'),(-.06,1,'Blue'),(0,.90,'Blue')]
 for j,(z,r,key) in enumerate(profile):
  for i in range(n):
   a=math.tau*i/n;rr=diameter*.5*r*(1+.018*math.cos(a*12));v.append((math.cos(a)*rr,math.sin(a)*rr,z))
  if j:
   for i in range(n):f.append(((j-1)*n+i,(j-1)*n+(i+1)%n,j*n+(i+1)%n,j*n+i));keys.append(key)
 f.append(tuple(range((len(profile)-1)*n,len(profile)*n)));keys.append(profile[-1][2]);f.append(tuple(reversed(range(n))));keys.append(profile[0][2])
 mesh(name,v,f,keys,False)
pad('CookieStep',2.6);pad('MacaronStep',2.4,True)
v=[];f=[];keys=[]
for i in range(6):
 x0=-1.6;x1=1.6;y0=-(i+1)*.5;y1=-i*.5;z=(i+1)*.15;a=len(v)
 v.extend([(x0,y0,0),(x1,y0,0),(x1,y1,0),(x0,y1,0),(x0,y0,z),(x1,y0,z),(x1,y1,z),(x0,y1,z)])
 for face in [(0,3,2,1),(4,5,6,7),(0,1,5,4),(1,2,6,5),(2,3,7,6),(3,0,4,7)]:f.append(tuple(a+j for j in face));keys.append('Cream' if face==(4,5,6,7) else 'Pink')
mesh('SugarStairs',v,f,keys)
data={'start':unity((-240,-240,20.12)),'goal':unity((-70,190,241.02)),'sections':[],'budget':budget,'gridSpacing':3,'description':'Connected land routes; independent preview, no save system'}
for sec in sections:
 rec={'id':sec['id'],'kind':sec['kind'],'width':sec['width'],'branch':sec['branch'],'points':[unity(p) for p in sec['points']]}
 if sec['kind']=='jump':rec.update({'pad':sec['pad'],'step':sec['step'],'depth':sec['depth']})
 data['sections'].append(rec)
with open(src+'/RouteStageMetadata.json','w',encoding='utf-8') as fp:json.dump(data,fp,indent=2)
bpy.ops.object.select_all(action='DESELECT')
for o in roots:o.select_set(True)
bpy.context.view_layer.update()
bpy.ops.export_scene.fbx(filepath=out+'/DreamWorldRouteKit.fbx',use_selection=True,object_types={'MESH'},global_scale=1,apply_unit_scale=True,axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False,path_mode='STRIP')
bpy.ops.wm.save_as_mainfile(filepath=src+'/DreamWorldRoutes.blend',copy=True)
print(json.dumps({'models':budget,'sections':len(sections),'road_length':sum(sum(math.dist(a,b) for a,b in zip(s['points'],s['points'][1:])) for s in sections if s['kind'] in ['road','bridge'] and not s['branch']),'pads':sum(len(s['points']) for s in sections if s['kind']=='jump'),'fbx':out+'/DreamWorldRouteKit.fbx'}))
