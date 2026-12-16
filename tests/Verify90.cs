using System;
using System.IO;
using System.Reflection;
using System.Linq;
using System.Collections.Generic;
using System.Windows.Forms;
class Verify72{
 [STAThread]static void Main(){
 var t=Assembly.LoadFrom("Windows/WindSmart-9.0.exe").GetType("WindSmart");
 var type=t.GetNestedType("Insights72",BindingFlags.NonPublic);
 string dir=Path.GetFullPath("tests/check72-"+Guid.NewGuid().ToString("N"));
 var src=File.ReadAllLines("tests/sites66.txt").SelectMany(place=>File.ReadAllLines("tests/modes90.txt").Select(mode=>place+"|"+mode)).ToArray();
 var target=src[5432];var sample=new double[]{95,28,5,100,10,1100};
 Func<string,object> open=n=>Activator.CreateInstance(type,dir,n);
 var perf=open("آزمایش");
 for(int i=0;i<6;i++)type.GetMethod("Record").Invoke(perf,new object[]{target,1100L,sample,"ok",0L});
 ((IDisposable)perf).Dispose();perf=open("آزمایش");
  var forecast=t.GetNestedType("Forecast",BindingFlags.NonPublic);
 var token=(string)forecast.GetMethod("Token").Invoke(null,new object[]{"Finland • Helsinki • Tram|wireguard:80"});
 Console.WriteLine("WS2 "+token);
 var transfer=(string)type.GetMethod("Exchange").Invoke(perf,null);
 var parsed=(Dictionary<string,double>)forecast.GetMethod("Parse").Invoke(null,new object[]{transfer});
 if(parsed.Count!=1||transfer.Contains("آزمایش"))throw new Exception("WS2");
 var model=type.GetField("model").GetValue(perf);
 Func<string,double,double,bool> warn=(id,r,ms)=>(bool)forecast.GetMethod("Warn").Invoke(model,new object[]{id,r,ms});
 if(warn("a",30,90)||warn("a",17,180)||!warn("a",9,350)||warn("z",5,700))throw new Exception("trend");
 var output=(string)type.GetMethod("Report").Invoke(perf,new object[]{true});Console.WriteLine(output);
 if(!output.Contains(",6,6")||output.Contains("آزمایش"))throw new Exception("export");
 var other=open("B");if(((string)type.GetMethod("Report").Invoke(other,new object[]{true})).Length>4)throw new Exception("network mix");((IDisposable)other).Dispose();
 var share=t.GetMethod("Shared",BindingFlags.Static|BindingFlags.NonPublic);share.Invoke(null,new object[]{output});
 const BindingFlags b=BindingFlags.Instance|BindingFlags.NonPublic;
 var app=t.GetConstructor(b,null,new[]{typeof(bool)},null).Invoke(new object[]{true});
 t.GetField("dir",BindingFlags.NonPublic|BindingFlags.Static).SetValue(null,dir);t.GetField("networkName",b).SetValue(app,"آزمایش");t.GetField("perf",b).SetValue(app,perf);t.GetField("activeStrategy",b).SetValue(app,6);t.GetField("testing",b|BindingFlags.Static).SetValue(app,false);
 var jobs=src.Select(x=>Tuple.Create(x,"—")).ToList();
 var timer=System.Diagnostics.Stopwatch.StartNew();
 t.GetMethod("Schedule",b).Invoke(app,new object[]{jobs});
 Console.WriteLine("Scheduling "+jobs.Count+" routes "+timer.ElapsedMilliseconds+" ms");
 if(jobs[0].Item1!=target||jobs.Distinct().Count()!=src.Length)throw new Exception("rank");
  var tune=t.GetMethod("Tune",b);
 for(int k=0;k<512;k++)tune.Invoke(app,new object[]{jobs,k});
  var n1=jobs.ToArray();
 const BindingFlags st=BindingFlags.Static|BindingFlags.NonPublic;
 if(!(bool)t.GetMethod("Stable9",st).Invoke(null,new object[]{110d,100d})||(bool)t.GetMethod("Stable9",st).Invoke(null,new object[]{300d,100d}))throw new Exception("parallel");
 if(!(bool)t.GetMethod("Healthy9",st).Invoke(null,new object[]{sample}))throw new Exception("quality");
 t.GetMethod("SaveHealthy9",b).Invoke(app,new object[]{src[6500]});
 var more=src.Select(x=>Tuple.Create(x,"—")).ToList();
 var backup=new List<int>((List<int>)t.GetField("swaps",b).GetValue(app));
 t.GetMethod("Schedule",b).Invoke(app,new object[]{more});
 if(more[0].Item1!=src[6500])throw new Exception("last healthy");
 var filtered=src.Take(100).Select(x=>Tuple.Create(x,"—")).ToList();
 t.GetMethod("Schedule",b).Invoke(app,new object[]{filtered});
 if(filtered.Count!=100||filtered.Any(x=>x.Item1==src[6500]))throw new Exception("scope");
 t.GetField("swaps",b).SetValue(app,backup);
 Console.WriteLine("Ultra: quality, stable probes, last healthy, filters OK");
 t.GetField("resuming",b).SetValue(app,true);
 var again=src.Select(x=>Tuple.Create(x,"—")).ToList();
 t.GetMethod("Schedule",b).Invoke(app,new object[]{again});
  foreach(string row in (List<string>)t.GetField("extra",b).GetValue(app)){
 var parts=row.Split(',');int a=int.Parse(parts[0]),z=int.Parse(parts[1]);var x=again[a];again[a]=again[z];again[z]=x;}
 if(!again.SequenceEqual(n1))throw new Exception("resume");
  t.GetField("activeStrategy",b).SetValue(app,3);t.GetField("resuming",b).SetValue(app,false);
 var shuffled=src.Select(x=>Tuple.Create(x,"—")).ToList();var shuffled2=shuffled.ToList();
 t.GetMethod("Schedule",b).Invoke(app,new object[]{shuffled});
 t.GetField("resuming",b).SetValue(app,true);t.GetMethod("Schedule",b).Invoke(app,new object[]{shuffled2});
 if(!shuffled.SequenceEqual(shuffled2)||shuffled.Distinct().Count()!=src.Length)throw new Exception("random resume");
 var mix=(Dictionary<string,double>)share.Invoke(null,new object[]{"WS1\ntcp:443,8,7\nWS1\ntcp:443,8,1"});
 if(mix["tcp:443"]!=0)throw new Exception("import");
 ((IDisposable)t.GetField("perf",b).GetValue(app)).Dispose();((Form)app).Dispose();Console.WriteLine("SQLite, network isolation, warm priority, permutation, resume OK");
 }}





