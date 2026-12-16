package app.windsmart.monitor;
import android.app.*;
import android.content.*;
import android.os.*;
import android.service.notification.*;
import java.util.*;
public class Link extends NotificationListenerService{
 static final String PKG="com.windscribe.vpn";
 static volatile String current="",notice="";
 static volatile boolean ready;
 static volatile Link active;
 private final Handler timer=new Handler(Looper.getMainLooper());
 private String last="",lastAction="";
 private long tested=0,sent=0,absentSince=0,healthySince=0;
 private int attempts=0;
 public void onListenerConnected(){active=this;ready=true;check();}
 public void onListenerDisconnected(){active=null;ready=false;current="";timer.removeCallbacksAndMessages(null);}
 public void onDestroy(){onListenerDisconnected();super.onDestroy();}
 public void onNotificationPosted(StatusBarNotification item){if(PKG.equals(item.getPackageName()))check();}
 public void onNotificationRemoved(StatusBarNotification item){if(PKG.equals(item.getPackageName()))check();}
 public static void reload(){Link l=active;if(l!=null)l.timer.post(l::check);}
 private void check(){
 timer.removeCallbacksAndMessages(null);
 SharedPreferences p=getSharedPreferences("history",0);
 if(Direct.working||Engine.running()||!ready||!p.getBoolean("link",false)||(!p.getBoolean("bg",false)&&!Main.foreground)){current="";notice="";return;}
 boolean connected=Main.vpn(this);
 PendingIntent candidate=null;String label="",id="";
 try{
 StatusBarNotification[] all=getActiveNotifications();
 if(all==null)return;
 for(StatusBarNotification item:all){
 if(!PKG.equals(item.getPackageName()))continue;
 Notification n=item.getNotification();
 if(!item.isOngoing()&& !Notification.CATEGORY_SERVICE.equals(n.category))continue;
 CharSequence text=n.extras.getCharSequence(Notification.EXTRA_TITLE);
 if(text!=null){label=text.toString().replaceAll("[\\r\\n|]"," ").trim();if(label.length()>105)label=label.substring(0,105);}
 if(n.actions!=null)for(Notification.Action a:n.actions){
 if(a.actionIntent==null||!PKG.equals(a.actionIntent.getCreatorPackage()))continue;
 String name=String.valueOf(a.title).trim().toLowerCase(Locale.ROOT);
 if(Arrays.asList("connect","retry","reconnect","resume","try again","اتصال","اتصال مجدد","تلاش مجدد","ادامه").contains(name)){candidate=a.actionIntent;id=item.getKey();}
 }
 }
 }catch(Exception e){notice="خواندن اعلان ممکن نشد";return;}
 long now=SystemClock.elapsedRealtime();
 current=label;
 if(connected){absentSince=0;if(healthySince==0)healthySince=now;if(now-healthySince>=4000){attempts=0;sent=0;lastAction="";notice="";}else timer.postDelayed(this::check,4200-(now-healthySince));
 if(!Main.busy&&p.getBoolean("bg",false)&&!label.isEmpty()&&!last.equals(label)&&(tested==0||now-tested>=60000)){last=label;tested=now;new Thread(()->Main.test(this,true)).start();}
 return;}
 last="";
 healthySince=0;if(!p.getBoolean("auto",false)){absentSince=0;notice="";return;}if(absentSince==0)absentSince=now;if(now-absentSince<1300){notice="بررسی دوبارهٔ قطعی";timer.postDelayed(this::check,1400-(now-absentSince));return;}
 if(candidate==null){notice="دکمهٔ اتصال در اعلان در دسترس نیست";return;}
 if(!id.equals(lastAction)){lastAction=id;}
 if(attempts>=3){notice="سه تلاش انجام شد؛ برنامه اصلی را بررسی کنید";return;}
 long interval=attempts==1?10000:20000;if(sent>0&&now-sent<interval){timer.postDelayed(this::check,interval+100-(now-sent));return;}
 if(!p.getBoolean("bg",false)&&!Main.foreground)return;
 if(Main.vpn(this)||Direct.working||Engine.running())return;try{sent=now;attempts++;candidate.send();notice="درخواست اتصال مجدد ارسال شد";timer.postDelayed(this::check,2500);}
 catch(Exception e){notice="ویندسکرایب درخواست را نپذیرفت";}
 }
}


