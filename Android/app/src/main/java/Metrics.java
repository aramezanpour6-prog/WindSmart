package app.windsmart.monitor;
import android.content.*;
import android.os.*;
import java.util.*;
final class Metrics {
 final long start=SystemClock.elapsedRealtime(),cpu=android.os.Process.getElapsedCpuTime();
 long first=-1,setup,connect,bytes,peak;
 int attempts,ok,unknown,retry,rescued,recovered,saved,failedRecovery;
 final SharedPreferences p;
 final String net;
 boolean predictive,ultra;
 Metrics(Context context,String profile){p=context.getSharedPreferences("bench7",0);net=profile;}
 long elapsed,scanCpu,payload; synchronized void trial(Direct.Result r){
  elapsed=Math.max(1,SystemClock.elapsedRealtime()-start);scanCpu=android.os.Process.getElapsedCpuTime()-cpu;payload=bytes;attempts++;setup+=r.setupMs;connect+=r.connectMs;
  if(r.score>0||r.onlineOnly){ok++;if(first<0)first=SystemClock.elapsedRealtime()-start;}
  if(r.uncertain())unknown++;
  peak=Math.max(peak,Runtime.getRuntime().totalMemory()-Runtime.getRuntime().freeMemory());
 }
 void finish(){
  if(attempts==0)return;
  
  String id=(ultra?"ultra:":predictive?"new:":"classic:")+net;
  String result=String.format(Locale.US,"زمان تا اولین اتصال  %s\n%d تلاش • %d اتصال • %.1f آزمون در دقیقه\nتنظیم %.2f و اتصال %.2f ثانیه در هر تلاش\nنامشخص %d • بازآزمایی %d • موفق پس از تکرار %d\nبازیابی موفق %d • ناموفق %d • تغییر تنظیم تکراری حذف‌شده %d\nدادهٔ سنجش %.1f KiB  •  حافظهٔ جاوا %.1f MiB  • CPU %.1f s",first<0?"—":String.format(Locale.US,"%.2f s",first/1000.),attempts,ok,60000.*attempts/elapsed,setup/1000./attempts,connect/1000./attempts,unknown,retry,rescued,recovered,failedRecovery,saved,payload/1024.,peak/1048576.,scanCpu/1000.);
  p.edit().putString(id,result).apply();
 }
}

