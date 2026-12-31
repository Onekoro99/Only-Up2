import pathlib,re,json,difflib,hashlib,statistics,shutil
p=pathlib.Path('C:/Users/9shun/UnityProjects/Only-Up2');out=p/'Captures/BridgeRecompose_20261213'
def docs(path):
 text=path.read_text(encoding='utf-8-sig');return {int(m[1]):(int(m[0]),m[2]) for m in re.findall(r'--- !u!(\d+) &(-?\d+)(.*?)(?=\n--- !u!|\Z)',text,re.S)}
a=docs(p/'Backups/BridgeRecompose_20261213/Before.unity');b=docs(p/'Assets/GirlsFall/MarshmallowPrototype_20261130/Scenes/CandyKingdom_MarshmallowPrototype.unity')
def objinfo(d):
 objects={};parents={};component={}
 for key,(typ,body) in d.items():
  if typ==1:
   name=re.search(r'\n  m_Name: (.*)',body);objects[key]=name.group(1) if name else ''
  if typ in [4,224]:
   obj=re.search(r'm_GameObject: \{fileID: (-?\d+)\}',body);pa=re.search(r'm_Father: \{fileID: (-?\d+)\}',body)
   if obj and pa:parents[key]=(int(obj.group(1)),int(pa.group(1)))
  obj=re.search(r'm_GameObject: \{fileID: (-?\d+)\}',body)
  if obj:component[key]=int(obj.group(1))
 tr_by_obj={v[0]:k for k,v in parents.items()}
 def path(key):
  obj=key if key in objects else component.get(key);names=[];seen=set()
  while obj and obj not in seen:
   seen.add(obj);names.append(objects.get(obj,str(obj)));tr=tr_by_obj.get(obj);par=parents.get(tr,(0,0))[1];obj=parents.get(par,(0,0))[0]
  return '/'.join(reversed(names))
 return path
path=objinfo(a);changes=[];removed=[];colliderChanges=[]
for key,(typ,body) in a.items():
 if key not in b:removed.append(dict(id=key,type=typ,path=path(key)));continue
 if body!=b[key][1]:
  item=dict(id=key,type=typ,path=(path(int(re.search(r"m_TransformParent: \{fileID: (-?\d+)\}",body)[1]))+"/PrefabInstance" if typ==1001 and re.search(r"m_TransformParent: \{fileID: (-?\d+)\}",body) else path(key)),delta=list(difflib.unified_diff(body.splitlines(),b[key][1].splitlines(),n=1)));changes.append(item)
  if typ in [64,65,135,136,143]:colliderChanges.append(item)

allowed=lambda x:'/S2_Fork2_SAFE' in x['path'] or '/CandyWorld_SolidDecoration/SweetRest_S2_Fork2' in x['path'] or (x['type']==23 and x['path'].endswith('/Junction_S2') and all(not d.startswith(('+','-')) or d in ['--- \n','+++ \n','-  m_Enabled: 1','+  m_Enabled: 0'] for d in x['delta']))
outside=[x for x in changes if not allowed(x)]
removedOutside=[x for x in removed if not allowed(x)]
result=dict(changedExisting=changes,removedExisting=removed,outsideScopeChanges=outside,removedOutside=removedOutside,colliderChanges=colliderChanges)
(out/'SceneAudit.json').write_text(json.dumps(result,indent=2,ensure_ascii=False),encoding='utf-8')
print(dict(changed=len(changes),removed=len(removed),colliderChanges=len(colliderChanges),outside=len(outside),removedOutside=len(removedOutside)))
assert not outside and not removedOutside
for folder in ['Meshes','Materials','Prefabs','Generated']:
 old=p/'Backups/BridgeRecompose_20261213/BridgeAssets'/folder
 new=p/'Assets/GirlsFall/ChocolateBridgePilot_20261206'/folder
 assert all((new/f.relative_to(old)).read_bytes()==f.read_bytes() for f in old.rglob('*') if f.is_file()),folder
print('shared authored assets unchanged')
