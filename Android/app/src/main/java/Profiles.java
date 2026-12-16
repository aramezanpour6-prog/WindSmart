package app.windsmart.monitor;
import android.content.*;
import android.net.Uri;
import android.provider.OpenableColumns;
import android.security.keystore.*;
import android.util.Base64;
import com.wireguard.config.*;
import java.util.*;
import java.io.*;
import java.security.*;
import javax.crypto.*;
import javax.crypto.spec.GCMParameterSpec;
import java.nio.charset.StandardCharsets;
final class Profiles {
 static SharedPreferences prefs(Context c){return c.getSharedPreferences("privateTunnels",0);}
 static String[] ids(Context c){String s=prefs(c).getString("ids","");return s.isEmpty()?new String[0]:s.split(",");}
 static String name(Context c,String id){return prefs(c).getString("name"+id,"WireGuard");}
 static synchronized SecretKey key()throws Exception{
  KeyStore store=KeyStore.getInstance("AndroidKeyStore");store.load(null);
  String alias="WindSmartWG1";
  if(store.containsAlias(alias))return (SecretKey)store.getKey(alias,null);
  KeyGenerator gen=KeyGenerator.getInstance("AES","AndroidKeyStore");
  gen.init(new KeyGenParameterSpec.Builder(alias,KeyProperties.PURPOSE_ENCRYPT|KeyProperties.PURPOSE_DECRYPT).setBlockModes(KeyProperties.BLOCK_MODE_GCM).setEncryptionPaddings(KeyProperties.ENCRYPTION_PADDING_NONE).build());
  return gen.generateKey();
 }
 static Config parse(byte[] bytes)throws Exception{
  Config cfg=Config.parse(new ByteArrayInputStream(bytes));
  if(cfg.getPeers().size()!=1||!cfg.getInterface().getExcludedApplications().isEmpty()||!cfg.getInterface().getIncludedApplications().isEmpty())throw new IOException();
  Peer peer=cfg.getPeers().get(0);
  if(!peer.getEndpoint().isPresent()||peer.getEndpoint().get().getPort()<1||cfg.getInterface().getDnsServers().isEmpty())throw new IOException();
  boolean all=false;
  for(InetNetwork net:peer.getAllowedIps())if(net.getMask()==0&&net.getAddress().getAddress().length==4)all=true;
  if(!all)throw new IOException();
  return cfg;
 }
 static synchronized boolean add(Context c,Uri uri)throws Exception{
  if(!"content".equals(uri.getScheme()))return false;
  String title="Route";
  try(android.database.Cursor cur=c.getContentResolver().query(uri,new String[]{OpenableColumns.DISPLAY_NAME},null,null,null)){if(cur!=null&&cur.moveToFirst()&&!cur.isNull(0))title=cur.getString(0);}
  if(!title.toLowerCase(Locale.ROOT).endsWith(".conf"))return false;
  title=title.replaceFirst("(?i)\\.conf$","").replaceAll("[\\p{Cntrl}\\p{Cf}|]"," ").trim();
  if(title.length()>70)title=title.substring(0,70);
  ByteArrayOutputStream data=new ByteArrayOutputStream();
  try(InputStream in=c.getContentResolver().openInputStream(uri)){
   byte[] buf=new byte[4096];int n;while((n=in.read(buf))!=-1){if(data.size()+n>65536)throw new IOException();data.write(buf,0,n);}
  }
  byte[] bytes=data.toByteArray();try{
   Config cfg=parse(bytes);String endpoint=cfg.getPeers().get(0).getEndpoint().get().toString();
   byte[] digest=MessageDigest.getInstance("SHA-256").digest(cfg.toWgQuickString().getBytes(StandardCharsets.UTF_8));
   String id=Base64.encodeToString(digest,Base64.URL_SAFE|Base64.NO_WRAP|Base64.NO_PADDING);
   SharedPreferences p=prefs(c);if(p.contains("enc"+id)||ids(c).length>=256)return false;
   Cipher cip=Cipher.getInstance("AES/GCM/NoPadding");cip.init(Cipher.ENCRYPT_MODE,key());cip.updateAAD(id.getBytes(StandardCharsets.UTF_8));
   String enc=Base64.encodeToString(cip.getIV(),2)+"."+Base64.encodeToString(cip.doFinal(bytes),2);
   String list=p.getString("ids","");
   return p.edit().putString("enc"+id,enc).putString("name"+id,title+" • WG:"+cfg.getPeers().get(0).getEndpoint().get().getPort()+" • "+id.substring(0,4)).putString("ids",list.isEmpty()?id:list+","+id).putInt("cursor",0).commit();
  }finally{Arrays.fill(bytes,(byte)0);}
 }
 static Config get(Context c,String id)throws Exception{
  String[] pair=prefs(c).getString("enc"+id,"").split("\\.");
  Cipher cip=Cipher.getInstance("AES/GCM/NoPadding");cip.init(Cipher.DECRYPT_MODE,key(),new GCMParameterSpec(128,Base64.decode(pair[0],2)));
  cip.updateAAD(id.getBytes(StandardCharsets.UTF_8));byte[] data=cip.doFinal(Base64.decode(pair[1],2));
  try{return parse(data);}finally{Arrays.fill(data,(byte)0);}
 }
}
