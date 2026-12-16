package app.windsmart.monitor;
import java.util.*;
final class Adaptive {
 static double lower(int ok,int n){
  if(n<=0||ok<=0)return 0;double p=ok/(double)n,z=1.96;
  return 100*(p+z*z/(2*n)-z*Math.sqrt((p*(1-p)+z*z/(4*n))/n))/(1+z*z/n);
 }
 static final int LIMIT=512;
 static final class Stat {
  int n,ok,streak;double good,weight,time,quality;long last;
  void add(long age,boolean success,long ms,double score){
   if(age==0&&success)streak=0;else if(age<1209600000L&&(ok==0||age==0)&&!success)streak++;
   double w=Math.pow(.5,Math.max(0,age)/604800000.0);
   weight+=w;n++;
   if(success){good+=w;ok++;time+=w*ms;quality+=w*score;if(last==0)last=age+1;}
  }
  double merit(){return (good+.5)/(weight+1)*70+(good>0?quality/good*.30:0)-Math.min(streak,4)*9;}
  int limit(){return ok<3||good<1?4000:(int)Math.max(3200,Math.min(8000,time/good*1.65+600));}
 }
 final Map<String,Stat> routes=new LinkedHashMap<>(),modes=new HashMap<>();
 final Map<String,Double> shared=new HashMap<>();
 final Map<Integer,Integer> map=new HashMap<>(),rev=new HashMap<>();
 final ArrayList<Integer> swaps=new ArrayList<>();
 final LinkedHashSet<Integer> warm=new LinkedHashSet<>();
 static String key(String[] j){return String.join("\t",j);}
 void add(String[] j,long age,boolean ok,long ms,double score){
  routes.computeIfAbsent(key(j),k->new Stat()).add(age,ok,ms,score);
  modes.computeIfAbsent(j[1],k->new Stat()).add(age,ok,ms,score);
 }
 int id(int i){return map.getOrDefault(i,i);}
 int pos(int id){return rev.getOrDefault(id,id);}
 void swap(int b){
  int a=swaps.size(),x=id(a),y=id(b);
  map.put(a,y);map.put(b,x);rev.put(y,a);rev.put(x,b);swaps.add(b);
 }
 static int inverse(int a,int b,int c,int places,int modes,int variants){
  return (Math.floorMod(c-b,variants)*places+Math.floorMod(a-b,places))*modes+b;
 }
 void warmup(List<String> places,List<String> modes,List<String> variants){
  for(Map.Entry<String,Stat> e:routes.entrySet()){
   if(e.getValue().ok==0)continue;
   String[] j=e.getKey().split("\t",-1);
   int a=places.indexOf(j[0]),b=modes.indexOf(j[1]),c=variants.indexOf(j[2]);
   if(a>=0&&b>=0&&c>=0)warm.add(inverse(a,b,c,places.size(),modes.size(),variants.size()));
   if(warm.size()>=128)break;
  }
 }
 double merit(String[] j){
  Stat a=routes.get(key(j)),b=modes.get(j[1]);
  return (a==null?35:a.merit())+(b==null?0:(b.merit()-35)*.45)+shared.getOrDefault(j[1].toLowerCase(Locale.ROOT),0.0);
 }
 static boolean allowed(String mode,String[] names,String[] ports){
  for(int i=0;i<names.length;i++)for(String port:ports[i].split(","))if(mode.equalsIgnoreCase(names[i]+":"+port))return true;
  return false;
 }
 static Map<String,Double> parse(String text,String[] names,String[] ports){
  if(text.length()>4096||!text.startsWith("WS1\n"))throw new IllegalArgumentException();
  Map<String,Double> out=new HashMap<>();Map<String,long[]> counts=new HashMap<>();
  for(String row:text.substring(4).split("\n")){
   if(row.trim().equals("WS1")||row.trim().isEmpty())continue;String[] f=row.trim().split(",",-1);
   if(f.length!=3||!allowed(f[0],names,ports))throw new IllegalArgumentException();
   int n=Integer.parseInt(f[1]),ok=Integer.parseInt(f[2]);
   if(n<5||n>10000000||ok<0||ok>n)throw new IllegalArgumentException();
   String mode=f[0].toLowerCase(Locale.ROOT);long[] pair=counts.computeIfAbsent(mode,k->new long[2]);pair[0]+=n;pair[1]+=ok;out.put(mode,12.0*pair[1]/pair[0]-6);
  }
  if(out.isEmpty())throw new IllegalArgumentException();return out;
 }
}
