package app.windsmart.monitor;
public class RankTest {
 static int count;static void test(boolean b){if(!b)throw new AssertionError(count);count++;}
 public static void main(String[] args){
 for(int i=0;i<4;i++)test(Rank.value(0,100,3,100,i)==0);
 test(Rank.value(70,50,3,0,1)>Rank.value(75,1,3,100,1));
 test(Rank.value(70,1,3,0,2)>Rank.value(75,9,2,100,2));
 test(Rank.value(60,1,3,100,3)>Rank.value(98,50,3,-1,3));
 test(Rank.match("Greece Athens UDP:443","udp athens 443",true,1));
 test(!Rank.match("Greece Athens UDP:443","udp athens 443",true,0));
 String t="Reached Key Limit",m="You have reached your limit of WireGuard public keys. Do you want to delete your oldest key?";
 test(Rank.key(t,m,true,true,true));test(!Rank.key(t,m,true,true,false));test(!Rank.key(t,m,true,false,true));test(!Rank.key(t,"Delete account",true,true,true));test(!Rank.key("Other",m,true,true,true));
 System.out.println(count+" checks OK");
 }
}
