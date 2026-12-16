package app.windsmart.monitor;
import android.content.*;
import android.database.*;
import android.database.sqlite.*;
import android.net.*;
import android.telephony.TelephonyManager;
import java.util.*;
final class Networks extends SQLiteOpenHelper {
 Networks(Context c){super(c,"routes.db",null,1);}
 public void onCreate(SQLiteDatabase db){db.execSQL("CREATE TABLE routes(net TEXT,place TEXT,mode TEXT,cfg TEXT,info TEXT, UNIQUE(net,place,mode,cfg))");}
 public void onUpgrade(SQLiteDatabase d,int a,int b){}
 static String suggest(Context c){
  try{
   ConnectivityManager cm=c.getSystemService(ConnectivityManager.class);
   boolean cell=false;
   for(Network n:cm.getAllNetworks()){
    NetworkCapabilities cap=cm.getNetworkCapabilities(n);
    if(cap==null||!cap.hasCapability(NetworkCapabilities.NET_CAPABILITY_INTERNET)||cap.hasTransport(4))continue;
    if(cap.hasTransport(1)){
     String ssid=c.getSystemService(android.net.wifi.WifiManager.class).getConnectionInfo().getSSID().replace("\"","");
     return ssid.isEmpty()||ssid.contains("unknown")?"Wi-Fi":ssid;
    }
    cell|=cap.hasTransport(0);
   }
   if(cell){
    TelephonyManager t=c.getSystemService(TelephonyManager.class);
    switch(t.getNetworkOperator()){case "43211":return "همراه اول";case "43235":return "ایرانسل";case "43220":return "رایتل";default:return t.getNetworkOperatorName();}
   }
  }catch(Exception ignored){}
  return "";
 }
 static void put(Context c,String[] j,Direct.Result r){
  if(r.score<=0||j[0].contains("@current"))return;
  try(Networks h=new Networks(c)){
   h.getWritableDatabase().execSQL("INSERT OR REPLACE INTO routes VALUES(?,?,?,?,?)",new Object[]{Direct.prefs(c).getString("profile54","عمومی"),j[0],j[1],j[2],String.format(Locale.US,"%.2f Mbps   •   %.0f ms   •   %d/5",r.speed,r.ms,r.replies)});
  }catch(SQLiteException e){Direct.prefs(c).edit().putBoolean("libraryError",true).apply();}
 }
}