package app.windsmart.monitor;
import android.content.Context;
import java.io.*;
import java.net.URL;
import java.util.*;
import javax.net.ssl.HttpsURLConnection;
import org.json.*;
final class ServerCatalog {
 static String[] read(Context c){
  String saved=Direct.prefs(c).getString("officialSites","");
  if(saved.isEmpty())return Direct.SERVER_LIST;
  String[] sites=saved.split("\n");
  return valid(sites)?sites:Direct.SERVER_LIST;
 }
 static boolean valid(String[] sites){
  if(sites.length<100||sites.length>1500)return false;
  Set<String> ids=new HashSet<>();
  for(String site:sites){
   String[] parts=site.split(" • ",-1);
   if(parts.length!=3||!ids.add(parts[2].toLowerCase(Locale.ROOT)))return false;
   for(String p:parts)if(!p.matches("[\\p{L}\\d][\\p{L}\\p{M}\\d .,'’()_&+!#:/?-]{0,100}"))return false;
  }
  return true;
 }
 static String[] parse(String text)throws Exception{
  JSONArray regions=new JSONObject(text).getJSONArray("data");ArrayList<String> sites=new ArrayList<>();
  for(int i=0;i<regions.length();i++){
   JSONObject region=regions.getJSONObject(i);if(region.getInt("status")!=1)continue;
   JSONArray groups=region.getJSONArray("groups");
   for(int k=0;k<groups.length();k++){
    JSONObject g=groups.getJSONObject(k);
    sites.add(region.getString("name").trim()+" • "+g.getString("city").trim()+" • "+g.getString("nick").trim());
   }
  }
  String[] result=sites.toArray(new String[0]);if(!valid(result))throw new IOException();return result;
 }
 static String[] download()throws Exception{
  HttpsURLConnection h=(HttpsURLConnection)new URL("https://assets.windscribe.com/serverlist/mob-v2/1/"+System.currentTimeMillis()/1000).openConnection();
  h.setInstanceFollowRedirects(false);h.setConnectTimeout(12000);h.setReadTimeout(15000);h.setUseCaches(false);
  try{
   if(h.getResponseCode()!=200)throw new IOException();
   try(InputStream in=h.getInputStream();ByteArrayOutputStream out=new ByteArrayOutputStream()){
    byte[] buf=new byte[16384];int n;while((n=in.read(buf))!=-1){if(out.size()+n>2097152)throw new IOException();out.write(buf,0,n);}
    return parse(out.toString("UTF-8"));
   }
  }finally{h.disconnect();}
 }
}