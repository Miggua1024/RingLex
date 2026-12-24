using System;
using System.Net;
using System.Linq;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;
using System.Security.Cryptography;
using System.IO;
using System.Speech.Synthesis;
using System.Runtime.InteropServices;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Reflection;
[assembly:AssemblyTitle("戒语 · RingLex")]
[assembly:AssemblyProduct("RingLex")]
[assembly:AssemblyVersion("1.2.0.0")]
[assembly:AssemblyFileVersion("1.2.0.0")]
[assembly:AssemblyInformationalVersion("1.2")]
namespace Ring {
 internal class Config {
  public string Provider="MyMemory",Key="",Region="",Endpoint="",Model="",Proxy="",AppId="";
  public int Cap=0;
  public bool OnlyPrimary=false;
 }
 internal class Preferences {
  public static readonly string[] Ids={"MyMemory","Google","NiuTrans","Azure","Baidu","DeepL","GoogleCloud","OpenAI","Offline"};
  public static readonly string[] Names={"MyMemory（无需密钥）","Google 网页翻译（无需密钥）","小牛翻译","Microsoft Azure","百度翻译","DeepL","Google Cloud","OpenAI 兼容接口","离线模式"};
  public static int Index(string id){return Array.IndexOf(Ids,id);}
  // Keep compatibility with old profiles at the load boundary.
  public Preferences Normalize(){
   if(Sources==null)Sources=new Dictionary<string,Config>();
   if(Active=="Auto"){
    var old=Get("Auto");
    Active="MyMemory";
    Sources[Active]=new Config{Provider=Active,Proxy=old.Proxy,Cap=old.Cap,OnlyPrimary=old.OnlyPrimary};
   }
   if(Index(Active)<0)Active="Offline";
   if(Keys==null||Keys.Length!=3||Keys.Any(String.IsNullOrWhiteSpace))Keys=new Preferences().Keys;
   foreach(string id in Sources.Keys.Where(k=>Sources[k]==null).ToArray())Sources.Remove(id);
   return this;
  }
  public static string Label(string id){
   int index=Index(id);
   return index<0?"选择翻译源":index==0?"MyMemory":index==1?"Google 网页翻译":Names[index];
  }
  public bool Fallback(){return Active=="MyMemory"&&!Get(Active).OnlyPrimary;}
  public string Active="MyMemory", WebsterKey="";
  public Dictionary<string,Config> Sources=new Dictionary<string,Config>();
  public bool Gesture=true, AutoRead=false, UseAudio=true, Merge=true, UseCommons=false;
  public string[] Keys={"Alt+Q","Alt+W","Alt+E"};
  public Config Get(string id){
   Config c;if(!Sources.TryGetValue(id,out c)||c==null)Sources[id]=c=new Config();
   c.Provider=id;
   return c;
  }
  public Preferences Clone(){var js=new JavaScriptSerializer();return js.Deserialize<Preferences>(js.Serialize(this));}
 }
 internal class Store {
  public static string Folder=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"RingLex");
  public static T Load<T>(string name) where T:new(){
   try {
    string path=Path.Combine(Folder,name);
    if(!File.Exists(path))return new T();
    var data=ProtectedData.Unprotect(File.ReadAllBytes(path),null,DataProtectionScope.CurrentUser);
    return new JavaScriptSerializer{MaxJsonLength=16777216}.Deserialize<T>(Encoding.UTF8.GetString(data));
   } catch {return new T();}
  }
  public static void Save(string name,object obj){
   var js=new JavaScriptSerializer{MaxJsonLength=16777216};
   var data=ProtectedData.Protect(Encoding.UTF8.GetBytes(js.Serialize(obj)),null,DataProtectionScope.CurrentUser);
   Directory.CreateDirectory(Folder);
   var path=Path.Combine(Folder,name);var tmp=path+".tmp";
   File.WriteAllBytes(tmp,data);
   if(File.Exists(path))File.Replace(tmp,path,null);else File.Move(tmp,path);
  }
  static Dictionary<string,int> counts;
  static string Period(string id){return id+"-"+DateTime.Now.ToString(id=="MyMemory"||id=="Auto"||id=="Google"||id=="MWLearners"?"yyyyMMdd":"yyyyMM");}
  public static int Count(string id) {
   if(counts==null)counts=Load<Dictionary<string,int>>("usage.dat");
   int c;counts.TryGetValue(Period(id),out c);
   int old;
   if(id=="MyMemory"&&counts.TryGetValue(Period("Auto"),out old)){
    counts.Remove(Period("Auto"));
    counts[Period(id)]=c=(int)Math.Min(Int32.MaxValue,(long)c+old);
   }
   return c;
  }
  public static void Reserve(Config cfg,string q){
   ReserveUnits(cfg,q.Length);
  }
  internal static void ReserveUnits(Config cfg,int amount){
   var next=(long)Count(cfg.Provider)+amount;
   if(cfg.Cap>0&&next>cfg.Cap)throw new InvalidOperationException("已达到字符上限，请调整上限或切换翻译源。");
   counts[Period(cfg.Provider)]=(int)Math.Min(int.MaxValue,next);
   try{Save("usage.dat",counts);}catch{if(cfg.Cap>0)throw new InvalidOperationException("无法保存用量，请检查写入权限。");}
  }
 }
 internal enum TranslationMode { Auto, EnglishToChinese, ChineseToEnglish }
 internal static class TextTools {
  public static string Clean(string text,bool join){
   string q=text.Trim().Replace("\r\n","\n").Replace('\r','\n').Replace("\u00ad","").Replace("ﬁ","fi").Replace("ﬂ","fl");
   if(!join || q.IndexOf('\n')<0)return q;
   q=Regex.Replace(q,@"(?<=[A-Za-z])-[ \t]*\n[ \t]*(?=[a-z])","");
   q=Regex.Replace(q,@"[ \t]*\n[ \t]*","\n");
   return Regex.Replace(q,@"(?<=[^\n])\n(?!\n)"," ");
  }
  public static bool IsEnglish(string q){return Regex.Matches(q,@"[\u3400-\u9fff]").Count*2<=Regex.Matches(q,"[A-Za-z]").Count;}
  public static bool Single(string q){return q.Length<95&&Regex.IsMatch(q,@"^[A-Za-z][A-Za-z'\-’]+[.,!?;:]?$");}
  public static string Lines(string s){return s.Replace("\r\n","\n").Replace("\n","\r\n");}
  public static string Fingerprint(string s){using(var sha=SHA256.Create())return BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(s))).Replace("-","");}
  public static readonly Dictionary<string,string> Cache=new Dictionary<string,string>();
  public static async Task<string> Translate(string q,Config cfg,CancellationToken ct,bool toChinese,string context=null) {
#if RINGTEST
    if(q!="The model is accurate.")throw new InvalidOperationException("Unexpected test input blocked");
#endif
    if(cfg.Provider=="Offline")throw new InvalidOperationException(toChinese
      ?"本地词典未收录该内容。请切换至在线翻译源。"
      :"离线中译英仅支持已收录的词语。请切换至在线翻译源。");
    string from=toChinese?"en":"zh-CN",to=toChinese?"zh-CN":"en";
    string k=Fingerprint(String.Join("|",cfg.Provider,cfg.Model,cfg.Endpoint,cfg.OnlyPrimary.ToString(),from,to,
      context==null?"":Fingerprint(context),q));string result;
    if(Cache.TryGetValue(k,out result))return result;
    if(q.Length>30000)throw new InvalidOperationException("单次翻译限 30,000 个字符，请分段翻译。");
    if(cfg.Provider=="NiuTrans"&&String.IsNullOrWhiteSpace(cfg.Key))throw new InvalidOperationException("请在偏好设置中填写小牛翻译的 API 密钥。");
    Store.Reserve(cfg,cfg.Provider=="OpenAI"?q+context:q);
    result=await Providers.Translate(q,from,to,cfg,ct,context);
    ct.ThrowIfCancellationRequested();
    if(Cache.Count>=80)Cache.Clear();
    Cache[k]=result;
    return result;
  }
 }
 internal sealed class Pronunciation {
  public string UK="",US="",Common="",UkClip="",UsClip="";
  public bool Specific;
  public Webster.Sound Recording;
  internal sealed class Usage {
   public string Part,Gloss,Form="",Example="";
   public Webster.Item Entry;
   public string Meaning{get{return String.IsNullOrEmpty(Form)?Gloss:(Form+"  "+Gloss).Trim();}}
   public bool Chinese{get{return Regex.IsMatch(Gloss,"[一-鿿]");}}
   public override string ToString(){return Part+" "+Meaning;}
  }
  public Usage[] Senses=new Usage[0];
  public string Ipa(string accent){
   return Common!=""?Common:accent=="uk"?UK:US;
  }
  public string Phones(string accent){
   var ipa=Regex.Replace(Ipa(accent),@"\(([^()]+)\)","$1")
    .Replace("n̩","ən").Replace("l̩","əl").Replace("m̩","əm").Replace(".","").Replace("ː","").Replace("̯","").Replace("ɫ","l").Replace("r","ɹ");
   if(accent=="us")ipa=ipa.Replace("ɜɹ","ɝ").Replace("əɹ","ɚ");
   return Regex.IsMatch(ipa,@"\A[ˈˌaeiouæɑɔʊɪɛɜʌɒəɚɝbdfɡghjklmnpɹsʃtvwzʒðθŋ]{1,64}\z")?ipa.Replace("g","ɡ"):"";
  }
  public IEnumerable<Usage> Preview {
   get{
    var translated=Senses.Where(s=>s.Chinese);
    return translated.Any()?translated:Senses.Take(1);
   }
  }
  public static void AddGlosses(Pronunciation[] rows,string general){
   if(String.IsNullOrEmpty(general))return;
   // Only use an ECDICT part-of-speech gloss if that part maps to just one entry.
   var parts=rows.SelectMany(p=>p.Senses).GroupBy(s=>s.Part);
   foreach(var group in parts){
    if(group.Select(s=>s.Entry).Distinct().Count()!=1||group.First().Chinese)continue;
    foreach(string line in general.Split('\n')){
     var match=Regex.Match(line,@"^(v[ti]?|n|adj|adv|prep|pron|conj)\.\s+([\u4e00-\u9fff、，；]+)");
     if(!match.Success)continue;
     string pos=match.Groups[1].Value;
     if((pos.StartsWith("v")?"v":pos)+"."!=group.Key)continue;
     string meaning=String.Join("；",match.Groups[2].Value.Split('、','，','；').Where(s=>s.Length>0).Take(3));
     if(meaning.Length>0&&meaning.Length<22)foreach(var usage in group)usage.Gloss=meaning;
     break;
    }
   }
  }
  public string Definition {get{return String.Join("    ",Senses.Select(s=>s.ToString()));}}
  public static Pronunciation For(string word){
   var fields=Lexicon.Pronunciations(word);
   var p=new Pronunciation{UK=fields[0],US=fields[1],UkClip=fields[2],UsClip=fields[3]};
   return p;
  }
  // Match only after Webster has split the readings. Preserve non-initial
  // stress, and reject any accent pair that could belong to multiple rows.
  static string MatchKey(string ipa){
   return ipa.TrimStart('ˈ').Replace("ɹ","r").Replace("ɡ","g").Replace("ː","")
    .Replace(".","").Replace("͡","").Replace("̯","").Replace("oɚ","ɔr").Replace("ɚ","ər");
  }
  internal static void MatchBritish(string word,Pronunciation[] groups){
   var data=Lexicon.Pronunciations(word);
   foreach(var row in groups){
    string key=MatchKey(row.US);
    if(key==""||groups.Count(r=>MatchKey(r.US)==key)!=1)continue;
    string british="",clip="";
    bool ambiguous=false;
    for(int i=4;i+2<data.Length;i+=3){
     if(MatchKey(data[i])!=key)continue;
     if(british!=""&&MatchKey(british)!=MatchKey(data[i+1])){ambiguous=true;break;}
     british=data[i+1];
     if(data[i+2]!="")clip=data[i+2];
    }
    if(ambiguous)continue;
    if(british==""&&MatchKey(data[0])==key)british=data[0];
    if(row.UK=="")row.UK=british;
    if(MatchKey(row.UK)==MatchKey(british))row.UkClip=clip;
   }
  }
  public static string[] Variants(string word){
   string data=Lexicon.Variants(word);
   if(!String.IsNullOrEmpty(data))try{return new JavaScriptSerializer().Deserialize<string[]>(data);}
   catch(ArgumentException){}catch(InvalidOperationException){}
   return null;
  }
 }
 internal sealed class Voice : IDisposable {
  [DllImport("winmm.dll",CharSet=CharSet.Unicode)]static extern int mciSendString(string command,StringBuilder result,int len,IntPtr handle);
  SpeechSynthesizer speech;CancellationTokenSource source;
  bool media;
  string temporary,pending;
  void ClearTemporary(){
   if(temporary==null)return;
   try{File.Delete(temporary);}catch(IOException){}catch(UnauthorizedAccessException){}
   temporary=null;
  }
  public void Stop(){
   pending=null;
   if(source!=null){source.Cancel();source.Dispose();source=null;}
   if(speech!=null){try{speech.SpeakAsyncCancelAll();}catch{}}
   if(media){mciSendString("close ringSound",null,0,IntPtr.Zero);media=false;}
   ClearTemporary();
  }
  public void Dispose(){Stop();if(speech!=null)speech.Dispose();}
  static string AudioStem(string word,string accent,string clip){
   string key=String.IsNullOrEmpty(clip)?word.ToLowerInvariant()+accent:"Commons/"+clip;
   return Path.Combine(Store.Folder,"Audio",TextTools.Fingerprint(key).Substring(0,30));
  }
  static string CachedAudio(string stem){
   foreach(string ext in new[]{".mp3",".wav"})if(File.Exists(stem+ext))return stem+ext;
   return null;
  }
  internal static async Task<string> Audio(string word,string accent,Config cfg,CancellationToken ct,string clip=""){
   if(!Regex.IsMatch(word,clip==""?@"\A[a-zA-Z\-']{1,70}\z":@"\A[a-zA-Z\-'\x20]{1,70}\z"))return null;
   word=word.ToLowerInvariant();
   var dir=Path.Combine(Store.Folder,"Audio");
   bool commons=clip!="";
   if(commons&&!Regex.IsMatch(clip,@"\A[a-f0-9]/[a-f0-9]{2}/[A-Za-z0-9_().%'-]+\.(ogg|oga|wav|flac)\z"))return null;
   string stem=AudioStem(word,accent,clip);
   string cached=CachedAudio(stem);
   if(cached!=null)return cached;
   if(cfg.Provider=="Offline")return null;
   string url=commons?"https://upload.wikimedia.org/wikipedia/commons/transcoded/"+clip+"/"+Path.GetFileName(clip)+".mp3"
     :"https://dict.youdao.com/dictvoice?audio="+Uri.EscapeDataString(word)+"&type="+(accent=="uk"?"1":"2");
   var data=await Providers.Fetch(url,cfg,ct,1048576,3500);
   ct.ThrowIfCancellationRequested();
   if(data.Length<256)return null;
   bool wave=Encoding.ASCII.GetString(data,0,4)=="RIFF"&&Encoding.ASCII.GetString(data,8,4)=="WAVE";
   if(!wave&&!((data[0]==255&&(data[1]&224)==224)||(data[0]==73&&data[1]==68&&data[2]==51)))return null;
   Directory.CreateDirectory(dir);
   string name=stem+(wave?".wav":".mp3");
   File.WriteAllBytes(name,data);
   return name;
  }
  bool Play(string file,bool slow=false){
   if(file==null)return false;
   media=mciSendString("open \""+file+"\" type "+(file.EndsWith(".wav")?"waveaudio":"mpegvideo")+" alias ringSound",null,0,IntPtr.Zero)==0;
   if(!media)return false;
   if((!slow||mciSendString("set ringSound speed 750",null,0,IntPtr.Zero)==0)&&
      mciSendString("play ringSound",null,0,IntPtr.Zero)==0)return true;
   mciSendString("close ringSound",null,0,IntPtr.Zero);media=false;return false;
  }
  VoiceInfo[] installed;
  VoiceInfo EnglishVoice(string accent){
   if(installed==null)try{
    if(speech==null)speech=new SpeechSynthesizer();
    installed=speech.GetInstalledVoices().Where(v=>v.Enabled).Select(v=>v.VoiceInfo).ToArray();
   }catch{installed=new VoiceInfo[0];}
   return installed.FirstOrDefault(v=>v.Culture.Name==(accent=="uk"?"en-GB":"en-US"));
  }
  static async Task<byte[]> RemoteBytes(Webster.Sound sound,Preferences opt,CancellationToken token){
   if(opt.Active=="Offline"||String.IsNullOrWhiteSpace(opt.WebsterKey)||sound==null||String.IsNullOrEmpty(sound.Url))return null;
   return await Providers.Fetch(sound.Url,opt.Get(opt.Active),token,1048576,5000);
  }
  // MCI requires a file. Close it and discard the transient MP3 when playback ends.
  bool PlayRemote(byte[] bytes,bool slow,CancellationToken token){
   if(token.IsCancellationRequested||bytes==null||bytes.Length<256||!((bytes[0]==255&&(bytes[1]&224)==224)||Encoding.ASCII.GetString(bytes,0,3)=="ID3"))return false;
   temporary=Path.Combine(Path.GetTempPath(),"RingLex-"+Guid.NewGuid().ToString("N")+".mp3");
   try{
    File.WriteAllBytes(temporary,bytes);
    if(!Play(temporary,slow))return false;
    ReleaseAfterPlayback(token);
    return true;
   }finally{if(!media)ClearTemporary();}
  }
  async void ReleaseAfterPlayback(CancellationToken token){
   var mode=new StringBuilder(32);
   for(int attempt=0;attempt<150;attempt++){
    await Task.Delay(250);
    if(token.IsCancellationRequested||!media)return;
    if(mciSendString("status ringSound mode",mode,mode.Capacity,IntPtr.Zero)!=0||mode.ToString()!="playing")break;
   }
   Stop();
  }
  public async Task PlayWebster(Webster.Sound sound,Preferences opt,Action<string> msg,bool slow=false){
   if(sound==null||String.IsNullOrEmpty(sound.Url)||opt.Active=="Offline")return;
   string id=sound.Url+(slow?"|slow":"");
   if(pending==id)return;
   Stop();source=new CancellationTokenSource();var token=source.Token;
   pending=id;
   try{
    msg("正在加载发音…");
    var bytes=await RemoteBytes(sound,opt,token);
    if(PlayRemote(bytes,slow,token)){msg(slow?"美式发音  ·  0.75×":"美式发音");return;}
   }catch(OperationCanceledException){}
    catch(IOException){}
    catch(UnauthorizedAccessException){}
    catch(InvalidOperationException){}
    finally{if(!token.IsCancellationRequested)pending=null;}
   if(!token.IsCancellationRequested)msg("录音暂不可用，请稍后重试。");
  }
  public string Source(string text,Pronunciation p,string accent,Preferences opt){
   if(p==null||p.Specific&&p.Ipa(accent)=="")return "";
   if(accent=="us"&&p.Recording!=null&&p.Recording.Url!=""&&Webster.Enabled(opt,text))return "Merriam-Webster";
   string clip=accent=="uk"?p.UkClip:p.UsClip;
   if(opt.UseCommons&&!String.IsNullOrEmpty(clip)&&Webster.Headword(text)&&
      (opt.Active!="Offline"||CachedAudio(AudioStem(text,accent,clip))!=null))return "Wikimedia Commons";
   if(!p.Specific&&opt.UseAudio&&Regex.IsMatch(text,@"\A[a-zA-Z\-']{1,70}\z")&&
      (opt.Active!="Offline"||CachedAudio(AudioStem(text,accent,""))!=null))return "有道词典";
   return (!p.Specific||p.Phones(accent)!="")&&EnglishVoice(accent)!=null?"系统语音":"";
  }
  public async Task Say(string text,string accent,bool slow,Pronunciation p,Preferences opt,Action<string> msg){
   if(p==null){ReadText(text,msg);return;}
   string request=String.Join("|",text,accent,p.Ipa(accent),slow?"slow":"normal");
   if(request==pending)return;
   Stop();source=new CancellationTokenSource();var ct=source.Token;
   pending=request;
   try{await SayCore(text,accent,slow,p,opt,msg,ct);}
   finally{if(!ct.IsCancellationRequested)pending=null;}
  }
  async Task SayCore(string text,string accent,bool slow,Pronunciation p,Preferences opt,Action<string> msg,CancellationToken ct){
   string caption=(accent=="uk"?"英音":"美音")+(p.Specific?" /"+p.Ipa(accent)+"/":"")+" · ";
   string speed=slow?"  ·  0.75×":"";
   if(accent=="us"&&p.Recording!=null&&p.Recording.Url!=""&&Webster.Enabled(opt,text)){
    msg("正在加载美式发音…");
    try{
     var bytes=await RemoteBytes(p.Recording,opt,ct);
     if(PlayRemote(bytes,slow,ct)){msg("美式发音 · Merriam-Webster"+speed);return;}
    }catch(OperationCanceledException){return;}
     catch(IOException){}catch(InvalidOperationException){}catch(UnauthorizedAccessException){}
    if(ct.IsCancellationRequested)return;
   }
   // A spelling-only recording cannot disambiguate an individual reading.
   string clip=accent=="uk"?p.UkClip:p.UsClip;
   var cfg=opt.Get(opt.Active);
   for(int attempt=0;attempt<2;attempt++){
    bool commons=attempt==0;
    if(commons?(!opt.UseCommons||String.IsNullOrEmpty(clip)):(!opt.UseAudio||p.Specific))continue;
    if(ct.IsCancellationRequested)return;
    string provider=commons?"Wikimedia Commons":"有道词典";
    msg("正在加载"+provider+"录音…");
    try{
     string file=await Audio(text,accent,cfg,ct,commons?clip:"");
     if(ct.IsCancellationRequested)return;
     if(Play(file,slow)){msg(caption+provider+speed);return;}
    }catch(OperationCanceledException){return;}
     catch(IOException){}catch(InvalidOperationException){}catch(UnauthorizedAccessException){}
   }
   if(ct.IsCancellationRequested)return;
   var voice=EnglishVoice(accent);
   if(voice!=null)try{
    speech.SelectVoice(voice.Name);speech.Rate=slow?-4:0;
    if(p.Specific){
     var phones=p.Phones(accent);
     if(phones==""){msg("暂无对应发音");return;}
     var prompt=new PromptBuilder(voice.Culture);
     prompt.AppendTextWithPronunciation(text,phones);
     speech.SpeakAsync(prompt);
    }else speech.SpeakAsync(text);
    msg(caption+"系统语音"+(slow?"  ·  慢速":""));
    return;
   }catch(ArgumentException){}catch(InvalidOperationException){}catch(FormatException){}
   msg("暂无匹配的录音或系统语音");
  }
  public void ReadText(string text,Action<string> msg){
   if(String.IsNullOrWhiteSpace(text))return;
   Stop();
   try{
    if(speech==null)speech=new SpeechSynthesizer();
    var language=TextTools.IsEnglish(text)?"en":"zh";
    var voice=speech.GetInstalledVoices().FirstOrDefault(x=>x.Enabled&&x.VoiceInfo.Culture.TwoLetterISOLanguageName==language);
    if(voice==null){msg("未安装对应语言的系统语音");return;}
    speech.SelectVoice(voice.VoiceInfo.Name);speech.Rate=0;speech.SpeakAsync(text);
    msg("正在朗读原文");
   }catch(Exception){msg("无法朗读，请检查系统语音设置。");}
  }
 }
 internal static class App {
  [STAThread] public static void Main(string[] args){
   bool created;
   using(var gate=new Mutex(true,@"Local\RingLex_Tray_26",out created)){
    if(!created){Native.PostMessage(new IntPtr(0xffff),Native.Wake,IntPtr.Zero,IntPtr.Zero);return;}
    Application.EnableVisualStyles();Application.SetCompatibleTextRenderingDefault(false);
    ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
    Application.ThreadException+=(o,e)=>MessageBox.Show("本次操作未完成。"+e.Exception.GetType().Name,"戒语",MessageBoxButtons.OK,MessageBoxIcon.Warning);
    using(var main=new Reader()){
     main.Start(args.Contains("--tray")||args.Contains("--ring"));
     Application.Run();
    }
    gate.ReleaseMutex();
   }
  }
 }
}
