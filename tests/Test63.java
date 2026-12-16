package app.windsmart.monitor;
import java.util.*;
import java.nio.file.*;
public class Test63 {
 static void ok(boolean b){if(!b)throw new AssertionError();}
 public static void main(String[] args)throws Exception{
  String[] catalog=Files.readAllLines(Paths.get("tests/sites66.txt")).toArray(new String[0]);
  for(int strategy:new int[]{3,4}){
   Map<String,Object> p=new HashMap<>();p.put("scheme54",strategy);
   ScanOrder.Plan plan=ScanOrder.plan(catalog,Direct.PROTOCOLS,Direct.PORTS,p);
   int n=(int)plan.size(),a=plan.places.size(),b=plan.modes.size(),c=plan.variants.size();
   ok(n==558792&&plan.order==3);
   Adaptive learn=new Adaptive();Adaptive restored=new Adaptive();
   Random rand=new Random(14);
   for(int i=0;i<512;i++){int j=i+rand.nextInt(n-i);learn.swap(j);}
   for(int v:learn.swaps)restored.swap(v);
   BitSet seen=new BitSet(n);
   for(int i=0;i<n;i++){
    int id=learn.id(i);ok(id==restored.id(i)&&learn.pos(id)==i);
    int[] idx=ScanOrder.at(id,a,b,c,plan.order);ok(Adaptive.inverse(idx[0],idx[1],idx[2],a,b,c)==id);
    seen.set(id);
   }
   ok(seen.cardinality()==n);
   String[] j={plan.places.get(90),plan.modes.get(15),plan.variants.get(20)};
   for(int z=0;z<6;z++)learn.add(j,z,true,1700,85);
   learn.warmup(plan.places,plan.modes,plan.variants);
   ok(learn.warm.contains(Adaptive.inverse(90,15,20,a,b,c)));
   ok(learn.merit(j)>35&&learn.modes.get(j[1]).limit()>=3200);
   double prev=learn.merit(j);for(int z=0;z<6;z++)learn.add(j,0,false,3000,0);
   ok(learn.merit(j)<prev);
   System.out.println("Strategy "+strategy+" "+n+" unique jobs, inverse, saved order and decay OK");
  }
  ok(Adaptive.parse("WS1\nstealth:54783,6,6",Direct.PROTOCOLS,Direct.PORTS).size()==1);
  for(String s:new String[]{"WS1\nvpn:100,6,6","WS1\ntcp:443,0,9","WS1\nudp:443,10,90","WS1\nudp:443,1,1","WS1\nudp:443,10,8,secret"}){
   try{Adaptive.parse(s,Direct.PROTOCOLS,Direct.PORTS);throw new AssertionError();}catch(IllegalArgumentException ex){}
  }
  ok(Adaptive.parse("WS1\ntcp:443,8,7\nWS1\ntcp:443,8,1",Direct.PROTOCOLS,Direct.PORTS).get("tcp:443")==0);ok(Adaptive.lower(5,5)>Adaptive.lower(1,1)&&Adaptive.lower(0,0)==0);
  for(int i=4;i<=7;i++){ok(Rank.profile(80,10,5,50,5,i)>Rank.profile(80,5,2,500,40,i));ok(Rank.profile(0,10,5,50,5,i)==0);}
  System.out.println("Sharing, confidence, 4 new profiles OK");
 }
}

