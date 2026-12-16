package app.windsmart.monitor;
import java.nio.file.*;
import java.util.*;
public class Test80 {
 static void check(boolean b,String step){if(!b)throw new AssertionError(step);}
 public static void main(String[] args)throws Exception{
  String[] catalog=Files.readAllLines(Paths.get("tests/sites66.txt")).toArray(new String[0]);
  Map<String,Object> settings=new HashMap<>();settings.put("scheme54",6);
  ScanOrder.Plan plan=ScanOrder.plan(catalog,Direct.PROTOCOLS,Direct.PORTS,settings);
  check(plan.size()==558792&&plan.order==3,"coverage");
    check(Ultra.horizon(5)==160&&Ultra.horizon(6)==512,"resume limit");
  check(Ultra.stable(50,55)&&!Ultra.stable(100,700)&&!Ultra.stable(0,0),"probe overlap");
  check(Ultra.healthy(2,4,90)&&!Ultra.healthy(1,2,1800),"quality");
  check(Ultra.busy(0,20000000,40000)&&!Ultra.busy(-1,20000000,40000)&&!Ultra.busy(300,200,40000),"traffic");
  Adaptive.Stat mode=new Adaptive.Stat();
  check(Ultra.limit(mode,0)==4000,"cold");
  for(int i=0;i<6;i++)mode.add(0,true,400,99);
  check(Ultra.limit(mode,0)==2600&&Ultra.limit(mode,1)==4000,"adaptive");
  Adaptive before=new Adaptive(),after=new Adaptive();
  Random rng=new Random(991);
  for(int k=0;k<512;k++){int next=k+rng.nextInt((int)plan.size()-k);before.swap(next);}
  for(int next:before.swaps)after.swap(next);
  BitSet results=new BitSet();
  for(int n=0;n<plan.size();n++){check(before.id(n)==after.id(n),"continue");results.set(after.id(n));}
  check(results.cardinality()==plan.size(),"permutation");
  System.out.println("Ultra: coverage, traffic, timing and 512-step replay OK");
  Path interrupted=Files.createTempFile("windsmart",".tmp");
  try{
   Files.write(interrupted,"one\ntwo\npart".getBytes("UTF-8"));Ultra.trimTail(interrupted.toFile());Ultra.trimTail(interrupted.toFile());
   check(Files.size(interrupted)==8&&Ultra.next(1,1)==2,"interrupted result");
  }finally{Files.deleteIfExists(interrupted);}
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


