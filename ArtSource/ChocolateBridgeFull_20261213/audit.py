import pathlib,re,json,difflib,hashlib,statistics,shutil
p=pathlib.Path('C:/Users/9shun/UnityProjects/Only-Up2');out=p/'Captures/ChocolateBridgeFull_20261206'
def docs(path):
 text=path.read_text(encoding='utf-8-sig');return {int(m[1]):(int(m[0]),m[2]) for m in re.findall(r'--- !u!(\d+) &(-?\d+)(.*?)(?=\n--- !u!|\Z)',text,re.S)}
a=docs(p/'Backups/ChocolateBridgeFull_20261206/ApprovedPilot.unity');b=docs(p/'Assets/GirlsFall/MarshmallowPrototype_20261130/Scenes/CandyKingdom_MarshmallowPrototype.unity')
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
  item=dict(id=key,type=typ,path=path(key),delta=list(difflib.unified_diff(body.splitlines(),b[key][1].splitlines(),n=1)));changes.append(item)
  if typ in [64,65,135,136,143]:colliderChanges.append(item)
outside=[x for x in changes if 'Chocolate_Suspension_Pilot' not in x['path']]
assetroot=p/'Assets/GirlsFall/ChocolateBridgePilot_20261206';backup=p/'Backups/ChocolateBridgeFull_20261206/ApprovedPilotAssets'
shared=[]
for folder in ['Meshes','Materials','Prefabs','Generated']:
 for old in (backup/folder).rglob('*'):
  if old.is_file():
   new=assetroot/old.relative_to(backup)
   if not new.exists() or hashlib.sha256(old.read_bytes()).digest()!=hashlib.sha256(new.read_bytes()).digest():shared.append(str(old.relative_to(backup)))
result=dict(changedExisting=changes,removedExisting=removed,outsideBridgeChanges=outside,colliderChanges=colliderChanges,approvedAssetDifferences=shared,newSceneObjects=len(b.keys()-a.keys()))
(out/'SceneAndAssetAudit.json').write_text(json.dumps(result,indent=2,ensure_ascii=False),encoding='utf-8')
assert not removed and not outside and not colliderChanges and not shared,result
print(dict(changedExisting=len(changes),outsideBridgeChanges=len(outside),colliderChanges=len(colliderChanges),approvedAssetDifferences=len(shared),removedExisting=len(removed)))
summary={}
for file in out.glob('Performance_*.json'):
 rows=json.loads(file.read_text());station={}
 for phase in ['original','approved_pilot','full']:
  rr=[x for x in rows if x['phase']==phase]
  if not rr:continue
  ms=[x['frameMs'] for x in rr if x['frameMs']>0];station[phase]=dict(samples=len(rr),meanMs=statistics.mean(ms),medianMs=statistics.median(ms),fps=1000/statistics.mean(ms),drawCalls=statistics.median(x['drawCalls'] for x in rr),batches=statistics.median(x['batches'] for x in rr),setPass=statistics.median(x['setPassCalls'] for x in rr),triangles=statistics.median(x['triangles'] for x in rr),memoryMB=statistics.median(x['memoryMB'] for x in rr))
 summary[file.stem]=station
(out/'PerformanceSummary.json').write_text(json.dumps(summary,indent=2))
print(json.dumps(summary,indent=2))
dest=pathlib.Path('outputs/chocolate-bridge-full')
for file in out.iterdir():
 if file.suffix=='.json' or (file.suffix=='.png' and (file.name.startswith('After_') or file.name.startswith('Before_Approved') or 'Final_20261213' in file.name)):shutil.copy2(file,dest/file.name)
