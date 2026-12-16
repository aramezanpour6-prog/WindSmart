package app.windsmart.monitor;
final class Rank {
 static double windows(double speed,int replies,double ms){if(speed<=0||replies<1||replies>5||ms<=0)return 0;return 35*150/(150+ms)+30*speed/(speed+10)+35.0*replies/5;} static double value(double base,double speed,int replies,int ip,int priority){
  if(base<=0)return 0;
  if(priority==1)return base*.25+75*speed/(speed+10);
  if(priority==2)return base*.25+15*replies;
  if(priority==3)return base*.25+(ip<0?0:ip*.75);
  return base;
 }
 static double profile(double score,double speed,int replies,double ms,double jitter,int pref){
  if(score<=0||ms<=0||speed<=0)return 0;
  double delay=120/(120+ms),smooth=jitter<0?.35:60/(60+jitter),stable=replies/5.0,rate=speed/(speed+8);
  if(pref==4)return 42*delay+30*smooth+28*stable;
  if(pref==5)return 45*rate+40*stable+15*smooth;
  if(pref==6)return 55*delay+25*stable+20*rate;
  return 60*stable+30*delay+10*rate;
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
