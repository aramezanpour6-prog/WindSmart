package app.windsmart.monitor;
import java.util.*;
final class ScanOrder { static boolean finishAttempt(int replay,boolean first,double score){return replay>=0||(first&&score>0);}
 static final int BY_LOCATION=2;
 static ArrayList<String> locations(String[] catalog,String filter){
  LinkedHashSet<String> all=new LinkedHashSet<>(),selected=new LinkedHashSet<>();
  for(String site:catalog){
   String[] fields=site.split(" • ",3);
   if(fields.length!=3)throw new IllegalArgumentException("Invalid server");
   String place=fields[0]+"|"+fields[1]+" "+fields[2];
   all.add(place);
   if(filter.trim().isEmpty())selected.add(place);
   else for(String x:filter.toLowerCase(Locale.ROOT).split("[,،;؛]")){
    String term=x.trim();
    if(!term.isEmpty()&&(fields[0].toLowerCase(Locale.ROOT).contains(term)||fields[1].toLowerCase(Locale.ROOT).contains(term)||fields[2].toLowerCase(Locale.ROOT).contains(term)||place.replace("|"," ").toLowerCase(Locale.ROOT).contains(term)))selected.add(place);
   }
  }
  if(all.isEmpty()||all.size()!=catalog.length)throw new IllegalArgumentException("Catalog incomplete");
  return new ArrayList<>(selected);
 }
 static List<String> ports(String input){
  StringBuilder b=new StringBuilder();
  for(char c:input.toCharArray())if(Character.isDigit(c))b.append(Character.digit(c,10));else b.append(c);
  Set<String> unique=new LinkedHashSet<>();
  for(String item:b.toString().trim().split("[,،;؛\\s]+"))if(!item.isEmpty())unique.add(item);
  return new ArrayList<>(unique);
 }
 static ArrayList<String> combinations(int tweak,String preset,int routing,int tls){
  List<String> configs=new ArrayList<>();
  if(tweak==0||tweak==4)for(char c='A';c<='K';c++)if(preset.isEmpty()||preset.toUpperCase(Locale.ROOT).startsWith(""+c))configs.add(""+c);
  if(tweak==0||tweak==2)configs.add("Auto");
  if(tweak==0||tweak==3)configs.add("Disabled");
  if(tweak==1)configs.add("Current");
  String[] paths={"Current","","Auto","Regular","Alternate"},pads={"Current","","Off","On"};
  ArrayList<String> out=new ArrayList<>();
  for(String pad:tls==1?new String[]{"Off","On"}:new String[]{pads[tls]})
   for(String path:routing==1?new String[]{"Auto","Regular","Alternate"}:new String[]{paths[routing]})
    for(String config:configs)out.add(config+"|"+path+"|"+pad);
  return out;
 }
 static final class Plan {
  ArrayList<String> places,modes,variants;
  int order;
  long size(){return (long)places.size()*modes.size()*variants.size();}
 }
 static Plan plan(String[] catalog,String[] protocols,String[] portsByMode,Map<String,?> p){
  Plan out=new Plan();
  String area=p.get("countries") instanceof String?((String)p.get("countries")).trim():"";
  out.places=Boolean.TRUE.equals(p.get("here"))?new ArrayList<>(Collections.singletonList("Windscribe|@current")):locations(catalog,area);
  if(out.places.isEmpty())throw new IllegalArgumentException("مکانی پیدا نشد. کشور را از فهرست انتخاب کنید یا نام شهر را انگلیسی بنویسید.");
  int proto=number(p,"proto",0),scheme=number(p,"scheme54",0);
  List<String> selected=ports(p.get("port")==null?"":p.get("port").toString());
  ArrayList<String> pairs=new ArrayList<>();
  for(int i=0;i<protocols.length;i++)if(proto==0||proto==i+1)
   for(String port:portsByMode[i].split(","))if(selected.isEmpty()||selected.contains(port))pairs.add(protocols[i]+":"+port);
  for(String port:selected)if(!pairs.stream().anyMatch(m->m.endsWith(":"+port)))throw new IllegalArgumentException("پورت "+port+" برای این پروتکل در دسترس نیست. پورت را از فهرست انتخاب کنید.");
  if(pairs.isEmpty())throw new IllegalArgumentException("پروتکل یا پورت معتبر انتخاب کنید.");
  out.modes=interleave(pairs);
  if(!selected.isEmpty())out.modes.sort(Comparator.comparingInt(m->selected.indexOf(m.split(":")[1])));
  else if(scheme==0)out.modes.sort(Comparator.comparingInt(ScanOrder::priority));
  int tweak=number(p,"tweak",0);
  String preset=p.get("preset")==null?"":p.get("preset").toString().trim().toUpperCase(Locale.ROOT);
  if(tweak!=4&&tweak!=0)preset="";
  if(!preset.isEmpty()&&!preset.matches("[A-K]"))throw new IllegalArgumentException("یک تنظیم از A تا K انتخاب کنید.");
  out.variants=combinations(preset.isEmpty()?tweak:4,preset,number(p,"routing",1),number(p,"tls",1));
  if(out.size()<1||out.size()>Integer.MAX_VALUE)throw new IllegalArgumentException("اندازهٔ صف معتبر نیست.");
  out.order=scheme==2?2:scheme==1?4:3;
  return out;
 }
 static int number(Map<String,?> p,String key,int def){return p.get(key) instanceof Integer?(Integer)p.get(key):def;}
 static int priority(String m){
  if(m.equalsIgnoreCase("WireGuard:80"))return 0;
  if(m.equalsIgnoreCase("WireGuard:53"))return 1;
  switch(m.split(":")[0].toLowerCase(Locale.ROOT)){
   case "ikev2":return 2;case "udp":return 3;case "tcp":return 4;default:return 5;
  }
 }
 static int[] at(int i,int cities,int modes,int variants,int order){
  if(cities<=0||modes<=0||variants<=0||i<0||i>=(long)cities*modes*variants)throw new IllegalArgumentException();
  if(order==3||order==4){int step=i%modes,cycle=i/modes;return new int[]{(cycle%cities+step)%cities,step,(cycle/cities+step)%variants};}if(order==1){
   int pair=i/variants,mode=pair%modes;
   return new int[]{(pair/modes+mode)%cities,mode,i%variants};
  }
  if(order!=BY_LOCATION)throw new IllegalArgumentException();
  int round=i/cities,mode=round%modes;
  return new int[]{i%cities,mode,(mode+round/modes)%variants};
 }
 static ArrayList<String> interleave(List<String> modes){
  Map<String,ArrayDeque<String>> groups=new LinkedHashMap<>();
  for(String mode:new LinkedHashSet<>(modes))groups.computeIfAbsent(mode.split(":")[0],k->new ArrayDeque<>()).add(mode);
  ArrayList<String> ordered=new ArrayList<>();
  boolean more;
  do{more=false;for(ArrayDeque<String> queue:groups.values())if(!queue.isEmpty()){ordered.add(queue.removeFirst());more=true;}}while(more);
  return ordered;
 }
}


