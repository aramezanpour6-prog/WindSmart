package app.windsmart.monitor;
import java.nio.file.*;
import java.util.*;
public class Test70 {
 static void check(boolean b,String step){if(!b)throw new AssertionError(step);}
 public static void main(String[] args)throws Exception{
  String[] catalog=Files.readAllLines(Paths.get("tests/sites66.txt")).toArray(new String[0]);
  Map<String,Object> settings=new HashMap<>();settings.put("scheme54",5);
  ScanOrder.Plan plan=ScanOrder.plan(catalog,Direct.PROTOCOLS,Direct.PORTS,settings);
  check(plan.size()==558792&&plan.order==3,"coverage");
  int[] phases=new int[5];BitSet seen=new BitSet();
  for(int n=0;n<plan.size();n++){
   phases[Scout.stage(n)]++;
   int[] a=ScanOrder.at(n,199,36,78,3);
   seen.set(Adaptive.inverse(a[0],a[1],a[2],199,36,78));
  }
  check(seen.cardinality()==plan.size()&&Arrays.equals(phases,new int[]{5,15,40,100,558632}),"stages");
  String[] route={"Finland|Helsinki Tram","WireGuard:80","A|Auto|On"};
  String[] alt={"Greece|Athens Odeon","UDP:443","Disabled|Regular|Off"};
  Scout model=new Scout();
  for(int k=0;k<8;k++)model.add(route,1000,true,900);
  check(model.choose(route,0,35)>model.choose(alt,0,35),"history");
  Scout old=new Scout();old.add(route,60L*86400000L,true,900);
  check(model.choose(route,0,35)>old.choose(route,0,35),"decay");
  check(model.confidence(route)>50&&model.confidence(alt)==-1,"confidence");
  for(int k=0;k<4;k++)model.feedback(route,false,3000);
  check(model.change==12&&model.choose(route,22,35)<model.choose(alt,22,35),"change");
  for(int k=0;k<12;k++)model.feedback(route,true,900);
  check(model.change==0,"return");
  Scout.Trend t=new Scout.Trend();
  check(!t.warn("r",30,90)&&!t.warn("r",17,180)&&t.warn("r",9,350)&&!t.warn("z",5,700),"trend");
  String key=Scout.token(Scout.portable(route));
  String raw="WS2\n"+key+",7,5";
  check(Scout.parse(raw).get(key)>5,"WS2");
  for(String bad:new String[]{"WS2\nmissing",raw+",other","WS2\n"+key+",3,8","WS2\n"+key+",0,0","WS2\n"+key+",1,-3"}){try{Scout.parse(bad);throw new AssertionError("invalid input");}catch(IllegalArgumentException expected){}}
  System.out.println("WS2 "+key);
  System.out.println("Stages, context, trend, drift, confidence and transfer OK");
 }
}

