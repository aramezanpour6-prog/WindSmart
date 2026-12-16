package app.windsmart.monitor;
public class MenuTest {
 static int n;
 static void expect(boolean v){if(!v)throw new AssertionError(n);n++;}
 public static void main(String[] args){
  MenuGate g=new MenuGate();
  expect(!g.stable("",0));expect(!g.stable("",3500));
  expect(!g.stable("A",3600));expect(!g.stable("A",3700));
  expect(!g.stable("AB",3720));expect(g.stable("AB",3890));
  expect(!g.stable("",4050));expect(!g.stable("AB",5100));
  expect(!MenuGate.ready(false,true,1));expect(MenuGate.ready(false,true,2));
  expect(MenuGate.ready(true,true,1));expect(!MenuGate.ready(true,false,0));
  for(char a='A';a<='K';a++)expect(MenuGate.preset(a+" - Config"));
  expect(MenuGate.preset("J – Iran Junk Packets"));expect(MenuGate.preset("K - UAE"));
  for(String s:new String[]{"Configuration","Enabled","Server Routing","Cancel","Yes","Connect","Delete","Large TLS","Protocol Tweaks"})expect(!MenuGate.preset(s));
  System.out.println(n+" checks OK");
 }
}
