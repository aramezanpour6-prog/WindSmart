package app.windsmart.monitor;
import java.util.*;
import java.nio.file.*;
class Audit54{
 public static void main(String[] args)throws Exception{
 List<String> m=Files.readAllLines(Paths.get("tests/modes70.txt"));
 m=ScanOrder.interleave(m);m.sort(Comparator.comparingInt(ScanOrder::priority));
 int cities=ScanOrder.locations(Files.readAllLines(Paths.get("tests/sites66.txt")).toArray(new String[0]),"").size();
 System.out.println(m.subList(0,5)+" sites="+cities);
 int v=ScanOrder.combinations(0,"",1,1).size();
 for(int order:new int[]{2,3,4}){
  int total=cities*m.size()*v;
  BitSet set=new BitSet(total);
  for(int i=0;i<total;i++){
   int[] a=ScanOrder.at(i,cities,m.size(),v,order);
   set.set((a[0]*m.size()+a[1])*v+a[2]);
  }
  if(set.cardinality()!=total||total!=558792)throw new AssertionError();
  System.out.println("order "+order+" unique "+total);
 }
 }
}

