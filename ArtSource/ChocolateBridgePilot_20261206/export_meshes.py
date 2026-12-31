import bpy,json,pathlib
root=pathlib.Path('C:/Users/9shun/UnityProjects/Only-Up2/ArtSource/ChocolateBridgePilot_20261206')
data=json.loads((root/'ChocolateBridgeMeshes.json').read_text());names=[m['name'] for m in data['meshes']];data['meshes']=[]
def encode(name,mesh):
 mesh.calc_loop_triangles();mesh.calc_normals_split();vertices=[];normals=[];tris=[];cache={}
 for t in mesh.loop_triangles:
  ids=[]
  for vi,li in zip(t.vertices,t.loops):
   pos=tuple(mesh.vertices[vi].co);normal=tuple(mesh.loops[li].normal);key=tuple(round(x,7) for x in pos+normal)
   if key not in cache:cache[key]=len(vertices);vertices.append(pos);normals.append(normal)
   ids.append(cache[key])
  tris.append(dict(indices=ids,material=mesh.materials[t.material_index].name))
 return dict(name=name,vertices=vertices,normals=normals,triangles=tris)
for name in names:
 o=bpy.data.objects[name];data['meshes'].append(encode(name,o.data))
 mod=o.modifiers.new('Temporary export LOD','DECIMATE');mod.ratio=.24;deps=bpy.context.evaluated_depsgraph_get();low=bpy.data.meshes.new_from_object(o.evaluated_get(deps));data['meshes'].append(encode(name+'_LOD',low));o.modifiers.remove(mod);bpy.data.meshes.remove(low)
(root/'ChocolateBridgeMeshes.json').write_text(json.dumps(data,separators=(',',':')),encoding='utf-8')
print(json.dumps({m['name']:len(m['triangles']) for m in data['meshes']}))
