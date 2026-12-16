using System.Windows.Automation;
using System;
using System.IO;
using System.Diagnostics;
using System.Drawing;
using System.Windows.Forms;
using System.Net;
using System.Net.NetworkInformation;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
[assembly:System.Reflection.AssemblyTitle("WindSmart")][assembly:System.Reflection.AssemblyProduct("WindSmart")][assembly:System.Reflection.AssemblyVersion("9.0.0.0")] class WindSmart:Form {
 static string cli=CliPath();
 static string file=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"WindSmart","routes.txt");
 static string[] protocols="wireguard udp tcp stealth wstunnel ikev2".Split();
 static NetworkInterface Adapter(){return NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(n=>n.OperationalStatus==OperationalStatus.Up && n.Name.StartsWith("Windscribe",StringComparison.OrdinalIgnoreCase)&&!n.Name.Contains("Filter"));}
 static void Round(Control c,int r){
 c.Resize+=(o,e)=>c.Invalidate();
 c.Paint+=(o,e)=>{
 if(c.Parent==null)return;
 int w=c.Width,h=c.Height,d=Math.Min(Math.Min(w,h),2*r);
 if(d<2)return;
 var g=e.Graphics;var state=g.Save();
 try{
 g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
 g.PixelOffsetMode=System.Drawing.Drawing2D.PixelOffsetMode.Half;
 using(var mask=new System.Drawing.Drawing2D.GraphicsPath(System.Drawing.Drawing2D.FillMode.Alternate))
 using(var b=new SolidBrush(c.Parent.BackColor)){
 mask.AddRectangle(new Rectangle(-2,-2,w+4,h+4));
 mask.StartFigure();
 mask.AddArc(0,0,d,d,180,90);mask.AddArc(w-d,0,d,d,270,90);
 mask.AddArc(w-d,h-d,d,d,0,90);mask.AddArc(0,h-d,d,d,90,90);
 mask.CloseFigure();g.FillPath(b,mask);}
 }finally{g.Restore(state);}
 };} static string Decode(string args,string stdout,string stderr,int exit){
 string s=stdout.Trim();if(s=="")s=stderr.Trim();
 if(exit==0&&s==""&&(args=="locations"||args.StartsWith("ports ")||args.StartsWith("connect ")))return "";string label=args.StartsWith("connect ")?"connect":args;
 if(Regex.IsMatch(s,"(?i)app did not start|IPC communication"))throw new Exception(label+" • ارتباط با برنامه برقرار نشد. هر دو برنامه را در یک حساب و با سطح دسترسی یکسان باز کنید.");
 if(Regex.IsMatch(s,"(?i)not logged in"))throw new Exception("ابتدا در برنامه اصلی وارد حساب شوید");
 if(s==""||Regex.IsMatch(s,@"(?im)^(error|failed|aborting|invalid command)")||exit!=0&&!(args=="locations"&&s.Contains("\n")||args.StartsWith("ports ")&&Ports(s).Length>0||args=="status"&&State(s)!=0))
 throw new Exception(label+" • "+exit+" • "+(s==""?"پاسخ خالی":args=="status"?"خطای وضعیت":s.Split('\n')[0].Substring(0,Math.Min(90,s.Split('\n')[0].Length))));
 return s;}
 static string Run(string args){
 if(!File.Exists(cli))throw new Exception("فایل windscribe-cli.exe در پوشه نصب پیدا نشد");
 EnsureApp();using(var p=Process.Start(new ProcessStartInfo(cli,args){WorkingDirectory=Path.GetDirectoryName(cli),UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,StandardOutputEncoding=System.Text.Encoding.UTF8})){
 var read=p.StandardOutput.ReadToEndAsync();var err=p.StandardError.ReadToEndAsync();
 if(!p.WaitForExit(Math.Min(Remaining(),args.StartsWith("connect ")?8000:5500))){p.Kill();throw new Exception("زمان پاسخ تمام شد • "+args.Split(' ')[0]);}
 if(!Task.WaitAll(new Task[]{read,err},Math.Min(1000,Remaining())))throw new TimeoutException();return Decode(args,read.Result,err.Result,p.ExitCode);}}
 async Task LocalTest(){
 title.Text="سنجش اینترنت فعلی";detail.Text="Cloudflare   •   32 KiB";
 double[] m=await Task.Run(()=>measure());title.Text="نتیجهٔ مسیر فعلی";
 detail.Text=String.Format(CultureInfo.InvariantCulture,"{0:0.00} Mbps     /     {1:0} ms     /     {2}/5 HTTPS",m[1],m[0],m[2]);}
 const string bundled="Adelaide|Amsterdam|Ashdod|Asuncion|Athens|Atlanta|Auckland|Bangkok|Barcelona|Belgrade|Bend|Berlin|Bogota|Boston|Bratislava|Brisbane|Brussels|Budapest|Buenos Aires|Buffalo|Calgary|Charlotte|Chicago|Chisinau|Cleveland|Copenhagen|Dallas|Denver|Detroit|Dubai|Dublin|Edinburgh|Frankfurt|Gdansk|Guatemala City|Halifax|Hanoi|Helsinki|Honolulu|Istanbul|Jakarta|Johannesburg|Kansas City|Kuala Lumpur|Kyiv|Las Vegas|Lima|Limassol|Lisbon|Ljubljana|London|Los Angeles|Madrid|Manila|Marseille|Melbourne|Miami|Milan|Montreal|Moscow|Mumbai|Nairobi|New Delhi|New Jersey|New York|Nicosia|Novi Travnik|Orlando|Palermo|Panama City|Paris|Perth|Philadelphia|Phoenix|Prague|Queretaro|Quito|Reykjavik|Riga|Saint Petersburg|Salt Lake City|San Francisco|San Jose|San Salvador|Santa Clara|Santiago|Sarajevo|Seattle|Skopje|Sofia|South Bend|Stockholm|Sydney|Taipei|Tallinn|Tbilisi|Tirana|Tokyo|Toronto|Vancouver|Vienna|Warsaw|Washington DC|Zagreb|Zurich";
 bool fallback;
 List<string> names=new List<string>(), modes=new List<string>();
 const string official="US Central • Dallas • Ranch|US Central • Atlanta • Magic City|US Central • Denver • Mile High|US Central • Atlanta • Peachtree|US Central • Dallas • BBQ|US Central • Atlanta • Piedmont|US Central • Kansas City • Glinda|US Central • Dallas • Grassy Knoll|US Central • Houston • Space City|US Central • Kansas City • Barbecue|US Central • Denver • Nuggets|US East • Chicago • Cub|US East • New York • Empire|US East • Miami • Vice|US East • Cleveland • King James|US East • New Jersey • Situation|US East • Miami • Snow|US East • Buffalo • Bill|US East • Boston • MIT|US East • Charlotte • Moonshine Run|US East • Chicago • Wrigley|US East • Washington DC • Trade War|US East • Miami • Florida Man|US East • New York • Insomnia|US East • Philadelphia • Fresh Prince|US East • Tampa • Cuban Sandwich|US East • Detroit • Coney Dog|US East • New York • Inside Job|US East • South Bend • Hawkins|US East • Boston • Harvard|US East • Philadelphia • Sunny|US East • Ashburn • Cloud City|US East • Raleigh • Belt Buckle|US East • Tampa • Big Guava|US East • Chicago • Bulls|US East • Chicago • Green Mill|US East • New York • Big Apple|US East • Ashburn • Bles Park|US West • Los Angeles • Dogg|US West • Seattle • Hendrix|US West • Las Vegas • Casino|US West • Seattle • Cornell|US West • Seattle • Cobain|US West • Bend • Oregon Trail|US West • Los Angeles • Lamar|US West • Los Angeles • Cube|US West • Phoenix • Copper Cactus|US West • San Francisco • Sanitation|US West • Santa Clara • Vaporware|US West • San Jose • Santana|US West • Salt Lake City • Missionary|Canada East • Toronto • The 6|Canada East • Toronto • Comfort Zone|Canada East • Montreal • Bagel Poutine|Canada East • Montreal • Expo 67|Canada East • Halifax • Crosby|Canada West • Vancouver • Stanley|Canada West • Vancouver • Vansterdam|Canada West • Calgary • Chinook|Canada West • Winnipeg • The Forks|Canada West • Calgary • Saddledome|Austria • Vienna • Hofburg|Austria • Vienna • Couch of Freud|Belgium • Brussels • Guildhouse|Belgium • Brussels • Funfrites|Bulgaria • Sofia • Nevski|Bulgaria • Sofia • Vitoshka|Croatia • Zagreb • Tkalciceva|Cyprus • Nicosia • Blue Lagoon|Cyprus • Limassol • Amathusia|Czech Republic • Prague • Staromak|Czech Republic • Prague • Vltava|Denmark • Copenhagen • LEGO|Denmark • Copenhagen • Hyggenhagen|Estonia • Tallinn • Digital Bromad|Finland • Helsinki • Sauna|Finland • Helsinki • Tram|France • Paris • Seine|France • Paris • Jardin|France • Marseille • La Marseillaise|France • Bordeaux • Cite du Vin|Germany • Frankfurt • Sausage Party|Germany • Frankfurt • Wurstchen|Germany • Berlin • Berghain|Greece • Athens • Odeon|Hungary • Budapest • Danube|Hungary • Budapest • Goulash|Iceland • Reykjavik • Fuzzy Pony|Iceland • Reykjavik • Reyka|Ireland • Dublin • Dullahan|Ireland • Dublin • Grafton|Israel • Ashdod • Yam Park|Israel • Tel Aviv • Jaffa|Italy • Milan • Galleria|Italy • Milan • Duomo|Italy • Palermo • Sicilicious|Latvia • Riga • Saeima|Lithuania • Vilnius • Neris|Luxembourg • Luxembourg • Tax Shelter|Moldova • Chisinau • Dendrarium|Netherlands • Amsterdam • Stroopwafel|Netherlands • Amsterdam • Tulip|Netherlands • Amsterdam • Stolen Cheese|North Macedonia • Skopje • Vardar|North Macedonia • Skopje • Ajvar|Norway • Oslo • Fjord|Norway • Oslo • Rakfisk|Poland • Gdansk • Motlawa|Poland • Warsaw • Curie|Poland • Warsaw • Vistula|Portugal • Lisbon • Bairro|Romania • Bucharest • No Vampires|Romania • Bucharest • Noctropolis|Slovakia • Bratislava • Devin Castle|Spain • Madrid • Prado|Spain • Barcelona • Batllo|Spain • Madrid • Plaza Mayor|Sweden • Stockholm • Syndrome|Sweden • Stockholm • Ikea|Sweden • Stockholm • Djurgarden|Sweden • Stockholm • Fika|Switzerland • Zurich • Alphorn|Switzerland • Zurich • Altstadt|Switzerland • Zurich • Lindenhof|United Kingdom • Manchester • United|United Kingdom • London • Crumpets|United Kingdom • London • Biscuits|United Kingdom • London • 1984|United Kingdom • Edinburgh • Keeper Willie|United Kingdom • Manchester • City|Albania • Tirana • Besa|Albania • Tirana • Fergese|Bosnia • Sarajevo • Burek|Bosnia • Novi Travnik • Pisanica|Georgia • Tbilisi • Ghvino|India • Mumbai • Old Spice|India • Fake Mumbai • Mayanagri|Kenya • Nairobi • Matatu|Nigeria • Lagos • Lekki|Russia • Fake St Petersburg • Hermitage|Serbia • Belgrade • Rakia|Slovenia • Ljubljana • Melania|South Africa • Johannesburg • District 69|South Africa • Johannesburg • Lindfield|South Africa • Johannesburg • Springbok|Turkey • Istanbul • Lygos|Ukraine • Kyiv • Slava|Australia • Perth • Kings Park|Australia • Melbourne • Yarra|Australia • Brisbane • Bad Koala|Australia • Sydney • Eshay|Australia • Sydney • Squidney|Australia • Adelaide • Oval|Australia • Adelaide • Lofty|Australia • Perth • Herdsman|Australia • Melbourne • Port Phillip|Australia • Brisbane • Good Koala|New Zealand • Auckland • Parnell|New Zealand • Auckland • Hauraki|Hong Kong • Hong Kong • Victoria|Hong Kong • Hong Kong • Phooey|Indonesia • Jakarta • Old Town|Indonesia • Jakarta • Ancol|Indonesia • Surabaya • Nasi Goreng|Indonesia • Bali • Pulau Dewata|Indonesia • Jakarta • Indomie|Japan • Tokyo • Shinkansen|Japan • Tokyo • Wabi-sabi|Malaysia • Kuala Lumpur • Perdana|Philippines • Manila • Hotdog|Singapore • Singapore • Laksa|Singapore • Singapore • Marina Bay|Singapore • Singapore • SMRT|South Korea • Seoul • Hangang|South Korea • Seoul • Namsan|Taiwan • Taipei • Datong|Taiwan • Taipei • Tianlong|Thailand • Bangkok • Wat Pho|Thailand • Bangkok • Happy Ending|Thailand • Bangkok • Lumphini|United Arab Emirates • Dubai • Khalifa|Vietnam • Hanoi • Red River|Vietnam • Hanoi • Train Street|Vietnam • Hanoi • Long Bien|Argentina • Buenos Aires • Tango|Argentina • Buenos Aires • Yerba Mate|Brazil • Sao Paulo • Pinacoteca|Brazil • Sao Paulo • Mercadao|Chile • Santiago • Cueca|Colombia • Bogota • Rololandia|Ecuador • Quito • Cuy|El Salvador • San Salvador • HODL|Guatemala • Guatemala City • Pepian|Mexico • Queretaro • Aqueduct|Panama • Panama City • Papers|Paraguay • Asuncion • Chipa|Peru • Lima • Amaru|Uruguay • Montevideo • Gaucho|Fake Antarctica • Troll • Station"; static class ServerCatalog {
  public sealed class Region{public string name{get;set;} public int status{get;set;} public Site[] groups{get;set;}}
  public sealed class Site{public string city{get;set;} public string nick{get;set;}}
  public sealed class Feed{public Region[] data{get;set;}}
  public static string[] Parse(string json){
   var feed=new System.Web.Script.Serialization.JavaScriptSerializer{MaxJsonLength=2097152}.Deserialize<Feed>(json);
   if(feed==null||feed.data==null)throw new InvalidDataException();
   var sites=new List<string>();
   foreach(var region in feed.data){
    if(region.status!=1||region.groups==null)continue;
    foreach(var g in region.groups){
     string key=region.name.Trim()+" • "+g.city.Trim()+" • "+g.nick.Trim();
     if(!Valid(key))throw new InvalidDataException();
     sites.Add(key);
    }}
   return Validate(sites.ToArray());
  }
  public static string[] Validate(string[] sites){
   if(sites.Length<100||sites.Length>1500||sites.Any(k=>!Valid(k)||!k.Contains(" • "))||sites.Select(Destination).Distinct(StringComparer.OrdinalIgnoreCase).Count()!=sites.Length)throw new InvalidDataException();
   return sites;
  }
  public static string[] Fetch(){
   ServicePointManager.SecurityProtocol|=SecurityProtocolType.Tls12;
   var req=(HttpWebRequest)WebRequest.Create("https://assets.windscribe.com/serverlist/mob-v2/1/"+((long)(DateTime.UtcNow-new DateTime(1970,1,1)).TotalSeconds));
   req.Timeout=req.ReadWriteTimeout=18000;req.AllowAutoRedirect=false;
   using(var response=(HttpWebResponse)req.GetResponse())using(var input=response.GetResponseStream())using(var data=new MemoryStream()){
    var bytes=new byte[16384];int n;
    while((n=input.Read(bytes,0,bytes.Length))>0){if(data.Length+n>2097152)throw new InvalidDataException();data.Write(bytes,0,n);}
    return Parse(System.Text.Encoding.UTF8.GetString(data.ToArray()));}
  }
 }
 string catalogFile=Path.Combine(dir,"servers69.txt");
 void LoadServerList(){
  catalogSites=official.Split('|');sourceText="فهرست همراه برنامه";
  try{if(File.Exists(catalogFile)){catalogSites=ServerCatalog.Validate(File.ReadAllLines(catalogFile));sourceText="فهرست ذخیره‌شده • "+File.GetLastWriteTime(catalogFile).ToString("yyyy/MM/dd");}}catch{}
  IndexSites(catalogSites);}
 async Task RefreshServers(){
  title.Text="دریافت فهرست رسمی سرورها";detail.Text="assets.windscribe.com";
  string[] fresh;
  try{fresh=await Task.Run(()=>ServerCatalog.Fetch());}
  catch{title.Text="به‌روزرسانی انجام نشد";detail.Text="فهرست قبلی حفظ شد. دسترسی به منبع را بررسی کنید.";return;}
  var old=catalogSites;int added=fresh.Except(old).Count(),removed=old.Except(fresh).Count();
  if(removed>0&&Notice(added+" سرور جدید و "+removed+" سرور حذف یا تغییر نام داده شده است. فهرست جدید برای اسکن‌های تازه ذخیره شود؟",Text,MessageBoxButtons.YesNo)!=DialogResult.Yes){title.Text="فهرست قبلی حفظ شد";return;}
  Directory.CreateDirectory(dir);var temp=catalogFile+".new";File.WriteAllLines(temp,fresh);
  if(File.Exists(catalogFile))File.Replace(temp,catalogFile,null);else File.Move(temp,catalogFile);
  LoadServerList();title.Text=catalogSites.Length+" سرور • فهرست به‌روز شد";detail.Text="اضافه "+added+"  •  حذف "+removed+"  •  صف قبلی حفظ شد";Inventory();}
 static string[] PortTokens(string raw){
  var text=new string(raw.Select(c=>c>='۰'&&c<='۹'?(char)('0'+c-'۰'):c>='٠'&&c<='٩'?(char)('0'+c-'٠'):c).ToArray());
  return Regex.Split(text.Trim(),@"[,،\s]+").Where(x=>x!="").Distinct().ToArray();}
 static bool PortAllowed(string value,string filter){return filter==""||(","+filter+",").Contains(","+value+",");}
 static List<Tuple<string,string>> RoundPlan(List<string> sites,List<string> options,string[] tweaks){
  var jobs=new List<Tuple<string,string>>();
  foreach(var mode in options){
   foreach(var preset in CanTweak(mode)&&tweaks.Length>0?tweaks:new[]{"—"})
   foreach(var site in sites)jobs.Add(Tuple.Create(site+"|"+mode,preset));}
  return jobs;}
 bool legacyOrder,loadingHistory;string[] savedPresets=new string[0];
 int sessionFirst; static readonly Dictionary<string,string> knownPorts=new Dictionary<string,string>{
 {"wireguard","443,80,53,123,1194,65142"},{"udp","443,80,53,123,1194,54783"},
 {"tcp","443,587,21,22,80,123,143,3306,8080,54783,1194"},
 {"stealth","443,587,21,22,80,123,143,3306,8080,54783,8443"},{"ikev2","500"},{"wstunnel","443"}};
 static Dictionary<string,string> locationsByName=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
 static string CityPart(string key){return key.Contains(" • ")?key.Split('•')[1].Trim():key;}
 static string Destination(string key){return key.Contains(" • ")?key.Split('•').Last().Trim():key;}
 static string Resolve(string raw){
 string k;return locationsByName.TryGetValue(raw,out k)?k:Regex.Split(raw,@"\s+-\s+")[0].Trim();}
 static void IndexSites(IEnumerable<string> sites){
 var map=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
 foreach(string k in sites.Where(x=>x.Contains(" • ")&&Valid(x)))map[CityPart(k)+" - "+Destination(k)]=k;
 locationsByName=map;}
 static List<string> SiteList(string raw){
 var list=new List<string>();
 foreach(var line in raw.Split('\n')){
 var item=Regex.Replace(line.Trim(),@"(?i)\s*\(10 Gbps\)$","").Trim();
 if(Regex.IsMatch(item,@"(?i)\s+\((Pro|Disabled)\)$"))continue;
 item=Regex.Replace(item,@"\s+\[[^\]]+\]$","");
 var f=item.Split(new[]{" - "},3,StringSplitOptions.None);
 if(f.Length!=3)continue;
 string key=string.Join(" • ",f.Select(x=>x.Trim()));
 if(Valid(key))list.Add(key);}
 return list.Distinct(StringComparer.OrdinalIgnoreCase).ToList();}
 string cache=Path.Combine(dir,"locations65.txt");
 string[] catalogSites=new string[0],catalogPorts=new string[0];
 string sourceText="";
 void CachedSites(){
 try{if(File.Exists(cache)){catalogSites=File.ReadAllLines(cache).Where(k=>k.Contains(" • ")&&Valid(k)).Distinct().ToArray();IndexSites(catalogSites);}}catch{}}
 async Task Catalog(){
 names.Clear();modes.Clear();fallback=false;
 string raw=testing?await Cli("locations"):"";
 var sites=SiteList(raw);
 if(sites.Count==0&&testing&&!String.IsNullOrWhiteSpace(raw))sites=Places(raw);
 if(sites.Count==0){
 string state=await Cli("status");
 if(!Regex.IsMatch(state,@"(?im)^\s*\*?Connect state:")&&State(state)==0)throw new Exception("وضعیت اتصال قابل خواندن نیست. ورود به حساب را بررسی کنید.");
 fallback=true;
 if(!testing){if(catalogSites.Length==0)LoadServerList();sites.AddRange(catalogSites);}else if(catalogSites.Length>0){sites.AddRange(catalogSites);sourceText="آخرین فهرست ذخیره‌شده";}
 else{sites.AddRange(bundled.Split('|'));sourceText="فهرست جایگزین شهرها • نام سرورها دریافت نشد";}
 }else{
 sourceText="فهرست زندهٔ Windscribe";
 if(!testing)try{Directory.CreateDirectory(dir);File.WriteAllLines(cache,sites);}catch{}}
 names.AddRange(sites);catalogSites=sites.ToArray();IndexSites(sites);
 var missing=new List<string>();
 foreach(string p in protocols){
 if(stop)return;
 string data="";
 if(testing)data=await Cli("ports "+p);
 var ports=Regex.IsMatch(data.Trim(),@"^\d{1,5}(?:[\s,]+\d{1,5})*$")?Ports(data):new string[0];
 if(ports.Length==0){missing.Add(p);ports=knownPorts[p].Split(',');}
 foreach(string port in ports)modes.Add(p+":"+port);}
 catalogPorts=modes.ToArray();
 if(missing.Count>0&&!sourceText.Contains("پورت‌های"))sourceText+=" • پورت‌های بررسی‌شده در برنامهٔ دسکتاپ";}
 string Source(){return sourceText;}
 void Inventory(){
 using(var f=new Form{Text="WindSmart  •  Locations & ports",Icon=Icon,ClientSize=new Size(572,542),BackColor=paper,StartPosition=FormStartPosition.CenterParent,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog}){
 string[] sites=catalogSites.Length>0?catalogSites:official.Split('|');
 string[] ports=catalogPorts.Length>0?catalogPorts:protocols.SelectMany(p=>knownPorts[p].Split(',').Select(x=>p+":"+x)).ToArray();
 var caption=L(f,18,8,530,42,sites.Length+" لوکیشن   •   "+ports.Length+" ترکیب پروتکل و پورت",paper,ink,14);Align(caption);
 var src=L(f,12,48,540,40,sourceText==""?"فهرست محلی • برای به‌روزرسانی، بررسی ارتباط را بزنید":sourceText,paper,Color.SlateGray,9);Align(src);
 var list=Add(f,new ListBox(),20,92,532,268,"",Color.White,ink,11);list.HorizontalScrollbar=true;
 list.Items.AddRange(sites.Select(Place).OrderBy(x=>x).ToArray());
 var lines=string.Join("\r\n",protocols.Select(p=>p.ToUpperInvariant()+"   "+string.Join(", ",ports.Where(x=>x.StartsWith(p+":")).Select(x=>x.Split(':')[1]))));
 var data=Add(f,new TextBox(),20,366,532,156,"",Color.White,ink,10);data.Multiline=true;data.ReadOnly=true;data.ScrollBars=ScrollBars.Vertical;data.Height=156;data.Text=lines;
 if(testing)f.Shown+=(s,e)=>f.Close();
 f.ShowDialog(this);}}
 async Task Diagnose(){
 title.Text="بررسی فهرست ویندسکرایب";detail.Text="Windscribe";
 await Catalog();if(stop)return;title.Text=names.Count+" لوکیشن • "+modes.Count+" ترکیب پروتکل و پورت";detail.Text=Source();Inventory();}
 static int State(string s){
 if(Regex.IsMatch(s,@"(?im)^Connect state:\s*Error:\s*(Location does not exist or is disabled|Could not retrieve WireGuard configuration)\s*$"))return -1;if(Regex.IsMatch(s,@"(?i)not logged|logged out|connecting|disconnecting|aborting|error"))return 0;
 string prefix=@"(?im)^\s*\*?(?:(?:vpn |connect |connection |vpn connection )?(?:status|state|connection)\s*:\s*)?";
 if(Regex.IsMatch(s,prefix+@"(?:disconnected|not connected)\s*$"))return -1;
 return Regex.IsMatch(s,prefix+@"connected(?:\s*:.*|\s+to\b.*)?\s*$")?1:0;}
 static bool Valid(string s){
 var pieces=s.Split(new[]{" • "},StringSplitOptions.None);
 return (pieces.Length==1||pieces.Length==3)&&pieces.All(v=>Regex.IsMatch(v,@"^[\p{L}\d][\p{L}\p{M}\d .,'’()_&+!#:/?-]{0,100}$"));} static double Score(double ms,double speed,int good,int total){return 35*150/(150+ms)+30*speed/(speed+10)+35.0*good/total;}
 static string Command(string route){var a=route.Split('|');if(a.Length!=2||!Valid(a[0])||!Regex.IsMatch(a[1],@"^(wireguard|udp|tcp|stealth|wstunnel|ikev2)(:[0-9]{1,5})?$"))throw new Exception("Invalid route");return "connect \""+Destination(a[0])+"\" "+a[1];}
 static double[] Measure(){return Bench(null);} static double FetchProbe(int bytes){
 try{
 var req=(HttpWebRequest)WebRequest.Create("https://speed.cloudflare.com/__down?bytes="+bytes+"&id="+Guid.NewGuid());
 req.Timeout=req.ReadWriteTimeout=Math.Max(1,Math.Min(2200,Remaining()));req.AllowAutoRedirect=false;req.Proxy=null;req.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);req.ServicePoint.ConnectionLimit=6;
 var clock=Stopwatch.StartNew();
 using(var res=(HttpWebResponse)req.GetResponse())using(var stream=res.GetResponseStream()){
 if(res.StatusCode!=HttpStatusCode.OK)return 0;
 int n,total=0;var buffer=new byte[Math.Min(bytes+1,4096)];while(total<=bytes&&(n=stream.Read(buffer,0,buffer.Length))>0)total+=n;
 return total==bytes?Math.Max(1,clock.Elapsed.TotalMilliseconds):0;}
 }catch{return 0;}}
 static double[] Bench(Action<int,int,double,double> report,int bytes=32768,RunMetrics info=null,bool ultra=false){
 ServicePointManager.SecurityProtocol=SecurityProtocolType.Tls12;
 var times=new List<double>();var arrival=new List<double>();Task<double> speed9=null;double quiet9=0;
 for(int round=0;round<2;round++){
 int size=round==0?2:3;
 if(ultra&&round==1&&times.Count==2&&Stable9(times[0],times[1])){
 quiet9=(times[0]+times[1])/2;int payload=bytes;speed9=Task.Run(()=>FetchProbe(payload));}
 else if(ultra&&round==1&&times.Count<2)bytes=Math.Min(bytes,16384);
 var group=Enumerable.Range(0,size).Select(x=>Task.Run(()=>FetchProbe(1))).ToArray();
 Task.WaitAll(group);foreach(var t in group)if(t.Result>0){times.Add(t.Result);arrival.Add(t.Result);}
 times.Sort();if(report!=null)report(times.Count,round==0?2:5,times.Count==0?0:times[times.Count/2],0);
 if(Remaining()<400)break;}
 if(times.Count==0)throw new Exception("پاسخی دریافت نشد");
 if(ultra&&speed9==null&&times.Count>=2&&times.Count<5){
  var extras=Enumerable.Range(0,2).Select(x=>Task.Run(()=>FetchProbe(1))).ToArray();
  Task.WaitAll(extras);var pool=times.Concat(extras.Select(x=>x.Result).Where(x=>x>0)).OrderBy(x=>x).ToList();
  quiet9=pool[pool.Count/2];if(info!=null)info.bytes+=pool.Count-times.Count;
 }
 double ms=speed9==null?FetchProbe(bytes):speed9.Result;if(ms<=0&&bytes>8192&&Remaining()>2500){bytes=8192;ms=FetchProbe(bytes);}if(ms<=0)throw new Exception("آزمون سرعت ناموفق بود");
 if(info!=null)info.bytes+=bytes+times.Count;double rate=bytes*.008/ms;
 if(report!=null)report(times.Count,5,times[times.Count/2],rate);
 double spread=arrival.Count<2?-1:arrival.Skip(1).Select((v,i)=>Math.Abs(v-arrival[i])).Average();return new[]{quiet9>0?quiet9:times[times.Count/2],rate,(double)times.Count,report==null?-1:spread};}
 void ResetResults(bool manual){
 if(!testing){
 Directory.CreateDirectory(dir);File.WriteAllText(history,"");
 if(File.Exists(checkpoint))File.Delete(checkpoint);
 if(File.Exists(visitPath))File.Delete(visitPath);}
 table.Rows.Clear();live=null;rank.Clear();bestLabels.Clear();visits.Clear();
 sampledCity="";lastRoute="";serverName="";attempt=lost=bad=lowQuality=0;
 bar.Value=0;Summary();
 if(manual){
 session.Reset();previousSeconds=0;ClockText();ScanButtons();measuredSession=lastSeen;
 title.Text="نتایج پاک شد";detail.Text="اتصال فعلی و تنظیمات تغییری نکردند";}}
 async void ClearResults(){
 if(running||asking)return;asking=true;
 try{
 if(Notice("همهٔ ردیف‌ها، رتبه‌ها، سابقهٔ آی‌پی و ادامهٔ اسکن حذف شوند؟ اتصال فعلی قطع نمی‌شود.",Text,MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
 while(monitoring)await Task.Delay(100);
 ResetResults(true);
 }catch(Exception e){Notice(e.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Error);}finally{asking=false;}}
 static string dir=Path.GetDirectoryName(file), intro=Path.Combine(dir,"welcome63"), history=Path.Combine(dir,"tests4.tsv");
 static Color ink=Color.FromArgb(25,28,63),mint=Color.FromArgb(79,72,218),paper=Color.FromArgb(242,243,251);
 Label title,detail,count,best,status; Button scan; DataGridView table; ProgressBar bar; CheckBox recover;
 bool running,stop,testing; int lost,attempt;DateTime retry;
 Dictionary<string,double> rank=new Dictionary<string,double>();
 T Add<T>(Control parent,T c,int x,int y,int w,int h,string t,Color bg,Color fg,float size) where T:Control{
 c.SetBounds(x,y,w,h);c.Text=t;c.BackColor=bg;c.ForeColor=fg;c.Font=new Font("Segoe UI",size);parent.Controls.Add(c);if(c is Button)Round(c,15);if(c is Panel && y>0 || c is DataGridView)Round(c,19);return c;}
 Label L(Control p,int x,int y,int w,int h,string t,Color bg,Color fg,float sz){
 var c=Add(p,new Label(),x,y,w,h,t,bg,fg,sz);c.TextAlign=ContentAlignment.MiddleRight;return c;}
 Button B(Control p,int x,int y,int w,string t,Color bg,Action a){
 var b=Add(p,new Button(),x,y,w,44,t,bg,Color.White,11);b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.Cursor=Cursors.Hand;b.Click+=(o,e)=>a();return b;}
 void Guide(){
 using(var f=new Form{Icon=this.Icon,Text="WindSmart",ClientSize=new Size(570,330),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=Color.White}){
 string[] h={"آشنایی با اسکن مسیرها","قبل از شروع اسکن","مقایسه نتایج","بازیابی خودکار","اولویت کشور و آی‌پی","فیلترها و اتصال دستی","پیام تغییر حالت خودکار","شروع، توقف و ادامه","کنترل‌های زنده","تنظیمات و مسیرها"};
 string[] d={"به حساب خود در برنامه اصلی ویندسکرایب وارد شوید. «بررسی ارتباط» دسترسی به مسیرها را بررسی می‌کند. در صورت نبود فهرست، از شهرهای عمومی و پورت‌های پیش‌فرض استفاده می‌شود. «سنجش اینترنت» فقط سرعت و تأخیر مسیر فعلی را می‌سنجد.",
 "اسکن جدید، نتایج قبلی را جایگزین و اتصال فعلی را تغییر می‌دهد. فعالیت‌های حساس به قطع اینترنت را پیش از شروع پایان دهید. بین اتصال‌ها ممکن است ترافیک خارج از وی‌پی‌ان عبور کند. تنظیمات فایروال تغییر نمی‌کند. هر تست موفق حدود ۶۴ کیلوبایت مصرف دارد.",
 "هر مسیر با پنج درخواست کوتاه و یک دانلود سنجیده می‌شود. با گزینهٔ توقف روی اولین موفقیت، همان اتصال حفظ می‌شود. در حالت عادی اتصال آزمایشی قطع و اسکن ادامه پیدا می‌کند. توقف، مسیر قبلی را برنمی‌گرداند. ثبات آی‌پی فقط به همین اتصال مربوط است.","پس از اسکن و انتخاب مسیر، تیک بازیابی خودکار را بزنید و برنامه را باز نگه دارید. پس از سه گزارش قطعی مسیر جایگزین بررسی می‌شود. افت کیفیت فقط در صورت فعال‌سازی جداگانه بررسی می‌شود. قطع دستی هم مشمول بازیابی است.","اول شهر دیگری در همان کشور و بعد شهرهای خارجی با سابقهٔ تکرار آی‌پی انتخاب می‌شوند. در نبود این موارد، مسیرهای موفق دیگر امتحان می‌شوند. تغییر شهر ممکن است آی‌پی را عوض کند؛ ثابت ماندن آن تضمین نمی‌شود.","یک یا چند کشور را انتخاب کنید. فیلتر فعلی برای اسکن بعدی هم اعمال می‌شود. اتصال دستی در جدول با عنوان موفق ثبت می‌شود. در منوی اولویت، پروتکل و پورت دلخواه را هم می‌توانید اعمال کنید. در زمان اسکن تنها نمایش جدول تغییر می‌کند.","اگر پیام Manual connection mode failed یا Switch to Auto ظاهر شد، نه تأیید کنید و نه Cancel بزنید. پنجره را باز بگذارید تا اسکن ادامه پیدا کند. اگر پیام تکرار شد، امکان ادامه از آخرین آزمون ذخیره‌شده وجود دارد.","شروع اسکن جدید از ابتدا آغاز می‌کند. توقف، مسیر فعلی را برای ادامه نگه می‌دارد. ادامهٔ اسکن قبلی از همان صف ذخیره‌شده شروع می‌کند. زمان بالای صفحه زمان فعال را نشان می‌دهد. اسکن تا پایان صف یا اولین موفقیت انتخابی ادامه دارد.","با Ctrl+F سرور یا پروتکل را پیدا کنید. «فقط موفق‌ها» خطاها را پنهان می‌کند. «بازنشانی» فیلترها را برمی‌دارد. دکمهٔ «بیشتر» برای دیدن تغییرات نسخه و حذف نتایج است.","لوکیشن‌ها فهرست شهرها را نشان می‌دهد. اتصال به ردیف انتخابی مسیر را درخواست می‌کند. برای آزمون A تا K از تنظیمات اسکن، ابتدا صفحهٔ Anti-Censorship را با تنظیم Enabled باز بگذارید. راهنمای سریع این آموزش را تکرار می‌کند."};
 int i=0;f.Controls.Add(new PictureBox{Location=new Point(32,18),Size=new Size(42,42),Image=new Icon(Icon,48,48).ToBitmap(),SizeMode=PictureBoxSizeMode.Zoom});var step=L(f,90,20,442,35,"",Color.White,mint,12);var heading=L(f,30,58,502,50,"",Color.White,ink,19);var desc=L(f,34,112,498,116,"",Color.White,ink,12);desc.RightToLeft=RightToLeft.Yes;desc.TextAlign=ContentAlignment.MiddleLeft;
 Button go=null;Action show=()=>{step.Text=(i+1)+"   /   "+h.Length;heading.Text=h[i];desc.Text=d[i];go.Text=i==h.Length-1?"ورود به برنامه":"بعدی";};
 go=B(f,34,254,150,"",mint,()=>{if(i==h.Length-1){Directory.CreateDirectory(dir);File.WriteAllText(intro,"1");f.Close();}else{i++;show();}});
 B(f,393,254,140,"قبلی",ink,()=>{if(i>0)i--;show();});show();if(testing){f.Shown+=(o,e)=>{i=4;show();using(var bmp=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(bmp,new Rectangle(0,0,f.Width,f.Height));bmp.Save("work/Guide5.png");}f.Close();};}f.ShowDialog(this);}}
 static List<string> Places(string raw){
 var lines=raw.Split('\n');int col=-1;var names=new List<string>();
 foreach(string line in lines){
 string t=Regex.Replace(line.Trim(),@"\s*\(10 Gbps\)$","");if(t.EndsWith("(Disabled)")||t.EndsWith("(Pro)"))continue;var fields=t.Split(new[]{" - "},StringSplitOptions.None);if(fields.Length==3){if(Valid(fields[1]))names.Add(fields[1]);continue;}if(t==""||t.EndsWith(":")||Regex.IsMatch(t,@"(?i)^(no locations|available locations|locations|country|region|city\s+nickname)\b")&&!t.ToLower().Contains("nickname"))continue;
 string[] parts=Regex.Split(t,@"\s*\|\s*|\t+|\s{2,}|\s+-\s+").Where(v=>v!="").ToArray();
 if(t.ToLower().Contains("nickname")){col=Array.FindIndex(parts,v=>v.ToLower().Contains("nickname"));continue;}
 if(parts.Length==0)continue;
 string n=col>=0&&parts.Length>col?parts[col]:parts.Last();
 n=Regex.Replace(n,@"\s*\(\d+\s*ms\)$","").Trim(' ','*');
 if(Valid(n)&&Regex.IsMatch(n,@"\p{L}")&&!Regex.IsMatch(n,@"(?i)^\d+\s*ms$"))names.Add(n);}
 return names.Distinct(StringComparer.OrdinalIgnoreCase).ToList();}
 static string[] Ports(string raw){return Regex.Matches(raw,@"(?<!\w)\d{1,5}(?!\w)").Cast<Match>().Select(m=>m.Value).Where(v=>int.Parse(v)>0&&int.Parse(v)<65536).Distinct().ToArray();}
 static string Place(string city){if(city.Contains(" • "))return city;return (Country(city)==""?"":(city=="Atlanta"?"US Central":Country(city))+" • ")+city;}
 static string Describe(string r){var a=r.Split('|');return Place(a[0])+(a.Length>1?" / "+a[1].Replace("~"," • "):"");}
 static string City(string s){
 string full=Regex.Match(s,@"(?im)^\*?(?:Connect state:\s*Connected:\s*|Location:\s*)([^\r\n]+)").Groups[1].Value.Trim();
 return Resolve(Regex.Replace(full,@"\s+\[.*$","").Trim());}
 static string Actual(string s){return Place(City(s))+" / "+Regex.Match(s,@"(?im)^Protocol:\s*([^\r\n]+)").Groups[1].Value.Trim();}
 static bool MatchRoute(string route,string s){
 var a=route.Split('|');var p=a[1].Split(':');
 return State(s)==1&&(City(s).Equals(a[0],StringComparison.OrdinalIgnoreCase)||!a[0].Contains(" • ")&&CityPart(City(s)).Equals(a[0],StringComparison.OrdinalIgnoreCase))&&Regex.IsMatch(s,@"(?i)\b"+p[0]+@"\s*[: /-]\s*"+p[1]+@"\b");}
 static void EnsureApp(){
 if(!Process.GetProcessesByName("Windscribe").Any(x=>x.SessionId==Process.GetCurrentProcess().SessionId))throw new Exception("ابتدا Windscribe را باز کنید. برنامه پنجرهٔ دیگری اجرا نمی‌کند.");} static DateTime lastKey=DateTime.MinValue;
 static bool KeyPrompt(){
 if((DateTime.UtcNow-lastKey).TotalSeconds<30)return false;
 try{
 foreach(var proc in Process.GetProcessesByName("Windscribe")){
 if(proc.MainWindowHandle==IntPtr.Zero||!String.Equals(proc.MainModule.FileName,Path.Combine(Path.GetDirectoryName(cli),"Windscribe.exe"),StringComparison.OrdinalIgnoreCase))continue;
 var root=AutomationElement.FromHandle(proc.MainWindowHandle);
 var controls=root.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.IsOffscreenProperty,false)).Cast<AutomationElement>().ToArray();
 if(!controls.Any(x=>x.Current.Name=="Reached Key Limit")||!controls.Any(x=>x.Current.Name.Contains("WireGuard public keys")&&x.Current.Name.Contains("delete your oldest key")))continue;
 var yes=controls.Single(x=>x.Current.ControlType==ControlType.Button&&x.Current.Name=="Yes"&&x.Current.IsEnabled);
 var invoke=(InvokePattern)yes.GetCurrentPattern(InvokePattern.Pattern);lastKey=DateTime.UtcNow;invoke.Invoke();return true;}}
 catch{}return false;}
 async Task<bool> WaitRoute(string r){
 bool wg=r.Contains("|wireguard:");string actual="";var dialClock=Stopwatch.StartNew();int limit=perf==null?11000:perf.Limit(r);if(Ultra)limit=Deadline9(limit,perf!=null&&perf.model.change>0);bool started=false;
 for(int k=0;k<(testing?26:42)&&!stop&&Remaining()>800;k++){
 if(!testing&&k>0){if(dialClock.ElapsedMilliseconds>=limit&&(!started||dialClock.ElapsedMilliseconds>=(Ultra?Math.Max(5500,limit):10500))){failure="مهلت اتصال تمام شد";return false;}if(activeStrategy>=5&&events80!=null){long before=System.Threading.Interlocked.Read(ref pulse);await Task.Delay(Ultra?55:100);if(System.Threading.Interlocked.Read(ref pulse)==before)await Task.Delay(Ultra?(k<4?80:240):(k<4?50:260));}else await Task.Delay(k<4?150:360);}
 if(stop)return false;
 string s=await Cli("status");
 if(MatchRoute(r,s)&&(exactLabel==""||ServerNick(exactLabel)==""||ServerLabel(s)==exactLabel)){if(!testing){Passive(s);if(live!=null){string preset=ReadTweak(r,ServerLabel(s),since);if(preset!="")live.Cells[9].Value=preset;}}Observe(s);string ip=VpnIp(s);if(ip!="")observed.Add(ip);return true;}
 if(wg&&!testing&&(k==1||k==5||k==10||s.IndexOf("key limit",StringComparison.OrdinalIgnoreCase)>=0)){
 if(await Task.Run(()=>KeyPrompt())){failure="تمدید کلید";continue;}}
 if(s.IndexOf("key limit",StringComparison.OrdinalIgnoreCase)>=0){failure="سقف کلیدها";return false;}
 if(Ultra&&!testing&&k>0&&Regex.IsMatch(s,@"(?im)^Connect state:\s*Error:\s*(Location does not exist or is disabled|Could not retrieve WireGuard configuration)\s*$")){failure="خطای قطعی اتصال";return false;}
 if(State(s)==1){if(!testing&&k>=3)Passive(s);actual=Actual(s);failure="اتصال دیگر\n"+actual;if(k>=6)return false;}
 else if(State(s)==-1){failure="وصل نشد";if(k>=2&&(testing||dialClock.ElapsedMilliseconds>=(started?750:1350)))return false;}
 else if(Regex.IsMatch(s,@"(?im)^Connect state: Error:")){failure="خطای وی‌پی‌ان";return false;}
 else{started=true;failure="مهلت تمام شد";}}
 return false;}
 Func<string,string> call=Run;Func<double[]> measure=Measure;
 async Task<string> Cli(string a){if(Remaining()<400)throw new TimeoutException();return await Task.Run(()=>call(a));}
 async Task<bool> Connect(string r){if(!testing&&running)WatchPrompts();
 failure="تأیید نشد";observed.Clear();if(r.Contains("~")){var fields=r.Split('~');if(!await Task.Run(()=>SelectConfig(fields[1])))return false;r=fields[0];}since=testing?0:LogLength();string reply=await Cli(testing?Command(r):NickCommand(r,exactLabel).Replace("connect ","connect -n "));
 if(Regex.IsMatch(reply,"(?i)failed|unable|invalid|not found|could not")){failure="وصل نشد";return false;}
 return await WaitRoute(r);}
 DataGridViewRow live;
 string failure;
 void Stage(DataGridViewRow row,string text,bool active){
 var cell=row.Cells[7];cell.Value=text;
 bool ok=text.StartsWith("موفق"),bad=text=="وصل نشد"||text=="قطع شد"||text=="خطای اتصال";
 Color fg=active?Color.FromArgb(52,55,180):ok?Color.FromArgb(0,103,72):bad?Color.Maroon:Color.FromArgb(131,73,4);
 Color bg=active?Color.FromArgb(226,230,255):ok?Color.FromArgb(213,248,231):bad?Color.MistyRose:Color.FromArgb(255,242,212);
 cell.Style.ForeColor=cell.Style.SelectionForeColor=fg;
 cell.Style.BackColor=cell.Style.SelectionBackColor=bg;
 table.InvalidateRow(row.Index);table.Update();}
 void BeginLive(string r){
 var a=r.Split('|');var p=a[1].Split(':');
 table.Rows.Insert(0,new object[]{null,"—","—","—",p[1],p[0].ToUpper(),a[0],"", "—",config});
 live=table.Rows[0];live.Cells[6].Value=Place(a[0]);live.Tag=r+(config=="—"?"":"~"+config);
 live.Cells[9].Value=config=="—"?"در حال بررسی":config;live.DefaultCellStyle.BackColor=Color.FromArgb(242,245,255);
 table.ClearSelection();if(!ContainsQuery(live)||onlyGood.Checked||!Allowed(a[0])||!Pass(r)){table.CurrentCell=null;live.Visible=false;}else table.FirstDisplayedScrollingRowIndex=0;
 Stage(live,config=="—"?"در حال اتصال":"انتخاب تنظیم",true);}
 void Sample(DataGridViewRow target,int good,int tried,double ms,double speed){
 if(target!=live||stop)return;
 target.Cells[1].Value=good+"/"+tried;
 if(ms>0)target.Cells[3].Value=ms.ToString("F0",CultureInfo.InvariantCulture);
 if(speed>0)target.Cells[2].Value=speed.ToString("F2",CultureInfo.InvariantCulture);
 Stage(target,speed>0?"بررسی نهایی":tried==5?"سنجش سرعت":"متصل • سنجش",true);}
 void Row(string r,string result,double[] m,bool save,string savedLabel="",string storedPreset=""){bool manual=result=="موفق • اتصال";
 if(config!="—"&&!r.Contains("~"))r+="~"+config;var a=r.Split('~')[0].Split('|');var p=a[1].Split(':');double score=-1;bool rankChanged=manual||m!=null||rank.ContainsKey(r);
 if(m!=null){score=Math.Round(Weigh(m,a[0]),1);rank[r]=score;}else if(manual){if(!rank.ContainsKey(r))rank[r]=0.1;}else rank.Remove(r);
 int j=live==null?table.Rows.Add(score<0?null:(object)score,m==null?"—":m[2]+"/5",m==null?"—":m[1].ToString("F2",CultureInfo.InvariantCulture),m==null?"—":m[0].ToString("F0"),p[1],p[0].ToUpper(),a[0],result,m!=null&&m.Length>3&&m[3]>=0?m[3]+"%":"نمونه ناکافی",r.Contains("~")?r.Split('~')[1]:"—"):live.Index;
  var finished=table.Rows[j];finished.Tag=r;
 if(live!=null){
 if(m!=null){Sample(live,(int)m[2],5,m[0],m[1]);live.Cells[0].Value=score;live.Cells[8].Value=m.Length>3&&m[3]>=0?m[3]+"%":"نمونه ناکافی";}
 live.DefaultCellStyle.BackColor=Color.Empty;live=null;}
  finished.Cells[0].Tag=m;finished.Cells[6].Value=savedLabel!=""?savedLabel:(manual||m!=null)&&lastRoute==r.Split('~')[0]&&serverName!=""?serverName:Place(a[0]);
  string confirmed=storedPreset;
 if(save&&!testing){
 var label=Convert.ToString(finished.Cells[6].Value);
 confirmed=ReadTweak(r,label.Split('•').Length>=3?label:"",manual||!running||assessing?0:since);}
 if(testing&&r.Contains("~"))confirmed=r.Split('~')[1];
 finished.Cells[9].Value=confirmed.Length>0?confirmed:"گزارش نشده";
 finished.Cells[9].ToolTipText=confirmed.Length>0?"Protocol Tweaks • "+confirmed:"نام تنظیم برای این تلاش در گزارش ویندسکرایب ثبت نشده است";
 if(manual){foreach(int n in new[]{2,3,8})finished.Cells[n].Value="سنجیده نشده";finished.Cells[1].Value="وصل";finished.Cells[7].ToolTipText="اتصال توسط ویندسکرایب گزارش شده و سرعت آن سنجیده نشده است";}else if(m==null){finished.Cells[0].Value=0d;finished.Cells[1].Value="ناموفق";finished.Cells[2].Value="ناموجود";finished.Cells[3].Value="ناموجود";finished.Cells[8].Value="ناموجود";}
 if(m!=null&&m.Length>=6){finished.Cells[3].ToolTipText="زمان اتصال "+m[5].ToString("F0")+" ms • نوسان پاسخ وب "+(m[4]<0?"نامشخص":m[4].ToString("F0")+" ms");finished.Cells[1].ToolTipText="عدم پاسخ وب "+(100-20*m[2])+"٪";}if(m==null&&result.StartsWith("اینترنت تأیید شد"))finished.Cells[1].Value="وصل";finished.Cells[7].ToolTipText= result.StartsWith("اتصال دیگر")?"مسیر درخواستی برقرار نشد. اتصال گزارش‌شده: "+result.Substring(12):result;
 if(m!=null||manual){bestLabels[r]=Convert.ToString(finished.Cells[6].Value);var repeated=m!=null?IpFor(finished):Repeat(a[0]);if(Ultra){List<string> seen9;repeated=Repeat(a[0]);if(visits.TryGetValue(a[0],out seen9))finished.Cells[8].ToolTipText="سابقهٔ شهر • "+seen9.Count+" مشاهده • "+seen9.Distinct().Count()+" آی‌پی متفاوت • "+Math.Max(0,seen9.Count-1)+" مقایسهٔ پیاپی • تضمین آی‌پی ثابت نیست";}finished.Cells[8].Value=repeated<0?"اولین مشاهده":repeated.ToString("F0")+"%";}Stage(finished,result,false);finished.Visible=VisibleResult(finished);if(finished.Visible&&save&&(!running||onlyGood.Checked))table.FirstDisplayedScrollingRowIndex=finished.Index;
 if(save&&!testing&&m!=null&&score>0&&result.StartsWith("موفق"))Archive(r,Convert.ToString(finished.Cells[6].Value),m);if(save&&!testing)File.AppendAllText(history,r+"\t"+result.Replace("\n"," ؛ ")+"\t"+(m==null?"":string.Join(",",m.Select(v=>v.ToString(CultureInfo.InvariantCulture))))+"\t"+finished.Cells[6].Value+"\t"+confirmed+Environment.NewLine);
 if(activeStrategy>=5&&perf!=null&&save){int certainty=perf.model.Confidence(r);if(certainty>=0)finished.Cells[0].ToolTipText="کران پایین اطمینان سابقهٔ مسیر "+certainty+"٪";}if(rankChanged||!save||table.Rows.Count==1)Summary();}
 IEnumerable<string> Ranked(){return rank.OrderByDescending(x=>x.Value).Select(x=>x.Key);}
 static Stopwatch budget=new Stopwatch();
 static int Remaining(){return 600000;}
 static string VpnIp(string s){
 var m=Regex.Match(s,@"(?im)^VPN IP:\s*([0-9a-f:.]+)\s*$");IPAddress ip;
 return m.Success&&IPAddress.TryParse(m.Groups[1].Value,out ip)?ip.ToString():"";}
 static double Stability(List<string> ips){
 if(ips.Count<2)return -1;
 return Math.Round(100.0*ips.Count(x=>x==ips[0])/ips.Count);}
 List<string> observed=new List<string>();
 static string config="—";
 static class PresetMenu{
 public static string[] Names="A - No Junk Russia Primary|B - No Junk Russia Alt|C - With Junk Russia Primary|D - With Junk Russia Alt|E - Baseline No Junk|F - Baseline With Junk|G - Popular Russia Website with Junk|H - Iran 6 Nov 2026|I - Iran Legacy|J - Iran Junk Packets|K - UAE".Split('|');
 public static string note="";
 delegate bool Callback(IntPtr w,IntPtr l);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool EnumWindows(Callback callback,IntPtr param);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern int GetWindowThreadProcessId(IntPtr w,out int pid);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool IsWindowVisible(IntPtr w);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool GetClientRect(IntPtr w,out Rectangle rect);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool PrintWindow(IntPtr w,IntPtr dc,uint flags);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool PostMessage(IntPtr w,int msg,IntPtr wp,IntPtr lp);
 [System.Runtime.InteropServices.DllImport("user32.dll")]static extern bool ClientToScreen(IntPtr w,ref Point p);
 static void Delay(int ms){System.Threading.Thread.Sleep(ms);}
 static Bitmap Capture(IntPtr w){
 Rectangle r;if(!GetClientRect(w,out r)||r.Width<130||r.Width>1100||r.Height>1600||r.Height<100)return null;
 var b=new Bitmap(r.Width,r.Height);using(var g=Graphics.FromImage(b)){var dc=g.GetHdc();try{PrintWindow(w,dc,3);}finally{g.ReleaseHdc(dc);}}return b;}
 static void Tap(IntPtr w,int x,int y){
 IntPtr pt=new IntPtr((y<<16)|x);
 PostMessage(w,512,IntPtr.Zero,pt);PostMessage(w,513,new IntPtr(1),pt);PostMessage(w,514,IntPtr.Zero,pt);Delay(350);}
 static byte[][] masks="AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQEAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQEAAAAAAAAAAAAAAAAAAAEBAQEAAAAAAAAAAAAAAAAAAAAAAAAAAAEBAAEBAAAAAAAAAAAAAAAAAQEBAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQAAAAEBAAAAAAAAAAAAAAAAAAAAAAAAAQEAAAAAAAAAAAAAAAAAAAAAAQABAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABAQAAAAABAAAAAAAAAAAAAAAAAAAAAAAAAQEAAAAAAAAAAAAAAQEAAAABAQABAQAAAAEBAQEBAAEBAQAAAAEBAQEBAAAAAAEBAQEAAAABAQEBAQAAAQAAAAABAQEAAAAAAAABAAAAAAAAAAAAAQEBAQAAAAEBAQEBAAABAQEBAQEBAAAAAQEBAQAAAAABAAAAAQAAAAEBAAABAQAAAAEAAAEBAAABAQAAAQEAAAEBAAAAAAABAAAAAQAAAAEAAAABAAAAAAABAAAAAAAAAAABAQAAAQEAAAEBAAABAQAAAQEAAAABAAABAAAAAQAAAAABAAAAAQAAAAEAAAABAQAAAAEAAAEAAAAAAQAAAQAAAAABAAAAAAEBAAAAAQAAAAAAAAABAAAAAAABAAAAAAAAAAABAAAAAAEAAAEAAAAAAQAAAQEAAAABAAABAAAAAQEAAAEBAQEBAQEAAAEAAAAAAQAAAAEAAAEAAAAAAQAAAQEBAQEBAAAAAQEAAAAAAQAAAAEBAQEBAAAAAAABAAAAAAAAAAABAAAAAAEAAAEAAAAAAQAAAQEAAAABAAABAAAAAQAAAAEAAAAAAAEAAAEAAAAAAQAAAAEAAAEAAAAAAQAAAQAAAAAAAAAAAQAAAAAAAQAAAAEAAAABAAAAAAABAAAAAAABAAABAAAAAAEAAAEAAAAAAQAAAQEAAAABAAAAAQEBAQAAAAEAAAAAAAEAAAEAAAAAAQAAAAEAAAEAAAAAAQAAAQAAAAEBAAABAAAAAAAAAQAAAAEAAAABAAAAAAAAAQAAAAEBAAABAQAAAQEAAAEAAAAAAQAAAQEAAAABAAABAAAAAAAAAQEAAAAAAAEBAAEAAAAAAQAAAAEAAAEAAAAAAQAAAAEBAQEAAAEBAQEBAQAAAQAAAAEBAQEBAQAAAAAAAAEBAQEAAAAAAQEBAQAAAAEAAAAAAQAAAQEAAAABAAABAQEBAQEAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABAAAAAAEAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABAAAAAAEAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABAQEBAQAA|AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAAAAAAAAAQEAAAAAAAAAAAAAAAAAAAABAQAAAAEAAAAAAAAAAAAAAAABAQEBAAAAAAAAAAAAAAAAAAAAAAEAAAAAAAAAAAAAAQEAAAAAAAAAAAAAAAAAAAABAQAAAAEAAAAAAAAAAAAAAAAAAAABAAAAAAAAAAAAAAAAAAAAAAEAAAAAAAAAAAABAAEAAAAAAAAAAAAAAAAAAAABAAEAAAEAAAABAQEAAAAAAAAAAAABAAABAAAAAQAAAQEBAQAAAAEAAAEBAAAAAAABAAABAAAAAAAAAAAAAAAAAAABAAEBAAEAAAEAAAABAAAAAAAAAAABAAABAAAAAQAAAQAAAAEAAAEAAQEAAAAAAAEBAAABAAAAAAAAAQEBAAAAAAABAAABAAEAAAEAAAABAAAAAAAAAAABAAABAAAAAQAAAQAAAAEAAAEBAQAAAAAAAAEBAQEBAQAAAAAAAAAAAAAAAAABAAAAAQEAAAEAAAABAAAAAAAAAAABAAABAAAAAQAAAQAAAAEAAAEAAQAAAAAAAAEAAAAAAQAAAAAAAAAAAAAAAAABAAAAAQEAAAEAAAABAAAAAAEBAAABAAABAAABAQAAAQAAAAEAAAEAAAEAAAAAAQEAAAAAAQAAAAAAAAAAAAAAAAABAAAAAAEAAAABAQEAAAAAAAABAQEAAAAAAQEBAQAAAQAAAAEAAAEAAAABAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA|AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAAAAAAEBAQEBAAAAAAAAAAAAAAAAAAABAQAAAAEAAAAAAAAAAAAAAAABAQEBAAAAAAAAAAAAAAAAAAAAAAEAAAAAAAAAAAEAAAAAAQAAAAAAAAAAAAAAAAABAQAAAAEAAAAAAAAAAAAAAAAAAAABAAAAAAAAAAAAAAAAAAAAAAEAAAAAAAAAAAEAAAAAAQAAAAAAAAAAAAAAAAABAAEAAAEAAAABAQEAAAAAAAAAAAABAAABAAAAAQAAAQEBAQAAAAEAAAEBAAAAAAEBAQEBAAAAAAAAAAAAAAAAAAABAAEBAAEAAAEAAAABAAAAAAAAAAABAAABAAAAAQAAAQAAAAEAAAEAAQEAAAAAAAEAAAAAAQAAAAAAAQEBAAAAAAABAAABAAEAAAEAAAABAAAAAAAAAAABAAABAAAAAQAAAQAAAAEAAAEBAQAAAAAAAAEAAAAAAQAAAAAAAAAAAAAAAAABAAAAAQEAAAEAAAABAAAAAAAAAAABAAABAAAAAQAAAQAAAAEAAAEAAQAAAAAAAAEAAAAAAQAAAAAAAAAAAAAAAAABAAAAAQEAAAEAAAABAAAAAAEBAAABAAABAAABAQAAAQAAAAEAAAEAAAEAAAAAAAEBAQEBAAAAAAAAAAAAAAAAAAABAAAAAAEAAAABAQEAAAAAAAABAQEAAAAAAQEBAQAAAQAAAAEAAAEAAAABAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA|AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQAAAAAAAAEAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABAQEBAAAAAAAAAAAAAAAAAQEAAAABAAAAAQAAAAAAAQAAAAEAAAAAAAAAAAABAQEBAAAAAAAAAAAAAAAAAAAAAAEBAAAAAQAAAAAAAAAAAAAAAAEAAAEBAAAAAQAAAAAAAQAAAAEAAAAAAAAAAAAAAAABAAAAAAAAAAAAAAAAAAAAAAEAAAAAAAAAAAAAAAAAAAAAAAEAAAEAAQAAAQAAAQABAQEBAAEBAQEAAAAAAAAAAAABAAABAAAAAQAAAQEBAQAAAAEAAAAAAAAAAAAAAAAAAAAAAAEAAAEAAQABAQAAAQAAAQAAAAEAAAABAAAAAAAAAAABAAABAAAAAQAAAQAAAAEAAAEAAAAAAAAAAAABAQEAAAAAAAEAAQAAAQABAAAAAQAAAQAAAAEAAAABAAAAAAAAAAABAAABAAAAAQAAAQAAAAEAAAEAAAAAAAAAAAAAAAAAAAAAAAABAQAAAQABAAAAAQAAAQAAAAEAAAABAAAAAAAAAAABAAABAAAAAQAAAQAAAAEAAAEBAAAAAQAAAAAAAAAAAAAAAAABAQAAAAEBAAAAAQAAAQAAAAEAAAABAAAAAAEBAAABAAABAAABAQAAAQAAAAEAAAABAQEBAAAAAAAAAAAAAAAAAAABAQAAAAEBAAAAAQAAAQEBAAEAAAABAAAAAAABAQEAAAAAAQEBAQAAAQAAAAEAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA|AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAAABAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEBAQEBAAAAAAAAAAAAAAAAAAEBAAAAAQAAAAEAAAAAAAEAAAABAAAAAAAAAAAAAQEBAQAAAAAAAAAAAAAAAAAAAAEAAAAAAQAAAAAAAAAAAAAAAAABAAABAQAAAAEAAAAAAAEAAAABAAAAAAAAAAAAAAAAAQAAAAAAAAAAAAAAAAAAAAEAAAAAAQAAAAAAAAAAAAAAAAABAAABAAEAAAEAAAEAAQEBAQABAQEBAAAAAAAAAAAAAQAAAQAAAAEAAAEBAQEAAAEAAAAAAQAAAAAAAAAAAAAAAAABAAABAAEAAQEAAAEAAAEAAAABAAAAAQAAAAAAAAAAAQAAAQAAAAEAAAEAAAABAAEAAAAAAQAAAAAAAQEBAAAAAAABAAEAAAEAAQAAAAEAAAEAAAABAAAAAQAAAAAAAAAAAQAAAQAAAAEAAAEAAAABAAEAAAAAAQAAAAAAAAAAAAAAAAAAAQEAAAEAAQAAAAEAAAEAAAABAAAAAQAAAAAAAAAAAQAAAQAAAAEAAAEAAAABAAEAAAABAQAAAAAAAAAAAAAAAAAAAQEAAAABAQAAAAEAAAEAAAABAAAAAQAAAAABAQAAAQAAAQAAAQEAAAEAAAABAAEBAQEBAAAAAAAAAAAAAAAAAAAAAQEAAAABAQAAAAEAAAEBAQABAAAAAQAAAAAAAQEBAAAAAAEBAQEAAAEAAAABAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA|AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEAAAEAAAAAAAAAAAAAAAAAAAAAAAEBAQEBAAAAAAAAAAAAAAAAAAEBAQEBAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAQAAAAAAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAQAAAQEBAQAAAQEBAQAAAAEBAQAAAAEAAAEAAAEBAQEAAAAAAQEBAAAAAAEBAQEBAAAAAAAAAAAAAAAAAAEBAQEBAAAAAAAAAQAAAQAAAAAAAQAAAAEAAAEAAAEAAAEAAAABAAABAAAAAQAAAAEAAAAAAAAAAAABAQEAAAAAAAEAAAAAAQAAAQEBAQAAAQEAAAAAAQEBAQEAAAEAAAEAAAEAAAABAAABAQEBAQAAAAEAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAQABAQAAAQAAAAABAQAAAQAAAAAAAAEAAAEAAAEAAAABAAABAAAAAAAAAAEAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAQABAQAAAQAAAAAAAQAAAQAAAAEAAAEAAAEAAAEAAAABAAABAAAAAQAAAAEBAQEBAAAAAAAAAAAAAAAAAAEBAQEBAAAAAQEBAQEAAQEBAQAAAAEBAQAAAAEBAAEAAAEAAAABAAAAAQEBAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA|AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEAAAEAAAAAAAAAAAAAAAAAAAAAAAEBAQEBAAAAAAAAAAAAAAAAAAEBAQEBAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAQAAAAAAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAQAAAQEBAQAAAQEBAQAAAAEBAQAAAAEAAAEAAAEBAQEAAAAAAQEBAAAAAAEBAQEBAAAAAAAAAAAAAAAAAAEBAQEBAAAAAAAAAQAAAQAAAAAAAQAAAAEAAAEAAAEAAAEAAAABAAABAAAAAQAAAAEAAAAAAAAAAAABAQEAAAAAAAEAAAAAAQAAAQEBAQAAAQEAAAAAAQEBAQEAAAEAAAEAAAEAAAABAAABAQEBAQAAAAEAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAQABAQAAAQAAAAABAQAAAQAAAAAAAAEAAAEAAAEAAAABAAABAAAAAAAAAAEAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAQABAQAAAQAAAAAAAQAAAQAAAAEAAAEAAAEAAAEAAAABAAABAAAAAQAAAAEAAAAAAAAAAAAAAAAAAAAAAAEBAQEBAAAAAQEBAQEAAQEBAQAAAAEBAQAAAAEBAAEAAAEAAAABAAAAAQEBAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA|AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQAAAAAAAAAAAAAAAAAAAAAAAAABAQEBAAAAAAAAAAAAAAAAAAABAQEBAQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQAAAAAAAAAAAAAAAAAAAAEBAAEBAAAAAQAAAAAAAAAAAAAAAAABAAAAAQEAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQAAAAAAAAAAAAAAAAAAAAEAAAEAAAAAAAAAAAAAAAAAAAAAAAABAAAAAAEAAAEBAQAAAAEBAQEAAAABAAAAAQAAAQAAAQEBAQAAAQEBAAAAAAEAAAEAAAAAAAAAAAAAAAAAAAAAAAABAAAAAQEAAQAAAAEAAAEAAAABAAABAAAAAQAAAQAAAAAAAQAAAQAAAAAAAAEAAAEAAAABAQEAAAAAAQEBAAAAAAABAQEBAQAAAQAAAAEAAAEAAAABAAABAAAAAQAAAQAAAQEBAQAAAQAAAAAAAAEBAAEAAAAAAQEAAAAAAAAAAAAAAAABAAAAAAAAAQAAAAEAAAEAAAABAAABAAAAAQAAAQABAQAAAQAAAQAAAAAAAAEAAAEBAAAAAQEAAAAAAAAAAAAAAAABAAAAAAAAAQAAAAEAAAEAAAABAAABAAABAQAAAQABAQAAAQAAAQAAAAAAAAEAAAABAQEBAQEAAAAAAAAAAAAAAAABAAAAAAAAAAEBAQAAAAEBAQEAAAAAAQEBAQAAAQEAAQEBAQEAAQAAAAAAAAEAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA|AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAQAAAAAAAAAAAAAAAAABAQEAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABAQAAAAAAAAEBAAAAAQAAAAAAAAEAAAAAAQAAAAAAAAAAAAAAAAAAAQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAAAAAAEBAAAAAQAAAAAAAAEAAAAAAQAAAAAAAAAAAAAAAAAAAQAAAAEBAQABAQEBAAABAQEBAAAAAAAAAQEAAAAAAAAAAAEAAQAAAQAAAAEBAAEBAQEBAQAAAAAAAAAAAAAAAAAAAQAAAAEAAAAAAAABAAABAAAAAQAAAAAAAQEBAQAAAAAAAAEAAQEAAQAAAQAAAAEAAAAAAQAAAAAAAQEBAAAAAAAAAQAAAAEAAAABAQEBAAABAAAAAQAAAAAAAQEAAAEAAAAAAAEAAAEAAQAAAQAAAAEAAAAAAQAAAAAAAAAAAAAAAAAAAQAAAAEAAAEBAAABAAABAAAAAQAAAAAAAQAAAAEAAAAAAAEAAAABAQAAAQAAAAEAAAAAAQAAAAAAAAAAAAAAAAAAAQAAAAEAAAEBAAABAAABAAAAAQAAAAAAAQAAAAEAAAAAAAEAAAABAQAAAQAAAAEAAAAAAQAAAAAAAAAAAAAAAAABAQEAAAEAAAABAQEBAQABAAAAAQAAAAAAAAEBAQAAAAAAAAEAAAAAAQAAAAEBAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA|AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEBAQAAAAAAAAAAAAAAAAABAQEAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABAAAAAAAAAAAAAAAAAAAAAQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQAAAAAAAAAAAAAAAAAAAAEBAAAAAAAAAAABAAAAAAAAAAAAAAAAAAAAAQAAAAEBAQABAQEBAAABAQEBAAAAAAAAAQAAAAAAAAEBAQAAAAEBAQEAAAEBAQEAAAABAAAAAAAAAAAAAAAAAAAAAQAAAAEAAAAAAAABAAABAAAAAQAAAAAAAQAAAAAAAQAAAAEAAAEAAAEBAAAAAAEAAAABAAAAAAAAAQEBAAAAAAAAAQAAAAEAAAABAQEBAAABAAAAAQAAAAAAAQAAAAAAAQEBAQEAAAEAAAEBAAEBAQEAAAABAAAAAAAAAAAAAAAAAAAAAQAAAAEAAAEBAAABAAABAAAAAQAAAAAAAQAAAAAAAQAAAAAAAAEBAQEAAQEAAAEAAAABAAAAAAAAAAAAAAAAAAAAAQAAAAEAAAEBAAABAAABAAAAAQAAAAAAAQAAAAAAAQAAAAEAAAEAAAAAAQEAAAEAAAEBAQAAAAAAAAAAAAAAAAABAQEAAAEAAAABAQEBAQABAAAAAQAAAAAAAQEBAQEAAAEBAQAAAAEBAQEBAAEBAQEBAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQEAAAABAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEBAQEBAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA|AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQAAAAEBAQEAAAAAAAAAAAAAAAAAAQEBAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEBAQEAAAAAAAAAAAAAAAAAAAAAAQAAAAAAAAEAAAAAAAAAAAAAAAAAAAEAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAAAAAAAAAAAAAAAAAQAAAAAAAAEAAAAAAAAAAAAAAAAAAAEAAAABAQEAAQEBAQAAAQEBAQAAAAAAAAAAAAEAAAEAAAABAAABAQEBAAAAAQAAAAAAAAEAAAAAAAAAAAAAAAAAAAEAAAABAAAAAAAAAQAAAQAAAAEAAAAAAAAAAAEAAAEAAAABAAABAAAAAQAAAQABAAAAAAEAAAAAAAEBAQAAAAAAAAEAAAABAAAAAQEBAQAAAQAAAAEAAAAAAAAAAAEAAAEAAAABAAABAAAAAQAAAQEBAAAAAAEAAAAAAAAAAAAAAAAAAAEAAAABAAABAQAAAQAAAQAAAAEAAAAAAAAAAAEAAAEAAAABAAABAAAAAQAAAQABAQEAAAEAAAAAAAAAAAAAAAAAAAEAAAABAAABAQAAAQAAAQAAAAEAAAAAAQEAAAEAAAEAAAEBAAABAAAAAQAAAQAAAAEBAQAAAAAAAAAAAAAAAAAAAQEBAAABAAAAAQEBAQEAAQAAAAEAAAAAAAEBAQAAAAABAQEBAAABAAAAAQAAAQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA|AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEAAAABAQAAAAAAAAAAAAAAAAABAAAAAAEAAAAAAQEAAAAAAQEBAAEAAAEBAAAAAAAAAAAAAAAAAAABAAAAAAEAAAAAAQEAAAAAAQAAAAEAAAEAAAAAAAAAAAAAAAAAAAABAAAAAAEAAAABAAEAAAAAAQAAAAEAAQAAAAAAAAAAAAAAAAAAAAABAAAAAAEAAAABAAABAAAAAQEBAAEBAAEAAAAAAAAAAQEBAAAAAAABAAAAAAEAAAEBAAABAAAAAQAAAAEAAAEBAAAAAAAAAAAAAAAAAAABAAAAAAEAAAEBAQEBAQAAAQAAAAEAAAABAAAAAAAAAAAAAAAAAAABAQAAAAEAAAEAAAAAAQAAAQAAAAEAAAAAAQAAAAAAAAAAAAAAAAAAAQEBAQAAAQEAAAAAAQAAAQEBAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA".Split('|').Select(x=>Convert.FromBase64String(x)).ToArray();
 [ThreadStatic] static Bitmap cached;[ThreadStatic] static byte[] green;static double Similar(Bitmap b,int x,int y,int k){if(cached!=b){cached=b;green=new byte[b.Width*b.Height];var bd=b.LockBits(new Rectangle(0,0,b.Width,b.Height),System.Drawing.Imaging.ImageLockMode.ReadOnly,System.Drawing.Imaging.PixelFormat.Format32bppArgb);var buf=new byte[bd.Stride*b.Height];System.Runtime.InteropServices.Marshal.Copy(bd.Scan0,buf,0,buf.Length);b.UnlockBits(bd);for(int l=0;l<green.Length;l++)green[l]=buf[l*4+1];}int stride=b.Width;
 var m=masks[k];int width=m.Length/16;
 if(x<0||y<0||x+width>b.Width||y+16>b.Height)return 0;
 int n=0,v=0;
 for(int j=0;j<16;j++)for(int i=0;i<width;i++){
 int px=green[(y+j)*stride+x+i];bool bit=k==0?px>130:px<148;
 bool want=m[j*width+i]>0;if(bit||want)n++;if(bit&&want)v++;}
 return v/(double)Math.Max(n,1);}
 static Point FindLabel(Bitmap b){
 if(b==null)return Point.Empty;
 if(b.Width==410&&b.Height>340&&Similar(b,108,315,0)>.62)return new Point(108,323);for(int y=180;y<b.Height-16;y++)for(int x=70;x<Math.Min(132,b.Width-98);x++){
 if(b.GetPixel(x+3,y+7).G<90&&b.GetPixel(x+4,y+7).G<90&&b.GetPixel(x+2,y+7).G<90)continue;
 if(Similar(b,x,y,0)>.62)return new Point(x,y+8);}
 return Point.Empty;}
 static int Recognize(Bitmap b,int y){
 double max=0;int idx=-1;
 for(int x=4;x<24;x++)for(int dy=-3;dy<=3;dy++)for(int k=1;k<=11;k++){
 double score=Similar(b,x,y+dy-8,k);
 if(score>max){max=score;idx=k-1;}}
 return max>.70?idx:-1;}
 static Dictionary<int,int> Rows(Bitmap b){
 var rows=new Dictionary<int,int>();if(b==null||b.Width<200||b.Width>340)return rows;
 int from=0;for(int y=5;y<b.Height-3;y++){
 bool ink=false;
 if(b.GetPixel(6,y).G>190)for(int x=10;x<40;x++)if(b.GetPixel(x,y).G<140){ink=true;break;}
 if(ink&&from==0)from=y;if(!ink&&from!=0){if(y-from>=7&&y-from<=16){int mid=(from+y)/2,k=Recognize(b,mid);if(k>=0)rows[k]=mid;}from=0;}}
 return rows;}
 static string sizes="";static IntPtr Popup(int pid){sizes="";
 IntPtr found=IntPtr.Zero;EnumWindows((w,l)=>{int id;GetWindowThreadProcessId(w,out id);Rectangle r;
 if(id==pid&&IsWindowVisible(w)&&GetClientRect(w,out r))sizes+=r.Width+"x"+r.Height+" ";if(id==pid&&IsWindowVisible(w)&&GetClientRect(w,out r)&&r.Width>=220&&r.Width<335&&r.Height>=140&&r.Height<=310){found=w;return false;}return true;},IntPtr.Zero);return found;}
 public static bool Select(string name){
 int target=Array.IndexOf(Names,name);if(target<0)return false;
 try{var proc=Process.GetProcessesByName("Windscribe").FirstOrDefault(p=>p.MainWindowHandle!=IntPtr.Zero&&String.Equals(p.MainModule.FileName,Path.Combine(Path.GetDirectoryName(cli),"Windscribe.exe"),StringComparison.OrdinalIgnoreCase));
 if(proc==null){note="no app";return false;}var main=proc.MainWindowHandle;
 IntPtr pop=Popup(proc.Id);if(pop==IntPtr.Zero){
  using(var home=Capture(main)){
 if(home!=null&&home.Width==410&&home.Height>=330&&home.Height<=440){
 int strips=0;for(int yy=75;yy<92;yy++)if(home.GetPixel(57,yy).G>70&&home.GetPixel(65,yy).G>70)strips++;
 if(strips>=3&&strips<=10){Tap(main,61,83);Delay(350);}}}
 using(var b=Capture(main)){var anchor=FindLabel(b);if(anchor.IsEmpty){note="no label "+(b==null?"null":b.Size.ToString());return false;}Tap(main,anchor.X+233,anchor.Y);}
 pop=Popup(proc.Id);}
 for(int pass=0;pass<12&&pop!=IntPtr.Zero;pass++){
 using(var b=Capture(pop)){var rows=Rows(b);note+=" ["+string.Join(",",rows.Keys)+"]";
 if(rows.Count<2)return false;
 if(rows.ContainsKey(target)){Tap(pop,90,rows[target]);note+=" clicked "+name[0];return Popup(proc.Id)==IntPtr.Zero;}
 var pt=new Point(80,100);ClientToScreen(pop,ref pt);
 int delta=target<rows.Keys.Min()?360:-360;
 PostMessage(pop,522,new IntPtr(delta<<16),new IntPtr((pt.Y<<16)|(pt.X&65535)));Delay(300);}
 pop=Popup(proc.Id);}
 if(pop==IntPtr.Zero)note="no menu "+sizes;return false;
 }catch(Exception e){note=e.GetType().Name;return false;}}
 }





 Button resume,internet;
 Label elapsed;
 Stopwatch session=new Stopwatch();
 bool resuming;bool scanningNow;
 string checkpoint=Path.Combine(dir,"queue6.txt");
 long previousSeconds;
 string filterProtocol="";
 void ClockText(){long seconds=previousSeconds+(long)session.Elapsed.TotalSeconds;elapsed.Text=string.Format("زمان اسکن   {0:00}:{1:00}:{2:00}",seconds/3600,seconds/60%60,seconds%60);}
 void SaveNext(int index){
 if(testing)return;
 Directory.CreateDirectory(dir);
 string tmp=checkpoint+".tmp";
 File.WriteAllLines(tmp,new[]{index.ToString(),(previousSeconds+(long)session.Elapsed.TotalSeconds).ToString(),string.Join("|",scanCountries),tweaks.Checked.ToString(),full.Checked.ToString(),firstGood.Checked.ToString(),string.Join("|",scanNames),string.Join("|",scanModes),legacyOrder?"legacy":"rounds",string.Join("|",presets),activeStrategy.ToString(),string.Join(",",swaps),string.Join(";",extra),queueSeed.ToString()});
 if(File.Exists(checkpoint))File.Replace(tmp,checkpoint,null);else File.Move(tmp,checkpoint);}
 string[] scanCountries={},scanNames={},scanModes={};
 int resumeIndex;
 void StartScan(bool again){
 if(running){if(scanningNow)Work(Sweep,true);return;}
 if(!testing&&!PickNetwork())return;savedPresets=new string[0];activeStrategy=strategy;legacyOrder=strategy!=4;swaps.Clear();extra.Clear();queueSeed=0;resuming=again;resumeIndex=0;
 if(again)try{
 var a=File.ReadAllLines(checkpoint);queueSeed=a.Length>13?int.Parse(a[13]):0;activeStrategy=a.Length>10?int.Parse(a[10]):0;if(a.Length>11&&a[11]!="")swaps=a[11].Split(',').Select(int.Parse).ToList();if(a.Length>12&&a[12]!="")extra=a[12].Split(';').ToList();legacyOrder=a.Length<9||a[8]!="rounds";resumeIndex=int.Parse(a[0]);previousSeconds=long.Parse(a[1]);
 scanCountries=a[2].Split(new[]{'|'},StringSplitOptions.RemoveEmptyEntries);
 tweaks.Checked=bool.Parse(a[3]);full.Checked=bool.Parse(a[4]);firstGood.Checked=bool.Parse(a[5]);
 scanNames=a[6].Split('|');scanModes=a[7].Split('|');if(a.Length>9&&a[9]!="")savedPresets=a[9].Split('|');
 if(!scanNames.All(Valid)||!scanModes.All(x=>Regex.IsMatch(x,@"^(udp|tcp|wireguard|stealth|ikev2|wstunnel):[0-9]{1,5}$")))throw new Exception();
 }catch{Notice("فهرست قبلی قابل خواندن نیست. اسکن جدید را انتخاب کنید.",Text);return;}
 Work(Sweep,true);}
 void ScanButtons(){
 bool can=!testing&&File.Exists(checkpoint);
 resume.Visible=can&&!running;internet.Visible=!can||running;
 if(!running)scan.Text=can?"شروع اسکن جدید":"شروع اسکن";
 scan.ForeColor=resume.ForeColor=priority.ForeColor=choose.ForeColor=Color.White;}
 static string LogLocation(string route,long mark){
 try{using(var f=new FileStream(LogFile(),FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
 if(f.Length<mark)mark=0;f.Position=Math.Max(mark,f.Length-262144);
 string text=new StreamReader(f).ReadToEnd().Replace("\\\"","'");
 var matches=Regex.Matches(text,@"Connecting to '([^']{1,100})'");
 if(matches.Count==0)return "";
 var raw=matches[matches.Count-1].Groups[1].Value;
 if(!raw.StartsWith(CityPart(route.Split('|')[0])+" - ",StringComparison.OrdinalIgnoreCase))return "";
 return ServerLabel("Connect state: Connected: "+raw);}}
 catch{return "";}}
 static AutomationElement FindCombo(string text){
 foreach(var proc in Process.GetProcessesByName("Windscribe")){
 if(proc.MainWindowHandle==IntPtr.Zero)continue;
 var root=AutomationElement.FromHandle(proc.MainWindowHandle);
 var box=root.FindFirst(TreeScope.Descendants,new AndCondition(new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.ComboBox),new PropertyCondition(AutomationElement.NameProperty,text)));
 if(box!=null)return box;}
 return null;}
 static string[] Options(string label,string wanted){
 var box=FindCombo(label);if(box==null)return new string[0];
 var expand=(ExpandCollapsePattern)box.GetCurrentPattern(ExpandCollapsePattern.Pattern);
 expand.Expand();System.Threading.Thread.Sleep(180);
 try{
 var items=box.FindAll(TreeScope.Descendants,new PropertyCondition(AutomationElement.ControlTypeProperty,ControlType.ListItem)).Cast<AutomationElement>().ToArray();
 if(wanted==null)return items.Select(i=>i.Current.Name).Where(x=>!String.IsNullOrWhiteSpace(x)).Distinct().ToArray();
 var selected=items.Single(i=>i.Current.Name==wanted);
 if(Remaining()<1000)throw new TimeoutException();
 var pattern=(SelectionItemPattern)selected.GetCurrentPattern(SelectionItemPattern.Pattern);
 pattern.Select();System.Threading.Thread.Sleep(250);
 if(!pattern.Current.IsSelected)throw new Exception("تنظیم تأیید نشد");return new[]{wanted};
 }finally{try{expand.Collapse();}catch{}}}
 static bool SelectConfig(string item){
 try{if(Options("Amnezia Config",item).Length==1)return true;}catch{}return PresetMenu.Select(item);}
 static string[] Setup(){
 try{if(Options("Protocol Tweaks","Enabled").Length==1)return Options("Amnezia Config",null);}catch{}
 return PresetMenu.Names;}
 string[] presets=new string[0];
 CheckBox tweaks;
 HashSet<string> countries=new HashSet<string>();
 CheckBox onlyGood,firstGood,full;
 ComboBox preference;Button choose;
 string lastSeen="",serverName="",lastRoute="";
 bool pauseRecovery;
 static string ServerLabel(string s){
 string fullName=Regex.Match(s,@"(?im)^\*?(?:Connect state:\s*Connected:\s*|Location:\s*)([^\r\n]+)").Groups[1].Value.Trim();
 var parts=Regex.Split(Regex.Replace(fullName,@"\s+\[.*$",""),@"\s+-\s+");
 string city=City(s);if(city.Contains(" • "))return city;string country=Country(city);
 if(city=="Atlanta"&&country=="US")country="US Central";
 return (country==""?"":country+" • ")+string.Join(" • ",parts);}
 static string Route(string s){
 if(State(s)!=1)return "";
 var m=Regex.Match(s,@"(?im)^Protocol:\s*(?:OpenVPN\s+)?(udp|tcp|stealth|wireguard|wstunnel|ikev2)\s*[: /-]\s*(\d{1,5})\b");
 return m.Success&&Valid(City(s))?City(s)+"|"+m.Groups[1].Value.ToLowerInvariant()+":"+m.Groups[2].Value:"";}
 bool Allowed(string city){return countries.Count==0||countries.Contains(Country(city));}
 static string LogFile(){return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Windscribe","Windscribe2","client.log");}
 static long LogLength(){try{return new FileInfo(LogFile()).Length;}catch{return 0;}}
 long since;
 static string Tweak(string path,string route,string label,long offset){
 try{
 using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
 if(offset>f.Length)offset=0;
 f.Position=Math.Max(offset,f.Length-3*1024*1024);
 var a=route.Split('~')[0].Split('|');string city=CityPart(a[0]);var mode=a[1].Split(':');
 string id=null,loc=null,preset=null,protocol=null,port=null;
 using(var reader=new StreamReader(f)){
 string line;
 while((line=reader.ReadLine())!=null){
 if(!line.Contains("conn_"))continue;
 line=line.Replace("\\\"","'");
 var group=Regex.Match(line,@"\bconn_\w+").Value;
 var start=Regex.Match(line,@"Connecting to '([^']+)'");
 if(start.Success){id=group;loc=start.Groups[1].Value;preset=protocol=port=null;continue;}
 if(id==null||group!=id)continue;
 if(line.Contains("Connection settings:")){
 protocol=Regex.Match(line,@"'protocolDesc':'([^']+)'").Groups[1].Value;
 port=Regex.Match(line,@"'port':(\d+)").Groups[1].Value;preset=null;}
 if(line.Contains("Using protocol tweaks, preset:")){
 var m=Regex.Match(line,@"preset: '([A-Za-z0-9 .()_-]{1,90})'");
 if(m.Success)preset=m.Groups[1].Value;}
 if(line.Contains("Added ")&&line.Contains("to OpenVPN config from preset:")){var m=Regex.Match(line,@"preset: '([A-Za-z0-9 .()_-]{1,90})'");if(m.Success)preset=m.Groups[1].Value;}
 }}
 if(loc==null||!String.Equals(loc.Split(new[]{" - "},StringSplitOptions.None)[0],city,StringComparison.OrdinalIgnoreCase)||!String.Equals(protocol,mode[0],StringComparison.OrdinalIgnoreCase)||port!=mode[1])return "";
 if(label!=""&&loc.Contains(" - ")&&!label.EndsWith(loc.Replace(" - "," • "),StringComparison.OrdinalIgnoreCase))return "";
 return preset??"";
 }}catch{return "";}}
  static string ReadTweak(string r,string label,long start){
 var path=LogFile();string value=Tweak(path,r,label,start);if(value!=""||start>0)return value;
 try{
 using(var f=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
 if(f.Length>2097152)return "";
 using(var reader=new StreamReader(f)){
 var text=reader.ReadToEnd();
 if(text.Contains("Connection settings:")||text.Contains("Using protocol tweaks, preset:")||text.Contains("Disconnected from VPN")||text.Contains("=== Started ==="))return "";
 }}
 var previous=Path.Combine(Path.GetDirectoryName(path),"client.1.log");
 return Tweak(previous,r,label,0);
 }catch{return "";}}
 string measuredSession="";
 bool assessing;
 async Task Assess(string s,bool duringScan=false){
 string r=Route(s),label=ServerLabel(s),id=r+label;
 if(r==""){if(State(s)==-1)measuredSession="";return;}
 if(assessing||(running&&!duringScan)||measuredSession==id)return;
 var row=table.Rows.Cast<DataGridViewRow>().FirstOrDefault(x=>x.Tag!=null&&x.Tag.ToString()==r&&Convert.ToString(x.Cells[6].Value)==label&&Convert.ToString(x.Cells[7].Value).StartsWith("موفق"));
 if(row==null){if(testing)Console.WriteLine("missing row "+r+" "+label+" "+table.Rows[0].Tag);return;}
 measuredSession=id;assessing=true;if(!testing&&row.Visible&&!running){table.FirstDisplayedScrollingRowIndex=row.Index;table.CurrentCell=row.Cells[6];row.Cells[9].Value=ReadTweak(r,label,0);if(row.Cells[9].Value.ToString()=="")row.Cells[9].Value="گزارش نشده";}
 try{
 Stage(row,"موفق • سنجش",true);
 var m=await Task.Run(()=>measure());
 if((running&&!duringScan)||IsDisposed){measuredSession="";return;}
 string check=await Cli("status");
 if(Route(check)!=r||ServerLabel(check)!=label){measuredSession="";return;}
 var ips=new[]{VpnIp(s),VpnIp(check)}.Where(x=>x!="").ToList();
 var sample=new[]{m[0],m[1],m[2],Stability(ips)};
 var previous=live;var prior=config;config="—";live=row;
 try{Row(r,"موفق",sample,true,label);if(!testing){if(row.Visible){table.FirstDisplayedScrollingRowIndex=row.Index;table.CurrentCell=row.Cells[6];}detail.Text=label+" / "+r.Split('|')[1]+"  •  "+row.Cells[9].Value+"  •  "+m[1].ToString("F2",CultureInfo.InvariantCulture)+" Mbps";}}finally{live=previous;config=prior;}
 }catch(Exception ex){if(testing)Console.WriteLine(ex.ToString());if(row.DataGridView!=null){row.Cells[2].Value="خطای تست";row.Cells[3].Value="ناموجود";row.Cells[8].Value="نمونه ناکافی";}}
 finally{assessing=false;if(row.DataGridView!=null&&Convert.ToString(row.Cells[7].Value)=="موفق • سنجش")Stage(row,"موفق • اتصال",false);}}
 static class Prompt{
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PrintWindow(IntPtr w,IntPtr dc,uint flags);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetClientRect(IntPtr w,out Rectangle rect);
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool PostMessage(IntPtr w,int msg,IntPtr wp,IntPtr lp);
 static readonly byte[] reference=Convert.FromBase64String("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgAAAAAAAAAAAAAAAAACAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAAAAAAAAAAAAAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgAAAAAAAAICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgAAAAACAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgAAAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAAACAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAAgICAgICAgICAgICAgAAAgICAgICAgICAgICAgICAgICAAAAAgICAgICAgIAAgICAgICAgICAgICAgICAgACAgICAgICAgICAgACAgICAgICAgICAgIAAgICAgICAgICAgICAgICAgICAgIAAgICAgICAgICAAICAgICAgICAgICAgICAgICAAICAgICAgICAgICAAICAgICAgICAgICAgIAAgIAAgACAgICAgACAAICAgICAgACAAIAAgACAAIAAgIAAgACAAIAAgIAAgACAAIAAgICAgICAgICAgIAAgICAgICAgICAgICAgICAgAAAAICAgICAAAAAgAAAgICAAICAgICAAAAAgACAgAAAAICAgACAgAAAAICAgACAgICAgICAgICAgACAgICAgICAgICAgIAAgICAAIAAgICAgIAAgACAgICAgIAAgICAgIAAgACAAICAgIAAgICAAICAgIAAgACAAICAgICAgICAgICAAACAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAAAICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgAAAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAAAAAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgAAAAAAAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgIAAAAAAAAAAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAAAAAAAAAAAAAAICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAgICAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQEBAAAAAAAAAAAAAAAAAAAAAAABAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAABAAAAAAEBAAEAAQAAAQEAAQEAAAEAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAEAAAAAAAEAAQABAAEAAAABAAEAAQAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQAAAAEAAQABAAEAAQABAAEAAAABAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAQEAAQEBAAEAAQAAAQEAAQEAAAEAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA");
 static double Similar(Bitmap b,int x,int y,int width,int h){
 int hit=0,total=0,k=0;
 for(int j=0;j<90;j+=2)for(int i=0;i<148;i+=2){
 var c=b.GetPixel(x+i*width/148,y+j*h/90);
 int v= c.G>150&&c.R<80?2:c.R>83?1:0;
 if(v!=0||reference[k]!=0){total++;if(reference[k]==v)hit++;}k++;}
 return (double)hit/Math.Max(1,total);}
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
 [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr w,ref Point point);
 public static Point Locate(Bitmap b){max=0;
 int w=b.Width,h=b.Height;
 if(w<245||h<200)return Point.Empty;
 foreach(double scale in new[]{1.0,1.25,1.5,1.75,2.0,0.875}){
 int width=(int)Math.Round(148*scale),height=(int)Math.Round(90*scale);
 if(width+10>=w||height>=h)continue;
 for(int y=h-1;y>Math.Max(0,h-(int)(140*scale));y--){
 Color c=b.GetPixel(w/2-(int)(54*scale),y);
 if(c.G<165||c.B<100||c.R>70)continue;
 int top=y-(int)(48*scale);
 for(int j=-4;j<=4;j++)for(int i=-3;i<=3;i++){
 int left=(w-width)/2+i,ty=top+j;
 if(ty<0||ty+height>h+1)continue;
 max=Math.Max(max,Similar(b,left,ty,width,height));if(max>.91){
 int x=w/2,cy=ty+(int)(78*scale),light=0;
 for(int yy=cy-(int)(6*scale);yy<Math.Min(h,cy+6*scale);yy++)for(int xx=x-(int)(22*scale);xx<x+22*scale;xx++){
 var p=b.GetPixel(xx,yy);if(p.R>100&&p.G>100&&p.B>100)light++;}
 if(light>=24)return new Point(x,cy);}}
 break;}}
 return Point.Empty;}
 static double max; public static string diagnostic="";
 public static bool Close(){
 try{foreach(var p in Process.GetProcessesByName("Windscribe")){
 IntPtr w=p.MainWindowHandle;
 if(w==IntPtr.Zero||!String.Equals(p.MainModule.FileName,Path.Combine(Path.GetDirectoryName(cli),"Windscribe.exe"),StringComparison.OrdinalIgnoreCase))continue;
 Rectangle rect;if(!GetClientRect(w,out rect)||rect.Width<245||rect.Width>1200||rect.Height<240||rect.Height>1800)continue;
 using(var b=new Bitmap(rect.Width,rect.Height)){
 using(var g=Graphics.FromImage(b)){var dc=g.GetHdc();try{PrintWindow(w,dc,3);}finally{g.ReleaseHdc(dc);}}
 Point pt=Locate(b);diagnostic=b.Width+"x"+b.Height;
 if(pt.IsEmpty&&GetForegroundWindow()==w){Point origin=new Point();if(ClientToScreen(w,ref origin)){
 using(var g=Graphics.FromImage(b))g.CopyFromScreen(origin,Point.Empty,b.Size);
 pt=Locate(b);diagnostic+=" visible";}}
 diagnostic+=" "+max.ToString("F2");if(pt.IsEmpty)continue;
 diagnostic+=" cancel "+pt.X+","+pt.Y;
 var pos=new IntPtr(pt.X|(pt.Y<<16));
 PostMessage(w,0x200,IntPtr.Zero,pos);PostMessage(w,0x201,new IntPtr(1),pos);PostMessage(w,0x202,IntPtr.Zero,pos);return true;}
 }}catch(Exception ex){diagnostic=ex.GetType().Name;}return false;}}

 volatile bool watching;
 async void WatchPrompts(){
 if(testing||watching)return;watching=true;
 try{while(running&&!stop&&!IsDisposed){await Task.Run(()=>Prompt.Close());await Task.Delay(650);}}
 catch{}finally{watching=false;}}
 Button priority;
 void Chip(CheckBox c){
 c.Appearance=Appearance.Button;c.FlatStyle=FlatStyle.Flat;c.FlatAppearance.BorderSize=0;c.TextAlign=ContentAlignment.MiddleCenter;c.Cursor=Cursors.Hand;Round(c,15);
 string label=c.Text;
 Action paint=()=>{c.BackColor=c.Checked?Color.FromArgb(216,246,236):Color.White;c.ForeColor=c.Checked?Color.FromArgb(0,91,67):ink;c.Text=(c.Checked?"✓  ":"○  ")+label;};
 c.CheckedChanged+=(o,e)=>paint();paint();}
 void Priorities(){
 using(var f=new Form{Text="WindSmart",Icon=Icon,ClientSize=new Size(398,455),StartPosition=FormStartPosition.CenterParent,BackColor=paper,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog}){
 L(f,16,12,352,48,"اولویت امتیازدهی",paper,ink,16);
 for(int i=0;i<8;i++){int j=i;bool chosen=j==preference.SelectedIndex;
 var b=B(f,16+(i%2)*184,62+i/2*60,176,(chosen?"✓   ":"")+preference.Items[j],chosen?mint:Color.White,()=>{preference.SelectedIndex=j;priority.Text="⌄   "+preference.Text;f.Close();});if(!chosen)b.ForeColor=ink;}
 FilterDialog(f);}}
 static string CliPath(){
 var roots=new[]{Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86),Environment.GetEnvironmentVariable("ProgramW6432")};
 foreach(var root in roots.Where(x=>!String.IsNullOrEmpty(x))){
 var p=Path.Combine(root,"Windscribe","windscribe-cli.exe");if(File.Exists(p))return p;}
 try{foreach(var p in Process.GetProcessesByName("Windscribe")){
 var found=Path.Combine(Path.GetDirectoryName(p.MainModule.FileName),"windscribe-cli.exe");if(File.Exists(found))return found;}}catch{}
 return Path.Combine(roots[0],"Windscribe","windscribe-cli.exe");}
 static bool CanTweak(string mode){return !mode.StartsWith("ikev2:");}
 static bool SamePreset(string a,string b){return !String.IsNullOrEmpty(a)&&!String.IsNullOrEmpty(b)&&String.Equals(a.Trim(),b.Trim(),StringComparison.OrdinalIgnoreCase);}
 string queryPort="";
 string originalPreset="";
 bool changedSetting;
 
 static string ServerNick(string location){
 if(string.IsNullOrWhiteSpace(location))return "";
 var parts=location.Split('•');return parts.Length>=3&&Valid(parts.Last().Trim())?parts.Last().Trim():"";}
 static string NickCommand(string route,string label){
 var nickname=ServerNick(label);
 return Command(nickname==""?route:nickname+"|"+route.Split('|')[1]);}
 string exactLabel="";
 static string LastPreset(){
 try{var file=LogFile();using(var f=new FileStream(file,FileMode.Open,FileAccess.Read,FileShare.ReadWrite|FileShare.Delete)){
 f.Position=Math.Max(0,f.Length-262144);
 var m=Regex.Matches(new StreamReader(f).ReadToEnd().Replace("\\\"","'"),@"Using protocol tweaks, preset: '([A-K] - [^'\r\n]+)'");
 if(m.Count>0)return m[m.Count-1].Groups[1].Value;}}
 catch{}return "";}
 static bool GoodPort(string x){ushort v;return x==""||(ushort.TryParse(x,out v)&&v!=0);}
 bool Pass(string r){return (filterProtocol==""||r.Contains("|"+filterProtocol+":"))&&(PortAllowed(r.Split('~')[0].Split(':').Last(),queryPort));}
 void FilterDialog(Form f){
 f.ClientSize=new Size(398,510);
 L(f,14,310,350,28,running?"فیلتر زندهٔ جدول":"پروتکل و پورت اسکن و جدول",paper,ink,10);
 var box=Add(f,new ComboBox(),138,350,232,34,"",Color.White,ink,11);box.DropDownStyle=ComboBoxStyle.DropDownList;box.Items.Add("همهٔ پروتکل‌ها");box.Items.AddRange(protocols);box.SelectedIndex=Array.IndexOf(protocols,filterProtocol)+1;
 var port=Add(f,new TextBox(),24,350,98,34,queryPort,Color.White,ink,11);port.MaxLength=120;port.TextAlign=HorizontalAlignment.Center;
 L(f,18,390,350,35,"چند پورت مانند 443,80 • خالی یعنی همه",paper,grayText,10);
 B(f,24,444,175,"اعمال",mint,()=>{
 var selected=PortTokens(port.Text);if(!selected.All(x=>GoodPort(x)&&knownPorts.Values.Any(v=>v.Split(',').Contains(x)))){port.BackColor=Color.MistyRose;return;}
 queryPort=string.Join(",",selected);filterProtocol=box.SelectedIndex==0?"":box.Text;Filter();f.Close();});
 B(f,215,444,155,"پاک کردن",ink,()=>{filterProtocol=queryPort="";Filter();f.Close();});f.ShowDialog(this);}
 static Color grayText=Color.FromArgb(72,81,104);
 void Pick(){
 using(var f=new Form{Text="WindSmart",Icon=Icon,ClientSize=new Size(500,548),StartPosition=FormStartPosition.CenterParent,BackColor=paper,MaximizeBox=false,FormBorderStyle=FormBorderStyle.FixedDialog}){
 var set=new HashSet<string>(countries);
 var caption=L(f,18,14,454,44,"انتخاب کشورها",paper,ink,16);
 var box=Add(f,new Panel(),22,68,456,44,"",Color.White,ink,10);Round(box,15);
 var query=Add(box,new TextBox(),14,9,302,28,"",Color.White,ink,12);query.BorderStyle=BorderStyle.None;
 L(box,316,5,121,32,"جست‌وجو",Color.White,Color.SlateGray,10);
 var panel=Add(f,new Panel(),20,126,460,332,"",paper,ink,10);panel.AutoScroll=true;
 Action summary=()=>caption.Text=set.Count==0?"همهٔ کشورها":set.Count+" کشور انتخاب شده";
 Action redraw=()=>{panel.SuspendLayout();while(panel.Controls.Count>0)panel.Controls[0].Dispose();int n=0;
 foreach(string name in (catalogSites.Length>0?catalogSites:official.Split('|')).Select(Country).Distinct().OrderBy(x=>x)){
 if(name.IndexOf(query.Text.Trim(),StringComparison.OrdinalIgnoreCase)<0)continue;
 string key=name;var c=Add(panel,new CheckBox(),n%2*220,n/2*49,212,41,key,Color.White,ink,10);c.Checked=set.Contains(key);Chip(c);
 c.CheckedChanged+=(o,e)=>{if(c.Checked)set.Add(key);else set.Remove(key);summary();};n++;}
 panel.ResumeLayout();summary();};
 query.TextChanged+=(o,e)=>redraw();redraw();
 B(f,22,480,218,"اعمال فیلتر",mint,()=>{countries=set;f.DialogResult=DialogResult.OK;});
 B(f,252,480,226,"انتخاب همه",ink,()=>{countries.Clear();f.DialogResult=DialogResult.OK;});
 if(f.ShowDialog(this)==DialogResult.OK){choose.Text=countries.Count==0?"⌄   همهٔ کشورها":countries.Count==1?countries.First():countries.Count+" کشور";Filter();}}}
 double Weigh(double[] m,string city){
 double normal=Score(m[0],m[1],(int)m[2],5);
 double delay=120/(120+m[0]),rate=m[1]/(8+m[1]),stable=m[2]/5,smooth=m.Length>4&&m[4]>=0?60/(60+m[4]):.35;switch(preference.SelectedIndex){case 4:return 42*delay+30*smooth+28*stable;case 5:return 45*rate+40*stable+15*smooth;case 6:return 55*delay+25*stable+20*rate;case 7:return 60*stable+30*delay+10*rate;
 case 1:return .25*normal+75*m[1]/(10+m[1]);
 case 2:return .25*normal+.75*Math.Max(0,Repeat(city));
 case 3:return .25*normal+15*m[2];
 default:return normal;}}
 bool VisibleResult(DataGridViewRow row){
 if(row.Tag==null)return true;
 return ContainsQuery(row)&&Pass(row.Tag.ToString())&&Allowed(row.Tag.ToString().Split('|')[0])&&(!onlyGood.Checked||Convert.ToString(row.Cells[7].Value).StartsWith("موفق"));}
 void Filter(){
 table.CurrentCell=null;table.SuspendLayout();
 try{
 foreach(DataGridViewRow row in table.Rows){
 row.Visible=VisibleResult(row);
 if(row.Cells[0].Tag is double[]){
 var m=(double[])row.Cells[0].Tag;string r=(string)row.Tag;
 double score=Math.Round(Weigh(m,r.Split('|')[0]),1);row.Cells[0].Value=score;
 if(rank.ContainsKey(r))rank[r]=score;}}
 if(!running&&table.Rows.Count>0)table.Sort(table.Columns[0],System.ComponentModel.ListSortDirection.Descending);
 Summary();
 }finally{table.ResumeLayout();table.Invalidate();}}
 Dictionary<string,string> bestLabels=new Dictionary<string,string>();void Summary(){if(loadingHistory)return;
 int successful=rank.Keys.Count(r=>Allowed(r.Split('|')[0])&&Pass(r));
 count.Text=successful+" مسیر موفق";var topRow=BestMeasured();best.Text=topRow!=null?Convert.ToString(topRow.Cells[6].Value)+" / "+topRow.Tag.ToString().Split('|')[1]:"—";}
 void Passive(string s){
 var r=Route(s);
 if(r==""){if(State(s)==-1){lastSeen=measuredSession="";Observe(s);if(!running&&title.Text=="اتصال فعال"){title.Text="اتصال قطع است";detail.Text="آخرین نتایج در جدول ذخیره شده‌اند";}}return;}
 Observe(s);string label=ServerLabel(s);
 if(lastSeen==r+label)return;
 lastSeen=r+label;lastRoute=r;serverName=label;
 if(live!=null&&live.Tag.ToString().Split('~')[0]==r){live.Cells[6].Value=label;return;}
 var existing=table.Rows.Cast<DataGridViewRow>().FirstOrDefault(row=>row!=live&&row.Tag!=null&&row.Tag.ToString().Split('~')[0]==r&&Convert.ToString(row.Cells[6].Value)==label&&Convert.ToString(row.Cells[7].Value).StartsWith("موفق"));
 if(existing!=null&&!rank.ContainsKey(r)){rank[r]=0.1;Summary();}if(existing==null){
 var temp=live;live=null;var preset=config;config="—";
 try{Row(r,"موفق • اتصال",null,true);}finally{live=temp;config=preset;}
 }
 if(!running){if(existing==null&&table.Rows.Count>0&&table.Rows[table.Rows.Count-1].Visible)table.FirstDisplayedScrollingRowIndex=table.Rows.Count-1;title.Text="اتصال فعال";detail.Text=label+" / "+r.Split('|')[1];}}
 void SetupFilters(){
 choose=B(this,822,309,170,"⌄   همهٔ کشورها",mint,Pick);
 preference=Add(this,new ComboBox(),604,317,205,36,"",Color.White,ink,11);
 preference.DropDownStyle=ComboBoxStyle.DropDownList;preference.RightToLeft=RightToLeft.Yes;
 preference.Items.AddRange(new[]{"اولویت متعادل","سرعت دانلود","تکرار آی‌پی","پایداری پاسخ","بازی","استریم","وب‌گردی","کم‌مصرف"});preference.SelectedIndex=0;preference.Visible=false;priority=B(this,607,309,204,"⌄   اولویت متعادل",ink,Priorities);
 onlyGood=Add(this,new CheckBox(),449,310,142,40,"فقط موفق‌ها",paper,ink,10);
 firstGood=Add(this,new CheckBox(),219,310,219,40,"توقف روی اولین موفقیت",paper,ink,10);
 full=Add(this,new CheckBox(),28,310,184,40,"اسکن کامل بدون سقف",paper,ink,10);
 foreach(var c in new[]{onlyGood,firstGood,full}){c.Height=44;c.Top=309;Chip(c);}
 onlyGood.CheckedChanged+=(o,e)=>Filter();preference.SelectedIndexChanged+=(o,e)=>Filter();}
 async Task ReleaseTest(string route){
 if(testing||stop||Remaining()<500)return;
 try{
 var s=await Cli("status");var actual=Route(s);
 if(Ultra&&actual!=""&&!MatchRoute(route,s)){stop=true;title.Text="مسیر دیگری فعال شد • اسکن متوقف شد";detail.Text="برای حفظ اتصال جدید، قطع خودکار انجام نشد";return;}if(actual!=""){lastSeen="";Passive(s);if(actual!=route){var target=table.Rows.Cast<DataGridViewRow>().FirstOrDefault(x=>x.Tag!=null&&x.Tag.ToString()==actual&&Convert.ToString(x.Cells[6].Value)==ServerLabel(s)&&Convert.ToString(x.Cells[7].Value)=="موفق • اتصال");if(target!=null&&!stop&&Remaining()>8000)await Assess(s,true);}route=actual;}
 if(actual==route||Regex.IsMatch(s,@"(?im)^Connect state: Connecting:")){
 await Cli("disconnect -n");
 for(int n=0;n<9&&!stop;n++){if(n>0)await Task.Delay(120);if(State(await Cli("status"))==-1){lastSeen="";sampledCity="";return;}}}
 }catch{}}
 async Task Sweep(){
 title.Text="آماده‌سازی فهرست";detail.Text="Windscribe CLI";
 await Catalog();if(stop)return;
 if(names.Count==0||modes.Count==0)throw new Exception("فهرست قابل خواندن نیست");
 if(resuming){names=scanNames.ToList();IndexSites(catalogSites.Concat(names));modes=scanModes.ToList();}else{names=names.Where(Allowed).ToList();if(filterProtocol!="")modes=modes.Where(x=>x.StartsWith(filterProtocol+":")).ToList();if(queryPort!="")modes=modes.Where(x=>PortAllowed(x.Split(':').Last(),queryPort)).OrderBy(x=>Array.IndexOf(queryPort.Split(','),x.Split(':').Last())).ToList();scanNames=names.ToArray();scanModes=modes.ToArray();scanCountries=countries.ToArray();}if(modes.Count==0)throw new Exception("پروتکلی برای اسکن انتخاب نشده است");if(names.Count==0)throw new Exception("کشوری با مسیر قابل آزمون انتخاب نشده است");if(!testing&&Notice(Source()+"\n"+names.Count+" لوکیشن • "+(full.Checked?"اسکن کامل ممکن است چند ساعت طول بکشد":"حداکثر پنج دقیقه")+"\n"+(firstGood.Checked?"توقف روی اولین اتصال موفق":"اتصال آزمایشی پس از هر تست قطع می‌شود. بازیابی خودکار در پایان خاموش خواهد شد")+"\nاتصال فعلی تغییر می‌کند و ممکن است اینترنت خارج از تونل عبور کند. اسکن جدید فهرست قبلی را پاک می‌کند. ادامهٔ اسکن آن را حفظ می‌کند. در صورت نمایش پیام سقف کلیدهای وایرگارد، قدیمی‌ترین کلید حساب به‌طور خودکار حذف می‌شود و ممکن است دستگاه دیگری قطع شود. هر آزمون سرعت حدود ۳۲ کیلوبایت داده دریافت می‌کند."+(tweaks.Checked?"\nپیش از شروع، صفحهٔ Anti-Censorship را در حالت Enabled باز بگذارید. برنامه تنظیم را برای آزمون‌ها تغییر می‌دهد. در صورت توقف، آخرین تنظیم باقی می‌ماند.":"")+"\nادامه می‌دهید؟",Text,MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes){stop=true;return;}
 if(!resuming)previousSeconds=0;session.Restart();changedSetting=false;originalPreset=tweaks.Checked&&!testing?LastPreset():"";WatchPrompts();budget.Reset();
 try{
 presets=testing&&tweaks.Checked?Enumerable.Range(1,11).Select(i=>"Test "+i).ToArray():!testing&&tweaks.Checked?await Task.Run(()=>Setup()):new string[0];
 if(resuming&&savedPresets.Length>0){if(!savedPresets.All(p=>presets.Contains(p)))throw new Exception("تنظیمات صف قبلی در ویندسکرایب پیدا نشد. اسکن جدید بسازید.");presets=savedPresets;}if(tweaks.Checked&&!testing){string current=await Cli("status");if(State(current)==1)await ReleaseTest(Route(current));}if(tweaks.Checked&&presets.Length==0){title.Text="کنترل تنظیمات در دسترس نیست";detail.Text="صفحه Anti-Censorship را بررسی کنید. برای اسکن عادی تیک تنظیمات را بردارید.";return;}
 var jobs=new List<Tuple<string,string>>();
 if(!legacyOrder&&!testing)jobs=RoundPlan(names,modes,presets);else{for(int i=0;i<names.Count*modes.Count;i++){
 string mode=modes[i%modes.Count],name=names[(i/modes.Count+i%modes.Count)%names.Count];
 if((testing?mode.StartsWith("wireguard:"):CanTweak(mode))&&presets.Length>0)continue;
 jobs.Add(Tuple.Create(name+"|"+mode,"—"));}
 if(presets.Length>0){
 var wg=modes.Where(x=>testing?x.StartsWith("wireguard:"):CanTweak(x)).OrderBy(x=>x.StartsWith("stealth:")?0:1).ToArray();
 if(wg.Length==0)throw new Exception("برای آزمون تنظیمات، پروتکلی غیر از IKEv2 انتخاب کنید");
 jobs.InsertRange(0,from name in names from mode in wg from preset in presets select Tuple.Create(name+"|"+mode,preset));}
 }if(activeStrategy>=5)jobs=jobs.Distinct().ToList();Schedule(jobs);foreach(string change in extra){var x=change.Split(',');SwapJobs(jobs,int.Parse(x[0]),int.Parse(x[1]));}string lastPresetApplied="";int start=resuming?resumeIndex:0;sessionFirst=start;if(start<0||start>=jobs.Count)start=0;if(!resuming||testing)ResetResults(false);SaveNext(start);bar.Maximum=jobs.Count;bar.Value=start;
 if(!testing){Directory.CreateDirectory(dir);pauseRecovery=false;runInfo=new RunMetrics();Listen80();}int review=-1;bool retryNeeded=false;
 for(int i=start;i<jobs.Count&&Remaining()>15000&&!stop;i++){
 try{var setupTimer=Stopwatch.StartNew();if(review!=i)Tune(jobs,i);var job=jobs[i];string r=job.Item1;config=job.Item2;
 title.Text=(activeStrategy>=5?(review==i?"بازآزمایی":Forecast.stages[Forecast.Stage(i)])+" • ":"")+"آزمون "+(i+1)+" از "+jobs.Count;if(i-sessionFirst>=3){var left=session.Elapsed.TotalSeconds/(i-sessionFirst)*(jobs.Count-i);title.Text+="   •   حدود "+(left>=3600?(left/3600).ToString("0.#")+" ساعت":Math.Ceiling(left/60)+" دقیقه");}detail.Text=Describe(r)+"    "+config;
 if(review!=i||live==null)BeginLive(r);else Stage(live,"بازآزمایی",true);await Task.Yield();if(stop)return;since=testing?0:LogLength();if(!testing&&config!="—"&&((legacyOrder&&activeStrategy==0)||lastPresetApplied!=config)&&!await Task.Run(()=>SelectConfig(config))){config="—";Row(r,"منو در دسترس نیست",null,true);title.Text="صفحهٔ Anti-Censorship را باز و Enabled را انتخاب کنید";detail.Text="با دکمهٔ ادامه، همین آزمون تکرار می‌شود";return;}
 if(stop)return;
 if(runInfo!=null&&config!="—"&&config==lastPresetApplied&&activeStrategy!=0)runInfo.saved++;lastPresetApplied=config;if(!testing&&config!="—")changedSetting=true;string result="تأیید نشد";double[] m=null;
 string initialIp9="",evidence="";long setupTime=setupTimer.ElapsedMilliseconds;var trial=Stopwatch.StartNew();long dial=0;try{Stage(live,"در حال اتصال",true);bool connected=await Connect(r);dial=trial.ElapsedMilliseconds;result=connected?"زمان ناکافی":failure;if(connected&&!stop&&Remaining()>7000){
 result="متصل؛ تست ناموفق";if(!testing&&activeStrategy>=5){evidence=Evidence80();initialIp9=observed.FirstOrDefault()??"";}var target=live;Stage(live,"متصل • سنجش",true);Action<int,int,double,double> report=(n,t,ms,v)=>BeginInvoke(new Action(()=>Sample(target,n,t,ms,v)));int bytes=preference.SelectedIndex==7?8192:activeStrategy==1?16384:32768;var sample=await Task.Run(()=>testing?measure():Bench(report,bytes,runInfo,Ultra));
 if(!stop){string s=await Cli("status");result=State(s)==-1?"قطع شد":"تأیید نشد";if(MatchRoute(r,s)){
 string ip=VpnIp(s);if(ip!="")observed.Add(ip);
 m=new[]{sample[0],sample[1],sample[2],Stability(observed),sample.Length>3?sample[3]:-1,(double)dial};result="موفق";}}}}
 catch(Exception){if(result=="متصل؛ تست ناموفق"){result="اتصال گزارش شد • سنجش کامل نشد";}else result="خطای اتصال";}if(result=="اتصال گزارش شد • سنجش کامل نشد")if(!testing&&!stop)try{var check=await Cli("status");if(MatchRoute(r,check)&&await Task.Run(online)&&MatchRoute(r,await Cli("status")))result="اینترنت تأیید شد • سرعت نامشخص";}catch{}
 if(stop)return;
 if((evidence!=""&&Evidence80()!=evidence)||(Ultra&&!testing&&m!=null&&((evidence==""&&initialIp9=="")||(initialIp9!=""&&observed.Count>1&&observed.Last()!=initialIp9)))){m=null;result="تأیید نشد";}string actualLabel=testing?"":LogLocation(r,since);bool validPreset=config=="—"||testing||SamePreset(config,ReadTweak(r,actualLabel,since));if(!validPreset){lastPresetApplied="";m=null;result="تنظیم تأیید نشد";} bool pending=m==null&&(result=="تأیید نشد"||result=="مهلت اتصال تمام شد"||Ultra&&result=="مهلت تمام شد"||result=="تنظیم تأیید نشد"||result.StartsWith("اتصال گزارش شد"));
 if(runInfo!=null)runInfo.Trial(setupTime,dial,m!=null||result.StartsWith("اینترنت تأیید شد"),pending);
 if(!testing&&activeStrategy>=5&&pending&&review!=i&&!stop){
  review=i;runInfo.retry++;lastPresetApplied="";
  if(live!=null)Stage(live,"نامشخص • بازآزمایی",true);
  retryNeeded=true;
 }
 if(!testing&&perf!=null&&!pending&&!result.StartsWith("اتصال گزارش شد")&&!result.StartsWith("اینترنت تأیید شد")&&result!="تنظیم تأیید نشد")try{var key=JobKey(job);perf.Record(key,dial,m,result);if(activeStrategy==2||activeStrategy>=5)perf.Learn(key,0,m!=null,dial,m==null?0:Weigh(m,r.Split('|')[0]));}catch{Health("ثبت آمار انجام نشد",true);}if(!retryNeeded){if(Ultra&&!testing){lastMode9=m==null?"":Insights72.Mode(r)+"~"+config;if(Healthy9(m))try{SaveHealthy9(JobKey(job));}catch{}else if(m!=null)result="موفق • کیفیت پایین";}if(review==i&&m!=null){runInfo.rescued++;result="موفق پس از بازآزمایی";}else if(review==i&&pending)result="نامشخص پس از بازآزمایی";Row(r,result,m,true,actualLabel);bar.Value++;if(i+1==jobs.Count){if(!testing&&File.Exists(checkpoint))File.Delete(checkpoint);}else SaveNext(i+1);if(firstGood.Checked&&(m!=null||validPreset&&result.StartsWith("اینترنت تأیید شد"))){pauseRecovery=false;title.Text="اولین مسیر موفق متصل ماند";detail.Text=Describe(r);return;}
 }if(!testing){pauseRecovery=true;await ReleaseTest(r);if(stop&&Ultra)return;if(retryNeeded){retryNeeded=false;i--;continue;}}}catch(Exception ex){retryNeeded=false;if(live!=null){Stage(live,"خطای آزمون",false);live.Cells[0].Value=0d;live.Cells[7].ToolTipText=ex.Message;live=null;}bar.Value=Math.Min(bar.Maximum,i+1);}
 }
 if(stop)return;
 table.Sort(table.Columns[0],System.ComponentModel.ListSortDirection.Descending);
 bool reverted=true;if(!testing&&changedSetting&&bar.Value==jobs.Count&&PresetMenu.Names.Contains(originalPreset)){reverted=await Task.Run(()=>SelectConfig(originalPreset));}if(!testing&&bar.Value==jobs.Count&&File.Exists(checkpoint))File.Delete(checkpoint);title.Text=bar.Value==jobs.Count?"اسکن کامل شد":"پایان نوبت اسکن"; detail.Text=bar.Value+" آزمون انجام شد   •   "+(jobs.Count-bar.Value)+" باقی‌مانده در این نوبت"+(reverted?"":" • بازگردانی تنظیم را بررسی کنید");
 }finally{Finish80();if(live!=null){Stage(live,stop?"متوقف شد":"ناتمام",false);live=null;}session.Stop();if(!testing&&stop&&bar.Value<bar.Maximum&&File.Exists(checkpoint))SaveNext(bar.Value);ClockText();budget.Reset();config="—";}}
 async void Work(Func<Task> job,bool scanning){
 if(monitoring){if(running)return;running=true;try{while(monitoring&&!IsDisposed)await Task.Delay(100);}finally{running=false;}if(IsDisposed)return;}if(running){if(scanning){stop=true;title.Text="در حال توقف پس از عملیات جاری";}return;}
 CancelPending();running=true;scanningNow=scanning;firstGood.Enabled=full.Enabled=false;resume.Visible=false;internet.Visible=true;if(recover.Checked)Health("پایش پس از پایان عملیات ادامه می‌یابد");stop=false;scan.Enabled=true;scan.BackColor=scanning?Color.FromArgb(179,22,58):ink;scan.ForeColor=Color.White;scan.Text=scanning?"■   توقف اسکن":"در حال بررسی…";tweaks.Enabled=false;recover.Enabled=false;
 try{await job();if(stop)title.Text="اسکن متوقف شد";}
 catch(Exception ex){title.Text="عملیات کامل نشد";detail.Text=ex.Message;if(!testing&&job.Method.Name!="Monitor")Notice("لطفاً وضعیت برنامه و اتصال اینترنت را بررسی کنید."+Environment.NewLine+ex.Message,Text,MessageBoxButtons.OK,MessageBoxIcon.Error);}
 finally{running=false;scanningNow=false;priority.Enabled=choose.Enabled=preference.Enabled=firstGood.Enabled=full.Enabled=onlyGood.Enabled=true;if(pauseRecovery){if(recover.Checked){recover.Checked=false;Health("پایان اسکن • بازیابی متوقف شد",true);}pauseRecovery=false;}if(recover.Checked){RecoveryReset();Health("پایش فعال");}tweaks.Enabled=true;scan.Enabled=true;scan.BackColor=mint;scan.Text="شروع اسکن سریع";recover.Enabled=true;ScanButtons();}}
 Label health;
 bool monitoring,asking;
 static bool Persian(string s){return Regex.IsMatch(s,@"[\u0600-\u06ff]");}
 static void Align(Label c){
 bool rtl=Persian(c.Text);
 c.RightToLeft=rtl?RightToLeft.Yes:RightToLeft.No;
 c.TextAlign=ContentAlignment.MiddleLeft;
 c.AutoEllipsis=true;c.UseMnemonic=false;}
 DialogResult Notice(string message,string caption,MessageBoxButtons buttons=MessageBoxButtons.OK,MessageBoxIcon icon=MessageBoxIcon.None,MessageBoxDefaultButton def=MessageBoxDefaultButton.Button2){
 bool ask=buttons==MessageBoxButtons.YesNo,err=icon==MessageBoxIcon.Error;
 Color accent=err?Color.FromArgb(179,22,58):mint;
 using(var f=new Form{Icon=Icon,Text="WindSmart",ClientSize=new Size(530,310),StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=Color.White,ShowInTaskbar=false}){
 var badge=L(f,456,24,46,46,err?"!":ask?"?":"i",err?Color.MistyRose:Color.Lavender,accent,20);badge.TextAlign=ContentAlignment.MiddleCenter;Round(badge,23);
 var heading=L(f,26,20,416,54,err?"عملیات کامل نشد":ask?"تأیید عملیات":"گزارش ارتباط",Color.White,ink,17);Align(heading);
 var panel=Add(f,new Panel(),24,88,482,135,"",paper,ink,10);panel.AutoScroll=true;
 int y=12;
 foreach(var line in message.Split('\n')){
 string t=line.Trim();if(t=="")continue;
 var l=L(panel,16,y,432,32,t,paper,ink,11);Align(l);
 l.Height=Math.Max(30,TextRenderer.MeasureText(t,l.Font,new Size(425,0),TextFormatFlags.WordBreak|TextFormatFlags.NoPrefix).Height+10);
 y+=l.Height+2;}
 panel.Height=Math.Min(280,Math.Max(92,y+12));int bottom=panel.Bottom+20;
 f.ClientSize=new Size(530,bottom+68);
 var ok=B(f,24,bottom,155,ask?"ادامه":"متوجه شدم",accent,()=>f.DialogResult=ask?DialogResult.Yes:DialogResult.OK);
 if(ask){var cancel=B(f,350,bottom,156,"انصراف",ink,()=>f.DialogResult=DialogResult.No);f.AcceptButton=cancel;f.CancelButton=cancel;f.ActiveControl=cancel;}
 else{f.AcceptButton=ok;f.CancelButton=ok;}
 if(testing)f.Shown+=(o,e)=>{using(var b=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(b,new Rectangle(0,0,f.Width,f.Height));b.Save("work/dialog43.png");}f.Close();};
 return f.ShowDialog(this);}}
 void Health(string s,bool warning=false){
 if(health.Text!=s)health.Text=s;hints.SetToolTip(health,s);health.ForeColor=warning?Color.FromArgb(138,85,8):Color.FromArgb(0,102,79);}
 async void Poll(){
 if(running||monitoring||asking||!Enabled||!Process.GetProcessesByName("Windscribe").Any(x=>x.SessionId==Process.GetCurrentProcess().SessionId))return;
 monitoring=true;
 try{if(recover.Checked&&!pauseRecovery)await Monitor();else{var statusNow=await Cli("status");if(!running&&!IsDisposed){Passive(statusNow);await Assess(statusNow);}}}catch(Exception){lost=0;confirmations=0;if(pendingRecovery&&DateTime.UtcNow>=verifyUntil)Rejected("زمان تأیید تمام شد");if(recover.Checked)Health("پاسخی از ویندسکرایب نرسید؛ تلاش دوباره",true);}
 finally{monitoring=false;}}
 static Dictionary<string,string> regions="Adelaide=Australia;Alberta=Canada;Amsterdam=Netherlands;Arizona=US;Ashdod=Israel;Asuncion=Paraguay;Athens=Greece;Atlanta=US;Auckland=New Zealand;Bangkok=Thailand;Barcelona=Spain;Belgrade=Serbia;Bend=US;Berlin=Germany;Bogota=Colombia;Boston=US;Bratislava=Slovakia;Brisbane=Australia;British Columbia=Canada;Brussels=Belgium;Budapest=Hungary;Buenos Aires=Argentina;Buffalo=US;Calgary=Canada;California=US;Charlotte=US;Chicago=US;Chisinau=Moldova;Cleveland=US;Colorado=US;Copenhagen=Denmark;Dallas=US;Denver=US;Detroit=US;Dubai=UAE;Dublin=Ireland;Edinburgh=UK;Florida=US;Frankfurt=Germany;Gdansk=Poland;Guatemala City=Guatemala;Halifax=Canada;Hanoi=Vietnam;Hawaii=US;Helsinki=Finland;Honolulu=US;Illinois=US;Indiana=US;Istanbul=Turkey;Jakarta=Indonesia;Johannesburg=South Africa;Kansas City=US;Kuala Lumpur=Malaysia;Kyiv=Ukraine;Las Vegas=US;Lima=Peru;Limassol=Cyprus;Lisbon=Portugal;Ljubljana=Slovenia;London=UK;Los Angeles=US;Madrid=Spain;Manila=Philippines;Marseille=France;Massachusetts=US;Melbourne=Australia;Miami=US;Michigan=US;Milan=Italy;Missouri=US;Montreal=Canada;Moscow=Russia;Mumbai=India;Nairobi=Kenya;Nevada=US;New Delhi=India;New Jersey=US;New York=US;Nicosia=Cyprus;North Carolina=US;Nova Scotia=Canada;Novi Travnik=Bosnia;Ohio=US;Ontario=Canada;Oregon=US;Orlando=US;Palermo=Italy;Panama City=Panama;Paris=France;Pennsylvania=US;Perth=Australia;Philadelphia=US;Phoenix=US;Prague=Czech Republic;Quebec=Canada;Queretaro=Mexico;Quito=Ecuador;Reykjavik=Iceland;Riga=Latvia;Saint Petersburg=Russia;Salt Lake City=US;San Francisco=US;San Jose=US;San Salvador=El Salvador;Santa Clara=US;Santiago=Chile;Sarajevo=Bosnia;Seattle=US;Skopje=North Macedonia;Sofia=Bulgaria;South Bend=US;Stockholm=Sweden;Sydney=Australia;Taipei=Taiwan;Tallinn=Estonia;Tbilisi=Georgia;Texas=US;Tirana=Albania;Tokyo=Japan;Toronto=Canada;Utah=US;Vancouver=Canada;Vienna=Austria;Warsaw=Poland;Washington DC=US;Zagreb=Croatia;Zurich=Switzerland".Split(';').Select(x=>x.Split('=')).ToDictionary(x=>x[0],x=>x[1],StringComparer.OrdinalIgnoreCase);
 static string Country(string city){if(city.Contains(" • "))return city.Split('•')[0].Trim();string c;return regions.TryGetValue(city,out c)?c:"";}

 string activeCity="",sampledCity="";
 Dictionary<string,List<string>> visits=new Dictionary<string,List<string>>(StringComparer.OrdinalIgnoreCase);
 string visitPath=Path.Combine(dir,"visits.bin");
 void ReadVisits(){
 try{if(!File.Exists(visitPath))return;
 var bytes=System.Security.Cryptography.ProtectedData.Unprotect(File.ReadAllBytes(visitPath),null,System.Security.Cryptography.DataProtectionScope.CurrentUser);
 foreach(string line in System.Text.Encoding.UTF8.GetString(bytes).Split('\n')){
 var fields=line.Split('|');if(fields.Length>1)visits[fields[0]]=fields.Skip(1).Take(5).ToList();}}catch{}}
 void Observe(string s){
 if(State(s)==-1){sampledCity="";return;}
 if(State(s)!=1)return;
 var city=City(s);if(!Valid(city))return;
 activeCity=city;var ip=VpnIp(s);
 if(sampledCity==city)return;
 sampledCity="";
 if(ip=="")return;
 sampledCity=city;
 List<string> list;if(!visits.TryGetValue(city,out list))visits[city]=list=new List<string>();
 list.Add(ip);while(list.Count>(Ultra?25:5))list.RemoveAt(0);
 if(testing)return;
 try{Directory.CreateDirectory(dir);
 string data=string.Join("\n",visits.Select(k=>k.Key+"|"+string.Join("|",k.Value)));
 File.WriteAllBytes(visitPath,System.Security.Cryptography.ProtectedData.Protect(System.Text.Encoding.UTF8.GetBytes(data),null,System.Security.Cryptography.DataProtectionScope.CurrentUser));}catch{}}
 double Repeat(string city){
 List<string> l;if(!visits.TryGetValue(city,out l)||l.Count<2)return -1;
 return 100.0*l.Skip(1).Where((v,i)=>v==l[i]).Count()/(l.Count-1);}
 static string Nation(string c){return c.StartsWith("US " )?"US":c.StartsWith("Canada ")?"Canada":c;}
 readonly Dictionary<string,DateTime> cooled=new Dictionary<string,DateTime>(StringComparer.OrdinalIgnoreCase);
 string pendingTarget="",previousGood="",pendingOrigin="",verifiedRoute="";long recoveryMark;
 DateTime verifyUntil,retryOrigin;
 int confirmations;
 bool pendingRecovery;
 bool GuardActive(){return recover.Checked&&!running&&!IsDisposed&&(testing||Enabled)&&!asking&&!pauseRecovery;}
 void CancelPending(){pendingRecovery=false;pendingTarget="";pendingOrigin="";verifiedRoute="";confirmations=0;}
 void RecoveryReset(){CancelPending();cooled.Clear();checkedCity=qualityRoute=previousGood=verifiedRoute="";attempt=bad=lost=lowQuality=0;nextProbe=retry=movedAt=retryOrigin=DateTime.MinValue;}
 bool Available(string r){DateTime when;return (!cooled.TryGetValue(r,out when)||when<=DateTime.UtcNow)&&(!cooled.TryGetValue(BaseRoute(r),out when)||when<=DateTime.UtcNow);}
 static string BaseRoute(string r){return r.Split('~')[0];}
 List<string> Choices(){
 string home=Nation(Country(activeCity));
 return Ranked().Where(x=>rank[x]>0&&Available(x)).OrderBy(r=>{var city=r.Split('|')[0];
 if(city.Equals(activeCity,StringComparison.OrdinalIgnoreCase))return 3;
 if(home!=""&&Nation(Country(city))==home)return 0;
 return Repeat(city)==100?1:2;})
 .ThenByDescending(r=>rank[r]).ThenByDescending(r=>Repeat(r.Split('|')[0])).ToList();}
 static bool Probe(string url,int expected){
 try{var req=(HttpWebRequest)WebRequest.Create(url);req.Timeout=req.ReadWriteTimeout=1450;req.AllowAutoRedirect=false;req.KeepAlive=false;req.Proxy=null;req.CachePolicy=new System.Net.Cache.RequestCachePolicy(System.Net.Cache.RequestCacheLevel.NoCacheNoStore);
 using(var response=(HttpWebResponse)req.GetResponse()){
 if((int)response.StatusCode!=expected)return false;
 if(expected==204)return true;
 using(var st=response.GetResponseStream())return st.ReadByte()>=0&&st.ReadByte()==-1;}}catch{return false;}}
 Func<bool> online=()=>Probe("https://speed.cloudflare.com/__down?bytes=1&id="+Guid.NewGuid(),200)||Probe("https://www.gstatic.com/generate_204",204);
 DateTime nextProbe,qualityAt,movedAt;int bad,lowQuality;double baseRate;string checkedCity="",qualityRoute="";
 void Rejected(string reason){if(!testing)failed80++;
 if(pendingTarget!=""){cooled[pendingTarget]=DateTime.UtcNow.AddSeconds(90);retryOrigin=DateTime.UtcNow.AddSeconds(Math.Min(30,4+4*attempt));}else retry=DateTime.UtcNow.AddSeconds(Math.Min(30,4*Math.Max(1,attempt)));
 if(pendingTarget!="")retry=DateTime.UtcNow.AddSeconds(Math.Min(12,attempt/3*2));CancelPending();lost=1;bad=2;nextProbe=DateTime.MinValue;
 Health(reason+" • بررسی مسیر بعدی",true);}
 async Task ConfirmPending(string s){
 var actual=Route(s);
 if(State(s)==1&&actual!=""){if(verifiedRoute!=actual){verifiedRoute=actual;confirmations=0;}
 if(pendingTarget!=""&&!MatchRoute(BaseRoute(pendingTarget),s)){
 if(actual==pendingOrigin&&DateTime.UtcNow<verifyUntil)return;
 CancelPending();lost=bad=lowQuality=0;nextProbe=DateTime.MinValue;
 Health("مسیر عوض شد • بررسی اتصال فعلی",true);return;}
 var label=ServerLabel(s);
 bool ok=await Task.Run(online);if(!GuardActive())return;
 var final=await Cli("status");if(!GuardActive())return;
 if(Route(final)!=actual||ServerLabel(final)!=label){confirmations=0;return;}
 if(!ok){confirmations=0;if(DateTime.UtcNow>=verifyUntil)Rejected("اینترنت تأیید نشد");return;}
  if(pendingTarget.Contains("~")&&!testing){
 var expected=pendingTarget.Split('~')[1];
 var applied=ReadTweak(actual,label,recoveryMark);
 if(!SamePreset(expected,applied)){
 if(DateTime.UtcNow<verifyUntil)return;
 CancelPending();Health("اینترنت وصل است • تنظیم تکمیلی تأیید نشد",true);nextProbe=DateTime.UtcNow.AddSeconds(6);return;}}
 if(++confirmations<2){Health("اینترنت پاسخ داد • تأیید دوباره");return;}
 previousGood=pendingTarget==""?actual:pendingTarget;
 CancelPending();Observe(final);Passive(final);attempt=lost=bad=lowQuality=0;
 movedAt=DateTime.UtcNow.AddSeconds(Ultra?100:45);nextProbe=DateTime.UtcNow.AddSeconds(6);retry=DateTime.MinValue;
 if(!testing)recovered80++;LogEvent("بازیابی تأیید شد");onlineSince=DateTime.UtcNow;Health("بازیابی تأیید شد • "+label);return;}
 if(DateTime.UtcNow>=verifyUntil){Rejected("مهلت تأیید تمام شد");return;}
 confirmations=0;Health("در حال تأیید مسیر و اینترنت…");}
 async Task Monitor(){
 var s=await Cli("status");if(!GuardActive())return;
 if(pendingRecovery){await ConfirmPending(s);return;}
 int state=State(s);string route=Route(s);
 if(!testing)Passive(s);Observe(s);
 if(state==1){
 lost=0;
 if(route==""){Health("مسیر فعلی خوانده نشد",true);return;}
 if(checkedCity!=route){traffic9=-1;if(Ultra)Busy9();onlineSince=DateTime.UtcNow;checkedCity=route;bad=lowQuality=0;baseRate=0;nextProbe=DateTime.MinValue;qualityAt=DateTime.UtcNow.AddSeconds(35);}
 if(DateTime.UtcNow<nextProbe)return;
 nextProbe=DateTime.UtcNow.AddSeconds(9);
 bool ok=await Task.Run(online);if(!GuardActive())return;
 string stable=await Cli("status");
 if(!GuardActive()||Route(stable)!=route||ServerLabel(stable)!=ServerLabel(s)){bad=lowQuality=0;nextProbe=DateTime.MinValue;return;}
 if(ok){
 bad=attempt=0;retry=DateTime.MinValue;
 if(BaseRoute(previousGood)!=route){previousGood=route;}
 if(!qualitySwitch||DateTime.UtcNow<qualityAt||DateTime.UtcNow<movedAt){
 Health("پایش فعال • "+Place(activeCity));if(!testing&&measuredSession!=route+ServerLabel(s))await Assess(s);return;}
 double[] sample=null;
 try{sample=await Task.Run(()=>measure());}catch{}
 if(!GuardActive())return;
 string confirm=await Cli("status");if(!GuardActive()||Route(confirm)!=route||ServerLabel(confirm)!=ServerLabel(s))return;
 if(sample==null){lowQuality=0;qualityAt=DateTime.UtcNow.AddSeconds(15);Health("سرور سنجش پاسخ نداد • اتصال حفظ شد",true);return;}
 if(!qualitySwitch)return;bool forecast=activeStrategy>=5&&perf!=null&&perf.model.Warn(route,sample[1],sample[0]);int signals=(sample[2]<=2?1:0)+(sample[0]>2200?1:0)+(baseRate>0&&sample[1]<baseRate*.25?1:0);bool weak=signals>=2;
 if(!weak){if(Ultra)Busy9();baseRate=baseRate==0?sample[1]:.75*baseRate+.25*sample[1];lowQuality=0;qualityAt=DateTime.UtcNow.AddSeconds(forecast?12:55);Health(forecast?"روند نزولی • بررسی زودتر بدون تعویض":"اتصال پایدار • "+Place(activeCity));return;}
 if(Ultra&&Busy9()){lowQuality=0;qualityAt=DateTime.UtcNow.AddSeconds(20);Health("ترافیک بالا • بررسی دوباره پیش از تعویض",false);return;}if(++lowQuality<3){nextProbe=qualityAt=DateTime.UtcNow.AddSeconds(12);Health("افت کیفیت • بررسی دوباره",true);return;}
 lowQuality=0;qualityAt=DateTime.UtcNow.AddSeconds(25);
 }else{
 lowQuality=0;if(!qualitySwitch){bad=0;Health("پاسخی نرسید • اتصال حفظ شد",true);return;}if(Ultra&&(DateTime.UtcNow<movedAt||Busy9())){bad=0;Health("بررسی دوباره • اتصال حفظ شد",false);return;}if(++bad<4){nextProbe=DateTime.UtcNow.AddSeconds(1);Health("بررسی اینترنت • "+bad+" از ۴",true);return;}}
 }else{
 bad=lowQuality=0;nextProbe=DateTime.MinValue;
 if(state!=-1||s.IndexOf("Connect state: Error:",StringComparison.OrdinalIgnoreCase)>=0){lost=0;Health("در انتظار وضعیت روشن اتصال",true);return;}
 if(++lost<3){Health("بررسی مجدد قطعی…",true);return;}}
 if(DateTime.UtcNow<retry)return;
 if(!testing&&(state==-1||Ultra)&&!NetworkInterface.GetAllNetworkInterfaces().Any(n=>n.OperationalStatus==OperationalStatus.Up&&n.NetworkInterfaceType!=NetworkInterfaceType.Loopback&&!n.Name.StartsWith("Windscribe")&&n.GetIPProperties().GatewayAddresses.Count>0)){Health("شبکهٔ اصلی در دسترس نیست",true);return;}var choices=Choices();
 if(state==1)choices.RemoveAll(x=>BaseRoute(x)==route||x.Split('|')[0]==CityPart(activeCity)&&x.Split('|')[1].Split('~')[0]==route.Split('|')[1]);
 string r=choices.FirstOrDefault();if(!testing&&state==-1&&attempt==0&&previousGood!=""&&Available(previousGood)&&DateTime.UtcNow>=retryOrigin){r=previousGood;retryOrigin=DateTime.UtcNow.AddSeconds(35);}
 if(r==null&&state==1){Health("مسیر جایگزین مطمئن ندارید • اتصال حفظ شد",true);return;}
  if(r==null&&previousGood!=""&&Available(previousGood))r=previousGood;
 if(r==null&&state==-1&&DateTime.UtcNow>=retryOrigin){
 r=previousGood!=""?previousGood:Ranked().FirstOrDefault(x=>rank[x]>0);
 if(r!=null)retryOrigin=DateTime.UtcNow.AddSeconds(Math.Min(30,8+attempt*4));}
 if(r==null&&(previousGood!=""||rank.Count>0)){retry=DateTime.UtcNow.AddSeconds(3);Health("مسیرهای ناموفق موقتاً کنار گذاشته شدند",true);return;}
 var verify=await Cli("status");
 if(!GuardActive()||State(verify)!=state||(state==1&&(Route(verify)!=route||ServerLabel(verify)!=ServerLabel(s)))){lost=bad=0;return;}
 if(state==1&&!qualitySwitch)return;if(state==1&&bad>=4&&await Task.Run(online)){bad=0;return;}
 if(!GuardActive())return;
 if(attempt==0)LogEvent(state==-1?"قطعی تأیید شد":"افت پایدار کیفیت");attempt++;pendingTarget=r??"";pendingOrigin=route;confirmations=0;
 Health(r==null?"تلاش برای اتصال قبلی…":"در حال بازیابی • "+Place(r.Split('|')[0]));
 try{
 if(r!=null&&r.Contains("~")&&!await Task.Run(()=>SelectConfig(r.Split('~')[1]))){Rejected("تنظیم تأیید نشد");return;}
 if(!GuardActive())return;
 string before=await Cli("status");if(!GuardActive()||state==1&&!qualitySwitch||State(before)!=state||(state==1&&Route(before)!=route)){CancelPending();lost=bad=0;return;}
 string request=r==null?"connect -n":Command(BaseRoute(r)).Replace("connect ","connect -n ");
 recoveryMark=testing?0:LogLength();string answer=await Cli(request);if(!GuardActive())return;
 if(Regex.IsMatch(answer,"(?i)failed|unable|invalid|not found|could not")){Rejected("درخواست رد شد");return;}
 pendingRecovery=true;verifyUntil=DateTime.UtcNow.AddSeconds(10);lost=bad=0;
 if(state==1)cooled[route]=DateTime.UtcNow.AddSeconds(90);
 if(r==null)retry=DateTime.UtcNow.AddSeconds(Math.Min(30,attempt*4));
 Health("درخواست ارسال شد • در انتظار تأیید");}
 catch(Exception){if(GuardActive())Rejected("خطای درخواست اتصال");}} async Task CheckRecovery(){
 int calls=0;string sent="",state="Connect state: Disconnected";
 Func<string,string> savedCall=call;Func<bool> savedProbe=online;
 try{
 call=a=>{if(a=="status")return state;calls++;sent=a;return "OK";};
 online=()=>true;rank.Clear();recover.Checked=true;RecoveryReset();
 rank["Berlin|udp:443"]=91;rank["Paris|tcp:443"]=85;activeCity="Frankfurt";
 await Monitor();if(calls!=0)throw new Exception("early");
 state="Connecting";await Monitor();state="Connect state: Disconnected";await Monitor();if(calls!=0)throw new Exception("transient");
 await Monitor();await Monitor();if(calls!=1||!sent.Contains("Berlin"))throw new Exception("country");
 verifyUntil=DateTime.MinValue;await Monitor();await Monitor();await Monitor();
 if(calls!=2||!sent.Contains("Paris"))throw new Exception("cooldown");
 state="Connect state: Connected: Paris\nProtocol: TCP:443";
 await Monitor();if(!pendingRecovery)throw new Exception("single response");
 await Monitor();if(pendingRecovery||previousGood!="Paris|tcp:443")throw new Exception("confirmation");
 online=()=>false;for(int i=0;i<2;i++){nextProbe=DateTime.MinValue;await Monitor();}
 if(calls!=2)throw new Exception("brief outage");
 recover.Checked=false;await Monitor();if(calls!=2)throw new Exception("disabled");
 Console.WriteLine("Recovery state checks passed");}
 finally{recover.Checked=false;call=savedCall;online=savedProbe;RecoveryReset();}
 } Label progressCard,scopeLabel;
 TextBox search;
 Button scanSettings;
 ToolTip hints=new ToolTip();
 static string versionFile=Path.Combine(dir,"last-release.txt");
 static Version BuildNumber(){return typeof(WindSmart).Assembly.GetName().Version;}
 static bool NewRelease(string seen,bool existing,Version current){
 Version prior;return Version.TryParse(seen,out prior)?current.CompareTo(prior)>0:existing;}
 void Changes(bool automatic){
 Version v=BuildNumber();string seen="";
 if(automatic){
 try{if(File.Exists(versionFile))seen=File.ReadAllText(versionFile).Trim();}catch{}
 bool update=NewRelease(seen,File.Exists(intro)||File.Exists(history)||File.Exists(checkpoint),v);
 if(!update){if(seen=="")MarkVersion(v);return;}}
 using(var f=new Form{Text="WindSmart",Icon=Icon,BackColor=paper,ClientSize=new Size(484,385),FormBorderStyle=FormBorderStyle.FixedDialog,StartPosition=FormStartPosition.CenterParent,MinimizeBox=false,MaximizeBox=false}){
 var head=Add(f,new Panel(),0,0,484,76,"",ink,Color.White,10);
 L(head,20,10,120,54,"v"+v.ToString(2),ink,Color.Aquamarine,16).TextAlign=ContentAlignment.MiddleLeft;
 L(head,154,10,302,54,"تازه‌های وینداسمارت",ink,Color.White,18);
 var info=Add(f,new Panel(),20,94,444,206,"",Color.White,ink,10);
 string[] notes=v.ToString(2)=="9.0"?new[]{"Ultra در ترتیب اسکن","اولویت آخرین اتصال سالم هر شبکه","سنجش هم‌زمان و بررسی کیفیت","جزئیات آی‌پی با نگه داشتن نشانگر روی درصد"}:v.ToString(2)=="8.0"?new[]{"پیش‌بینی چندمرحله‌ای در تنظیمات اسکن","بازآزمایی و اطمینان سابقهٔ مسیر","عملکرد موتور و انتقال شخصی در منوی بیشتر","ترتیب کلاسیک ۶.۸ همچنان پیش‌فرض است"}:v.ToString(2)=="7.2"?new[]{"گزینه‌های سریع، هوشمند، تصادفی و کامل","آمار شبکه و تبادل دستی در منوی بیشتر","اولویت بازی، استریم، وب و کم‌مصرف","حفظ ترتیب ۶.۸ به‌عنوان پیش‌فرض"}:v.ToString(2)=="7.1"?new[]{"طراحی تازهٔ شبکه‌های من","جست‌وجو در مسیرهای ذخیره‌شده","مرتب‌سازی بر اساس سرعت و تأخیر","تأیید پیش از حذف مسیر"}:v.ToString(2)=="7.0"?new[]{"بازگشت اسکن جدید به ترتیب نسخهٔ ۶.۸","شبکه‌های من برای مسیرهای موفق هر اینترنت","اتصال، تست مجدد و حذف مستقل هر مسیر","نمایش خواناتر وضعیت و سرعت اتصال"}:v.ToString(2)=="6.9"?new[]{"دریافت فهرست سرورها از منوی بیشتر","انتخاب چند پورت به ترتیب دلخواه در اولویت","یک ترکیب ثابت در هر دور از سرورها","تخمین زمان باقی‌مانده پس از سه آزمون"}:v.ToString(2)=="6.8"?new[]{"بازیابی فقط پس از سه تأیید قطعی","افت کیفیت به‌صورت جداگانه در تنظیمات اسکن","جلوگیری از تعویض با افت گذرای سرعت","توضیح درصد ثبات آی‌پی در عنوان ستون"}:v.ToString(2)=="6.7"?new[]{"بررسی دوبارهٔ قطعی پیش از تغییر مسیر","تأیید سرور، پروتکل، پورت و پاسخ اینترنت","کنار گذاشتن موقت مسیرهای ناموفق","حفظ اتصال در خطای موقت سرور سنجش"}:v.ToString(2)=="6.6"?new[]{"فهرست رسمی ۱۹۹ سرور و ۳۶ ترکیب اتصال","اتصال به بهترین نتیجه با اولویت انتخابی","حذف صف و نتایج کنار تنظیمات اسکن","خوانایی بهتر دکمهٔ تنظیمات هنگام اسکن"}:v.ToString(2)=="6.5"?new[]{"فهرست سرورها و پورت‌ها از Windscribe باز","تفکیک سرورهای هر شهر بر اساس نام","اسکن تا پایان صف و توقف از کنار ساعت","۳۶ ترکیب پروتکل و پورت در فهرست جایگزین"}:v.ToString(2)=="6.4"?new[]{"پیشرفت، زمان و تعداد موفق‌ها در یک نگاه","جست‌وجوی زنده در نتایج و پاک کردن فیلترها","گزینه‌های اسکن و تنظیمات پیشرفته در یک پنجره","اتصال با دوبار کلیک و تأیید مسیر انتخابی"}:new[]{"نسخهٔ جدید وینداسمارت نصب شد"};
 for(int i=0;i<notes.Length;i++){
 var row=L(info,12,8+i*48,370,44,notes[i],Color.White,ink,11);Align(row);
 var num=L(info,392,14+i*48,34,32,(i+1).ToString(),paper,mint,11);num.TextAlign=ContentAlignment.MiddleCenter;Round(num,12);}
 f.AcceptButton=B(f,20,318,444,"متوجه شدم",mint,()=>f.Close());
 f.Shown+=(s,e)=>{if(automatic)MarkVersion(v);if(testing){using(var bmp=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(bmp,new Rectangle(Point.Empty,f.Size));bmp.Save("work/news64.png");}f.Close();}};
 f.ShowDialog(this);}}
 void MarkVersion(Version v){if(testing)return;try{Directory.CreateDirectory(dir);File.WriteAllText(versionFile,v.ToString());}catch{}}
 void More(Button sender){
 var menu=new ContextMenuStrip{RightToLeft=RightToLeft.Yes,Font=new Font("Segoe UI",11),ShowImageMargin=false,Padding=new Padding(6)};
 menu.Items.Add("عملکرد موتور اسکن",null,(s,e)=>Dashboard80()).Enabled=!running;menu.Items.Add("انتقال شخصی مسیرها",null,(s,e)=>Transfer80()).Enabled=!running;menu.Items.Add("آمار شبکه و تبادل اختیاری",null,(s,e)=>StatsPage()).Enabled=!running;menu.Items.Add("سنجش اینترنت فعلی",null,(s,e)=>{if(!running)Work(LocalTest,false);});
 menu.Items.Add("به‌روزرسانی سرورها",null,(s,e)=>{if(!running)Work(RefreshServers,false);}).Enabled=!running;menu.Items.Add("راهنمای سریع",null,(s,e)=>Guide());
 menu.Items.Add("تغییرات این نسخه",null,(s,e)=>Changes(false));
 menu.Items.Add(new ToolStripSeparator());
 var clear=menu.Items.Add("حذف نتایج و صف قبلی",null,(s,e)=>ClearResults());clear.ForeColor=Color.Firebrick;clear.Enabled=!running;
 menu.Closed+=(s,e)=>BeginInvoke(new Action(menu.Dispose));menu.Show(sender,new Point(0,sender.Height));}
 bool qualitySwitch=false; void Options(){
 if(running)return;
 using(var f=new Form{Text="WindSmart",Icon=Icon,ClientSize=new Size(480,506),BackColor=paper,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false}){
 L(f,20,12,434,48,"تنظیمات اسکن جدید",paper,ink,18);
 var values=new[]{firstGood,tweaks};
 var edits=new CheckBox[2];
 string[] notes={"پس از تأیید اولین مسیر، اتصال حفظ می‌شود","بررسی تنظیمات بیشتر، زمان اسکن را افزایش می‌دهد"};
 for(int i=0;i<2;i++){
 var card=Add(f,new Panel(),20,70+93*i,440,84,"",Color.White,ink,10);
 var c=Add(card,new CheckBox(),16,5,404,36,values[i].Text.TrimStart('✓','○',' '),Color.White,ink,12);
 c.RightToLeft=RightToLeft.Yes;c.Checked=values[i].Checked;edits[i]=c;
 Align(L(card,12,40,405,34,notes[i],Color.White,Color.SlateGray,10));}
 var quality=Add(f,new CheckBox(),22,262,436,38,"تعویض هنگام افت شدید و مداوم کیفیت",paper,ink,11);quality.RightToLeft=RightToLeft.Yes;quality.Checked=qualitySwitch;Align(L(f,20,302,438,55,"وقتی خاموش است، فقط قطعی تأییدشده باعث تعویض می‌شود. این گزینه برای همین اجراست.",paper,ink,10));int selected=strategy;
 var names=new[]{"کلاسیک ۶.۸","سریع","هوشمند","تصادفی","دور کامل","پیش‌بینی","Ultra"};
 var hints=new[]{"ترتیب همیشگی نسخهٔ ۶.۸ ویندوز","ابتدا مسیرهای موفق همین شبکه","تغییر اولویت با هر نتیجهٔ تازه","آزمون ترکیب‌ها با ترتیب درهم","یک تنظیم ثابت برای همهٔ مکان‌ها در هر دور","انتخاب مرحله‌ای با توجه به سابقه و زمان","اولویت مسیر سالم قبلی و سنجش هم‌زمان"};
 Button pick=null;
 Action refresh=()=>{pick.Text="ترتیب اسکن    •    "+names[selected]+"       ‹";pick.AccessibleName="تغییر ترتیب اسکن "+names[selected];};
 pick=B(f,22,365,436,"",ink,()=>{
 using(var d=new Form{Text="WindSmart  •  ترتیب اسکن",Icon=Icon,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(490,583),FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,BackColor=paper}){
 Align(L(d,22,9,448,36,"ترتیب اسکن را انتخاب کنید",paper,ink,15));
 Align(L(d,20,45,450,26,"انتخاب جدید پس از ذخیره روی اسکن تازه اعمال می‌شود.",paper,Color.DarkSlateGray,10));
 Button focus=null;
 int[] ids={6,5,2,1,4,3,0};
 for(int n=0;n<ids.Length;n++){
 int id=ids[n];bool chosen=id==selected;
 var item=B(d,20,81+n*63,450,"",chosen?Color.FromArgb(68,60,198):Color.White,()=>{selected=id;refresh();d.Close();});
 item.Height=57;item.AccessibleName=names[id]+"، "+hints[id]+(chosen?"، انتخاب فعلی":"");item.TabIndex=n;
 item.FlatAppearance.MouseOverBackColor=chosen?Color.FromArgb(54,46,165):Color.FromArgb(224,228,255);
 item.FlatAppearance.MouseDownBackColor=item.FlatAppearance.MouseOverBackColor;
 item.Paint+=(sender,ev)=>{
 var g=ev.Graphics;var flags=TextFormatFlags.RightToLeft|TextFormatFlags.Right|TextFormatFlags.VerticalCenter|TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis;
 using(var h=new Font("Segoe UI",11,FontStyle.Bold))using(var small=new Font("Segoe UI",9)){
 TextRenderer.DrawText(g,names[id],h,new Rectangle(75,3,item.Width-96,26),chosen?Color.White:ink,flags);
 TextRenderer.DrawText(g,hints[id],small,new Rectangle(47,27,item.Width-68,25),chosen?Color.White:Color.FromArgb(63,75,102),flags);}
 g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
 using(var pen=new Pen(chosen?Color.White:Color.FromArgb(139,149,178),2))g.DrawEllipse(pen,19,19,18,18);
 if(chosen)g.FillEllipse(Brushes.White,23,23,10,10);
 if(item.Focused)ControlPaint.DrawFocusRectangle(g,new Rectangle(8,4,item.Width-16,item.Height-8),chosen?Color.White:ink,item.BackColor);
 };
 if(chosen)focus=item;
 }
 var cancel=B(d,20,526,146,"بازگشت",ink,()=>d.Close());d.CancelButton=cancel;d.ActiveControl=focus;
 if(testing)d.Shown+=(o,e)=>{using(var bmp=new Bitmap(d.ClientSize.Width,d.ClientSize.Height)){d.DrawToBitmap(bmp,new Rectangle(Point.Empty,d.Size));bmp.Save("work/picker90.png");}d.Close();};
 d.ShowDialog(f);}
 });refresh();B(f,20,438,136,"انصراف",ink,()=>f.Close());
 f.AcceptButton=B(f,168,438,292,"ذخیرهٔ تنظیمات",mint,()=>{for(int i=0;i<2;i++)values[i].Checked=edits[i].Checked;strategy=selected;qualitySwitch=quality.Checked;lowQuality=bad=0;Scope();f.Close();});
 if(testing)f.Shown+=(s,e)=>{using(var bmp=new Bitmap(f.Width,f.Height)){f.DrawToBitmap(bmp,new Rectangle(Point.Empty,f.Size));bmp.Save("work/options64.png");}f.Close();};
 f.ShowDialog(this);}}
 void Scope(){
 if(scopeLabel==null)return;
 scopeLabel.Text=(firstGood.Checked?"اولین موفق":"ادامه تا پایان")+(tweaks.Checked?"  •  A–K":"");
 scanSettings.ForeColor=Color.White;scanSettings.BackColor=running?Color.FromArgb(62,70,102):mint;}
 bool ContainsQuery(DataGridViewRow row){
 if(search==null||string.IsNullOrWhiteSpace(search.Text))return true;
 var text=string.Join(" ",new[]{6,5,4,9,7}.Select(i=>Convert.ToString(row.Cells[i].Value)));
 return search.Text.Split(new[]{' '},StringSplitOptions.RemoveEmptyEntries).All(x=>text.IndexOf(x,StringComparison.OrdinalIgnoreCase)>=0);}
 void ResetView(){search.Clear();onlyGood.Checked=false;countries.Clear();choose.Text="⌄   همهٔ کشورها";filterProtocol=queryPort="";Filter();}
 double IpFor(DataGridViewRow row){var m=(double[])row.Cells[0].Tag;double prior=Repeat(row.Tag.ToString().Split('|')[0]);if(Ultra)return prior;return prior>=0?prior:m.Length>3?m[3]:-1;} DataGridViewRow BestMeasured(){
 int pref=preference.SelectedIndex;
 if(rank.Count==0)return null;
 DataGridViewRow winner=null;double bestValue=double.NegativeInfinity,bestScore=0,ms=0;
 foreach(DataGridViewRow row in table.Rows){
 var key=row.Tag as string;
 if(key==null||!rank.ContainsKey(key)||!row.Visible)continue;
 var m=row.Cells[0].Tag as double[];
 if(m==null||!Convert.ToString(row.Cells[7].Value).StartsWith("موفق"))continue;
 double v=pref==1?m[1]:pref==2?IpFor(row):pref==3?m[2]:Weigh(m,key.Split('|')[0]);
 if(pref==2&&v<0)continue;
 double score=Convert.ToDouble(row.Cells[0].Value);
 if(winner==null||v>bestValue||(v==bestValue&&(score>bestScore||score==bestScore&&m[0]<ms))){
 winner=row;bestValue=v;bestScore=score;ms=m[0];}
 }
 return winner;} void ConnectBest(){
 if(running){Notice("برای اتصال دستی، ابتدا اسکن را متوقف کنید.",Text);return;}
 Filter();var row=BestMeasured();
 if(row==null){Notice(preference.SelectedIndex==2?"برای این اولویت به نتیجهٔ موفق با چند نمونهٔ آی‌پی نیاز است.":"در فیلتر فعلی مسیر موفق با سنجش کامل نیست.",Text);return;}
 string r=(string)row.Tag,label=Convert.ToString(row.Cells[6].Value);
 if(Notice(preference.Text+"\n"+label+"\n"+r.Split('|')[1]+"\nاتصال فعلی تغییر می‌کند. در صورت رسیدن به سقف کلیدها، قدیمی‌ترین کلید ممکن است حذف شود. ادامه می‌دهید؟",Text,MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
 Work(async()=>{exactLabel=label;try{title.Text=await Connect(r)?"اتصال تأیید شد":"اتصال تأیید نشد";detail.Text=label+" / "+r.Split('|')[1];}finally{exactLabel="";}},false);} string networkName="",networkKey="";
static string LibraryDir=Path.Combine(dir,"networks");
static string Id(string name){
 using(var h=System.Security.Cryptography.SHA256.Create())return BitConverter.ToString(h.ComputeHash(System.Text.Encoding.UTF8.GetBytes(name))).Replace("-","");
}
static string DetectNetwork(){
 try{
  dynamic manager=Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("DCB00C01-570F-4A9B-8D69-199FDBA5723B")));
  foreach(dynamic net in manager.GetNetworks(1)){
   string name=net.GetName();
   if(!string.IsNullOrWhiteSpace(name)&&!Regex.IsMatch(name,"(?i)windscribe|wireguard|wintun|openvpn|vpn"))return name;
  }
 }catch{}
 var adapter=NetworkInterface.GetAllNetworkInterfaces().FirstOrDefault(a=>a.OperationalStatus==OperationalStatus.Up&&(a.NetworkInterfaceType==NetworkInterfaceType.Wireless80211||a.NetworkInterfaceType==NetworkInterfaceType.Ethernet)&&!Regex.IsMatch(a.Name+" "+a.Description,"(?i)windscribe|wireguard|virtual|vpn|tap-"));
 return adapter==null?"عمومی":adapter.Name;
}
static string[] Profiles70(){
 Directory.CreateDirectory(LibraryDir);
 return Directory.GetFiles(LibraryDir,"*.tsv").Select(f=>File.ReadLines(f).FirstOrDefault()).Where(n=>!string.IsNullOrEmpty(n)).Distinct().OrderBy(n=>n).ToArray();
}
string LookupNetwork(){
 var name=DetectNetwork();networkKey=Path.Combine(LibraryDir,Id(name)+".alias");
 return File.Exists(networkKey)?File.ReadAllText(networkKey):name;
}
bool PickNetwork(){
 using(var f=new Form{Text="شبکهٔ اسکن",ClientSize=new Size(460,175),StartPosition=FormStartPosition.CenterParent,BackColor=paper,Icon=Icon,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false}){
 Align(L(f,20,10,420,36,"مسیرهای موفق زیر نام کدام اینترنت ذخیره شوند؟",paper,ink,11));
 var c=new ComboBox{Left=20,Top=54,Width=420,Font=new Font("Segoe UI",11),RightToLeft=RightToLeft.Yes,MaxLength=80};
 f.Controls.Add(c);c.Items.AddRange(Profiles70().Concat(new[]{"همراه اول","ایرانسل","رایتل","شاتل موبایل","مخابرات","آسیاتک","مبین‌نت","های‌وب","شاتل","آپتل","سامانتل","پارس آنلاین"}).Distinct().ToArray());c.Text=LookupNetwork();
 f.AcceptButton=B(f,20,110,205,"ادامه",mint,()=>{if(c.Text.Trim()!="")f.DialogResult=DialogResult.OK;});
 B(f,235,110,205,"انصراف",ink,()=>f.Close());
 if(f.ShowDialog(this)!=DialogResult.OK)return false;
 networkName=c.Text.Trim().Replace("\t"," ");File.WriteAllText(networkKey,networkName);return true;}
}
void Archive(string r,string label,double[] m){
 try{
 Directory.CreateDirectory(LibraryDir);
 if(networkName=="")networkName=LookupNetwork();
 string path=Path.Combine(LibraryDir,Id(networkName)+".tsv");
 if(!File.Exists(path))File.WriteAllText(path,networkName+Environment.NewLine);
 File.AppendAllText(path,r+"\t"+label.Replace("\t"," ")+"\t"+string.Format(CultureInfo.InvariantCulture,"{0:F2} Mbps   •   {1:F0} ms   •   {2}/5",m[1],m[0],m[2])+Environment.NewLine);
 }catch{Health("ذخیرهٔ مسیر شبکه انجام نشد",true);}
}
void Networks(){
 using(var f=new Form{Text="شبکه‌های من",ClientSize=new Size(824,586),Icon=Icon,BackColor=paper,StartPosition=FormStartPosition.CenterParent,FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false})
 using(var bold=new Font("Segoe UI",11,FontStyle.Bold)){
 var head=Add(f,new Panel(),0,0,824,86,"",ink,Color.White,11);
 Align(L(head,390,5,406,44,"شبکه‌های من",ink,Color.White,17));
 Align(L(head,310,47,486,28,"مسیرهای موفق به تفکیک اینترنت • ذخیره روی همین دستگاه",ink,Color.Aquamarine,10));
 var total=L(head,24,20,228,46,"",ink,Color.White,12);total.RightToLeft=RightToLeft.Yes;total.TextAlign=ContentAlignment.MiddleRight;
 var filters=Add(f,new Panel(),22,101,780,88,"",Color.White,ink,10);
 Func<int,int,ComboBox> box=(x,w)=>{var control=new ComboBox{Left=x,Top=40,Width=w,Font=new Font("Segoe UI",11),RightToLeft=RightToLeft.Yes,DropDownStyle=ComboBoxStyle.DropDownList};filters.Controls.Add(control);return control;};
 var c=box(506,254);var order=box(18,174);order.Items.AddRange(new[]{"تازه‌ترین","بیشترین سرعت","کمترین تأخیر"});order.SelectedIndex=0;
 var q=new TextBox{Left=211,Top=40,Width=274,Font=new Font("Segoe UI",11),RightToLeft=RightToLeft.Yes};filters.Controls.Add(q);
 L(filters,506,6,254,29,"نام شبکه",Color.White,ink,10);L(filters,211,6,274,29,"جست‌وجوی شهر، پروتکل یا پورت",Color.White,ink,10);L(filters,18,6,174,29,"ترتیب نمایش",Color.White,ink,10);
 var list=new ListBox{Left=22,Top=204,Width=780,Height=288,Font=new Font("Segoe UI",10),BorderStyle=BorderStyle.None,IntegralHeight=false,DrawMode=DrawMode.OwnerDrawFixed,ItemHeight=72,BackColor=paper};
 f.Controls.Add(list);c.Items.AddRange(Profiles70().Where(n=>File.ReadLines(Path.Combine(LibraryDir,Id(n)+".tsv")).Skip(1).Any()).ToArray());
 var empty=L(f,22,204,780,288,"",Color.White,ink,12);empty.TextAlign=ContentAlignment.MiddleCenter;empty.BringToFront();
 var info=L(f,22,494,780,34,"تست مجدد پس از سنجش قطع می‌شود. اتصال، مسیر فعلی را تغییر می‌دهد.",paper,ink,10);Align(info);
 var all=new List<string[]>();var rows=new List<string[]>();string path="";
 list.DrawItem+=(o,e)=>{
 if(e.Index<0||e.Index>=rows.Count)return;
 var a=rows[e.Index];bool active=(e.State&DrawItemState.Selected)!=0;var rect=e.Bounds;
 e.Graphics.FillRectangle(Brushes.White,rect);
 if(active){using(var fill=new SolidBrush(Color.FromArgb(232,232,255)))e.Graphics.FillRectangle(fill,rect);using(var line=new SolidBrush(mint))e.Graphics.FillRectangle(line,rect.Right-5,rect.Top,5,rect.Height);}
 var flags=TextFormatFlags.SingleLine|TextFormatFlags.EndEllipsis|TextFormatFlags.VerticalCenter;
 TextRenderer.DrawText(e.Graphics,a[1],bold,new Rectangle(18,rect.Top+4,435,32),ink,flags);
 TextRenderer.DrawText(e.Graphics,a[0].Split('|').Last().Replace("~","   •   "),list.Font,new Rectangle(18,rect.Top+34,435,30),mint,flags);
 TextRenderer.DrawText(e.Graphics,a[2],list.Font,new Rectangle(456,rect.Top+12,rect.Width-480,46),Color.FromArgb(0,105,83),flags|TextFormatFlags.Right);
 e.Graphics.DrawLine(Pens.Lavender,0,rect.Bottom-1,rect.Width,rect.Bottom-1);};
 string[] picked=null;bool test=false;
 Action<bool> chooseRoute=again=>{if(running){Notice("ابتدا اسکن را متوقف کنید.",Text);return;}if(list.SelectedIndex<0)return;picked=rows[list.SelectedIndex];test=again;f.Close();};
 var connect=B(f,550,531,252,"اتصال به مسیر",mint,()=>chooseRoute(false));
 var retry=B(f,284,531,252,"تست مجدد",ink,()=>chooseRoute(true));
 Action refresh=null;
 var remove=B(f,22,531,248,"حذف از این شبکه",Color.FromArgb(158,44,72),()=>{
 if(running||list.SelectedIndex<0)return;
 var item=rows[list.SelectedIndex];
 if(MessageBox.Show(f,item[1]+"\nاین مسیر از شبکهٔ "+c.Text+" حذف شود؟","حذف مسیر",MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 all.Remove(item);var tmp=path+".tmp";File.WriteAllLines(tmp,new[]{c.Text}.Concat(all.AsEnumerable().Reverse().Select(a=>string.Join("\t",a))));File.Replace(tmp,path,null);refresh();});
 refresh=()=>{
 var query=q.Text.Trim();
 var subset=all.Where(a=>query.Length==0||a[0].IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0||a[1].IndexOf(query,StringComparison.OrdinalIgnoreCase)>=0);
 Func<string[],int,double> number=(a,i)=>{double v;var parts=a[2].Split('•');return parts.Length>i&&(double.TryParse(parts[i].Trim().Split(' ')[0],NumberStyles.Float,CultureInfo.InvariantCulture,out v)||double.TryParse(parts[i].Trim().Split(' ')[0],out v))?v:0;};
 if(order.SelectedIndex==1)subset=subset.OrderByDescending(a=>number(a,0));else if(order.SelectedIndex==2)subset=subset.OrderBy(a=>number(a,1));
 list.BeginUpdate();list.Items.Clear();rows=subset.ToList();list.Items.AddRange(rows.Select(a=>a[1]+" "+a[2]).ToArray());if(rows.Count>0)list.SelectedIndex=0;list.EndUpdate();
 total.Text="شبکه‌ها: "+c.Items.Count+"    •    مسیرها: "+rows.Count;
 empty.Visible=rows.Count==0;empty.Text=all.Count==0?"هنوز مسیری ذخیره نشده است\nدر شروع اسکن نام اینترنت را انتخاب کنید تا مسیرهای موفق اینجا ثبت شوند.":"نتیجه‌ای پیدا نشد. عبارت جست‌وجو را تغییر دهید.";
 connect.Visible=retry.Visible=remove.Visible=rows.Count>0&&!running;
 if(running)info.Text="برای اتصال یا حذف مسیر، ابتدا اسکن را متوقف کنید.";};
 c.SelectedIndexChanged+=(o,e)=>{
 path=Path.Combine(LibraryDir,Id(c.Text)+".tsv");var seen=new HashSet<string>();
 all=File.ReadLines(path).Skip(1).Reverse().Select(line=>line.Split('\t')).Where(a=>a.Length==3&&seen.Add(a[0]+"\t"+a[1])).ToList();q.Clear();refresh();};
 q.TextChanged+=(o,e)=>refresh();order.SelectedIndexChanged+=(o,e)=>refresh();
 if(c.Items.Count>0)c.SelectedIndex=Math.Max(0,c.Items.IndexOf(networkName));else refresh(); f.ShowDialog(this);if(picked==null||!PickNetwork())return;if(Notice("اتصال فعلی تغییر می‌کند. در صورت رسیدن به سقف کلیدها، قدیمی‌ترین کلید WireGuard حذف می‌شود و ممکن است دستگاه دیگری قطع شود. ادامه می‌دهید؟",Text,MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
 Work(async()=>{
 string r=picked[0];Command(BaseRoute(r));exactLabel=picked[1];
 try{
 if(!await Connect(r)){title.Text="اتصال تأیید نشد";return;}
 title.Text="اتصال تأیید شد";detail.Text=exactLabel;
 if(test){
 var m=await Task.Run(()=>Measure());string state=await Cli("status");
 if(MatchRoute(BaseRoute(r),state)&&ServerLabel(state)==exactLabel){
 if(m!=null){Archive(r,exactLabel,m);detail.Text=string.Format("{0:F2} Mbps • {1:F0} ms • {2}/5",m[1],m[0],m[2]);}else title.Text="سنجش ناموفق بود";
 await Cli("disconnect");}else title.Text="مسیر تغییر کرد • نتیجه ثبت نشد";}
 }finally{exactLabel="";}
 },false);}
}
sealed class Forecast {
 public static int Stage(int i){return i<5?0:i<20?1:i<60?2:i<160?3:4;}
 public static string[] stages={"سابقه","جایگزین","تنوع","گسترش","تکمیل"};
 class Arm {
  public double weight,good,load;public int n,won;
  public void Add(double w,bool ok,long ms){
   weight+=w;n++;
   if(ok){good+=w;won++;load+=w*Math.Min(20000,ms);}
  }
  public double Credit(){
   double trust=weight/(2+weight);
   return 55*(good+1)/(weight+2)+.32*Insights72.Lower(won,n)*trust+9/Math.Sqrt(1+weight)-Math.Min(8,load/Math.Max(.1,good)/1000);
  }
 }
 Dictionary<string,Arm> arms=new Dictionary<string,Arm>();
 Dictionary<string,int> visits=new Dictionary<string,int>();
 public Dictionary<string,double> imported=new Dictionary<string,double>();
 public int change;
 int failures;
 string last="";
 static string Portable(string r){return (r.Split('|')[0].Replace(" • "," ")+"\t"+Insights72.Mode(r)).ToLowerInvariant();}
 public static string Token(string r){return Id(Portable(r)).Substring(0,24).ToLowerInvariant();}
 public static Dictionary<string,double> Parse(string text){
  if(text.Length>40000||!text.StartsWith("WS2\n"))throw new FormatException();
  var result=new Dictionary<string,double>();
  foreach(var row in text.Substring(4).Trim().Split('\n')){
   var f=row.Split(',');if(f.Length!=3||!Regex.IsMatch(f[0],"^[a-f0-9]{24}$"))throw new FormatException();
   int n=int.Parse(f[1]),ok=int.Parse(f[2]);if(n<1||ok<1||ok>n||n>10000000)throw new FormatException();
   result[f[0]]=5+10.0*ok/n;
  }
  if(result.Count==0||result.Count>512)throw new FormatException();return result;
 }
 public void Observe(string key,double age,bool success,long ms,bool live){
  var mode=Insights72.Mode(key);
  if(live){
   last=mode;failures=success?0:failures+1;
   if(failures>=4){change=12;failures=0;visits.Clear();}else if(change>0)change--;
   int v;visits.TryGetValue(mode,out v);visits[mode]=v+1;
  }
  age=Math.Max(0,age);
  var now=DateTime.Now;var at=now.AddMilliseconds(-Math.Min(age,315360000000.0));
  double w=.45*Math.Pow(.5,age/900000)+.35*Math.Pow(.5,age/86400000)+.2*Math.Pow(.5,age/2419200000.0);
  w*=(now.Hour/6==at.Hour/6?1:.64)*(now.DayOfWeek==at.DayOfWeek?1:.84);
  foreach(string k in new[]{key,mode,key.Split('|')[0],key.Contains("~")?key.Split('~')[1]:"—"}){
   Arm a;if(!arms.TryGetValue(k,out a))arms[k]=a=new Arm();a.Add(w,success,ms);
  }
 }
 double Credit(string k){Arm a;return arms.TryGetValue(k,out a)?a.Credit():36.5;}
 public int Confidence(string key){Arm a;return arms.TryGetValue(key,out a)?(int)Math.Round(Insights72.Lower(a.won,a.n)):-1;}
 public double Choose(string key,int i,double old){
  string mode=Insights72.Mode(key);int phase=Stage(i),v;visits.TryGetValue(mode,out v);
  double score=.5*Credit(key)+.25*Credit(mode)+.15*Credit(key.Split('|')[0])+.1*Credit(key.Contains("~")?key.Split('~')[1]:"—");
  double hint=0;if(imported.Count>0)imported.TryGetValue(Token(key),out hint);
  return (change>0?.36:1)*(score+.18*old+hint)+(change>0?16:phase==0?1:phase==1?7:phase==2?12:5)*Math.Sqrt(Math.Log(2+i)/(1+v))+(phase>0&&last==mode?-2:0);
 }
 double lastRate,lastMs;int risk;string trendKey="";
 public bool Warn(string key,double rate,double ms){
  if(key!=trendKey){lastRate=lastMs=risk=0;trendKey=key;}
  if(rate<=0||ms<=0){risk=0;return false;}
  risk=lastRate>0&&rate<lastRate*.78&&ms>lastMs*1.35?risk+1:0;
  lastRate=lastRate==0?rate:.8*lastRate+.2*rate;lastMs=lastMs==0?ms:.8*lastMs+.2*ms;
  return risk>=2;
 }
}
sealed class RunMetrics {
 public long first=-1,setup,connect,peak,bytes;
 public int attempts,ok,unknown,retry,rescued,saved;
 readonly Stopwatch clock=Stopwatch.StartNew();
 readonly TimeSpan cpu=Cpu();
 static TimeSpan Cpu(){using(var p=Process.GetCurrentProcess())return p.TotalProcessorTime;}
 public void Trial(long configure,long dial,bool good,bool unsure){
  attempts++;setup+=configure;connect+=dial;peak=Math.Max(peak,GC.GetTotalMemory(false));
  if(good){ok++;if(first<0)first=clock.ElapsedMilliseconds;}
  if(unsure)unknown++;
 }
 public string Report(){
  return string.Format("تا اولین اتصال  {0}\r\n{1} تلاش  •  {2} اتصال  •  {3:0.0} آزمون در دقیقه\r\nتنظیم {4:0.00} و اتصال {5:0.00} ثانیه در هر تلاش\r\nنامشخص {6}  •  بازآزمایی {7}  •  موفق پس از تکرار {8}\r\nدادهٔ سنجش {9:0.0} KiB  •  حافظهٔ مدیریت‌شده {10:0.0} MiB  • CPU {11:0.0} s\r\nتنظیم تکراری حذف‌شده {12}",first<0?"—":(first/1000.0).ToString("F2")+" s",attempts,ok,60000.0*attempts/Math.Max(1,clock.ElapsedMilliseconds),setup/1000.0/attempts,connect/1000.0/attempts,unknown,retry,rescued,bytes/1024.0,peak/1048576.0,(Cpu()-cpu).TotalSeconds,saved);
 }
}
RunMetrics runInfo;
long pulse;
FileSystemWatcher events80;
int recovered80,failed80;
void Listen80(){
 if(testing||activeStrategy<5)return;
 try{
  string log=LogFile();events80=new FileSystemWatcher(Path.GetDirectoryName(log),Path.GetFileName(log));
  events80.NotifyFilter=NotifyFilters.Size|NotifyFilters.LastWrite;
  events80.Changed+=(o,e)=>System.Threading.Interlocked.Increment(ref pulse);
  events80.EnableRaisingEvents=true;
  NetworkChange.NetworkAddressChanged+=Address80;
 }catch{Stop80();}
}
void Address80(object o,EventArgs args){System.Threading.Interlocked.Increment(ref pulse);}
void Stop80(){
 if(events80!=null){NetworkChange.NetworkAddressChanged-=Address80;events80.Dispose();events80=null;}
}
string BenchPath(bool forecast){return Path.Combine(dir,Id(networkName)+(forecast?".new80":".base80"));}
void Finish80(){
 Stop80();
 if(runInfo!=null&&runInfo.attempts>0)try{File.WriteAllText(Ultra?BenchPath(true)+".ultra":BenchPath(activeStrategy>=5),runInfo.Report());}catch{Health("گزارش عملکرد ذخیره نشد",true);}
 runInfo=null;
}
static string Evidence80(){
 try{var n=Adapter();if(n==null)return "";return n.Id+"|"+String.Join(",",n.GetIPProperties().UnicastAddresses.Select(a=>a.Address.ToString()).Where(x=>x.Contains(".")).OrderBy(x=>x));}catch{return "";}
}
void AuditDialog80(Form owner,string path,TextBox box){
 using(var d=new Form{Text="بازبینی دستی • آخرین اجرا",ClientSize=new Size(500,312),StartPosition=FormStartPosition.CenterParent,BackColor=paper,Icon=Icon}){
 var names=new[]{"نتایج بررسی‌شده","نتایج اشتباه بین آن‌ها","تعویض‌های بررسی‌شده","تعویض غیرضروری بین آن‌ها"};
 var a=new NumericUpDown[4];
 for(int i=0;i<4;i++){Align(L(d,150,10+i*53,330,43,names[i],paper,ink,11));a[i]=new NumericUpDown{Maximum=10000000,Bounds=new Rectangle(16,22+i*53,115,35)};d.Controls.Add(a[i]);}
 B(d,15,244,185,"ثبت بازبینی",mint,()=>{
 if(a[1].Value>a[0].Value||a[3].Value>a[2].Value){d.Text="تعداد خطا از تعداد بررسی بیشتر است";return;}
 string note="\r\nبازبینی دستی • خطا "+a[1].Value+" از "+a[0].Value+" • تعویض غیرضروری "+a[3].Value+" از "+a[2].Value;
 try{var original=File.ReadAllText(path).Split(new[]{"\r\nبازبینی دستی"},StringSplitOptions.None)[0];File.WriteAllText(path,original+note);box.Text=original+note;d.Close();}catch{d.Text="ذخیره انجام نشد";}
 });d.ShowDialog(owner);}
}
void Dashboard80(){
 if(running||!PickNetwork())return;
 using(var f=new Form{Text="WindSmart • "+networkName,Icon=Icon,ClientSize=new Size(650,556),StartPosition=FormStartPosition.CenterParent,BackColor=paper}){
 Align(L(f,16,6,610,44,"عملکرد موتور اسکن • "+networkName,paper,ink,16));
 for(int k=0;k<3;k++){
 string path=k==0?BenchPath(true)+".ultra":BenchPath(k==1),txt="هنوز داده‌ای ثبت نشده است";
 if(File.Exists(path))try{txt=File.ReadAllText(path);}catch{}
 var panel=Add(f,new Panel(),18,54+k*125,614,121,"",Color.White,ink,10);
 Align(L(panel,165,4,431,33,k==0?"آخرین اجرای Ultra":k==1?"آخرین اجرای پیش‌بینی":"آخرین اجرای سایر حالت‌ها",Color.White,mint,12));
 var box=Add(panel,new TextBox{ReadOnly=true,Multiline=true,RightToLeft=RightToLeft.Yes,BorderStyle=BorderStyle.None,ScrollBars=ScrollBars.Vertical},16,47,580,70,txt,Color.White,ink,10);if(File.Exists(path))B(panel,8,1,145,"بازبینی دستی",mint,()=>AuditDialog80(f,path,box));
 }
 Align(L(f,18,428,610,65,"بازیابی در این اجرای برنامه • موفق "+recovered80+" • ناموفق "+failed80+"\nدادهٔ سنجش بدون سربار VPN است. برای مقایسه فیلترها را ثابت نگه دارید.",paper,ink,10));
 B(f,20,500,186,"بستن",mint,()=>f.Close());f.ShowDialog(this);}
}
void Transfer80(){
 if(running||!PickNetwork())return;OpenStats();if(perf==null)return;
 using(var f=new Form{Text="WindSmart • WS2",Icon=Icon,ClientSize=new Size(638,425),StartPosition=FormStartPosition.CenterParent,BackColor=paper}){
 Align(L(f,18,12,600,45,"انتقال شخصی مسیرها • "+networkName,paper,ink,15));
 Align(L(f,18,65,600,82,"فقط شناسهٔ قابل تطبیق سرور، پروتکل و پورت و تعداد آزمون‌ها منتقل می‌شود. گزارش را خصوصی نگه دارید. دادهٔ واردشده فقط اولویت پیش‌بینی را تغییر می‌دهد.",paper,ink,10));
 var data=Add(f,new TextBox{Multiline=true,ScrollBars=ScrollBars.Vertical,MaxLength=40000},18,152,598,166,"",Color.White,ink,10);
 var message=L(f,18,320,600,32,"متن WS2 را از دستگاه دیگر وارد کنید.",paper,ink,10);Align(message);
 var path=Path.Combine(dir,Id(networkName)+".ws2");
 B(f,18,364,188,"نمایش برای کپی",ink,()=>{try{data.Text=perf.Exchange();data.Focus();data.SelectAll();if(data.Text.Trim()=="WS2")message.Text="مسیر موفقی ثبت نشده است";}catch{message.Text="خطای خواندن تاریخچه";}});
 B(f,224,364,188,"ورود مسیرها",mint,()=>{try{string txt=data.Text.Replace("\r","").Trim();var parsed=Forecast.Parse(txt);File.WriteAllText(path,txt);message.Text=parsed.Count+" سابقه برای شبکه ثبت شد";}catch{message.Text="گزارش معتبر نیست";}});
 B(f,428,364,188,"حذف ورودی",ink,()=>{try{if(File.Exists(path))File.Delete(path);message.Text="ورودی حذف شد";}catch{message.Text="حذف ممکن نشد";}});
 f.ShowDialog(this);}
}
sealed class Insights72:IDisposable {
 [System.Runtime.InteropServices.DllImport("winsqlite3.dll",CallingConvention=System.Runtime.InteropServices.CallingConvention.Cdecl,CharSet=System.Runtime.InteropServices.CharSet.Unicode,ExactSpelling=true)]
 static extern int sqlite3_open16(string file,out IntPtr db);
 [System.Runtime.InteropServices.DllImport("winsqlite3.dll",CallingConvention=System.Runtime.InteropServices.CallingConvention.Cdecl)]
 static extern int sqlite3_close(IntPtr db);
 [System.Runtime.InteropServices.UnmanagedFunctionPointer(System.Runtime.InteropServices.CallingConvention.Cdecl)]
 delegate int Callback(IntPtr user,int count,IntPtr data,IntPtr names);
 [System.Runtime.InteropServices.DllImport("winsqlite3.dll",CallingConvention=System.Runtime.InteropServices.CallingConvention.Cdecl)]
 static extern int sqlite3_exec(IntPtr db,byte[] sql,Callback cb,IntPtr user,IntPtr err);
 IntPtr db;
 string network;
 public void Dispose(){if(db!=IntPtr.Zero)sqlite3_close(db);db=IntPtr.Zero;}
 static string Enc(string s){return "'"+Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(s))+"'";}
 static string Dec(string s){return System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(s));}
 void Sql(string sql,Action<string[]> row=null){
  Callback cb=null;Exception error=null;
  if(row!=null)cb=(u,n,p,h)=>{try{
   var fields=new string[n];
   for(int i=0;i<n;i++)fields[i]=System.Runtime.InteropServices.Marshal.PtrToStringAnsi(System.Runtime.InteropServices.Marshal.ReadIntPtr(p,i*IntPtr.Size))??"";
   row(fields);return 0;
  }catch(Exception e){error=e;return 1;}};
  if(sqlite3_exec(db,System.Text.Encoding.UTF8.GetBytes(sql+"\0"),cb,IntPtr.Zero,IntPtr.Zero)!=0)throw new IOException("خطای پایگاه داده",error);
 }
 public Forecast model=new Forecast();public class Stat{
  public int n,ok,miss;public double weight,good,time,quality;
  public void Add(double age,bool success,long ms,double score){
   double w=Math.Pow(.5,Math.Max(0,age)/604800000.0);n++;weight+=w;
   if(success){ok++;good+=w;quality+=w*score;time+=w*ms;if(age==0)miss=0;}else if((ok==0||age==0)&&age<1209600000)miss++;
  }
  public double Merit(){return (good+.5)/(weight+1)*70+(good>0?quality/good*.30:0)-Math.Min(miss,4)*9;}
 }
 public Dictionary<string,Stat> routes=new Dictionary<string,Stat>(),modes=new Dictionary<string,Stat>();
 public Dictionary<string,double> shared=new Dictionary<string,double>();
 public static string Mode(string route){return route.Split('|')[1].Split('~')[0].ToLowerInvariant();}
 static Stat Get(Dictionary<string,Stat> map,string key){Stat v;if(!map.TryGetValue(key,out v))map[key]=v=new Stat();return v;}
 public void Learn(string r,double age,bool success,long ms,double score){model.Observe(r,age,success,ms,age==0);Get(routes,r).Add(age,success,ms,score);Get(modes,Mode(r)).Add(age,success,ms,score);}
 static long Now(){return DateTime.UtcNow.Ticks/10000;}
 public Insights72(string folder,string net){
  network=Enc(net);Directory.CreateDirectory(folder);
  try{
   if(sqlite3_open16(Path.Combine(folder,"performance.db"),out db)!=0)throw new IOException();
   Sql("PRAGMA journal_mode=WAL;PRAGMA synchronous=NORMAL;CREATE TABLE IF NOT EXISTS events(net TEXT,r TEXT,mode TEXT,tm INTEGER,ok INTEGER,ms INTEGER,score REAL,speed REAL,lat REAL,jitter REAL,replies INTEGER,status TEXT,uptime INTEGER);CREATE INDEX IF NOT EXISTS by_net ON events(net,tm DESC);");
   Sql("SELECT r,tm,ok,ms,score FROM events WHERE net="+network+" AND uptime=0 ORDER BY tm DESC LIMIT 5000",a=>Learn(Dec(a[0]),Now()-long.Parse(a[1]),a[2]=="1",long.Parse(a[3]),double.Parse(a[4],CultureInfo.InvariantCulture)));
  }catch{Dispose();throw;}
 }
 public void Record(string r,long ms,double[] m,string state,long uptime=0){
  double score=m==null?0:35*150/(150+m[0])+30*m[1]/(m[1]+10)+35*m[2]/5;
  Sql(string.Format(CultureInfo.InvariantCulture,"INSERT INTO events VALUES({0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10},{11},{12})",network,Enc(r),Enc(Mode(r)),Now(),m==null?0:1,ms,score,m==null?0:m[1],m==null?0:m[0],m!=null&&m.Length>4?m[4]:-1,m==null?0:m[2],Enc(state),uptime));
 }
 public double Merit(string key){
  Stat a,b;double x;string mode=Mode(key);
  return (routes.TryGetValue(key,out a)?a.Merit():35)+(modes.TryGetValue(mode,out b)?(b.Merit()-35)*.45:0)+(shared.TryGetValue(mode,out x)?x:0);
 }
 public int Limit(string key){
  Stat a;if(!modes.TryGetValue(Mode(key),out a)||a.ok<3||a.good<1)return 11000;
  return (int)Math.Max(4000,Math.Min(14000,a.time/a.good*1.65+600));
 }
  public static double Lower(int ok,int n){
 if(ok<1||n<1)return 0;double p=ok/(double)n,z=1.96;
 return 100*(p+z*z/(2*n)-z*Math.Sqrt((p*(1-p)+z*z/(4*n))/n))/(1+z*z/n);
 }
 public string Exchange(){
 var counts=new Dictionary<string,int[]>();
 Sql("SELECT r,count(*),sum(ok) FROM events WHERE net="+network+" AND uptime=0 GROUP BY r ORDER BY max(tm) DESC LIMIT 5000",a=>{
 string token=Forecast.Token(Dec(a[0]));int[] pair;if(!counts.TryGetValue(token,out pair))counts[token]=pair=new int[2];
 pair[0]+=int.Parse(a[1]);pair[1]+=int.Parse(a[2]);});
 return "WS2\n"+string.Join("\n",counts.Where(x=>x.Value[1]>0).Take(512).Select(x=>x.Key+","+x.Value[0]+","+x.Value[1]));
 }
 public string Report(bool share){
  var output=new System.Text.StringBuilder(share?"WS1\n":"Protocol    OK / Total     Connect     Mbps     Web ms    Wilson 95% low\r\n");
  Sql("SELECT mode,count(*),sum(ok),round(avg(case when ok=1 then ms end)),round(avg(case when ok=1 then speed end),2),round(avg(case when ok=1 then lat end)) FROM events WHERE net="+network+" AND uptime=0 GROUP BY mode ORDER BY sum(ok) DESC",a=>{
   var mode=Dec(a[0]);if(!Regex.IsMatch(mode,@"^(wireguard|tcp|udp|stealth|wstunnel|ikev2):[0-9]{1,5}$"))return;
   if(share){if(int.Parse(a[1])>=5)output.Append(mode+","+a[1]+","+a[2]+"\n");}
   else output.AppendLine(mode+"    "+a[2]+"/"+a[1]+"    "+a[3]+" ms    "+a[4]+"    "+a[5]);});
  if(!share)Sql("SELECT status,uptime FROM events WHERE net="+network+" AND uptime>0 ORDER BY tm DESC LIMIT 10",a=>output.AppendLine(Dec(a[0])+"    "+long.Parse(a[1])/1000+" s"));
  return output.ToString();
 }
}
Insights72 perf;
int strategy,activeStrategy,queueSeed;
 bool Ultra{get{return activeStrategy==6;}}
 string lastHealthy="",lastMode9="";
 void SaveHealthy9(string key){
 File.WriteAllBytes(HealthyPath(),System.Security.Cryptography.ProtectedData.Protect(System.Text.Encoding.UTF8.GetBytes(key),null,System.Security.Cryptography.DataProtectionScope.CurrentUser));}
 string HealthyPath(){return Path.Combine(dir,Id(networkName)+".healthy9");}
 void ReadHealthy(){
  lastHealthy=lastMode9="";
  if(!Ultra||testing)return;
  try{string path=HealthyPath();if(File.Exists(path)&&DateTime.UtcNow-File.GetLastWriteTimeUtc(path)<TimeSpan.FromDays(7))lastHealthy=System.Text.Encoding.UTF8.GetString(System.Security.Cryptography.ProtectedData.Unprotect(File.ReadAllBytes(path),null,System.Security.Cryptography.DataProtectionScope.CurrentUser));}catch{}
 }
 static bool Healthy9(double[] m){return m!=null&&m[2]>=4&&m[0]<1500&&m[1]>=.25;}
 static bool Stable9(double a,double b){return a>0&&b>0&&Math.Max(a,b)<900&&Math.Abs(a-b)<Math.Max(30,Math.Min(a,b)*.35);}
 static int Deadline9(int prior,bool drift){return drift?Math.Max(10500,prior):Math.Max(3000,Math.Min(14000,prior));}
 static long Traffic9(){try{var n=Adapter();return n==null?-1:n.GetIPv4Statistics().BytesReceived;}catch{return -1;}}
 long traffic9=-1;DateTime trafficTime9;
 bool Busy9(){
  long value=Traffic9();var now=DateTime.UtcNow;double dt=(now-trafficTime9).TotalSeconds;
  bool busy=traffic9>=0&&dt>1&&dt<120&&(value-traffic9)/dt>256000;
  traffic9=value;trafficTime9=now;return busy;
 }
List<int> swaps=new List<int>();
static string JobKey(Tuple<string,string> j){return j.Item1+(j.Item2=="—"?"":"~"+j.Item2);}
static void SwapJobs(List<Tuple<string,string>> jobs,int i,int k){var a=jobs[i];jobs[i]=jobs[k];jobs[k]=a;}
static Dictionary<string,double> Shared(string text){
 var result=new Dictionary<string,double>();
 var counts=new Dictionary<string,long[]>();if(text.Length>4096||!text.StartsWith("WS1\n"))throw new FormatException();
 foreach(string row in text.Substring(4).Trim().Split('\n')){
 if(row.Trim()=="WS1"||row.Trim()=="")continue;var f=row.Trim().Split(',');if(f.Length!=3)throw new FormatException();
 string[] k=f[0].Split(':');if(k.Length!=2||!knownPorts.ContainsKey(k[0])||!knownPorts[k[0]].Split(',').Contains(k[1]))throw new FormatException();
 int n=int.Parse(f[1]),ok=int.Parse(f[2]);if(n<5||n>10000000||ok<0||ok>n)throw new FormatException();
 long[] pair;if(!counts.TryGetValue(f[0],out pair))counts[f[0]]=pair=new long[2];pair[0]+=n;pair[1]+=ok;result[f[0]]=12.0*pair[1]/pair[0]-6;}if(result.Count==0)throw new FormatException();
 return result;
}
void OpenStats(){
 if(perf!=null)perf.Dispose();perf=null;
 if(testing||networkName=="")return;
 try{perf=new Insights72(dir,networkName);
 var previous=Path.Combine(LibraryDir,Id(networkName)+".tsv");
 if(File.Exists(previous))foreach(string line in File.ReadLines(previous).Skip(1).Reverse().Take(300)){
  var key=line.Split('\t')[0];if(!key.Contains("|")||perf.routes.ContainsKey(key))continue;
  perf.Learn(key,604800000,true,0,50);
 }
 var path=Path.Combine(dir,Id(networkName)+".ws1");if(File.Exists(path))perf.shared=Shared(File.ReadAllText(path));var file2=Path.Combine(dir,Id(networkName)+".ws2");if(File.Exists(file2))perf.model.imported=Forecast.Parse(File.ReadAllText(file2));}
 catch{Health("آمار شبکه در دسترس نیست",true);}
}
void StatsPage(){
 if(running||!PickNetwork())return;OpenStats();if(perf==null)return;
 using(var f=new Form{Text="WindSmart • "+networkName,Icon=Icon,ClientSize=new Size(650,495),StartPosition=FormStartPosition.CenterParent,BackColor=paper}){
 Align(L(f,18,8,610,44,"آمار شبکه • "+networkName,paper,ink,15));
 var box=Add(f,new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Both,WordWrap=false},20,65,608,205,perf.Report(false),Color.White,ink,10);
 Align(L(f,20,274,608,68,"تبادل دستی پروتکل، پورت و شمارش موفقیت از پنج آزمون. گزارش‌ها را زیر هم وارد کنید. ورودی جای قبلی را می‌گیرد. ارسال خودکار خاموش است.",paper,ink,10));
 var data=Add(f,new TextBox{Multiline=true,ScrollBars=ScrollBars.Vertical},20,348,608,65,"",Color.White,ink,10);
 var path=Path.Combine(dir,Id(networkName)+".ws1");
 B(f,20,428,190,"نمایش برای کپی",ink,()=>{data.Text=perf.Report(true);data.SelectAll();data.Focus();if(data.Text.Trim()=="WS1")box.Text="هنوز دادهٔ کافی نیست";});
 B(f,225,428,190,"اعمال دادهٔ ورودی",mint,()=>{try{var raw=data.Text.Replace("\r","").Trim();var parsed=Shared(raw);File.WriteAllText(path,raw);perf.shared=parsed;box.Text="آمار وارد شد";}catch{box.Text="آمار معتبر نیست";}});
 B(f,430,428,198,"حذف آمار ورودی",ink,()=>{if(File.Exists(path))File.Delete(path);perf.shared.Clear();data.Clear();box.Text=perf.Report(false);});
 f.ShowDialog(this);}
}
void Schedule(List<Tuple<string,string>> jobs){
 if(testing)return;OpenStats();ReadHealthy();if(activeStrategy==3){if(!resuming)queueSeed=new Random().Next();var random=new Random(queueSeed);for(int k=0;k<jobs.Count;k++)SwapJobs(jobs,k,random.Next(k,jobs.Count));return;}
 if(resuming){for(int k=0;k<swaps.Count;k++){if(swaps[k]<k||swaps[k]>=jobs.Count)throw new Exception("صف نامعتبر");SwapJobs(jobs,k,swaps[k]);}return;}
 swaps.Clear();
 if(perf==null||activeStrategy<1||activeStrategy>2&&activeStrategy<5)return;
 var sorted=jobs.Select((j,i)=>new{index=i,score=(Ultra&&lastHealthy!=""&&JobKey(j)==lastHealthy?100000:0)+(activeStrategy>=5?perf.model.Choose(JobKey(j),0,perf.Merit(JobKey(j))):perf.Merit(JobKey(j)))+(i%Math.Max(1,presets.Length)==0?.01:0)}).OrderByDescending(x=>x.score).Take(512).ToList();
 var pos=Enumerable.Range(0,jobs.Count).ToArray();var ids=(int[])pos.Clone();
 foreach(var item in sorted){int i=swaps.Count,j=pos[item.index];swaps.Add(j);SwapJobs(jobs,i,j);
 int u=ids[i],v=ids[j];ids[i]=v;ids[j]=u;pos[u]=j;pos[v]=i;}
}
void Tune(List<Tuple<string,string>> jobs,int i){
 if(testing||activeStrategy!=2&&activeStrategy<5||perf==null||i>=(Ultra?512:activeStrategy>=5?160:512)||extra.Any(x=>x.StartsWith(i+",",StringComparison.Ordinal)))return;
 int winner=i;double high=-1e9;
 for(int k=i;k<Math.Min(i+48,jobs.Count);k++){
 var key=JobKey(jobs[k]);double score=perf.Merit(key)-(k-i)*.08;if(activeStrategy>=5)score=perf.model.Choose(key,i,score);else if(i%7==6&&!perf.modes.ContainsKey(Insights72.Mode(key)))score+=85;
 if(Ultra){if(i==0&&k==0&&lastHealthy!=""&&key==lastHealthy)score+=100000;
 if(perf.model.change==0&&lastMode9==Insights72.Mode(key)+"~"+jobs[k].Item2)score+=4;}
 if(score>high){high=score;winner=k;}}
 if(winner!=i){SwapJobs(jobs,i,winner);extra.Add(i+","+winner);}
}
List<string> extra=new List<string>();
DateTime onlineSince=DateTime.MinValue;
void LogEvent(string message){
 if(testing||perf==null||previousGood.IndexOf('|')<0)return;
 try{perf.Record(previousGood,0,null,message,onlineSince==DateTime.MinValue?1:Math.Max(1,(long)(DateTime.UtcNow-onlineSince).TotalMilliseconds));}catch{}
 onlineSince=DateTime.MinValue;
}
 static IEnumerable<string> TailRows(string path){
 var q=new Queue<string>(1800);foreach(string l in File.ReadLines(path)){if(q.Count==1800)q.Dequeue();q.Enqueue(l);}return q;
}
void Dashboard(){
 firstGood.Visible=full.Visible=tweaks.Visible=false;
  scanSettings=B(this,334,651,150,"تنظیمات اسکن",mint,()=>{if(running){Notice("تغییر تنظیمات بعد از توقف اسکن امکان‌پذیر است.",Text);return;}Options();});
 scanSettings.UseVisualStyleBackColor=false;scanSettings.Font=new Font("Segoe UI",10,FontStyle.Bold);scanSettings.ForeColor=Color.White;
 var remove=B(this,492,651,140,"حذف نتایج و صف",Color.FromArgb(152,36,64),ClearResults);remove.Font=new Font("Segoe UI",10,FontStyle.Bold);remove.Anchor=AnchorStyles.Bottom|AnchorStyles.Left;scanSettings.Anchor=AnchorStyles.Bottom|AnchorStyles.Left;
 scopeLabel=L(this,334,694,298,25,"",paper,Color.SlateGray,9);scopeLabel.Anchor=scanSettings.Anchor;scopeLabel.TextAlign=ContentAlignment.MiddleCenter;Scope();
 var box=Add(this,new Panel(),28,309,288,44,"",Color.White,ink,11);
 search=Add(box,new TextBox(),14,10,199,26,"",Color.White,ink,11);search.BorderStyle=BorderStyle.None;search.RightToLeft=RightToLeft.Yes;
 L(box,218,3,56,37,"جستجو",Color.White,Color.SlateGray,10);
 var reset=B(this,324,309,116,"بازنشانی",ink,ResetView);
 hints.SetToolTip(reset,"حذف فیلترهای کشور، پروتکل، پورت و جستجو بدون حذف نتایج");
 hints.SetToolTip(search,"نام کشور، شهر، سرور، پروتکل، پورت یا تنظیم");
 hints.SetToolTip(scanSettings,"توقف روی اولین موفقیت و آزمون تنظیمات A تا K");
 var wait=new Timer{Interval=180};wait.Tick+=(s,e)=>{wait.Stop();Filter();};search.TextChanged+=(s,e)=>{wait.Stop();wait.Start();};
 search.KeyDown+=(s,e)=>{if(e.KeyCode==Keys.Escape){search.Clear();e.SuppressKeyPress=true;}};
 KeyPreview=true;KeyDown+=(s,e)=>{if(e.Control&&e.KeyCode==Keys.F){search.Focus();search.SelectAll();e.SuppressKeyPress=true;}};
 table.AutoSizeRowsMode=DataGridViewAutoSizeRowsMode.DisplayedCellsExceptHeaders;
 foreach(int i in new[]{1,2,3}){table.Columns[i].DefaultCellStyle.WrapMode=DataGridViewTriState.True;table.Columns[i].DefaultCellStyle.Font=new Font("Segoe UI",9);}table.RowTemplate.MinimumHeight=62;table.DefaultCellStyle.Padding=new Padding(2,4,2,4);
 table.Columns[6].HeaderText="کشور و سرور";table.Columns[9].HeaderText="تنظیم اتصال";
 table.Columns[6].FillWeight=230;table.Columns[7].FillWeight=184;table.Columns[9].FillWeight=187;
 table.Columns[0].FillWeight=76;table.Columns[1].FillWeight=90;table.Columns[4].FillWeight=72;
 }
 WindSmart(bool test){
 testing=test;Text="WindSmart  9.0";Icon=Icon.ExtractAssociatedIcon(Application.ExecutablePath);ClientSize=new Size(1020,726);StartPosition=FormStartPosition.CenterScreen;BackColor=paper;MinimumSize=new Size(850,610);AutoScaleMode=AutoScaleMode.Dpi;
 var header=Add(this,new Panel(),0,0,1020,78,"",ink,Color.White,10);header.Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Top;
 header.Controls.Add(new PictureBox{Location=new Point(24,16),Size=new Size(46,46),Image=new Icon(Icon,48,48).ToBitmap(),SizeMode=PictureBoxSizeMode.Zoom});L(header,82,10,163,56,"WindSmart",ink,Color.White,21).TextAlign=ContentAlignment.MiddleLeft;
 status=L(header,253,16,400,45,"",ink,Color.Aquamarine,11);status.TextAlign=ContentAlignment.MiddleLeft;
 Button more=null;more=B(header,854,17,136,"بیشتر   ▾",Color.FromArgb(54,58,98),()=>More(more));B(header,690,17,150,"بررسی ارتباط",Color.FromArgb(54,58,98),()=>Work(Diagnose,false));B(header,554,17,126,"شبکه‌های من",Color.FromArgb(54,58,98),Networks);
 var hero=Add(this,new Panel(),28,100,964,130,"",Color.White,ink,10);hero.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;
 title=L(hero,286,13,648,50,"انتخاب بهترین مسیر اتصال",Color.White,ink,19);
 detail=L(hero,269,59,673,54,"تا پایان صف   •   توقف و ادامه از آخرین آزمون",Color.White,Color.SlateGray,11);title.Anchor=detail.Anchor=AnchorStyles.Top|AnchorStyles.Left|AnchorStyles.Right;
 internet=B(hero,24,66,224,"سنجش اینترنت",ink,()=>Work(LocalTest,false));scan=B(hero,24,14,224,"شروع اسکن سریع",mint,()=>StartScan(false));resume=B(hero,24,66,224,"ادامهٔ اسکن قبلی",ink,()=>StartScan(true));resume.Visible=false;
 bar=Add(hero,new ProgressBar(),24,117,916,5,"",paper,mint,10);bar.Anchor=AnchorStyles.Left|AnchorStyles.Right|AnchorStyles.Top;
 count=L(this,782,246,210,56,"۰ مسیر موفق",Color.FromArgb(218,248,237),Color.FromArgb(5,102,76),13);count.TextAlign=ContentAlignment.MiddleCenter;
 Align(title);Align(detail);detail.TextChanged+=(o,e)=>Align(detail);title.TextChanged+=(o,e)=>Align(title);count.RightToLeft=RightToLeft.Yes;Round(count,16);best=L(this,28,246,468,56,"—",Color.White,ink,12);best.TextAlign=ContentAlignment.MiddleCenter;best.AutoEllipsis=true;
  Round(best,16);best.Width=380;var quick=B(this,416,251,196,"اتصال به بهترین مسیر",Color.FromArgb(5,105,82),ConnectBest);
 quick.Font=new Font("Segoe UI",10,FontStyle.Bold);hints.SetToolTip(quick,"بر اساس اولویت انتخابی و نتایج موفق قابل مشاهده");progressCard=L(this,620,246,150,56,"آماده",Color.FromArgb(230,232,255),mint,11);progressCard.TextAlign=ContentAlignment.MiddleCenter;Round(progressCard,16);
 SetupFilters();elapsed=L(header,383,17,160,44,"",ink,Color.White,10);status.Width=130;status.Left=250;status.Font=new Font("Segoe UI",9);status.TextAlign=ContentAlignment.MiddleCenter;status.AutoEllipsis=true;status.RightToLeft=RightToLeft.No;ClockText();var clockTimer=new Timer{Interval=1000};clockTimer.Tick+=(o,e)=>{ClockText();Scope();progressCard.Text=bar.Maximum>0&&(bar.Value>0||scanningNow)?bar.Value+" / "+bar.Maximum+"    "+(int)(100.0*bar.Value/bar.Maximum)+"%":"آماده";};clockTimer.Start();ScanButtons();table=Add(this,new DataGridView(),28,366,964,264,"",Color.White,ink,10);table.Anchor=AnchorStyles.Top|AnchorStyles.Bottom|AnchorStyles.Left|AnchorStyles.Right;
 typeof(DataGridView).GetProperty("DoubleBuffered",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance).SetValue(table,true,null);table.BackgroundColor=Color.White;table.BorderStyle=BorderStyle.None;table.AllowUserToAddRows=table.AllowUserToDeleteRows=table.RowHeadersVisible=table.EnableHeadersVisualStyles=table.MultiSelect=false;table.ReadOnly=true;table.SelectionMode=DataGridViewSelectionMode.FullRowSelect;table.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;table.ColumnHeadersHeight=48;table.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;table.ColumnHeadersDefaultCellStyle.ForeColor=Color.White;table.ColumnHeadersDefaultCellStyle.SelectionBackColor=ink;table.ColumnHeadersDefaultCellStyle.Font=new Font("Segoe UI",9,FontStyle.Bold);table.RowTemplate.Height=44;table.GridColor=paper;table.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;
 table.ColumnHeadersDefaultCellStyle.BackColor=ink;table.ColumnHeadersDefaultCellStyle.Alignment=table.DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleCenter;
 table.DefaultCellStyle.SelectionBackColor=Color.FromArgb(220,222,255);table.DefaultCellStyle.SelectionForeColor=ink;table.AlternatingRowsDefaultCellStyle.BackColor=Color.FromArgb(249,251,253);
 foreach(string h in new[]{"امتیاز","پاسخ","Mbps","ms","پورت","پروتکل","لوکیشن","نتیجه","ثبات IP","تنظیم WG"})table.Columns.Add("c"+table.Columns.Count,h);
 table.Columns[0].ValueType=typeof(double);table.Columns[6].HeaderText="شهر و کشور";table.Columns[6].FillWeight=172;table.Columns[6].DefaultCellStyle.WrapMode=DataGridViewTriState.True;table.Columns[7].DefaultCellStyle.WrapMode=DataGridViewTriState.True;table.Columns[7].DefaultCellStyle.Font=new Font("Segoe UI",9);table.Columns[9].HeaderText="Protocol Tweaks";table.Columns[9].FillWeight=202;table.Columns[9].DefaultCellStyle.WrapMode=DataGridViewTriState.True;table.Columns[9].DefaultCellStyle.Font=new Font("Segoe UI",9);table.RowTemplate.Height=64;table.Columns[6].DefaultCellStyle.Font=new Font("Segoe UI",9);table.Columns[8].DefaultCellStyle.WrapMode=DataGridViewTriState.True;table.Columns[8].DefaultCellStyle.Font=new Font("Segoe UI",9);table.DefaultCellStyle.FormatProvider=CultureInfo.InvariantCulture;table.Columns[5].FillWeight=130;table.Columns[8].ToolTipText="درصد مقایسه‌های بدون تغییر آی‌پی. ۷۵٪ یعنی در ۳ مقایسه از ۴ مقایسه آی‌پی عوض نشده است.";table.Columns[9].ToolTipText="تنظیم Anti-Censorship ثبت‌شده برای همین اتصال در گزارش ویندسکرایب";table.Columns[7].FillWeight=214;table.Columns[7].HeaderText="وضعیت آزمون";table.Columns[7].DisplayIndex=9;table.Columns[6].DisplayIndex=8;
  table.Paint+=(o,e)=>{if(table.Rows.GetRowCount(DataGridViewElementStates.Visible)!=0)return;int cx=table.Width/2,cy=table.Height/2;var g=e.Graphics;g.SmoothingMode=System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
 using(var b=new SolidBrush(Color.FromArgb(237,235,255)))g.FillEllipse(b,cx-24,cy-43,48,48);
 using(var pen=new Pen(mint,3)){pen.StartCap=pen.EndCap=System.Drawing.Drawing2D.LineCap.Round;for(int z=-2;z<=2;z++){int d=11-4*Math.Abs(z);g.DrawLine(pen,cx+z*6,cy-19-d,cx+z*6,cy-19+d);}}
 using(var font=new Font("Segoe UI",12,FontStyle.Bold))TextRenderer.DrawText(g,table.Rows.Count==0?"هنوز مسیری بررسی نشده":"نتیجه‌ای با این فیلتر پیدا نشد",font,new Rectangle(0,cy+13,table.Width,28),ink,TextFormatFlags.HorizontalCenter);
 TextRenderer.DrawText(g,"پس از شروع، نتیجهٔ هر مسیر در این جدول نمایش داده می‌شود",table.Font,new Rectangle(0,cy+46,table.Width,28),Color.SlateGray,TextFormatFlags.HorizontalCenter);};
 tweaks=Add(this,new CheckBox(),374,654,276,44,"آزمون تنظیمات A تا K",paper,ink,10);tweaks.RightToLeft=RightToLeft.Yes;tweaks.Anchor=AnchorStyles.Bottom|AnchorStyles.Left;
 B(this,205,651,121,"لوکیشن‌ها",mint,()=>{Inventory();}).Anchor=AnchorStyles.Left|AnchorStyles.Bottom;
 var connectButton=B(this,28,651,169,"اتصال به ردیف",ink,()=>{if(running||table.CurrentRow==null||!table.CurrentRow.Visible)return;string r=(string)table.CurrentRow.Tag;string label=Convert.ToString(table.CurrentRow.Cells[6].Value);if(Notice("اتصال فعلی تغییر می‌کند. در صورت رسیدن به سقف کلیدهای وایرگارد، قدیمی‌ترین کلید حذف می‌شود. ادامه می‌دهید؟\n"+Describe(r),Text,MessageBoxButtons.YesNo)==DialogResult.Yes){Work(async()=>{exactLabel=label;try{title.Text=await Connect(r)?"اتصال تأیید شد":"اتصال تأیید نشد";detail.Text=label+" / "+r.Split('|')[1];}finally{exactLabel="";}},false);}});connectButton.Anchor=AnchorStyles.Left|AnchorStyles.Bottom;table.CellDoubleClick+=(s,e)=>{if(e.RowIndex>=0&&table.Rows[e.RowIndex].Tag!=null&&!running)connectButton.PerformClick();};
 recover=Add(this,new CheckBox(),658,644,334,35,"بازیابی خودکار پس از قطعی",paper,ink,11);recover.RightToLeft=RightToLeft.Yes;recover.Anchor=AnchorStyles.Bottom|AnchorStyles.Right;
 health=L(this,650,680,342,32,"پایش خاموش است",paper,Color.SlateGray,9);health.Anchor=AnchorStyles.Bottom|AnchorStyles.Right;Align(health);
 recover.CheckedChanged+=(o,e)=>{
 RecoveryReset();
 if(!recover.Checked){Health("پایش خاموش است");health.ForeColor=Color.SlateGray;return;}
 if(testing)return;
 asking=true;
 try{
 if(Notice("برنامه پس از سه گزارش قطعی تلاش می‌کند. تعویض هنگام افت مداوم کیفیت را می‌توانید از تنظیمات اسکن فعال کنید. آزمون کیفیت حدود ۶۴ کیلوبایت در هر سنجش کامل مصرف می‌کند. قطع دستی هم مشمول بازیابی است. در صورت نمایش پیام سقف کلیدهای وایرگارد، قدیمی‌ترین کلید حساب می‌تواند حذف شود.\n"+(rank.Count==0?"بدون سابقهٔ موفق، ویندسکرایب آخرین مسیر یا مسیر پیشنهادی خود را امتحان می‌کند.":"اول شهر دیگری از همان کشور، سپس مسیرهای دارای آی‌پی تکراری و در آخر سایر مسیرها امتحان می‌شوند.")+"\nتقریباً هر ۱۲ ثانیه دسترسی به Cloudflare و در صورت شکست به Google بررسی می‌شود. سه شکست پیاپی هر دو سرویس می‌تواند باعث تغییر مسیر شود. سابقهٔ پنج آی‌پی اخیر هر شهر به‌صورت رمزگذاری‌شده روی این دستگاه نگهداری می‌شود.\nبرای توقف، تیک بازیابی را بردارید. پایش فقط هنگام باز بودن برنامه فعال است.",Text,MessageBoxButtons.YesNo)!=DialogResult.Yes){recover.Checked=false;return;}}
 finally{asking=false;}
 Health("در حال بررسی اتصال…");Poll();};  Dashboard();if(test)return;LoadServerList();
 var tray=new NotifyIcon{Icon=Icon,Text="WindSmart",Visible=true};
 var trayMenu=new ContextMenuStrip{RightToLeft=RightToLeft.Yes};
 Action restore=()=>{Show();WindowState=FormWindowState.Normal;Activate();};
 tray.DoubleClick+=(o,e)=>restore();trayMenu.Items.Add("نمایش برنامه",null,(o,e)=>restore());
 var trayStop=trayMenu.Items.Add("توقف اسکن",null,(o,e)=>{if(scanningNow&&running){stop=true;title.Text="در حال توقف…";}});
 trayMenu.Opening+=(o,e)=>trayStop.Enabled=scanningNow&&running;
 tray.ContextMenuStrip=trayMenu;FormClosed+=(o,e)=>{tray.Visible=false;tray.Dispose();trayMenu.Dispose();};var area=Screen.PrimaryScreen.WorkingArea;if(area.Height<Height)Height=Math.Max(MinimumSize.Height,area.Height);MinimumSize=new Size(1036,610);
 ReadVisits();loadingHistory=true;if(File.Exists(history))foreach(var l in TailRows(history))try{var a=l.Split('\t');Command(a[0].Split('~')[0]);Row(a[0],a[1],a[2]==""?null:a[2].Split(',').Select(v=>double.Parse(v,CultureInfo.InvariantCulture)).ToArray(),false,a.Length>3?a[3]:"",a.Length>4?a[4]:"");}catch{}
 loadingHistory=false;Summary();long last=0;DateTime tick=DateTime.Now;var timer=new Timer{Interval=1200};Action update=()=>{timer.Interval=recover.Checked?1200:3000;var n=Adapter();string caption=n==null?"—":n.Name.Replace("Windscribe","").Trim()+" • UP";if(n!=null){try{long bytes=n.GetIPStatistics().BytesReceived;var now=DateTime.Now;if(last>0&&bytes>=last)caption+="\n"+((bytes-last)*8e-6/Math.Max(.1,(now-tick).TotalSeconds)).ToString("F2")+" Mbps";last=bytes;tick=now;}catch{last=0;}}if(status.Text!=caption)status.Text=caption;Poll();};timer.Tick+=(o,e)=>update();update();timer.Start();
 FormClosed+=(o,e)=>{if(perf!=null)perf.Dispose();};FormClosing+=(o,e)=>{if(running){stop=true;e.Cancel=true;title.Text="در حال توقف، سپس دوباره پنجره را ببندید";}};
 Shown+=(o,e)=>{Changes(true);if(!File.Exists(intro))Guide();};}
 async Task Test(){var checkSites=SiteList("Finland - Helsinki - Tram (10 Gbps)\nFinland - Helsinki - Another\nUS Central - Atlanta - Peachtree\nUS East - Boston - Unavailable (Disabled)");IndexSites(checkSites);if(checkSites.Count!=3||!MatchRoute(checkSites[0]+"|udp:80","Connect state: Connected: Helsinki - Tram\nProtocol: UDP 80")||MatchRoute(checkSites[1]+"|udp:80","Connect state: Connected: Helsinki - Tram\nProtocol: UDP 80")||Command(checkSites[0]+"|udp:80")!="connect \"Tram\" udp:80")throw new Exception("Exact location");Console.WriteLine("Exact servers OK");if(!NewRelease("",true,new Version("6.4"))||NewRelease("",false,new Version("6.4"))||NewRelease("6.4",true,new Version("6.4"))||!NewRelease("6.4",true,new Version("6.5")))throw new Exception("release");if(Environment.GetCommandLineArgs().Contains("--preview")){Changes(false);Options();}if(Environment.GetCommandLineArgs().Length>4){var path=Environment.GetCommandLineArgs()[4];var found=Tweak(path,"Amsterdam|stealth:443","Netherlands • Amsterdam • Stolen Cheese",0);Console.WriteLine("Latest local match "+found);if(Tweak(path,"Amsterdam|udp:80","",0)!=""||Tweak(path,"Paris|stealth:443","",0)!=""||Tweak(path,"Amsterdam|stealth:443","Netherlands • Amsterdam • Different",0)!="")throw new Exception("stale config");}if(Environment.GetCommandLineArgs().Length>3){using(var b=new Bitmap(Environment.GetCommandLineArgs()[3])){if(Prompt.Locate(b).IsEmpty)throw new Exception("template");}using(var b=new Bitmap(343,324)){if(!Prompt.Locate(b).IsEmpty)throw new Exception("blank");}Console.WriteLine("Preferred screenshot + negative control OK");}
 if(NickCommand("Helsinki|tcp:443","Finland • Helsinki • Tram")!="connect \"Tram\" tcp:443"||!GoodPort("443")||GoodPort("0")||GoodPort("99999"))throw new Exception("nickname port");if(!MatchRoute("Amsterdam|stealth:443","*Connect state: Connected: Amsterdam - Stolen Cheese\nProtocol: Stealth:443"))throw new Exception("asterisk");if(!MatchRoute("Frankfurt|tcp:443","Connect state: Connected: Frankfurt - Wurstchen\nProtocol: TCP:443"))throw new Exception("nickname");string manualTest="Connect state: Connected: Athens - Odeon\nProtocol: UDP:80";Passive(manualTest);Passive(manualTest);if(table.Rows.Count!=1||!table.Rows[0].Cells[6].Value.ToString().Contains("Odeon")||!rank.ContainsKey("Athens|udp:80"))throw new Exception("manual");countries.Add("US");Filter();if(table.Rows[0].Visible)throw new Exception("country");countries.Clear();Filter();Row("Atlanta|udp:80","وصل نشد",null,false);onlyGood.Checked=true;if(table.Rows.Cast<DataGridViewRow>().Count(x=>x.Visible)!=1||!table.Rows.Cast<DataGridViewRow>().Single(x=>x.Visible).Tag.ToString().StartsWith("Athens"))throw new Exception("successful only");onlyGood.Checked=false;if(!ServerLabel("Connect state: Connected: Atlanta - Peachtree").Contains("US Central • Atlanta • Peachtree"))throw new Exception("region");call=x=>manualTest;measure=()=>new double[]{111,8,5};await Assess(manualTest);if(!rank.ContainsKey("Athens|udp:80")||rank["Athens|udp:80"]<=1)throw new Exception("missing benchmark");Console.WriteLine("Manual measurement + filters OK");if(Decode("ports udp","","443, 80",0)!="443, 80")throw new Exception();try{Decode("locations","Aborting: app did not start in time","",0);throw new Exception("missed");}catch(Exception e){if(!e.Message.Contains("ارتباط"))throw;}string current="";int tries=0;
 call=a=>{if(a=="locations")return "City  Nickname\nBerlin  Alpha\nParis  Beta";if(a.StartsWith("ports "))return "443, 80";if(a=="status")return current;if(a.StartsWith("connect ")){tries++;var x=a.Split('"');current="Connection status: Connected\nLocation: "+x[1]+"\nProtocol: "+x[2].Trim();return "OK";}throw new Exception();};
 measure=()=>{if(live==null)throw new Exception("missing live row");return new double[]{50,20,5};};await Sweep();
 if(tries!=24||rank.Count!=24||table.Rows.Count!=24||MatchRoute("Beta|tcp:80","Connected: Alpha\nProtocol: tcp:80"))throw new Exception("Test failed "+tries+" "+rank.Count);
  if(Stability(new List<string>{"a","b"})!=50||Stability(new List<string>{"a"})!=-1||VpnIp("VPN IP: 192.0.2.1")!="192.0.2.1")throw new Exception(); Console.WriteLine("search rows: "+string.Join(",",table.Rows.Cast<DataGridViewRow>().Select(z=>Convert.ToString(z.Cells[6].Value)).Distinct()));search.Text="443";Filter();if(table.Rows.GetRowCount(DataGridViewElementStates.Visible)!=12)throw new Exception("Search live count "+table.Rows.GetRowCount(DataGridViewElementStates.Visible));ResetView();if(table.Rows.GetRowCount(DataGridViewElementStates.Visible)!=24)throw new Exception("Reset results");Console.WriteLine("24 combinations, live search and reset OK");resuming=true;resumeIndex=21;int countBefore=tries;await Sweep();if(tries-countBefore!=3||bar.Value!=24)throw new Exception("resume failed");resuming=false;tries=24;running=true;filterProtocol="tcp";queryPort="80";Filter();if(table.Rows.Cast<DataGridViewRow>().Any(x=>x.Visible&&!x.Tag.ToString().Contains("|tcp:80")))throw new Exception("live filter");filterProtocol=queryPort="";running=false;Filter();Console.WriteLine("Resume index and live filter OK");firstGood.Checked=true;await Sweep();if(tries!=25||table.Rows.Count!=1)throw new Exception("first");firstGood.Checked=false;var original=call;call=a=>"failed";if(await Connect("Berlin|tcp:443")||failure!="وصل نشد")throw new Exception("failure");if(State("Connect state: Disconnected")!=-1)throw new Exception("disconnect");call=original;Console.WriteLine("Failure and disconnect OK");int cancelCount=0;call=a=>{if(a.StartsWith("connect ")&&cancelCount++==0)throw new Exception("Cancelled");return original(a);};await Sweep();if(cancelCount!=24||rank.Count!=23||table.Rows.Count!=24)throw new Exception("cancel");call=original;Console.WriteLine("Cancel then next 23 OK");tweaks.Checked=true;await Sweep();if(rank.Count!=64||table.Rows.Cast<DataGridViewRow>().Count(row=>row.Cells[9].Value.ToString().StartsWith("Test "))!=44)throw new Exception("preset matrix");Console.WriteLine("11 presets x 2 cities x 2 ports OK");tweaks.Checked=false;
 string sample="Connect state: Connected: Frankfurt\nProtocol: OpenVPN UDP:443";
 call=a=>a=="status"?sample:Decode(a,"","",0);await Catalog();if(!fallback||names.Count!=2||modes.Count!=36)throw new Exception("Cache "+names.Count+"/"+modes.Count);catalogSites=new string[0];
 await Catalog();
 if(!fallback||names.Count<90||modes.Count!=36||!MatchRoute("Frankfurt|udp:443",sample)||MatchRoute("Berlin|udp:443",sample)||State("Connect state: Disconnected")!=-1)throw new Exception("GUI fallback failed "+names.Count+"/"+modes.Count);
 await CheckRecovery();var mock=string.Join("\n",Enumerable.Range(1,199).Select(n=>"Test Country - Test City - Server "+n));call=a=>a=="locations"?mock:knownPorts[a.Substring(6)];stop=false;await Catalog();if(names.Count!=199||modes.Count!=36||fallback||names.Distinct().Count()!=199)throw new Exception("catalog matrix");Console.WriteLine("199 x 36 test matrix OK");if(Environment.GetCommandLineArgs().Contains("--preview"))Guide();if(Environment.GetCommandLineArgs().Contains("--preview"))Notice("ارتباط با ویندسکرایب برقرار نشد. برنامه را باز کنید و دوباره امتحان کنید.\nWindscribe CLI   •   Connection timeout",Text,MessageBoxButtons.OK,MessageBoxIcon.Error);Console.WriteLine(names.Count+" cities x "+modes.Count+" default modes; GUI empty ack + status OK"); table.Rows.Clear();rank.Clear();count.Text="۰ مسیر موفق";best.Text="—";title.Text="انتخاب بهترین مسیر اتصال";detail.Text="تا پایان صف   •   توقف و ادامه از آخرین آزمون";bar.Value=0;status.Text="WindSmart    /    Preview";if(Environment.GetCommandLineArgs().Contains("--preview"))using(var bmp=new Bitmap(Width,Height)){DrawToBitmap(bmp,new Rectangle(0,0,Width,Height));bmp.Save("work/v4.png");scan.BackColor=Color.FromArgb(179,22,58);scan.Text="■   توقف اسکن";title.Text="نمونهٔ نمای زنده";detail.Text="داده‌های شبیه‌سازی‌شده";lastSeen=measuredSession="";measure=()=>new double[]{111,8,5};call=x=>manualTest;Passive(manualTest);await Assess(manualTest);if(table.Rows[0].Cells[2].Value.ToString()!="8.00")throw new Exception("preview metrics");Row("Amsterdam|stealth:443","موفق • اتصال",null,false,"Netherlands • Amsterdam • Stolen Cheese","J - Iran Junk Packets");Row("Berlin|wireguard:443~J - Iran Junk Packets","موفق",new double[]{92,17.1,5,100},false);config="K - UAE";BeginLive("Vienna|wireguard:443");Sample(live,3,3,108,0);DrawToBitmap(bmp,new Rectangle(0,0,Width,Height));bmp.Save("work/windows64.png");}}
 [STAThread] static void Main(string[] args){
 Application.EnableVisualStyles();bool test=args.Contains("--test");var f=new WindSmart(test);
 if(test)f.Shown+=async(o,e)=>{try{await f.Test();}catch(Exception x){Console.WriteLine(x);Environment.ExitCode=1;}finally{f.Close();}};
 Application.Run(f);}
}































