package app.windsmart.monitor;
import java.util.*;
import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
final class Scout {
 static final int[] END={5,20,60,160};
 static int stage(int i){int k=0;while(k<END.length&&i>=END[k])k++;return k;}
 static final String[] STAGES={"سابقه","جایگزین","تنوع","گسترش","تکمیل"};
 static final class Arm {
  double weight,good,load;int n,won;
  void add(long age,boolean ok,long ms,int slot,int day){
   double w=.45*Math.pow(.5,age/900000.)+.35*Math.pow(.5,age/86400000.)+.2*Math.pow(.5,age/2419200000.);
   w*=slot==0?1:.64;w*=day==0?1:.84;
   weight+=w;n++;if(ok){good+=w;won++;load+=w*Math.min(20000,ms);}
  }
  double mean(){return (good+1)/(weight+2);}
  double credit(){
   double trust=weight/(2+weight);
   return 55*mean()+.32*Adaptive.lower(won,n)*trust+9/Math.sqrt(1+weight)-Math.min(8,load/Math.max(.1,good)/1000);
  }
 }
 final Map<String,Arm> arms=new HashMap<>();
 final Map<String,Integer> visits=new HashMap<>();
 final Map<String,Double> hints=new HashMap<>();
 final Calendar clock=Calendar.getInstance();
 int failures,change;
 int total;
 String lastMode="";
 void add(String[] j,long age,boolean ok,long ms){
  long t=System.currentTimeMillis();clock.setTimeInMillis(t);
  int slot=clock.get(Calendar.HOUR_OF_DAY)/6,day=clock.get(Calendar.DAY_OF_WEEK);
  clock.setTimeInMillis(t-Math.max(0,age));
  int sd=slot-clock.get(Calendar.HOUR_OF_DAY)/6,dd=day-clock.get(Calendar.DAY_OF_WEEK);
  for(String k:new String[]{Adaptive.key(j),j[1],j[0],j[2]})
   arms.computeIfAbsent(k,x->new Arm()).add(Math.max(0,age),ok,ms,sd,dd);
  total++;
 }
 void feedback(String[] j,boolean ok,long ms){
  lastMode=j[1];
  if(ok)failures=0;else failures++;
  if(failures>=4){change=12;failures=0;visits.clear();}
  else if(change>0)change--;
  visits.put(j[1],visits.getOrDefault(j[1],0)+1);
  add(j,0,ok,ms);
 }
 double score(String key){Arm a=arms.get(key);return a==null?36.5:a.credit();}
 double choose(String[] j,int i,double legacy){
  int phase=stage(i);
  double score=.5*score(Adaptive.key(j))+.25*score(j[1])+.15*score(j[0])+.1*score(j[2]);
  double explore=Math.sqrt(Math.log(2+i)/(1+visits.getOrDefault(j[1],0)));
  double imported=hints.getOrDefault(portable(j),0.);
  return (change>0?.36:1)*(score+.18*legacy+imported)+(change>0?16:phase==0?1:phase==1?7:phase==2?12:5)*explore+(phase>0&&lastMode.equals(j[1])?-2:0);
 }
 int confidence(String[] j){Arm a=arms.get(Adaptive.key(j));return a==null?-1:(int)Math.round(Adaptive.lower(a.won,a.n));}
 static String portable(String[] j){return j[0].replace("|"," ").toLowerCase(Locale.ROOT)+"\t"+j[1].toLowerCase(Locale.ROOT);}
 static String token(String key){
  try{byte[] hash=MessageDigest.getInstance("SHA-256").digest(key.getBytes(StandardCharsets.UTF_8));StringBuilder out=new StringBuilder();for(int i=0;i<12;i++){int b=hash[i]&255;out.append(Integer.toHexString(256+b).substring(1));}return out.toString();}catch(Exception e){throw new IllegalStateException(e);}
 }
 static Map<String,Double> parse(String text){
  if(text.length()>40000||!text.startsWith("WS2\n"))throw new IllegalArgumentException();
  Map<String,Double> out=new HashMap<>();
  for(String s:text.substring(4).split("\n")){
   String[] f=s.split(",",-1);if(f.length!=3||!f[0].matches("[0-9a-f]{24}"))throw new IllegalArgumentException();
   int n=Integer.parseInt(f[1]),ok=Integer.parseInt(f[2]);if(n<1||ok<1||ok>n||n>10000000)throw new IllegalArgumentException();
   out.put(f[0],5+10.0*ok/n);
  }
  if(out.isEmpty()||out.size()>512)throw new IllegalArgumentException();return out;
 }
 static final class Trend {
  double rate,lat;int risk;String id="";
  void reset(){rate=lat=0;risk=0;id="";}
  boolean warn(String key,double speed,double ms){
   if(!key.equals(id)){reset();id=key;}
   if(speed<=0||ms<=0){risk=0;return false;}
   boolean falling=rate>0&&speed<rate*.78&&ms>lat*1.35;
   risk=falling?risk+1:0;rate=rate==0?speed:.8*rate+.2*speed;lat=lat==0?ms:.8*lat+.2*ms;
   return risk>=2;
  }
 }
}
