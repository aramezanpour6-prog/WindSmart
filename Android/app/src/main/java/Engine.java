package app.windsmart.monitor;
import android.app.*;
import android.content.*;
import android.net.*;
import android.os.*;
import com.wireguard.android.backend.*;
import com.wireguard.config.Config;
import java.util.*;
import java.util.concurrent.*;
import java.io.*;
import java.net.*;
import javax.net.ssl.HttpsURLConnection;
public final class Engine implements Tunnel,Runnable {
 static volatile Engine instance;
 static void clear(Context c){
 SharedPreferences main=c.getSharedPreferences("history",0);
 SharedPreferences.Editor m=main.edit().remove("log").remove("log2").remove("last").remove("salt");
 for(String k:main.getAll().keySet())if(k.startsWith("ip:"))m.remove(k);m.commit();
 SharedPreferences.Editor ed=Profiles.prefs(c).edit().putInt("cursor",0).putLong("duration",0).remove("health").remove("state");
 for(String id:Profiles.ids(c))ed.remove("score"+id).remove("rate"+id).remove("res"+id);
 ed.putLong("updated",System.currentTimeMillis()).commit();
 }
 static final String CHANNEL="windsmart.tunnels";
 final GoBackend.VpnService service;
 final SharedPreferences p;
 GoBackend backend;
 volatile boolean stop,up;
 volatile String active="",stage="";
 volatile long started;
 volatile boolean scanning;
 final String mode;
 final String[] ids;
 final double[] scores,rates;
 final long[] blocked;
 int failures=0;
 long lastMove;
 public String getName(){return "WindSmart";}
 public void onStateChange(Tunnel.State state){up=state==Tunnel.State.UP;}
 Engine(GoBackend.VpnService s,String m){service=s;mode=m;p=Profiles.prefs(s);ids=Profiles.ids(s);scores=new double[ids.length];rates=new double[ids.length];blocked=new long[ids.length];}
 static boolean running(){return instance!=null;}
 public static synchronized void command(GoBackend.VpnService s,Intent i){
  if(i==null||i.getAction()==null){if(instance==null)s.stopSelf();return;}
  if("stop".equals(i.getAction())){if(instance!=null)instance.stop=true;else s.stopSelf();return;}
  if(instance!=null)return;
  String m=i.getAction();
  if(!("scan".equals(m)||"resume".equals(m)||m.startsWith("one:"))){s.stopSelf();return;}
  Engine e=new Engine(s,m);instance=e;
  try{NotificationManager n=s.getSystemService(NotificationManager.class);n.createNotificationChannel(new NotificationChannel(CHANNEL,"WindSmart VPN",NotificationManager.IMPORTANCE_LOW));e.message("آماده‌سازی مسیرها");new Thread(e,"WS-VPN").start();}
  catch(Exception x){instance=null;e.p.edit().putString("state","اندروید اجرای سرویس را نپذیرفت").apply();s.stopSelf();}
 }
 public static void destroyed(GoBackend.VpnService s){if(instance!=null&&instance.service==s)instance.stop=true;}
 public static void revoked(GoBackend.VpnService s){destroyed(s);}
 void message(String text){
  stage=text;
  PendingIntent open=PendingIntent.getActivity(service,1,new Intent(service,Main.class),PendingIntent.FLAG_IMMUTABLE|PendingIntent.FLAG_UPDATE_CURRENT);
  PendingIntent end=PendingIntent.getService(service,2,new Intent(service,GoBackend.VpnService.class).setAction("stop"),PendingIntent.FLAG_IMMUTABLE);
  Notification n=new Notification.Builder(service,CHANNEL).setSmallIcon(service.getResources().getIdentifier("notif","drawable",service.getPackageName())).setContentTitle("WindSmart").setContentText(text).setOngoing(true).setOnlyAlertOnce(true).setContentIntent(open).addAction(new Notification.Action.Builder((android.graphics.drawable.Icon)null,"قطع و توقف",end).build()).build();
  if(!stop)service.startForeground(416,n);
 }
 static long now(){return SystemClock.elapsedRealtime();}
 void pause(int millis)throws InterruptedException{long limit=now()+millis;while(!stop&&now()<limit)Thread.sleep(Math.min(200,Math.max(1,limit-now())));}
 void down(){
  try{if(backend!=null&&up)backend.setState(this,State.DOWN,null);}catch(Exception ignored){}
  active="";
 }
 void attach(int index)throws Exception{
  if(stop||android.net.VpnService.prepare(service)!=null)throw new IOException();
  Config cfg=Profiles.get(service,ids[index]);down();if(stop)return;
  active=ids[index];message("در حال اتصال • "+Profiles.name(service,active));
  backend.setState(this,State.UP,cfg);
 }
 Network network()throws Exception{
  ConnectivityManager cm=service.getSystemService(ConnectivityManager.class);
  for(int n=0;n<24&&!stop&&up;n++){
   Network net=cm.getActiveNetwork();NetworkCapabilities cap=cm.getNetworkCapabilities(net);
   if(cap!=null&&cap.hasTransport(NetworkCapabilities.TRANSPORT_VPN))return net;
   pause(100);}
  throw new IOException();
 }
 double fetch(Network net,int bytes)throws Exception{
  if(stop||!up)throw new IOException();
  HttpsURLConnection h=(HttpsURLConnection)net.openConnection(new URL("https://speed.cloudflare.com/__down?bytes="+bytes+"&id="+System.nanoTime()));
  h.setConnectTimeout(bytes==1?2300:2600);h.setReadTimeout(bytes==1?2300:2600);h.setUseCaches(false);h.setInstanceFollowRedirects(false);
  long st=System.nanoTime();
  try{if(h.getResponseCode()!=200)throw new IOException();try(InputStream in=h.getInputStream()){
  byte[] buf=new byte[8192];int sum=0,k;
  while(!stop&&sum<=bytes&&(k=in.read(buf))!=-1)sum+=k;
  if(sum!=bytes||!up||stop)throw new IOException();
  return Math.max(.1,(System.nanoTime()-st)/1e6);}}
  finally{h.disconnect();}
 }
 static class Result {double speed,ms,score;int good;String cause="بدون پاسخ";}
 Result sample(int index){
  Result r=new Result();
  try{
   Network net=network();String name=Profiles.name(service,ids[index]);
   List<Double> delay=new ArrayList<>();
   for(int i=1;i<=3&&!stop;i++){
    message(name+" • پاسخ "+i+"/3");
    try{delay.add(fetch(net,1));}catch(Exception x){if(i==2&&delay.isEmpty())break;}
   }
   if(delay.isEmpty()){r.cause="پاسخ اینترنت دریافت نشد";return r;}
   Collections.sort(delay);r.good=delay.size();r.ms=delay.get(r.good/2);
   message(name+" • سرعت دانلود");
   try{r.speed=262.144/fetch(net,32768);}catch(Exception x){r.cause="دانلود ناموفق";return r;}
   if(backend.getStatistics(this).totalRx()==0){r.cause="تونل تأیید نشد";return r;}
   r.score=Policy.score(r.speed,r.good,r.ms);r.cause=r.score>0?"موفق":"ناپایدار";
  }catch(Exception x){r.cause="خطای ارتباط";}
  return r;
 }
 void record(int i,Result r){
  String key=ids[i];scores[i]=r.score;rates[i]=r.speed;
  p.edit().putFloat("score"+key,(float)r.score).putFloat("rate"+key,(float)r.speed).putString("res"+key,String.format(Locale.US,"%s    •    %d/3\n%.2f Mbps    ·    %.0f ms    ·    %.1f/100",r.cause,r.good,r.speed,r.ms,r.score)).putLong("updated",System.currentTimeMillis()).apply();
 }
 int best(int except){return Policy.next(scores,blocked,except,now());}
 boolean tryRoute(int n){
  Result result=new Result();result.cause="اتصال برقرار نشد";
  try{attach(n);if(!stop)result=sample(n);}catch(Exception x){result.cause="خطای راه‌اندازی تونل";}
  if(stop)return false;
  record(n,result);
  if(result.score<=0){blocked[n]=now()+120000;down();return false;}
  return true;
 }
 int scan(){PowerManager.WakeLock cpu=service.getSystemService(PowerManager.class).newWakeLock(PowerManager.PARTIAL_WAKE_LOCK,"WindSmart:FileScan");cpu.setReferenceCounted(false);try{return scanFiles(cpu);}finally{if(cpu.isHeld())cpu.release();}} int scanFiles(PowerManager.WakeLock cpu){
  scanning=true;
  boolean resume="resume".equals(mode);
  int from=Policy.cursor(p.getInt("cursor",0),ids.length,resume);
  if(!resume){clear(service);Arrays.fill(scores,0);Arrays.fill(rates,0);SharedPreferences.Editor ed=p.edit().putInt("cursor",0).putLong("duration",0);
   for(String id:ids)ed.remove("score"+id).remove("res"+id).remove("rate"+id);ed.putLong("updated",System.currentTimeMillis()).commit();}
  started=now()-(resume?p.getLong("duration",0):0);int keep=-1;
  for(int i=from;i<ids.length&&!stop;i++){
   cpu.acquire(120000L);boolean success=tryRoute(i);
   if(stop)break;
   p.edit().putInt("cursor",i+1).putLong("duration",now()-started).commit();
   if(success&&p.getBoolean("first",false)){keep=i;break;}
   down();
  }
  p.edit().putLong("duration",now()-started).apply();scanning=false;
  if(stop)return -1;
  if(keep>=0)return keep;
  if(p.getBoolean("best",true)){
   for(int k=0;k<ids.length&&!stop;k++){int b=best(-1);if(b<0)break;if(tryRoute(b))return b;}}
  return -1;
 }
 void watch(int index)throws Exception{
  lastMove=now();
  while(!stop&&index>=0){
   boolean auto=p.getBoolean("guard",false);
   message(Profiles.name(service,ids[index])+(auto?" • پایش کیفیت":" • متصل"));
   if(!auto){if(!up)break;pause(4000);continue;}
      int delay=failures>0?6000:60000;
   boolean dead=false;boolean downTwice=false;
   for(int waited=0;!stop&&waited<delay;waited+=1500){
    pause(Math.min(1500,delay-waited));
    if(stop||!p.getBoolean("guard",false))break;
    if(!up||!Main.vpn(service)){pause(900);if(!up||!Main.vpn(service)){dead=true;downTwice=true;break;}}
    if(waited%12000==10500){
     try{fetch(network(),1);}catch(Exception failed){dead=true;break;}
    }
   }
   if(stop)break;if(!p.getBoolean("guard",false))continue;
   Result r=sample(index);
   if(stop)break;
   boolean low=Policy.slow(r.speed,r.good,r.ms,rates[index],p.getFloat("minimum",0.5f));
   failures=low?failures+1:0;
   p.edit().putString("health",String.format(Locale.US,"%.2f Mbps  ·  %d/3  ·  %.0f ms",r.speed,r.good,r.ms)).apply();
   if(!p.getBoolean("guard",false)||stop)continue;if(!(downTwice&&r.good==0)&&!(dead&&r.good==0&&failures>=2)&&!Policy.shouldMove(failures,now()-lastMove,true))continue;
   int old=index;
   int alt=best(old);
   if(alt<0){message("مسیر موفق جایگزین ندارید");if(dead&&r.good==0&&now()-lastMove>30000){if(!tryRoute(old))break;lastMove=now();}continue;}
   blocked[old]=now()+240000;
   index=-1;
   while(alt>=0&&!stop){
    if(tryRoute(alt)){index=alt;break;}alt=best(old);
   }
   if(index<0&&!stop&&tryRoute(old))index=old;
   failures=0;lastMove=now();
  }
 }
 public void run(){
  String end="پایان بررسی";
  try{
   backend=new GoBackend(service);
   for(int i=0;i<ids.length;i++){scores[i]=p.getFloat("score"+ids[i],0);rates[i]=p.getFloat("rate"+ids[i],0);}
   int index=-1;
   if(mode.startsWith("one:")){int i=Arrays.asList(ids).indexOf(mode.substring(4));if(i>=0&&tryRoute(i))index=i;}
   else index=scan();
   if(index>=0&&!stop)watch(index);
   else if(best(-1)<0)end="اتصال قابل استفاده پیدا نشد";
  }catch(Exception|LinkageError x){end="راه‌اندازی VPN ناموفق بود. مجوز و فایل‌ها را بررسی کنید.";}
  finally{
   down();p.edit().putString("state",stop?"متوقف شد":end).remove("health").apply();service.stopForeground(true);service.stopSelf();instance=null;
  }
 }
}


