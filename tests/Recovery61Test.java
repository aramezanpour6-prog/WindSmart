package app.windsmart.monitor;
public class Recovery61Test{
 public static void main(String[] args){
  if(Policy.weakDirect(1,5,100,10)||Policy.weakDirect(10,2,100,10)||Policy.weakDirect(10,5,3000,10)||Policy.weakDirect(0,0,0,10))throw new AssertionError();
  if(!Policy.weakDirect(1,2,100,10)||!Policy.weakDirect(1,5,3000,10)||!Policy.weakDirect(10,2,3000,10))throw new AssertionError();
  if(Policy.group("US","US",false)<=Policy.group("US","UK",false)||!Policy.country("US Central|Atlanta").equals(Policy.country("US East|Boston")))throw new AssertionError();
  System.out.println("Quality signal combinations and country priority passed");
 }
}
