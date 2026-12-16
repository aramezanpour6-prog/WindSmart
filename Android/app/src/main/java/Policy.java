package app.windsmart.monitor;
import java.util.*;
final class Policy {
 static final int LOW=2;
 static String country(String place){
  String region=place.split("\\|")[0];
  if(region.startsWith("US "))return "US";
  if(region.startsWith("Canada "))return "Canada";
  return region;
 }
 static int group(String a,String b,boolean same){
  if(same)return 0;
  return !a.equals("Windscribe")&&a.equals(b)?2:1;
 }
 static boolean weakDirect(double speed,int replies,double ms,double baseline){
  if(speed<=0||replies<=0||ms<=0)return false;int signals=(replies<=2?1:0)+(ms>2200?1:0)+(baseline>0&&speed<baseline*.25?1:0);return signals>=2;
 }
 static double score(double rate,int ok,double latency){
  if(rate<=0||ok<2||latency<=0)return 0;
  return 45*rate/(rate+3)+35*ok/3.0+20*200/(200+latency);
 }
 static boolean slow(double speed,int replies,double ms,double base,double min){
  return replies<3||ms>1200||speed<min||base>0&&speed<.4*base;
 }
 static int next(double[] scores,long[] blocked,int active,long now){
  int pick=-1;
  for(int n=0;n<scores.length;n++)if(n!=active&&scores[n]>0&&blocked[n]<=now&&(pick<0||scores[n]>scores[pick]))pick=n;
  return pick;
 }
 static int cursor(int saved,int count,boolean resume){return resume&&saved>0&&saved<count?saved:0;}
 static boolean shouldMove(int bad,long sinceSwitch,boolean enabled){return enabled&&bad>=LOW&&sinceSwitch>=30000;}
}

