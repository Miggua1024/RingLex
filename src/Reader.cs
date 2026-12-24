using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Drawing;
using System.Windows.Forms;
using System.Diagnostics;
using System.Collections.Generic;
using System.Runtime.InteropServices;
namespace Ring {
 internal partial class Reader:Form {
  Preferences opt=Store.Load<Preferences>("settings.dat").Normalize();
  List<Saved> saved=Store.Load<List<Saved>>("book.dat");
  readonly Voice voice=new Voice();
  CancellationTokenSource run;
  NotifyIcon tray;ContextMenuStrip menu;ToolTip tips;
  bool pinned,dialog,alive,editing,transient,exiting,compact;
  Panel body,view,home,output,editor,bottom;
  Label dictionaryTitle,status,usageStatus,pronounce,source,heading,subtitle;
  TranslationMode mode=TranslationMode.Auto;
  Leaf sourceLanguage,targetLanguage,swapLanguages;
  Leaf gear,pin,book,submit,collect,playUK,playUS,playSlow,plain,copy,clear;
  HintBox input,content;
  string word="",last="",raw="";
  string failed="";
  const int AudioStep=Inner/2+4,AudioWidth=Inner-AudioStep;
  Pronunciation sounds;
  int selectedReading;
  string[] variants;
  string general="",originalIPA="";
  int generation=0;
  // All pages share a 3:4 window. Keep space for a scrollbar on long entries.
  const int W=420,H=560,Banner=154,MarginX=18,Inner=W-2*MarginX,PageWidth=Inner-20;
  const int DetailStep=PageWidth/2+4,DetailWidth=PageWidth-DetailStep;
  const int ToolStep=33,ToolsLeft=W-5*ToolStep-43;
  public Reader(){
   using(var g=Graphics.FromHwnd(IntPtr.Zero))Pal.Scale=Math.Min(g.DpiX/96f,Math.Min(Screen.PrimaryScreen.WorkingArea.Height/(H+28f),Screen.PrimaryScreen.WorkingArea.Width/(W+18f)));
   AutoScaleMode=AutoScaleMode.None;FormBorderStyle=FormBorderStyle.None;ShowInTaskbar=false;StartPosition=FormStartPosition.Manual;Text="戒语 · RingLex";
   Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);DoubleBuffered=true;KeyPreview=true;BackColor=Pal.Base;
   ClientSize=new Size(Pal.D(W),Pal.D(H));Font=Pal.F(13);
   Deactivate+=(o,e)=>{if(alive&&transient&&!pinned&&!dialog&&view==null&&Visible&&!exiting)Dismiss();};
   FormClosing+=(o,e)=>{if(e.CloseReason==CloseReason.UserClosing&&!exiting){e.Cancel=true;Dismiss();}};
  }
  void EnsureUI(){
   if(body!=null)return;
   tips=new ToolTip{InitialDelay=400,ReshowDelay=200};
   top=new Head{Scene=Scene};Pal.Place(this,top,0,0,W,Banner);
   scenery=IconButton(top,"\uE91B","切换背景",ToolsLeft,CycleScene);
   fold=IconButton(top,"\uECCA","收起至悬浮图标",ToolsLeft+4*ToolStep,()=>FloatMode(true));
   pin=IconButton(top,"\uE718","窗口置顶",ToolsLeft+ToolStep,()=>{pinned=!pinned;TopMost=pinned;pin.Picked=pinned;pin.Invalidate();});
   book=IconButton(top,"\uE8F1","生词本",ToolsLeft+2*ToolStep,()=>{if(view==null)ShowBook();else Back();});
   gear=IconButton(top,"\uE713","偏好设置",ToolsLeft+3*ToolStep,()=>{if(view==null)Settings();else Back();});
   IconButton(top,"\uE711","最小化至系统托盘",ToolsLeft+5*ToolStep,()=>{if(view!=null)Back();else FloatMode(false);});
   body=Pal.Panel(this,0,Banner,W,H-Banner,Pal.Base);
   BuildUI();
  }
  Leaf IconButton(Control p,string glyph,string hint,int x,Action act){
   var b=Pal.Button(p,glyph,x,8,30,30,act,5,15);b.Font=Pal.F(15,false,"Segoe MDL2 Assets");tips.SetToolTip(b,hint);b.AccessibleName=hint;return b;
  }
  internal void Start(bool background){
   menu=new ContextMenuStrip{Renderer=new DarkRenderer(),ShowImageMargin=false,Font=Pal.F(13)};
   menu.Items.Add("打开戒语",null,(s,e)=>Manual());
   menu.Items.Add("截图翻译",null,(s,e)=>TakeShot());
   menu.Items.Add("生词本",null,(s,e)=>{Manual();ShowBook();});
   menu.Items.Add("偏好设置",null,(s,e)=>{Manual();Settings();});
   floating=menu.Items.Add("显示悬浮图标",null,(s,e)=>FloatMode(ring==null||!ring.Visible));
   menu.Opening+=(s,e)=>{floating.Text=ring!=null&&ring.Visible?"隐藏悬浮图标":"显示悬浮图标";floating.Enabled=view==null&&!dialog;};
   menu.Items.Add("退出戒语",null,(s,e)=>ExitApp());
   tray=new NotifyIcon{Icon=Icon,Text="戒语 · RingLex",ContextMenuStrip=menu,Visible=true};
   tray.MouseClick+=(s,e)=>{if(e.Button==MouseButtons.Left)Manual();};
   alive=true;SetupKeys();
   if(!background||failed!="")Manual();else if(Environment.GetCommandLineArgs().Contains("--ring"))FloatMode(true);
  }
  protected override void OnHandleCreated(EventArgs e){
   base.OnHandleCreated(e);int corner=2;Native.DwmSetWindowAttribute(Handle,33,ref corner,4);
   int color=0x304056;Native.DwmSetWindowAttribute(Handle,34,ref color,4);
  }
  void QueueSelection(IntPtr source){
   if(IsDisposed||source==IntPtr.Zero||source==Handle)return;
   BeginInvoke((Action)(()=>{
    if(!exiting&&view==null&&!dialog&&Native.GetForegroundWindow()==source)CaptureText(source);
   }));
  }
  void SetupKeys(){
   for(int i=0;i<3;i++)Native.UnregisterHotKey(Handle,101+i);
   var taken=new List<string>();
   for(int i=0;i<3;i++)if(!Native.Add(Handle,i,opt.Keys[i]))taken.Add(opt.Keys[i]);
   if(!Native.SetDrag(opt.Gesture,QueueSelection))taken.Add("Alt 划词");
   failed=taken.Count==0?"":"快捷键不可用 · "+String.Join("、",taken);
   if(body!=null){RefreshHelp();if(failed!="")Message(failed);}
  }
  protected override void WndProc(ref Message m){
   if(alive&&!dialog&&!exiting){
    if(m.Msg==Native.Wake){Manual();return;}
    if(m.Msg==0x312){
     var target=Native.GetForegroundWindow();int id=m.WParam.ToInt32();
     if(view!=null&&id!=103)return;
     if(id==101){
      if(target==Handle){string sel=input.SelectedText.Length>0?input.SelectedText:content.SelectedText;if(sel.Length>0)Query(sel);else Query(input.Text);}
      else CaptureText(target);
     }
     if(id==102)TakeShot();
     if(id==103)Manual();
     return;
    }
   }
   base.WndProc(ref m);
  }
  bool scaling;
  void SetDisplayScale(Point p, Rectangle area){
    float target=Math.Min(Native.ScaleAt(p),Math.Min(area.Height/(H+28f),area.Width/(W+18f)));
    if(scaling||Math.Abs(target-Pal.Scale)<0.001f||view!=null)return;
    scaling=true;SuspendLayout();
    try{
     float prior=Pal.Scale;Pal.Scale=target;
     if(body!=null)ResizeChildren(this,prior);
     Font=Pal.F(13);if(menu!=null)menu.Font=Pal.F(13);
     ClientSize=new Size(Pal.D(W),Pal.D(H));
     if(body!=null){
      LayoutResultAtScale(word!="");
     }
    }finally{ResumeLayout();scaling=false;}
  }
  void ResizeChildren(Control root,float prior){
    foreach(Control c in root.Controls){
     c.SuspendLayout();ResizeChildren(c,prior);
     var font=c.Font;
     if(c is Label||c is Leaf||c is TextBox)c.Font=Pal.F((float)Math.Round(font.Size/prior,2),font.Bold,font.Name);
     if(c.Tag is Rectangle){
       var bounds=(Rectangle)c.Tag;c.SetBounds(Pal.D(bounds.X),Pal.D(bounds.Y),Pal.D(bounds.Width),Pal.D(bounds.Height));
     }
     c.ResumeLayout();c.Invalidate();
    }
  }
  protected override void OnResizeEnd(EventArgs e){
    base.OnResizeEnd(e);if(!Visible||scaling||view!=null)return;
    var p=new Point(Left+Width/2,Top+Height/2);var area=Screen.FromPoint(p).WorkingArea;
    SetDisplayScale(p,area);
    Location=new Point(Math.Max(area.Left,Math.Min(Left,area.Right-Width)),Math.Max(area.Top,Math.Min(Top,area.Bottom-Height)));
  }
  void ShowHere(bool near,Point? origin=null){
    if(ring!=null)ring.Hide();
    var p=origin??Cursor.Position;
    if(pinned&&Visible)p=new Point(Left+Width/2,Top+Height/2);
    var r=Screen.FromPoint(p).WorkingArea;
    SetDisplayScale(p,r);EnsureUI();
    if(!Visible||!pinned){
     int x=near?p.X+16:r.Left+(r.Width-Width)/2,y=near?p.Y+20:r.Top+(r.Height-Height)/2;
     if(near&&x+Width>r.Right)x=p.X-Width-14;
     if(near&&y+Height>r.Bottom)y=p.Y-Height-16;
     Location=new Point(Math.Max(r.Left,Math.Min(r.Right-Width,x)),Math.Max(r.Top,Math.Min(r.Bottom-Height,y)));
    }
    transient=near;
    if(!Visible)Show();
    TopMost=true;Activate();Native.SetForegroundWindow(Handle);TopMost=pinned;
  }
  void GoHome(){
   transient=false;
   Back();
   ClearText();
   content.Clear();
   heading.Text=subtitle.Text="";
  }
  void Manual(){
   if(dialog)return;
   EnsureUI();
   Back();Compact(false);ShowHere(false);input.Focus();input.SelectAll();
   if(failed!="")Message(failed);
  }
  void Dismiss(){
   Cancel();transient=false;Hide();if(view!=null)Back();ShowRing();
  }
  void ExitApp(){exiting=true;alive=false;Cancel();tray.Visible=false;Application.Exit();}
  protected override void Dispose(bool disposing){
   if(disposing&&!IsDisposed){
    if(ring!=null)ring.Dispose();
    Cancel();voice.Dispose();if(tips!=null)tips.Dispose();
    if(tray!=null){Native.SetDrag(false,null);if(IsHandleCreated)for(int i=0;i<3;i++)Native.UnregisterHotKey(Handle,101+i);
      tray.Dispose();menu.Dispose();}
   }
   base.Dispose(disposing);
  }
  bool translating;
  void SetTranslating(bool busy){
   translating=busy;
   if(submit!=null&&!submit.IsDisposed)submit.Text=busy?"取消":"翻译";
  }
  void Cancel(){
   ++generation;Selection.CancelPending();
   if(run!=null){run.Cancel();run.Dispose();run=null;}
   if(translating&&word!=""&&last==""&&content!=null&&!content.IsDisposed)content.Text="暂无中文释义";
   StopLookup();voice.Stop();
   SetTranslating(false);
  }
  async void CaptureText(IntPtr target){
   Cancel();int id=generation;
   try{
    string text=await Selection.Read(target);
    if(id!=generation||dialog||view!=null)return;
    if(String.IsNullOrWhiteSpace(text))throw new InvalidOperationException("未读取到所选文字，请使用截图翻译或手动粘贴。");
    ShowHere(true); Query(text);
   }catch(Exception e){
    if(id!=generation||exiting||dialog||view!=null||Native.GetForegroundWindow()!=target)return;
    if(e is InvalidOperationException&&e.Message==Selection.Changed)return;
    // A failed lookup must not steal focus or erase an earlier result.
    string reason=e is InvalidOperationException?e.Message:"无法读取所选文字，请重新选择或使用截图翻译。";
    if(Visible&&status!=null)Message(reason);
    else if(tray!=null)tray.ShowBalloonTip(2300,"戒语 · 划词失败",reason,ToolTipIcon.Info);
   }
  }
  async void TakeShot(){
   if(dialog||view!=null)return;
   var savedBounds=Bounds;bool wasTransient=transient;
   Cancel();int id=generation;bool was=Visible,fromRing=ring!=null&&ring.Visible;dialog=true;Hide();if(fromRing)ring.Hide();
   try{
    await Task.Delay(110);Native.DwmFlush();
    if(id!=generation)return;
    using(var snip=new Snip()){
     snip.ShowDialog();
     if(snip.Crop==null){
      if(was){Bounds=savedBounds;transient=wasTransient;Show();Activate();Native.SetForegroundWindow(Handle);}
      return;
     }
     using(var image=snip.Crop){
      ShowHere(true,snip.PickPoint);ClearText();id=generation;Message("正在识别文字…");
      string text=await Ocr.Read(image);
      if(id==generation&&Visible){
       if(String.IsNullOrWhiteSpace(text))Message("未识别到文字，请放大后重新框选");
       else Query(text);
      }
     }
    }
   }catch(Exception ex){if(id==generation&&!exiting){ShowHere(false);Message(ex is InvalidOperationException?ex.Message:"文字识别失败，请重新框选");}}
   finally {dialog=false;if(!Visible&&(fromRing||was||id!=generation))ShowRing();}
  }
  protected override void OnKeyDown(KeyEventArgs e){
   if(view==null&&!input.Focused&&e.KeyData==Keys.Space&&word!=""){
     e.SuppressKeyPress=true;Speak(lastAccent,false);return;
   }
   base.OnKeyDown(e);
  }
  protected override bool ProcessCmdKey(ref Message m,Keys k){
    if(k==(Keys.Alt|Keys.Home)){GoHome();return true;}
    if(k==Keys.Escape){if(view!=null)Back();else Dismiss();return true;}
    if(view==null){
     if(k==Keys.Enter&&input.Focused){Query(input.Text);return true;}
     if(k==(Keys.Control|Keys.Enter)&&input.Focused){TranslateSelection();return true;}
     if(k==Keys.Space&&!input.Focused&&word!=""){
       if(playUK.Focused){Speak("uk",false);return true;}
       if(readings!=null)for(int row=0;row<2;row++)for(int col=0;col<2;col++)
         if(listen[row,col].Focused){ReadSense(row,col);return true;}
       Speak(playUS.Focused?"us":lastAccent,false);return true;
     }
     if(k==(Keys.Control|Keys.L)){EditOriginal();return true;}
     if(k==(Keys.Control|Keys.D)&&last!=""){ToggleSave();return true;}
    }
    return base.ProcessCmdKey(ref m,k);
  }
  void Message(string s){
   var line=usageStatus??status;line.Text=s;tips.SetToolTip(line,s);
  }
  void Edit(string s){editing=true;input.Text=TextTools.Lines(s);input.SelectionStart=0;input.ScrollToCaret();editing=false;UpdateDirection();}
  void ClearText(){Cancel();Edit("");ResetView();input.Focus();}
  void ResetView(){
   ClearEntry();last=word=raw="";Compact(false);home.Visible=true;output.Visible=false;Message(failed==""?DefaultStatus():failed);
  }
  string DefaultStatus(){return opt.Active=="Offline"?"仅使用本地资源":opt.Fallback()?"备用翻译源  ·  Google":"";}
  bool ToChinese(string text){
   return mode==TranslationMode.Auto?TextTools.IsEnglish(text):mode==TranslationMode.EnglishToChinese;
  }
  void SelectDirection(TranslationMode next){
   if(mode!=next){
    Cancel();mode=next;ResetView();UpdateDirection();directions.Invalidate();
   }
   input.Focus();
  }
  void UpdateDirection(){
   bool en=ToChinese(input.Text);
   string from=en?"英语":"简体中文";
   sourceLanguage.Text=mode==TranslationMode.Auto
     ?(input.TextLength==0?"自动识别":(en?"英语":"中文")+" (自动)"):from;
   targetLanguage.Text=en?"简体中文":"英语";
   sourceLanguage.AccessibleName="选择原文语言，当前"+sourceLanguage.Text;
   targetLanguage.AccessibleName="选择译文语言，当前"+targetLanguage.Text;
  }
  ContextMenuStrip DirectionMenu(){
   var list=new ContextMenuStrip{Renderer=new DarkRenderer(),ShowImageMargin=false,Font=Pal.F(13)};
   var labels=new[]{"自动识别","英语    →    简体中文","简体中文    →    英语"};
   for(int i=0;i<labels.Length;i++){
    var choice=(TranslationMode)i;
    var item=list.Items.Add((mode==choice?"  ✓    ":"        ")+labels[i],null,(s,e)=>SelectDirection(choice));
    item.Padding=new Padding(Pal.D(4),Pal.D(6),Pal.D(12),Pal.D(6));
    item.AccessibleName=labels[i]+(mode==choice?"，已选中":"");
   }
   return list;
  }
  void PickDirection(){
   var choices=DirectionMenu();
   choices.Closed+=(s,e)=>{if(IsHandleCreated)BeginInvoke((Action)(()=>choices.Dispose()));};
   choices.Show(directions,0,directions.Height);
  }
  bool ContextProvider { get { return opt.Active=="DeepL"||opt.Active=="OpenAI"; } }
  void TranslateSelection(){
   string selected=input.SelectedText.Trim();
   if(selected.Length==0||selected.Length>128||selected==input.Text.Trim()){
    Message("请选择原文中的词或短语（限 128 个字符）");input.Focus();return;
   }
   if(ContextProvider){
    int start=Math.Max(0,input.SelectionStart-500);
    int end=Math.Min(input.TextLength,input.SelectionStart+input.SelectionLength+500);
    Query(selected,force:true,context:input.Text.Substring(start,end-start));
    return;
   }
   var phrase=Terms.InContext(input.Text,input.SelectionStart,input.SelectionLength);
   var entry=Lexicon.Lookup(phrase);
   string reverse=Terms.Reverse(selected);
   if(entry==null&&reverse==null){Message("本地词典未收录所选内容");input.Focus();return;}
   Cancel();ResetView();
   if(entry!=null)Present(phrase,entry.Word,entry.Meaning,"本地词典");
   else Present(selected,"",reverse,"本地词典");
   Message("Ctrl + L  返回原文");
  }
  internal async void Query(string text,bool force=false,bool englishWord=false,string context=null){
    Cancel();int id=generation;
    var q=TextTools.Clean(text,opt.Merge);if(context==null)Edit(q);ResetView();
    if(q.Length==0){input.Focus();return;}
    submit.Focus();
    var cfg=opt.Get(opt.Active);
    run=new CancellationTokenSource();var ct=run.Token;
    // Explicit dictionary actions always look up English, independent of the editor.
    bool toChinese=englishWord||ToChinese(context??q);
    if(!force&&!toChinese&&q.Length<=128){
      string term=Terms.Reverse(q);
      if(term!=null){Present(q,"",term,"本地词典");return;}
    }
    if(!force&&q.Length<=128&&toChinese){
      Entry item=Lexicon.Lookup(q);
      if(item!=null){Present(q,item.Word,item.Meaning,"本地词典");return;}
    }
    string termToLookUp=!force&&toChinese&&TextTools.Single(q)?q.TrimEnd('.',',','!','?',':',';'):"";
    bool hasWord=Webster.Enabled(opt,termToLookUp);
    if(hasWord){
     // An unavailable translation provider must not block a dictionary lookup.
     Present(q,termToLookUp,"","");
     collect.Visible=copy.Visible=false;
     content.Text="正在查询中文释义…";
    }else Message("正在翻译…");
    SetTranslating(true);
    try{
     string answer=await TextTools.Translate(q,cfg,ct,toChinese,context);
     if(id!=generation)return;
     if(hasWord){
      last=general=answer;content.Text=TextTools.Lines(answer);
      collect.Visible=copy.Visible=true;Mark();
     }else Present(q,termToLookUp,answer,
       context!=null?"语境翻译 · "+opt.Active:opt.Fallback()?"在线翻译":Preferences.Label(opt.Active));
    } catch(OperationCanceledException){}catch(Exception e){
     if(id==generation){
      if(hasWord){content.Text="暂无中文释义";return;}
      home.Visible=false;output.Visible=true;LayoutResult(false);
      heading.Text="翻译失败";content.Text=TextTools.Lines(e is InvalidOperationException?e.Message:"无法连接翻译服务，请检查网络设置。");
      copy.Visible=collect.Visible=playUS.Visible=plain.Visible=false;
      Message(opt.Active=="Offline"?"当前为离线模式":"请重试或切换翻译源");
     }
    }finally{if(id==generation)SetTranslating(false);}
  }
  void ShowSounds(){
   sounds=Pronunciation.For(word);
   variants=Pronunciation.Variants(word);
   pronounce.Text=originalIPA==""?"":"/"+originalIPA.Trim('/')+"/";
   tips.SetToolTip(pronounce,pronounce.Text);
   UpdateSoundButtons();
  }
  void UpdateSoundButtons(){
   LayoutPhonetics();
   BindWordAudio(playUK,"uk");BindWordAudio(playUS,"us");
   playSlow.Enabled=playUK.Enabled||playUS.Enabled;
   if(!playUS.Enabled)lastAccent="uk";else if(!playUK.Enabled)lastAccent="us";
  }
  void BindWordAudio(Leaf b,string accent){
   string provider=voice.Source(word,sounds,accent,opt);
   b.Enabled=provider!=""||accent=="us"&&loadingWord;
   b.Cursor=b.Enabled?Cursors.Hand:Cursors.Default;
   b.AccessibleName=(accent=="uk"?"英音":"美音")+" "+sounds.Ipa(accent)+" "+provider;
   tips.SetToolTip(b,b.Enabled?b.AccessibleName:"暂无对应发音");
  }
  void Present(string q,string lemma,string meaning,string provider){
   ClearEntry();
   raw=q;word=lemma??"";last=general=meaning;lastAccent="us";
   bool isWord=word.Length>0;
   home.Visible=false;output.Visible=true;
   heading.Text=isWord?word:"译文";
   tips.SetToolTip(heading,heading.Text);
   if(isWord){
    originalIPA=(Lexicon.Lookup(word)??new Entry()).Phonetic??"";
    ShowSounds();
   }
   LayoutResult(isWord);Compact(isWord);
   subtitle.Text=provider;
   content.Text=TextTools.Lines(last);content.SelectionStart=0;content.ScrollToCaret();
   Mark();
   Message(isWord?"空格键  重播   ·   Ctrl + D  收藏":"双击英文单词查询释义");
   if(isWord){
    ReplayButton().Focus();
    if(Webster.Enabled(opt,word))LoadEntry(true);
    else if(opt.AutoRead&&playSlow.Enabled)Speak(lastAccent,false);
   }
  }
  async void Speak(string accent,bool slow){
   lastAccent=accent;
   if(loadingWord){
    pendingPlay=accent=="us";pendingSlow=slow;autoPlayWord=false;
    if(pendingPlay){Message("正在查询韦氏词典…");return;}
   }
   await voice.Say(word==""?raw:word,accent,slow,word==""?null:sounds,opt,Message);
  }
  void Mark(){collect.Text=saved.Any(a=>a.Q==raw)?"★  已收藏":"☆  收藏";collect.Picked=collect.Text.StartsWith("★");collect.Invalidate();}
  void ToggleSave(){
   if(last=="")return;
   var prev=saved.Find(a=>a.Q==raw);bool add=prev==null;
   if(add)saved.Insert(0,new Saved{Q=raw,Word=word,A=last});else saved.Remove(prev);
   try{Store.Save("book.dat",saved);Message(add?"已加入生词本":"已从生词本移除");}
   catch{if(add)saved.RemoveAt(0);else saved.Insert(0,prev);Message("生词本保存失败，请检查写入权限");}
   Mark();
  }
 }
 internal class Saved {
  public string Q,Word,A;
  // Older versions saved the entire bilingual card. Keep the original note intact.
  string display;
  public string DisplayText(){
   if(display!=null)return display;
   if(String.IsNullOrEmpty(Word))return A??"";
   var local=Lexicon.Lookup(Word);
   return display=local==null?A??"":local.Meaning;
  }
 }
}
