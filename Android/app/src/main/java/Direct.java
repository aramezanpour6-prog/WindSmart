package app.windsmart.monitor;
import android.accessibilityservice.AccessibilityService;
import android.view.accessibility.AccessibilityEvent;
import android.view.accessibility.AccessibilityNodeInfo;
import android.graphics.Rect;
import android.os.*;
import android.content.*;
import android.app.*;
import android.net.*;
import java.util.*;
import java.io.*;
import java.net.*;
import javax.net.ssl.HttpsURLConnection;
import java.util.concurrent.*;
import java.util.regex.*;
import org.json.*;

public final class Direct extends AccessibilityService {
 static final String PKG="com.windscribe.vpn";
 static final String[] PROTOCOLS={"WireGuard","IKEv2","UDP","TCP","Stealth","WStunnel"};
 static final String[] TYPES={"همهٔ تنظیمات","فعلی","Auto","Disabled","Enabled"};
 static final String[] ROUTES={"فعلی","همه","Auto","Regular","Alternate"};
 static final String[] PORTS={"443,80,53,123,1194,65142","500","443,80,53,123,1194,54783","443,587,21,22,80,123,143,3306,8080,54783,1194","443,587,21,22,80,123,143,3306,8080,54783,8443","443"};
 static volatile Direct service;
 static volatile boolean working,cancelled;
 static volatile String progress="";
 static volatile long start;
 static SharedPreferences prefs(Context c){return c.getSharedPreferences("windDirect",0);}
 static class Halt extends RuntimeException{Halt(String msg){super(msg);}}
 static class Unavailable extends RuntimeException{Unavailable(String m){super(m);}}
 static String clean(CharSequence x){return x==null?"":x.toString().replaceAll("[\\p{Cf}\\s|]+"," ").trim();}
 static String lower(String s){return s.toLowerCase(Locale.ROOT);}
 static boolean equal(String s,String t){return clean(s).equalsIgnoreCase(clean(t));}
 static String canonical(String s){return lower(clean(s)).replaceAll("[^a-z0-9]","");}
 static long now(){return SystemClock.elapsedRealtime();}
 static volatile int pending;
 SharedPreferences store;
 boolean first,continueOn,watch,notification;


