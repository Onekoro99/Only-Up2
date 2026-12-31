from pathlib import Path
p=Path('work/chocolate-bridge-full/ChocolateBridgeBuilder.cs');s=p.read_text()
s=s.replace('static float[][] edgeOffsets;','static float[][] edgeOffsets;static bool[][] edgeAllowed;')
a=s.index(' static void PrepareEdges()');b=s.index(' static float EdgeDistance(',a)
s=s[:a]+''' static void PrepareEdges(){int n=Mathf.CeilToInt((end-start)/.75f)+1;edgeStep=(end-start)/(n-1);edgeOffsets=new float[2][];edgeAllowed=new bool[2][];clearanceDetours=0;float baseOffset=cfg.BridgeWidth*.5f+.48f;
 for(int si=0;si<2;si++){int sign=si==0?-1:1;var raw=new float[n];var found=new bool[n];for(int i=0;i<n;i++){float at=start+i*edgeStep;for(int j=0;j<=6;j++)if(EdgeClear(at,sign*(baseOffset+j*.6f))){raw[i]=j*.6f;found[i]=true;break;}if(raw[i]>.01f)clearanceDetours++;}edgeOffsets[si]=new float[n];edgeAllowed[si]=new bool[n];
 for(int i=0;i<n;i++){float extra=0;bool nearOpening=false;for(int j=Mathf.Max(0,i-10);j<=Mathf.Min(n-1,i+10);j++){float d=Mathf.Abs(i-j)*edgeStep;if(!found[j]&&d<5)nearOpening=true;extra=Mathf.Max(extra,raw[j]*Mathf.Clamp01(1-Mathf.Max(0,d-1.5f)/5f));}float at=start+i*edgeStep,offset=nearOpening?baseOffset:baseOffset+extra;if(!EdgeClear(at,sign*offset)&&!nearOpening)for(int j=0;j<=6;j++)if(EdgeClear(at,sign*(baseOffset+j*.6f))){offset=baseOffset+j*.6f;break;}edgeOffsets[si][i]=offset;edgeAllowed[si][i]=EdgeClear(at,sign*offset);}
 var valid=edgeAllowed[si].ToArray();for(int i=0;i<n;i++)for(int j=Mathf.Max(0,i-2);j<=Mathf.Min(n-1,i+2);j++)if(!valid[j])edgeAllowed[si][i]=false;
 }}
 static bool DecorAllowed(float s,int sign){float f=Mathf.Clamp((s-start)/edgeStep,0,edgeOffsets[0].Length-1);int i=Mathf.FloorToInt(f);return edgeAllowed[sign<0?0:1][i]&&edgeAllowed[sign<0?0:1][Mathf.Min(i+1,edgeOffsets[0].Length-1)];}
 static void PlacePost(float s,int sign,bool major,int span,int index){if(!DecorAllowed(s,sign))return;Model(major?"MajorPost":"MinorPost",s,sign*EdgeDistance(s,sign),0,major?Vector3.one*(cfg.PostHeight/4.7f):Vector3.one*(index%2==0?1:1.08f),span);Model("ConnectionShoe",s,sign*EdgeDistance(s,sign),0,new Vector3(1.5f,2.5f,1.4f),span);if(sign==-1)Model("DeckSlab",s,0,-.58f,new Vector3((Mathf.Max(EdgeDistance(s,-1),EdgeDistance(s,1))+.35f)*2/3.6f,.45f,.22f),span);}
''' +s[b:]
old='''for(int sign=-1;sign<=1;sign+=2){for(int j=0;j<=intervals;j++){'''
new='''for(int sign=-1;sign<=1;sign+=2){if(!DecorAllowed(a,sign)||!DecorAllowed(b,sign)){if(DecorAllowed(a,sign))PlacePost(a,sign,true,span,0);if(span==spans-1&&DecorAllowed(b,sign))PlacePost(b,sign,true,span,intervals);continue;}for(int j=0;j<=intervals;j++){'''
assert old in s;s=s.replace(old,new)
a=s.index('Model(major?"MajorPost":"MinorPost",s,sign*EdgeDistance',s.index('  for(int span=0;span<spans;span++)'))
b=s.index('}\n    int pieces=',a)
s=s[:a]+'PlacePost(s,sign,major,span,j);'+s[b:]
s=s.replace('Warped("BraidedRope_LOD",s,pieceLength,sign*side,0,span,true,false);','if(DecorAllowed(s,sign)&&DecorAllowed(s+pieceLength,sign))Warped("BraidedRope_LOD",s,pieceLength,sign*side,0,span,true,false);')
s=s.replace('if(EdgeDistance(s,sign)>side+.2f)continue;','if(!DecorAllowed(s,sign)||EdgeDistance(s,sign)>side+.2f)continue;')
# Decor near openings is omitted; its floor trim remains attached to the unchanged deck edge.
s=s.replace('float scale=k==1?.6f:.42f;Model("HeartCandy",','if(!DecorAllowed(s,sign))continue;float scale=k==1?.6f:.42f;Model("HeartCandy",')
s=s.replace('float s=a+spanLength*(j+.35f)/lamps;Model("CandyLantern",','float s=a+spanLength*(j+.35f)/lamps;if(!DecorAllowed(s,sign))continue;Model("CandyLantern",')
p.write_text(s)
