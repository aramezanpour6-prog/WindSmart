package app.windsmart.monitor;
final class Rank {
 static double windows(double speed,int replies,double ms){if(speed<=0||replies<1||replies>5||ms<=0)return 0;return 35*150/(150+ms)+30*speed/(speed+10)+35.0*replies/5;} static double value(double base,double speed,int replies,int ip,int priority){
  if(base<=0)return 0;
  if(priority==1)return base*.25+75*speed/(speed+10);
  if(priority==2)return base*.25+15*replies;
  if(priority==3)return base*.25+(ip<0?0:ip*.75);
  return base;
 }
 static boolean match(String s,String query,boolean only,double score){
  if(only&&score<=0)return false;
  String hay=s.toLowerCase(java.util.Locale.ROOT);
  for(String term:query.toLowerCase(java.util.Locale.ROOT).trim().split("\\s+"))if(!hay.contains(term))return false;
  return true;
 }
 static boolean key(String title,String message,boolean yes,boolean no,boolean consent){
  return consent&&yes&&no&&title.equalsIgnoreCase("Reached Key Limit")&&message.replaceAll("\\s+"," ").trim().matches("(?i)You have reached your limit of WireGuard public keys\\. Do you want to delete your oldest key\\?");
 }
}