 String lastStage="";
 long lastNote;
 ArrayList<String> places=new ArrayList<>(),modes=new ArrayList<>(),variants=new ArrayList<>();
 volatile boolean active;
 protected void onServiceConnected(){super.onServiceConnected();store=prefs(this);service=this;}
 volatile long lastChange;
 final Object eventLock=new Object();
 Scout scout;Metrics metrics;
 boolean predictive(){return strategy>=5;}
 boolean ultra(){return strategy==6;}
 int horizon(){return Ultra.horizon(strategy);}
 int healthyId=-1;
 void healthyStart(){
  healthyId=-1;
  if(!ultra()||orderVersion!=3)return;
  String path=store.getString("healthy8:"+profile,"");
  long age=System.currentTimeMillis()-store.getLong("healthyTime8:"+profile,0);
  if(age<0||age>604800000)return;
  String[] p=path.split("\\t",-1);if(p.length!=3)return;
  int a=places.indexOf(p[0]),b=modes.indexOf(p[1]),c=variants.indexOf(p[2]);
  if(a>=0&&b>=0&&c>=0)healthyId=Adaptive.inverse(a,b,c,places.size(),modes.size(),variants.size());
 }
 double bonus(String[] j){return ultra()&&scout.change==0&&j[1].equals(fixedMode)&&j[2].equals(fixedVariant)&&!fixedReadback.isEmpty()?4:0;}
 void waitEvent(int limit){
  check();
  synchronized(eventLock){try{eventLock.wait(Math.max(1,limit));}catch(InterruptedException e){Thread.currentThread().interrupt();throw new Halt("متوقف شد");}}
  check();
 }
 void syncHints(){
  String payload=store.getString("routes7:"+profile,"");
  if(payload.isEmpty())return;
  Map<String,Double> map;
  try{map=Scout.parse(payload);}catch(IllegalArgumentException ex){return;}
  for(int a=0;a<places.size();a++)for(int b=0;b<modes.size();b++){
   if(b==0)check();
   String route=Scout.portable(new String[]{places.get(a),modes.get(b)});
   Double credit=map.get(Scout.token(route));
   if(credit!=null){
    scout.hints.put(route,credit);
    learn.warm.add(Adaptive.inverse(a,b,0,places.size(),modes.size(),variants.size()));
   }
  }
 }
 public void onAccessibilityEvent(AccessibilityEvent e){if(active&&PKG.contentEquals(clean(e.getPackageName()))){synchronized(eventLock){lastChange=now();eventLock.notifyAll();}}}
 void settle(long before,int max){
  long began=now();while(now()-began<max){
   if(lastChange>before&&now()-began>=160&&now()-lastChange>=95)return;
   if(predictive())waitEvent((int)Math.min(95,Math.max(1,max-(now()-began))));else delay(30);
  }
 }
 public void onInterrupt(){if(active)cancelled=true;}
 public boolean onUnbind(Intent i){if(service==this){service=null;if(active)cancelled=true;releaseScreen();}return super.onUnbind(i);} public void onRebind(Intent i){super.onRebind(i);store=prefs(this);service=this;} public void onDestroy(){if(active)cancelled=true;releaseScreen();if(service==this)service=null;super.onDestroy();}
 static synchronized boolean begin(boolean resume,boolean inventory){
  Direct d=service;if(d==null||working||Engine.running()||Main.busy)return false;
  working=true;cancelled=false;progress="در انتظار صفحهٔ اصلی ویندسکرایب";start=now();
  d.active=true;d.continueOn=resume;d.notification=false;
  new Thread(()->d.runPlan(inventory),"WS-Direct").start();return true;
 }
 static void stopScan(){cancelled=true;Direct d=service;if(d!=null&&working){progress="در حال توقف اسکن…";d.notifyScan(progress,false);}}
 void check(){if(screenLock!=null&&now()>=renewal)keepScreen();if(cancelled||!active||service!=this)throw new Halt("متوقف شد");}
 void delay(int ms){check();try{Thread.sleep(ms);}catch(InterruptedException e){throw new Halt("متوقف شد");}check();}
 static final class N{
  final AccessibilityNodeInfo node;
  final String id,text,desc,state;
  final Rect box=new Rect();
  N(AccessibilityNodeInfo a){
   node=a;String v=clean(a.getViewIdResourceName());id=v.substring(v.lastIndexOf('/')+1);
   desc=clean(a.getContentDescription());text=clean(a.getText());state=Build.VERSION.SDK_INT>=30?clean(a.getStateDescription()):"";
   a.getBoundsInScreen(box);
  }
  boolean matches(String x){return equal(text,x)||equal(desc,x);}
 }
 static final class Tree {
  ArrayList<N> all=new ArrayList<>();
  Tree(AccessibilityNodeInfo root){walk(root,0);}
  void walk(AccessibilityNodeInfo node,int depth){
   if(node==null||depth>32||all.size()>450||node.isPassword()||!PKG.contentEquals(clean(node.getPackageName())))return;
   if(node.isVisibleToUser())all.add(new N(node));
   for(int i=0;i<node.getChildCount();i++)walk(node.getChild(i),depth+1);
  }
  N tag(String id){for(N n:all)if(n.id.equals(id))return n;return null;}
  N text(String value){for(N n:all)if(n.matches(value))return n;return null;}
  N power(){N n=tag("home_connect_button");return n!=null?n:text("VPN connection");}
  boolean connecting(){N b=power();return tag("connection_status_connecting")!=null||b!=null&&equal(b.state,"Connecting");}
  boolean connected(){N b=power();return tag("connection_status_connected")!=null||b!=null&&(lower(b.state).startsWith("connected")||text("ON")!=null||text("Connected")!=null);}
  boolean idle(){N b=power();return b!=null&&!connecting()&&!connected()&&tag("connection_status_blocked")==null&&tag("connection_status_paused")==null&&(disconnected()||b.state.isEmpty()&&tag("main_menu_button")!=null);}
  boolean disconnected(){N b=power();return tag("connection_status_disconnected")!=null||b!=null&&(equal(b.state,"Disconnected")||text("OFF")!=null);}
  String summary(){StringBuilder s=new StringBuilder();for(N n:all)if(!n.text.isEmpty())s.append(n.text).append(" ");return s.toString();}
  N scroll(){
   N pick=null;
   for(N n:all)if(n.node.isScrollable()&&n.box.height()>n.box.width()/6&&(pick==null||n.box.height()>pick.box.height()))pick=n;
   return pick;}
  N selector(String name){
   N label=text(name);N best=null;int score=Integer.MAX_VALUE,hits=0;
   for(N n:all){
    if(n==label||!validChoice(name,n.text)||clickable(n.node)==null)continue;
    int dy=label==null?0:Math.abs(n.box.centerY()-label.box.centerY());
    if(label!=null&&dy>Math.max(48,2*Math.max(n.box.height(),label.box.height())))continue;
    if(label==null)continue;
    int cost=dy+(n.id.endsWith("dropdown_selector")?0:10);
    if(cost<score){score=cost;best=n;}hits++;
   }
   return label==null&&hits!=1?null:best;
  }
 } static AccessibilityNodeInfo clickable(AccessibilityNodeInfo n){
  for(int i=0;i<5&&n!=null;i++,n=n.getParent()){
   if(!PKG.contentEquals(clean(n.getPackageName()))||n.isPassword())return null;
   if(n.isClickable()&&n.isEnabled())return n;}
  return null;
 }
 void waitForShade(){for(int i=0;i<100;i++){AccessibilityNodeInfo root=getRootInActiveWindow();if(root==null||!"com.android.systemui".contentEquals(clean(root.getPackageName())))return;if(getSystemService(KeyguardManager.class).isKeyguardLocked())throw new Halt("صفحه قفل شد");delay(250);}} boolean inApp(){waitForShade();
  AccessibilityNodeInfo root=getRootInActiveWindow();return root!=null&&PKG.contentEquals(clean(root.getPackageName()));}
 Tree tree(){waitForShade();awaitWindow();
  for(int i=0;i<6;i++){
   check();AccessibilityNodeInfo root=getRootInActiveWindow();
   if(root!=null&&PKG.contentEquals(clean(root.getPackageName()))){
    Tree t=new Tree(root);if(t.all.size()>0)return t;
   }
   delay(165);}
  throw new Halt("ویندسکرایب در پیش‌زمینه نیست. به خانهٔ آن برگردید و ادامه را بزنید.");
 }
 void act(N n,int action){
  check();if(n==null||!inApp())throw new Halt("کنترل در دسترس نیست • "+lastStage);
  long before=now();AccessibilityNodeInfo a=action==AccessibilityNodeInfo.ACTION_CLICK?clickable(n.node):n.node;
  if(a==null||!a.refresh()||!a.isVisibleToUser()||!PKG.contentEquals(clean(a.getPackageName()))||!a.performAction(action))throw new Halt("گزینه قابل انتخاب نبود • "+lastStage);
  settle(before,405);
 }
 void click(N n){act(n,AccessibilityNodeInfo.ACTION_CLICK);}
 void back(){check();long before=now();if(!inApp()||!performGlobalAction(GLOBAL_ACTION_BACK))throw new Halt("بازگشت ناموفق بود");settle(before,440);}
 boolean scroll(Tree t,boolean forward){
  N n=t.scroll();if(n==null||!inApp())return false;
  int action=forward?AccessibilityNodeInfo.ACTION_SCROLL_FORWARD:AccessibilityNodeInfo.ACTION_SCROLL_BACKWARD;
  check();boolean ok=n.node.performAction(action);if(ok)settle(now(),420);return ok;}
 PowerManager.WakeLock screenLock;
 long renewal;
 String route="",pair="",variant="";
 int position,totalJobs;
 synchronized void keepScreen(){
  if(screenLock!=null&&now()<renewal)return;
  PowerManager pm=getSystemService(PowerManager.class);
  if(!pm.isInteractive()||getSystemService(KeyguardManager.class).isKeyguardLocked())throw new Halt("صفحه قفل است؛ پس از باز کردن قفل ادامه دهید.");
  if(screenLock==null){
   screenLock=pm.newWakeLock(PowerManager.SCREEN_DIM_WAKE_LOCK,"WindSmart:DirectScan");
   screenLock.setReferenceCounted(false);
  }
  screenLock.acquire(120000L);renewal=now()+60000L;
 }
 synchronized void releaseScreen(){
  if(screenLock!=null&&screenLock.isHeld())screenLock.release();
  screenLock=null;renewal=0;
 }
 volatile String liveSummary="";
 final ArrayDeque<String> matches=new ArrayDeque<>();
 volatile int hits;
 volatile boolean canDelete;
 synchronized void include(JSONObject o){
  if(!Rank.match(Live.text(o),store.getString("filter",""),store.getBoolean("passed",false),o.optDouble("score",0)))return;
  hits++;
  matches.addFirst(o.optString("location")+" • "+o.optString("mode")+" • "+o.optString("status")+" • "+String.format(Locale.US,"%.2f Mbps",o.optDouble("speed",0)));
  if(matches.size()>3)matches.removeLast();
  liveSummary=String.join("\n",matches);
 }
 void reloadMatches(){
  new Thread(()->{
   synchronized(this){
    hits=0;matches.clear();liveSummary="";
    try(BufferedReader br=new BufferedReader(new InputStreamReader(new FileInputStream(results(this)),"UTF-8"))){
     String s;while((s=br.readLine())!=null&&active)include(new JSONObject(s));
    }catch(Exception ignored){}
   }
   if(active&&working)notifyScan(progress,false);
  },"LiveFilter").start();
 }
 String exitHash(String city,String mode)throws Exception{
  ConnectivityManager cm=getSystemService(ConnectivityManager.class);Network n=cm.getActiveNetwork();
  if(n==null||!Main.vpn(this)||!confirmed(safe(),city,mode))return "";
  HttpsURLConnection h=null;
  try{
   h=(HttpsURLConnection)n.openConnection(new URL("https://www.cloudflare.com/cdn-cgi/trace"));
   h.setInstanceFollowRedirects(false);h.setConnectTimeout(2000);h.setReadTimeout(2000);h.setUseCaches(false);
   try(BufferedReader br=new BufferedReader(new InputStreamReader(h.getInputStream(),"UTF-8"))){
    String line;for(int z=0;z<24&&(line=br.readLine())!=null;z++)if(line.matches("ip=[a-fA-F0-9:.]{3,48}")){
     if(!n.equals(cm.getActiveNetwork())||!confirmed(safe(),city,mode))return "";
     return android.util.Base64.encodeToString(java.security.MessageDigest.getInstance("SHA-256").digest(line.getBytes("UTF-8")),android.util.Base64.NO_WRAP);
    }
   }
  }catch(IOException ignored){}finally{if(h!=null)h.disconnect();}
  return "";
 }
 Result compareIP(String[] j,Result r)throws Exception{
  String city=j[0].split("\\|")[1];
  int trials=store.getInt("samples",1);if(trials==0||r.score<=0)return r;
  step("بررسی آی‌پی خروجی");
  String previous=exitHash(city,j[1]);if(previous.isEmpty())return r;Set<String> distinct=new HashSet<>();distinct.add(previous);
  int equalCount=0,count=0;
  for(int z=0;z<(trials==1?1:4);z++){
   step("اتصال مجدد برای بررسی ثبات آی‌پی");
   disconnect();Tree ready=home();
   if(!idle(ready))throw new Halt("قطع قبلی تأیید نشد");
   connectTap(ready.power());
   long deadline=attemptedAt+CONNECT_MS,offSince=0;boolean confirmedAgain=false;
   while(now()<deadline){
    Tree view=safe();
    if(confirmed(view,city,j[1])){confirmedAgain=true;break;}
    if(view.disconnected()){if(offSince==0)offSince=now();if(now()-offSince>2000)break;}else offSince=0;
    delay((int)Math.max(1,Math.min(120,deadline-now())));
   }
   if(!confirmedAgain){r.status="موفق • اتصال مجدد برای سنجش آی‌پی تأیید نشد";break;}
   String next=exitHash(city,j[1]);if(next.isEmpty())break;   distinct.add(next);count++;if(previous.equals(next))equalCount++;else r.lastIpChange=System.currentTimeMillis();previous=next;
  }
  r.ip=count>0?Math.round(100f*equalCount/count):-1;r.comparisons=count;r.distinct=distinct.size();return r;
 }
 boolean manualPause;
 void awaitWindow(){
  if(!manualPause||!store.getBoolean("waitWindow",true))return;
  for(int n=0;n<600;n++){
   check();AccessibilityNodeInfo root=getRootInActiveWindow();
   if(root!=null&&PKG.contentEquals(clean(root.getPackageName()))&&!getSystemService(KeyguardManager.class).isKeyguardLocked()){if(n>0){keepScreen();step("ادامهٔ بررسی");}return;}
   if(n==0){fixedMode="";releaseScreen();step("مکث • به Windscribe برگردید");}
   delay(500);
  }
  throw new Halt("مهلت بازگشت تمام شد. ادامهٔ صف را بزنید.");
 }
 long lastPublish8;void step(String value){if(ultra()&&value.equals(progress)&&value.equals(lastStage)&&now()-lastPublish8<180)return;lastPublish8=now();progress=value;lastStage=value;notifyScan(value,false);}
 void notifyScan(String stage,boolean done){
  try{
   if(Build.VERSION.SDK_INT>=33&&checkSelfPermission("android.permission.POST_NOTIFICATIONS")!=0)return;
   NotificationManager nm=getSystemService(NotificationManager.class);
   if(nm.getNotificationChannel("direct")==null)nm.createNotificationChannel(new NotificationChannel("direct","WindSmart Scan",NotificationManager.IMPORTANCE_LOW));
   PendingIntent open=PendingIntent.getActivity(this,92,new Intent(this,Main.class).setAction("ws.results").addFlags(Intent.FLAG_ACTIVITY_SINGLE_TOP|Intent.FLAG_ACTIVITY_CLEAR_TOP),PendingIntent.FLAG_IMMUTABLE|PendingIntent.FLAG_UPDATE_CURRENT);
   int count=store.getInt("success",0),cursor=store.getInt("cursor",0);
   String title=(done?"پایان عملیات":"WindSmart")+"   •   "+count+" موفق"+(totalJobs>0?"   •   "+(done?cursor:position)+" / "+totalJobs:"");
   String config=verifiedVariant.isEmpty()?variant.replace("|"," · "):verifiedVariant;
   String brief=route.isEmpty()?stage:route+"   •   "+pair.replace(":"," / ")+"   •   "+config;
   String full=route.isEmpty()?stage:route+"\n"+pair.replace(":","   •   Port ")+"\n"+(verifiedVariant.isEmpty()?"درخواست":"تنظیم خوانده‌شده")+"   •   "+config+"\n"+stage;
   Notification.Builder b=new Notification.Builder(this,"direct").setSmallIcon(getApplicationInfo().icon).setContentTitle(title).setContentText(done?stage:brief).setStyle(new Notification.BigTextStyle().bigText(full)).setVisibility(Notification.VISIBILITY_SECRET).setOnlyAlertOnce(true).setOngoing(!done).setAutoCancel(done).setContentIntent(open);
   if(!done){if(!roundInfo.isEmpty())full=roundInfo+"\n"+full;b.setCategory(Notification.CATEGORY_PROGRESS);Live.buttons(this,b);String filter=store.getString("filter","");b.setStyle(new Notification.BigTextStyle().bigText(full+"\n"+(store.getBoolean("passed",false)?"موفق":"نتایج")+" • "+filter+" • "+hits+"\n"+liveSummary));}if(!done)b.setProgress(Math.max(1,totalJobs),cursor,totalJobs==0);
   nm.notify(902,b.build());notification=true;
  }catch(Exception ignored){}
 } Tree safe(){
  Tree t=tree();
  if(t.text("Reached Key Limit")!=null){if(!lastStage.startsWith("اتصال")||!pair.toLowerCase(Locale.ROOT).startsWith("wireguard:"))throw new Halt("پیام سقف کلید خارج از آزمون WireGuard");
   for(N n:t.all)if(Rank.key("Reached Key Limit",n.text,t.text("Yes")!=null,t.text("No")!=null,canDelete)){
    canDelete=false;step("تأیید حذف قدیمی‌ترین کلید");click(t.text("Yes"));delay(700);return tree();
   }
   throw new Halt("سقف کلیدها • حذف خودکار مجاز نیست یا متن پیام تأیید نشد");
  }
  if(t.text("Set as Preferred")!=null&&t.text("Cancel")!=null){click(t.text("Cancel"));t=tree();}
  if(t.text("Switch to Auto")!=null||t.text("Manual connection mode failed")!=null){
   for(int i=0;i<10&&t.text("Switch to Auto")!=null;i++){delay(350);t=tree();}
   if(t.text("Switch to Auto")!=null||t.text("Manual connection mode failed")!=null)throw new Halt("پیام تغییر حالت باز است. تغییر حالت انجام نشد. پس از برگشت به خانه ادامه دهید.");}
  return t;}
 Tree home(){
  for(int i=0;i<6;i++){Tree t=safe();
   if(t.power()!=null&&t.tag("search_input")==null)return t;
   if(t.tag("search_close")!=null){click(t.tag("search_close"));continue;}
   if(t.tag("main_menu_screen")!=null||t.text("Anti-censorship")!=null||t.text("Connection Mode")!=null||t.text("Anti-censorship Settings")!=null||t.text("Protocol Tweaks")!=null||t.text("Connection")!=null&&t.tag("main_menu_button")==null)back();
   else delay(380);}
  throw new Halt("صفحهٔ خانه شناسایی نشد. زبان Windscribe را انگلیسی و صفحهٔ اصلی را باز کنید.");}
 boolean idle(Tree t){return t.idle()&&!Main.vpn(this);}
 void disconnect(){
  Tree t=home();if(idle(t))return;
  boolean sent=false;long deadline=now()+6200;
  while(now()<deadline){
   check();
   if(idle(t))return;
   if(!sent&&t.power()!=null&&(t.connected()||t.connecting())&&!t.disconnected()){
    click(t.power());sent=true;
   }
   delay(160);t=safe();
  }
  if(t.disconnected()&&Main.vpn(this))throw new Halt("Windscribe خاموش است اما اندروید هنوز شبکهٔ VPN گزارش می‌کند. وضعیت شبکه را بررسی کنید.");
  if(!Main.vpn(this)&&!t.connected()&&!t.connecting()&&t.power()!=null&&t.tag("connection_status_blocked")==null&&t.tag("connection_status_paused")==null)return;
  throw new Halt("وضعیت اتصال در Windscribe پایدار نشد. صفحهٔ اصلی را باز کنید و ادامه را بزنید.");} Tree find(String label){
  Tree t=tree();
  for(int dir=0;dir<2;dir++)for(int n=0;n<9;n++){
   if(t.text(label)!=null)return t;
   if(!scroll(t,dir==0))break;t=tree();}
  if(t.text(label)!=null)return t;
  throw new Halt("گزینه پیدا نشد • "+label);}
 void settings(){
  step("تنظیم حالت اتصال");Tree t=home();
  if(t.tag("main_menu_button")==null)throw new Halt("شناسهٔ منوی اصلی در این نسخه منتشر نشده است");
  click(t.tag("main_menu_button"));
  Tree menu=find("Connection");click(menu.text("Connection"));delay(200);
  long until=now()+4800;
  do{
   Tree page=tree();
   if(manualPage(page))return;if(page.text("Connection Mode")==null&&page.text("Protocol")==null&&page.text("Port")==null&&now()>until-3400){if(scroll(page,false)){delay(120);continue;}}
   N mode=page.selector("Connection Mode");
   if(mode!=null){
    if(equal(mode.text,"Auto"))select("Connection Mode","Manual");
    if(equal(mode.text,"Manual")||manualPage(tree()))return;
   }
   delay(125);
  }while(now()<until);
  throw new Halt("حالت اتصال تشخیص داده نشد. در Windscribe بخش Connection را روی Manual بگذارید، به خانه برگردید و ادامهٔ اسکن را بزنید.");
 }
 boolean manualPage(Tree page){
  return page.text("Protocol")!=null&&page.text("Port")!=null&&page.selector("Protocol")!=null&&page.selector("Port")!=null;
 }
 N field(String name){
  if(name.equals("Configuration")||name.equals("Connection Mode")||name.equals("Protocol")||name.equals("Port")){long until=now()+2500;while(now()<until){Tree page=tree();N candidate=page.selector(name);if(candidate!=null)return candidate;delay(100);}}Tree t=find(name);N n=t.selector(name);
  if(n==null&&scroll(t,true)){delay(150);n=tree().selector(name);}
  if(n==null)throw new Halt("مقدار قابل خواندن نیست • "+name);
  return n;}
 static boolean validChoice(String field,String text){
  if(text.length()==0||text.length()>96)return false;
  if(field.equals("Protocol")){for(String p:PROTOCOLS)if(equal(p,text))return true;return false;}
  if(field.equals("Port"))return text.matches("[0-9]{1,5}")&&Integer.parseInt(text)>0&&Integer.parseInt(text)<65536;
  if(field.equals("Configuration"))return MenuGate.preset(text);
  if(field.equals("Protocol Tweaks"))return text.matches("(?i)Auto|Disabled|Enabled");
  if(field.equals("Server Routing"))return text.matches("(?i)Auto|Regular|Alternate");
  return field.equals("Connection Mode")&&text.matches("(?i)Auto|Manual");
 }
 List<N> items(Tree t,String name){
  List<N> out=new ArrayList<>();N selector=t.selector(name);
  for(N n:t.all){
   if(n==selector||n.id.equals("dropdown_selector")||!validChoice(name,n.text)||clickable(n.node)==null)continue;
   if(selector!=null&&near(selector,n)&&selector.box.intersects(n.box.left,n.box.top,n.box.right,n.box.bottom))continue;
   out.add(n);
  }
  return out;
 }
 Tree popup(String name,int base){
  AccessibilityNodeInfo activeRoot=getRootInActiveWindow();
  if(activeRoot==null||!PKG.contentEquals(clean(activeRoot.getPackageName())))return null;
  Tree t=new Tree(activeRoot);
  if(MenuGate.ready(activeRoot.getWindowId()!=base,t.text(name)!=null,items(t,name).size()))return t;
  for(android.view.accessibility.AccessibilityWindowInfo w:getWindows()){
   if(w.getId()==base||w.getType()!=android.view.accessibility.AccessibilityWindowInfo.TYPE_APPLICATION)continue;
   AccessibilityNodeInfo r=w.getRoot();
   if(r==null||!PKG.contentEquals(clean(r.getPackageName())))continue;
   Tree window=new Tree(r);if(!items(window,name).isEmpty())return window;
  }
  return null;
 }
 Tree awaitPopup(String name,int base,long max){
  MenuGate gate=new MenuGate();long end=now()+max;
  do{
   check();Tree t=popup(name,base);StringBuilder key=new StringBuilder();
   if(t!=null)for(N n:items(t,name))key.append(n.text).append('@').append(n.box.top).append('|');
   if(gate.stable(key.toString(),now()))return t;
   delay(85);
  }while(now()<end);return null;
 }
 void awaitChoice(String name,String pick){
  long end=now()+4500;
  do{check();Tree page=tree();N field=page.selector(name);
   if(name.equals("Connection Mode")&&"Manual".equals(pick)&&manualPage(page))return;if(field!=null&&(pick==null||choiceMatches(name,field.text,pick)))return;
   delay(95);
  }while(now()<end);
  throw new Halt("ثبت انتخاب تأیید نشد • "+name+" "+(pick==null?"":pick));
 }
 boolean choiceMatches(String name,String value,String pick){
  return equal(value,pick)||name.equals("Configuration")&&pick.matches("[A-K]")&&MenuGate.preset(value)&&value.regionMatches(true,0,pick,0,1);
 }
 List<String> options(String name,String pick){
  N f=field(name);String chosen=f.text;
  if(pick!=null&&choiceMatches(name,chosen,pick))return Collections.singletonList(chosen);
  if(pick!=null&&!validChoice(name,pick))throw new Unavailable(name+" • "+pick);
  int base=f.node.getWindowId();
  if(name.equals("Configuration"))step("در انتظار گزینه‌های Configuration");
  Tree t=popup(name,base);
  if(t==null)click(f);
  t=awaitPopup(name,base,5500);
  if(t==null){
   if(name.equals("Port")&&validChoice(name,chosen)&&pick==null&&tree().selector(name)!=null)return Collections.singletonList(chosen);
   throw new Halt("گزینه‌های "+name+" خوانده نشدند. به صفحهٔ اصلی Windscribe برگردید و دوباره امتحان کنید.");
  }
  LinkedHashSet<String> found=new LinkedHashSet<>();
  for(int direction=0;direction<2;direction++){
   String previous="";
   for(int pass=0;pass<24;pass++){
    StringBuilder frame=new StringBuilder();
    for(N n:items(t,name)){
     frame.append(n.text).append('|');
     if(direction==1)found.add(n.text);
     if(pick!=null&&choiceMatches(name,n.text,pick)){click(n);awaitChoice(name,pick);return Collections.singletonList(n.text);}
    }
    if(frame.toString().equals(previous))break;
    previous=frame.toString();
    if(!scroll(t,direction==1))break;
    Tree moved=awaitPopup(name,base,2300);
    if(moved==null)throw new Halt("خواندن فهرست متوقف شد • "+name);
    t=moved;
   }
  }
  if(found.isEmpty()||popup(name,base)==null)throw new Halt("فهرست قابل تأیید نیست • "+name);
  back();awaitChoice(name,null);
  if(pick!=null)throw new Unavailable(name+" • "+pick);
  return new ArrayList<>(found);}
 void select(String field,String wanted){options(field,wanted);}
 void anti(){step("تنظیم Anti-Censorship");click(find("Anti-censorship Settings").text("Anti-censorship Settings"));delay(250);find("Protocol Tweaks");}
 static boolean near(N a,N b){return Math.abs(a.box.centerY()-b.box.centerY())<=Math.max(14,Math.min(a.box.height(),b.box.height()));}
 static String rowText(Tree t,N row){
  if(!row.text.isEmpty())return row.text;
  for(N x:t.all)if(x!=row&&near(x,row)&&!x.text.isEmpty()&&x.text.matches(".*[A-Za-z].*")&&x.box.left<row.box.right)return x.text;
  return "";}
 static final String[] SERVER_LIST="US Central • Dallas • Ranch\nUS Central • Atlanta • Magic City\nUS Central • Denver • Mile High\nUS Central • Atlanta • Peachtree\nUS Central • Dallas • BBQ\nUS Central • Atlanta • Piedmont\nUS Central • Kansas City • Glinda\nUS Central • Dallas • Grassy Knoll\nUS Central • Houston • Space City\nUS Central • Kansas City • Barbecue\nUS Central • Denver • Nuggets\nUS East • Chicago • Cub\nUS East • New York • Empire\nUS East • Miami • Vice\nUS East • Cleveland • King James\nUS East • New Jersey • Situation\nUS East • Miami • Snow\nUS East • Buffalo • Bill\nUS East • Boston • MIT\nUS East • Charlotte • Moonshine Run\nUS East • Chicago • Wrigley\nUS East • Washington DC • Trade War\nUS East • Miami • Florida Man\nUS East • New York • Insomnia\nUS East • Philadelphia • Fresh Prince\nUS East • Tampa • Cuban Sandwich\nUS East • Detroit • Coney Dog\nUS East • New York • Inside Job\nUS East • South Bend • Hawkins\nUS East • Boston • Harvard\nUS East • Philadelphia • Sunny\nUS East • Ashburn • Cloud City\nUS East • Raleigh • Belt Buckle\nUS East • Tampa • Big Guava\nUS East • Chicago • Bulls\nUS East • Chicago • Green Mill\nUS East • New York • Big Apple\nUS East • Ashburn • Bles Park\nUS West • Los Angeles • Dogg\nUS West • Seattle • Hendrix\nUS West • Las Vegas • Casino\nUS West • Seattle • Cornell\nUS West • Seattle • Cobain\nUS West • Bend • Oregon Trail\nUS West • Los Angeles • Lamar\nUS West • Los Angeles • Cube\nUS West • Phoenix • Copper Cactus\nUS West • San Francisco • Sanitation\nUS West • Santa Clara • Vaporware\nUS West • San Jose • Santana\nUS West • Salt Lake City • Missionary\nCanada East • Toronto • The 6\nCanada East • Toronto • Comfort Zone\nCanada East • Montreal • Bagel Poutine\nCanada East • Montreal • Expo 67\nCanada East • Halifax • Crosby\nCanada West • Vancouver • Stanley\nCanada West • Vancouver • Vansterdam\nCanada West • Calgary • Chinook\nCanada West • Winnipeg • The Forks\nCanada West • Calgary • Saddledome\nAustria • Vienna • Hofburg\nAustria • Vienna • Couch of Freud\nBelgium • Brussels • Guildhouse\nBelgium • Brussels • Funfrites\nBulgaria • Sofia • Nevski\nBulgaria • Sofia • Vitoshka\nCroatia • Zagreb • Tkalciceva\nCyprus • Nicosia • Blue Lagoon\nCyprus • Limassol • Amathusia\nCzech Republic • Prague • Staromak\nCzech Republic • Prague • Vltava\nDenmark • Copenhagen • LEGO\nDenmark • Copenhagen • Hyggenhagen\nEstonia • Tallinn • Digital Bromad\nFinland • Helsinki • Sauna\nFinland • Helsinki • Tram\nFrance • Paris • Seine\nFrance • Paris • Jardin\nFrance • Marseille • La Marseillaise\nFrance • Bordeaux • Cite du Vin\nGermany • Frankfurt • Sausage Party\nGermany • Frankfurt • Wurstchen\nGermany • Berlin • Berghain\nGreece • Athens • Odeon\nHungary • Budapest • Danube\nHungary • Budapest • Goulash\nIceland • Reykjavik • Fuzzy Pony\nIceland • Reykjavik • Reyka\nIreland • Dublin • Dullahan\nIreland • Dublin • Grafton\nIsrael • Ashdod • Yam Park\nIsrael • Tel Aviv • Jaffa\nItaly • Milan • Galleria\nItaly • Milan • Duomo\nItaly • Palermo • Sicilicious\nLatvia • Riga • Saeima\nLithuania • Vilnius • Neris\nLuxembourg • Luxembourg • Tax Shelter\nMoldova • Chisinau • Dendrarium\nNetherlands • Amsterdam • Stroopwafel\nNetherlands • Amsterdam • Tulip\nNetherlands • Amsterdam • Stolen Cheese\nNorth Macedonia • Skopje • Vardar\nNorth Macedonia • Skopje • Ajvar\nNorway • Oslo • Fjord\nNorway • Oslo • Rakfisk\nPoland • Gdansk • Motlawa\nPoland • Warsaw • Curie\nPoland • Warsaw • Vistula\nPortugal • Lisbon • Bairro\nRomania • Bucharest • No Vampires\nRomania • Bucharest • Noctropolis\nSlovakia • Bratislava • Devin Castle\nSpain • Madrid • Prado\nSpain • Barcelona • Batllo\nSpain • Madrid • Plaza Mayor\nSweden • Stockholm • Syndrome\nSweden • Stockholm • Ikea\nSweden • Stockholm • Djurgarden\nSweden • Stockholm • Fika\nSwitzerland • Zurich • Alphorn\nSwitzerland • Zurich • Altstadt\nSwitzerland • Zurich • Lindenhof\nUnited Kingdom • Manchester • United\nUnited Kingdom • London • Crumpets\nUnited Kingdom • London • Biscuits\nUnited Kingdom • London • 1984\nUnited Kingdom • Edinburgh • Keeper Willie\nUnited Kingdom • Manchester • City\nAlbania • Tirana • Besa\nAlbania • Tirana • Fergese\nBosnia • Sarajevo • Burek\nBosnia • Novi Travnik • Pisanica\nGeorgia • Tbilisi • Ghvino\nIndia • Mumbai • Old Spice\nIndia • Fake Mumbai • Mayanagri\nKenya • Nairobi • Matatu\nNigeria • Lagos • Lekki\nRussia • Fake St Petersburg • Hermitage\nSerbia • Belgrade • Rakia\nSlovenia • Ljubljana • Melania\nSouth Africa • Johannesburg • District 69\nSouth Africa • Johannesburg • Lindfield\nSouth Africa • Johannesburg • Springbok\nTurkey • Istanbul • Lygos\nUkraine • Kyiv • Slava\nAustralia • Perth • Kings Park\nAustralia • Melbourne • Yarra\nAustralia • Brisbane • Bad Koala\nAustralia • Sydney • Eshay\nAustralia • Sydney • Squidney\nAustralia • Adelaide • Oval\nAustralia • Adelaide • Lofty\nAustralia • Perth • Herdsman\nAustralia • Melbourne • Port Phillip\nAustralia • Brisbane • Good Koala\nNew Zealand • Auckland • Parnell\nNew Zealand • Auckland • Hauraki\nHong Kong • Hong Kong • Victoria\nHong Kong • Hong Kong • Phooey\nIndonesia • Jakarta • Old Town\nIndonesia • Jakarta • Ancol\nIndonesia • Surabaya • Nasi Goreng\nIndonesia • Bali • Pulau Dewata\nIndonesia • Jakarta • Indomie\nJapan • Tokyo • Shinkansen\nJapan • Tokyo • Wabi-sabi\nMalaysia • Kuala Lumpur • Perdana\nPhilippines • Manila • Hotdog\nSingapore • Singapore • Laksa\nSingapore • Singapore • Marina Bay\nSingapore • Singapore • SMRT\nSouth Korea • Seoul • Hangang\nSouth Korea • Seoul • Namsan\nTaiwan • Taipei • Datong\nTaiwan • Taipei • Tianlong\nThailand • Bangkok • Wat Pho\nThailand • Bangkok • Happy Ending\nThailand • Bangkok • Lumphini\nUnited Arab Emirates • Dubai • Khalifa\nVietnam • Hanoi • Red River\nVietnam • Hanoi • Train Street\nVietnam • Hanoi • Long Bien\nArgentina • Buenos Aires • Tango\nArgentina • Buenos Aires • Yerba Mate\nBrazil • Sao Paulo • Pinacoteca\nBrazil • Sao Paulo • Mercadao\nChile • Santiago • Cueca\nColombia • Bogota • Rololandia\nEcuador • Quito • Cuy\nEl Salvador • San Salvador • HODL\nGuatemala • Guatemala City • Pepian\nMexico • Queretaro • Aqueduct\nPanama • Panama City • Papers\nParaguay • Asuncion • Chipa\nPeru • Lima • Amaru\nUruguay • Montevideo • Gaucho\nFake Antarctica • Troll • Station".split("\n");
 static String headerText(Tree t){
  N menu=t.tag("search_open");if(menu==null)menu=t.tag("tab_all");
  StringBuilder b=new StringBuilder();
  for(N n:t.all){
   if(menu!=null&&n.box.centerY()>=menu.box.centerY())continue;
   if(n.id.equals("country_row")||n.id.equals("fav_icon"))continue;
   b.append(n.text).append(" ").append(n.desc).append(" ");
  }
  return canonical(b.toString());
 }
 String[] catalog=SERVER_LIST; String[] indexed;
 final Map<String,String> siteNames=new LinkedHashMap<>();
 String currentSite(Tree t){
  if(indexed!=catalog){
   siteNames.clear();
   for(String site:catalog){String[] f=site.split(" • ");siteNames.putIfAbsent(canonical(f[1]+f[2]),f[0]+"|"+f[1]+" "+f[2]);}
   indexed=catalog;
  }
  String header=headerText(t),found="";
  for(String id:siteNames.keySet())if(id.length()>found.length()&&header.contains(id))found=id;
  return siteNames.getOrDefault(found,"Windscribe|@current");
 }
 static final Pattern MODE=Pattern.compile("(?i)\\b(Wire\\s*Guard|UDP|TCP|Stealth|IKEv2|WS\\s*Tunnel)\\s*(?:[:/·,•-]|port)?\\s*(\\d{1,5})\\b");
 static String protocolText(Tree t){
  for(N n:t.all){
   for(String v:new String[]{n.text,n.desc,n.state}){
    Matcher m=MODE.matcher(v);if(m.find())return m.group(1).replace(" ","")+":"+m.group(2);}
   if(n.text.matches("(?i)WireGuard|UDP|TCP|Stealth|IKEv2|WStunnel"))
    for(N p:t.all)if(p.text.matches("\\d{1,5}")&&near(n,p)&&Math.abs(n.box.right-p.box.left)<n.box.height()*3)return n.text+":"+p.text;
  }
  return "";}
 boolean confirmed(Tree t,String city,String mode){
  if(!Main.vpn(this)||t.power()==null||t.disconnected()&&!t.connected())return false;
  String m=protocolText(t);if(!canonical(m).equals(canonical(mode)))return false;
  if(!t.connected()&&(t.connecting()||t.tag("main_menu_button")==null))return false;
  if(city.equals("@current"))return true;
  N menu=t.tag("search_open");if(menu==null)menu=t.tag("tab_all");
  StringBuilder title=new StringBuilder();
  for(N n:t.all)if((menu==null||n.box.centerY()<menu.box.centerY())&&!n.id.equals("country_row")&&!n.id.equals("fav_icon"))title.append(n.text).append(" ").append(n.desc).append(" ");
  String target=canonical(city);
  return !target.isEmpty()&&canonical(title.toString()).contains(target);} static final long CONNECT_MS=4000; long attemptedAt; void connectTap(N target){attemptedAt=now();click(target);} void chooseCity(String region,String city){
  Tree t=home();
  if(city.equals("@current")||currentSite(t).equals(region+"|"+city)){if(!idle(t))throw new Halt("وضعیت اتصال فعلی مشخص نیست");connectTap(t.power());return;}
  if(t.tag("search_open")==null)throw new Halt("جست‌وجوی لوکیشن در این نسخه پیدا نشد");
  click(t.tag("search_open"));t=tree();
  N input=t.tag("search_input");
  if(input==null||input.node.isPassword()||!input.node.isEditable()||!inApp())throw new Halt("جست‌وجوی لوکیشن آماده نیست");
  String[] words=city.split(" ");String q=words[words.length-1];for(String site:catalog){String[] fields=site.split(" • ");if((fields[1]+" "+fields[2]).equals(city)&&fields[0].equals(region)){q=fields[2];break;}}
  if(q.length()<3||!q.matches(".*[A-Za-z].*"))q=words[0];
  Bundle args=new Bundle();args.putCharSequence(AccessibilityNodeInfo.ACTION_ARGUMENT_SET_TEXT_CHARSEQUENCE,q);
  if(!input.node.performAction(AccessibilityNodeInfo.ACTION_SET_TEXT,args))throw new Halt("نوشتن در جست‌وجوی لوکیشن ممکن نشد");
  for(int poll=0;poll<12;poll++){delay(75);Tree foundList=tree();if(foundList.text(city)!=null)break;}boolean opened=false;
  for(int i=0;i<12;i++){
   t=tree();N found=t.text(city);if(found==null){for(N n:t.all)if(!n.text.isEmpty()&&canonical(n.text).equals(canonical(city))&&clickable(n.node)!=null){found=n;break;}}
   if(found==null){N nick=t.text(q);if(nick!=null&&!nick.node.isEditable()&&!nick.id.equals("search_input")&&clickable(nick.node)!=null&&city.endsWith(" "+q)){String town=city.substring(0,city.length()-q.length()).trim();for(N n:t.all)if(n.matches(town)&&near(n,nick)){found=nick;break;}}}if(found!=null&&!found.node.isEditable()&&clickable(found.node)!=null){
    boolean locked=false;for(N n:t.all)if(near(n,found)&&(n.matches("Under Maintenance")||n.matches("Upgrade")))locked=true;
    if(!locked){connectTap(found);return;}break;}
   if(!opened&&t.text(region)!=null){click(t.text(region));opened=true;continue;}
   if(!scroll(t,true))break;}
  if(t.tag("search_close")!=null)click(t.tag("search_close"));
  throw new Unavailable("سرور در جست‌وجو پیدا نشد یا محدود است");}
 void setTLS(String value){
  if(value.equals("Current"))return;
  Tree t=find("Large TLS");N label=t.text("Large TLS");
  for(N n:t.all)if((n.id.equals("toggle_on")||n.id.equals("toggle_off"))&&near(label,n)){
   String wanted=value.equals("On")?"toggle_on":"toggle_off";
   if(n.id.equals(wanted))return;click(n);for(int k=0;k<16;k++){Tree verify=tree();if(verify.text("Large TLS")==null){delay(95);continue;}
   for(N v:verify.all)if(v.id.equals(wanted)&&near(verify.text("Large TLS"),v))return;delay(95);}
   break;}
  throw new Unavailable("تغییر Large TLS تأیید نشد");}
 String verifiedVariant="";
 void configure(String mode,String variant){
  String[] mp=mode.split(":"),v=variant.split("\\|");verifiedVariant="";
  settings();select("Protocol",mp[0]);select("Port",mp[1]);
  if(!equal(field("Protocol").text,mp[0])||!equal(field("Port").text,mp[1]))throw new Unavailable("پروتکل یا پورت تأیید نشد");
  if(variant.equals("Current|Current|Current")){verifiedVariant="Current (unverified)";home();return;} anti(); boolean specific=!Arrays.asList("Current","Auto","Disabled").contains(v[0]);
  if(!v[0].equals("Current"))select("Protocol Tweaks",specific?"Enabled":v[0]);
  String current=field("Protocol Tweaks").text;
  if(specific)select("Configuration",v[0]);
  String config=equal(current,"Enabled")?field("Configuration").text:current;
  if(specific&&!choiceMatches("Configuration",config,v[0]))throw new Unavailable("کانفیگ متفاوت بود");
  if(!v[1].equals("Current"))select("Server Routing",v[1]);
  String routingValue=field("Server Routing").text;
  setTLS(v[2]);String padding=v[2];
  if(padding.equals("Current")){
   Tree t=find("Large TLS");for(N n:t.all)if(near(n,t.text("Large TLS"))&&n.id.startsWith("toggle_"))padding=n.id.endsWith("on")?"On":"Off";}
  if(predictive()){
   if(!v[0].equals("Current")&&!equal(current,specific?"Enabled":v[0]))throw new Unavailable("وضعیت تنظیم تغییر نکرد");
   if(!v[1].equals("Current")&&!equal(routingValue,v[1]))throw new Unavailable("مسیریابی تأیید نشد");
  }
  verifiedVariant=config+" · "+routingValue+" · TLS "+padding;
  home();}
 double fetch(Network net,int bytes)throws Exception{
  check();if(!Main.vpn(this))throw new IOException();
  HttpsURLConnection h=(HttpsURLConnection)net.openConnection(new URL("https://speed.cloudflare.com/__down?bytes="+bytes+"&id="+System.nanoTime()));
  h.setReadTimeout(2500);h.setConnectTimeout(2500);h.setInstanceFollowRedirects(false);h.setUseCaches(false);
  long st=System.nanoTime();try{
   if(h.getResponseCode()!=200)throw new IOException();int sum=0,k;
   try(InputStream input=h.getInputStream()){byte[] b=new byte[Math.min(4096,bytes+1)];while(sum<=bytes&&(k=input.read(b))!=-1){check();sum+=k;}}
   if(sum!=bytes)throw new IOException();Metrics counter=metrics;if(counter!=null)synchronized(counter){counter.bytes+=sum;}return Math.max(.1,(System.nanoTime()-st)/1e6);
  }finally{h.disconnect();}}
 static final class Result{
  long elapsedMs,connectMs,setupMs,lastIpChange;int distinct;boolean uncertain(){return score<=0&&!onlineOnly&&(status.contains("تأیید نشد")||status.contains("پاسخ نداد")||status.contains("دیده شد")||status.contains("تغییر کرد")||status.contains("نامشخص"));}double jitter=-1;int ip=-1,comparisons;boolean onlineOnly;String status="وصل نشد",actual="";int replies=0;double speed,ms,score;
  String value(){return status+" | "+actual+" | "+String.format(Locale.US,"%.2f Mbps · %.0f ms · %d/5 · %.1f/100",speed,ms,replies,score);}
 }
 static final ThreadPoolExecutor probePool=new ThreadPoolExecutor(0,3,15L,TimeUnit.SECONDS,new SynchronousQueue<Runnable>(),new ThreadPoolExecutor.CallerRunsPolicy());
 void sampleGroup(Network net,int count,ArrayList<Double> samples)throws Exception{
  List<Future<Double>> jobs=new ArrayList<>();
  for(int i=0;i<count;i++){check();jobs.add(probePool.submit(()->fetch(net,1)));}
  try{
   for(Future<Double> job:jobs){
    while(!job.isDone()){check();if(!ultra())delay(40);else try{job.get(90,TimeUnit.MILLISECONDS);}catch(TimeoutException|ExecutionException ignored){}}
    try{samples.add(job.get());}catch(ExecutionException e){if(!(e.getCause() instanceof IOException))throw new Halt("سنجش متوقف شد");}
   }
  }finally{for(Future<Double> j:jobs)if(!j.isDone())j.cancel(true);}
 }
 Result measure(String city,String mode)throws Exception{
  Result r=new Result();r.status="اتصال بدون پاسخ معتبر";
  ConnectivityManager cm=getSystemService(ConnectivityManager.class);Network net=cm.getActiveNetwork();
  if(net==null||!Main.vpn(this))return r;step("سنجش پاسخ و پایداری • "+mode);
  ArrayList<Double> samples=new ArrayList<>();
  sampleGroup(net,2,samples);check();if(!net.equals(cm.getActiveNetwork())||!confirmed(safe(),city,mode)){r.status="مسیر حین سنجش تغییر کرد";return r;}boolean parallel=ultra()&&samples.size()==2&&Ultra.stable(samples.get(0),samples.get(1));
  double quiet=parallel?(samples.get(0)+samples.get(1))/2:0;
  final int chunk=store.getInt("priority",0)==7?8192:strategy==3||ultra()&&samples.size()<2?16384:65536;
  Future<Double> fast=parallel?probePool.submit(()->fetch(net,chunk)):null;
  try{sampleGroup(net,3,samples);}catch(Exception err){if(fast!=null)fast.cancel(true);throw err;}
  if(ultra()&&!parallel&&samples.size()>=2&&samples.size()<5&&net.equals(cm.getActiveNetwork())&&confirmed(safe(),city,mode)){
   ArrayList<Double> confirmLatency=new ArrayList<>();sampleGroup(net,2,confirmLatency);
   if(!confirmLatency.isEmpty()){ArrayList<Double> pooled=new ArrayList<>(samples);pooled.addAll(confirmLatency);Collections.sort(pooled);quiet=pooled.get(pooled.size()/2);}
  }
  if(samples.size()>0){if(samples.size()>1){double delta=0;for(int z=1;z<samples.size();z++)delta+=Math.abs(samples.get(z)-samples.get(z-1));r.jitter=delta/(samples.size()-1);}Collections.sort(samples);r.ms=quiet>0?quiet:samples.get(samples.size()/2);r.replies=samples.size();
   step("سنجش سرعت • "+mode);try{double time;
    if(fast==null)time=fetch(net,chunk);else try{while(!fast.isDone()){check();delay(25);}time=fast.get();}catch(ExecutionException ex){if(!(ex.getCause() instanceof IOException))throw new Halt("سنجش متوقف شد");throw new IOException(ex);}finally{fast.cancel(true);}
    r.speed=chunk*.008/time;if(r.speed<=0)r.speed=0;}catch(IOException ignored){if(net.equals(cm.getActiveNetwork())&&confirmed(safe(),city,mode))try{r.speed=65.536/fetch(net,8192);}catch(IOException retryFailed){}}}
  Tree after=safe();r.actual=protocolText(after);
  if(!net.equals(cm.getActiveNetwork())||!confirmed(after,city,mode)){r.status="مسیر حین سنجش تغییر کرد";return r;}
  if(r.speed<=0&&backupProbe(net)&&net.equals(cm.getActiveNetwork())&&confirmed(safe(),city,mode)){r.onlineOnly=true;r.status="اینترنت تأیید شد • سرعت نامشخص";return r;}r.score=Rank.windows(r.speed,r.replies,r.ms);r.status=r.score>0?(ultra()&&!Ultra.healthy(r.speed,r.replies,r.ms)?"موفق • کیفیت پایین":"موفق"):r.replies>0?"متصل • دانلود سرعت پاسخ نداد":"متصل • سرور سنجش پاسخ نداد";return r;}
 Result attempt(String place,String mode,String variant)throws Exception{return attempt(place,mode,variant,false);} Result attempt(String place,String mode,String variant,boolean reuse)throws Exception{
  String[] p=place.split("\\|");verifiedVariant="";
  route=display(place);pair=mode;this.variant=variant;disconnect();
  if(reuse&&mode.equals(fixedMode)&&variant.equals(fixedVariant)){
   verifiedVariant=fixedReadback;if(metrics!=null)metrics.saved++;
  }else{
   fixedMode="";try{configure(mode,variant);}catch(Unavailable ex){throw new Halt("دور شروع نشد • "+ex.getMessage());}fixedReadback=verifiedVariant;fixedVariant=variant;fixedMode=mode;
  }
  step("اتصال • "+place+" • "+mode);chooseCity(p[0],p[1]);
  Adaptive.Stat timing=learn.modes.get(mode);long until=attemptedAt+(ultra()?Ultra.limit(timing,scout.change):timing==null?CONNECT_MS:timing.limit());boolean startedConnecting=false;Result result=new Result();long off=0;
  while(now()<until){check();Tree t=safe();
   if(confirmed(t,p[1],mode)){step("سنجش • "+place+" • "+mode);long dt=now()-attemptedAt;Result measured=measure(p[1],mode);measured.connectMs=dt;return measured;}
   if(t.connected()&&Main.vpn(this)){result.actual=protocolText(t);result.status="اتصال دیگری گزارش شد";}
   if(t.connecting()){startedConnecting=true;until=Math.max(until,attemptedAt+CONNECT_MS);}if(t.disconnected()&&!Main.vpn(this)&&!t.connecting()){if(off==0)off=now();if(startedConnecting&&now()-off>=(ultra()?500:650)&&now()-attemptedAt>=(ultra()?1050:1200)&&(!ultra()||t.power()!=null))break;}else off=0;
   if(predictive()){long changed=lastChange;waitEvent((int)Math.min(ultra()?155:220,Math.max(1,until-now())));if(lastChange!=changed)delay(ultra()?15:35);}else delay((int)Math.max(1,Math.min(120,until-now())));}
  Tree finalTree=safe();
  if(finalTree.connected()||Main.vpn(this)){fixedMode="";
   step("تطبیق اتصال با مسیر انتخابی");
   for(int settle=0;settle<10;settle++){
    if(confirmed(finalTree,p[1],mode)){step("سنجش • "+place+" • "+mode);long dt=now()-attemptedAt;Result measured=measure(p[1],mode);measured.connectMs=dt;return measured;}
    delay(150);finalTree=safe();
   }
   result.actual=protocolText(finalTree);
   result.status=!Main.vpn(this)?"اتصال در برنامه دیده شد • شبکهٔ VPN برای WindSmart در دسترس نیست":result.actual.isEmpty()?"اتصال دیده شد • پروتکل یا پورت خوانده نشد":"اتصال دیده شد • مسیر درخواستی تأیید نشد";
  }else result.status=off>0&&startedConnecting?"اتصال ناموفق • قطع تأیید شد":"اتصال تأیید نشد • پایان مهلت";result.connectMs=now()-attemptedAt;
  return result;}
 static String[] paddingChoices={"فعلی","هر دو","Off","On"};
 static File results(Context c){return new File(c.getFilesDir(),"windscan4.jsonl");}
 static void clear(Context c){if(working)return;results(c).delete();prefs(c).edit().remove("total").remove("state").remove("plan").remove("cursor").remove("success").remove("duration").remove("current").remove("report").remove("best").apply();}
 static String display(String place){return place.replace("|"," • ").replace("@current","انتخاب فعلی");}
 int orderVersion=1;
 String fixedMode="",fixedVariant="",fixedReadback="",roundInfo="";
 final HashMap<Integer,String[]> savedRoutes=new HashMap<>();
 void loadSavedRoutes(){
  String profile=store.getString("profile54","عمومی");
  HashSet<String> seen=new HashSet<>();
  for(int k:top.keySet())seen.add(Arrays.toString(job(k)));
  try(Networks db=new Networks(this);android.database.Cursor rows=db.getReadableDatabase().rawQuery("SELECT place,mode,cfg,info FROM routes WHERE net=? ORDER BY rowid DESC LIMIT 500",new String[]{profile})){
   while(rows.moveToNext()){
    String[] j={rows.getString(0),rows.getString(1),rows.getString(2)};
    if(!j[0].contains("|")||j[0].contains("@current")||!seen.add(Arrays.toString(j)))continue;
    int id=totalJobs+savedRoutes.size();String info=rows.getString(3);
    double rank=1;
    try{
     String[] parts=info.split("•");
     double speed=Double.parseDouble(parts[0].trim().split(" ")[0]),ms=Double.parseDouble(parts[1].trim().split(" ")[0]);
     int replies=Integer.parseInt(parts[2].trim().split("/")[0]);
     rank=45*speed/(speed+3)+35*replies/5.0+20*200/(200+ms);
    }catch(RuntimeException ignored){}
    savedRoutes.put(id,j);top.put(id,rank);
   }
  }catch(android.database.sqlite.SQLiteException ignored){}
 }
 Adaptive learn;Insights history;String profile,swapKey;int strategy;
 long connectedSince;
 String[] rawJob(int index){
  int[] a=ScanOrder.at(index,places.size(),modes.size(),variants.size(),orderVersion);
  return new String[]{places.get(a[0]),modes.get(a[1]),variants.get(a[2])};
 }
 void prioritize(int i,int total){
  if(strategy<3||i>=horizon()||i<learn.swaps.size())return;
  if(i!=learn.swaps.size())throw new Halt("ترتیب صف ذخیره‌شده ناقص است");
  int best=i;double high=-1e9;
  for(int n=i;n<Math.min(total,i+48);n++){
   String[] j=rawJob(learn.id(n));double s=learn.merit(j)-(n-i)*.08;
   if(predictive())s=scout.choose(j,i,s)+bonus(j);if(strategy==4&&i%7==6&&!learn.modes.containsKey(j[1]))s+=80;
   if(s>high){high=s;best=n;}
  }
  for(int id:learn.warm){
   int pos=learn.pos(id);if(pos<i)continue;
   String[] candidate=rawJob(id);double s=learn.merit(candidate);if(predictive())s=scout.choose(candidate,i,s)+bonus(candidate);if(s>high){high=s;best=pos;}
  }
  if(i==0&&ultra()&&healthyId>=0&&healthyId<total)best=learn.pos(healthyId);learn.swap(best);
  if(!store.edit().putString(swapKey,new JSONArray(learn.swaps).toString()).commit())throw new Halt("ذخیرهٔ ترتیب ممکن نشد");
 }
 void remember(String[] j,Result r,long duration){
  try{history.record(profile,j,r,duration);}catch(Exception e){store.edit().putBoolean("historyFailure",true).apply();}
 }
 String[] job(int index){
  if(savedRoutes.containsKey(index))return savedRoutes.get(index);
  int[] idx=ScanOrder.at(learn.id(index),places.size(),modes.size(),variants.size(),orderVersion);
  return new String[]{places.get(idx[0]),modes.get(idx[1]),variants.get(idx[2])};} void readArray(String s,ArrayList<String> dest)throws Exception{
  JSONArray a=new JSONArray(s);for(int i=0;i<a.length();i++)dest.add(a.getString(i));}
 void saveResult(int index,String[] j,Result r)throws Exception{
  boolean learnable=!r.onlineOnly&&(r.score>0||r.status.startsWith("اتصال ناموفق")||r.status.contains("پایان مهلت"));if(learnable)remember(j,r,0);
  if(predictive()&&learnable)scout.feedback(j,r.score>0,r.connectMs);if(strategy>=4&&learnable)learn.add(j,0,r.score>0,r.connectMs,r.score);
  JSONObject o=new JSONObject();if(predictive())o.put("confidence",scout.confidence(j));o.put("connectMs",r.connectMs);o.put("jitter",r.jitter);o.put("index",index);o.put("probes",5);o.put("elapsedMs",r.elapsedMs);o.put("ip",r.ip);o.put("checks",r.comparisons);o.put("distinct",r.distinct);o.put("ipChange",r.lastIpChange);o.put("location",display(j[0]));o.put("mode",j[1]);o.put("requested",j[2].replace("|"," · "));o.put("selected",verifiedVariant);o.put("status",r.status);o.put("actual",r.actual);o.put("speed",r.speed);o.put("ms",r.ms);o.put("replies",r.replies);o.put("score",r.score);o.put("time",System.currentTimeMillis());
  Networks.put(this,j,r);synchronized(this){try(OutputStream out=new FileOutputStream(results(this),true)){out.write((o.toString()+"\n").getBytes("UTF-8"));}
  include(o);}if(r.score>0)top.put(index,Live.rank(o,store.getInt("priority",0)));
  SharedPreferences.Editor ed8=store.edit();if(ultra()&&r.score>0&&Ultra.healthy(r.speed,r.replies,r.ms))ed8.putString("healthy8:"+profile,Adaptive.key(j)).putLong("healthyTime8:"+profile,System.currentTimeMillis());if(!ed8.putInt("cursor",index+1).putInt("success",top.size()).putLong("duration",now()-start).commit())throw new Halt("ذخیرهٔ موقعیت صف انجام نشد");
 }
 final HashMap<Integer,Double> top=new HashMap<>();
 Map<String,Double> topMap(){Map<String,Double> out=new HashMap<>();for(int k:top.keySet())out.put(""+k,top.get(k));return out;}
 void returnHome(){
  try{if(inApp()){Intent i=new Intent(this,Main.class).setAction("ws.results").addFlags(Intent.FLAG_ACTIVITY_NEW_TASK|Intent.FLAG_ACTIVITY_SINGLE_TOP|Intent.FLAG_ACTIVITY_CLEAR_TOP);startActivity(i);}}catch(Exception ignored){}}
 void runPlan(boolean inventory){
  int replay=store.getInt("replay",-1);String end="پایان بررسی";boolean complete=false;
  try{
   scout=new Scout();learn=new Adaptive();history=new Insights(this);profile=store.getString("profile54","عمومی");strategy=store.getInt("scheme54",0);connectedSince=0;
   metrics=new Metrics(this,profile);try{history.load(profile,learn,scout);}catch(Exception ignored){}
   if(strategy>=3||continueOn)try(Networks db=new Networks(this);android.database.Cursor old=db.getReadableDatabase().rawQuery("SELECT place,mode,cfg FROM routes WHERE net=? ORDER BY rowid DESC LIMIT 300",new String[]{profile})){
    while(old.moveToNext()){
     String[] routeInfo={old.getString(0),old.getString(1),old.getString(2)};
     if(!learn.routes.containsKey(Adaptive.key(routeInfo)))learn.add(routeInfo,604800000L,true,0,50);
    }
   }catch(Exception ignored){}
   try{learn.shared.putAll(Adaptive.parse(store.getString("community:"+profile,""),PROTOCOLS,PORTS));}catch(Exception ignored){}
   catalog=ServerCatalog.read(this);fixedMode=fixedVariant=fixedReadback=roundInfo="";orderVersion=ScanOrder.BY_LOCATION;manualPause=false;canDelete=store.getBoolean("once",false);store.edit().remove("once").apply();matches.clear();hits=0;liveSummary="";route=pair=variant=verifiedVariant="";position=totalJobs=0;keepScreen();step("آماده‌سازی اسکن");top.clear();savedRoutes.clear();places.clear();modes.clear();variants.clear();
   first=store.getBoolean("first",false);watch=store.getBoolean("watch",false);
   for(int i=0;i<50&&!inApp();i++)delay(250);if(!inApp())throw new Halt("صفحهٔ Windscribe پیدا نشد. آن را باز و قفل گوشی را باز نگه دارید. اگر مشکل ادامه داشت از تب دسترسی، سرویس را بررسی کنید.");
   home();manualPause=true;int index=0;
   if(replay==-2||replay==-3){
    String[] j={store.getString("libPlace",""),store.getString("libMode",""),store.getString("libCfg","")};
    route=display(j[0]);pair=j[1];variant=j[2];totalJobs=position=1;
    Result r=attempt(j[0],j[1],j[2]);
    Networks.put(this,j,r);
    end=r.score>0?route+String.format(Locale.US," • %.2f Mbps • %.0f ms",r.speed,r.ms):r.status;
    if(replay==-3)disconnect();else if(watch&&(r.score>0||r.onlineOnly)){manualPause=false;savedRoutes.put(0,j);top.put(0,r.score);guard(0,r.speed);}
    complete=true;return;
   }
   if(continueOn){
    JSONObject saved=new JSONObject(store.getString("plan","{}"));
    strategy=saved.optInt("strategy",0);swapKey="perm:"+saved.optString("token","legacy");orderVersion=saved.optInt("orderVersion",1);readArray(saved.getString("places"),places);readArray(saved.getString("modes"),modes);readArray(saved.getString("variants"),variants);
    int lastComplete=-1;if(ultra())Ultra.trimTail(results(this));JSONObject ranks=new JSONObject(store.getString("best","{}"));Iterator<String> keys=ranks.keys();
    while(keys.hasNext()){String k=keys.next();top.put(Integer.parseInt(k),ranks.getDouble(k));}
        try(BufferedReader br=new BufferedReader(new InputStreamReader(new FileInputStream(results(this)),"UTF-8"))){
     String row;while((row=br.readLine())!=null){check();JSONObject o=new JSONObject(row);if(ultra()){int current=o.getInt("index");if(current!=lastComplete+1)throw new Halt("شمارهٔ نتایج صف پیوسته نیست");lastComplete=current;}include(o);if(o.optDouble("score")>0)top.put(o.getInt("index"),Live.rank(o,store.getInt("priority",0)));}
    }catch(FileNotFoundException ignored){}
    index=store.getInt("cursor",0);if(ultra()){if(index>lastComplete+1)throw new Halt("نتایج ذخیره‌شده با صف سازگار نیست");index=Ultra.next(index,lastComplete);store.edit().putInt("cursor",index).putInt("success",top.size()).apply();}start=now()-store.getLong("duration",0);
   }else{
    ScanOrder.Plan plan;
    try{plan=ScanOrder.plan(catalog,PROTOCOLS,PORTS,store.getAll());}catch(IllegalArgumentException x){throw new Halt(x.getMessage());}
    places=plan.places;modes=plan.modes;variants=plan.variants;orderVersion=plan.order;
    if(store.getBoolean("here",false)){
     String site=currentSite(home());
     if(site.contains("@current"))throw new Halt("نام سرور فعلی خوانده نشد. یک سرور مشخص انتخاب کنید.");
     places.set(0,site);
    }
    if(orderVersion==4){Collections.shuffle(places);Collections.shuffle(modes);Collections.shuffle(variants);}
    JSONObject saved=new JSONObject();String token=UUID.randomUUID().toString();swapKey="perm:"+token;saved.put("token",token);saved.put("strategy",strategy);saved.put("catalog54",true);saved.put("catalog52",true);saved.put("orderVersion",orderVersion);saved.put("places",new JSONArray(places));saved.put("modes",new JSONArray(modes));saved.put("variants",new JSONArray(variants));
    if(results(this).exists()&&!results(this).delete())throw new Halt("پاک‌سازی نتیجه‌های پیشین انجام نشد");
    if(!store.edit().remove("perm:"+store.getString("permToken","legacy")).putString("permToken",token).putString("plan",saved.toString()).putString("best","{}").putInt("cursor",0).putInt("success",0).putLong("duration",now()-start).commit())throw new Halt("ذخیرهٔ موقعیت صف انجام نشد");
   }
   long total=(long)places.size()*modes.size()*variants.size();
   if(total<1||total>Integer.MAX_VALUE)throw new Halt("اندازهٔ صف معتبر نیست؛ فیلترها را بررسی کنید.");
   if(strategy>=3){
    JSONArray order=new JSONArray(store.getString(swapKey,"[]"));
    for(int k=0;k<order.length();k++){int x=order.getInt(k);if(x<k||x>=total)throw new Halt("ترتیب صف نامعتبر است");learn.swap(x);}
    if(learn.swaps.size()<Math.min(index,horizon()))throw new Halt("سابقهٔ صف ناقص است");
    learn.warmup(places,modes,variants);if(predictive())syncHints();healthyStart();
   }
   metrics.predictive=predictive();metrics.ultra=ultra();totalJobs=(int)total;LinkedHashSet<String> available=new LinkedHashSet<>();for(String m:modes)available.add(m.split(":")[0]);String overview=places.size()+" لوکیشن • "+modes.size()+" پروتکل و پورت • "+variants.size()+" تنظیم"+"\n"+String.join(" · ",available);
   store.edit().putString("report",overview).putInt("total",(int)total).commit();
   if(inventory){end="فهرست ذخیره شد؛ برای آزمون، ادامه را بزنید";complete=true;return;}
   replay=store.getInt("replay",-1);store.edit().remove("replay").apply();
   
   long batchStart=now();for(int i=replay>=0?replay:index;i<total;i++){
    check();
        if(replay<0)prioritize(i,(int)total);boolean grouped=orderVersion==ScanOrder.BY_LOCATION&&replay<0;
    roundInfo=predictive()?Scout.STAGES[Scout.stage(i)]+(scout.change>0?" • تغییر شرایط شبکه":""):grouped?"دور "+(i/places.size()+1)+" از "+(total/places.size())+"   •   لوکیشن "+(i%places.size()+1)+" از "+places.size():"";
    if(replay<0&&i-index>=3){double remaining=(now()-batchStart)/60000.0*(total-i)/(i-index);roundInfo+=remaining>=60?String.format(Locale.US," • حدود %.1f ساعت",remaining/60):" • حدود "+(int)Math.ceil(remaining)+" دقیقه";}String[] j=job(i);String head=(i+1)+" / "+total+"  "+display(j[0])+"  "+j[1]+"  "+j[2];
    position=i+1;route=display(j[0]);pair=j[1];variant=j[2];verifiedVariant="";store.edit().putString("current",head).apply();step("آماده‌سازی مسیر");
    Result r;
    long trialStarted=now();try{boolean reuse=grouped&&i%places.size()!=0||predictive()&&i>index&&replay<0&&fixedMode.equals(j[1])&&fixedVariant.equals(j[2])&&!fixedReadback.isEmpty();
    attemptedAt=0;r=attempt(j[0],j[1],j[2],reuse);r.setupMs=Math.max(0,attemptedAt-trialStarted);
    if(replay<0&&predictive()&&r.uncertain()){
     metrics.trial(r);metrics.retry++;step("بازآزمایی • "+display(j[0]));
     long again=now();attemptedAt=0;fixedMode="";r=attempt(j[0],j[1],j[2],false);r.setupMs=Math.max(0,attemptedAt-again);
     if(r.score>0||r.onlineOnly){metrics.rescued++;r.status="موفق پس از بازآزمایی • "+r.status;}
     else if(r.uncertain())r.status="نامشخص پس از بازآزمایی • "+r.status;
    }
    if(replay<0&&!first&&r.score>0){try{r=compareIP(j,r);}catch(Exception interrupted){r.status="موفق • بررسی آی‌پی ناتمام";r.elapsedMs=now()-trialStarted;saveResult(i,j,r);throw new Halt(cancelled?"متوقف شد • نتیجه ذخیره شد":"نتیجه ذخیره شد • "+interrupted.getMessage());}}}catch(Unavailable e){r=new Result();r.status=e.getMessage();}
    r.elapsedMs=now()-trialStarted;check();if(replay<0){metrics.trial(r);saveResult(i,j,r);}step(r.status);
    if(ScanOrder.finishAttempt(replay,first,r.score)||first&&r.onlineOnly){
     end=r.score>0?(replay<0?"توقف روی اولین موفقیت • ":"اتصال تأیید شد • ")+display(j[0]):r.status;
     roundInfo="";manualPause=false;if((r.score>0||r.onlineOnly)&&watch){top.put(i,r.score);guard(i,r.speed);}releaseScreen();complete=true;break;}
    if(i+1==total){disconnect();complete=true;end="اسکن کامل شد";}
   }
  }catch(Halt h){end=h.getMessage();}catch(Exception x){end="پایش متوقف شد • "+lastStage+" • "+x.getClass().getSimpleName();}
  finally{manualPause=false;canDelete=false;releaseScreen();if(metrics!=null){try{metrics.finish();}catch(Exception ignored){}metrics=null;}if(history!=null)try{history.close();}catch(Exception ignored){}learn=null;
   store.edit().putLong("duration",replay<=-2?store.getLong("duration",0):now()-start).putString("state",end).remove("replay").apply();
   notifyScan(end,true);
   progress=end;active=false;working=false;
   if(complete&&!cancelled)returnHome();
  }
 }
 boolean backupProbe(Network net){
  HttpsURLConnection h=null;
  try{
   if(net==null||!Main.vpn(this))return false;
   h=(HttpsURLConnection)net.openConnection(new URL("https://www.gstatic.com/generate_204"));
   h.setInstanceFollowRedirects(false);h.setConnectTimeout(1450);h.setReadTimeout(1450);h.setUseCaches(false);
   return h.getResponseCode()==204;
  }catch(IOException x){return false;}finally{if(h!=null)h.disconnect();}
 }
 boolean healthyNetwork(Network net)throws Exception{
  if(net==null||!Main.vpn(this))return false;
  boolean ok;
  try{ok=fetch(net,1)>0;}catch(IOException x){check();ok=backupProbe(net);}
  return ok&&Main.vpn(this)&&net.equals(getSystemService(ConnectivityManager.class).getActiveNetwork());
 }
 boolean verifiedOnline(String[] j)throws Exception{
  String city=j[0].split("\\|")[1];ConnectivityManager cm=getSystemService(ConnectivityManager.class);
  Network net=cm.getActiveNetwork();
  if(!confirmed(safe(),city,j[1])||!healthyNetwork(net))return false;
  delay(350);
  return net.equals(cm.getActiveNetwork())&&confirmed(safe(),city,j[1]);
 }
 int nextRoute(int current,Map<Integer,Long> blocked,boolean outage){
  String[] src=job(current);String country=Policy.country(src[0]);int best=-1;double high=-1;
  long clock=now();
  for(Map.Entry<Integer,Double> e:top.entrySet()){
   int k=e.getKey();if(k==current||blocked.getOrDefault(k,0L)>clock||e.getValue()<=0)continue;
   String[] dest=job(k);boolean same=dest[0].equals(src[0]);
   if(same&&dest[1].equals(src[1])&&dest[2].equals(src[2]))continue;
   int group=Policy.group(country,Policy.country(dest[0]),same);
   double score=group*110+e.getValue();
   if(score>high||score==high&&k<best){best=k;high=score;}
  }
  if(best<0&&outage&&blocked.getOrDefault(current,0L)<=clock)return current;
  return best;
 }
 void guard(int index,double base)throws Exception{loadSavedRoutes();totalJobs=0;connectedSince=now();
  Scout.Trend trend=new Scout.Trend();int weak=0,failures=0,uncertain=0;long retryOrigin=0;int repeatAttempts=0;
  long quality=now()+45000,probe=now()+9000;
  long received=android.net.TrafficStats.getTotalRxBytes(),trafficAt=now();
  HashMap<Integer,Long> blocked=new HashMap<>();
  ConnectivityManager cm=getSystemService(ConnectivityManager.class);
  step("پایش فعال • "+display(job(index)[0]));
  while(watch&&!cancelled){
   delay(950);
   if(!inApp()){step("پایش مکث کرد • به Windscribe برگردید");for(int pause=0;pause<60&&!inApp();pause++)delay(500);if(!inApp())throw new Halt("پایش مستقیم به صفحهٔ باز Windscribe نیاز دارد");step("بررسی دوبارهٔ وضعیت اتصال");}
   String[] j=job(index);String city=j[0].split("\\|")[1];
   Tree t=safe();boolean outage=t.disconnected()&&!t.connected()&&!t.connecting()&&!Main.vpn(this);
   if(outage){
    step("بررسی دوبارهٔ قطعی");delay(850);t=safe();
    if(!idle(t)||!t.disconnected()||Main.vpn(this))continue;
   }else{
    if(!confirmed(t,city,j[1])){
     if(t.connecting()){uncertain=0;step("Windscribe در حال اتصال است");delay(1500);continue;}
     if(!Main.vpn(this)&&t.connected()){if(++uncertain<6)continue;step("Windscribe روشن است ولی شبکهٔ VPN تأیید نشده • بررسی مجدد");delay(2500);continue;}if(++uncertain<4)continue;
     throw new Halt("مسیر در Windscribe تغییر کرد یا قابل تأیید نیست. اتصال دست‌نخورده ماند.");
    }
    uncertain=0;
    if(now()<probe)continue;
    Network activeNet=cm.getActiveNetwork();
    boolean ok=healthyNetwork(activeNet);
    if(!Objects.equals(activeNet,cm.getActiveNetwork())||!confirmed(safe(),city,j[1])){failures=weak=0;continue;}
    if(!ok){
     weak=0;probe=now()+1000;
     if(ultra()&&now()-connectedSince<90000){failures=0;step("بررسی مجدد پیش از تعویض");probe=now()+5000;continue;}if(++failures<4){step("بررسی اینترنت • "+failures+" از ۴");continue;}
     if(healthyNetwork(activeNet)){failures=0;continue;}if(!store.getBoolean("qualitySwitch",false)){failures=0;probe=now()+10000;step("سنجش پاسخ نداد • تونل همچنان فعال است");continue;}
    }else{
     failures=0;probe=now()+9000;
     if(now()<quality||!store.getBoolean("qualitySwitch",false))continue;
     Result r=measure(city,j[1]);
     if(!confirmed(safe(),city,j[1])||!Objects.equals(activeNet,cm.getActiveNetwork())){weak=0;continue;}
     if(r.score<=0){weak=0;quality=now()+15000;step("سرور سنجش پاسخ نداد • اتصال حفظ شد");continue;}
     boolean forecast=predictive()&&trend.warn(Adaptive.key(j),r.speed,r.ms);boolean low=Policy.weakDirect(r.speed,r.replies,r.ms,base);
     if(ultra()){
      long count=android.net.TrafficStats.getTotalRxBytes(),dt=now()-trafficAt;
      boolean busy=Ultra.busy(received,count,dt);received=count;trafficAt=now();
      if(low&&busy){weak=0;quality=now()+20000;step("ترافیک زیاد دستگاه • بررسی مجدد پیش از تعویض");continue;}
     }
     if(!low){weak=0;base=base<=0?r.speed:base*.75+r.speed*.25;quality=now()+(forecast?12000:55000);step(forecast?"روند نزولی • بررسی زودتر بدون تعویض":"پایش فعال • "+display(j[0]));continue;}
     if(++weak<3){quality=probe=now()+12000;step("افت کیفیت • در انتظار تأیید افت پایدار");continue;}
    }
   }
   if(outage){delay(750);Tree verified=safe();if(!idle(verified)||!verified.disconnected()||Main.vpn(this))continue;}
   if(!outage&&!confirmed(safe(),city,j[1]))continue;if(!outage&&failures>0&&healthyNetwork(cm.getActiveNetwork())){failures=0;continue;}
   if(outage||ultra()){
    boolean carrier=false;for(Network n:cm.getAllNetworks()){NetworkCapabilities cap=cm.getNetworkCapabilities(n);if(cap!=null&&cap.hasCapability(NetworkCapabilities.NET_CAPABILITY_INTERNET)&&cap.hasCapability(NetworkCapabilities.NET_CAPABILITY_NOT_VPN)){carrier=true;break;}}
    if(!carrier){step("شبکهٔ اصلی در دسترس نیست • انتظار برای بازگشت");delay(2000);continue;}
   }
   boolean moved=false;int tries=0;
   while(tries<4){
    check();int candidate=outage&&tries==0&&now()>=retryOrigin&&blocked.getOrDefault(index,0L)<=now()?index:nextRoute(index,blocked,outage||tries>0);
    if(candidate<0&&outage&&tries==0&&now()>=retryOrigin)candidate=index;if(candidate<0)break;
    String[] to=job(candidate);tries++;if(candidate==index){repeatAttempts++;retryOrigin=now()+Math.min(30000L,8000L*repeatAttempts);}
    route=display(to[0]);pair=to[1];variant=to[2];verifiedVariant="";step("تلاش برای بازیابی • "+display(to[0])+" • "+to[1]);
    Result result;
    try{result=attempt(to[0],to[1],to[2]);}catch(Unavailable x){blocked.put(candidate,now()+90000);continue;}
    if(result.score>0&&result.replies>=3&&verifiedOnline(to)){
     if(index!=candidate)blocked.put(index,now()+90000);
     index=candidate;base=result.speed;position=index+1;moved=true;
     step("بازیابی تأیید شد • "+display(to[0]));break;
    }
    if(result.score==0&&confirmed(safe(),to[0].split("\\|")[1],to[1])&&backupProbe(cm.getActiveNetwork())&&verifiedOnline(to)){
     if(index!=candidate)blocked.put(index,now()+90000);
     index=candidate;position=index+1;base=0;moved=true;step("اینترنت تأیید شد • سرعت نامشخص");break;
    }
    blocked.put(candidate,now()+90000);
   }
   if(moved||tries>0){if(metrics!=null){if(moved)metrics.recovered++;else metrics.failedRecovery++;}trend.reset();Result event=new Result();event.status=(outage?"قطعی":"افت کیفیت")+(moved?" • بازیابی شد":" • تأیید نشد");remember(j,event,Math.max(1,now()-connectedSince));connectedSince=now();}if(moved){repeatAttempts=0;retryOrigin=now()+30000;}failures=weak=uncertain=0;quality=now()+(ultra()&&moved?100000:45000);probe=now()+8000;
   if(!moved){
    if(tries==0&&!outage){step("جایگزین مناسبی نیست • اتصال حفظ شد");continue;}
    step("بازیابی تأیید نشد • بررسی مجدد");delay(3500);
    Tree check=safe();
    if(check.connected()&&Main.vpn(this)){
     boolean matched=false;
     for(int k:top.keySet()){String[] x=job(k);if(confirmed(check,x[0].split("\\|")[1],x[1])){matched=true;index=k;break;}}
     if(!matched)throw new Halt("اتصال دیگری فعال شده؛ تغییر مسیر متوقف شد");
    }
   }
  }
 }
}


