package app.windsmart.monitor;
import android.content.*;
import android.database.*;
import android.database.sqlite.*;
import java.util.*;
final class Insights extends SQLiteOpenHelper {
 Insights(Context c){super(c,"insights.db",null,1);setWriteAheadLoggingEnabled(true);}
 public void onCreate(SQLiteDatabase d){
  d.execSQL("CREATE TABLE events(net TEXT,place TEXT,mode TEXT,cfg TEXT,tm INTEGER,ok INTEGER,connect INTEGER,score REAL,ms REAL,speed REAL,jitter REAL,replies INTEGER,status TEXT,uptime INTEGER)");
  d.execSQL("CREATE INDEX network_time ON events(net,tm DESC)");
 }
 public void onUpgrade(SQLiteDatabase d,int old,int now){}
 void record(String net,String[] j,Direct.Result r,long uptime){
  SQLiteDatabase db=getWritableDatabase();
  db.execSQL("INSERT INTO events VALUES(?,?,?,?,?,?,?,?,?,?,?,?,?,?)",new Object[]{net,j[0],j[1],j[2],System.currentTimeMillis(),r.score>0?1:0,r.connectMs,r.score,r.ms,r.speed,r.jitter,r.replies,r.status,uptime});
 }
 void load(String net,Adaptive a,Scout scout){
  long now=System.currentTimeMillis();
  try(Cursor c=getReadableDatabase().rawQuery("SELECT place,mode,cfg,tm,ok,connect,score FROM events WHERE net=? AND uptime=0 ORDER BY tm DESC LIMIT 5000",new String[]{net})){
   while(c.moveToNext()){String[] j={c.getString(0),c.getString(1),c.getString(2)};long age=Math.max(0,now-c.getLong(3));a.add(j,age,c.getInt(4)==1,c.getLong(5),c.getDouble(6));scout.add(j,age,c.getInt(4)==1,c.getLong(5));}
  }
 }
 String exchange(String net){
  StringBuilder b=new StringBuilder("WS2\n");
  try(Cursor c=getReadableDatabase().rawQuery("SELECT place,mode,count(*),sum(ok) FROM events WHERE net=? AND uptime=0 GROUP BY place,mode HAVING sum(ok)>0 ORDER BY max(tm) DESC LIMIT 512",new String[]{net})){
   while(c.moveToNext())b.append(Scout.token(Scout.portable(new String[]{c.getString(0),c.getString(1)}))).append(",").append(c.getInt(2)).append(",").append(c.getInt(3)).append("\n");
  }return b.toString();
 }
 String export(String net){
  StringBuilder b=new StringBuilder("WS1\n");
  try(Cursor c=getReadableDatabase().rawQuery("SELECT mode,count(*),sum(ok) FROM events WHERE net=? AND uptime=0 GROUP BY mode HAVING count(*)>=5",new String[]{net})){
   while(c.moveToNext())if(Adaptive.allowed(c.getString(0),Direct.PROTOCOLS,Direct.PORTS))b.append(c.getString(0).toLowerCase(Locale.ROOT)).append(",").append(c.getInt(1)).append(",").append(c.getInt(2)).append("\n");
  }return b.toString();
 }
 String report(String net){
  StringBuilder b=new StringBuilder();
  try(Cursor c=getReadableDatabase().rawQuery("SELECT mode,count(*),sum(ok),avg(case when ok=1 then connect end),avg(case when ok=1 then speed end),avg(case when ok=1 then ms end) FROM events WHERE net=? AND uptime=0 GROUP BY mode ORDER BY sum(ok) DESC",new String[]{net})){
   while(c.moveToNext())b.append(String.format(Locale.US,"%s    %d/%d    %.1fs    %.2f Mbps    %.0f ms   ≥ %.0f%%\n",c.getString(0),c.getInt(2),c.getInt(1),c.getDouble(3)/1000,c.getDouble(4),c.getDouble(5),Adaptive.lower(c.getInt(2),c.getInt(1))));
  }
  try(Cursor c=getReadableDatabase().rawQuery("SELECT status,uptime FROM events WHERE net=? AND uptime>0 ORDER BY tm DESC LIMIT 8",new String[]{net})){
   while(c.moveToNext())b.append(c.getString(0)).append(" • ").append(c.getLong(1)/1000).append("s\n");
  }return b.length()==0?"هنوز داده‌ای ثبت نشده است":b.toString();
 }
}
