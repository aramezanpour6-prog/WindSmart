package app.windsmart.monitor;
import android.app.job.*;
public class Monitor extends JobService{
 Thread worker;
 public boolean onStartJob(JobParameters p){worker=new Thread(()->{try{Main.test(this,true);}finally{if(!Thread.currentThread().isInterrupted())jobFinished(p,false);}});worker.start();return true;}
 public boolean onStopJob(JobParameters p){if(worker!=null)worker.interrupt();return false;}
}
