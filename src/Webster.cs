using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Ring {
 // Merriam-Webster's Learner's Dictionary. Keep only the current lookup in memory.
 internal sealed class Webster {
  internal sealed class Sound {
   public string Ipa,Url,Form="",British="";
  }
  internal sealed class Item {
   public string Part,Example="";
   public string[] Definitions;
   public List<Sound> Sounds=new List<Sound>();
  }
  public static bool Headword(string word){
   return word!=null&&Regex.IsMatch(word,@"\A[A-Za-z][A-Za-z' -]{0,69}\z");
  }
  public static bool Enabled(Preferences p,string word){
   return p.Active!="Offline"&&!String.IsNullOrWhiteSpace(p.WebsterKey)&&Headword(word);
  }
  internal static string AudioUrl(string id){
   if(id==null||!Regex.IsMatch(id,@"\A[A-Za-z0-9_-]{1,80}\z"))return "";
   var dir=id.StartsWith("bix",StringComparison.Ordinal)?"bix":
    id.StartsWith("gg",StringComparison.Ordinal)?"gg":
    Char.IsLetter(id[0])?id.Substring(0,1).ToLowerInvariant():"number";
   return "https://media.merriam-webster.com/audio/prons/en/us/mp3/"+dir+"/"+id+".mp3";
  }
  static string Clean(string text){
   return Regex.Replace(text??"",@"\{[^{}]*\}","").Trim();
  }
  static object[] ListAt(object node,params object[] path){
   return Providers.Read(node,path) as object[]??new object[0];
  }
  static bool Same(string form,string word){
   return String.Equals(Clean(form).Replace("*","").Replace('’','\''),word,StringComparison.OrdinalIgnoreCase);
  }
  static string FirstExample(object node,string word){
   var parts=node as object[];
   if(parts!=null){
    if(parts.Length>1&&parts[0] as string=="vis"){
     foreach(var example in ListAt(parts,1)){
      string line=Clean(Providers.Read(example,"t") as string);
      if(line.Length<=84&&line.IndexOf(word,StringComparison.OrdinalIgnoreCase)>=0)return line;
     }
     return "";
    }
    foreach(object part in parts){var found=FirstExample(part,word);if(found!="")return found;}
   }
   var fields=node as Dictionary<string,object>;
   if(fields!=null)foreach(string key in new[]{"sseq","dt","sense","sdsense"}){
    object value;
    if(fields.TryGetValue(key,out value)){var found=FirstExample(value,word);if(found!="")return found;}
   }
   return "";
  }
  static void AddSounds(Item entry,object node,bool inflected=false){
   string form=inflected?Clean(Providers.Read(node,"il") as string):"";
   if(inflected&&form=="")form="变形";
   string british="";int first=entry.Sounds.Count;
   foreach(var pr in ListAt(node,"prs")){
    string ipa=Clean(Providers.Read(pr,"ipa") as string).Trim('/');
    string url=AudioUrl(Providers.Read(pr,"sound","audio") as string);
    string region=Clean(Providers.Read(pr,"l") as string)+" "+Clean(Providers.Read(pr,"l2") as string);
    if(Regex.IsMatch(region,@"\b(Brit|British|UK)\b",RegexOptions.IgnoreCase)){
     if(ipa!=""&&british=="")british=ipa;
     continue;
    }
    if((ipa!=""||url!="")&&!entry.Sounds.Any(p=>p.Ipa==ipa&&p.Url==url&&p.Form==form))
     entry.Sounds.Add(new Sound{Ipa=ipa,Url=url,Form=form});
   }
   if(entry.Sounds.Count==first+1)entry.Sounds[first].British=british;
  }
  internal static Item[] Parse(string json,string word){
   if(String.IsNullOrWhiteSpace(json)||!json.TrimStart().StartsWith("[",StringComparison.Ordinal))
    throw new InvalidOperationException("请检查韦氏学习词典的密钥和剩余额度。");
   var root=new JavaScriptSerializer{MaxJsonLength=1048576}.DeserializeObject(json) as object[];
   var result=new List<Item>();
   foreach(object node in root??new object[0]){
    // Ignore spelling suggestions, compound derivatives and unrelated lemmas.
    var header=Providers.Read(node,"hwi");
    if(header==null)continue;
    bool exact=Same(Providers.Read(header,"hw") as string,word);
    var inflections=ListAt(node,"ins").Where(f=>Same(Providers.Read(f,"if") as string,word)).ToArray();
    var variants=ListAt(node,"ahws").Where(f=>Same(Providers.Read(f,"hw") as string,word))
     .Concat(ListAt(node,"vrs").Where(f=>Same(Providers.Read(f,"va") as string,word))).ToArray();
    if(!exact&&inflections.Length==0&&variants.Length==0)continue;
    var glosses=ListAt(node,"shortdef");
    if(glosses.Length==0)glosses=ListAt(node,"meta","app-shortdef","def");
    var item=new Item{
     Part=Clean(Providers.Read(node,"fl") as string),
     Definitions=glosses.OfType<string>().Select(Clean).Where(d=>d!="").Take(4).ToArray()
    };
    if(exact)AddSounds(item,header);
    foreach(object form in variants)AddSounds(item,form);
    foreach(object form in inflections)AddSounds(item,form,true);
    if(exact&&item.Sounds.Count==1)item.Example=FirstExample(Providers.Read(node,"def"),word);
    if(item.Definitions.Length>0||item.Sounds.Count>0)result.Add(item);
   }
   return result.ToArray();
  }
  public static async Task<Item[]> Lookup(Preferences opt,string word,CancellationToken ct){
   ct.ThrowIfCancellationRequested();
   if(!Enabled(opt,word))return new Item[0];
   if(Store.Count("MWLearners")>=1000)throw new InvalidOperationException("今日韦氏词典查询次数已达上限。");
   Store.ReserveUnits(new Config{Provider="MWLearners",Cap=1000},1);
   const string root="https://www.dictionaryapi.com/api/v3/references/learners/json/";
   string url=root+Uri.EscapeDataString(word)+"?key="+Uri.EscapeDataString(opt.WebsterKey.Trim());
   var bytes=await Providers.Fetch(url,opt.Get(opt.Active),ct,1048576,5000);
   ct.ThrowIfCancellationRequested();
   return Parse(Encoding.UTF8.GetString(bytes),word);
  }
  // Group only identical transcriptions supplied for this headword by the dictionary.
  internal sealed class Line {
   public Sound Audio;
   public string Part,British;
   public Pronunciation.Usage[] Senses;
  }
  static string PartLabel(string part){
   switch(part){
    case "noun":return "n.";
    case "verb":return "v.";
    case "adjective":return "adj.";
    case "adverb":return "adv.";
    case "preposition":return "prep.";
    case "pronoun":return "pron.";
    case "conjunction":return "conj.";
    case "interjection":return "interj.";
    case "auxiliary verb":return "aux.";
    case "definite article":case "indefinite article":return "art.";
    default:return part;
   }
  }
  internal static Line[] Lines(Item[] entries){
   var rows=entries.SelectMany(item=>item.Sounds.DefaultIfEmpty(),(item,sound)=>new{item,sound});
   return rows.GroupBy(r=>r.sound==null?"":r.sound.Ipa!=""?"/"+r.sound.Ipa:r.sound.Url)
    .Select(group=>{
     var audio=group.Select(r=>r.sound).OrderByDescending(s=>s!=null&&s.Url!="").First();
     var parts=group.Select(r=>PartLabel(r.item.Part)).Where(s=>s!="").Distinct();
     string label=String.Join("  ",parts);
     if(audio!=null&&audio.Form!=""){
      if(audio.Form.IndexOf("past",StringComparison.OrdinalIgnoreCase)>=0)label="过去式";
      else if(audio.Form.IndexOf("plural",StringComparison.OrdinalIgnoreCase)>=0)label="复数";
      else label=(label+"  "+audio.Form).Trim();
     }
     var senses=group.GroupBy(r=>r.item).Select(g=>{
      var item=g.Key;
      var form=g.Select(r=>r.sound==null?"":r.sound.Form).FirstOrDefault(f=>f!="")??"";
      if(form==""&&item.Sounds.Any(s=>s.Form!=""))form="原形";
      return new Pronunciation.Usage{Part=PartLabel(item.Part),Entry=item,Form=form,
       Gloss=item.Definitions.FirstOrDefault()??"",Example=item.Example};
     }).ToArray();
     string british=group.Where(r=>r.sound!=null&&r.sound.British!="").Select(r=>r.sound.British).FirstOrDefault()??"";
     return new Line{Part=label,Audio=audio,Senses=senses,British=british};
    }).Where(r=>r.Audio!=null||r.Part!="").ToArray();
  }
 }

 internal partial class Reader {
  void OpenWebsterLink(string url){
   try{Process.Start(new ProcessStartInfo(url){UseShellExecute=true});}
   catch(Exception){MessageBox.Show(this,"无法打开默认浏览器。","RingLex");}
  }
  void WebsterLogo(Control panel,int x,int y){
   var logo=new PictureBox{Image=Pal.ImageResource("mw.png"),SizeMode=PictureBoxSizeMode.Zoom,AccessibleName="Merriam-Webster"};
   logo.Disposed+=(s,e)=>logo.Image.Dispose();
   Pal.Place(panel,logo,x,y,50,50);
  }
  Webster.Item[] entries=new Webster.Item[0];
  bool pendingPlay,pendingSlow,autoPlayWord;
  CancellationTokenSource lookup;
  bool loadingWord;
  void StopLookup(){
   if(lookup!=null){lookup.Cancel();lookup.Dispose();lookup=null;}
   if(loadingWord&&webster!=null&&!webster.IsDisposed){webster.Enabled=true;webster.Text="韦氏词典  ›";}
   loadingWord=pendingPlay=autoPlayWord=false;
  }
  void ClearEntry(){
   StopLookup();
   entries=new Webster.Item[0];noEntry=false;
   readings=null;sounds=null;variants=null;selectedReading=0;
  }
  void ApplyEntry(){
   var lines=Webster.Lines(entries).Where(r=>r.Audio!=null).ToArray();
   var distinct=lines.Where(r=>r.Audio.Ipa!="").ToArray();
   if(distinct.Length>=2){
    readings=distinct.Select(row=>new Pronunciation{US=row.Audio.Ipa,UK=row.British,
     Specific=true,Recording=row.Audio,Senses=row.Senses}).ToArray();
    Pronunciation.MatchBritish(word,readings);
    Pronunciation.AddGlosses(readings,general);
    selectedReading=0;sounds=readings[0];variants=null;
    LayoutResultAtScale(true);
    if(compact&&view==null)ReplayButton().Focus();
   }else{
    var best=lines.FirstOrDefault(r=>r.Audio.Url!="")??lines.FirstOrDefault();
    if(best!=null){
     sounds.Recording=best.Audio;
     if(best.Audio.Ipa!="")sounds.US=best.Audio.Ipa;
     if(best.British!="")sounds.UK=best.British;
    }
    UpdateSoundButtons();
   }
  }
  async void LoadEntry(bool autoPlay){
   if(loadingWord||!Webster.Enabled(opt,word))return;
   string query=word;
   lookup=new CancellationTokenSource();
   var token=lookup.Token;
   autoPlayWord=autoPlay&&opt.AutoRead;
   loadingWord=true;webster.Enabled=false;webster.Text="查询中…";webster.AccessibleName="正在查询韦氏词典";
   BindWordAudio(playUS,"us");playSlow.Enabled=true;
   try{
    var result=await Webster.Lookup(opt,query,token);
    if(token.IsCancellationRequested||word!=query)return;
    entries=result;
    if(entries.Length==0){
     noEntry=true;webster.Text="韦氏官网 ↗";webster.AccessibleName="韦氏官网";Message("韦氏词典未收录该词条");return;
    }
    webster.AccessibleName="查看韦氏英文释义";
    ApplyEntry();
   }catch(OperationCanceledException){}
    catch(Exception ex){
     if(token.IsCancellationRequested)return;
     webster.Text="重新查询";webster.AccessibleName="重新查询韦氏词典";
     Message(ex is InvalidOperationException?ex.Message:"韦氏词典暂不可用");
    }finally{
     if(!token.IsCancellationRequested){
      loadingWord=false;webster.Enabled=true;lookup.Dispose();lookup=null;
      if(entries.Length>0)webster.Text="韦氏词典  ›";
      if(readings==null)UpdateSoundButtons();
      bool requested=pendingPlay,play=requested||autoPlayWord;
      pendingPlay=autoPlayWord=false;
      if(play&&view==null)Speak(requested?"us":lastAccent,requested&&pendingSlow);
     }
    }
  }
  bool noEntry;
  void ShowWebster(){
   if(opt.Active=="Offline"||!Webster.Headword(word))return;
   string website="https://www.merriam-webster.com/dictionary/"+Uri.EscapeDataString(word);
   if(!Webster.Enabled(opt,word)||noEntry){OpenWebsterLink(website);return;}
   if(entries.Length==0){LoadEntry(false);return;}
   Page("韦氏学习词典");top.Scene=Scene;
   var page=view;
   WebsterLogo(page,MarginX,43);
   FitLine(Pal.Label(page,word,MarginX+60,40,PageWidth-160,33,25,Pal.Light,false,"Georgia"),25);
   var state=Pal.Label(page,"Merriam-Webster’s Learner’s Dictionary",MarginX+60,73,PageWidth-60,23,12,Pal.Dim);
   Pal.Button(page,"韦氏官网 ↗",MarginX+PageWidth-94,43,94,32,()=>OpenWebsterLink(website),4,13);
   int y=106;
   page.SuspendLayout();
   try{
    foreach(var entry in entries){
     Pal.LineAt(page,MarginX,y,PageWidth);y+=9;
     if(entry.Part!=""){FitLine(Pal.Label(page,entry.Part,MarginX,y,PageWidth,24,16,Pal.Gold,true,"Georgia"),16);y+=26;}
     foreach(var sound in entry.Sounds){
      var current=sound;
      if(sound.Form!="")y=DetailText(sound.Form,MarginX,y,PageWidth,13,Pal.Dim);
      var b=Pal.Button(page,"美  "+(sound.Ipa==""?"录音":"/"+sound.Ipa+"/"),MarginX,y,PageWidth,30,
       async()=>{
        if(readings!=null){
         int i=Array.FindIndex(readings,r=>r.Recording.Ipa==current.Ipa);
         if(i>=0){selectedReading=i;sounds=readings[i];lastAccent="us";playSlow.Enabled=true;}
        }
        await voice.PlayWebster(current,opt,s=>{if(!page.IsDisposed)state.Text=s;});
       },9,15);
      b.Enabled=sound.Url!="";
      if(!b.Enabled)b.Cursor=Cursors.Default;
      tips.SetToolTip(b,b.Text);y+=32;
     }
     foreach(var def in entry.Definitions)y=DetailText(def,MarginX,y,PageWidth,14,Pal.Light)+3;
     y+=12;
    }
    page.AutoScrollMinSize=new Size(0,Pal.D(y+8));
   }finally{page.ResumeLayout();}
  }
 }
}
