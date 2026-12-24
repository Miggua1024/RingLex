using System;
using System.Windows.Forms;
using System.Drawing;
using System.Linq;
using System.Collections.Generic;
namespace Ring {
 internal partial class Reader {
  HintBox Field(Control p,int y,string caption,string val,string hint,bool secret=false,int x=0,int w=PageWidth){
   Pal.Label(p,caption,x,y,82,35,12,Pal.Dim);
   var pad=Pal.Box(p,x+84,y,w-84,35,Pal.Card);
   var b=Pal.Input(pad,hint,3,3,w-106,24,13,false);
   b.UseSystemPasswordChar=secret;b.Text=val??"";b.AccessibleName=caption;
   tips.SetToolTip(b,hint);
   return b;
  }
  Leaf Toggle(Control p,int x,int y,int w,string title,bool initial,Action<bool> change){
   var btn=Pal.Button(p,"",x,y,w,30,()=>{},6,12.5f);btn.LeftAlign=true;
   Action draw=()=>{btn.Picked=initial;btn.Text=title;btn.AccessibleName=title+(initial?"，已开启":"，已关闭");btn.Invalidate();};
   btn.Click+=(s,e)=>{initial=!initial;change(initial);draw();};draw();return btn;
  }
  void Settings(){
   Page("偏好设置",true);
   var edited=opt.Clone();
   // Only the fields scroll. Keep navigation and Save accessible at all times.
   var fields=Pal.Panel(view,0,48,W,286,Pal.Base);
   fields.Name="PreferenceFields";fields.AutoScroll=true;
   if(!SystemInformation.HighContrast)Native.SetWindowTheme(fields.Handle,"DarkMode_Explorer",null);
   var pane=Pal.Panel(fields,MarginX,0,PageWidth,525,Pal.Base);
   var options=Pal.Panel(pane,0,43,PageWidth,213,Pal.Base);
   var note=Pal.Label(pane,"",1,255,PageWidth-2,28,11.7f,Pal.Dim);
   Pal.LineAt(pane,0,291,PageWidth);
   var l=new[]{"划词","截图","输入"};
   for(int i=0;i<3;i++){
    int n=i;
    Pal.Label(pane,l[i],i*124,301,34,34,12,Pal.Dim);
    var pad=Pal.Box(pane,34+i*124,301,82,34,Pal.Card);
    var key=Pal.Input(pad,"",0,3,66,21,12,false);
    key.Text=edited.Keys[i];key.ReadOnly=true;key.TextAlign=HorizontalAlignment.Center;
    tips.SetToolTip(key,key.Text+"  ·  单击后设置快捷键");
    key.TextChanged+=(s,e)=>tips.SetToolTip(key,key.Text+"  ·  单击后设置快捷键");
    key.Enter+=(s,e)=>key.SelectAll();
    key.KeyDown+=(s,e)=>{
      if(e.KeyCode==Keys.Tab)return;
      e.SuppressKeyPress=true;
      if(e.KeyCode<Keys.A||e.KeyCode>Keys.Z||!(e.Control||e.Alt))return;
      edited.Keys[n]=new KeysConverter().ConvertToInvariantString(e.KeyData);key.Text=edited.Keys[n];
    };
   }
   Toggle(pane,0,344,DetailWidth,"Alt 拖选翻译",edited.Gesture,v=>edited.Gesture=v);
   Toggle(pane,DetailStep,344,DetailWidth,"查词后自动朗读",edited.AutoRead,v=>edited.AutoRead=v);
   Toggle(pane,0,377,DetailWidth,"有道发音与缓存",edited.UseAudio,v=>edited.UseAudio=v);
   Toggle(pane,DetailStep,377,DetailWidth,"合并 PDF 断行",edited.Merge,v=>edited.Merge=v);
   Toggle(pane,0,409,PageWidth,"Wikimedia Commons 录音与缓存",edited.UseCommons,v=>edited.UseCommons=v);
   Pal.LineAt(pane,0,448,PageWidth);
   WebsterLogo(pane,0,460);
   var keyBox=Field(pane,454,"韦氏密钥",edited.WebsterKey,"Learner’s Dictionary",true,55,PageWidth-55);
   keyBox.TextChanged+=(s,e)=>edited.WebsterKey=keyBox.Text.Trim();
   tips.SetToolTip(keyBox,"查询英文词条时向韦氏发送词头。留空时仅提供官网链接。");
   Pal.Label(pane,"配置后优先使用韦氏美音",57,490,PageWidth-160,26,12,Pal.Dim);
   var register=Pal.Button(pane,"申请密钥 ↗",PageWidth-99,489,99,28,()=>OpenWebsterLink("https://dictionaryapi.com/register/index"),4,12);
   Pal.LineAt(view,MarginX,352,Inner);
   AddHomeButton(view,MarginX-4,365);
   var state=Pal.Label(view,"密钥在本机加密保存",MarginX+32,361,Inner-145,34,12,Pal.Dim);
   var picker=Pal.Button(pane,"",0,0,PageWidth,35,()=>{},1,13);picker.LeftAlign=true;
   Action refresh=()=>{
    options.SuspendLayout();
    while(options.Controls.Count>0)options.Controls[0].Dispose();
    string id=edited.Active;int index=Preferences.Index(id);
    picker.Text=Preferences.Names[index];
    register.Enabled=keyBox.Enabled=id!="Offline";
    var cfg=edited.Get(id);int y=0;
    Action<string,string,string,Action<string>,bool> field=(name,val,hint,write,secret)=>{
      var box=Field(options,y,name,val,hint,secret);box.TextChanged+=(s,e)=>write(box.Text.Trim());y+=42;
    };
    if(id=="MyMemory")field("电子邮箱",cfg.AppId,"可选，填写后将发送至 MyMemory",v=>cfg.AppId=v,false);
    if(id=="Baidu")field("APP ID",cfg.AppId,"百度翻译 APP ID",v=>cfg.AppId=v,false);
    if(id=="OpenAI"){
      field("接口地址",cfg.Endpoint,"https://api.openai.com/v1",v=>cfg.Endpoint=v,false);
      field("模型名称",cfg.Model,"输入模型名称",v=>cfg.Model=v,false);
    }
    if(id=="Azure")field("资源区域",cfg.Region,"资源区域或 global",v=>cfg.Region=v,false);
    if(index>=2&&id!="Offline")field("API 密钥",cfg.Key,id=="OpenAI"?"按接口要求填写":id=="NiuTrans"?"小牛翻译 API 密钥":"输入密钥",v=>cfg.Key=v,true);
    if(id!="Offline"){
     field("HTTP 代理",cfg.Proxy,"留空使用系统代理，direct 表示直连",v=>cfg.Proxy=v,false);
     var limit=Field(options,y,index<2?"每日字符上限":"每月字符上限",cfg.Cap>0?cfg.Cap.ToString():"","留空不限制");
     limit.TextChanged+=(s,e)=>{int cap=0;string v=limit.Text.Trim();cfg.Cap=v==""?0:Int32.TryParse(v,out cap)&&cap>0?cap:-1;};y+=42;
     if(id=="MyMemory"){Toggle(options,0,y,PageWidth,"请求失败时切换至 Google 网页翻译",!cfg.OnlyPrimary,v=>cfg.OnlyPrimary=!v);y+=30;}
     if(y<170){
       string tip=id=="MyMemory"?"每日用量有限。请勿提交敏感内容。":
        id=="NiuTrans"?"原文仅发送至小牛翻译，费用以服务商账单为准。":
        id=="Google"?"非官方接口，可能限制请求频率。": "费用以服务商账单为准。";
       Pal.Label(options,tip,1,y,PageWidth-2,Math.Min(64,213-y),12,Pal.Dim);
     }
     note.Text=(index<2?"今日":"本月")+"用量估算  ·  "+Store.Count(id).ToString("N0")+" 个字符";
    }else {
     Pal.Label(options,"支持本地查词、截图识别和离线发音。\n在线翻译和韦氏词典已停用。",1,8,PageWidth-2,145,14,Pal.Dim);
     note.Text="";
    }
    options.ResumeLayout();
   };
   picker.Click+=(s,e)=>{
    var choices=new ContextMenuStrip{Renderer=new DarkRenderer(),ShowImageMargin=false,Font=Pal.F(13)};
    for(int i=0;i<Preferences.Ids.Length;i++){
     int n=i;choices.Items.Add(Preferences.Names[i],null,(o,a)=>{edited.Active=Preferences.Ids[n];refresh();});
    }
    choices.Closed+=(o,a)=>BeginInvoke((Action)(()=>choices.Dispose()));
    choices.Show(picker,0,picker.Height);
   };
   Pal.Button(view,"保存设置",W-MarginX-106,360,106,36,()=>{
    if(edited.Active=="NiuTrans"&&String.IsNullOrWhiteSpace(edited.Get("NiuTrans").Key)){state.Text="请填写小牛翻译的 API 密钥";return;}
    if(edited.Keys.Distinct().Count()!=3){state.Text="快捷键重复，请重新设置";return;}
    if(edited.Sources.Values.Any(c=>c.Cap<0)){state.Text="请输入正整数或留空";return;}
    try{Store.Save("settings.dat",edited);}catch{state.Text="保存失败，请检查写入权限";return;}
    bool sameDictionary=opt.WebsterKey==edited.WebsterKey&&Webster.Enabled(edited,word);
    TextTools.Cache.Clear();opt=edited;Back();if(alive)SetupKeys();
    if(word!=""){
     if(!sameDictionary||entries.Length==0){ClearEntry();ShowSounds();}
     else if(readings==null)UpdateSoundButtons();
     LayoutResult(true);copy.Visible=collect.Visible=last!="";
    }
    Message(failed!=""?failed:"设置已保存");
   },2);
   refresh();
  }
 }
}
