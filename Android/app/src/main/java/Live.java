package app.windsmart.monitor;
import android.content.*;
import android.app.*;
import android.os.*;
import java.util.*;
import java.io.*;
import org.json.*;
public final class Live extends BroadcastReceiver {
 static PendingIntent action(Context c,String a,boolean mutable){
  return PendingIntent.getBroadcast(c,73,new Intent(c,Live.class).setAction(a),PendingIntent.FLAG_UPDATE_CURRENT|(mutable?(Build.VERSION.SDK_INT>=31?PendingIntent.FLAG_MUTABLE:0):PendingIntent.FLAG_IMMUTABLE));
 }
 static void buttons(Context c,Notification.Builder b){
  b.addAction(new Notification.Action.Builder((android.graphics.drawable.Icon)null,"توقف اسکن",action(c,"stop",false)).build());
  boolean only=Direct.prefs(c).getBoolean("passed",false);
  b.addAction(new Notification.Action.Builder((android.graphics.drawable.Icon)null,only?"همه":"فقط موفق",action(c,"toggle",false)).build());
  b.addAction(new Notification.Action.Builder((android.graphics.drawable.Icon)null,"فیلتر",action(c,"find",true)).addRemoteInput(new RemoteInput.Builder("term").setLabel("شهر، پروتکل یا پورت • * برای همه").build()).build());

 }
 public void onReceive(Context c,Intent i){
  Direct d=Direct.service;if(d==null||!Direct.working)return;
  String a=i.getAction();SharedPreferences p=Direct.prefs(c);
  if("stop".equals(a)){Direct.stopScan();return;}
  if("toggle".equals(a))p.edit().putBoolean("passed",!p.getBoolean("passed",false)).apply();
  else if("find".equals(a)){
   Bundle v=RemoteInput.getResultsFromIntent(i);if(v==null)return;
   String q=Direct.clean(v.getCharSequence("term"));p.edit().putString("filter",q.equals("*")?"":q.substring(0,Math.min(80,q.length()))).apply();
  }else return;
  d.reloadMatches();
 }
 static String text(JSONObject o){return o.optString("location")+" "+o.optString("mode")+" "+o.optString("selected")+" "+o.optString("requested")+" "+o.optString("status");}
 static double rank(JSONObject o,int sort){if(sort>=4)return Rank.profile(o.optDouble("score",0),o.optDouble("speed",0),o.optInt("replies"),o.optDouble("ms",0),o.optDouble("jitter",-1),sort);return Rank.value(o.optDouble("score",0),o.optDouble("speed",0),Math.round(5f*o.optInt("replies")/o.optInt("probes",3)),o.optInt("ip",-1),sort);}
}
