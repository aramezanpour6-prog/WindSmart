package app.windsmart.monitor;
final class MenuGate {
 static boolean preset(String value){
  return value.matches("(?i)^[A-K](?:\\s*[-–—.:)]\\s*.+|\\s+.+)?$")&&!value.matches("(?i)Go back|Go home");
 }
 static boolean ready(boolean separate,boolean fieldVisible,int count){
  return count>0&&(separate||!fieldVisible||count>=2);
 }
 private String last="";
 private long since;
 boolean stable(String frame,long time){
  if(frame.isEmpty()||!frame.equals(last)){last=frame;since=time;return false;}
  return time-since>=140;
 }
}
