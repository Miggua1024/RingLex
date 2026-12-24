using System;
using System.Linq;
using System.Drawing;
using System.Windows.Forms;
namespace Ring {
 internal partial class Reader {
  KeyGuide guide;
  Panel directions;
  Leaf contextual;
  Panel sensePanel;
  Leaf usageButton,webster;
  readonly Ink[] examplesBySound=new Ink[2];
  int dividerY;
  readonly Label[] definitions=new Label[2];
  int PhoneticTop{get{return compact?51:41;}}
  int DefinitionTop{get{return compact?99:77;}}
  void PlaceAudio(Leaf button,int column,int y){
   button.SetBounds(Pal.D(column*AudioStep),Pal.D(y),Pal.D(AudioWidth),Pal.D(30));
  }
  readonly Leaf[,] listen=new Leaf[2,2];
  Pronunciation[] readings;
  string lastAccent="us";
  Leaf ReplayButton(){
   if(readings==null)return lastAccent=="uk"?playUK:playUS;
   if(selectedReading>1)return usageButton;
   var key=listen[selectedReading,lastAccent=="uk"?0:1];
   return key.Enabled?key:usageButton;
  }
  void BuildReadings(){
   usageButton=Pal.Button(output,"用法与例句  ›",Inner-116,3,116,33,ShowUsage,4,13);
   usageButton.Visible=false;
   sensePanel=Pal.Panel(output,0,38,Inner,124,Pal.Base);
   sensePanel.Visible=false;
   sensePanel.Paint+=(sender,e)=>{
    using(var p=new Pen(Pal.Hex("383831")))e.Graphics.DrawLine(p,Pal.D(3),Pal.D(dividerY),Pal.D(Inner-3),Pal.D(dividerY));
   };
   for(int i=0;i<2;i++){
    examplesBySound[i]=(Ink)Pal.Label(sensePanel,"",4,0,Inner-6,22,14,Pal.Dim,false,"Segoe UI");
    definitions[i]=Pal.Label(sensePanel,"",3,0,Inner-6,26,16,Pal.Light);
    for(int j=0;j<2;j++){
     int row=i,accent=j;
     listen[i,j]=Pal.Button(sensePanel,"",j*AudioStep,0,AudioWidth,30,
       ()=>ReadSense(row,accent),9,15);
    }
   }
  }
  void ArrangeReadings(){
   int readingStep=compact?116:61;
   sensePanel.SetBounds(0,Pal.D(PhoneticTop),Pal.D(Inner),Pal.D(2*readingStep-2));
   for(int i=0;i<2;i++){
    var sample=compact?readings[i].Preview.FirstOrDefault(s=>s.Example!=""):null;
    int y=i*readingStep;
    for(int j=0;j<2;j++)PlaceAudio(listen[i,j],j,y);
    definitions[i].Top=Pal.D(y+(compact?DefinitionTop-PhoneticTop-2:31));
    if(i==0)dividerY=compact?(sample==null?94:106):58;
    var sentence=examplesBySound[i];
    sentence.Visible=sample!=null;
    if(sample!=null){
     sentence.Text=sample.Example;sentence.Emphasis=word;sentence.Top=Pal.D(y+76);
     sentence.Font=Pal.F(14,false,"Segoe UI");FitLine(sentence,14);
    }
   }
   sensePanel.Invalidate();
  }
  void DisplayReadings(){
   ArrangeReadings();
   for(int i=0;i<2;i++){
    var reading=readings[i];
    definitions[i].Text=String.Join("    ",reading.Preview);
    definitions[i].AccessibleName=reading.Definition;
    tips.SetToolTip(definitions[i],reading.Definition);
    for(int j=0;j<2;j++)BindAudio(listen[i,j],reading,j,true);
   }
   subtitle.Visible=false;usageButton.Visible=true;
   usageButton.Text=readings.Length>2?"全部 "+readings.Length+" 种读音  ›":readings.Any(r=>r.Senses.Any(s=>s.Example!=""))?"用法与例句  ›":"读音与释义  ›";
   var active=readings[selectedReading];
   bool canUS=voice.Source(word,active,"us",opt)!="";
   if(voice.Source(word,active,lastAccent,opt)=="")lastAccent=canUS?"us":"uk";
   playSlow.Enabled=canUS||voice.Source(word,active,"uk",opt)!="";
   sensePanel.Visible=true;
   playUK.Visible=playUS.Visible=pronounce.Visible=content.Visible=content.Rail.Visible=false;
   tips.SetToolTip(playSlow,"慢速重播上次选中的读音");
  }
  void BindAudio(Leaf b,Pronunciation reading,int column,bool fixedColumn=false){
   string accent=column==0?"uk":"us";
   var source=voice.Source(word,reading,accent,opt);
   string ipa=reading.Ipa(accent);
   bool common=reading.Common!="";
   string label=column==0?"英":"美";
   if(common&&source=="")label=column==0&&voice.Source(word,reading,"us",opt)==""?"音":"";
   b.Text=label==""?"":ipa!=""?label+"  /"+ipa+"/":fixedColumn?label+"  —":"";
   b.Enabled=source!=""&&b.Text!="";
   b.Cursor=b.Enabled?Cursors.Hand:Cursors.Default;
   b.AccessibleName=reading.Definition+" "+b.Text+" "+source;
   string hint=ipa==""?"暂无对应"+(column==0?"英":"美")+"音":"/"+ipa+"/  ·  "+(b.Enabled?source:"仅音标");
   if(column==0&&ipa!=""&&!b.Enabled&&reading.UkClip!=""&&!opt.UseCommons)
    hint="/"+ipa+"/  ·  可在偏好设置中启用 Wikimedia Commons 录音";
   tips.SetToolTip(b,hint);
  }
  void ReadSense(int row,int accent){
   if(readings==null||row>=readings.Length)return;
   var chosen=readings[row];string region=accent==0?"uk":"us";
   if(voice.Source(word,chosen,region,opt)=="")return;
   selectedReading=row;lastAccent=region;sounds=chosen;playSlow.Enabled=true;
   Speak(lastAccent,false);
  }
  void EditOriginal(){Compact(false);input.Focus();input.SelectAll();}
  void Compact(bool on){
    if(on==compact)return;
    compact=on;
    SuspendLayout();body.SuspendLayout();
    editor.Visible=!on;
    dictionaryTitle.Visible=on;
    directions.Visible=!on;
    LayoutResultAtScale(word!="");
    clear.Text=on?"编辑":"清空";
    if(on){
     dictionaryTitle.Text=raw.ToLowerInvariant()!=word.ToLowerInvariant()?"英汉词典  ·  "+raw:"英汉词典";
     if(output.Visible)ReplayButton().Focus();
    }else UpdateDirection();
    body.ResumeLayout();ResumeLayout();
    if(Visible&&!on&&Left>-10000){
     var r=Screen.FromControl(this).WorkingArea;
     if(Bottom>r.Bottom)Top=Math.Max(r.Top,r.Bottom-Height-8);
    }
  }
  readonly string[][] samples={
    new[]{"hypothesis","read","credit card"},
    new[]{"whisper","dawn","starlight"},
    new[]{"evidence","model","significance"},
    new[]{"ancient","mist","fellowship"}};
  readonly Leaf[] sampleButtons=new Leaf[3];int sampleGroup=0;
  void NextExamples(){
   sampleGroup=(sampleGroup+1)%samples.Length;
   for(int i=0;i<3;i++)sampleButtons[i].Text=samples[sampleGroup][i];
  }
  void AddHomeButton(Control panel,int x,int y){
   var button=Pal.Button(panel,"\uE80F",x,y,30,28,GoHome,4,15);
   button.Font=Pal.F(15,false,"Segoe MDL2 Assets");
   button.Name="HomeButton";button.AccessibleName="返回主页";
   tips.SetToolTip(button,"返回主页  ·  Alt + Home");
  }
  void BuildUI(){
   dictionaryTitle=Pal.Label(body,"英汉词典",MarginX+2,1,Inner-146,30,13,Pal.Gold,true);
   dictionaryTitle.Visible=false;
   directions=Pal.Panel(body,MarginX-5,0,218,30,Pal.Base);
   directions.AccessibleName="翻译方向";
   sourceLanguage=Pal.Button(directions,"自动识别",0,0,90,30,PickDirection,7,13);
   swapLanguages=Pal.Button(directions,"",94,0,34,30,()=>SelectDirection(ToChinese(input.Text)?
      TranslationMode.ChineseToEnglish:TranslationMode.EnglishToChinese),8);
   targetLanguage=Pal.Button(directions,"简体中文",134,0,84,30,PickDirection,7,13);
   swapLanguages.AccessibleName="交换翻译方向";
   tips.SetToolTip(swapLanguages,"交换原文与译文语言");
   tips.SetToolTip(sourceLanguage,"选择原文语言");
   tips.SetToolTip(targetLanguage,"选择译文语言");
   var camera=Pal.Button(body,"截图",W-MarginX-125,0,61,30,TakeShot,0,13);
   camera.AccessibleName="截图翻译";
   clear=Pal.Button(body,"清空",W-MarginX-51,0,53,30,()=>{if(compact)EditOriginal();else ClearText();},0);
   var pad=Pal.Box(body,MarginX,36,Inner,116,Pal.Card);
   editor=(Panel)pad.Parent;
   input=Pal.Input(pad,"输入或粘贴原文…",5,7,Inner-37,54,16);
   input.AttachRail();
   input.AccessibleName="原文";
   input.TextChanged+=(s,e)=>{
     if(editing)return;Cancel();ResetView();UpdateDirection();
   };
   input.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Enter&&e.Shift){e.SuppressKeyPress=true;input.SelectedText="\r\n";}};
   source=Pal.Label(pad,"",4,67,Inner-219,34,12,Pal.Dim);
   contextual=Pal.Button(pad,"选词释义",Inner-210,67,89,34,TranslateSelection,0);
   source.Cursor=Cursors.Hand;source.Click+=(s,e)=>Settings();tips.SetToolTip(source,"设置翻译源");
   submit=Pal.Button(pad,"翻译",Inner-115,67,95,34,()=>{if(translating){Cancel();Message("已取消翻译");}else Query(input.Text);},2,14);
   home=Pal.Panel(body,MarginX,163,Inner,197,Pal.Base);
   Pal.Label(home,"离线词典",3,4,166,27,14,Pal.Light,true);
   Pal.Button(home,"更换示例",Inner-76,4,76,27,()=>NextExamples(),0,12);
   int pos=1;
   var examples=samples[0];
   int[] widths={126,95,Inner-239};
   for(int i=0;i<examples.Length;i++){
    int slot=i;var b=sampleButtons[i]=Pal.Button(home,examples[i],pos,41,widths[i],39,()=>Query(sampleButtons[slot].Text,englishWord:true),1,15);b.Font=Pal.F(15,false,"Segoe UI");pos+=widths[i]+8;
   }
   Pal.LineAt(home,3,101,Inner-6);
   guide=new KeyGuide{BackColor=Pal.Base};Pal.Place(home,guide,0,112,Inner,81);
   output=Pal.Panel(body,MarginX,161,Inner,204,Pal.Base);
   heading=Pal.Label(output,"",0,0,Inner-120,39,28,Pal.Light,false,"Segoe UI Semibold");
   subtitle=Pal.Label(output,"",Inner-116,3,116,35,12,Pal.Green);
   subtitle.TextAlign=ContentAlignment.MiddleRight;
   pronounce=Pal.Label(output,"",2,41,Inner-158,30,15,Pal.Dim,false,"Segoe UI");
   playUK=Pal.Button(output,"英音",0,43,AudioWidth,30,()=>Speak("uk",false),1);
   playUS=Pal.Button(output,"美音",AudioStep,43,AudioWidth,30,()=>Speak("us",false),1);
   playSlow=Pal.Button(output,"慢速",174,166,60,32,()=>Speak(lastAccent,true),0,13);
   tips.SetToolTip(playSlow,"慢速播放所选读音");
   content=Pal.Input(output,"",3,83,Inner-18,76,16);content.ReadOnly=true;content.AccessibleName="译文与释义";
   content.DoubleClick+=(s,e)=>{var a=content.SelectedText.Trim();if(TextTools.Single(a))BeginInvoke((Action)(()=>Query(a,englishWord:true)));};
   content.AttachRail();
   plain=Pal.Button(output,"在线翻译",0,166,74,32,()=>Query(raw,force:true,englishWord:true),0,13);
   webster=Pal.Button(output,"韦氏词典",79,166,87,32,ShowWebster,0,13);
   BuildReadings();
   collect=Pal.Button(output,"☆  收藏",Inner-140,166,78,32,ToggleSave,0,13);
   copy=Pal.Button(output,"复制",Inner-56,166,56,32,()=>{
     try{Clipboard.SetText(TextTools.Lines(last));Message("已复制到剪贴板");}catch{Message("剪贴板不可用，请稍后重试");}
   },4);
   bottom=Pal.Panel(body,0,368,W,38,Pal.Base);
   Pal.LineAt(bottom,MarginX,4,Inner);
   AddHomeButton(bottom,MarginX-4,7);
   status=Pal.Label(bottom,"",MarginX+32,7,Inner-122,27,12f,Pal.Dim);
   Pal.Button(bottom,"生词本  ›",W-MarginX-80,7,80,27,ShowBook,4);
   RefreshHelp();ResetView();UpdateDirection();
  }
  void RefreshHelp(){
    source.Text=Preferences.Label(opt.Active)+"  ›";
    contextual.Text=ContextProvider?"语境翻译":"选词释义";
    tips.SetToolTip(contextual,ContextProvider?"将选词及上下文发送至 "+Preferences.Label(opt.Active)+"  ·  Ctrl + Enter":"查询所选词语  ·  Ctrl + Enter");
    guide.KeysText=opt.Keys;guide.Drag=opt.Gesture;guide.Invalidate();
  }
  void LayoutResult(bool isWord){
    subtitle.Visible=true;usageButton.Visible=false;if(!isWord)playSlow.Enabled=true;
    sensePanel.Visible=false;content.Visible=true;subtitle.Text="";pronounce.Visible=playUK.Visible=playSlow.Visible=isWord;
    playUS.Visible=collect.Visible=copy.Visible=true;
    plain.Visible=isWord&&opt.Active!="Offline";playUS.Text=isWord?"美音":"朗读原文";
    tips.SetToolTip(playSlow,"慢速播放所选读音");
    LayoutResultAtScale(isWord);
  }
  void LayoutResultAtScale(bool isWord){
    bool full=compact&&isWord;
    output.SetBounds(Pal.D(MarginX),Pal.D(full?36:161),Pal.D(Inner),Pal.D(full?329:204));
    int toolsY=Pal.D(full?291:166);
    playSlow.Top=copy.Top=collect.Top=plain.Top=webster.Top=toolsY;
    webster.Visible=isWord&&opt.Active!="Offline"&&Webster.Headword(word);
    webster.Text=loadingWord?"查询中…":Webster.Enabled(opt,word)&&!noEntry?"韦氏词典  ›":"韦氏官网 ↗";
    tips.SetToolTip(webster,Webster.Enabled(opt,word)?"查看韦氏英文释义与美音":"在默认浏览器打开韦氏词典 · 设置中可填写 API 密钥");
    int size=29;
    if(isWord){
     using(var g=CreateGraphics())
       while(size>13&&g.MeasureString(word,Pal.F(size,false,"Georgia")).Width>Pal.D(Inner-126))size--;
    }
    heading.Font=isWord?Pal.F(size,false,"Georgia"):Pal.F(16,true);
    int sourceWidth=isWord?116:186;heading.Width=Pal.D(Inner-sourceWidth-4);
    subtitle.SetBounds(Pal.D(Inner-sourceWidth),Pal.D(3),Pal.D(sourceWidth),Pal.D(35));
    bool paired=isWord&&readings!=null;
    playSlow.Left=Pal.D(opt.Active=="Offline"?0:webster.Visible?174:80);
    copy.AccessibleName=isWord?"复制释义":"复制译文";tips.SetToolTip(copy,copy.AccessibleName);
    if(!isWord){
     playUS.SetBounds(0,Pal.D(166),Pal.D(92),Pal.D(32));playUS.Style=0;
     playUS.Enabled=true;playUS.Cursor=Cursors.Hand;playUS.AccessibleName="朗读原文";tips.SetToolTip(playUS,"朗读原文");
    }else if(!paired&&sounds!=null)LayoutPhonetics();
    var area=(Rectangle)content.Tag;
    area.Y=isWord?DefinitionTop:43;
    area.Height=full?182:isWord?83:116;
    content.Tag=area;content.Top=Pal.D(area.Y);content.Rail.Sync();
    if(paired)DisplayReadings();
    else if(isWord&&variants!=null){subtitle.Visible=false;usageButton.Text="更多读音  ›";usageButton.Visible=true;}
  }
  void LayoutPhonetics(){
    bool legacy=sounds.UK==""&&sounds.US==""&&originalIPA!="";
    pronounce.Visible=legacy;
    playUK.Style=playUS.Style=legacy?0:9;
    pronounce.Top=Pal.D(PhoneticTop);
    if(legacy){
     playUK.SetBounds(Pal.D(Inner-152),pronounce.Top,Pal.D(72),Pal.D(30));
     playUS.SetBounds(Pal.D(Inner-72),pronounce.Top,Pal.D(72),Pal.D(30));
    }else{
     PlaceAudio(playUK,0,PhoneticTop);PlaceAudio(playUS,1,PhoneticTop);
    }
    playUK.Text=legacy?"英音":"英  "+(sounds.UK==""?"":"/"+sounds.UK+"/");
    playUS.Text=legacy?"美音":"美  "+(sounds.US==""?"":"/"+sounds.US+"/");
  }
  void Back(){
   if(view==null)return;
   Cancel();var old=view;view=null;Controls.Remove(old);old.Dispose();
   if(usageStatus!=null){usageStatus.Dispose();usageStatus=null;}
   ClientSize=new Size(Pal.D(W),Pal.D(H));body.Visible=true;
   top.Scene=Scene;scenery.Visible=fold.Visible=true;
   pin.Left=Pal.D(ToolsLeft+ToolStep);book.Left=Pal.D(ToolsLeft+2*ToolStep);gear.Left=Pal.D(ToolsLeft+3*ToolStep);
   gear.Picked=book.Picked=false;gear.Enabled=book.Enabled=true;gear.Invalidate();book.Invalidate();
   RefreshHelp();
  }
  Label Page(string title,bool prefs=false){
   Cancel();transient=false;Back();body.Visible=false;
   scenery.Visible=fold.Visible=false;
   pin.Left=Pal.D(ToolsLeft+2*ToolStep);book.Left=Pal.D(ToolsLeft+3*ToolStep);gear.Left=Pal.D(ToolsLeft+4*ToolStep);
   if(!prefs)top.Scene="library.jpg";
   gear.Enabled=prefs;book.Enabled=!prefs;gear.Picked=prefs;book.Picked=!prefs;
   view=Pal.Panel(this,0,Banner,W,H-Banner,Pal.Base);
   view.Height=ClientSize.Height-view.Top;
   view.AutoScroll=!prefs;
   if(!prefs&&!SystemInformation.HighContrast)Native.SetWindowTheme(view.Handle,"DarkMode_Explorer",null);
   var titleLabel=Pal.Label(view,title,MarginX,0,PageWidth-94,36,19,Pal.Light,true);
   Pal.Button(view,"‹  返回",MarginX+PageWidth-76,0,76,32,Back,0);
   return titleLabel;
  }
  int DetailText(string text,int x,int y,int width,int size,Color color,bool bold=false,string emphasis=null){
   var font=Pal.F(size,bold);
   var lines=new System.Collections.Generic.List<string>();
   using(var g=CreateGraphics()){
    foreach(string part in text.Split('\n')){
     var rest=part.Trim();
     while(rest.Length>0){
      int n=rest.Length;
      if(g.MeasureString(rest,font).Width>Pal.D(width-7)){
       int low=1,high=n;
       while(low+1<high){
        int mid=(low+high)/2;
        if(g.MeasureString(rest.Substring(0,mid),font).Width<Pal.D(width-7))low=mid;else high=mid;
       }
       int split=rest.LastIndexOf(' ',low);
       n=split>low/2?split:low;
      }
      lines.Add(rest.Substring(0,n));rest=rest.Substring(n).TrimStart();
     }
    }
   }
   int height=(int)Math.Ceiling(lines.Count*(font.Height+Pal.D(2))/Pal.Scale)+4;
   ((Ink)Pal.Label(view,String.Join("\n",lines),x,y,width,height,size,color,bold)).Emphasis=emphasis;
   return y+height;
  }
  void ShowUsage(){
   if(readings==null&&variants==null)return;
   var title=Page(word);
   view.Height=Pal.D(H-Banner-34);usageStatus=Pal.Label(this,"",MarginX,H-32,Inner,28,12,Pal.Dim);
   title.Font=Pal.F(27,false,"Georgia");FitLine(title,27);
   top.Scene=Scene;
   int y=43;
   if(variants!=null){
    Pal.Label(view,"其他读音",MarginX,y,PageWidth,25,14,Pal.Gold,true);y+=31;
    foreach(string row in variants){
     var items=row.Split(new[]{"    "},StringSplitOptions.RemoveEmptyEntries);
     int col=0;
     foreach(string token in items.Skip(1)){
      string ipa=token.Trim('/');
      var p=new Pronunciation{Specific=true};
      if(items[0]=="英")p.UK=ipa;else if(items[0]=="美")p.US=ipa;else p.Common=ipa;
      string region=p.UK!=""?"uk":"us";
      var button=Pal.Button(view,"",MarginX+col*DetailStep,y,DetailWidth,30,async()=>await voice.Say(word,region,false,p,opt,Message),9,15);
      BindAudio(button,p,region=="uk"?0:1);
      if(button.Text=="")button.Text="音  /"+ipa+"/";
      if(++col==2){col=0;y+=33;}
     }
     if(col>0)y+=33;
    }
   }else{
    for(int i=0;i<readings.Length;i++){
     var reading=readings[i];
     Pal.LineAt(view,MarginX,y,PageWidth);
     for(int j=0;j<2;j++){
      int row=i,col=j;
      Leaf b=Pal.Button(view,"",MarginX+j*DetailStep,y+7,DetailWidth,30,()=>ReadSense(row,col),9,15);
      BindAudio(b,reading,j,true);
     }
     y+=42;
     foreach(var usage in reading.Senses){
      Pal.Label(view,usage.Part,MarginX,y,42,24,15,Pal.Gold,false,"Georgia");
      y=DetailText(usage.Meaning,MarginX+42,y,PageWidth-42,usage.Chinese?15:14,Pal.Light,usage.Chinese);
      if(usage.Example!="")y=DetailText(usage.Example,MarginX+42,y,PageWidth-42,14,Pal.Light,false,word);
      y+=8;
     }
     y+=6;
    }
   }
   if(readings!=null){
    var ordinary=Pronunciation.For(word);
    if(ordinary.UK!=""&&!readings.Any(r=>r.UK==ordinary.UK&&voice.Source(word,r,"uk",opt)!="")){
     Pal.LineAt(view,MarginX,y,PageWidth);
     var british=Pal.Button(view,"",MarginX,y+7,PageWidth,30,async()=>await voice.Say(word,"uk",false,ordinary,opt,Message),9,15);
     BindAudio(british,ordinary,0);
     y+=42;
    }
   }
   if(general!=""){
    Pal.LineAt(view,MarginX,y+5,PageWidth);
    Pal.Label(view,"词典释义",MarginX,y+14,PageWidth,25,14,Pal.Gold,true);
    y=DetailText(general,MarginX,y+43,PageWidth,14,Pal.Light);
   }
   view.AutoScrollMinSize=new Size(0,Pal.D(y+18));
  }
  void FitLine(Label line,float size){
   using(var g=line.CreateGraphics()){
    while(size>10&&g.MeasureString(line.Text,line.Font).Width>line.Width-Pal.D(8)){
     size-=0.5f;
     line.Font=Pal.F(size,false,line.Font.Name);
    }
   }
   tips.SetToolTip(line,line.Text);
  }
  void ShowBook(){
    Page("生词本");
    var search=Pal.Input(Pal.Box(view,MarginX,45,Inner,40,Pal.Card),"搜索原文、释义或译文",5,4,Inner-26,25,14,false);
    var list=new ListBox{BorderStyle=BorderStyle.None,BackColor=Pal.Base,ForeColor=Pal.Light,IntegralHeight=false,ItemHeight=Pal.D(61),DrawMode=DrawMode.OwnerDrawFixed,Font=Pal.F(15)};
    Pal.Place(view,list,MarginX,97,Inner,244);
    AddHomeButton(view,MarginX-4,356);
    var footer=Pal.Label(view,"",MarginX+32,355,Inner-144,33,12,Pal.Dim);
    var empty=Pal.Label(view,"暂无收藏",MarginX,156,Inner,50,14,Pal.Dim);empty.TextAlign=ContentAlignment.MiddleCenter;
    var open=Pal.Button(view,"查看词条",W-MarginX-102,353,102,34,()=>{
     var item=list.SelectedItem as Saved;if(item==null)return;Back();Edit(item.Q);Present(item.Q,item.Word,item.DisplayText(),"本地收藏");
    },2);
    list.DrawItem+=(o,e)=>{
      if(e.Index<0||e.Index>=list.Items.Count)return;
      var a=(Saved)list.Items[e.Index];
      var r=e.Bounds;
      using(var b=new SolidBrush((e.State&DrawItemState.Selected)>0?Pal.Raised:Pal.Base))e.Graphics.FillRectangle(b,r);
      var rr=new Rectangle(r.X+Pal.D(10),r.Y+Pal.D(5),r.Width-Pal.D(20),Pal.D(24));
      using(var pen=new Pen(Pal.Line))e.Graphics.DrawLine(pen,r.Left,r.Bottom-1,r.Right,r.Bottom-1);
      Pal.Write(e.Graphics,a.Q.Replace("\n"," "),Pal.F(15,true),rr,Pal.Gold,StringAlignment.Near);rr.Y+=Pal.D(25);
      Pal.Write(e.Graphics,a.DisplayText().Replace("\n"," "),Pal.F(13),rr,Pal.Light,StringAlignment.Near);
    };
    Action update=()=>{
      list.BeginUpdate();list.Items.Clear();string query=search.Text.Trim();
      foreach(var a in saved)if((a.Q+" "+a.A).IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0)list.Items.Add(a);
      open.Enabled=list.Items.Count>0;if(open.Enabled)list.SelectedIndex=0;
      empty.Visible=!open.Enabled;list.Visible=open.Enabled;
      if(saved.Count>0)empty.Text="未找到匹配的条目";
      footer.Text=list.Items.Count+" 条收藏";list.EndUpdate();
    };
    search.TextChanged+=(o,e)=>update();list.DoubleClick+=(o,e)=>open.PerformClick();
    list.KeyDown+=(o,e)=>{if(e.KeyCode==Keys.Enter)open.PerformClick();};
    update();search.Focus();
  }
 }
}
