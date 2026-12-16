package app.windsmart.monitor;
final class Ultra {
 static void trimTail(java.io.File file)throws java.io.IOException{
  if(!file.exists())return;
  try(java.io.RandomAccessFile f=new java.io.RandomAccessFile(file,"rw")){
   long end=f.length(),p=end;
   while(p>0){f.seek(p-1);if(f.read()==10)break;if(end-p>1048576)throw new java.io.IOException("invalid result");p--;}
   if(p<end)f.setLength(p);
  }
 }
 static int next(int cursor,int last){return Math.max(cursor,last+1);}

 static int horizon(int strategy){return strategy==5?160:Adaptive.LIMIT;}
 static boolean stable(double a,double b){return a>0&&b>0&&Math.max(a,b)<900&&Math.abs(a-b)<Math.max(30,Math.min(a,b)*.35);}
 static boolean healthy(double speed,int replies,double ms){return replies>=4&&ms<1500&&speed>=.25;}
 static boolean busy(long prev,long next,long elapsed){return prev>=0&&elapsed>1000&&elapsed<120000&&(next-prev)/elapsed>256;}
 static int limit(Adaptive.Stat stat,int drift){
  if(stat==null||stat.ok<3||stat.good<1||drift>0)return 4000;
  return (int)Math.max(2600,Math.min(4000,stat.time/stat.good*1.8+800));
 }
}
