using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using OnlyUpPrototype;
using GirlsFall.Cannon;
namespace GirlsFall {
[DefaultExecutionOrder(-150),DisallowMultipleComponent,RequireComponent(typeof(PrototypePlayerMotor))]
public sealed class CandyExchangeController:MonoBehaviour {
 [Header("商品と操作")]
 [Tooltip("商品ID・交換価格・元の足場Prefabを管理するカタログです。価格はこのAssetで調整します。")] public CandyExchangeCatalog Catalog;
 [Tooltip("交換所を開閉するキーです。初期値Bです。")] public KeyCode ShopKey=KeyCode.B;
 [Tooltip("設置モードを開始するキーです。初期値Pです。")] public KeyCode PlacementKey=KeyCode.P;
 [Tooltip("設置する足場を水平に90度回転するキーです。")] public KeyCode RotateKey=KeyCode.R;
 [Tooltip("交換所または設置モードを閉じるキーです。")] public KeyCode CloseKey=KeyCode.Escape;
 [Tooltip("設置平面を上げるキーです。")] public KeyCode HeightUpKey=KeyCode.E;
 [Tooltip("設置平面を下げるキーです。")] public KeyCode HeightDownKey=KeyCode.Q;
 [Tooltip("設置中に、所持している別のアイテムへ切り替えるキーです。")] public KeyCode SwitchKey=KeyCode.Tab;
 [Header("設置範囲")]
 [Min(.1f),Tooltip("プレイヤーから足場中心までの設置可能距離（m）です。大きいほど遠くへ設置できます。初期値5mです。")] public float MaxPlacementDistance=5;
 [Min(.1f),Tooltip("設置開始時のカメラから仮設置平面までの距離（m）です。ホイールで操作中に調整できます。")] public float DefaultCameraDistance=5;
 [Min(.1f),Tooltip("設置中のカメラ距離調整の速さです。大きいほどホイール1回で大きく移動します。通常時のカメラズームは変えません。")] public float DistanceAdjustSpeed=10;
 [Min(.1f),Tooltip("Q/Eで設置平面を上下させる速さ（m/秒）です。大きいほど素早く高さを調整できます。")] public float HeightAdjustSpeed=2;
 [Min(1),Tooltip("無効な遠方座標を拒否する絶対座標の上限（m）です。距離制限とは別に、壊れた座標を防ぎます。")] public float WorldCoordinateLimit=10000;
 [Header("表示")]
 [Tooltip("交換所の日本語表示用フォントです。未設定なら既存のいいね！HUDのフォントを使います。")] public Font UIFont;
 public bool IsShopOpen {get;private set;}
 public bool IsPlacing {get;private set;}
 public bool CanPlace {get;private set;}
 public string Message {get;private set;}="";
 public GameObject Preview {get;private set;}
 public int PlacedCount=>placed.Count;
 string SceneKey=>string.IsNullOrEmpty(gameObject.scene.path)?gameObject.scene.name:gameObject.scene.path;
 public string SelectedItemId {get;private set;}="candy_platform";
 LikesSystem likes;AutoSaveController saves;PrototypePlayerMotor motor;ThirdPersonOrbitCamera orbit;Camera view;
 readonly Dictionary<string,int> inventory=new Dictionary<string,int>();readonly List<PlacedExchangeItem> placed=new List<PlacedExchangeItem>();
 readonly Dictionary<string,GameObject> spawned=new Dictionary<string,GameObject>();
 readonly List<Behaviour> controls=new List<Behaviour>();readonly List<bool> priorEnabled=new List<bool>();
 GameObject canvasObject,shopPanel,placementPanel,toastPanel;Text toastText;float toastTimer;Text balanceText,messageText,placementText;readonly List<Action> refreshRows=new List<Action>();
 bool ownsPause,busy;float priorTime,cameraDistance,heightOffset,yaw,launchPitch;bool onSurface;PlacedCandyCannon previewCannon;bool priorCaptured;CursorLockMode priorCursor;bool priorCursorVisible;int lastPurchaseFrame=-1;Material previewMaterial;
 void Awake(){motor=GetComponent<PrototypePlayerMotor>();likes=GetComponent<LikesSystem>();if(!likes)likes=gameObject.AddComponent<LikesSystem>();saves=GetComponent<AutoSaveController>();if(!Catalog)Catalog=Resources.Load<CandyExchangeCatalog>("CandyExchangeCatalog");}
 void Start(){orbit=UnityEngine.Object.FindFirstObjectByType<ThirdPersonOrbitCamera>();view=Camera.main;if(!UIFont)UIFont=likes.HudFont;BuildUI();}
 void Update(){
  if(toastTimer>0){toastTimer-=Time.unscaledDeltaTime;if(toastTimer<=0&&toastPanel)toastPanel.SetActive(false);}
  if(IsShopOpen){if(Input.GetKeyDown(ShopKey)||Input.GetKeyDown(CloseKey))CloseMode();else RefreshUI();return;}
  if(IsPlacing){if(Input.GetKeyDown(CloseKey)||Input.GetMouseButtonDown(1)){CloseMode();return;}if(Input.GetKeyDown(SwitchKey)){SwitchItem();return;}
   if(previewCannon){if(Input.GetKeyDown(RotateKey))yaw=Mathf.Repeat(yaw+90,360);yaw=Mathf.Repeat(yaw+((Input.GetKey(HeightUpKey)?1:0)-(Input.GetKey(HeightDownKey)?1:0))*previewCannon.TurnSpeed*Time.unscaledDeltaTime,360);launchPitch=Mathf.Clamp(launchPitch+Input.GetAxisRaw("Mouse ScrollWheel")*10*previewCannon.PitchPerNotch,previewCannon.MinPitch,previewCannon.MaxPitch);}
   else{if(Input.GetKeyDown(RotateKey))yaw=Mathf.Repeat(yaw+90,360);cameraDistance=Mathf.Clamp(cameraDistance+Input.GetAxisRaw("Mouse ScrollWheel")*DistanceAdjustSpeed,.5f,MaxPlacementDistance+10);heightOffset+=((Input.GetKey(HeightUpKey)?1:0)-(Input.GetKey(HeightDownKey)?1:0))*HeightAdjustSpeed*Time.unscaledDeltaTime;}
   UpdatePreview();if(Input.GetMouseButtonDown(0)&&!(EventSystem.current&&EventSystem.current.IsPointerOverGameObject()))TryPlace(Preview.transform.position,Preview.transform.rotation);return;}
  if(Input.GetKeyDown(ShopKey))OpenShop();else if(Input.GetKeyDown(PlacementKey))BeginPlacement(Count(SelectedItemId)>0?SelectedItemId:NextOwned(SelectedItemId));
 }
 bool CanOpen(){return !ownsPause&&motor&&motor.enabled&&!motor.IsExternallyDriven&&Time.timeScale>0&&!GameSession.IsTransitioning&&!(saves&&saves.DialoguePaused)&&Catalog;}
 void Suspend(){
  priorTime=Time.timeScale;priorCursor=Cursor.lockState;priorCursorVisible=Cursor.visible;priorCaptured=orbit&&orbit.IsCursorCaptured;controls.Clear();priorEnabled.Clear();
  AddControl(motor);if(orbit)AddControl(orbit);foreach(var menu in UnityEngine.Object.FindObjectsByType<GameplayMenuController>(FindObjectsSortMode.None))AddControl(menu);foreach(var hud in UnityEngine.Object.FindObjectsByType<MonoBehaviour>(FindObjectsSortMode.None))if(hud.GetType().Name=="CandyAreaPreview"||hud.GetType().Name=="PrototypeHUD")AddControl(hud);
  Time.timeScale=0;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;ownsPause=true;
 }
 void AddControl(Behaviour control){if(!control||controls.Contains(control))return;controls.Add(control);priorEnabled.Add(control.enabled);control.enabled=false;}
 public bool OpenShop(){if(!CanOpen())return false;if(!canvasObject)BuildUI();Suspend();IsShopOpen=true;shopPanel.SetActive(true);Message="";RefreshUI();return true;}
 public int Count(string id){int n;return inventory.TryGetValue(id,out n)?n:0;}
 public bool TryPurchase(string id){
  if(busy||lastPurchaseFrame==Time.frameCount)return false;var item=Catalog?Catalog.Find(id):null;if(item==null||!item.prefab||item.price<1){Message="商品設定を確認してください。";RefreshUI();return false;}
  if(Count(id)==int.MaxValue){Message="これ以上所持できません。";return false;}
  if(likes.Balance<item.price){Message="いいね！が足りません。";RefreshUI();return false;}
  busy=true;try{int old=Count(id);inventory[id]=old+1;
   // Inventory is present in the same atomic snapshot as the points consumed by the existing wallet API.
   if(!likes.TrySpendLikes(item.price)){inventory[id]=old;Message="交換できませんでした。残高または保存状態を確認してください。";RefreshUI();return false;}
   lastPurchaseFrame=Time.frameCount;SelectedItemId=id;Message=item.displayName+"を1個交換しました！";RefreshUI();return true;
  }finally{busy=false;}
 }
 string NextOwned(string id){
  if(!Catalog||Catalog.items==null||Catalog.items.Length==0)return id;int from=0;for(int i=0;i<Catalog.items.Length;i++)if(Catalog.items[i]!=null&&Catalog.items[i].id==id)from=i;
  for(int i=1;i<=Catalog.items.Length;i++){var x=Catalog.items[(from+i)%Catalog.items.Length];if(x!=null&&x.prefab&&Count(x.id)>0)return x.id;}return id;
 }
 // 所持しているほかのアイテムへ仮表示を切り替える。個数は減らさない。
 public bool SwitchItem(){if(!IsPlacing)return false;string next=NextOwned(SelectedItemId);if(next==SelectedItemId)return false;ClearPreview();MakePreview(Catalog.Find(next));return true;}
 // 交換所の一覧から直接設置を始める。
 public void UseFromShop(string id){if(!IsShopOpen||Count(id)<1)return;IsShopOpen=false;shopPanel.SetActive(false);IsPlacing=true;placementPanel.SetActive(true);MakePreview(Catalog.Find(id));}
 PlacedCandyCannon CannonOf(string id){var item=Catalog?Catalog.Find(id):null;return item!=null&&item.kind==ExchangeItemKind.Cannon&&item.prefab?item.prefab.GetComponent<PlacedCandyCannon>():null;}
 public bool BeginPlacement(string id){
  if(!CanOpen())return false;var item=Catalog.Find(id);if(item==null||!item.prefab||Count(id)<1){Message="設置できるアイテムを所持していません。";ShowToast(Message);return false;}
  if(!view)view=Camera.main;if(!view)return false;if(!canvasObject)BuildUI();Suspend();IsPlacing=true;placementPanel.SetActive(true);MakePreview(item);return true;
 }
 void MakePreview(ExchangeItemDefinition item){
  if(!view)view=Camera.main;SelectedItemId=item.id;cameraDistance=DefaultCameraDistance;heightOffset=0;yaw=0;onSurface=false;
  Preview=Instantiate(item.prefab);Preview.name="CandyPlacementPreview_NotSaved";foreach(var c in Preview.GetComponentsInChildren<Collider>())c.enabled=false;
  previewCannon=item.kind==ExchangeItemKind.Cannon?Preview.GetComponent<PlacedCandyCannon>():null;if(previewCannon){yaw=view.transform.eulerAngles.y;launchPitch=previewCannon.DefaultPitch;}
  var shader=Shader.Find("Universal Render Pipeline/Unlit");if(!shader)shader=Shader.Find("Unlit/Color");previewMaterial=new Material(shader);previewMaterial.SetFloat("_Surface",1);previewMaterial.SetFloat("_Blend",0);previewMaterial.SetInt("_SrcBlend",(int)UnityEngine.Rendering.BlendMode.SrcAlpha);previewMaterial.SetInt("_DstBlend",(int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);previewMaterial.SetInt("_ZWrite",0);previewMaterial.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");previewMaterial.renderQueue=3000;
  foreach(var renderer in Preview.GetComponentsInChildren<Renderer>()){if(renderer is ParticleSystemRenderer)continue;var mats=renderer.sharedMaterials;for(int i=0;i<mats.Length;i++)mats[i]=previewMaterial;renderer.sharedMaterials=mats;renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;}
  UpdatePreview();
 }
 void ClearPreview(){if(previewCannon)previewCannon.ShowLine(false,transform);previewCannon=null;if(Preview){Preview.SetActive(false);Destroy(Preview);Preview=null;}if(previewMaterial){Destroy(previewMaterial);previewMaterial=null;}}
 // 大砲は、画面で指した足場の表面へ置く。
 Vector3 SurfaceTarget(Ray ray){
  onSurface=false;float nearest=60;var target=ray.GetPoint(6);foreach(var h in Physics.RaycastAll(ray,60,~0,QueryTriggerInteraction.Ignore)){if(h.distance>=nearest||h.collider.transform.IsChildOf(transform)||h.collider.transform.IsChildOf(Preview.transform))continue;nearest=h.distance;target=h.point;onSurface=h.normal.y>.5f;}return target;
 }
 void UpdatePreview(){
  if(!Preview||!view)return;var plane=new Plane(view.transform.forward,view.transform.position+view.transform.forward*cameraDistance+Vector3.up*heightOffset);var pointer=Input.mousePosition;if(pointer.x<0||pointer.y<0||pointer.x>Screen.width||pointer.y>Screen.height)pointer=new Vector3(Screen.width*.5f,Screen.height*.5f,0);var ray=view.ScreenPointToRay(pointer);float enter;Vector3 target=plane.Raycast(ray,out enter)&&enter>0?ray.GetPoint(enter):view.transform.position+view.transform.forward*cameraDistance+Vector3.up*heightOffset;
  if(previewCannon)target=SurfaceTarget(ray);
  Preview.transform.SetPositionAndRotation(target,Quaternion.Euler(0,yaw,0));if(previewCannon){previewCannon.SetPitch(launchPitch);previewCannon.ShowLine(onSurface,transform);}string reason;CanPlace=ValidatePlacement(SelectedItemId,target,Preview.transform.rotation,out reason);Message=CanPlace?"左クリックで設置できます":reason;
  var color=CanPlace?new Color(.25f,1,.58f,.42f):new Color(1,.2f,.35f,.42f);previewMaterial.color=color;if(previewMaterial.HasProperty("_BaseColor"))previewMaterial.SetColor("_BaseColor",color);
  if(placementText&&previewCannon)placementText.text=Catalog.Find(SelectedItemId).displayName+"を設置 / 所持 "+Count(SelectedItemId)+"\n左クリック：確定　右クリック / "+CloseKey+"：キャンセル　"+SwitchKey+"：アイテム切替\n"+HeightDownKey+" / "+HeightUpKey+"：向き　ホイール：角度 "+launchPitch.ToString("F0")+"°\n"+Message;
  else if(placementText)placementText.text="足場を設置 / 所持 "+Count(SelectedItemId)+"\n左クリック：確定　右クリック / "+CloseKey+"：キャンセル　"+RotateKey+"：90°回転\nホイール：距離　"+HeightDownKey+" / "+HeightUpKey+"：高さ\n"+Message;
 }
 public bool ValidatePlacement(string id,Vector3 position,Quaternion rotation,out string reason){
  reason="";var item=Catalog?Catalog.Find(id):null;if(item==null||!item.prefab||Count(id)<1){reason="アイテムがありません";return false;}
  if(!Finite(position.x)||!Finite(position.y)||!Finite(position.z)||Mathf.Abs(position.x)>WorldCoordinateLimit||Mathf.Abs(position.y)>WorldCoordinateLimit||Mathf.Abs(position.z)>WorldCoordinateLimit){reason="無効な設置座標です";return false;}
  if(!Finite(rotation.x)||!Finite(rotation.y)||!Finite(rotation.z)||!Finite(rotation.w)||rotation.x*rotation.x+rotation.y*rotation.y+rotation.z*rotation.z+rotation.w*rotation.w<.5f){reason="無効な回転です";return false;}
  if(Vector3.Angle(rotation*Vector3.up,Vector3.up)>.1f){reason="足場は水平に設置してください";return false;}
  var cannon=CannonOf(id);if(cannon)return cannon.CheckPlacement(position,rotation,transform,Preview?Preview.transform:null,out reason);
  if(Vector3.Distance(transform.position,position)>MaxPlacementDistance){reason="プレイヤーから"+MaxPlacementDistance.ToString("F1")+"m以内に設置してください";return false;}
  var box=item.prefab.GetComponent<BoxCollider>();if(!box){reason="足場のColliderが未設定です";return false;}
  var scale=item.prefab.transform.localScale;var center=position+rotation*Vector3.Scale(box.center,scale);var half=Vector3.Scale(box.size,scale)*.5f;half=new Vector3(Mathf.Max(.001f,half.x-.01f),Mathf.Max(.001f,half.y-.01f),Mathf.Max(.001f,half.z-.01f));
  foreach(var other in Physics.OverlapBox(center,half,rotation,~0,QueryTriggerInteraction.Ignore)){if(Preview&&other.transform.IsChildOf(Preview.transform))continue;reason=other.transform.IsChildOf(transform)?"プレイヤーと重なっています":"足場や建物と重なっています";return false;}
  return true;
 }
 static bool Finite(float f){return !float.IsNaN(f)&&!float.IsInfinity(f);}
 public bool TryPlace(Vector3 position,Quaternion rotation){
  if(busy||!IsPlacing)return false;string reason;if(!ValidatePlacement(SelectedItemId,position,rotation,out reason)){Message=reason;return false;}
  busy=true;bool consumed=false;GameObject created=null;var record=new PlacedExchangeItem{instanceId=Guid.NewGuid().ToString("N"),itemId=SelectedItemId,scenePath=SceneKey,stage=CurrentStage(),position=position,rotation=rotation,launchPitch=previewCannon?launchPitch:0};
  try{created=Spawn(record);inventory[record.itemId]=Count(record.itemId)-1;placed.Add(record);consumed=true;
   if(saves&&(!saves.CanSave||!saves.SaveNow())){placed.Remove(record);inventory[record.itemId]++;consumed=false;spawned.Remove(record.instanceId);created.SetActive(false);Destroy(created);Message="保存に失敗したため設置を取り消しました。個数は減っていません。";return false;}
   Message=Catalog.Find(record.itemId).displayName+"を設置しました！";CloseMode();ShowToast(Message);return true;
  }catch(Exception e){if(consumed)inventory[record.itemId]++;if(created){placed.Remove(record);spawned.Remove(record.instanceId);created.SetActive(false);Destroy(created);}Debug.LogException(e,this);Message="設置に失敗しました。";return false;}finally{busy=false;}
 }
 int CurrentStage(){var preview=UnityEngine.Object.FindFirstObjectByType<GirlsFall.CandyAreaGraybox.CandyAreaPreview>();return preview?preview.CurrentStage:1;}
 GameObject Spawn(PlacedExchangeItem record){var item=Catalog.Find(record.itemId);if(item==null||!item.prefab)throw new InvalidOperationException("Unknown exchange item: "+record.itemId);var g=Instantiate(item.prefab,record.position,record.rotation);g.name="PlacedCandy_"+record.instanceId;g.AddComponent<GirlsFall.CandyAreaGraybox.GrayboxStageSurface>().stage=Mathf.Max(1,record.stage);SceneManager.MoveGameObjectToScene(g,gameObject.scene);foreach(var c in g.GetComponentsInChildren<Collider>())c.enabled=true;spawned[record.instanceId]=g;var cannon=g.GetComponent<PlacedCandyCannon>();if(cannon)cannon.Setup(this,record.instanceId,record.launchPitch);Physics.SyncTransforms();return g;}
 public void RememberCannonAim(string instanceId,Quaternion rotation,float pitch){var r=placed.Find(x=>x.instanceId==instanceId);if(r==null||r.spent)return;r.rotation=rotation;r.launchPitch=pitch;}
 // 発射の確定。保存に失敗したら使用回数を元へ戻し、発射させない。
 public bool TryUseCannon(string instanceId,int useCount,out bool finished){
  finished=false;var r=placed.Find(x=>x.instanceId==instanceId);if(r==null||r.spent)return false;r.usedCount++;r.spent=r.usedCount>=Mathf.Max(1,useCount);
  if(saves&&(!saves.CanSave||!saves.SaveNow())){r.usedCount--;r.spent=false;return false;}finished=r.spent;return true;
 }
 public ExchangeSaveState Capture(){var state=new ExchangeSaveState();var list=new List<ExchangeInventoryEntry>();foreach(var pair in inventory)list.Add(new ExchangeInventoryEntry{itemId=pair.Key,count=pair.Value});state.inventory=list.ToArray();state.placed=placed.ToArray();return JsonUtility.FromJson<ExchangeSaveState>(JsonUtility.ToJson(state));}
 public void Restore(ExchangeSaveState state){
  foreach(var pair in spawned)if(pair.Value){pair.Value.SetActive(false);Destroy(pair.Value);}spawned.Clear();inventory.Clear();placed.Clear();
  if(state==null)return;var copy=JsonUtility.FromJson<ExchangeSaveState>(JsonUtility.ToJson(state));if(!copy.Valid())throw new InvalidOperationException("Invalid exchange save");
  if(copy.inventory!=null)foreach(var x in copy.inventory)inventory[x.itemId]=x.count;
  var ids=new HashSet<string>();if(copy.placed!=null)foreach(var record in copy.placed)if(ids.Add(record.instanceId)){placed.Add(record);if(!record.spent&&record.scenePath==SceneKey&&Catalog&&Catalog.Find(record.itemId)!=null)Spawn(record);}
 }
 public void CloseMode(){if(!ownsPause)return;IsShopOpen=IsPlacing=CanPlace=false;if(shopPanel)shopPanel.SetActive(false);if(placementPanel)placementPanel.SetActive(false);ClearPreview();Time.timeScale=priorTime;StartCoroutine(ResumeNextFrame());}
 IEnumerator ResumeNextFrame(){yield return null;ResumeControls();}
 void ResumeControls(){if(!ownsPause)return;ownsPause=false;Time.timeScale=priorTime;for(int i=0;i<controls.Count;i++)if(controls[i])controls[i].enabled=priorEnabled[i];Cursor.lockState=priorCursor;Cursor.visible=priorCursorVisible;if(orbit&&priorCaptured&&orbit.enabled)orbit.CaptureCursor();controls.Clear();priorEnabled.Clear();}
 void OnDisable(){ResumeControls();if(canvasObject)canvasObject.SetActive(false);ClearPreview();}
 void OnDestroy(){if(canvasObject)Destroy(canvasObject);foreach(var pair in spawned)if(pair.Value)Destroy(pair.Value);}
 void ShowToast(string text){if(!canvasObject)BuildUI();toastText.text=text;toastTimer=2;toastPanel.SetActive(true);}
 void RefreshUI(){if(balanceText)balanceText.text="♥ いいね！ "+likes.Balance.ToString("N0")+(saves?"":" 〈検証用・保存なし〉");if(messageText)messageText.text=Message;foreach(var refresh in refreshRows)refresh();}
 GameObject Node(string name,Transform parent,Vector2 size,Vector2 pos){var g=new GameObject(name,typeof(RectTransform));g.transform.SetParent(parent,false);var rt=(RectTransform)g.transform;rt.anchorMin=rt.anchorMax=new Vector2(.5f,.5f);rt.sizeDelta=size;rt.anchoredPosition=pos;return g;}
 Text Label(string name,Transform parent,string text,Vector2 size,Vector2 pos,int fontSize=28){var g=Node(name,parent,size,pos);var label=g.AddComponent<Text>();label.font=UIFont;label.fontSize=fontSize;label.text=text;label.color=new Color(.40f,.16f,.29f);label.alignment=TextAnchor.MiddleCenter;label.raycastTarget=false;return label;}
 Button MakeButton(string name,Transform parent,string text,Vector2 size,Vector2 pos,Action click){var g=Node(name,parent,size,pos);g.AddComponent<Image>().color=new Color(1,.72f,.83f);var button=g.AddComponent<Button>();button.onClick.AddListener(()=>click());Label(name+"Text",g.transform,text,size,Vector2.zero,26);return button;}
 void BuildUI(){
  if(canvasObject)return;if(!UIFont){var resource=Resources.Load<LikesHudResources>("LikesHudResources");if(resource)UIFont=resource.font;}
  canvasObject=new GameObject("CandyExchangeCanvas",typeof(RectTransform),typeof(Canvas),typeof(CanvasScaler),typeof(GraphicRaycaster));var canvas=canvasObject.GetComponent<Canvas>();canvas.renderMode=RenderMode.ScreenSpaceOverlay;canvas.sortingOrder=180;var scaler=canvasObject.GetComponent<CanvasScaler>();scaler.uiScaleMode=CanvasScaler.ScaleMode.ScaleWithScreenSize;scaler.referenceResolution=new Vector2(1920,1080);scaler.matchWidthOrHeight=.5f;
  shopPanel=Node("ExchangePanel",canvasObject.transform,new Vector2(940,680),Vector2.zero);shopPanel.AddComponent<Image>().color=new Color(1,.95f,.97f,.98f);Label("Title",shopPanel.transform,"♥ いいね！交換所",new Vector2(820,70),new Vector2(0,280),42);balanceText=Label("Balance",shopPanel.transform,"",new Vector2(820,55),new Vector2(0,210),30);
  if(Catalog&&Catalog.items!=null)for(int i=0;i<Catalog.items.Length;i++){var item=Catalog.items[i];if(item==null)continue;float y=100-i*130;var row=Node("Item_"+item.id,shopPanel.transform,new Vector2(850,120),new Vector2(0,y));if(item.icon){var icon=Node("ItemImage",row.transform,new Vector2(120,100),new Vector2(-350,0)).AddComponent<Image>();icon.sprite=item.icon;icon.preserveAspect=true;icon.raycastTarget=false;}var info=Label("ItemInfo",row.transform,"",new Vector2(390,110),new Vector2(-70,0),26);var button=MakeButton("Exchange",row.transform,"交換する",new Vector2(190,54),new Vector2(300,30),()=>TryPurchase(item.id));var use=MakeButton("Use",row.transform,"設置する",new Vector2(190,50),new Vector2(300,-30),()=>UseFromShop(item.id));var buttonLabel=button.GetComponentInChildren<Text>();refreshRows.Add(()=>{buttonLabel.text=likes.Balance<item.price?"いいね！不足":"交換する";info.text=item.displayName+"\n♥ "+item.price.ToString("N0")+"　所持 "+Count(item.id);use.interactable=Count(item.id)>0;button.interactable=!busy&&likes.Balance>=item.price&&Count(item.id)<int.MaxValue;});}
  messageText=Label("Message",shopPanel.transform,"",new Vector2(840,80),new Vector2(0,-190),24);MakeButton("Close",shopPanel.transform,"閉じる / "+ShopKey+"・"+CloseKey,new Vector2(300,65),new Vector2(0,-280),CloseMode);shopPanel.SetActive(false);
  placementPanel=Node("PlacementGuide",canvasObject.transform,new Vector2(1000,180),new Vector2(0,-400));placementPanel.AddComponent<Image>().color=new Color(1,.95f,.97f,.96f);placementText=Label("Guide",placementPanel.transform,"",new Vector2(960,170),Vector2.zero,25);placementPanel.SetActive(false);
  toastPanel=Node("PlacementCompleteNotice",canvasObject.transform,new Vector2(800,70),new Vector2(0,330));toastPanel.AddComponent<Image>().color=new Color(1,.9f,.95f,.96f);toastPanel.GetComponent<Image>().raycastTarget=false;toastText=Label("Notice",toastPanel.transform,"",new Vector2(780,65),Vector2.zero,30);toastPanel.SetActive(false);
  if(!EventSystem.current)new GameObject("CandyExchangeEventSystem",typeof(EventSystem),typeof(StandaloneInputModule));
 }
 [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)] static void Register(){SceneManager.sceneLoaded-=Setup;SceneManager.sceneLoaded+=Setup;}
 static void Setup(Scene scene,LoadSceneMode mode){foreach(var root in scene.GetRootGameObjects())foreach(var motor in root.GetComponentsInChildren<PrototypePlayerMotor>(true))if(!motor.GetComponent<CandyExchangeController>())motor.gameObject.AddComponent<CandyExchangeController>();}
}
}
