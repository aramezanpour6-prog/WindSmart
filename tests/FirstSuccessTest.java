package app.windsmart.monitor;
public class FirstSuccessTest{
 public static void main(String[] args){
  for(boolean first:new boolean[]{false,true})for(int replay:new int[]{-1,0,5})for(double score:new double[]{-1,0,0.5,100}){
    boolean finish=ScanOrder.finishAttempt(replay,first,score);
    if(replay>=0&&!finish||replay<0&&(finish!=(first&&score>0)))throw new AssertionError();
  }
  System.out.println("24 checks passed");
 }
}
