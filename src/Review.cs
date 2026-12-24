using System;
using System.Text;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using System.IO;
using System.Windows.Forms;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
namespace Ring {
 internal class Review {
  [STAThread]static void Main(){
   Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
   Store.Folder=Path.Combine(Path.GetTempPath(),"RingTest-"+Guid.NewGuid().ToString("N").Substring(0,10));
   Application.SetUnhandledExceptionMode(UnhandledExceptionMode.ThrowException);
   using(var r=new Reader()){r.ReviewRun();Application.Run();}
  }
 }
 internal partial class Reader {
  void VerifyButtons(Control parent){
   foreach(Control c in parent.Controls){
    if(!c.Visible)continue;
    var key=c as Leaf;
    if(key==null){VerifyButtons(c);continue;}
    var mask=System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance;
    var paint=typeof(Leaf).GetMethod("OnPaint",mask);
    var hover=typeof(Leaf).GetMethod("OnMouseEnter",mask);
    var normal=typeof(Leaf).GetMethod("OnMouseLeave",mask);
    using(var before=new Bitmap(c.Width,c.Height))
    using(var after=new Bitmap(c.Width,c.Height))
    using(var a=Graphics.FromImage(before))
    using(var b=Graphics.FromImage(after)){
     a.Clear(Color.Magenta);b.Clear(Color.Lime);
     var shape=new PaintEventArgs(a,key.ClientRectangle);
     var second=new PaintEventArgs(b,key.ClientRectangle);
     normal.Invoke(key,new object[]{EventArgs.Empty});paint.Invoke(key,new object[]{shape});
     for(int i=0;i<3;i++){
       hover.Invoke(key,new object[]{EventArgs.Empty});paint.Invoke(key,new object[]{second});
       normal.Invoke(key,new object[]{EventArgs.Empty});paint.Invoke(key,new object[]{second});
     }
     for(int y=0;y<c.Height;y++)for(int x=0;x<c.Width;x++)
      if(before.GetPixel(x,y)!=after.GetPixel(x,y))throw new Exception("uncleared pixels in "+key.Text+" at "+x+","+y+" "+before.GetPixel(x,y)+" vs "+after.GetPixel(x,y));
     verified++;
    }
   }
  }
  int verified;
  void Shot(string name){
   Update();using(var img=new Bitmap(Width,Height)){
    DrawToBitmap(img,ClientRectangle);
    img.Save(name+(Pal.Scale==2f?"-hd":"")+".png",ImageFormat.Png);
   }
  }
  void AssertOk(bool cond,string name){Console.WriteLine(name+" "+cond);if(!cond)throw new Exception(name);}
  async Task CheckReading(){
   int calls=0;
   var old=opt;
   opt=new Preferences { Active="Offline" };
   Providers.TestTransport=(url,body)=>{calls++;throw new Exception("network in offline check");};
   try{
    ClearText();RefreshHelp();Shot("reader-home");
    Size homeSize=ClientSize;int footer=bottom.Top;
    Query("dispersion");AssertOk(!last.StartsWith("【")&&last.Contains("散"),"general dictionary order");
    Query("苹果");AssertOk(last.Contains("apple")&&word=="","local reverse dictionary");
    const string phrase="Please use a credit card to pay.";
    input.Text=phrase;input.Select(phrase.IndexOf("card"),4);contextual.PerformClick();
    AssertOk(word=="credit card"&&input.Text==phrase&&last.Contains("信用"),"local phrase in context");
    EditOriginal();AssertOk(input.Text==phrase,"context preserved");
    Query("hypotheses");AssertOk(word=="hypothesis"&&last.Contains("假设"),"lemma retains Chinese");
    Query("record");
    AssertOk(ClientSize==homeSize&&bottom.Top==footer&&content.Bottom<=collect.Top,"fixed size word card");
    AssertOk(!webster.Visible&&!sensePanel.Visible&&playUS.Visible&&playSlow.Visible&&calls==0,"offline hides dictionary network actions");
    AssertOk(last.Contains("记录")&&!last.Contains("ˈ")&&!last.Contains("/rɪ")&&readings==null,"no predefined sense groups");
    VerifyButtons(this);
    Query("bass");AssertOk(last.Contains("鲈鱼")&&last.Contains("低音"),"preserve Chinese glosses");
    Query("read");AssertOk(last.Contains("阅读")&&!last.Contains("/red/"),"clean Chinese text");
    ClearText();opt.Active="DeepL";opt.Get("DeepL").Key="dummy";RefreshHelp();
    var js=new System.Web.Script.Serialization.JavaScriptSerializer();
    Providers.TestTransport=(url,body)=>{
      calls++;
      dynamic data=js.Deserialize<dynamic>(body);
      if(url.Contains("deepl.com")&&data["text"][0]=="card"&&data["context"].Contains("card"))
        return "{\"translations\":[{\"text\":\""+(data["context"].Contains("credit")?"信用卡":"卡片")+"\"}]}";
      if(url.Contains("openai.com")&&data["messages"][1]["content"].Contains("credit card"))
        return "{\"choices\":[{\"message\":{\"content\":\"信用卡\"}}]}";
      throw new Exception("unexpected payload");
    };
    input.Text=phrase;input.Select(phrase.IndexOf("card"),4);contextual.PerformClick();await WaitForTranslation();
    AssertOk(last=="信用卡"&&input.Text==phrase&&calls==1,"DeepL context");
    Query("card",true,false,"Send a birthday card.");await WaitForTranslation();
    AssertOk(last=="卡片"&&calls==2,"context cache isolation");
    opt.Active="OpenAI";opt.Get("OpenAI").Model="dummy";RefreshHelp();
    input.Text=phrase;input.Select(phrase.IndexOf("card"),4);contextual.PerformClick();await WaitForTranslation();
    AssertOk(last=="信用卡"&&calls==3,"OpenAI context");
   }finally{Providers.TestTransport=null;TextTools.Cache.Clear();opt=old;ClearText();RefreshHelp();}
  }
  const string SampleEntry=@"[
   {""hwi"":{""hw"":""rec*ord"",""prs"":[{""ipa"":""ˈrɛkɚd"",""sound"":{""audio"":""noun01""}}]},""fl"":""noun"",""shortdef"":[""a written account""]},
   {""hwi"":{""hw"":""rec*ord"",""prs"":[{""ipa"":""ˈrɛkɚd"",""sound"":{""audio"":""noun01""}}]},""fl"":""adjective""},
   {""hwi"":{""hw"":""re*cord"",""prs"":[{""ipa"":""rɪˈkoɚd"",""sound"":{""audio"":""verb01""}}]},""fl"":""verb"",""shortdef"":[""to store sound or images""]}]";
  const string SampleRead=@"[
   {""hwi"":{""hw"":""read"",""prs"":[{""ipa"":""ˈriːd"",""sound"":{""audio"":""read01""}}]},""fl"":""verb"",""shortdef"":[""to understand written words""],""ins"":[{""if"":""read"",""prs"":[{""ipa"":""ˈrɛd"",""sound"":{""audio"":""past01""}}]}]},
   {""hwi"":{""hw"":""read"",""prs"":[{""ipa"":""ˈriːd"",""sound"":{""audio"":""read02""}}]},""fl"":""noun""},
   {""hwi"":{""hw"":""read"",""prs"":[{""ipa"":""ˈrɛd"",""sound"":{""audio"":""read03""}}]},""fl"":""adjective""}]";
  async Task WaitEntry(){
   for(int i=0;loadingWord&&i<200;i++)await Task.Delay(10);
   AssertOk(!loadingWord,"lookup completed");
  }
  async Task CheckWebster(){
   var old=opt;
   opt=new Preferences();
   int calls=0,plays=0;
   var block=new ManualResetEventSlim();
   string urlUsed="";
   try{
    var rows=Webster.Lines(Webster.Parse(SampleEntry,"record"));
    AssertOk(rows.Length==2&&rows[0].Part.Contains("adj.")&&rows[1].Audio.Url.EndsWith("/v/verb01.mp3"),"Webster grouped POS, separate IPA");
    var past=Webster.Lines(Webster.Parse(SampleRead,"read"));
    AssertOk(past.Length==2&&past[1].Part.Contains("v.")&&past[1].Part.Contains("adj.")&&past[1].Audio.Ipa=="ˈrɛd","same-spelling inflection");
    AssertOk(Webster.Parse(@"[""base"",""bass""]","bass").Length==0&&
     Webster.Parse(SampleEntry,"rec").Length==0&&Webster.AudioUrl("../fake")==""&&!Webster.Headword("a?key=b"),"no unrelated entries");
    AssertOk(Webster.AudioUrl("bix001").EndsWith("/bix/bix001.mp3")&&Webster.AudioUrl("ggx").EndsWith("/gg/ggx.mp3")&&
     Webster.AudioUrl("_10").EndsWith("/number/_10.mp3"),"Webster audio paths");
    var same=Webster.Parse(@"[{""hwi"":{""hw"":""bass"",""prs"":[{""ipa"":""bæs"",""sound"":{""audio"":""fish""}},{""ipa"":""beɪs"",""sound"":{""audio"":""music""}},{""ipa"":""other"",""l2"":""British""}]},""fl"":""noun""}]","bass");
    AssertOk(Webster.Lines(same).Length==2&&same[0].Sounds.Count==2,"distinct US sounds with same part of speech");
    Providers.TestTransport=(url,body)=>{
     if(url.StartsWith("https://media.merriam-webster.com/")){
      Interlocked.Increment(ref plays);urlUsed=url;block.Wait(3000);return "invalid";
     }
     if(!url.StartsWith("https://www.dictionaryapi.com/"))throw new Exception("Unexpected provider");
     Interlocked.Increment(ref calls);
     if(url.Contains("/record?"))return SampleEntry;
     if(url.Contains("/hypothesis?"))return @"[{""hwi"":{""hw"":""hy*poth*e*sis"",""prs"":[{""ipa"":""ˌhaɪˈpɑːθəsəs"",""sound"":{""audio"":""test01""}}]},""fl"":""noun""}]";
     if(url.Contains("/examplewordtest?"))return SampleEntry.Replace("rec*ord","examplewordtest");
     if(url.Contains("/read?"))return SampleRead;
     if(url.Contains("/bass?")){Thread.Sleep(350);return "[]";}
     if(url.Contains("/lead?"))return "error";
     return "[]";
    };
    Query("record");AssertOk(!sensePanel.Visible&&playUS.Visible&&webster.Visible&&calls==0,"no key keeps ordinary pronunciation and Chinese");
    opt.WebsterKey="demo";opt.Active="Offline";Query("record");
    AssertOk(!webster.Visible&&!sensePanel.Visible&&playUS.Visible&&calls==0,"offline never calls Webster");
    opt.Active="MyMemory";Query("record");await WaitEntry();
    AssertOk(calls==1&&readings.Length==2&&sensePanel.Visible&&playSlow.Visible&&last.Contains("记录")&&last.Contains("n."),"Webster on primary card, Chinese kept separate");
    AssertOk(readings[0].UK=="ˈɹɛk.ɔːd"&&readings[1].UK=="ɹɪˈkɔːd","record accent pairing");
    Shot("record-full");
    usageButton.PerformClick();AssertOk(view!=null&&!view.HorizontalScroll.Visible&&ClientSize.Height==Pal.D(H),"readings page");Back();
    webster.PerformClick();
    AssertOk(view!=null&&view.Controls.OfType<Label>().Any(l=>l.Text.Contains("written account"))&&calls==1,"English definitions reuse current result");
    Shot("webster-test");Back();
    var second=listen[1,1];
    second.PerformClick();second.PerformClick();
    for(int i=0;i<100&&Volatile.Read(ref plays)==0;i++)await Task.Delay(10);
    AssertOk(plays==1&&urlUsed.EndsWith("verb01.mp3")&&calls==1,"repeated taps reuse selected recording");
    block.Set();
    for(int i=0;i<120&&!status.Text.Contains("系统语音")&&!status.Text.Contains("暂无");i++)await Task.Delay(10);
    AssertOk((status.Text.Contains("系统语音")||status.Text.Contains("暂无"))&&plays==1,"missing audio avoids spelling-only recordings");
    Query("read");await WaitEntry();Shot("read-card");
    AssertOk(listen[0,0].Text.Contains("ɹiːd")&&listen[1,0].Text.Contains("ɹɛd")&&readings[0].UkClip!=readings[1].UkClip,"read accent pairing");
    AssertOk(readings[0].Definition.Contains("原形")&&readings[1].Definition.Contains("变形")&&webster.Text.Contains("韦氏词典"),"verb forms and ready state");
    Query("hypothesis");await WaitEntry();Shot("word-card");
    AssertOk(readings==null&&usageButton.Visible&&playUK.Visible&&playUS.Visible,"ordinary pronunciation options");
    usageButton.PerformClick();AssertOk(view!=null&&view.Controls.OfType<Leaf>().Any(b=>b.Text.StartsWith("英  /")),"other IPA variants");Back();
    Query("bass");Query("record");await WaitEntry();await Task.Delay(450);
    AssertOk(word=="record"&&entries.Length==3&&sounds.Recording.Url.EndsWith("noun01.mp3"),"ignore delayed word response");
    Query("lead");await WaitEntry();
    AssertOk(entries.Length==0&&playSlow.Visible&&webster.Enabled&&last.Contains("铅"),"lookup error preserves Chinese with retry");
    Query("apple");await WaitEntry();
    AssertOk(noEntry&&!sensePanel.Visible&&playUS.Visible&&last.Contains("苹果"),"empty response preserves Chinese");
    opt.Active="NiuTrans";
    Query("examplewordtest");await WaitEntry();await WaitForTranslation();
    AssertOk(entries.Length>0&&word=="examplewordtest"&&playSlow.Visible&&!collect.Visible,"Webster independent of missing translation credentials");
   }finally{block.Set();Providers.TestTransport=null;opt=old;Back();ClearText();RefreshHelp();}
  }
  async Task CheckDirections(){
   int requests=0;
   Providers.TestTransport=(url,body)=>{
    requests++;
    string decoded=Uri.UnescapeDataString(url);
    if(decoded.Contains("langpair=zh-CN|en&"))return "{\"responseStatus\":200,\"responseData\":{\"translatedText\":\"English result\"}}";
    if(decoded.Contains("langpair=en|zh-CN&"))return "{\"responseStatus\":200,\"responseData\":{\"translatedText\":\"中文译文\"}}";
    throw new Exception("Unexpected translation route");
   };
   try{
    var legacy=new Preferences{Active="Auto"};
    legacy.Get("Auto").Cap=345;legacy.Get("Auto").OnlyPrimary=true;
    AssertOk(legacy.Normalize().Active=="MyMemory"&&!legacy.Fallback()&&legacy.Get("MyMemory").Cap==345,"legacy provider settings");
    AssertOk(new Preferences{Active="retired",Keys=null}.Normalize().Active=="Offline","unknown provider defaults offline");
    AssertOk(mode==TranslationMode.Auto&&sourceLanguage.Text=="自动识别","auto at startup");
    ClearText();Shot("home-light");input.Text="旅行计划";AssertOk(targetLanguage.Text=="英语","detect Chinese");
    const string mixed="Travel plan 计划";
    input.Text=mixed;AssertOk(targetLanguage.Text=="简体中文","detect English");
    Shot("direction-auto");
    swapLanguages.PerformClick();
    AssertOk(input.Text==mixed&&mode==TranslationMode.ChineseToEnglish&&requests==0,"switch preserves input without sending");
    Shot("manual-choice");submit.PerformClick();await WaitForTranslation();
    AssertOk(last=="English result"&&requests==1,"manual zh-en");
    Shot("direction-manual");
    using(var list=DirectionMenu())list.Items[1].PerformClick();
    AssertOk(last==""&&!output.Visible&&input.Text==mixed,"remove stale result");
    submit.PerformClick();await WaitForTranslation();
    AssertOk(last=="中文译文"&&requests==2,"manual en-zh separate cache");
    using(var list=DirectionMenu())list.Items[0].PerformClick();Query(mixed);await WaitForTranslation();
    AssertOk(last=="中文译文"&&requests==2,"auto shares matching direction cache");
    swapLanguages.PerformClick();Query("hypothesis");await WaitForTranslation();
    AssertOk(last=="English result"&&!compact&&word==""&&requests==3,"manual zh-en bypasses English dictionary");
    opt.Active="Offline";ClearText();Query("hypothesis");
    AssertOk(content.Text.Contains("仅支持已收录")&&requests==3,"offline blocks unknown zh-en");
    ClearText();sampleButtons[0].PerformClick();
    AssertOk(compact&&dictionaryTitle.Visible&&!directions.Visible&&word=="hypothesis","offline example under zh-en");
    EditOriginal();AssertOk(mode==TranslationMode.ChineseToEnglish&&directions.Visible,"restore manual mode after lookup");
    using(var list=DirectionMenu())list.Items[1].PerformClick();Query("hypothesis");
    AssertOk(compact&&word=="hypothesis"&&requests==3,"manual en-zh uses dictionary");
    EditOriginal();using(var list=DirectionMenu())list.Items[0].PerformClick();ClearText();VerifyButtons(this);
    opt.Active="MyMemory";
    Query("A pending translation.");
    swapLanguages.PerformClick();
    await Task.Delay(80);
    AssertOk(last==""&&home.Visible&&!translating&&submit.Text=="翻译"&&input.Text=="A pending translation.","direction change cancels pending translation");
    Settings();view.Controls.OfType<Leaf>().Single(b=>b.Text=="保存设置").PerformClick();
    AssertOk(view==null&&TextTools.Cache.Count==0,"saving preferences clears translation cache");
   }finally{opt.Active="MyMemory";Providers.TestTransport=null;TextTools.Cache.Clear();}
  }
  async Task WaitForTranslation(){
   for(int i=0;translating&&i<200;i++)await Task.Delay(10);
   AssertOk(!translating&&submit.Text=="翻译","translation completed");
  }
  public void ReviewRun(){
   if(Environment.GetCommandLineArgs().Contains("--hd")){Pal.Scale=2f;ClientSize=new Size(Pal.D(W),Pal.D(H));}
   var scaled=Environment.GetCommandLineArgs().FirstOrDefault(arg=>arg.StartsWith("--layout="));
   if(scaled!=null){Pal.Scale=Int32.Parse(scaled.Substring(9))/100f;ClientSize=new Size(Pal.D(W),Pal.D(H));}
   EnsureUI();
   ShowInTaskbar=false;Location=new Point(-30000,-30000);Opacity=0;
   Shown+=async delegate{
    try{
     if(Environment.GetCommandLineArgs().Contains("--directions")){await CheckReading();await CheckWebster();await CheckDirections();return;}
     if(scaled!=null){
      string suffix=scaled.Substring(9);
      var window=new Size(Pal.D(420),Pal.D(560));
      AssertOk(ClientSize==window&&Width*4==Height*3,"3:4 window "+suffix);
      AssertOk(directions.Right<clear.Left&&directions.Right<=body.Controls.OfType<Leaf>().First(b=>b.AccessibleName=="截图翻译").Left&&
        submit.Right<=submit.Parent.Width&&sampleButtons[2].Right<=home.Width+1,"home bounds "+suffix);
      await Task.Delay(80);Query("hypothesis");
      var house=bottom.Controls.OfType<Leaf>().Single(x=>x.AccessibleName=="返回主页");
      for(int phase=0;phase<2;phase++){
       if(phase==1)EditOriginal();
       AssertOk(ClientSize==new Size(Pal.D(W),Pal.D(H))&&bottom.Top==Pal.D(368)&&output.Bottom<=bottom.Top,"fixed footer "+suffix);
       AssertOk(heading.Right<=usageButton.Left&&content.Bottom<=collect.Top&&content.Top>heading.Bottom,"word spacing "+suffix);
       AssertOk(house.Visible&&house.Right<status.Left&&house.Bottom<=bottom.Height,"home footer "+suffix);
       VerifyButtons(this);Shot((phase==0?"card-":"expanded-")+suffix);
      }
      house.PerformClick();AssertOk(home.Visible&&!output.Visible&&input.TextLength==0,"home from word");
      Present("Sample","","测试译文","Test");house.PerformClick();
      AssertOk(home.Visible&&!output.Visible&&content.TextLength==0,"home from translation");
      opt.WebsterKey="demo";
      Providers.TestTransport=(u,b)=>SampleEntry;
      Query("record");await WaitEntry();
      AssertOk(heading.Right<=usageButton.Left&&sensePanel.Bottom<=playSlow.Top&&playSlow.Right<=collect.Left&&collect.Right<=copy.Left&&copy.Right<=output.Width+1&&ClientSize==window,"Webster card bounds "+suffix);
      webster.PerformClick();AssertOk(ClientSize==window&&!view.HorizontalScroll.Visible,"entry size "+suffix);Back();
      for(int phase=0;phase<2;phase++){
       if(phase==1)EditOriginal();
       for(int i=0;i<2;i++){
        var uk=listen[i,0];var us=listen[i,1];
        AssertOk(uk.Visible&&us.Visible&&uk.Left==0&&uk.Right<us.Left&&uk.Top==us.Top&&
         uk.Bottom<=definitions[i].Top&&definitions[i].Bottom<=(i==0?listen[1,0].Top:sensePanel.Height)&&sensePanel.Bottom<=collect.Top,"group spacing "+suffix);
       }
      }
      Providers.TestTransport=null;opt.WebsterKey="";ClearText();
      ShowBook();Shot("book-"+suffix);AssertOk(ClientSize==window&&!view.HorizontalScroll.Visible,"book size "+suffix);Back();
      Settings();Shot("settings-"+suffix);
      var fields=(Panel)view.Controls["PreferenceFields"];
      var save=view.Controls.OfType<Leaf>().Single(b=>b.Text=="保存设置");
      AssertOk(ClientSize==window&&!fields.HorizontalScroll.Visible&&fields.VerticalScroll.Visible&&
        save.Top>=fields.Bottom&&save.Bottom<=view.Height,"settings size "+suffix);
      fields.AutoScrollPosition=new Point(0,fields.VerticalScroll.Maximum);
      Shot("audio-settings-"+suffix);
      AssertOk(fields.Controls[0].Bottom<=fields.ClientSize.Height+1&&save.Bottom<=view.Height,"all settings reachable "+suffix);
      Back();
      return;
     }
     await Task.Delay(100);Shot("home");Console.WriteLine("Scale "+Pal.Scale);VerifyButtons(this);
     string shortText="Measure accuracy across different sample sizes.";
     input.Text=shortText;Shot("two-lines");
     AssertOk(input.ScrollBars==ScrollBars.None&&!input.Rail.Visible,"short input has no rail");
     const string longLine="The experiment measures accuracy across a range of conditions and sample sizes.";
     string longText=String.Join("\r\n",Enumerable.Repeat(longLine,8));
     input.Text=longText;input.SelectionStart=0;input.ScrollToCaret();Shot("long-text");
     AssertOk(input.Rail.Visible,"overflow rail");
     Native.SendMessage(input.Handle,0x20a,new IntPtr(-120<<16),IntPtr.Zero);
     AssertOk(input.Rail.First>0,"wheel scroll");
     Native.SendMessage(input.Rail.Handle,0x201,(IntPtr)1,(IntPtr)(3<<16));
     Native.SendMessage(input.Rail.Handle,0x200,(IntPtr)1,(IntPtr)(input.Height<<16));
     Native.SendMessage(input.Rail.Handle,0x202,IntPtr.Zero,(IntPtr)(input.Height<<16));
     AssertOk(input.Rail.First>=14,"drag to end "+input.Rail.First);
     input.Rail.ScrollTo(0);AssertOk(input.Rail.First==0&&input.Text==longText,"scroll preserves text");
     input.Text=shortText;Present(shortText,"",String.Join("\r\n",Enumerable.Repeat("实验测量不同条件和样本量下的准确率。",12)),"小牛翻译");
     Shot("reading");AssertOk(!input.Rail.Visible&&content.Rail.Visible&&content.ScrollBars==ScrollBars.None,"translation rail only");
     content.Rail.ScrollTo(5);AssertOk(content.Rail.First==5,"read-only scrolling");
     ClearText();
     opt.Active="NiuTrans";Settings();Shot("niutrans");Back();opt.Active="MyMemory";RefreshHelp();ResetView();
     CycleScene();Shot("mordor");VerifyButtons(this);
     AssertOk(Store.Load<Look>("look.dat").Scene==1&&top.Scene=="ashland.jpg","persistent landscape");
     CycleScene();CycleScene();
     using(var surface=Pendant.Surface(152,false)){
       surface.Save("pendant.png",ImageFormat.Png);
       AssertOk(surface.GetPixel(76,76).A==0,"pendant cutout");
     }
     if(Environment.GetCommandLineArgs().Contains("--hd")){
       Query("dawn");ToggleSave();EditOriginal();Query("whisper");ToggleSave();EditOriginal();Query("starlight");ToggleSave();EditOriginal();Query("hypothesis");Shot("hypothesis");ToggleSave();EditOriginal();ShowBook();Shot("study");Back();return;
     }
     AssertOk(!Preferences.Ids.Contains("Auto")&&new Preferences().Fallback(),"default fallback without menu item");
     int calls=0;
     var keyTest=new Config{Provider="NiuTrans",Key="test-secret"};
     try{
      Providers.TestTransport=(url,body)=>{
       calls++;
       if(url.StartsWith("https://api.mymemory."))return "{\"responseStatus\":429}";
       if(url.StartsWith("https://translate.googleapis.com/")&&!url.Contains("email")&&!url.Contains("secret"))return "[[[\"回退成功\"]]]";
       throw new Exception("unexpected route");
      };
      var fallback=new Config{Provider="MyMemory",AppId="email@example.org"};
      AssertOk(await Providers.Translate("test","en","zh-CN",fallback,CancellationToken.None)=="回退成功"&&calls==2,"fallback and isolation");
      fallback.OnlyPrimary=true;
      try{await Providers.Translate("test","en","zh-CN",fallback,CancellationToken.None);throw new Exception("fallback not disabled");}
      catch(InvalidOperationException){AssertOk(calls==3,"fallback disabled");}
      Providers.TestTransport=(url,body)=>{
       var json=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<dynamic>(body);
       string q=(string)json["src_text"]["content"];
       bool en=q=="A & B?";
       if(url!="https://api.niutrans.com/NiuTransServer/translationJson"||json["apikey"]!="test-secret"||json["from"]!=(en?"en":"zh")||json["to"]!=(en?"zh":"en"))throw new Exception("NiuTrans request");
       return en?"{\"tgt_text\":{\"content\":\"甲与乙？\"}}":"{\"tgt_text\":{\"content\":\"Hello\"}}";
      };
      AssertOk(await Providers.Translate("A & B?","en","zh-CN",keyTest,CancellationToken.None)=="甲与乙？","NiuTrans en-zh");
      AssertOk(await Providers.Translate("你好","zh-CN","en",keyTest,CancellationToken.None)=="Hello","NiuTrans zh-en");
      Providers.TestTransport=(url,body)=>"{\"error_code\":\"10001\",\"error_msg\":\"test-secret\"}";
      try{await Providers.Translate("test","en","zh-CN",keyTest,CancellationToken.None);throw new Exception("missing API error");}
      catch(InvalidOperationException e){AssertOk(e.Message.Contains("10001")&&!e.Message.Contains("secret"),"safe NiuTrans error");}
      keyTest.Key="";
      try{await TextTools.Translate("empty key",keyTest,CancellationToken.None,true);throw new Exception("missing key allowed");}
      catch(InvalidOperationException e){AssertOk(e.Message.Contains("密钥")&&Store.Count("NiuTrans")==0,"empty key rejected");}
     }finally{Providers.TestTransport=null;}
     foreach(var example in samples.SelectMany(x=>x))AssertOk(Lexicon.Lookup(example)!=null,example);
     AssertOk(opt.Keys.All(s=>new KeysConverter().ConvertFromInvariantString(s)!=null),"hotkeys");
     bool oldRunning=System.Diagnostics.Process.GetProcessesByName("RingLex").Length!=0;
     for(int i=0;i<3;i++){
       var key=oldRunning?("Ctrl+Shift+"+new[]{"F7","F8","F9"}[i]):opt.Keys[i];
       Console.WriteLine("Hotkey "+key+" registered "+Native.Add(Handle,i,key));
       Native.UnregisterHotKey(Handle,101+i);
     }
     AssertOk(Native.SetDrag(true,h=>{}),"Alt drag hook");Native.SetDrag(false,null);
     var test=opt.Clone();test.Get("OpenAI").Key="dummy";Store.Save("settings.dat",test);
     AssertOk(Store.Load<Preferences>("settings.dat").Get("OpenAI").Key=="dummy","protected profile");
     opt.Active="OpenAI";Settings();Shot("advanced");Back();opt.Active="MyMemory";RefreshHelp();
     AssertOk(TextTools.Clean("mathe-\nmatical\nmodel",true)=="mathematical model","PDF cleanup");
     Query("hypotheses");await Task.Delay(100);Shot("result");
     Console.WriteLine(last+" "+word);
     AssertOk(word=="hypothesis"&&last.Length>0,"morphology");
     VerifyButtons(this);ToggleSave();ShowBook();Shot("book");VerifyButtons(this);Back();Settings();Shot("preferences");VerifyButtons(this);Back();
     Console.WriteLine("All button background & hover cycles passed "+verified);
     AssertOk(Store.Load<System.Collections.Generic.List<Saved>>("book.dat").Count==1,"DPAPI book");
     Query("robust");Shot("robust");
     Query("abstract");Shot("abstract");
     Query("gradient descent");AssertOk(word!=""&&last.Length>0,"terms");
     AssertOk(TextTools.IsEnglish("A friendly sentence.")&&!TextTools.IsEnglish("今天天气很好"),"language");
     var cfg=opt.Get("MyMemory");cfg.Cap=3;
     try{await TextTools.Translate("Hello world",cfg,CancellationToken.None,true);throw new Exception("cap bypassed");}catch(InvalidOperationException){Console.WriteLine("cap OK");}
     cfg.Cap=0;
     Query("The proposed method improves the accuracy of the model.");
     for(int i=0;translating&&i<200;i++)await Task.Delay(100);
     Shot("translation");Console.WriteLine("Translation output "+content.Text);AssertOk(last!="","API");
     var offline=opt.Get("Offline");
     try{await TextTools.Translate("Test",offline,CancellationToken.None,true);throw new Exception("online in offline mode");}catch(InvalidOperationException){Console.WriteLine("offline OK");}
     var bmp=new Bitmap(400,100);
     using(var g=Graphics.FromImage(bmp)){g.Clear(Color.White);g.DrawString("hypothesis",new Font("Arial",26),Brushes.Black,18,23);}
     using(bmp)using(var snip=new Snip(bmp)){
      snip.Location=new Point(-30000,-30000);snip.Opacity=0;
      snip.Shown+=(o,e)=>snip.BeginInvoke((Action)(()=>{
        Native.SendMessage(snip.Handle,0x201,new IntPtr(1),new IntPtr((86<<16)+300));
        Native.SendMessage(snip.Handle,0x200,new IntPtr(1),new IntPtr((8<<16)+4));
        Native.SendMessage(snip.Handle,0x202,IntPtr.Zero,new IntPtr((8<<16)+4));
      }));
      snip.ShowDialog();
      using(var region=snip.Crop){
       AssertOk(region!=null&&region.Width==296&&region.Height==78,"reverse drag crop");
       string t=await Ocr.Read(region);Console.WriteLine("OCR "+t);AssertOk(t.Trim()=="hypothesis","OCR");
      }
     }
    }catch(Exception e){Console.WriteLine(e.ToString());Environment.ExitCode=1;}
    finally{Application.ExitThread();}
   };
   Show();
  }
 }
}
