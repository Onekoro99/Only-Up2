import pathlib,re,json,difflib,statistics
p=pathlib.Path('C:/Users/9shun/UnityProjects/Only-Up2');out=p/'Captures/ChocolateBridgePilot_20261206'
def docs(path):
 text=path.read_text(encoding='utf-8-sig')
 return {int(m[1]):(int(m[0]),m[2]) for m in re.findall(r'--- !u!(\d+) &(-?\d+)(.*?)(?=\n--- !u!|\Z)',text,re.S)}
a=docs(p/'Backups/ChocolateBridgePilot_20261206/BeforeChocolateBridge.unity');b=docs(p/'Assets/GirlsFall/MarshmallowPrototype_20261130/Scenes/CandyKingdom_MarshmallowPrototype.unity')
changes=[]
for k,(typ,body) in a.items():
 if k not in b:changes.append(dict(id=k,type=typ,removed=True))
 elif body!=b[k][1]:changes.append(dict(id=k,type=typ,delta=list(difflib.unified_diff(body.splitlines(),b[k][1].splitlines(),n=1))))
result=dict(originalObjects=len(a),newObjects=len(b.keys()-a.keys()),existingChanges=changes,removedExisting=sum(x.get('removed',False) for x in changes))
(out/'SceneAudit.json').write_text(json.dumps(result,indent=2),encoding='utf-8');print(json.dumps(result,indent=2)[:6000])
assert sorted(x['type'] for x in changes)==[4,23],changes
assert not any(x.get('removed') for x in changes)
before=json.loads((out/'PlayChecks_Before.json').read_text());after=json.loads((out/'PlayChecks.json').read_text());assert all(x['ok'] for x in after);print('before/after movement seconds',[(before[i]['seconds'],after[i]['seconds']) for i in range(2)])
f=out/'PerformanceSamples.json'
if f.exists():
 data=json.loads(f.read_text());summary={}
 for phase in ['before','after']:
  rows=[x for x in data if x['phase']==phase];ms=[x['frameMs'] for x in rows if x['frameMs']>0]
  summary[phase]=dict(samples=len(rows),averageFrameMs=statistics.mean(ms),medianFrameMs=statistics.median(ms),fpsFromAverage=1000/statistics.mean(ms),drawCalls=statistics.median(x['drawCalls'] for x in rows),batches=statistics.median(x['batches'] for x in rows),setPassCalls=statistics.median(x['setPassCalls'] for x in rows),triangles=statistics.median(x['triangles'] for x in rows),allocatedMemoryMB=statistics.median(x['memoryMB'] for x in rows))
 (out/'PerformanceSummary.json').write_text(json.dumps(summary,indent=2));print(json.dumps(summary,indent=2))
