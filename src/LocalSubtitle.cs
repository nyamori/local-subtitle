using System;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Security.Cryptography;
using System.Diagnostics;
using System.Text;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using System.Drawing;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Reflection;
using System.Management;

[assembly: AssemblyVersion(Program.VersionTag + ".0")]
[assembly: AssemblyFileVersion(Program.VersionTag + ".0")]
[assembly: AssemblyInformationalVersion(Program.VersionTag)]
static class Program {
  public const string VersionTag="1.1.0";
  const string GpuUrl="https://github.com/mudler/parakeet.cpp/releases/download/v0.6.1/parakeet-v0.6.1-lib-win-vulkan-x64.zip";
  const string GpuHash="7ff5e20ecba4a2c78acec2917ee8ded9b416b52ba4e87e02bab43c02c2311722";
  static bool HasNvidia(){try{using(var w=new ManagementObjectSearcher("SELECT Name FROM Win32_VideoController"))foreach(ManagementObject o in w.Get())if(Convert.ToString(o["Name"]).IndexOf("NVIDIA",StringComparison.OrdinalIgnoreCase)>=0)return true;}catch{}return false;}
  const string NativeUrl="https://github.com/mudler/parakeet.cpp/releases/download/v0.6.1/parakeet-v0.6.1-lib-win-cpu-x64.zip";
  const string NativeHash="95b41515efeab246094d1793a1c0a12d727bc1cc01e4c28fe37a16a994b26774";
  const string EngineUrl="https://github.com/mudler/parakeet.cpp/releases/download/v0.6.1/parakeet-v0.6.1-bin-win-cpu-x64.zip";
  const string FfmpegUrl="https://github.com/GyanD/codexffmpeg/releases/download/9.1/ffmpeg-9.1-essentials_build.zip";
  const string VadUrl="https://huggingface.co/mudler/parakeet-cpp-gguf/resolve/07a08a3a405d20c5434b9a1442f6e6cf571f57ad/silero-vad-f16.gguf";
  const string VadHash="8160489282352accc0e95925c2f6bf3d76fb8f7bccdce5c7e46808cb15e8443c";
  const string ModelUrl="https://huggingface.co/mudler/parakeet-cpp-gguf/resolve/07a08a3a405d20c5434b9a1442f6e6cf571f57ad/nemotron-3.5-asr-streaming-0.6b-f16.gguf";
  const string ModelHash="b64413c3886edf2b45eb3e757f911f1bc8020b7cf157622cd0bd0452c6d84aac";
  const long ModelSize=1484324992L;
  static readonly string Exe=Application.ExecutablePath;
  static readonly string[] Languages={"自动检测|auto","日语|ja-JP","简体中文|zh-CN","英语（美国）|en-US","韩语|ko-KR","法语|fr-FR","德语|de-DE","西班牙语|es-ES","葡萄牙语|pt-BR","意大利语|it-IT","俄语|ru-RU","越南语|vi-VN","泰语|th-TH","印度尼西亚语|id-ID","阿拉伯语|ar-AR","印地语|hi-IN"};
  [STAThread] static void Main(string[] args) {
    Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
    ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
    try {
      if(args.Length==1 && args[0]=="--self-test"){ SelfTest();return; }
      if(args.Length==5 && (args[0]=="--validate"||args[0]=="--validate-gpu"||args[0]=="--validate-gpu-noalign"||args[0]=="--validate-gpu-aed"||args[0]=="--validate-cpu-aed")){string log=Path.Combine(args[1],"validation.log");try{string dst;using(var native=new NativeModel(args[1],args[0].StartsWith("--validate-gpu"))){dst=ConvertFile(args[1],args[2],args[3],args[4],(t,p)=>File.AppendAllText(log,t+Environment.NewLine),CancellationToken.None,native,args[0]=="--validate-gpu",0,args[0].EndsWith("-aed"));}File.AppendAllText(log,"OUTPUT="+dst+Environment.NewLine);}catch(Exception ex){File.AppendAllText(log,ex.ToString());Environment.ExitCode=1;}return;}
      string here=Path.GetDirectoryName(Exe);
      if(File.Exists(Path.Combine(here,"installed.txt")) && Ready(here)) Application.Run(new CaptionForm(here));
      else Application.Run(new InstallForm());
    } catch(Exception e){MessageBox.Show(e.Message,"本地字幕",MessageBoxButtons.OK,MessageBoxIcon.Error);}
  }
  static string FindExe(string folder,string name){if(!Directory.Exists(folder))return null;return Directory.GetFiles(folder,name,SearchOption.AllDirectories).FirstOrDefault();}
  static bool Ready(string path){return File.Exists(Path.Combine(path,"models","silero-vad.gguf")) && File.Exists(Path.Combine(path,"models","nemotron.gguf")) && new FileInfo(Path.Combine(path,"models","nemotron.gguf")).Length==ModelSize && FindExe(Path.Combine(path,"native"),"parakeet.dll")!=null && FindExe(Path.Combine(path,"ffmpeg"),"ffmpeg.exe")!=null;}
  static string Hash(string p){using(var sha=SHA256.Create())using(var s=File.OpenRead(p))return BitConverter.ToString(sha.ComputeHash(s)).Replace("-","").ToLowerInvariant();}
  static void Download(string url,string path,long expected,string hash,Action<string,int> status,CancellationToken ct) {
    if(File.Exists(path) && (expected==0 || new FileInfo(path).Length==expected) && (hash==null || Hash(path)==hash)) return;
    string tmp=path+".partial"; long existing=File.Exists(tmp)?new FileInfo(tmp).Length:0;
    if(expected>0 && existing==expected && (hash==null || Hash(tmp)==hash)){if(File.Exists(path))File.Delete(path);File.Move(tmp,path);return;}
    if(expected>0 && existing>=expected)existing=0;
    var request=(HttpWebRequest)WebRequest.Create(url);request.AllowAutoRedirect=true;request.UserAgent="LocalSubtitle/1.0";request.Timeout=60000;request.ReadWriteTimeout=60000;
    if(existing>0)request.AddRange(existing);
    using(ct.Register(()=>request.Abort()))
    using(var response=(HttpWebResponse)request.GetResponse()){
      bool resumed=existing>0 && response.StatusCode==HttpStatusCode.PartialContent;
      if(!resumed)existing=0;
      long total=expected>0?expected:(response.ContentLength>0?response.ContentLength+existing:0);
      using(var input=response.GetResponseStream())using(var output=File.Open(tmp,resumed?FileMode.Append:FileMode.Create,FileAccess.Write,FileShare.Read)){
        byte[] buf=new byte[262144];long n=existing;int got;var watch=Stopwatch.StartNew();
        while((got=input.Read(buf,0,buf.Length))>0){ct.ThrowIfCancellationRequested();output.Write(buf,0,got);n+=got;if(watch.ElapsedMilliseconds>350){status(Path.GetFileName(path)+"  "+(n/1048576d).ToString("F1")+" / "+(total>0?(total/1048576d).ToString("F1"):"?")+" MB",total>0?(int)Math.Min(99,n*100/total):0);watch.Restart();}}
      }
    }
    if(expected>0 && new FileInfo(tmp).Length!=expected)throw new IOException("下载大小不符："+Path.GetFileName(path));
    if(hash!=null){status("正在校验模型 SHA256",99);if(Hash(tmp)!=hash){File.Delete(tmp);throw new IOException("模型校验失败，请重新安装。");}}
    if(File.Exists(path))File.Delete(path);File.Move(tmp,path);status(Path.GetFileName(path)+" 已完成",100);
  }
  static void Extract(string zip,string dest,CancellationToken ct) {
    Directory.CreateDirectory(dest);string root=Path.GetFullPath(dest)+Path.DirectorySeparatorChar;
    using(var ar=ZipFile.OpenRead(zip))foreach(var ent in ar.Entries){
      ct.ThrowIfCancellationRequested();string target=Path.GetFullPath(Path.Combine(dest,ent.FullName));
      if(!target.StartsWith(root,StringComparison.OrdinalIgnoreCase))throw new IOException("发行包包含无效路径");
      if(String.IsNullOrEmpty(ent.Name)){Directory.CreateDirectory(target);continue;}
      Directory.CreateDirectory(Path.GetDirectoryName(target));ent.ExtractToFile(target,true);
    }
  }
  static void Install(string root,Action<string,int> status,CancellationToken ct,bool installGpu,bool installAed=false) {
    Directory.CreateDirectory(root); long missing=0;string existingModel=Path.Combine(root,"models","nemotron.gguf");if(!File.Exists(existingModel)||new FileInfo(existingModel).Length!=ModelSize)missing+=ModelSize;if(FindExe(Path.Combine(root,"ffmpeg"),"ffmpeg.exe")==null)missing+=300L*1024*1024;if(installGpu&&!GpuReady(root))missing+=100L*1024*1024;if(installAed&&!AedReady(root))missing+=15L*1024*1024;try{var drive=new DriveInfo(Path.GetPathRoot(Path.GetFullPath(root)));if(drive.IsReady&&drive.AvailableFreeSpace<missing+100L*1024*1024)throw new IOException("安装磁盘空间不足，请选择其他目录。");}catch(ArgumentException){} string dl=Path.Combine(root,"downloads");Directory.CreateDirectory(dl); Directory.CreateDirectory(Path.Combine(root,"models"));
    string engine=Path.Combine(dl,"parakeet.zip"),ff=Path.Combine(dl,"ffmpeg.zip"),model=Path.Combine(root,"models","nemotron.gguf");
    if(FindExe(Path.Combine(root,"native"),"parakeet.dll")==null){status("下载常驻识别引擎",0);string nz=Path.Combine(dl,"parakeet-native.zip");Download(NativeUrl,nz,1169291L,NativeHash,status,ct);status("解压识别引擎",0);Extract(nz,Path.Combine(root,"native"),ct);}
    if(FindExe(Path.Combine(root,"ffmpeg"),"ffmpeg.exe")==null){status("下载音视频解码器",0);Download(FfmpegUrl,ff,119467219L,"b9bbbb3acece000cbeec994f856649354e52c773807841e78908374b24d658fd",status,ct);status("解压 FFmpeg",0);Extract(ff,Path.Combine(root,"ffmpeg"),ct);}
    if(installGpu && !GpuReady(root)){try{InstallGpuComponent(root,status,ct);}catch(Exception ex){ct.ThrowIfCancellationRequested();status("GPU加速安装失败，保留CPU："+ex.Message,0);}}
    status("下载 Nemotron 3.5 模型（约 1.48 GB）",0);Download(ModelUrl,model,ModelSize,ModelHash,status,ct);
    status("下载 Silero VAD 停顿检测（1.3MB）",0);Download(VadUrl,Path.Combine(root,"models","silero-vad.gguf"),1264928L,VadHash,status,ct);
    if(installAed){try{InstallAed(root,status,ct);}catch(Exception ex){ct.ThrowIfCancellationRequested();status("音乐检测安装未完成，基础功能仍可用："+ex.Message,0);}} if(!Ready(root))throw new IOException("安装文件不完整。");
    string target=Path.Combine(root,"LocalSubtitle.exe");
    if(!String.Equals(Path.GetFullPath(Exe),Path.GetFullPath(target),StringComparison.OrdinalIgnoreCase))File.Copy(Exe,target,true);
    File.WriteAllText(Path.Combine(root,"installed.txt"),"LocalSubtitle "+VersionTag+"; Nemotron 3.5 ASR 0.6B FP16; Parakeet.cpp v0.6.1; FFmpeg 9.1",Encoding.UTF8);
    File.WriteAllText(Path.Combine(root,"使用说明.txt"),"双击 LocalSubtitle.exe 启动。拖入本地视频或音频，选择语音语言，生成 SRT。文件不上传；输出同目录或指定目录；处理完成后删除临时 WAV。需要卸载时先退出程序，再删除自己选择的安装目录中的 LocalSubtitle 文件。模型及后端许可证：OpenMDW 1.1 / parakeet.cpp / FFmpeg GPL 发行版；见上游项目。"+Environment.NewLine+"模型：https://huggingface.co/nvidia/nemotron-3.5-asr-streaming-0.6b"+Environment.NewLine+"引擎：https://github.com/mudler/parakeet.cpp"+Environment.NewLine+"FFmpeg：https://github.com/GyanD/codexffmpeg",Encoding.UTF8);
    try{var shell=Activator.CreateInstance(Type.GetTypeFromProgID("WScript.Shell"));var shortcut=shell.GetType().InvokeMember("CreateShortcut",BindingFlags.InvokeMethod,null,shell,new object[]{Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs),"本地自动字幕.lnk")});shortcut.GetType().InvokeMember("TargetPath",BindingFlags.SetProperty,null,shortcut,new object[]{target});shortcut.GetType().InvokeMember("WorkingDirectory",BindingFlags.SetProperty,null,shortcut,new object[]{root});shortcut.GetType().InvokeMember("Save",BindingFlags.InvokeMethod,null,shortcut,null);}catch{} status("安装完成",100);
  }
  const string AedUrl="https://github.com/eclipse005/FireRedVad/releases/download/v1.1.0/fireredvad-windows-x86_64.exe";
  const string AedHash="902080dd624f9d607ccffc5c9d04ee2f8e5603606f9d7bff090bca1603e39177";
  static string AedExe(string root){return Path.Combine(root,"components","aed","fireredvad.exe");}
  static bool AedReady(string root){try{return File.Exists(AedExe(root))&&Hash(AedExe(root))==AedHash;}catch{return false;}}
  static bool GpuReady(string root){return FindExe(Path.Combine(root,"native-vulkan"),"parakeet.dll")!=null;}
  static void InstallAed(string root,Action<string,int> status,CancellationToken ct){
    string file=AedExe(root);Directory.CreateDirectory(Path.GetDirectoryName(file));Download(AedUrl,file,0,AedHash,status,ct);
    status("音乐检测组件已安装",100);
  }
  static void InstallGpuComponent(string root,Action<string,int> status,CancellationToken ct){
    if(GpuReady(root)){status("GPU 加速已安装",100);return;}
    string dl=Path.Combine(root,"downloads");Directory.CreateDirectory(dl);
    string gz=Path.Combine(dl,"parakeet-vulkan.zip");Download(GpuUrl,gz,18369578L,GpuHash,status,ct);
    string path=Path.Combine(root,"native-vulkan"),stage=Path.Combine(root,"native-vulkan-stage-"+Guid.NewGuid().ToString("N"));
    try{Extract(gz,stage,ct);if(FindExe(stage,"parakeet.dll")==null)throw new IOException("GPU 组件不完整");
      if(Directory.Exists(path)){if(Directory.GetFileSystemEntries(path).Length!=0)throw new IOException("已有不完整 GPU 目录，请先移除。");Directory.Delete(path);}
      Directory.Move(stage,path);status("GPU 加速已安装",100);
    }finally{if(Directory.Exists(stage))try{Directory.Delete(stage,true);}catch{}}
  }
  static void RemoveComponent(string root,bool gpu){
    string baseDir=Path.GetFullPath(root), dir=Path.GetFullPath(gpu?Path.Combine(root,"native-vulkan"):Path.Combine(root,"components","aed"));
    if(!dir.StartsWith(baseDir+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase) || !File.Exists(Path.Combine(baseDir,"installed.txt")))throw new IOException("不是已安装的专用目录");
    if(!Directory.Exists(dir))return;
    Action<string> guard=null;guard=d=>{if((File.GetAttributes(d)&FileAttributes.ReparsePoint)!=0)throw new IOException("组件目录包含链接，拒绝删除");foreach(string x in Directory.GetFileSystemEntries(d)){if((File.GetAttributes(x)&FileAttributes.ReparsePoint)!=0)throw new IOException("组件目录包含链接，拒绝删除");if(Directory.Exists(x))guard(x);}};
    guard(dir);
    if(gpu && GpuReady(root))foreach(var f in Directory.GetFiles(dir,"*",SearchOption.AllDirectories))using(File.Open(f,FileMode.Open,FileAccess.ReadWrite,FileShare.None)){}
    Directory.Delete(dir,true);
    if(gpu){string z=Path.Combine(root,"downloads","parakeet-vulkan.zip");if(File.Exists(z))File.Delete(z);if(File.Exists(z+".partial"))File.Delete(z+".partial");}
  }
  sealed class AedResult{
    public readonly List<Tuple<double,double>> Speech=new List<Tuple<double,double>>(),Music=new List<Tuple<double,double>>(),Singing=new List<Tuple<double,double>>();
    public bool HasSpeech{get{return Speech.Count!=0;}}
    public bool NonSpeechMusic(double a,double b){
      if(b<=a)return false;double x=Math.Max(0,a-0.25),y=b+0.25;
      if(Speech.Any(z=>Math.Min(y,z.Item2)>Math.Max(x,z.Item1)))return false;
      var ranges=Music.Concat(Singing).Select(z=>Tuple.Create(Math.Max(a,z.Item1),Math.Min(b,z.Item2))).Where(z=>z.Item2>z.Item1).OrderBy(z=>z.Item1);
      double sum=0,end=a;foreach(var z in ranges){double left=Math.Max(end,z.Item1);if(z.Item2>left)sum+=z.Item2-left;end=Math.Max(end,z.Item2);}return sum>=0.70*(b-a);
    }
  }
  static AedResult DetectAed(string root,float[] pcm,string dir,CancellationToken ct){
    string wave=Path.Combine(dir,"aed-chunk.wav");try{
      using(var w=new BinaryWriter(File.Create(wave))){int bytes=checked(pcm.Length*2);w.Write(Encoding.ASCII.GetBytes("RIFF"));w.Write(36+bytes);w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));w.Write(16);w.Write((short)1);w.Write((short)1);w.Write(16000);w.Write(32000);w.Write((short)2);w.Write((short)16);w.Write(Encoding.ASCII.GetBytes("data"));w.Write(bytes);foreach(float f in pcm)w.Write((short)Math.Round(Math.Max(-1,Math.Min(1,f))*32767));}
      var json=Run(AedExe(root),"aed --device cpu "+Q(wave),ct);
      var obj=new JavaScriptSerializer{MaxJsonLength=Int32.MaxValue}.DeserializeObject(json) as Dictionary<string,object>;
      if(obj==null||!obj.ContainsKey("event2timestamps"))throw new IOException("音乐检测返回无效结果");
      var ev=obj["event2timestamps"] as Dictionary<string,object>;if(ev==null)throw new IOException("音乐检测缺少时间戳");
      var res=new AedResult();Action<string,List<Tuple<double,double>>> read=(key,list)=>{if(!ev.ContainsKey(key))throw new IOException("音乐检测缺少 "+key);var vals=ev[key] as object[];if(vals==null)throw new IOException("音乐检测格式错误");foreach(var r in vals){var pair=r as object[];if(pair==null||pair.Length!=2)throw new IOException("音乐检测区间格式错误");double a=Convert.ToDouble(pair[0],CultureInfo.InvariantCulture),b=Convert.ToDouble(pair[1],CultureInfo.InvariantCulture);if(a>=0&&b>a)list.Add(Tuple.Create(a,b));}};
      read("speech",res.Speech);read("music",res.Music);read("singing",res.Singing);return res;
    }finally{if(File.Exists(wave))File.Delete(wave);}
  }
  sealed class ComponentForm:Form{
    readonly string root;readonly Label gpuInfo=new Label{AutoSize=true},aedInfo=new Label{AutoSize=true},msg=new Label{AutoSize=true,MaximumSize=new Size(540,0)};
    readonly Button gpuBtn=Btn("",170),aedBtn=Btn("",170),closeBtn=Btn("关闭",90);readonly ProgressBar bar=new ProgressBar{Width=540,Height=18};CancellationTokenSource cts;
    public ComponentForm(string path){root=path;Text="可选组件";SetTheme(this);ClientSize=new Size(620,325);var panel=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(20),AutoScroll=true};Controls.Add(panel);panel.Controls.Add(Title("按需安装组件"));panel.Controls.Add(new Label{Text="基础识别无需任何可选组件。转录期间不能修改组件。",AutoSize=true});panel.Controls.Add(gpuInfo);panel.Controls.Add(gpuBtn);panel.Controls.Add(aedInfo);panel.Controls.Add(aedBtn);panel.Controls.Add(bar);panel.Controls.Add(msg);panel.Controls.Add(closeBtn);gpuBtn.Click+=async(s,e)=>await Change(true);aedBtn.Click+=async(s,e)=>await Change(false);closeBtn.Click+=(s,e)=>{if(cts!=null)cts.Cancel();else Close();};FormClosing+=(s,e)=>{if(cts!=null){cts.Cancel();e.Cancel=true;}};RefreshState();}
    void RefreshState(){bool g=GpuReady(root),a=AedReady(root);gpuInfo.Text="NVIDIA Vulkan 加速："+(g?"已安装":"未安装（约 18 MB）");aedInfo.Text="歌声/音乐误识别抑制："+(a?"已安装":"未安装（约 9 MB）");gpuBtn.Text=g?"卸载 GPU 加速":"安装 GPU 加速";aedBtn.Text=a?"卸载音乐检测":"安装音乐检测";gpuBtn.Enabled=g||HasNvidia();aedBtn.Enabled=true;closeBtn.Text="关闭";}
    void Report(string t,int p){if(!IsDisposed)BeginInvoke((Action)(()=>{msg.Text=t;bar.Value=Math.Min(100,Math.Max(0,p));}));}
    async Task Change(bool gpu){bool remove=gpu?GpuReady(root):AedReady(root);if(remove && MessageBox.Show("只移除此组件，不删除字幕或基础模型。继续？","卸载组件",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;cts=new CancellationTokenSource();gpuBtn.Enabled=aedBtn.Enabled=false;closeBtn.Text="取消";try{await Task.Run(()=>{if(remove)RemoveComponent(root,gpu);else if(gpu)InstallGpuComponent(root,Report,cts.Token);else InstallAed(root,Report,cts.Token);});msg.Text=remove?"组件已移除":"组件已安装";bar.Value=100;}catch(OperationCanceledException){msg.Text="已取消，保留当前可用组件。";}catch(Exception ex){msg.Text="操作未完成："+ex.Message+"（若文件占用，请退出程序再试。）";}finally{cts.Dispose();cts=null;RefreshState();}}
  }
  static string Q(string s){return "\""+s.Replace("\"","\\\"")+"\"";}
  static string Run(string exe,string args,CancellationToken ct) {
    var info=new ProcessStartInfo(exe,args){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=Encoding.UTF8,StandardErrorEncoding=Encoding.UTF8,WorkingDirectory=Path.GetDirectoryName(exe)};
    using(var p=Process.Start(info)){
      var stdout=p.StandardOutput.ReadToEndAsync();var stderr=p.StandardError.ReadToEndAsync();
      using(ct.Register(()=>{try{if(!p.HasExited)p.Kill();}catch{}})){
        p.WaitForExit();Task.WaitAll(stdout,stderr);ct.ThrowIfCancellationRequested();
        if(p.ExitCode!=0)throw new IOException(Path.GetFileName(exe)+" 退出码 "+p.ExitCode+"\r\n"+stderr.Result.Substring(Math.Max(0,stderr.Result.Length-1800)));
      }
      return stdout.Result;
    }
  }
  static double Num(Dictionary<string,object> d,params string[] keys){foreach(var k in keys)if(d.ContainsKey(k))return Convert.ToDouble(d[k],CultureInfo.InvariantCulture);throw new Exception("缺少时间戳字段："+String.Join("/",keys));}
  static string Txt(Dictionary<string,object> d){foreach(var k in new[]{"w","text","word","token"})if(d.ContainsKey(k))return Convert.ToString(d[k]);return "";}
  sealed class Cue {public double A,B;public string T;public Cue(double a,double b,string t){A=a;B=b;T=t;}}
  static List<Cue> Parse(string json,double offset,double maxDuration){
    var ser=new JavaScriptSerializer();ser.MaxJsonLength=Int32.MaxValue;
    int first=json.IndexOf('{'),last=json.LastIndexOf('}');if(first<0||last<first)throw new IOException("引擎未返回 JSON");
    var root=ser.DeserializeObject(json.Substring(first,last-first+1)) as Dictionary<string,object>;
    if(root==null)throw new IOException("无效识别输出");
    object val; if(!root.TryGetValue("words",out val)) throw new IOException("引擎未返回词级时间戳");
    var words=val as object[];if(words==null)throw new IOException("无效词级时间戳");
    var cues=new List<Cue>(); double a=0,b=0;string text="";
    foreach(var item in words){var w=item as Dictionary<string,object>;if(w==null)continue;string t=Txt(w);if(String.IsNullOrWhiteSpace(t)||System.Text.RegularExpressions.Regex.IsMatch(t.Trim(),@"^<[^<>]+>$"))continue;
      double x,y;
      if(w.ContainsKey("start_frame")){double frame=Num(root,"frame_sec");x=Num(w,"start_frame")*frame;y=Num(w,"end_frame")*frame;}
      else {x=Num(w,"start","start_sec","t0");y=Num(w,"end","end_sec","t1");}
      x=Math.Max(0,Math.Min(maxDuration,x));y=Math.Max(x,Math.Min(maxDuration,y));
      if(y<=x)continue;
      if(text.Length>0 && (y-a>7 || text.Length+t.Length>46 || x-b>1.5)){cues.Add(new Cue(offset+a,offset+b,text.Trim()));text="";}
      if(text.Length==0)a=x;
      bool cjk=t.Any(ch=>ch>='\u3000'&&ch<='\u9fff');if(text.Length>0 && !cjk && Char.IsLetterOrDigit(t[0]) && !Char.IsWhiteSpace(text[text.Length-1]))text+=" ";
      text+=t;b=y;
      if(t.EndsWith("。")||t.EndsWith("！")||t.EndsWith("？")||t.EndsWith(".")||t.EndsWith("!")||t.EndsWith("?")){cues.Add(new Cue(offset+a,offset+b,text.Trim()));text="";}
    }
    if(text.Length>0)cues.Add(new Cue(offset+a,offset+b,text.Trim()));return cues;
  }

  static string ReadGgufString(BinaryReader r){ulong n=r.ReadUInt64();if(n>10000000)throw new IOException("GGUF 字符串异常");return Encoding.UTF8.GetString(r.ReadBytes((int)n));}
  static void SkipGguf(BinaryReader r,uint type){
    int size=0;switch(type){case 0:case 1:case 7:size=1;break;case 2:case 3:size=2;break;case 4:case 5:case 6:size=4;break;case 10:case 11:case 12:size=8;break;case 8:ReadGgufString(r);return;case 9:uint t=r.ReadUInt32();ulong n=r.ReadUInt64();if(n>10000000)throw new IOException("GGUF 数组异常");for(ulong i=0;i<n;i++)SkipGguf(r,t);return;default:throw new IOException("不支持的 GGUF 类型 "+type);}
    r.BaseStream.Seek(size,SeekOrigin.Current);
  }
  static string[] LoadPieces(string model){using(var r=new BinaryReader(File.OpenRead(model))){if(r.ReadUInt32()!=0x46554747||r.ReadUInt32()!=3)throw new IOException("不支持的 GGUF 版本");r.ReadUInt64();ulong n=r.ReadUInt64();for(ulong i=0;i<n;i++){string key=ReadGgufString(r);uint type=r.ReadUInt32();if(key=="parakeet.tokenizer.pieces"){if(type!=9||r.ReadUInt32()!=8)throw new IOException("无效 tokenizer");ulong count=r.ReadUInt64();if(count>200000)throw new IOException("无效 tokenizer 长度");var p=new string[(int)count];for(int j=0;j<p.Length;j++)p[j]=ReadGgufString(r);return p;}SkipGguf(r,type);}throw new IOException("GGUF 无 tokenizer.pieces");}}
  sealed class TimedPiece{public string T;public double A;public TimedPiece(string t,double a){T=t;A=a;}}
  static int Width(string text){int w=0;foreach(char ch in text)w+=ch>=0x2e80?2:1;return w;}
  static string Wrap(string text){
    text=text.Trim();if(Width(text)<=40)return text;
    int idx=0,best=0,w=0;for(int i=0;i<text.Length;i++){w+=text[i]>=0x2e80?2:1;if(w>40)break;idx=i+1;if(w>=19&&(Char.IsWhiteSpace(text[i])||"、，。！？!?;；".IndexOf(text[i])>=0))best=i+1;}
    if(best>0&&Width(text.Substring(best).Trim())<=40)idx=best;
    if(idx<=0||idx>=text.Length)return text;
    return text.Substring(0,idx).TrimEnd()+"\r\n"+text.Substring(idx).TrimStart();
  }
  static List<Cue> ParseTokenCues(string json,double offset,double maxDuration,string[] vocab,double keepStart=0,double keepEnd=-1){
    if(keepEnd>=0)maxDuration=Math.Min(maxDuration,keepEnd);
    var ser=new JavaScriptSerializer{MaxJsonLength=Int32.MaxValue};
    int first=json.IndexOf('{'),last=json.LastIndexOf('}');if(first<0||last<first)throw new IOException("引擎未返回 JSON");
    var root=ser.DeserializeObject(json.Substring(first,last-first+1)) as Dictionary<string,object>;
    if(root==null||!root.ContainsKey("tokens"))throw new IOException("引擎没有返回 token 时间戳");
    var tokens=root["tokens"] as object[];if(tokens==null)throw new IOException("无效 token 列表");
    double frame=root.ContainsKey("frame_sec")?Num(root,"frame_sec"):0.08;var p=new List<TimedPiece>();var bytes=new List<byte>();double byteStart=0;
    Action flushBytes=()=>{if(bytes.Count>0){p.Add(new TimedPiece(Encoding.UTF8.GetString(bytes.ToArray()),byteStart));bytes.Clear();}};
    foreach(var obj in tokens){var t=obj as Dictionary<string,object>;if(t==null)continue;int id=Convert.ToInt32(t["id"]);if(id<0||id>=vocab.Length)continue;double time=Math.Max(0,Math.Min(maxDuration,Num(t,"t")));if(time<keepStart||time>=maxDuration)continue;string piece=vocab[id];
      if(piece.Length==6&&piece.StartsWith("<0x",StringComparison.Ordinal)&&piece.EndsWith(">")){byte bb;if(Byte.TryParse(piece.Substring(3,2),NumberStyles.HexNumber,CultureInfo.InvariantCulture,out bb)){if(bytes.Count==0)byteStart=time;bytes.Add(bb);continue;}}
      flushBytes();
      if(piece.StartsWith("<",StringComparison.Ordinal)&&piece.EndsWith(">",StringComparison.Ordinal))continue;
      if(piece=="[PAD]"||piece=="[UNK]"||piece=="[BOS]"||piece=="[EOS]")continue;
      piece=piece.Replace('\u2581',' ');
      if(piece.Length>0)p.Add(new TimedPiece(piece,time));
    }
    flushBytes();var cues=new List<Cue>();var buf=new StringBuilder();double a=0,b=0,lastToken=0;
    Action flush=()=>{string text=buf.ToString().Trim();if(text.Length>0){double end=Math.Min(maxDuration,Math.Min(a+6.0,Math.Max(b,a+0.18)));if(end>a)cues.Add(new Cue(offset+a,offset+end,Wrap(text)));}buf.Clear();};
    for(int i=0;i<p.Count;i++){var item=p[i];string part=item.T;double x=item.A, y=Math.Min(maxDuration,x+Math.Max(0.08,frame));if(i+1<p.Count){double next=p[i+1].A;if(next>x&&next-x<0.5)y=Math.Max(y,next);}
      if(buf.Length>0 && (y-a>5.8||Width(buf.ToString())+Width(part)>78||x-lastToken>1.05)){flush();}
      if(buf.Length==0)a=x;
      buf.Append(part);b=Math.Max(y,a+0.08);lastToken=x;
      string cur=buf.ToString().TrimEnd();
      if(cur.Length>0){char end=cur[cur.Length-1];bool strong="。！？!?.".IndexOf(end)>=0;bool weak="、，,；;".IndexOf(end)>=0;if((strong&&(b-a>=0.65||Width(cur)>=8))||(weak&&(b-a>=2.3||Width(cur)>=35)))flush();}
    }
    if(buf.Length>0)flush();return cues;
  }

  static string Stamp(double seconds){long n=(long)Math.Round(Math.Max(0,seconds)*1000);return String.Format(CultureInfo.InvariantCulture,"{0:00}:{1:00}:{2:00},{3:000}",n/3600000,n/60000%60,n/1000%60,n%1000);}

  sealed class NativeModel:IDisposable {
    [DllImport("kernel32.dll",CharSet=CharSet.Unicode,SetLastError=true)]static extern IntPtr LoadLibraryW(string path);
    [DllImport("kernel32.dll",CharSet=CharSet.Ansi,SetLastError=true)]static extern IntPtr GetProcAddress(IntPtr module,string name);
    [DllImport("kernel32.dll",SetLastError=true)]static extern bool FreeLibrary(IntPtr module);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]delegate IntPtr LoadFn(byte[] name);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]delegate void FreeFn(IntPtr p);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]delegate IntPtr ErrorFn(IntPtr ctx);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]delegate IntPtr LoadErrorFn();
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]delegate int ConcurrencyFn(IntPtr ctx,int backends,int threads);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]delegate IntPtr VadFn(IntPtr ctx,[In]float[] pcm,int samples,int sampleRate,[In]byte[] options);
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]delegate IntPtr BatchFn(IntPtr ctx,[In]float[] pcm,[In]int[] counts,int clips,int sampleRate,int decoder,[In]byte[] lang);
    static readonly Dictionary<string,IntPtr> Modules=new Dictionary<string,IntPtr>(StringComparer.OrdinalIgnoreCase);
    IntPtr dll,ctx,vadCtx; FreeFn free,freeString; BatchFn transcribe; VadFn vad; ErrorFn lastError;
    static byte[] U8(string text){return Encoding.UTF8.GetBytes(text+"\0");}
    static string ReadUtf8(IntPtr p){if(p==IntPtr.Zero)return "";int len=0;while(Marshal.ReadByte(p,len)!=0)len++;byte[] a=new byte[len];Marshal.Copy(p,a,0,len);return Encoding.UTF8.GetString(a);}
    T Get<T>(string name) where T:class {IntPtr proc=GetProcAddress(dll,name);if(proc==IntPtr.Zero)throw new IOException("DLL 缺少入口："+name);return Marshal.GetDelegateForFunctionPointer(proc,typeof(T)) as T;}
    public bool IsGpu {get;private set;} public string[] Pieces {get; private set;}
    readonly string oldDevice; readonly string rootDir; NativeModel fallback;
    public NativeModel(string root,bool gpu=false){
      rootDir=root;Pieces=LoadPieces(Path.Combine(root,"models","nemotron.gguf"));IsGpu=gpu;oldDevice=Environment.GetEnvironmentVariable("PARAKEET_DEVICE");Environment.SetEnvironmentVariable("PARAKEET_DEVICE",gpu?"Vulkan0":"cpu");
      string native=FindExe(Path.Combine(root,gpu?"native-vulkan":"native"),"parakeet.dll");if(native==null)throw new IOException("缺少识别组件");
      if(!Modules.TryGetValue(native,out dll)){dll=LoadLibraryW(native);if(dll==IntPtr.Zero)throw new IOException("无法加载识别 DLL："+Marshal.GetLastWin32Error());Modules[native]=dll;}
      try{
        free=Get<FreeFn>("parakeet_capi_free");freeString=Get<FreeFn>("parakeet_capi_free_string");
        transcribe=Get<BatchFn>("parakeet_capi_transcribe_pcm_batch_json_lang");lastError=Get<ErrorFn>("parakeet_capi_last_error");
        ctx=Get<LoadFn>("parakeet_capi_load")(U8(Path.Combine(root,"models","nemotron.gguf")));
        if(ctx==IntPtr.Zero){var err=Get<LoadErrorFn>("parakeet_capi_load_error");throw new IOException("模型加载失败："+ReadUtf8(err()));}
        if(Get<ConcurrencyFn>("parakeet_capi_set_concurrency")(ctx,1,Math.Max(1,Math.Min(8,Environment.ProcessorCount)))==0)throw new IOException("初始化识别线程失败："+ReadUtf8(lastError(ctx)));
        vad=Get<VadFn>("parakeet_capi_vad_pcm_json");vadCtx=Get<LoadFn>("parakeet_capi_load")(U8(Path.Combine(root,"models","silero-vad.gguf")));if(vadCtx==IntPtr.Zero)throw new IOException("停顿检测模型加载失败");
      }catch{Dispose();throw;}
    }

    static double Median(List<double> values){var z=values.OrderBy(x=>x).ToArray();int n=z.Length;return n==0?0:(n%2==1?z[n/2]:(z[n/2-1]+z[n/2])/2);}
    public Tuple<double,int,double> EstimateTiming(float[] pcm,string json) {
      if(fallback!=null)return fallback.EstimateTiming(pcm,json);
      // Measure several clear speech starts; never shift without enough agreement.
      int n=Math.Min(pcm.Length,120*16000);if(n<2*16000)return Tuple.Create(0d,0,0d);
      var head=new float[n];Array.Copy(pcm,head,n);
      IntPtr ptr=vad(vadCtx,head,n,16000,U8("{\"mode\":\"speech\",\"threshold\":0.55,\"min_pause\":0.50,\"min_speech\":0.25,\"speech_pad\":0.0}"));
      if(ptr==IntPtr.Zero)return Tuple.Create(0d,0,0d);
      string raw;try{raw=ReadUtf8(ptr);}finally{freeString(ptr);}
      var ser=new JavaScriptSerializer{MaxJsonLength=Int32.MaxValue};var va=ser.DeserializeObject(raw) as Dictionary<string,object>;
      if(va==null||!va.ContainsKey("segments"))return Tuple.Create(0d,0,0d);
      var spans=va["segments"] as object[];if(spans==null)return Tuple.Create(0d,0,0d);
      int first=json.IndexOf('{'),last=json.LastIndexOf('}');if(first<0||last<first)return Tuple.Create(0d,0,0d);
      var asr=ser.DeserializeObject(json.Substring(first,last-first+1)) as Dictionary<string,object>;
      if(asr==null||!asr.ContainsKey("tokens"))return Tuple.Create(0d,0,0d);
      var toks=asr["tokens"] as object[];if(toks==null)return Tuple.Create(0d,0,0d);
      var times=new List<double>();foreach(var o in toks){var d=o as Dictionary<string,object>;if(d==null)continue;int id=Convert.ToInt32(d["id"]);if(id<0||id>=Pieces.Length)continue;string piece=Pieces[id];if(piece.StartsWith("<")&&piece.EndsWith(">")&&!piece.StartsWith("<0x"))continue;if(String.IsNullOrWhiteSpace(piece.Replace('\u2581',' ')))continue;double t=Num(d,"t");if(t>=0&&t<n/16000d)times.Add(t);}
      times.Sort();var diffs=new List<double>();double lastSpeechEnd=0;int k=0;
      foreach(var o in spans){var d=o as Dictionary<string,object>;if(d==null)continue;double start=Num(d,"start"),end=Num(d,"end");double gap=start-lastSpeechEnd;lastSpeechEnd=end;
        if(start<0.15||gap<0.5||end-start<0.45)continue;
        while(k<times.Count&&times[k]<start-0.08)k++;
        if(k>=times.Count)break;double firstToken=times[k];
        if(firstToken>end+0.08||firstToken-start>1.65)continue;
        // Avoid borrowing a trailing token from the previous utterance.
        if(k>0&&firstToken-times[k-1]<0.25)continue;
        diffs.Add(firstToken-start);
      }
      if(diffs.Count<4)return Tuple.Create(0d,diffs.Count,0d);
      double med=Median(diffs),mad=Median(diffs.Select(x=>Math.Abs(x-med)).ToList());
      if(mad>0.35)return Tuple.Create(0d,diffs.Count,mad);
      // ASR tokens are usually emitted late. Conservative correction; manual offset is additive.
      double shift=-Math.Round(Math.Max(0,Math.Min(1.5,med)),2);
      return Tuple.Create(shift,diffs.Count,mad);
    }

    public double FindPause(float[] pcm,double target){
      if(fallback!=null)return fallback.FindPause(pcm,target);
      // Analyze only 20 seconds around the intended cut. Silence is not removed.
      int sr=16000;double from=Math.Max(0,target-10),to=Math.Min(pcm.Length/(double)sr,target+10);
      int a=(int)Math.Round(from*sr),n=Math.Min(pcm.Length-a,(int)Math.Round((to-from)*sr));if(n<=0)return -1;
      var tail=new float[n];Array.Copy(pcm,a,tail,0,n);
      IntPtr ptr=vad(vadCtx,tail,n,sr,U8("{\"mode\":\"speech\",\"threshold\":0.5,\"min_pause\":0.20,\"min_speech\":0.12,\"speech_pad\":0.05}"));
      if(ptr==IntPtr.Zero)return -1;
      string result;try{result=ReadUtf8(ptr);}finally{freeString(ptr);}
      var obj=new JavaScriptSerializer().DeserializeObject(result) as Dictionary<string,object>;
      if(obj==null||!obj.ContainsKey("segments"))return -1;var seg=obj["segments"] as object[];if(seg==null)return -1;
      double last=0,best=-1,score=Double.MaxValue;
      Action<double,double> consider=(x,y)=>{if(y-x<0.30)return;double mid=(x+y)/2+from;if(Math.Abs(mid-target)>10||mid<target-10||mid>target+10)return;double sc=Math.Abs(mid-target)-Math.Min(1.5,y-x)*0.4;if(sc<score){score=sc;best=mid;}};
      foreach(var s in seg){var d=s as Dictionary<string,object>;if(d==null)continue;double begin=Num(d,"start"),end=Num(d,"end");consider(last,begin);last=Math.Max(last,end);}
      consider(last,to-from);
      return best;
    }
    public static float[] ReadPcm(string pcmPath){byte[] raw=File.ReadAllBytes(pcmPath);if(raw.Length%4!=0||raw.Length==0)throw new IOException("无效 PCM 音频");var pcm=new float[raw.Length/4];Buffer.BlockCopy(raw,0,pcm,0,raw.Length);return pcm;}
    public string Recognize(float[] pcm,string lang){if(fallback!=null)return fallback.Recognize(pcm,lang);try{return RecognizeCore(pcm,lang);}catch(IOException){if(!IsGpu)throw;Release();IsGpu=false;fallback=new NativeModel(rootDir,false);return fallback.Recognize(pcm,lang);}}
    string RecognizeCore(float[] pcm,string lang){
      IntPtr result=transcribe(ctx,pcm,new int[]{pcm.Length},1,16000,0,U8(lang));
      if(result==IntPtr.Zero)throw new IOException("识别失败："+ReadUtf8(lastError(ctx)));
      try{return ReadUtf8(result);}finally{freeString(result);}
    }
    public void Dispose(){if(fallback!=null){fallback.Dispose();fallback=null;}Release();}
    void Release(){if(vadCtx!=IntPtr.Zero&&free!=null){free(vadCtx);vadCtx=IntPtr.Zero;}if(ctx!=IntPtr.Zero&&free!=null){free(ctx);ctx=IntPtr.Zero;}// Keep the small native code module mapped; freeing the model releases its tensor/compute buffers.
      dll=IntPtr.Zero;Environment.SetEnvironmentVariable("PARAKEET_DEVICE",oldDevice);}
  }

  static NativeModel CreateModel(string root,int mode,Action<string,int> status){bool gpu=mode==2||(mode==0&&HasNvidia());if(gpu&&FindExe(Path.Combine(root,"native-vulkan"),"parakeet.dll")!=null){try{status("加载 NVIDIA Vulkan 模型（仅一次）",0);return new NativeModel(root,true);}catch(Exception e){status("GPU加载失败，使用 CPU："+e.Message,0);}}status(gpu?"GPU未就绪，加载 CPU 模型（仅一次）":"加载 CPU 模型（仅一次）",0);return new NativeModel(root,false);}
  static string ConvertFile(string root,string input,string lang,string outputDir,Action<string,int> status,CancellationToken ct,NativeModel native,bool autoTiming=false,double manualShift=0,bool useAed=false) {
    string ff=FindExe(Path.Combine(root,"ffmpeg"),"ffmpeg.exe"),probe=FindExe(Path.Combine(root,"ffmpeg"),"ffprobe.exe");
    string model=Path.Combine(root,"models","nemotron.gguf");
    double duration=0;
    if(probe==null)throw new IOException("缺少 ffprobe");
    var durationText=Run(probe,"-v error -show_entries format=duration -of default=noprint_wrappers=1:nokey=1 "+Q(input),ct).Trim();
    if(!Double.TryParse(durationText,NumberStyles.Float,CultureInfo.InvariantCulture,out duration)||duration<=0)throw new IOException("无法读取媒体时长");
    string folder=String.IsNullOrWhiteSpace(outputDir)?Path.GetDirectoryName(input):outputDir;Directory.CreateDirectory(folder);
    string name=Path.GetFileNameWithoutExtension(input), dest=Path.Combine(folder,name+".srt"), partial=Path.Combine(folder,name+".partial.srt");
    for(int k=1;File.Exists(dest)||File.Exists(partial);k++){string baseName=name+".asr"+(k==1?"":k.ToString());dest=Path.Combine(folder,baseName+".srt");partial=Path.Combine(folder,baseName+".partial.srt");}
    string tmpDir=Path.Combine(Path.GetTempPath(),"LocalSubtitle-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(tmpDir);string wav=Path.Combine(tmpDir,"chunk.f32");
    int count=0,suppressed=0;bool calibrated=false;double shift=manualShift;string syncInfo="";var sw=Stopwatch.StartNew();try {
      // Every segment is made durable immediately; cancellation preserves completed subtitles.
      File.WriteAllText(partial,"",new UTF8Encoding(false));
      double pos=0;bool leftOverlap=false;
      while(pos<duration-0.01){ct.ThrowIfCancellationRequested();int pct=(int)(pos*100/duration);
          double readStart=Math.Max(0,pos-(leftOverlap?3.0:0)),readEnd=Math.Min(duration,pos+190);
          double len=readEnd-readStart;
          status("转换进度 "+Stamp(pos)+" / "+Stamp(duration)+" · "+(native.IsGpu?"GPU":"CPU")+" · 已写入 "+count+" 条",pct);
          Run(ff,"-hide_banner -loglevel error -y -ss "+readStart.ToString(CultureInfo.InvariantCulture)+" -i "+Q(input)+" -t "+len.ToString(CultureInfo.InvariantCulture)+" -map 0:a:0 -vn -ac 1 -ar 16000 -f f32le -c:a pcm_f32le "+Q(wav),ct);
          float[] pcm=NativeModel.ReadPcm(wav);File.Delete(wav);
          double end=duration;bool rightOverlap=false;
          if(readEnd<duration-0.01){double target=pos+180-readStart;double cut=native.FindPause(pcm,target);
            if(cut>=target-10 && cut<=target+10){end=readStart+cut;status("停顿切点 "+Stamp(end)+" · 已写入 "+count+" 条",pct);}
            else {end=pos+180;rightOverlap=true;status("无可靠停顿，重叠切点 "+Stamp(end)+" · 已写入 "+count+" 条",pct);}
          }
          double recogEnd=Math.Min(readEnd,end+(rightOverlap?3:0));
          int numSamples=Math.Min(pcm.Length,(int)Math.Round((recogEnd-readStart)*16000));if(numSamples<=0)throw new IOException("空音频分段");
          Array.Resize(ref pcm,numSamples);AedResult eventInfo=null;if(useAed){try{eventInfo=DetectAed(root,pcm,tmpDir,ct);}catch(OperationCanceledException){throw;}catch(Exception ex){status("音乐检测失败，保留原始识别："+ex.Message,pct);}}if(eventInfo!=null&&!eventInfo.HasSpeech&&eventInfo.NonSpeechMusic(0,numSamples/16000d)){suppressed++;pos=end;leftOverlap=rightOverlap;status("已跳过纯音乐段 "+Stamp(end),(int)(end*100/duration));continue;}string j=native.Recognize(pcm,lang);if(!calibrated){calibrated=true;if(autoTiming){var est=native.EstimateTiming(pcm,j);shift+=est.Item1;syncInfo=" · 自动偏移 "+est.Item1.ToString("+0.00;-0.00;0.00",CultureInfo.InvariantCulture)+"秒（"+est.Item2+"处）";}else syncInfo=" · 手动偏移 "+manualShift.ToString("+0.00;-0.00;0.00",CultureInfo.InvariantCulture)+"秒";status("时间校准"+syncInfo,pct);}
          var cues=ParseTokenCues(j,readStart,numSamples/16000d,native.Pieces,pos-readStart,end-readStart).Where(c=>c.B>c.A&&!String.IsNullOrWhiteSpace(c.T)).OrderBy(c=>c.A).ToList();
          if(eventInfo!=null){int before=cues.Count;cues=cues.Where(c=>!eventInfo.NonSpeechMusic(c.A-readStart,c.B-readStart)).ToList();suppressed+=before-cues.Count;}foreach(var cue in cues){cue.A=Math.Max(0,Math.Min(duration,cue.A+shift));cue.B=Math.Max(0,Math.Min(duration,cue.B+shift));}for(int i=0;i+1<cues.Count;i++)cues[i].B=Math.Min(cues[i].B,cues[i+1].A);
          using(var writer=new StreamWriter(partial,true,new UTF8Encoding(false))){foreach(var cue in cues.Where(x=>x.B>x.A))writer.WriteLine((++count)+"\r\n"+Stamp(cue.A)+" --> "+Stamp(cue.B)+"\r\n"+cue.T+"\r\n");}
          double done=end;pos=end;leftOverlap=rightOverlap;
          status("转换进度 "+Stamp(done)+" / "+Stamp(duration)+" · "+(native.IsGpu?"GPU":"CPU")+" · 已写入 "+count+" 条"+syncInfo,(int)(done*100/duration));
          ct.ThrowIfCancellationRequested();
        }
      if(count==0&&suppressed>0)status("未检测到讲话，字幕为空。",100);if(count==0&&suppressed==0){status("未识别到讲话；输出空字幕。",100);}/* original throw removed */
      File.Move(partial,dest);status("完成："+Path.GetFileName(dest)+" · "+count+" 条 · "+sw.Elapsed.TotalSeconds.ToString("F1")+" 秒"+syncInfo,100);return dest;
    }finally{try{if(File.Exists(wav))File.Delete(wav);Directory.Delete(tmpDir,false);}catch{}if(count==0){try{if(File.Exists(partial))File.Delete(partial);}catch{}}}
  }
  
  static void SelfTest() {var x=Parse("{\"frame_sec\":0.08,\"words\":[{\"word\":\"こんにちは。\",\"start\":0.5,\"end\":1.5},{\"word\":\"世界。\",\"start\":2.0,\"end\":3.0}]}",0,10);if(x.Count!=2||Stamp(x[1].B)!="00:00:03,000")throw new Exception("SRT自检失败");}
  static void SetTheme(Form f){f.Font=new Font("Microsoft YaHei UI",10);f.BackColor=Color.White;f.StartPosition=FormStartPosition.CenterScreen;f.MinimumSize=new Size(650,360);}
  static Button Btn(string text,int w=100){return new Button{Text=text,Width=w,Height=34,FlatStyle=FlatStyle.System};}
  static Label Title(string text){return new Label{Text=text,AutoSize=true,Font=new Font("Microsoft YaHei UI",18,FontStyle.Bold),Margin=new Padding(0,0,0,12)};}
  sealed class InstallForm:Form {
    TextBox path=new TextBox{Width=485};Button start=Btn("确认并安装",135),browse=Btn("选择目录"),cancel=Btn("取消");Label label=new Label{AutoSize=true};ProgressBar bar=new ProgressBar{Width=595,Height=20};CancellationTokenSource cts;CheckBox aed=new CheckBox{Text="选装：歌声/音乐误识别抑制（约 9 MB）",AutoSize=true};CheckBox gpu=new CheckBox{Text="检测到 NVIDIA 时安装 Vulkan 加速（约18 MB）",AutoSize=true};
    public InstallForm(){Text="本地字幕 "+VersionTag+" · 安装";SetTheme(this);ClientSize=new Size(670,470);var p=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(28),AutoScroll=true};Controls.Add(p);p.Controls.Add(Title("安装本地字幕"));p.Controls.Add(new Label{Text="选择一个新的专用安装目录。首次下载约 1.7 GB；建议预留 4 GB。\r\nNemotron 3.5 0.6B FP16 + FFmpeg + Windows CPU 引擎。任务结束自动卸载模型。",AutoSize=true,Margin=new Padding(0,0,0,18)});path.Text=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"LocalSubtitle");var row=new FlowLayoutPanel{AutoSize=true};row.Controls.Add(path);row.Controls.Add(browse);p.Controls.Add(row);p.Controls.Add(new Label{Text="所有识别均在本机执行；模型下载后不需要联网。",AutoSize=true,Margin=new Padding(0,12,0,8)});gpu.Checked=HasNvidia();gpu.Enabled=gpu.Checked;p.Controls.Add(gpu);p.Controls.Add(aed);p.Controls.Add(label);p.Controls.Add(bar);var buttons=new FlowLayoutPanel{AutoSize=true,Margin=new Padding(0,12,0,0)};buttons.Controls.Add(start);buttons.Controls.Add(cancel);p.Controls.Add(buttons);browse.Click+=(s,e)=>{using(var d=new FolderBrowserDialog{Description="选择专用安装目录",ShowNewFolderButton=true})if(d.ShowDialog()==DialogResult.OK)path.Text=d.SelectedPath;};start.Click+=async(s,e)=>{try{string root=Path.GetFullPath(path.Text.Trim());if(Path.GetPathRoot(root)==root)throw new IOException("不要直接安装到磁盘根目录。");if(Directory.Exists(root)&&Directory.GetFileSystemEntries(root).Length>0&&!File.Exists(Path.Combine(root,"installed.txt"))&&!Directory.Exists(Path.Combine(root,"downloads")))throw new IOException("请使用空目录，以免覆盖其他文件。");if(MessageBox.Show("确认安装到：\r\n"+root+"\r\n允许下载公开模型和依赖？","确认安装目录",MessageBoxButtons.OKCancel)!=DialogResult.OK)return;start.Enabled=browse.Enabled=path.Enabled=false;cts=new CancellationTokenSource();bool useGpu=gpu.Checked,useAed=aed.Checked;gpu.Enabled=aed.Enabled=false;await Task.Run(()=>Install(root,UpdateProgress,cts.Token,useGpu,useAed));MessageBox.Show("安装完成。即将打开字幕工具。");Process.Start(Path.Combine(root,"LocalSubtitle.exe"));cts=null;Close();}catch(Exception ex){label.Text="安装未完成："+ex.Message;start.Enabled=browse.Enabled=path.Enabled=true;gpu.Enabled=HasNvidia();aed.Enabled=true;}finally{cts=null;}};cancel.Click+=(s,e)=>{if(cts!=null)cts.Cancel();else Close();};FormClosing+=(s,e)=>{if(cts!=null){cts.Cancel();e.Cancel=true;}};}
    void UpdateProgress(string text,int percent){if(IsDisposed)return;BeginInvoke((Action)(()=>{label.Text=text;bar.Value=Math.Min(100,Math.Max(0,percent));}));}
  }
  sealed class CaptionForm:Form {
    readonly string root;ListBox files=new ListBox{Width=590,Height=190,AllowDrop=true};ComboBox language=new ComboBox{Width=190,DropDownStyle=ComboBoxStyle.DropDownList};ComboBox device=new ComboBox{Width=185,DropDownStyle=ComboBoxStyle.DropDownList};CheckBox useAed=new CheckBox{Text="抑制纯音乐/歌声误识别（可选）",AutoSize=true};Button components=Btn("组件管理",115);CheckBox autoTiming=new CheckBox{Text="自动校准时间轴",Checked=false,AutoSize=true};NumericUpDown manualOffset=new NumericUpDown{Minimum=-5,Maximum=5,DecimalPlaces=2,Increment=0.10M,Value=0,Width=90};TextBox output=new TextBox{Width=380};Button add=Btn("添加文件"),clear=Btn("清空"),start=Btn("生成 SRT",130),cancel=Btn("取消"),choose=Btn("输出目录");Label status=new Label{AutoSize=true};ProgressBar bar=new ProgressBar{Width=590,Height=20};CancellationTokenSource cts;
    public CaptionForm(string r){root=r;Text="本地字幕 "+VersionTag+" · Nemotron 3.5";SetTheme(this);ClientSize=new Size(670,640);var p=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.TopDown,WrapContents=false,Padding=new Padding(28),AutoScroll=true};Controls.Add(p);p.Controls.Add(Title("本地自动字幕"));p.Controls.Add(new Label{Text="拖入视频或音频文件 · 本地识别 · 自动生成 SRT",AutoSize=true});p.Controls.Add(files);var actions=new FlowLayoutPanel{AutoSize=true};actions.Controls.Add(add);actions.Controls.Add(clear);actions.Controls.Add(components);p.Controls.Add(actions);var langrow=new FlowLayoutPanel{AutoSize=true};langrow.Controls.Add(new Label{Text="语音语言",AutoSize=true,Margin=new Padding(0,9,8,0)});foreach(string l in Languages)language.Items.Add(l.Split('|')[0]);language.SelectedIndex=1;langrow.Controls.Add(language);langrow.Controls.Add(new Label{Text="设备",AutoSize=true,Margin=new Padding(10,9,5,0)});device.Items.AddRange(new object[]{"自动检测","CPU","NVIDIA GPU (Vulkan)"});device.SelectedIndex=0;langrow.Controls.Add(device);p.Controls.Add(langrow);var timerow=new FlowLayoutPanel{AutoSize=true};timerow.Controls.Add(autoTiming);timerow.Controls.Add(new Label{Text="额外偏移(秒，负值提前)",AutoSize=true,Margin=new Padding(10,7,4,0)});timerow.Controls.Add(manualOffset);p.Controls.Add(timerow);useAed.Enabled=AedReady(root);p.Controls.Add(useAed);components.Click+=(s,e)=>{using(var d=new ComponentForm(root))d.ShowDialog(this);useAed.Enabled=AedReady(root);if(!useAed.Enabled)useAed.Checked=false;};var outrow=new FlowLayoutPanel{AutoSize=true};output.Text="";outrow.Controls.Add(output);outrow.Controls.Add(choose);p.Controls.Add(outrow);p.Controls.Add(new Label{AutoSize=true,Text="输出目录留空：与原文件同目录；转换中生成 .partial.srt，完成后改为 .srt。"});var buttons=new FlowLayoutPanel{AutoSize=true};buttons.Controls.Add(start);buttons.Controls.Add(cancel);p.Controls.Add(buttons);p.Controls.Add(bar);p.Controls.Add(status);BindDropTargets(this);add.Click+=(s,e)=>{using(var d=new OpenFileDialog{Multiselect=true,Filter="音视频|*.mp4;*.mkv;*.mov;*.avi;*.webm;*.m4v;*.ts;*.mp3;*.wav;*.m4a;*.aac;*.flac;*.ogg;*.opus;*.wma;*.wmv;*.mpg;*.m2ts|所有文件|*.*"})if(d.ShowDialog()==DialogResult.OK)AddFiles(d.FileNames);};clear.Click+=(s,e)=>files.Items.Clear();choose.Click+=(s,e)=>{using(var d=new FolderBrowserDialog{Description="选择字幕输出目录"})if(d.ShowDialog()==DialogResult.OK)output.Text=d.SelectedPath;};start.Click+=async(s,e)=>{if(files.Items.Count==0){MessageBox.Show("请添加音视频文件。");return;}var list=files.Items.Cast<string>().ToArray();string lang=Languages[language.SelectedIndex].Split('|')[1],outDir=output.Text.Trim();int deviceIndex=device.SelectedIndex;bool auto=autoTiming.Checked,detect=useAed.Checked&&AedReady(root);double offsetValue=(double)manualOffset.Value;start.Enabled=add.Enabled=clear.Enabled=language.Enabled=device.Enabled=choose.Enabled=files.Enabled=autoTiming.Enabled=manualOffset.Enabled=components.Enabled=useAed.Enabled=false;cts=new CancellationTokenSource();var results=new List<string>();var failures=new List<string>();try{await Task.Run(()=>{UpdateProgress("正在加载模型（整个队列仅一次）",0);using(var native=CreateModel(root,deviceIndex,UpdateProgress)){foreach(var f in list){cts.Token.ThrowIfCancellationRequested();try{string dst=ConvertFile(root,f,lang,outDir,UpdateProgress,cts.Token,native,auto,offsetValue,detect);results.Add(dst);}catch(OperationCanceledException){throw;}catch(Exception fileError){failures.Add(Path.GetFileName(f)+"： "+fileError.Message);UpdateProgress("文件失败，继续队列："+Path.GetFileName(f),0);}}}});MessageBox.Show("已生成 "+results.Count+" 个字幕文件。\r\n"+String.Join("\r\n",results)+(failures.Count>0?"\r\n\r\n失败 "+failures.Count+" 项（继续处理其余文件）：\r\n"+String.Join("\r\n",failures):""),"完成");}catch(OperationCanceledException){status.Text="已取消。完整及部分字幕均保留于输出目录。";}catch(Exception ex){MessageBox.Show(ex.Message,"识别失败");status.Text="失败，已完成的字幕保留。";}finally{cts=null;start.Enabled=add.Enabled=clear.Enabled=language.Enabled=device.Enabled=choose.Enabled=files.Enabled=autoTiming.Enabled=manualOffset.Enabled=components.Enabled=true;useAed.Enabled=AedReady(root);}};cancel.Click+=(s,e)=>{if(cts!=null)cts.Cancel();};FormClosing+=(s,e)=>{if(cts!=null){cts.Cancel();e.Cancel=true;}};}
    static readonly HashSet<string> MediaExtensions=new HashSet<string>(StringComparer.OrdinalIgnoreCase){".mp4",".mkv",".mov",".avi",".webm",".m4v",".ts",".mp3",".wav",".m4a",".aac",".flac",".ogg",".opus",".wma",".wmv",".mpg",".mpeg",".m2ts",".flv",".mka",".aiff",".aif"};
    void BindDropTargets(Control c){c.AllowDrop=true;c.DragEnter+=FileDrag;c.DragOver+=FileDrag;c.DragDrop+=FileDrop;foreach(Control child in c.Controls)BindDropTargets(child);c.ControlAdded+=(sender,e)=>BindDropTargets(e.Control);}
    void FileDrag(object sender,DragEventArgs e){e.Effect=cts==null && e.Data.GetDataPresent(DataFormats.FileDrop) && (e.AllowedEffect&DragDropEffects.Copy)!=0 ? DragDropEffects.Copy : DragDropEffects.None;}
    void FileDrop(object sender,DragEventArgs e){if(cts==null && e.Data.GetDataPresent(DataFormats.FileDrop))AddFiles(e.Data.GetData(DataFormats.FileDrop) as string[]);}
    void AddFiles(string[] items){if(items==null||cts!=null)return;foreach(var i in items){if(!File.Exists(i)||!MediaExtensions.Contains(Path.GetExtension(i)))continue;string full=Path.GetFullPath(i);if(!files.Items.Cast<string>().Any(x=>String.Equals(x,full,StringComparison.OrdinalIgnoreCase)))files.Items.Add(full);}}
    void UpdateProgress(string text,int percent){if(IsDisposed)return;BeginInvoke((Action)(()=>{status.Text=text;bar.Value=Math.Min(100,Math.Max(0,percent));}));}
  }
}
