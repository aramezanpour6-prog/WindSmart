package app.windsmart.monitor;
import java.nio.file.*;
import java.util.*;
public class Filters62 {
 static String[] sites;
 static Map<String,Object> p=new HashMap<>();
 static ScanOrder.Plan plan(){return ScanOrder.plan(sites,Direct.PROTOCOLS,Direct.PORTS,p);}
 static void check(boolean ok){if(!ok)throw new AssertionError(p);}
 static void invalid(){try{plan();throw new AssertionError(p);}catch(IllegalArgumentException expected){}}
 public static void main(String[] args)throws Exception{
  sites=Files.readAllLines(Paths.get(args[0])).toArray(new String[0]);
  check(plan().size()==558792);
  p.put("countries","Helsinki");p.put("proto",1);p.put("port","۸۰،۵۳");p.put("preset","j");
  ScanOrder.Plan a=plan();check(a.places.size()>=2&&a.modes.equals(Arrays.asList("WireGuard:80","WireGuard:53"))&&a.variants.size()==6&&a.variants.get(0).startsWith("J|"));
  p.put("proto",2);invalid();p.put("port","۵۰۰");check(plan().modes.equals(Collections.singletonList("IKEv2:500")));
  p.put("countries","Athens Odeon");check(plan().places.size()==1);
  p.put("countries","NoSuchServer");invalid();p.put("here",true);check(plan().places.size()==1);
  p.clear();p.put("countries","Finland،Greece");check(plan().places.size()>2);
  for(int i=0;i<Direct.PORTS.length;i++)for(String port:Direct.PORTS[i].split(",")){
   p.put("proto",i+1);p.put("port",port);check(plan().modes.equals(Collections.singletonList(Direct.PROTOCOLS[i]+":"+port)));
  }
  System.out.println("Filter checks passed");
 }
}
