using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
namespace GirlsFall {
 [DefaultExecutionOrder(80)]
 public sealed class GameplayMenuController:MonoBehaviour {
  [Header("ポーズ画面の参照")]
  [Tooltip("ポーズ時・タイトル復帰前に現在の位置や落下状態を保存するAutoSaveControllerです。")]
  public AutoSaveController autosave;
  [Tooltip("Escで表示・非表示を切り替えるポーズパネルです。ゲームに戻る・オプション・タイトル復帰のボタンを含みます。")]
  public GameObject panel;
  [Tooltip("ポーズを閉じ、停止前の移動・カメラ操作と時間の進みを復元するボタンです。")]
  public Button resumeButton;
  [Tooltip("現在の進行を保存してからタイトルへ戻るボタンです。保存に失敗した場合はゲームSceneにとどまります。")]
  public Button titleButton;
  [Tooltip("旧メニュー用のゲーム終了ボタン参照です。現行の3項目メニューでは未使用のため空欄です。設定した場合は進行保存後に終了します。")]
  public Button quitButton;
  [Tooltip("ポーズを維持したまま、タイトルと共通のオプション画面を開くボタンです。")]
  public Button optionsButton;
  [Tooltip("ポーズ中に表示するOptionsMenuControllerです。保存先と設定値はタイトル側のオプションと共有します。")]
  public OptionsMenuController options;
  [Tooltip("進行保存やScene遷移に失敗した理由を表示するTextMeshProです。")]
  public TMP_Text message;
  [Header("停止するゲーム操作")]
  [Tooltip("ポーズ中に停止する操作用コンポーネント一覧です。移動・カメラ等を指定し、再開時には停止前の有効状態へ戻します。")]
  public Behaviour[] gameplayControls=Array.Empty<Behaviour>();
  [Tooltip("既存スタートへ戻る確認画面を開くボタンです。未設定なら既存ボタンの見た目を使って自動生成します。")] public Button returnStartButton;
  public bool IsReturnConfirmationOpen => returnConfirmation && returnConfirmation.activeSelf;
  GameObject returnConfirmation;
  public bool IsPaused {get;private set;}
  public bool IsBusy=>busy;
  bool busy;float priorTimeScale=1;
  readonly List<Behaviour> pausedControls=new List<Behaviour>();
  readonly List<bool> priorEnabled=new List<bool>();
  void Awake(){
   BuildReturnUI();
   panel.SetActive(false);if(options)options.gameObject.SetActive(false);
   resumeButton.onClick.AddListener(()=>Pause(false));titleButton.onClick.AddListener(ReturnToTitle);
   if(optionsButton)optionsButton.onClick.AddListener(OpenOptions);
   if(quitButton&&quitButton!=optionsButton)quitButton.onClick.AddListener(()=>{if(SaveProgress())GameSession.ExitApplication();});
  }
  void Update(){
   HandlePauseInput(Input.GetKeyDown(KeyCode.Escape));
   if(autosave&&!string.IsNullOrEmpty(autosave.Error)){
    if(!IsPaused)Pause(true);message.text=autosave.Error;
   }
  }
  public void HandlePauseInput(bool escape){
   if(!escape||busy)return;
   var exchange=UnityEngine.Object.FindFirstObjectByType<CandyExchangeController>();if(exchange&&(exchange.IsPlacing||exchange.IsShopOpen))return;
   if(IsReturnConfirmationOpen){CancelReturnToStart();return;}
   if(options&&options.gameObject.activeSelf){if(options.SaveSettings())options.gameObject.SetActive(false);return;}
   Pause(!IsPaused);
  }
  public void Pause(bool paused){
   if(busy||paused==IsPaused)return;
   if(!paused&&returnConfirmation)returnConfirmation.SetActive(false);
   IsPaused=paused;panel.SetActive(paused);
   if(paused){
    priorTimeScale=Time.timeScale;pausedControls.Clear();priorEnabled.Clear();
    foreach(var b in gameplayControls)if(b&&b!=this&&!pausedControls.Contains(b)){pausedControls.Add(b);priorEnabled.Add(b.enabled);b.enabled=false;}
    Time.timeScale=0;Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    SaveProgress();
   }else{
    if(options)options.gameObject.SetActive(false);
    Time.timeScale=priorTimeScale;
    for(int i=0;i<pausedControls.Count;i++)if(pausedControls[i])pausedControls[i].enabled=priorEnabled[i];
    // The existing orbit camera captures on its next LateUpdate, discarding warp deltas.
    Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    foreach(var b in pausedControls)if(b is OnlyUpPrototype.ThirdPersonOrbitCamera && b.enabled)StartCoroutine(RecaptureAfterResume((OnlyUpPrototype.ThirdPersonOrbitCamera)b));
   }
  }
  IEnumerator RecaptureAfterResume(OnlyUpPrototype.ThirdPersonOrbitCamera camera){
   yield return null;
   if(!IsPaused&&!busy&&isActiveAndEnabled&&camera&&camera.enabled){camera.enabled=false;camera.enabled=true;}
  }
  public void OpenOptions(){
   if(busy||!options)return;
   if(!IsPaused)Pause(true);
   options.Show();
  }
  public void RequestReturnToStart(){
   if(busy)return;if(!IsPaused)Pause(true);returnConfirmation.SetActive(true);
  }
  public void CancelReturnToStart(){if(returnConfirmation)returnConfirmation.SetActive(false);}
  public bool ConfirmReturnToStart(){
   if(busy||!IsPaused||!IsReturnConfirmationOpen)return false;
   OnlyUpPrototype.PrototypePlayerMotor motor=null;
   if(autosave)motor=autosave.GetComponent<OnlyUpPrototype.PrototypePlayerMotor>();
   if(!motor)foreach(var control in gameplayControls)if(control is OnlyUpPrototype.PrototypePlayerMotor){motor=(OnlyUpPrototype.PrototypePlayerMotor)control;break;}
   var respawn=motor?motor.GetComponent<OnlyUpPrototype.StageRespawn>():null;
   string error=null;
   if(!respawn||!respawn.TryManualReturn(out error)){CancelReturnToStart();message.text=error??"既存のスタート地点を参照できません。";return false;}
   CancelReturnToStart();message.text="";Pause(false);return true;
  }
  Button ReturnButton(string name,Transform parent,Vector2 position,Vector2 size,string text,UnityEngine.Events.UnityAction action){
   var button=Instantiate(resumeButton,parent,false);button.name=name;button.onClick=new Button.ButtonClickedEvent();button.onClick.AddListener(action);
   var rect=(RectTransform)button.transform;rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.anchoredPosition=position;rect.sizeDelta=size;
   var label=button.GetComponentInChildren<TMP_Text>();label.text=text;label.enableAutoSizing=true;label.fontSizeMin=20;label.fontSizeMax=34;return button;
  }
  void BuildReturnUI(){
   if(!returnStartButton){
    var card=(RectTransform)resumeButton.transform.parent;card.sizeDelta=new Vector2(card.sizeDelta.x,Mathf.Max(card.sizeDelta.y,780));
    var messageRect=message.rectTransform;messageRect.anchoredPosition=new Vector2(messageRect.anchoredPosition.x,-285);messageRect.sizeDelta=new Vector2(messageRect.sizeDelta.x,100);
    returnStartButton=ReturnButton("ReturnToStartButton",card,new Vector2(0,-180),((RectTransform)resumeButton.transform).sizeDelta,"スタート地点に戻る",RequestReturnToStart);
   }else returnStartButton.onClick.AddListener(RequestReturnToStart);
   returnConfirmation=new GameObject("ReturnToStartConfirmation",typeof(RectTransform),typeof(Image));returnConfirmation.transform.SetParent(returnStartButton.transform.parent.parent,false);
   var overlay=(RectTransform)returnConfirmation.transform;overlay.anchorMin=Vector2.zero;overlay.anchorMax=Vector2.one;overlay.offsetMin=overlay.offsetMax=Vector2.zero;returnConfirmation.GetComponent<Image>().color=new Color(.2f,.12f,.2f,.65f);
   var dialog=new GameObject("ConfirmationCard",typeof(RectTransform),typeof(Image));dialog.transform.SetParent(returnConfirmation.transform,false);
   var rect=(RectTransform)dialog.transform;rect.anchorMin=rect.anchorMax=new Vector2(.5f,.5f);rect.sizeDelta=new Vector2(780,330);dialog.GetComponent<Image>().color=new Color(1,.96f,.98f);
   // The original pause layout already scales a 1920x1080 design. Reuse its scaling for the modal card.
   rect.localScale=Vector3.one;
   var title=new GameObject("ConfirmationText",typeof(RectTransform),typeof(TextMeshProUGUI));title.transform.SetParent(dialog.transform,false);var titleRect=(RectTransform)title.transform;titleRect.sizeDelta=new Vector2(730,90);titleRect.anchoredPosition=new Vector2(0,65);var label=title.GetComponent<TMP_Text>();label.font=resumeButton.GetComponentInChildren<TMP_Text>().font;label.fontSize=34;label.color=new Color(.4f,.15f,.28f);label.alignment=TextAlignmentOptions.Center;label.text="スタート地点に戻りますか？";
   ReturnButton("Yes",dialog.transform,new Vector2(-175,-65),new Vector2(280,75),"はい",()=>ConfirmReturnToStart());
   ReturnButton("No",dialog.transform,new Vector2(175,-65),new Vector2(280,75),"いいえ",CancelReturnToStart);
   returnConfirmation.SetActive(false);
  }
  bool SaveProgress(){
   if(!autosave){message.text="検証シーンのため保存されません。";return true;}
   if(!autosave.CanSave){message.text=autosave?autosave.Error:"セーブ機能が見つかりません。";return false;}
   if(!autosave.SaveNow()){message.text=autosave.Error;return false;}
   message.text="";return true;
  }
  public void ReturnToTitle(){
   if(busy)return;
   if(!IsPaused)Pause(true);
   if(!SaveProgress())return;
   SaveDataManager.Instance.Flush();
   if(!GameSettingsManager.Instance.Save(out string error)){message.text=error;return;}
   busy=true;GameSession.ReturningToTitle();StartCoroutine(LoadTitle());
  }
  IEnumerator LoadTitle(){
   AsyncOperation load=null;
   try{load=SceneManager.LoadSceneAsync(GameSession.TitleScene);}catch(Exception){}
   if(load==null){busy=false;GameSession.Cancel();message.text="タイトル画面を読み込めません。";yield break;}
   while(!load.isDone)yield return null;
  }
  void OnDestroy(){Time.timeScale=1;}
 }
}