package app.windsmart.monitor;
import android.app.*;
import android.app.job.*;
import android.content.*;
import android.graphics.*;
import android.graphics.drawable.*;
import android.net.*;
import android.os.*;
import android.view.*;
import android.widget.*;
import java.util.*;
import java.io.*;
import java.net.*;
import javax.net.ssl.HttpsURLConnection;
public class Main extends Activity {
 static final int ink=0xff151c38,violet=0xff5044d5,mint=0xff056854,paper=0xfff5f6fc,gray=0xff495474;
 LinearLayout column;ScrollView root; SharedPreferences prefs;TextView status,elapsed;
 static volatile boolean foreground,busy,cancel;TextView control;
 static volatile long started;static volatile String progress="";
 Handler handler=new Handler(Looper.getMainLooper());int order;boolean success;String query="";LinearLayout list;
 int dp(int x){return Math.round(x*getResources().getDisplayMetrics().density);}
 GradientDrawable fill(int color){GradientDrawable g=new GradientDrawable();g.setColor(color);g.setCornerRadius(dp(18));return g;}
 void put(View v,int h){LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(-1,h);lp.bottomMargin=dp(12);column.addView(v,lp);}
 TextView label(String text,int sz,int fg,int bg,boolean rtl){
 TextView v=new TextView(this);v.setText(text);v.setTextSize(sz);v.setTextColor(fg);v.setTextDirection(rtl?View.TEXT_DIRECTION_RTL:View.TEXT_DIRECTION_LTR);v.setGravity(rtl?Gravity.RIGHT:Gravity.LEFT);v.setLineSpacing(dp(4),1);v.setPadding(dp(16),dp(13),dp(16),dp(13));if(bg!=0)v.setBackground(fill(bg));if(sz>=18&&bg==0)v.setPadding(dp(4),dp(9),dp(4),dp(2));if(sz>=18)v.setTypeface(Typeface.DEFAULT_BOLD);put(v,-2);return v;}
 TextView button(String text,int bg,View.OnClickListener action){TextView v=label(text,16,Color.WHITE,bg,true);v.setGravity(Gravity.CENTER);v.setMinHeight(dp(52));v.setBackground(new RippleDrawable(android.content.res.ColorStateList.valueOf(0x30ffffff),fill(bg),null));v.setTypeface(Typeface.DEFAULT_BOLD);v.setOnClickListener(action);v.setFocusable(true);return v;}
 final class TabIcon extends Drawable {
  final Paint paint=new Paint(Paint.ANTI_ALIAS_FLAG);final int slot;
  TabIcon(int slot){this.slot=slot;setBounds(0,0,dp(22),dp(22));paint.setStyle(Paint.Style.STROKE);paint.setStrokeWidth(1.85f);paint.setStrokeJoin(Paint.Join.ROUND);paint.setStrokeCap(Paint.Cap.ROUND);}
  public void draw(Canvas canvas){
   Rect r=getBounds();int save=canvas.save();canvas.translate(r.left,r.top);canvas.scale(r.width()/24f,r.height()/24f);paint.setColor(activeTab==slot?violet:gray);
   if(slot==0){
    canvas.drawCircle(12,12,9,paint);canvas.drawCircle(12,12,4,paint);canvas.drawLine(12,12,19,5,paint);
   }else if(slot==1){
    canvas.drawLine(3,21,21,21,paint);canvas.drawLine(6,16,6,10,paint);canvas.drawLine(12,16,12,3,paint);canvas.drawLine(18,16,18,7,paint);
   }else if(slot==2){
    for(int i=0;i<3;i++){int a=2+i*4;canvas.drawArc(12-a,19-a,12+a,19+a,225,90,false,paint);}
    canvas.drawCircle(12,19,1,paint);
   }else{
    canvas.drawCircle(12,4,2,paint);canvas.drawLine(3,8,12,10,paint);canvas.drawLine(12,10,21,8,paint);canvas.drawLine(12,10,12,14,paint);canvas.drawLine(12,14,7,21,paint);canvas.drawLine(12,14,17,21,paint);
   }
   canvas.restoreToCount(save);
  }
  public void setAlpha(int alpha){paint.setAlpha(alpha);}
  public void setColorFilter(ColorFilter filter){paint.setColorFilter(filter);}
  public int getOpacity(){return PixelFormat.TRANSLUCENT;}
 }
 LinearLayout nav;
 TextView[] tabs=new TextView[4];
 int activeTab=-1;
 boolean compact(){return getResources().getConfiguration().screenWidthDp<355||getResources().getConfiguration().fontScale>1.15f;}
 void selectTab(int selected){
  activeTab=selected;
  for(int k=0;k<tabs.length;k++){
   TextView t=tabs[k];t.invalidate();boolean chosen=k==selected;t.setSelected(chosen);t.setTextColor(chosen?violet:gray);
   t.setBackground(fill(chosen?0xffeceaff:Color.TRANSPARENT));t.setTypeface(chosen?Typeface.DEFAULT_BOLD:Typeface.DEFAULT);
  }
 }
 void shell(){
  LinearLayout shell=new LinearLayout(this);shell.setOrientation(1);shell.setBackgroundColor(paper);
  getWindow().setStatusBarColor(paper);getWindow().setNavigationBarColor(Color.WHITE);
  getWindow().getDecorView().setSystemUiVisibility(View.SYSTEM_UI_FLAG_LIGHT_STATUS_BAR|View.SYSTEM_UI_FLAG_LIGHT_NAVIGATION_BAR);
  root=new ScrollView(this);root.setFillViewport(true);root.setVerticalScrollBarEnabled(false);
  column=new LinearLayout(this);column.setOrientation(1);
  int side=Math.max(14,(getResources().getConfiguration().screenWidthDp-620)/2);
  column.setPadding(dp(side),dp(10),dp(side),dp(20));root.addView(column,new ScrollView.LayoutParams(-1,-2));
  shell.addView(root,new LinearLayout.LayoutParams(-1,0,1));
  nav=new LinearLayout(this);nav.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);nav.setBackgroundColor(Color.WHITE);nav.setElevation(dp(8));nav.setBaselineAligned(false);
  nav.setPadding(dp(6),dp(7),dp(6),dp(7));
  String[] names={"اسکن","نتایج","شبکه‌ها","دسترسی"};
  for(int k=0;k<4;k++){
   final int idx=k;TextView t=tabs[k]=new TextView(this);t.setText(names[k]);t.setCompoundDrawables(null,new TabIcon(k),null,null);t.setCompoundDrawablePadding(dp(3));t.setTextSize(compact()?12:14);t.setMinHeight(dp(50));t.setGravity(Gravity.CENTER);t.setFocusable(true);t.setPadding(dp(1),dp(6),dp(1),dp(6));
   t.setOnClickListener(v->{switch(idx){case 0:directUI();break;case 1:directRows(0);break;case 2:library(null,0);break;default:accessPage();}});
   nav.addView(t,new LinearLayout.LayoutParams(0,-1,1));
  }
  shell.addView(nav,new LinearLayout.LayoutParams(-1,-2));setContentView(shell);
  if(Build.VERSION.SDK_INT>=30)shell.setOnApplyWindowInsetsListener((v,i)->{Insets bars=i.getInsets(WindowInsets.Type.systemBars()|WindowInsets.Type.displayCutout()|WindowInsets.Type.ime());v.setPadding(bars.left,bars.top,bars.right,bars.bottom);return i;});
 }
 void header(){
  viewingNetwork=false;dashboard=resultsPage=settingsPage=false;meter=null;totals=null;accessBadge=null;directPage=false;column.removeAllViews();root.scrollTo(0,0);selectTab(-1);column.animate().cancel();column.setAlpha(0.75f);column.animate().alpha(1f).setDuration(140).start();
  LinearLayout brand=new LinearLayout(this);brand.setGravity(Gravity.CENTER_VERTICAL);brand.setLayoutDirection(View.LAYOUT_DIRECTION_LTR);brand.setBaselineAligned(false);put(brand,-2);
  TextView word=new TextView(this);word.setText("WindSmart");word.setTypeface(Typeface.DEFAULT_BOLD);word.setTextSize(compact()?17:21);word.setTextColor(ink);word.setGravity(Gravity.CENTER_VERTICAL);
  Drawable d=getDrawable(getResources().getIdentifier("mark","drawable",getPackageName()));if(d!=null){d.setBounds(0,0,dp(34),dp(34));word.setCompoundDrawables(d,null,null,null);word.setCompoundDrawablePadding(dp(8));}
  brand.addView(word,new LinearLayout.LayoutParams(0,-2,1));
  TextView guide=new TextView(this);guide.setText("راهنما");guide.setTextColor(violet);guide.setGravity(Gravity.CENTER);guide.setTextSize(14);guide.setMinHeight(dp(48));guide.setMinWidth(dp(66));guide.setFocusable(true);guide.setOnClickListener(v->guidePage());brand.addView(guide);
 }
 String serviceStatus(){
  if(Direct.service!=null)return "دسترس‌پذیری متصل است";
  try{
   android.view.accessibility.AccessibilityManager manager=getSystemService(android.view.accessibility.AccessibilityManager.class);
   ComponentName id=new ComponentName(this,Direct.class);
   String enabled=android.provider.Settings.Secure.getString(getContentResolver(),android.provider.Settings.Secure.ENABLED_ACCESSIBILITY_SERVICES);
   if(enabled!=null)for(String key:enabled.split(":"))if(id.equals(ComponentName.unflattenFromString(key)))return "در تنظیمات روشن است، اما سرویس هنوز متصل نشده. چند ثانیه صبر کنید. اگر وصل نشد، سرویس WindSmart را خاموش و دوباره روشن کنید.";
   for(android.accessibilityservice.AccessibilityServiceInfo service:manager.getInstalledAccessibilityServiceList()){
    android.content.pm.ServiceInfo si=service.getResolveInfo().serviceInfo;
    if(si!=null&&id.equals(new ComponentName(si.packageName,si.name)))return "سرویس نصب شده و خاموش است. در دسترس‌پذیری، WindSmart را روشن کنید.";
   }
   return "سرویس در فهرست سیستم دیده نشد. در اطلاعات برنامه، محدودیت‌های نصب را بررسی کنید. برنامه و Windscribe باید در یک پروفایل گوشی باشند.";
  }catch(Exception e){return "وضعیت سرویس نامشخص است. تنظیمات دسترس‌پذیری را بررسی کنید.";}
 }
 long accessChecked;
 void showAccessState(){
  if(accessBadge==null||SystemClock.elapsedRealtime()-accessChecked<1800)return;
  accessChecked=SystemClock.elapsedRealtime();boolean on=Direct.service!=null;
  String state=serviceStatus();
  if(!state.contentEquals(accessBadge.getText())){
   accessBadge.setText(state);accessBadge.setTextColor(on?mint:0xff784600);accessBadge.setBackground(fill(on?0xffdcfaee:0xfffff1bc));
  }
 }
 void accessPage(){
  page("دسترس‌پذیری و اعلان‌ها");selectTab(3);
  accessChecked=-2000;accessBadge=label("",15,ink,Color.WHITE,true);showAccessState();
  button("باز کردن دسترس‌پذیری گوشی",violet,v->access());
  button("بررسی دوبارهٔ سرویس",gray,v->{accessChecked=-2000;showAccessState();if(Direct.service!=null)toast("سرویس متصل است");});
  label("۱    انتخاب سرویس",18,ink,0,true);
  label("در تنظیمات دسترس‌پذیری وارد «برنامه‌های نصب‌شده» یا «برنامه‌های دانلودشده» شوید. WindSmart را انتخاب و «استفاده از سرویس» را فعال کنید. روشن کردن میان‌بر به‌تنهایی کافی نیست.",15,ink,Color.WHITE,true);
  label("WindSmart • Windscribe scan",15,violet,0xffeceaff,false);
  label("۲    اگر سرویس نیست یا کلید خاکستری است",18,ink,0,true);
  label("فقط اگر منبع نصب مورد اعتماد است، در اطلاعات برنامه از منوی سه‌نقطه گزینهٔ Allow restricted settings را در صورت وجود بزنید. به تنظیمات دسترس‌پذیری برگردید. بعد از به‌روزرسانی ممکن است لازم باشد سرویس را دوباره روشن کنید. برای لغو دسترسی همین کلید را خاموش کنید.",15,ink,Color.WHITE,true);
  button("اطلاعات برنامه و محدودیت‌ها",gray,v->appDetails());
  label("۳    پیشرفت و توقف از اعلان",18,ink,0,true);
  boolean notify=getSystemService(NotificationManager.class).areNotificationsEnabled();
  label((notify?"اعلان‌های برنامه مجاز است.":"اعلان‌ها خاموش‌اند.")+" برای نمایش مسیر و توقف، اعلان اسکن را فعال کنید. اجازهٔ خواندن اعلان‌های دیگر برای اسکن مستقیم لازم نیست.",15,ink,Color.WHITE,true);
  button("تنظیمات اعلان‌ها",gray,v->{try{startActivity(new Intent(android.provider.Settings.ACTION_APP_NOTIFICATION_SETTINGS).putExtra(android.provider.Settings.EXTRA_APP_PACKAGE,getPackageName()));}catch(Exception e){appDetails();}});
  button("بازگشت به اسکن",mint,v->directUI());
 }
 void appDetails(){try{startActivity(new Intent(android.provider.Settings.ACTION_APPLICATION_DETAILS_SETTINGS,Uri.parse("package:"+getPackageName())));}catch(Exception e){toast("تنظیمات گوشی، برنامه‌ها، WindSmart");}}
 protected void onCreate(Bundle b){super.onCreate(b);prefs=getSharedPreferences("history",0);if(!ds().getBoolean("defaults54",false)&&!Direct.working)all54();
 shell(); boolean updated=prefs.contains("guide45")||prefs.contains("mode2")||prefs.getBoolean("started46",false);if("ws.results".equals(getIntent().getAction())||Direct.working)directUI();else if(Engine.running())routes();else if(updated)directUI();else welcome();changes(true);}
  void scanWarning(){
 TextView box=label("⚠  پیش از اسکن مستقیم\nبار اول در Windscribe یک‌بار دستی وصل شوید و منتظر وضعیت Connected بمانید.\nصفحه تا پایان اسکن به‌طور خودکار روشن می‌ماند و ممکن است کم‌نور شود. گوشی را قفل نکنید. هر دو برنامه باید باز بمانند. Windscribe روی صفحه باشد و WindSmart در پس‌زمینه بماند. رفتن به برنامه‌ای دیگر ممکن است اسکن را متوقف کند.",16,0xff563900,0xfffff1bc,true);
 GradientDrawable bg=fill(0xfffff1bc);bg.setStroke(dp(1),0xffe6b541);box.setBackground(bg);
 }
 void keyGuide(){label("سقف کلیدهای WireGuard",18,ink,0,true);label("در پنجرهٔ شروع، اجازهٔ حذف کلید جداست و پیش‌فرض خاموش است. اگر پیام Reached Key Limit ظاهر شود، بدون اجازه اسکن متوقف می‌شود. با تیک زدن، فقط در همین اجرا و حداکثر یک‌بار، پس از شناسایی پیام انگلیسی حذف قدیمی‌ترین کلید، برنامه Yes را می‌زند. این کار ممکن است اتصال دستگاه دیگری را قطع کند. برای اجرای بعدی باید دوباره اجازه بدهید.",15,0xff653800,0xfffff1bc,true);} void scanGuide(){
 label("راهنمای اسکن مستقیم",20,ink,0,true);label("هر شش پروتکل از جمله WireGuard در خود Windscribe انتخاب می‌شوند. نیازی به وارد کردن فایل ندارید. برای آزمون تکی از منوی پروتکل، WireGuard را انتخاب کنید و برای آزمون همه، «هر شش پروتکل» را بزنید.",15,ink,Color.WHITE,true);keyGuide();
 scanWarning();
 label("۱. زبان Windscribe را انگلیسی کنید، وارد حساب شوید و اتصال دستی اولیه را انجام دهید.\n۲. طبق راهنمای همین صفحه، سرویس دسترس‌پذیری WindSmart را فعال کنید.\n۳. برای بررسی همهٔ مکان‌ها، کارت تنظیمات اسکن را باز و فیلترهای مکان و پورت را خالی کنید. نام شبکه را در فرم شروع بررسی کنید.\n۴. «شروع اسکن» را بزنید و اجازه دهید Windscribe روی صفحه بماند. اگر اسکن متوقف شد، با «ادامهٔ صف قبلی» آزمون‌های باقی‌مانده را اجرا کنید.",15,ink,Color.WHITE,true);
 } void intro(){prefs.edit().putBoolean("guide45",true).apply();screen=false;status=null;header();scanGuide();accessibilityGuide();label("اتصال و دسترسی‌ها",21,ink,0,true);
 button("کنترل مستقیم Windscribe",mint,v->directUI());label("برای اسکن مستقیم از دسترس‌پذیری و برای نمایش پیشرفت از مجوز ارسال اعلان استفاده می‌شود. خواندن اعلان‌ها اختیاری است. هر سنجش مستقیم پنج درخواست کوتاه و یک دانلود ۸ تا ۶۴ کیلوبایتی از Cloudflare دارد. این سرویس نشانی اینترنتی شما را می‌بیند. نتایج روی گوشی می‌ماند. برای مقایسهٔ تکرار آی‌پی در پنج سنجش اخیر یک اثر انگشت محلی از آن ذخیره می‌شود. این عدد نشان‌دهندهٔ خرید آی‌پی ثابت نیست.\n\nپایش دوره‌ای در زمان مناسب اندروید، هنگام فعال بودن VPN اجرا می‌شود. در حالت دستی برنامه در پس‌زمینه آزمون جدیدی آغاز نمی‌کند.\n\nاتصال اختیاری به ویندسکرایب از مسیر دسترسی به اعلان‌هاست. این مجوز اندروید گسترده است و امکان دیدن محتوای دیگر اعلان‌ها را هم می‌دهد. برنامه فقط عنوان و دکمه‌های اعلان سرویس ویندسکرایب را پردازش می‌کند. لغو مجوز از تنظیمات اعلان اندروید ممکن است.\n\nدر حالت خواندن، فقط وضعیت ثبت می‌شود. در حالت بازیابی، برنامه می‌تواند حتی پس از قطع دستی، تا سه بار از دکمهٔ اتصال یا تلاش مجدد خود ویندسکرایب استفاده کند. کنترل مستقیم از دسترس‌پذیری استفاده می‌کند.",15,ink,Color.WHITE,true);
 CheckBox bg=option("پایش دوره‌ای در پس‌زمینه",prefs.getBoolean("bg",false));
 CheckBox read=option("خواندن وضعیت از اعلان ویندسکرایب",prefs.getBoolean("link",false));
 CheckBox auto=option("اجازهٔ درخواست اتصال مجدد",prefs.getBoolean("auto",false));
 auto.setOnCheckedChangeListener((b,x)->{if(x)read.setChecked(true);});read.setOnCheckedChangeListener((b,x)->{if(!x)auto.setChecked(false);});
 button("راهنمای خطای دسترسی اعلان",gray,v->help());button("ذخیرهٔ انتخاب‌ها",violet,v->{prefs.edit().putBoolean("mode2",true).putBoolean("link",read.isChecked()).putBoolean("auto",auto.isChecked()).apply();mode(bg.isChecked());Link.reload();if(read.isChecked()&&!Link.ready)settings();});
 button("فقط سنجش دستی",ink,v->{prefs.edit().putBoolean("mode2",true).putBoolean("link",false).putBoolean("auto",false).apply();mode(false);Link.reload();});}
  static final int IMPORT=71,AUTHORIZE=72;
 String pending="";
 boolean screen=false;
 TextView banner,action;
 long version=-1;
 boolean showGood=false;
 LinearLayout cards;
 void requestVPN(String id){
  if(Direct.working||Engine.running()||busy||importing){toast("ابتدا عملیات فعلی را متوقف کنید");return;}
  if(Profiles.ids(this).length==0){toast("ابتدا فایل‌های WireGuard را وارد کنید");return;}
  new AlertDialog.Builder(this).setTitle("اجازهٔ تغییر اتصال").setMessage("اسکن جدید نتایج قبلی را جایگزین می‌کند. ادامهٔ اسکن آن‌ها را نگه می‌دارد. این حالت از پروفایل‌های واردشده استفاده می‌کند و اتصال VPN فعلی را جایگزین می‌کند. در فاصلهٔ آزمون‌ها ممکن است ترافیک شما بدون VPN عبور کند. تنظیمات داخلی برنامهٔ اصلی تغییر نمی‌کنند. فقط فایل‌های مورد اعتماد را وارد کنید. برای هر آزمون حدود ۳۲ کیلوبایت از کلادفلر دریافت می‌شود. در حالت پایش، سنجش هر دقیقه تکرار می‌شود.").setNegativeButton("انصراف",null).setPositiveButton("ادامه",(d,w)->{
  try{pending=id;prefs.edit().putBoolean("auto",false).putString("request",id).apply();
   Intent consent=VpnService.prepare(this);if(consent!=null)startActivityForResult(consent,AUTHORIZE);else startVPN(id);
  }catch(Exception e){toast("مجوز VPN در دسترس نیست؛ تنظیمات VPN همیشه روشن را بررسی کنید");}}).show();
 }
 void startVPN(String id){
  try{if(VpnService.prepare(this)!=null){toast("اجازهٔ VPN تأیید نشد");return;}
  if(!id.equals("scan")&&!id.equals("resume")&&!id.startsWith("one:"))return;
  startForegroundService(new Intent(this,com.wireguard.android.backend.GoBackend.VpnService.class).setAction(id));}
  catch(Exception e){toast("سرویس VPN شروع نشد؛ برنامه را در پیش‌زمینه باز نگه دارید");}
 }
 void toast(String text){Toast.makeText(this,text,Toast.LENGTH_LONG).show();}
 static volatile boolean importing;
 void pick(){
  if(Direct.working||Engine.running()||importing){toast("هنگام اسکن فایل اضافه نکنید");return;}
  Intent i=new Intent(Intent.ACTION_OPEN_DOCUMENT).setType("*/*").addCategory(Intent.CATEGORY_OPENABLE).putExtra(Intent.EXTRA_ALLOW_MULTIPLE,true);
  try{startActivityForResult(i,IMPORT);}catch(Exception e){toast("انتخابگر فایل در دسترس نیست");}
 }
 protected void onActivityResult(int request,int resultCode,Intent data){
  super.onActivityResult(request,resultCode,data);
  if(request==AUTHORIZE){if(resultCode==RESULT_OK){String req=prefs.getString("request","");routes();startVPN(req);}else toast("اجازهٔ اتصال داده نشد");return;}
  if(request!=IMPORT||resultCode!=RESULT_OK||data==null)return;
  ArrayList<Uri> uris=new ArrayList<>();ClipData clip=data.getClipData();
  if(clip!=null){for(int i=0;i<clip.getItemCount();i++)uris.add(clip.getItemAt(i).getUri());}else if(data.getData()!=null)uris.add(data.getData());
  importing=true;new Thread(()->{
   int count=0;try{for(Uri u:uris){try{if(Profiles.add(this,u))count++;}catch(Exception ignored){}}}
   finally{importing=false;}
   final String report=count+" فایل وارد شد. "+(uris.size()-count)+" فایل تکراری، نامعتبر یا ناسازگار بود.";
   runOnUiThread(()->{if(!isFinishing()&&!isDestroyed()){toast(report);routes();}});
  }).start();
 }
  void clearResults(){
 if(Direct.working||Engine.running()||busy||importing){toast("ابتدا آزمون یا پایش فعال را متوقف کنید");return;}
 new AlertDialog.Builder(this).setTitle("پاک‌کردن نتایج").setMessage("فهرست آزمون‌ها، سابقهٔ آی‌پی، امتیازها و ادامهٔ اسکن پاک شوند؟ فایل‌های واردشده حفظ می‌شوند.").setNegativeButton("انصراف",null).setPositiveButton("پاک کردن",(d,w)->{
 if(Direct.working||Engine.running()||busy||importing)return;
 Engine.clear(this);version=-1;success=showGood=false;query="";order=0;if(screen)routes();else home();
 }).show();}
 void help(){
  status=null;screen=false;header();
  label("راهنمای دسترسی اعلان",21,ink,0,true);
  label("خواندن اعلان‌ها برای اسکن مستقیم و سنجش دستی لازم نیست. فقط برای خواندن اعلان برنامهٔ اصلی یا ارسال درخواست از دکمهٔ آن است. این مجوز می‌تواند محتوای خصوصی همهٔ اعلان‌ها را در دسترس برنامه قرار دهد.",15,ink,Color.WHITE,true);
  label("اگر Access denied یا Restricted setting می‌بینید، در اندروید ۱۳ به بعد فقط در صورت اعتماد به منبع نصب، اطلاعات برنامه را باز کنید. از منوی سه‌نقطه گزینهٔ Allow restricted settings را انتخاب و هویت را تأیید کنید. سپس در دسترسی ویژهٔ اعلان‌ها، WindSmart را پیدا کنید. اگر این گزینه روی گوشی سازمانی یا مدیریت‌شده وجود ندارد، محدودیت را دور نزنید. حالت مستقل نیازی به این کار ندارد.",15,ink,Color.WHITE,true);
  button("۱   اطلاعات برنامه",ink,v->{try{startActivity(new Intent(android.provider.Settings.ACTION_APPLICATION_DETAILS_SETTINGS,Uri.parse("package:"+getPackageName())));}catch(Exception e){toast("تنظیمات ← برنامه‌ها ← WindSmart");}});
  button("۲   دسترسی ویژهٔ اعلان‌ها",violet,v->settings());
  label("مجوز نمایش اعلان با خواندن اعلان‌ها فرق دارد. برای دیدن دکمهٔ قطع در اعلان VPN، اجازهٔ نمایش اعلان را بدهید. این مجوز اختیاری است.",14,gray,Color.WHITE,true);
  if(Build.VERSION.SDK_INT>=33)button("نمایش اعلان وضعیت VPN",gray,v->requestPermissions(new String[]{"android.permission.POST_NOTIFICATIONS"},88));
  button("بازگشت به خانه",ink,v->home());
 }
 void routes(){
  screen=true;status=null;header();version=-1;
  SharedPreferences p=Profiles.prefs(this);
  button("بازگشت به خانه",ink,v->home());
  label("اسکن مستقل WireGuard",21,ink,0,true);label("اسکن پس‌زمینه با فایل‌های WireGuard • فایل‌های خودتان را وارد کنید و اسکن را شروع کنید. پس از تأیید VPN می‌توانید از برنامه خارج شوید یا صفحه را خاموش کنید. این حالت جایگزین اتصال فعلی می‌شود. از اعلان برای توقف استفاده کنید.",15,ink,Color.WHITE,true);
  banner=label("",15,ink,Color.WHITE,true);
  action=button("شروع اسکن جدید",violet,v->{Engine e=Engine.instance;if(e!=null)e.stop=true;else requestVPN("scan");});
  resumeBtn=button("ادامهٔ اسکن قبلی",mint,v->requestVPN("resume"));
  LabelHint();
  button("پاک‌کردن نتایج",0xffa02340,v->clearResults());button("ورود چند فایل ‎.conf‎",ink,v->pick());
  button("صفحهٔ رسمی ساخت کانفیگ",gray,v->{try{startActivity(new Intent(Intent.ACTION_VIEW,Uri.parse("https://windscribe.com/getconfig/wireguard")));}catch(Exception e){toast("windscribe.com/getconfig/wireguard");}});
  CheckBox first=option("توقف روی اولین موفقیت",p.getBoolean("first",false));
  CheckBox best=option("اتصال به بهترین مسیر پس از پایان",p.getBoolean("best",true));
  CheckBox guard=option("تعویض مسیر هنگام افت کیفیت",p.getBoolean("guard",false));
  first.setOnCheckedChangeListener((b,x)->p.edit().putBoolean("first",x).apply());
  best.setOnCheckedChangeListener((b,x)->p.edit().putBoolean("best",x).apply());
  guard.setOnCheckedChangeListener((b,x)->p.edit().putBoolean("guard",x).apply());
  minBtn=button("حداقل سرعت   "+p.getFloat("minimum",0.5f)+" Mbps",gray,v->{
   final String[] limits={"0.25","0.5","1","2","5","10"};
   new AlertDialog.Builder(this).setTitle("حداقل سرعت بر حسب Mbps").setItems(limits,(d,which)->{p.edit().putFloat("minimum",Float.parseFloat(limits[which])).apply();minBtn.setText("حداقل سرعت   "+limits[which]+" Mbps");}).show();});
  label("با دو سنجش ضعیف متوالی، حتی اگر VPN متصل باشد، مسیر موفق بعدی بر اساس سرعت، پاسخ و تأخیر امتحان می‌شود. هر دقیقه حدود ۳۲ کیلوبایت مصرف دارد. توقف، VPN مستقل را قطع می‌کند.",14,gray,Color.WHITE,true);
  option("فقط مسیرهای موفق",showGood).setOnCheckedChangeListener((b,x)->{showGood=x;version=-1;refreshRoutes();});
  cards=new LinearLayout(this);cards.setOrientation(1);put(cards,-2);
  button("پاک کردن پروفایل‌های محلی",0xff9f2745,v->{if(Direct.working||Engine.running()||importing){toast("ابتدا عملیات را متوقف کنید");return;}new AlertDialog.Builder(this).setTitle("فایل‌های واردشده و نتیجه‌ها حذف شوند؟").setMessage("فایل‌های اصلی روی گوشی دست‌نخورده می‌مانند.").setNegativeButton("انصراف",null).setPositiveButton("حذف",(d,w)->{if(!Engine.running()&&!importing){p.edit().clear().apply();routes();}}).show();});
  refreshRoutes();
 }
 TextView minBtn,resumeBtn;
 void LabelHint(){label("برای هر کشور، سرور یا پورت مورد نظر یک فایل رسمی WireGuard دریافت کنید و همگی را یکجا وارد کنید. کلیدها در حافظهٔ خصوصی با Android Keystore رمزگذاری می‌شوند. فقط پروفایل یک سرور با DNS و مسیر کامل IPv4 پذیرفته می‌شود. دیگر پروتکل‌ها و تنظیمات A تا K از برنامهٔ ویندسکرایب قابل استخراج نیستند.",14,gray,Color.WHITE,true);}
 void refreshRoutes(){
  SharedPreferences p=Profiles.prefs(this);Engine e=Engine.instance;
  int i=p.getInt("cursor",0);String[] ids=Profiles.ids(this);long t=e!=null&&e.scanning?SystemClock.elapsedRealtime()-e.started:p.getLong("duration",0);
  String msg=e==null?p.getString("state","آماده"):e.stage;
  int goodCount=0;for(String id:ids)if(p.getFloat("score"+id,0)>0)goodCount++;banner.setText("مسیرهای موفق "+goodCount+" از "+ids.length+"\n"+(importing?"در حال ورود فایل‌ها":msg)+"\n"+i+" از "+ids.length+" مسیر   •   "+Math.max(0,t/1000)+" ثانیه"+(e!=null?"\n"+p.getString("health",""):""));
  action.setText(e!=null?(e.stop?"در حال توقف…":"توقف و قطع VPN"):"شروع اسکن جدید");
  action.setBackground(fill(e!=null?0xffad2244:violet));
  resumeBtn.setVisibility(e==null&&i>0&&i<ids.length?View.VISIBLE:View.GONE);
  long updated=p.getLong("updated",0)+ids.length;
  if(version==updated)return;version=updated;
  cards.removeAllViews();LinearLayout parent=column;column=cards;
  Arrays.sort(ids,(a,b)->Float.compare(p.getFloat("score"+b,-1),p.getFloat("score"+a,-1)));
  for(String id:ids){float score=p.getFloat("score"+id,-1);if(score<0||showGood&&score<=0)continue;
   String name=Profiles.name(this,id);String value=p.getString("res"+id,"در انتظار آزمون");
   TextView card=label(name+"\n"+value+(score>0?"\nاتصال به این مسیر":""),15,score>0?mint:score==0?0xff9b2140:ink,Color.WHITE,false);
   if(score>0){card.setFocusable(true);card.setOnClickListener(v->requestVPN("one:"+id));}}
  if(cards.getChildCount()==0)label(ids.length>0?"نتیجه‌ای برای نمایش نیست":showGood?"هنوز نتیجهٔ موفقی ندارید":"هیچ پروفایلی وارد نشده است",15,gray,Color.WHITE,true);column=parent;
 }
 public void onBackPressed(){if(viewingNetwork&&activeNet!=null){library(null,0);return;}if(dashboard){super.onBackPressed();return;}if(screen){home();return;}directUI();}
 void settings(){try{startActivity(new Intent(android.provider.Settings.ACTION_NOTIFICATION_LISTENER_SETTINGS));}catch(Exception e){Toast.makeText(this,"تنظیمات دسترسی اعلان را در گوشی باز کنید",1).show();}}
 CheckBox option(String s,boolean b){CheckBox x=new CheckBox(this);x.setText(s);x.setBackground(fill(Color.WHITE));x.setPadding(dp(12),dp(10),dp(12),dp(10));x.setButtonTintList(android.content.res.ColorStateList.valueOf(violet));x.setChecked(b);x.setTextSize(16);x.setTextColor(ink);x.setMinHeight(dp(48));x.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);put(x,-2);return x;}
 void mode(boolean enabled){JobScheduler scheduler=getSystemService(JobScheduler.class);scheduler.cancel(23);if(enabled){try{enabled=scheduler.schedule(new JobInfo.Builder(23,new ComponentName(this,Monitor.class)).setRequiredNetworkType(JobInfo.NETWORK_TYPE_ANY).setPeriodic(30*60000L).build())==JobScheduler.RESULT_SUCCESS;}catch(Exception e){enabled=false;}if(!enabled)Toast.makeText(this,"زمان‌بندی انجام نشد",Toast.LENGTH_LONG).show();}prefs.edit().putBoolean("bg",enabled).apply();home();}
 static boolean vpn(Context c){ConnectivityManager m=c.getSystemService(ConnectivityManager.class);NetworkCapabilities n=m.getNetworkCapabilities(m.getActiveNetwork());return n!=null&&n.hasTransport(NetworkCapabilities.TRANSPORT_VPN);}
 Runnable tick=new Runnable(){public void run(){refresh();handler.postDelayed(this,800);}};
 protected void onResume(){super.onResume();accessChecked=-2000;if(activeTab==3)accessPage();foreground=true;handler.post(tick);Link.reload();}
 protected void onPause(){foreground=false;handler.removeCallbacks(tick);super.onPause();}
 String lastLog="";
 void refresh(){if(dashboard&&(wasRunning!=Direct.working||wasReady!=(Direct.service!=null))){directUI();return;}showAccessState();if(directPage){stats();return;}if(screen){refreshRoutes();return;}if(status==null)return;boolean link=prefs.getBoolean("link",false);
 status.setText((vpn(this)?"اتصال VPN شناسایی شد":"VPN فعال شناسایی نشد")+"   •   "+(prefs.getBoolean("bg",false)?"دوره‌ای":"دستی")+(link?"\n"+(!Link.ready?"مجوز اعلان فعال نیست":Link.current.isEmpty()?"اعلان سرویس پیدا نشد":Link.current):"")+(link&&!Link.notice.isEmpty()?"\n"+Link.notice:""));
 control.setText(busy?(cancel?"در حال توقف…":"توقف سنجش"):"سنجش مسیر فعلی");control.setBackground(fill(busy?0xffae1944:violet));elapsed.setText(busy?progress+"  •  "+((SystemClock.elapsedRealtime()-started)/1000)+" ثانیه":prefs.getString("last","آمادهٔ سنجش"));
 if(!prefs.getString("log2","").equals(lastLog))showRows();}
 void home(){screen=false;header();button("بازگشت به اسکن",mint,v->directUI());if(Engine.running()||Profiles.ids(this).length>0)button("مدیریت پروفایل‌های قدیمی",gray,v->routes());status=label("",17,ink,Color.WHITE,true);elapsed=label("",14,gray,Color.WHITE,true);
 control=button("سنجش مسیر فعلی",violet,v->{if(Engine.running()){routes();return;}if(busy){cancel=true;refresh();return;}new Thread(()->test(getApplicationContext(),false)).start();});
 button("باز کردن ویندسکرایب",ink,v->{Intent i=getPackageManager().getLaunchIntentForPackage("com.windscribe.vpn");if(i!=null)startActivity(i);else Toast.makeText(this,"ویندسکرایب پیدا نشد",Toast.LENGTH_LONG).show();});
 button("راهنمای رفع خطای دسترسی اعلان",gray,v->help());button("آموزش، مدیریت کلید و دسترسی‌ها",gray,v->intro());
 if(prefs.getBoolean("link",false))button("تنظیمات مجوز اعلان اندروید",gray,v->settings());
 label("آزمون‌های اخیر",20,ink,0,true);label("عدد ms زمان پاسخ وب است. درصد تکرار آی‌پی بعد از دو نمونه از یک مسیر نام‌دار نمایش داده می‌شود.",13,gray,0,true);
 button("فیلتر و مرتب‌سازی",mint,v->filters());button("پاک‌کردن نتایج",0xffa02340,v->clearResults());list=new LinearLayout(this);list.setOrientation(1);put(list,-2);showRows();refresh();}
 void filters(){LinearLayout lay=new LinearLayout(this);lay.setOrientation(1);lay.setPadding(dp(20),dp(8),dp(20),0);
 EditText q=new EditText(this);q.setHint("نام مسیر یا شهر در اعلان");q.setText(query);lay.addView(q);CheckBox only=new CheckBox(this);only.setText("فقط موفق‌ها");only.setChecked(success);lay.addView(only);
 Spinner sort=new Spinner(this);sort.setAdapter(new ArrayAdapter<String>(this,android.R.layout.simple_spinner_dropdown_item,new String[]{"تازه‌ترین","سرعت","پایداری","کمترین تأخیر","تکرار آی‌پی"}));sort.setSelection(order);lay.addView(sort);
 new AlertDialog.Builder(this).setTitle("نمایش نتایج").setView(lay).setPositiveButton("اعمال",(d,w)->{order=sort.getSelectedItemPosition();query=q.getText().toString().trim();success=only.isChecked();showRows();}).setNegativeButton("همه",(d,w)->{order=0;success=false;query="";showRows();}).show();}
 static double metric(String[] a,int order){return order==1?-Double.parseDouble(a[2]):order==2?-Double.parseDouble(a[4]):order==4?-(a.length==7?Double.parseDouble(a[6]):-1):Double.parseDouble(a[3])<=0?1e9:Double.parseDouble(a[3]);}
 void showRows(){lastLog=prefs.getString("log2","");list.removeAllViews();ArrayList<String[]> rows=new ArrayList<>();
 for(String line:lastLog.split("\n")){String[] a=line.split("\\|");if(a.length<6||success&&a[4].equals("0")||!a[1].toLowerCase(Locale.ROOT).contains(query.toLowerCase(Locale.ROOT)))continue;rows.add(a);}
 if(order!=0)rows.sort((a,b)->Double.compare(metric(a,order),metric(b,order)));
 LinearLayout parent=column;column=list;
 for(String[] a:rows){boolean ok=!a[4].equals("0");label(a[1]+"\n"+a[0]+"\n"+(ok?(a[2].equals("0.00")?"—":a[2])+" Mbps    ·    "+a[3]+" ms    ·    "+a[4]+"/5":"No response")+"    ·    "+a[5]+" s"+(a.length==7&& !a[6].equals("-1")?"\nIP repeat   "+a[6]+"%":""),15,ok?mint:0xff9b2140,Color.WHITE,false);}
 if(rows.isEmpty())label("هنوز نتیجه‌ای برای این فیلتر نیست",15,gray,Color.WHITE,true);column=parent;}
  static int ipRepeat(SharedPreferences prefs,String name,Network network,Context context){
 if(name.isEmpty()||!vpn(context))return -1;
 HttpsURLConnection con=null;
 try{
 con=(HttpsURLConnection)new URL("https://www.cloudflare.com/cdn-cgi/trace").openConnection();
 con.setInstanceFollowRedirects(false);con.setConnectTimeout(2000);con.setReadTimeout(2000);con.setUseCaches(false);
 String ip=null;
 try(BufferedReader br=new BufferedReader(new InputStreamReader(con.getInputStream(),"UTF-8"))){
 for(int i=0;i<24;i++){String line=br.readLine();if(line==null)break;if(line.matches("ip=[a-fA-F0-9:.]{3,48}")){ip=line.substring(3);break;}}}
 if(ip==null||!name.equals(Link.current)||!Objects.equals(network,context.getSystemService(ConnectivityManager.class).getActiveNetwork()))return -1;
 String salt=prefs.getString("salt",null);if(salt==null){salt=UUID.randomUUID().toString();prefs.edit().putString("salt",salt).apply();}
 String tag=android.util.Base64.encodeToString(java.security.MessageDigest.getInstance("SHA-256").digest((salt+ip).getBytes("UTF-8")),android.util.Base64.NO_WRAP);
 String key="ip:"+name;
 String[] old=prefs.getString(key,"").split(",");
 StringBuilder series=new StringBuilder(tag);int count=0,same=0;String last=tag;
 for(int i=0;i<old.length&&i<4;i++){if(old[i].isEmpty())continue;series.append(",").append(old[i]);if(last.equals(old[i]))same++;count++;last=old[i];}
 prefs.edit().putString(key,series.toString()).apply();return count==0?-1:Math.round(same*100f/count);
 }catch(Exception ignored){return -1;}finally{if(con!=null)con.disconnect();}}
 static synchronized void test(Context c,boolean bg){
 SharedPreferences prefs=c.getSharedPreferences("history",0);
 if(Direct.working||Engine.running())return;boolean on=vpn(c);if(bg&&(!on||!prefs.getBoolean("bg",false)))return;
 cancel=false;started=SystemClock.elapsedRealtime();busy=true;String name=on&&prefs.getBoolean("link",false)?Link.current:"";
 Network network=c.getSystemService(ConnectivityManager.class).getActiveNetwork();
 try{
 ArrayList<Double> times=new ArrayList<>();double speed=0;
 for(int i=0;i<6;i++){if(cancel){prefs.edit().putString("last","سنجش متوقف شد").apply();return;}if(Thread.currentThread().isInterrupted()||!Objects.equals(network,c.getSystemService(ConnectivityManager.class).getActiveNetwork())||vpn(c)!=on){prefs.edit().putString("last","مسیر تغییر کرد؛ سنجش را تکرار کنید").apply();return;}
 progress=i==5?"سنجش سرعت":"بررسی پاسخ "+(i+1)+" از ۵";
 if(i==3&&times.isEmpty())break;int bytes=i==5?32768:1;HttpsURLConnection con=null;try{con=(HttpsURLConnection)new URL("https://speed.cloudflare.com/__down?bytes="+bytes+"&id="+System.nanoTime()).openConnection();con.setConnectTimeout(1800);con.setReadTimeout(1800);con.setInstanceFollowRedirects(false);con.setUseCaches(false);long start=System.nanoTime();
 try(InputStream in=con.getInputStream()){int total=0,k;byte[] buf=new byte[4096];while(total<=bytes&&(k=in.read(buf))!=-1)total+=k;if(total==bytes&&con.getResponseCode()==200){double ms=(System.nanoTime()-start)/1e6;if(bytes==1)times.add(ms);else speed=262.144/ms;}}
 }catch(Exception e){}finally{if(con!=null)con.disconnect();}}
 if(cancel){prefs.edit().putString("last","سنجش متوقف شد").apply();return;}if(!Objects.equals(network,c.getSystemService(ConnectivityManager.class).getActiveNetwork())||!name.isEmpty()&&!name.equals(Link.current)){prefs.edit().putString("last","مسیر تغییر کرد؛ سنجش را تکرار کنید").apply();return;}
 int repeat=times.isEmpty()?-1:ipRepeat(prefs,name,network,c);if(cancel)return;Collections.sort(times);long seconds=(SystemClock.elapsedRealtime()-started+999)/1000;
 String line=new java.text.SimpleDateFormat("yyyy-MM-dd HH:mm",Locale.US).format(new Date())+"|"+(name.isEmpty()?(on?"VPN":"Direct"):name)+String.format(Locale.US,"|%.2f|%.0f|%d|%d",speed,times.isEmpty()?0.0:times.get(times.size()/2),times.size(),seconds)+"|"+repeat;
 String[] prev=prefs.getString("log2","").split("\n");for(int i=0;i<Math.min(49,prev.length);i++)if(!prev[i].isEmpty())line+="\n"+prev[i];
 prefs.edit().putString("log2",line).putString("last","زمان سنجش "+seconds+" ثانیه   •   "+times.size()+" پاسخ از ۵").apply();
 }finally{busy=false;}}
 boolean directPage;
 TextView directBanner;
 SharedPreferences ds(){return Direct.prefs(this);}
 protected void onNewIntent(Intent i){super.onNewIntent(i);if("ws.results".equals(i.getAction()))directUI();}
 void stats(){
 SharedPreferences p=ds();long sec=(Direct.working?Direct.now()-Direct.start:p.getLong("duration",0))/1000;
 if(dashboard){
  int cursor=p.getInt("cursor",0),total=p.getInt("total",0);
  String state=Direct.working?Direct.progress:p.getString("state",Direct.service==null?"برای شروع، دسترسی را فعال کنید":"آمادهٔ اسکن");
  String line="زمان اسکن   "+String.format(Locale.US,"%02d:%02d:%02d",sec/3600,sec/60%60,sec%60)+"\n"+state;
  if(!line.contentEquals(directBanner.getText()))directBanner.setText(line);
  meter.setIndeterminate(Direct.working&&total==0);meter.setMax(Math.max(1,total));meter.setProgress(cursor);
  String summary=total==0?"پیش از شروع، دسترسی و اتصال را بررسی کنید":"آزمون  "+cursor+" از "+total+"     •     موفق  "+p.getInt("success",0);
  if(!summary.contentEquals(totals.getText()))totals.setText(summary);return;
 } directBanner.setText((Direct.service==null?"دسترسی غیرفعال":"دسترسی فعال")+"   •   "+sec+" ثانیه\n"+(Direct.working?Direct.progress:p.getString("state","آمادهٔ تنظیم"))+"\n"+p.getString("report","")+"\nآزمون "+p.getInt("cursor",0)+" از "+p.getInt("total",0)+"   •   موفق "+p.getInt("success",0));}
 void menu(String title,String key,String[] values){
 SharedPreferences p=ds();TextView b=button(title+"   •   "+values[p.getInt(key,(key.equals("routing")||key.equals("tls")||key.equals("samples"))?1:0)]+"   ▾",ink,null);b.setTextColor(ink);b.setBackground(fill(Color.WHITE));b.setGravity(Gravity.RIGHT|Gravity.CENTER_VERTICAL);
 b.setOnClickListener(v->new AlertDialog.Builder(this).setTitle(title).setSingleChoiceItems(values,p.getInt(key,(key.equals("routing")||key.equals("tls")||key.equals("samples"))?1:0),(d,w)->{p.edit().putInt(key,w).apply();if(key.equals("tweak")){p.edit().remove("preset").apply();d.dismiss();reloadSettings();return;}if(key.equals("priority")&&b.getTag()!=null){d.dismiss();directRows(0);return;}b.setText(title+"   •   "+values[w]+"   ▾");d.dismiss();}).show());}
 void flag(String title,String key,boolean def){option(title,ds().getBoolean(key,def)).setOnCheckedChangeListener((b,x)->ds().edit().putBoolean(key,x).apply());}
 EditText input(String hint,String key){
 EditText e=new EditText(this);e.setSingleLine();e.setTextColor(ink);e.setHintTextColor(gray);e.setHint(hint);e.setText(ds().getString(key,""));e.setBackground(fill(Color.WHITE));e.setPadding(dp(14),dp(12),dp(14),dp(12));e.setTextDirection(View.TEXT_DIRECTION_FIRST_STRONG);put(e,-2);
 e.addTextChangedListener(new android.text.TextWatcher(){public void beforeTextChanged(CharSequence s,int a,int b,int c){}public void onTextChanged(CharSequence s,int a,int b,int c){}public void afterTextChanged(android.text.Editable s){ds().edit().putString(key,s.toString().trim()).apply();}});return e;}
 TextView accessBadge;
 void accessibilityGuide(){
  label("فعال‌سازی دسترس‌پذیری  •  Accessibility",18,ink,0,true);
  accessBadge=label("",15,ink,Color.WHITE,true);showAccessState();
  label("برای انتخاب سرور و تغییر پروتکل، WindSmart باید بتواند دکمه‌های Windscribe را بخواند و لمس کند. مجوز اعلان جداست.",15,ink,Color.WHITE,true);
  label("۱. «مدیریت دسترس‌پذیری» را بزنید و پس از خواندن توضیح، «موافقم، تنظیمات» را انتخاب کنید. از تنظیمات گوشی هم می‌توانید «دسترس‌پذیری» یا Accessibility را جست‌وجو کنید.\n\n۲. در سامسونگ وارد «برنامه‌های نصب‌شده» (Installed apps) شوید. در گوشی‌های دیگر دنبال «برنامه‌های دانلودشده» (Downloaded apps) یا «سرویس‌های نصب‌شده» (Installed services) بگردید. اگر نام سرویس را در همین صفحه دیدید، آن را باز کنید.",15,ink,Color.WHITE,true);
  TextView name=label("WindSmart • Windscribe scan",16,violet,0xffe6e8ff,false);name.setGravity(Gravity.CENTER);
  label("۳. کلید اصلی سرویس (Use service) را روشن کنید. روشن کردن میان‌بر (Shortcut) کافی نیست. هشدار اندروید را بخوانید و در صورت موافقت «اجازه دادن» (Allow) را بزنید.\n\n۴. با دکمهٔ بازگشت به WindSmart برگردید. وقتی وضعیت سبز شد، اسکن را شروع کنید. برای لغو دسترسی همین مسیر را بروید و کلید سرویس را خاموش کنید.",15,ink,Color.WHITE,true);
  button("مدیریت دسترس‌پذیری",violet,v->access());
  TextView hint=label("کلید خاکستری است یا خطای Restricted setting می‌بینید؟\nفقط اگر به منبع نصب و برنامه اعتماد دارید، «اطلاعات برنامه» را باز کنید. در منوی سه‌نقطه، در صورت وجود «اجازه دادن به تنظیمات محدودشده» (Allow restricted settings) را انتخاب کنید. اگر گوشی درخواست کرد، هویت خود را تأیید کنید. سپس به دسترس‌پذیری برگردید و سرویس را روشن کنید.",14,0xff653800,0xfffff1bc,true);
  button("اطلاعات برنامهٔ WindSmart",gray,v->{try{startActivity(new Intent(android.provider.Settings.ACTION_APPLICATION_DETAILS_SETTINGS,Uri.parse("package:"+getPackageName())));}catch(Exception e){toast("در تنظیمات گوشی، برنامه‌ها و سپس WindSmart را باز کنید");}});
 } void access(){
 new AlertDialog.Builder(this).setTitle("کنترل اختیاری Windscribe").setMessage("دسترسی Accessibility امکان خواندن صفحه و اجرای فرمان را می‌دهد. WindSmart هنگام اجرای درخواست شما، متن و دکمه‌های Windscribe را برای انتخاب سرور، تغییر تنظیمات، قطع و اتصال بررسی می‌کند. نتایج روی گوشی ذخیره می‌شوند. برای لغو، سرویس را در همین تنظیمات خاموش کنید. برای حالت مستقل لازم نیست.").setNegativeButton("انصراف",null).setPositiveButton("موافقم، تنظیمات",(d,w)->{try{startActivity(new Intent(android.provider.Settings.ACTION_ACCESSIBILITY_SETTINGS));}catch(Exception e){toast("تنظیمات دسترس‌پذیری را باز کنید");}}).show();}
 boolean askingResume,askingInventory;
 int askingReplay;
 public void onRequestPermissionsResult(int code,String[] perms,int[] grants){
 super.onRequestPermissionsResult(code,perms,grants);
 if(code==942){if(grants.length==0||grants[0]!=0)toast("اعلان زنده فعال نشد. از تنظیمات اعلان برنامه می‌توانید فعالش کنید.");confirmScan(askingResume,askingInventory,askingReplay);}
 }
 void launchScan(boolean resume,boolean inventory,int replay){if(!resume&&replay==-1&&!validateScan())return;
 if(Direct.service==null){accessPage();return;}
 if(Build.VERSION.SDK_INT>=33&&checkSelfPermission("android.permission.POST_NOTIFICATIONS")!=0&&!prefs.getBoolean("askedLive42",false)){
 askingResume=resume;askingInventory=inventory;askingReplay=replay;
 prefs.edit().putBoolean("askedLive42",true).apply();
 requestPermissions(new String[]{"android.permission.POST_NOTIFICATIONS"},942);return;}
 confirmScan(resume,inventory,replay);
 }
 void confirmScan(boolean resume,boolean inventory,int replay){
 NotificationManager nm=getSystemService(NotificationManager.class);
 NotificationChannel ch=nm.getNotificationChannel("direct");
 if(!nm.areNotificationsEnabled()||ch!=null&&ch.getImportance()==NotificationManager.IMPORTANCE_NONE){
 new AlertDialog.Builder(this).setTitle("اعلان توقف اسکن خاموش است").setMessage("برای توقف از نوار اعلان، اعلان‌های WindSmart و کانال WindSmart Scan را روشن کنید. در صورت ادامه بدون اعلان، برای توقف به برنامه برگردید.").setNegativeButton("انصراف",null).setNeutralButton("ادامه بدون اعلان",(d,w)->startDialog(resume,inventory,replay)).setPositiveButton("تنظیمات اعلان",(d,w)->{try{startActivity(new Intent(android.provider.Settings.ACTION_APP_NOTIFICATION_SETTINGS).putExtra(android.provider.Settings.EXTRA_APP_PACKAGE,getPackageName()));}catch(Exception x){toast("اعلان را از تنظیمات گوشی فعال کنید");}}).show();return;}
 startDialog(resume,inventory,replay);
 }
 void startDialog(boolean resume,boolean inventory,int replay){
 if(Direct.service==null){accessPage();return;}
 Intent i=getPackageManager().getLaunchIntentForPackage(Direct.PKG);if(i==null){toast("برنامهٔ اصلی Windscribe پیدا نشد");return;}
 if(resume&&replay<0&&ds().getInt("cursor",0)>=ds().getInt("total",0)){toast("صف ناتمام ندارید");return;}
 CheckBox key=new CheckBox(this);key.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);key.setText("اگر سقف کلید WireGuard پر شد، فقط یک بار در این اجرا قدیمی‌ترین کلید حسابم حذف شود. ممکن است دستگاه دیگری قطع شود.");key.setTextColor(ink);key.setPadding(dp(12),dp(10),dp(12),dp(10));
  String detected=Networks.suggest(this);
 LinearLayout form=new LinearLayout(this);form.setOrientation(LinearLayout.VERTICAL);
 AutoCompleteTextView network=new AutoCompleteTextView(this);network.setHint("نام شبکه یا اپراتور");network.setSingleLine(true);
 network.setAdapter(new ArrayAdapter<String>(this,android.R.layout.simple_dropdown_item_1line,new String[]{"همراه اول","ایرانسل","رایتل","شاتل موبایل","آسیاتک","مخابرات","مبین‌نت","آپتل","سامانتل","شاتل","های‌وب","پارس آنلاین"}));
 network.setOnClickListener(v->network.showDropDown());network.setText(ds().getString("alias:"+detected,detected),false);
 form.setPadding(dp(18),dp(8),dp(18),dp(8));form.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);if(!inventory&&replay==-1)tileText(form,ds().getBoolean("first",false)?"توقف روی اولین موفقیت • اتصال حفظ می‌شود":"ادامه تا پایان صف",16,ds().getBoolean("first",false)?mint:gray,true);tileText(form,"ذخیرهٔ مسیرهای موفق برای",15,gray,true);network.setTextDirection(View.TEXT_DIRECTION_FIRST_STRONG);network.setBackground(fill(paper));network.setPadding(dp(12),dp(12),dp(12),dp(12));form.addView(network);form.addView(key);ScrollView body=new ScrollView(this);body.addView(form);
 tileText(form,"اتصال و تنظیمات تغییر می‌کنند. بین آزمون‌ها ممکن است ترافیک خارج از VPN عبور کند. هر سنجش سرعت بین ۸ تا ۶۴ کیلوبایت از Cloudflare دریافت می‌کند و این سرویس آی‌پی خروجی را می‌بیند. برای توقف از اعلان استفاده کنید. Windscribe را روی صفحه نگه دارید.",14,gray,true);new AlertDialog.Builder(this).setView(body).setTitle((replay==-2||replay==-3)?"اجرای مسیر ذخیره‌شده":resume?"ادامهٔ صف قبلی":ds().getInt("total",0)>0?"جایگزینی صف و نتایج قبلی":"شروع اسکن").setNegativeButton("انصراف",null).setPositiveButton("شروع",(d,w)->{
 if(Direct.working||Engine.running()||busy||importing){toast("عملیات دیگری فعال است");return;}
 String alias=network.getText().toString().trim();if(alias.isEmpty())alias="عمومی";ds().edit().putString("profile54",alias).putString("alias:"+detected,alias).putInt("replay",replay).putBoolean("once",key.isChecked()).apply();
 if(Direct.service==null){accessPage();return;}try{if(!Direct.begin(resume,inventory)){toast("سرویس آماده نیست");accessPage();return;}startActivity(i);}catch(Exception x){Direct.stopScan();toast("باز کردن برنامه ممکن نشد");}}).show();}
 static final String[] PRIORITIES={"متعادل","دانلود","پایداری","ثبات آی‌پی","بازی","استریم","وب‌گردی","کم‌مصرف"};
 boolean dashboard,resultsPage,settingsPage,wasRunning,wasReady;
 ProgressBar meter;
 TextView totals;
 void changes(boolean auto){
  try{
   android.content.pm.PackageInfo info=getPackageManager().getPackageInfo(getPackageName(),0);
   int version=info.versionCode,seen=prefs.getInt("releaseSeen",0);
   if(auto&&!ReleaseNotes.shouldShow(seen,version,info.firstInstallTime,info.lastUpdateTime,prefs.contains("guide45")||prefs.contains("mode2"))){
    if(version>seen)prefs.edit().putInt("releaseSeen",version).apply();
    return;
   }
   if(isDestroyed()||isFinishing())return;
   Dialog dialog=new Dialog(this);dialog.requestWindowFeature(Window.FEATURE_NO_TITLE);
   ScrollView sc=new ScrollView(this);LinearLayout body=new LinearLayout(this);
   body.setOrientation(1);body.setPadding(dp(18),dp(20),dp(18),dp(10));sc.addView(body);
   LinearLayout old=column;column=body;
   try{
    label("WindSmart   /   "+info.versionName,17,Color.WHITE,ink,false);
    label("چه چیزهایی تغییر کرده؟",21,ink,0,true);
    label(ReleaseNotes.notes(version),16,ink,paper,true);
    button("متوجه شدم",violet,v->dialog.dismiss());
   }finally{column=old;}
   dialog.setContentView(sc);Window w=dialog.getWindow();w.setBackgroundDrawable(fill(Color.WHITE));
   dialog.show();w.setLayout(Math.min(dp(450),getResources().getDisplayMetrics().widthPixels-dp(36)),-2);
   prefs.edit().putInt("releaseSeen",version).apply();
  }catch(android.content.pm.PackageManager.NameNotFoundException ignored){}
 }
 void pairButtons(String a,View.OnClickListener one,String b,View.OnClickListener two){
  if(compact()){button(a,ink,one);button(b,gray,two);return;}LinearLayout parent=column,row=new LinearLayout(this);row.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);
  put(row,-2);column=row;
  TextView first=button(a,ink,one),second=button(b,ink,two);column=parent;
  row.setBaselineAligned(false);
  for(TextView t:new TextView[]{first,second}){
   t.setTextSize(15);t.setPadding(dp(7),dp(10),dp(7),dp(10));t.setTextColor(ink);t.setBackground(fill(0xffe3e5fb));
   LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(0,-1,1);if(t==first)lp.setMarginEnd(dp(8));t.setLayoutParams(lp);
  }
 }
 void page(String title){
  header();status=null;screen=false;settingsPage=true;
  label(title,22,ink,0,true);
 }
 void welcome(){
  header();screen=false;status=null;
  label("مسیر مناسب اینترنتت را پیدا کن",23,ink,0,true);label("هر شبکه، مسیرهای خودش را دارد. نتایج روی همین گوشی ذخیره می‌شوند.",15,gray,Color.WHITE,true);
  label("۱   زبان Windscribe را انگلیسی کنید و یک‌بار دستی وصل شوید.\n\n۲   برای انتخاب خودکار مسیرها، دسترس‌پذیری WindSmart را فعال کنید.\n\n۳   در تب اسکن، همهٔ سرورها یا مسیر دلخواه را انتخاب کنید. نتایج و شبکه‌های ذخیره‌شده از نوار پایین در دسترس‌اند.",16,ink,Color.WHITE,true);
  button("باز کردن Windscribe",ink,v->openClient());
  button("راهنمای فعال‌سازی دسترسی",violet,v->accessPage());
  button("ورود به صفحهٔ اسکن",mint,v->directUI());keyGuide();
 }
 void all54(){
  ds().edit().putBoolean("defaults54",true).putBoolean("here",false).putString("countries","").putInt("proto",0).putString("port","").putInt("tweak",0).putString("preset","").putInt("routing",1).putInt("tls",1).apply();
 }
 boolean viewingNetwork;
 String activeNet;
 void library(String net,int offset){library(net,offset,"");}
 TextView tileText(LinearLayout parent,String value,int size,int color,boolean rtl){
  TextView t=new TextView(this);t.setText(value);t.setTextSize(size);t.setTextColor(color);
  t.setTextDirection(rtl?View.TEXT_DIRECTION_RTL:View.TEXT_DIRECTION_LTR);t.setGravity(rtl?Gravity.RIGHT:Gravity.LEFT);
  t.setPadding(dp(6),dp(5),dp(6),dp(5));t.setLineSpacing(dp(3),1);
  if(size>=17)t.setTypeface(Typeface.DEFAULT_BOLD);parent.addView(t,new LinearLayout.LayoutParams(-1,-2));return t;
 }
 void library(String net,int offset,String query){
  page("شبکه‌های من");selectTab(2);viewingNetwork=true;activeNet=net;
  if(net!=null)button("بازگشت به شبکه‌ها",ink,v->library(null,0));
  label(net==null?"اینترنت‌های ذخیره‌شده\nبرای دیدن مسیرهای موفق، شبکه را انتخاب کنید.":net+"\nتست مجدد پس از سنجش اتصال را قطع می‌کند.",16,Color.WHITE,ink,true);
  EditText input=new EditText(this);input.setHint(net==null?"جست‌وجوی نام شبکه":"شهر، پورت، پروتکل یا تنظیم");input.setSingleLine();input.setBackground(fill(Color.WHITE));input.setPadding(dp(14),dp(12),dp(14),dp(12));input.setTextColor(ink);input.setHintTextColor(gray);input.setText(query);input.setTextDirection(View.TEXT_DIRECTION_FIRST_STRONG);input.setImeOptions(android.view.inputmethod.EditorInfo.IME_ACTION_SEARCH);put(input,-2);
  input.setOnEditorActionListener((v,action,event)->{if(action!=android.view.inputmethod.EditorInfo.IME_ACTION_SEARCH)return false;library(net,0,input.getText().toString().trim());return true;});
  pairButtons("جست‌وجو",v->library(net,0,input.getText().toString().trim()),"نمایش همه",v->library(net,0));
  String sql=net==null?"SELECT net,count(*) FROM routes WHERE instr(lower(net),lower(?))>0 GROUP BY net ORDER BY max(rowid) DESC":"SELECT rowid,place,mode,cfg,info FROM routes WHERE net=? AND instr(lower(place||' '||mode||' '||cfg),lower(?))>0 ORDER BY rowid DESC";
  try(Networks h=new Networks(this);android.database.Cursor rows=h.getReadableDatabase().rawQuery(sql+" LIMIT 13 OFFSET "+offset,net==null?new String[]{query}:new String[]{net,query})){
   if(rows.getCount()==0)label(query.isEmpty()?"مسیر موفقی ذخیره نشده است. هنگام شروع اسکن نام شبکه را وارد کنید.":"نتیجه‌ای پیدا نشد. نمایش همه را بزنید.",16,ink,Color.WHITE,true);
   while(rows.moveToNext()){
    if(rows.getPosition()==12){button("صفحهٔ بعد",violet,v->library(net,offset+12,query));break;}
    String id=rows.getString(0);
    LinearLayout panel=new LinearLayout(this);panel.setOrientation(1);panel.setPadding(dp(12),dp(10),dp(12),dp(12));panel.setBackground(fill(Color.WHITE));put(panel,-2);
    if(net==null){
     tileText(panel,id,19,ink,true);tileText(panel,rows.getInt(1)+" مسیر موفق     •     مشاهدهٔ مسیرها  ←",15,mint,true);
     panel.setOnClickListener(v->library(id,0));panel.setFocusable(true);continue;
    }
    String site=rows.getString(1),mode=rows.getString(2),cfg=rows.getString(3);
    tileText(panel,Direct.display(site),17,ink,false);tileText(panel,mode+"   •   "+Direct.display(cfg),14,gray,false);
    tileText(panel,rows.getString(4),15,mint,false).setBackground(fill(0xffe1f7ef));
    LinearLayout actions=new LinearLayout(this);actions.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);actions.setPadding(0,dp(10),0,0);panel.addView(actions,new LinearLayout.LayoutParams(-1,-2));
    boolean stack=getResources().getConfiguration().screenWidthDp<350||getResources().getConfiguration().fontScale>1.2f;actions.setOrientation(stack?1:0);
    for(int i=0;i<3;i++){
     final int action=i;
     TextView t=tileText(actions,new String[]{"اتصال","تست مجدد","حذف"}[i],14,i==2?0xff9c2142:Color.WHITE,true);
     t.setGravity(Gravity.CENTER);t.setMinHeight(dp(48));t.setBackground(fill(i==0?violet:i==1?ink:0xffffedf1));
     LinearLayout.LayoutParams lp=new LinearLayout.LayoutParams(stack?-1:0,-2,stack?0:1);lp.setMargins(dp(2),dp(2),dp(2),dp(2));t.setLayoutParams(lp);t.setFocusable(true);
     t.setOnClickListener(v->{
      if(Direct.working){toast("ابتدا اسکن را متوقف کنید");return;}
      if(action==2){
       new AlertDialog.Builder(this).setTitle("حذف مسیر از "+net+"؟").setMessage(Direct.display(site)+"\n"+mode+"\nسوابق اسکن باقی می‌ماند.").setNegativeButton("انصراف",null).setPositiveButton("حذف",(d,w)->{
        if(Direct.working)return;
        try(Networks db=new Networks(this)){db.getWritableDatabase().delete("routes","rowid=? AND net=? AND place=? AND mode=? AND cfg=?",new String[]{id,net,site,mode,cfg});}
        library(net,0,query);
       }).show();return;
      }
      ds().edit().putString("libPlace",site).putString("libMode",mode).putString("libCfg",cfg).apply();launchScan(false,false,action==0?-2:-3);
     });
    }
   }
   if(offset>0)button("صفحهٔ قبل",gray,v->library(net,offset-12,query));
  }
 } void recoveryCard(){
  LinearLayout card=new LinearLayout(this);card.setOrientation(1);card.setPadding(dp(13),dp(7),dp(13),dp(11));card.setBackground(fill(Color.WHITE));put(card,-2);
  boolean quality=ds().getBoolean("qualitySwitch",false);
  boolean enabled=ds().getBoolean("watch",false);
  final Switch[] controls=new Switch[2];
  for(int k=0;k<2;k++){
   Switch t=controls[k]=new Switch(this);t.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);t.setTextDirection(View.TEXT_DIRECTION_RTL);
   t.setText(k==0?"بازیابی پس از قطعی":"تعویض با افت پایدار کیفیت");t.setTextSize(compact()?14:16);t.setTextColor(ink);t.setSwitchMinWidth(dp(44));t.setSwitchPadding(dp(10));t.setMinHeight(dp(48));t.setTypeface(Typeface.DEFAULT_BOLD);
   t.setChecked(k==0?enabled:enabled&&quality);
   int[][] states={{android.R.attr.state_checked},{}};
   t.setThumbTintList(new android.content.res.ColorStateList(states,new int[]{mint,gray}));
   t.setTrackTintList(new android.content.res.ColorStateList(states,new int[]{0xff8dd9c0,0xffdce0ed}));
   card.addView(t,new LinearLayout.LayoutParams(-1,-2));
  }
  TextView note=tileText(card,"",13,gray,true);
  Runnable explain=()->note.setText(controls[0].isChecked()?"پس از اتصال، Windscribe را روی صفحه نگه دارید. توقف پایش از اعلان انجام می‌شود.":"روشن کردن پایش کیفیت، بازیابی قطعی را هم فعال می‌کند.");
  controls[0].setOnCheckedChangeListener((v,on)->{
   if(!on)controls[1].setChecked(false);
   ds().edit().putBoolean("watch",on).putBoolean("qualitySwitch",controls[1].isChecked()).apply();explain.run();
  });
  controls[1].setOnCheckedChangeListener((v,on)->{
   if(on)controls[0].setChecked(true);
   ds().edit().putBoolean("qualitySwitch",on).apply();explain.run();
  });explain.run();
 }
 void firstSuccessCard(){
  LinearLayout card=new LinearLayout(this);
  card.setOrientation(LinearLayout.VERTICAL);card.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);
  card.setPadding(dp(15),dp(7),dp(15),dp(12));put(card,-2);
  Switch toggle=new Switch(this);toggle.setText("توقف روی اولین موفقیت");
  toggle.setTextDirection(View.TEXT_DIRECTION_RTL);toggle.setLayoutDirection(View.LAYOUT_DIRECTION_RTL);
  toggle.setTextSize(compact()?16:18);toggle.setTextColor(ink);toggle.setTypeface(Typeface.DEFAULT_BOLD);
  toggle.setMinHeight(dp(50));toggle.setSwitchPadding(dp(12));toggle.setSwitchMinWidth(dp(48));toggle.setShowText(false);
  toggle.setChecked(ds().getBoolean("first",false));card.addView(toggle,new LinearLayout.LayoutParams(-1,-2));
  TextView hint=tileText(card,"",14,gray,true);hint.setPadding(0,0,0,dp(2));
  hint.setClickable(true);hint.setOnClickListener(v->toggle.performClick());
  card.setOnClickListener(v->toggle.performClick());card.setImportantForAccessibility(View.IMPORTANT_FOR_ACCESSIBILITY_NO);
  Runnable render=()->{
   boolean on=toggle.isChecked();
   GradientDrawable bg=fill(on?0xffe1f8ef:Color.WHITE);bg.setStroke(dp(1),on?0xff55bca1:0xffcbd2ea);card.setBackground(bg);
   toggle.setThumbTintList(android.content.res.ColorStateList.valueOf(on?mint:gray));
   toggle.setTrackTintList(android.content.res.ColorStateList.valueOf(on?0xff8dd9c0:0xffdce0ed));
   hint.setTextColor(on?mint:gray);
   hint.setText(on?"روشن  •  اولین مسیر موفق متصل می‌ماند و صف متوقف می‌شود.":"خاموش  •  پس از هر موفقیت، اتصال قطع و آزمون بعدی شروع می‌شود.");
  };
  render.run();toggle.setOnCheckedChangeListener((v,on)->{ds().edit().putBoolean("first",on).apply();render.run();});
 }
 void directUI(){
  prefs.edit().putBoolean("started46",true).apply();screen=false;status=null;header();directPage=true;dashboard=true;selectTab(0);
  boolean running=wasRunning=Direct.working,ready=wasReady=Direct.service!=null;
  SharedPreferences p=ds();int total=p.getInt("total",0),cursor=p.getInt("cursor",0);
  boolean installed=getPackageManager().getLaunchIntentForPackage(Direct.PKG)!=null;
  LinearLayout parent=column,hero=new LinearLayout(this);hero.setOrientation(1);hero.setPadding(dp(14),dp(12),dp(14),dp(5));
  GradientDrawable grad=new GradientDrawable(GradientDrawable.Orientation.TL_BR,new int[]{ink,0xff393477});grad.setCornerRadius(dp(24));hero.setBackground(grad);put(hero,-2);column=hero;
  tileText(hero,running?"در حال بررسی مسیرها":!installed?"Windscribe پیدا نشد":!ready?"راه‌اندازی اسکن":total>cursor?"صف ناتمام":total>0?"آخرین اسکن":"آمادهٔ اسکن",21,Color.WHITE,true);
  directBanner=label("",14,0xffe7eaff,0,true);directBanner.setPadding(dp(6),dp(2),dp(6),dp(4));
  meter=new ProgressBar(this,null,android.R.attr.progressBarStyleHorizontal);meter.setProgressTintList(android.content.res.ColorStateList.valueOf(0xff5ceac6));put(meter,dp(7));meter.setVisibility(total==0&&!running?View.GONE:View.VISIBLE);
  totals=label("",14,0xff83f6d9,0,true);totals.setPadding(dp(6),0,dp(6),dp(5));column=parent;stats();
  if(running){
   button("توقف اسکن یا پایش",0xffa32d4c,v->{Direct.stopScan();v.setEnabled(false);((TextView)v).setText("در حال توقف…");});
   label("برای ادامهٔ آزمون Windscribe باید روی صفحه باشد. از اعلان می‌توانید وضعیت و مسیر فعلی را ببینید.",15,ink,Color.WHITE,true);
   button("باز کردن Windscribe",violet,v->openClient());return;
  }
  if(!installed)label("ابتدا برنامهٔ رسمی Windscribe را در همین پروفایل گوشی نصب و حساب را فعال کنید.",15,ink,Color.WHITE,true);
  if(!ready)button("فعال‌سازی دسترس‌پذیری",violet,v->accessPage());
  else button("دسترس‌پذیری متصل است   •   مدیریت",mint,v->accessPage());
  label("⚠  بار اول دستی وصل شوید. هر دو برنامه باز بمانند و Windscribe روی صفحه باشد. گوشی را قفل نکنید.",14,0xff784600,0xfffff1ce,true);
  firstSuccessCard();scanCard();recoveryCard();if(total>cursor)button("ادامهٔ اسکن   •   "+(total-cursor)+" آزمون باقی مانده",mint,v->launchScan(true,false,-1));
  if(p.getInt("success",0)>0)button("اتصال به بهترین مسیر",mint,v->connectBest(false));
  label("ابزارها",18,ink,0,true);button("عملکرد موتور اسکن",violet,v->benchPage());button("آمار شبکه و تبادل اختیاری",ink,v->insights());
  button("مدیریت صف و نتایج",gray,v->queuePage());
  pairButtons("سنجش دستی",v->home(),"آموزش و راهنما",v->guidePage());
 }
 void openClient(){
  Intent i=getPackageManager().getLaunchIntentForPackage(Direct.PKG);
  if(i==null){toast("Windscribe پیدا نشد");return;}
  try{startActivity(i);}catch(Exception e){toast("Windscribe را دستی باز کنید");}
 }
 void connectBest(boolean filtered){
  if(Direct.working||Engine.running()||busy){toast("ابتدا آزمون جاری را متوقف کنید");return;}
  final int priority=ds().getInt("priority",0);String q=filtered?ds().getString("filter",""):"";
  String plan=ds().getString("plan","");
  if(plan.isEmpty()){toast("ابتدا اسکن کنید");return;}
  new Thread(()->{
   org.json.JSONObject winner=null;double high=-1,tie=-1;
   try(BufferedReader br=new BufferedReader(new InputStreamReader(new FileInputStream(Direct.results(this)),"UTF-8"))){
    String line;while((line=br.readLine())!=null){
     org.json.JSONObject o=new org.json.JSONObject(line);double score=o.optDouble("score",0);
     if(!Rank.match(Live.text(o),q,true,score)||o.optInt("index",-1)<0)continue;
     double value=priority==1?o.optDouble("speed",0):priority==2?o.optInt("replies")/(double)Math.max(1,o.optInt("probes",3)):priority==3?o.optInt("ip",-1):Live.rank(o,priority);
     if(value<0)continue;
     if(value>high||value==high&&score>tie){winner=o;high=value;tie=score;}
    }
   }catch(FileNotFoundException ignored){}catch(Exception e){runOnUiThread(()->toast("نتایج قابل خواندن نیست"));return;}
   final org.json.JSONObject bestRow=winner;
   runOnUiThread(()->{
    if(isFinishing()||isDestroyed()||Direct.working||!plan.equals(ds().getString("plan","")))return;
    if(bestRow==null){toast(priority==3?"نتیجهٔ موفق با سنجش آی‌پی ندارید":"در این فهرست نتیجهٔ موفق ندارید");return;}
    String loc=bestRow.optString("location");
    new AlertDialog.Builder(this).setTitle("بهترین مسیر • "+PRIORITIES[priority]).setMessage(loc+"\n"+bestRow.optString("mode")+"\n"+bestRow.optString("selected")+(loc.contains("انتخاب فعلی")?"\nاین آزمون نام سرور را ذخیره نکرده است. تنظیمات روی لوکیشن فعلی Windscribe اعمال می‌شود.":"")).setNegativeButton("انصراف",null).setPositiveButton("اتصال",(d,v)->launchScan(true,false,bestRow.optInt("index"))).show();
   });
  },"BestRoute").start();
 } void quickRows(boolean only){ds().edit().putString("filter","").putBoolean("passed",only).apply();directRows(0);}
 void refreshCatalog(View button){
  if(Direct.working){toast("ابتدا اسکن را متوقف کنید");return;}
  button.setEnabled(false);toast("دریافت فهرست از Windscribe…");
  new Thread(()->{
   try{
    String[] sites=ServerCatalog.download();
    Set<String> before=new HashSet<>(Arrays.asList(ServerCatalog.read(this)));
    Set<String> added=new HashSet<>(Arrays.asList(sites));added.removeAll(before);before.removeAll(Arrays.asList(sites));
    runOnUiThread(()->{
     button.setEnabled(true);if(isDestroyed()||isFinishing()||!button.isShown())return;
     new AlertDialog.Builder(this).setTitle(sites.length+" سرور").setMessage(added.size()+" مورد جدید و "+before.size()+" مورد حذف یا تغییر نام. تغییر فقط برای صف‌های جدید اعمال می‌شود.").setNegativeButton("انصراف",null).setPositiveButton("ذخیره",(d,v)->{
      ds().edit().putString("officialSites",String.join("\n",sites)).apply();scanOptions();
     }).show();
    });
   }catch(Exception e){runOnUiThread(()->{button.setEnabled(true);toast("فهرست دریافت یا تأیید نشد. فهرست قبلی حفظ شد.");});}
  },"WindSmartCatalog").start();
 }
 static final String[] SCHEMES={"پیشنهادی","تصادفی","دور کامل","سریع • سابقهٔ شبکه","هوشمند • تطبیقی","پیش‌بینی • چندمرحله‌ای","Ultra • سریع و دقیق"};
 static final String[] OPTIONS={"here","countries","proto","port","scheme54","tweak","preset","routing","tls","priority","samples","waitWindow","first","watch","qualitySwitch"};
 ScanOrder.Plan preview(){
  return ScanOrder.plan(ServerCatalog.read(this),Direct.PROTOCOLS,Direct.PORTS,ds().getAll());
 }
 boolean validateScan(){
  try{preview();return true;}catch(IllegalArgumentException e){
   new AlertDialog.Builder(this).setTitle("فیلترها را بررسی کنید").setMessage(e.getMessage()).setNegativeButton("بستن",null).setPositiveButton("تنظیمات اسکن",(d,w)->scanOptions()).show();return false;
  }
 }
 void audit7(SharedPreferences b,String key){
  String snapshot=b.getString(key,"");
  android.widget.LinearLayout layout=new android.widget.LinearLayout(this);layout.setOrientation(1);layout.setPadding(34,12,34,12);
  android.widget.EditText[] a=new android.widget.EditText[4];
  String[] hints={"نتایج بررسی‌شده","تعداد نتایج اشتباه","تعویض‌های بررسی‌شده","تعداد تعویض غیرضروری"};
  for(int i=0;i<4;i++){a[i]=new android.widget.EditText(this);a[i].setHint(hints[i]);a[i].setInputType(2);a[i].setTextDirection(4);layout.addView(a[i]);}
  android.widget.ScrollView scroll=new android.widget.ScrollView(this);scroll.addView(layout);
  android.app.AlertDialog d=new android.app.AlertDialog.Builder(this).setTitle("بازبینی دستی آخرین اجرا").setView(scroll).setPositiveButton("ثبت",null).setNegativeButton("انصراف",null).show();
  d.getButton(-1).setOnClickListener(v->{
   int[] n=new int[4];for(int i=0;i<4;i++)try{n[i]=Integer.parseInt(a[i].getText().toString());if(n[i]<0)throw new NumberFormatException();}catch(Exception e){a[i].setError("عدد وارد کنید");return;}
   if(n[1]>n[0]||n[3]>n[2]){d.setTitle("تعداد خطا بیشتر از تعداد بررسی است");return;}
   if(snapshot.equals(b.getString(key,"")))b.edit().putString(key,snapshot.split("\nبازبینی دستی")[0]+"\nبازبینی دستی • خطا "+n[1]+" از "+n[0]+" • تعویض غیرضروری "+n[3]+" از "+n[2]).apply();
   d.dismiss();benchPage();
  });
 }
 void benchPage(){
  page("عملکرد موتور اسکن");
  String net=ds().getString("profile54","عمومی");
  SharedPreferences b=getSharedPreferences("bench7",0);
  label(net,18,Color.WHITE,ink,true);
  for(String key:new String[]{"ultra:","new:","classic:"}){
   label(key.equals("ultra:")?"آخرین اجرای Ultra":key.equals("new:")?"آخرین اجرای پیش‌بینی":"آخرین اجرای سایر حالت‌ها",18,ink,0,true);
   label(b.getString(key+net,"هنوز آزمونی در این حالت ثبت نشده است."),15,ink,Color.WHITE,true);if(b.contains(key+net))button("بازبینی دستی",ink,v->audit7(b,key+net));
  }
  label("آمار هر اجرا از پایان اسکن به‌روز می‌شود. برای مقایسه، فیلترها و اینترنت را ثابت نگه دارید. دادهٔ سنجش شامل سربار VPN نیست. تغییر نتیجهٔ بازآزمایی، به‌تنهایی نشانهٔ خطا نیست.",14,gray,Color.WHITE,true);
  button("آمار و انتقال تجربه",ink,v->insights());
 }
 void insights(){
  page("آمار شبکه");
  String net=ds().getString("profile54","عمومی");
  label("آخرین اینترنت   •   "+net,17,Color.WHITE,ink,true);
  label("پروتکل و پورت، موفق از کل، میانگین زمان اتصال، سرعت، پاسخ وب و کران پایین ویلسون ۹۵٪ نرخ موفقیت. این شاخص توصیفی است و اتصال آینده را تضمین نمی‌کند. مدت پایش تا رویداد بازیابی به ثانیه ثبت می‌شود.",14,gray,Color.WHITE,true);
  TextView info=label("…",14,ink,Color.WHITE,false);
  new Thread(()->{
   try(Insights db=new Insights(getApplicationContext())){
    String report=db.report(net);runOnUiThread(()->{if(info.getParent()!=null)info.setText(report);});
   }catch(Exception e){runOnUiThread(()->info.setText("خواندن تاریخچه ممکن نشد"));}
  }).start();
  label("تبادل دستی • هیچ داده‌ای خودکار ارسال نمی‌شود. خروجی شامل پروتکل، پورت و تعداد کل و موفق برای موارد با حداقل پنج آزمون است. برای ترکیب چند گزارش WS1 آن‌ها را در سطرهای جدا زیر هم وارد کنید. ورود جدید جای قبلی را می‌گیرد و فقط روی ترتیب سریع و هوشمند همین اینترنت اثر محدود دارد.",14,gray,Color.WHITE,true);
  EditText data=new EditText(this);data.setHint("WS1");data.setTextDirection(View.TEXT_DIRECTION_LTR);data.setTextColor(ink);data.setMaxLines(8);data.setBackground(fill(Color.WHITE));data.setPadding(dp(12),dp(10),dp(12),dp(10));put(data,-2);
  button("نمایش آمار برای کپی",ink,v->{try(Insights db=new Insights(this)){String text=db.export(net);if(text.length()<=4){toast("هنوز نمونه کافی نیست");return;}data.setText(text);data.selectAll();}catch(Exception e){toast("خطای خواندن آمار");}});
  button("استفاده از آمار واردشده",violet,v->{try{String text=data.getText().toString().replace("\r","").trim();Adaptive.parse(text,Direct.PROTOCOLS,Direct.PORTS);ds().edit().putString("community:"+net,text).apply();toast("آمار همین شبکه ذخیره شد");}catch(Exception e){toast("قالب آمار معتبر نیست");}});
  label("انتقال شخصی WS2",18,ink,0,true);
  label("گزارش مسیر شامل شناسهٔ قابل تطبیق سرور و پروتکل و پورت و شمارش آزمون‌هاست. فایل را خصوصی نگه دارید. فقط روی حالت پیش‌بینی اثر دارد. برای وارد کردن، متن را در کادر بالا جای‌گذاری کنید.",14,ink,Color.WHITE,true);
  button("نمایش مسیرها برای انتقال",ink,v->{
   new Thread(()->{try(Insights db=new Insights(getApplicationContext())){
    String text=db.exchange(net);runOnUiThread(()->{if(!data.isAttachedToWindow())return;if(text.length()<=4){toast("هنوز مسیر موفقی ثبت نشده");return;}data.setText(text);data.selectAll();data.requestFocus();data.requestRectangleOnScreen(new Rect(0,0,data.getWidth(),dp(50)));});
   }catch(Exception e){runOnUiThread(()->toast("خواندن مسیرها ممکن نشد"));}}).start();
  });
  button("ورود مسیرهای دستگاه دیگر",violet,v->{try{
   String text=data.getText().toString().replace("\r","").trim();int n=Scout.parse(text).size();ds().edit().putString("routes7:"+net,text).apply();toast(n+" سابقه برای این شبکه ثبت شد");
  }catch(Exception e){toast("گزارش WS2 معتبر نیست");}});
  button("حذف مسیرهای واردشده",gray,v->{ds().edit().remove("routes7:"+net).apply();data.setText("");toast("گزارش WS2 پاک شد");});
  button("حذف آمار واردشده",gray,v->{ds().edit().remove("community:"+net).apply();data.setText("");toast("آمار واردشده حذف شد");});
 }
 void scanCard(){
  SharedPreferences p=ds();
  LinearLayout box=new LinearLayout(this);box.setOrientation(1);box.setPadding(dp(12),dp(10),dp(12),dp(12));
  GradientDrawable bg=fill(Color.WHITE);bg.setStroke(dp(1),0xffd8daf6);box.setBackground(bg);put(box,-2);
  tileText(box,"تنظیمات اسکن     ‹",19,violet,true);
  try{
   ScanOrder.Plan plan=preview();
   String region=p.getBoolean("here",false)?"سرور فعلی":p.getString("countries","").isEmpty()?"همهٔ سرورها":p.getString("countries","");
   int proto=p.getInt("proto",0);
   tileText(box,region+"  •  "+(proto==0?"همهٔ پروتکل‌ها":Direct.PROTOCOLS[proto-1])+"  •  "+(p.getString("port","").isEmpty()?"همهٔ پورت‌ها":p.getString("port","")),15,ink,true);
   tileText(box,SCHEMES[p.getInt("scheme54",0)]+"  •  "+PRIORITIES[p.getInt("priority",0)]+"  •  "+Direct.TYPES[p.getInt("tweak",0)],14,gray,true);
   tileText(box,plan.places.size()+" سرور   •   "+String.format(Locale.US,"%,d",plan.size())+" آزمون",15,mint,true).setBackground(fill(0xffe4f8f1));
  }catch(IllegalArgumentException e){tileText(box,e.getMessage(),14,0xff98384b,true);}
  box.setFocusable(true);box.setOnClickListener(v->scanOptions());
  button("شروع اسکن",violet,v->launchScan(false,false,-1));
 }
 void defaults(boolean save,boolean factory){
  SharedPreferences custom=getSharedPreferences("scan_defaults62",0);
  if(save&&!validateScan())return;
  Map<String,?> source=(save?ds():custom).getAll();
  SharedPreferences.Editor edit=(save?custom:ds()).edit();
  for(String key:OPTIONS){
   edit.remove(key);
   Object value=factory?null:source.get(key);
   if(value instanceof String)edit.putString(key,(String)value);
   else if(value instanceof Integer)edit.putInt(key,(Integer)value);
   else if(value instanceof Boolean)edit.putBoolean(key,(Boolean)value);
  }
  if(!save&&!source.containsKey("samples"))edit.putInt("samples",1);
  if(factory)edit.putInt("samples",1);
  if(save)edit.putBoolean("saved",true);
  edit.apply();toast(save?"پیش‌فرض شخصی ذخیره شد":factory?"تنظیمات اولیه اعمال شد":"پیش‌فرض اعمال شد");scanOptions();
 }
 void chooseValues(String title,Collection<String> items,EditText input,boolean port){
  String[] options=items.toArray(new String[0]);boolean[] checked=new boolean[options.length];
  LinkedHashSet<String> picked=new LinkedHashSet<>();
  String old=input.getText().toString().trim();
  if(port)picked.addAll(ScanOrder.ports(old));else for(String v:old.split("[,،;؛]"))if(items.contains(v.trim()))picked.add(v.trim());
  picked.retainAll(items);for(int i=0;i<options.length;i++)checked[i]=picked.contains(options[i]);
  new AlertDialog.Builder(this).setTitle(title).setMultiChoiceItems(options,checked,(d,i,on)->{if(on)picked.add(options[i]);else picked.remove(options[i]);})
   .setNeutralButton("همه",(d,w)->input.setText("")).setNegativeButton("انصراف",null).setPositiveButton("اعمال",(d,w)->input.setText(String.join(", ",picked))).show();
 }
 void scanOptions(){
  page("تنظیمات اسکن");selectTab(0);
  label("تغییرات خودکار ذخیره می‌شوند و روی اسکن جدید اعمال می‌شوند. ادامهٔ صف، مسیرها و ترتیب قبلی را حفظ می‌کند.",14,gray,Color.WHITE,true);
  button("اعمال و بازگشت به اسکن",violet,v->{if(validateScan())directUI();});
  pairButtons("ذخیره به‌عنوان پیش‌فرض",v->defaults(true,false),"بازگشت به پیش‌فرض",v->defaults(false,false));
  label("۱   ترتیب و هدف",18,ink,0,true);
  menu("ترتیب اسکن","scheme54",SCHEMES);menu("اولویت مسیرها","priority",PRIORITIES);
  label("در دور کامل، هر ترکیب روی تمام سرورها بررسی می‌شود. ترتیب تصادفی، مکان‌ها و پورت‌ها را به هم می‌زند.",14,gray,0,true);
  label("پیش‌بینی • ابتدا ۵ مسیر، سپس ۱۵، ۴۰ و ۱۰۰ مسیر با توجه به سابقه و شرایط و بعد ادامهٔ کل صف. مسیر نامشخص یک بار دیگر بررسی می‌شود.",14,ink,Color.WHITE,true);label("سریع و هوشمند ابتدا سابقهٔ همان شبکه را بررسی می‌کنند. در ۵۱۲ آزمون اول، هوشمند اولویت را با نتایج تازه تغییر می‌دهد. کم‌مصرف از نمونهٔ کوچک‌تر استفاده می‌کند. ترتیب‌های قبلی تغییری ندارند.",14,gray,Color.WHITE,true);label("۲   انتخاب مکان",18,ink,0,true);
  CheckBox here=option("فقط سرور فعلی",ds().getBoolean("here",false));
  EditText places=input("کشور، شهر یا نام سرور به انگلیسی","countries");
  TextView countries=button("انتخاب چند کشور یا منطقه",gray,v->{
   Set<String> regions=new TreeSet<>();for(String site:ServerCatalog.read(this))regions.add(site.split(" • ")[0]);
   chooseValues("کشور یا منطقه",regions,places,false);
  });
  places.setVisibility(here.isChecked()?View.GONE:View.VISIBLE);countries.setVisibility(places.getVisibility());
  here.setOnCheckedChangeListener((b,x)->{ds().edit().putBoolean("here",x).apply();places.setVisibility(x?View.GONE:View.VISIBLE);countries.setVisibility(places.getVisibility());});
  label("۳   پروتکل و پورت",18,ink,0,true);
  menu("پروتکل","proto",new String[]{"هر شش پروتکل","WireGuard","IKEv2","UDP","TCP","Stealth","WStunnel"});
  EditText ports=input("پورت‌های دلخواه • 443,80,53","port");
  button("انتخاب پورت‌های سازگار",gray,v->{
   int proto=ds().getInt("proto",0);LinkedHashSet<String> list=new LinkedHashSet<>();
   for(int i=0;i<Direct.PORTS.length;i++)if(proto==0||proto==i+1)Collections.addAll(list,Direct.PORTS[i].split(","));
   chooseValues("پورت‌ها به ترتیب انتخاب",list,ports,true);
  });
  label("مکان یا پورت خالی یعنی همه. برای وارد کردن چند مورد از ویرگول استفاده کنید.",14,gray,0,true);
  label("۴   تنظیمات پیشرفته",18,ink,0,true);
  menu("Protocol Tweaks","tweak",Direct.TYPES);
  button("کانفیگ   •   "+(ds().getString("preset","").isEmpty()?"همه":ds().getString("preset",""))+"   ▾",ink,v->{
   String[] names={"همه","A","B","C","D","E","F","G","H","I","J","K"};
   new AlertDialog.Builder(this).setTitle("Protocol Tweaks").setItems(names,(d,w)->{ds().edit().putString("preset",w==0?"":names[w]).putInt("tweak",w==0?0:4).apply();reloadSettings();}).show();
  });
  menu("Server Routing","routing",Direct.ROUTES);menu("Large TLS","tls",Direct.paddingChoices);
  label("۵   سنجش و بازیابی",18,ink,0,true);
  menu("سنجش ثبات آی‌پی","samples",new String[]{"خاموش","دو اتصال","پنج اتصال"});
  flag("هنگام خروج، تا پنج دقیقه منتظر بازگشت بمان","waitWindow",true);
  firstSuccessCard();recoveryCard();
  label("پایش کیفیت برای تعویض مسیر به سه سنجش ضعیف متوالی نیاز دارد. در حالت توقف روی اولین موفقیت، سنجش تکراری آی‌پی انجام نمی‌شود.",14,gray,0,true);
  button("اعمال و بازگشت به اسکن",violet,v->{if(validateScan())directUI();});
  button("به‌روزرسانی فهرست سرورها",gray,this::refreshCatalog);
  button("بازنشانی به تنظیمات اولیهٔ برنامه",ink,v->new AlertDialog.Builder(this).setMessage("همهٔ سرورها و تنظیمات اولیه اعمال شوند؟ پیش‌فرض شخصی و نتایج محفوظ می‌مانند.").setNegativeButton("انصراف",null).setPositiveButton("بازنشانی",(d,w)->defaults(false,true)).show());
 }
 void reloadSettings(){int pos=root.getScrollY();scanOptions();root.post(()->root.scrollTo(0,pos));}
 void queuePage(){page("مدیریت صف");label("اسکن کامل جدید شامل "+ServerCatalog.read(this).length+" سرور است. ساخت صف نتایج قبلی را جایگزین می‌کند. موارد صف، برنامهٔ آزمون هستند و به معنی موفقیت نیستند.",14,gray,Color.WHITE,true);
 button("نمایش لوکیشن‌ها، پورت‌ها و تنظیمات صف",gray,v->{
 try{org.json.JSONObject o=new org.json.JSONObject(ds().getString("plan","{}"));
 int n=o.getJSONArray("places").length(),rounds=o.getJSONArray("modes").length()*o.getJSONArray("variants").length();StringBuilder b=new StringBuilder(n+" لوکیشن • "+rounds+" ترکیب\n"+(n*rounds)+" آزمون برنامه‌ریزی‌شده\n");if(!o.has("catalog54"))b.append("صف نسخهٔ قبلی • برای فهرست جدید اسکن تازه بسازید.\n");for(String key:new String[]{"places","modes","variants"}){org.json.JSONArray a=o.getJSONArray(key);b.append("\n").append(key.equals("places")?"لوکیشن‌ها":key.equals("modes")?"پروتکل و پورت":"کانفیگ، مسیریابی و TLS").append(" (").append(a.length()).append(")\n");for(int k=0;k<a.length();k++)b.append(Direct.display(a.getString(k))).append("\n");}
 new AlertDialog.Builder(this).setTitle("آخرین صف ذخیره‌شده").setMessage(b.toString()).setPositiveButton("بستن",null).show();}catch(Exception x){toast("ابتدا فهرست را بخوانید");}});
 button("ساخت صف جدید بدون شروع آزمون",ink,v->launchScan(false,true,-1));
 button("پاک کردن صف و نتایج",gray,v->new AlertDialog.Builder(this).setMessage("سوابق اسکن مستقیم حذف شوند؟").setNegativeButton("انصراف",null).setPositiveButton("حذف",(d,w)->{if(Direct.working){toast("اول توقف را بزنید");return;}Direct.clear(this);directUI();}).show());
 } void guidePage(){page("راهنما و دسترسی‌ها");button("دسترس‌پذیری",violet,v->accessPage());button("تغییرات این نسخه",ink,v->changes(false));button("آموزش اسکن و مدیریت کلید",gray,v->intro());button("راهنمای دسترسی اعلان",gray,v->help());
 label("اعلان WindSmart را باز کنید و آن را گسترش دهید تا مسیر، پورت، تنظیم و تعداد موفق‌ها را ببینید. برای توقف، اعلان را گسترش دهید و «توقف اسکن» را بزنید. پس از بررسی، نوار اعلان را ببندید.",14,ink,Color.WHITE,true);button("تنظیمات اعلان زنده",gray,v->{try{startActivity(new Intent(android.provider.Settings.ACTION_APP_NOTIFICATION_SETTINGS).putExtra(android.provider.Settings.EXTRA_APP_PACKAGE,getPackageName()));}catch(Exception x){toast("اعلان WindSmart را از تنظیمات گوشی فعال کنید");}});
 label("از اعلان، «فقط موفق» یا «فیلتر» را بزنید. مثلاً Athens UDP یا 443 را بفرستید. برای حذف جستجو * بفرستید. سه نتیجهٔ اخیر مطابق فیلتر نمایش داده می‌شوند. فیلتر صف آزمون را تغییر نمی‌دهد.",14,ink,Color.WHITE,true);
 label("اگر پیام Switch to Auto ظاهر شد، تأیید یا لغو نکنید. اگر پیام مانع ادامه شد، بعد از برگشت به صفحهٔ اصلی Windscribe، ادامهٔ اسکن را بزنید.",15,ink,Color.WHITE,true);}
 volatile long rowsGeneration8;void directRows(int offset){final long generation8=++rowsGeneration8;
 header();selectTab(1);label("نتایج آزمون‌ها",22,ink,0,true);resultsPage=true;directPage=true;directBanner=label("",15,ink,Color.WHITE,true);stats();
 pairButtons("همهٔ مسیرها",v->quickRows(false),"فقط موفق‌ها",v->quickRows(true));
 menu("اولویت رتبه و بازیابی","priority",PRIORITIES);column.getChildAt(column.getChildCount()-1).setTag("results");final int priority=ds().getInt("priority",0); input("جستجوی شهر، پروتکل، پورت یا تنظیم","filter");option("فقط موفق‌ها",ds().getBoolean("passed",false)).setOnCheckedChangeListener((b,x)->{ds().edit().putBoolean("passed",x).apply();directRows(0);});button("اعمال فیلتر و به‌روزرسانی",violet,v->directRows(0));
 if(!Direct.working&&ds().getInt("success",0)>0)button("اتصال به بهترین نتیجهٔ این فیلتر",mint,v->connectBest(true));String filter=Direct.lower(ds().getString("filter",""));boolean passed=ds().getBoolean("passed",false);
 if(offset>0)button("صفحهٔ قبل",gray,v->directRows(offset-40));
 LinearLayout target=column;TextView loading=label("در حال خواندن…",14,gray,0,true);ArrayList<org.json.JSONObject> rows=new ArrayList<>();
 new Thread(()->{
 try(BufferedReader br=new BufferedReader(new InputStreamReader(new FileInputStream(Direct.results(this)),"UTF-8"))){
 Comparator<org.json.JSONObject> cmp=Comparator.comparingDouble((org.json.JSONObject x)->Live.rank(x,priority)).thenComparingInt(x->x.optInt("index"));PriorityQueue<org.json.JSONObject> pool=new PriorityQueue<>(cmp);String s;while((s=br.readLine())!=null){if(generation8!=rowsGeneration8)return;org.json.JSONObject o=new org.json.JSONObject(s);
 if(!Rank.match(Live.text(o),filter,passed,o.optDouble("score",0)))continue;
 pool.add(o);if(pool.size()>offset+41)pool.poll();}ArrayList<org.json.JSONObject> sorted=new ArrayList<>(pool);sorted.sort(cmp.reversed());if(sorted.size()>offset)rows.addAll(sorted.subList(offset,sorted.size()));}
 catch(FileNotFoundException ignored){}catch(Exception e){runOnUiThread(()->toast("خواندن برخی نتایج ممکن نشد"));}
 runOnUiThread(()->{if(isDestroyed()||isFinishing()||generation8!=rowsGeneration8||column!=target||loading.getParent()!=target)return;loading.setText(rows.isEmpty()?"نتیجه‌ای برای نمایش نیست":"نتایج به ترتیب امتیاز");
 for(int k=0;k<Math.min(40,rows.size());k++){org.json.JSONObject o=rows.get(k);boolean ok=o.optDouble("score")>0;
 LinearLayout parent=column,box=new LinearLayout(this);box.setOrientation(1);box.setPadding(dp(12),dp(12),dp(12),0);
 GradientDrawable surface=fill(Color.WHITE);surface.setStroke(dp(1),ok?0xff95dfbf:0xffe0e4ef);box.setBackground(surface);put(box,-2);column=box;
 label(o.optString("location"),17,ink,0,false).setTypeface(Typeface.DEFAULT_BOLD);
 TextView result=label(o.optString("status")+"   •   "+String.format(Locale.US,"%.1f / 100",Live.rank(o,priority)),15,ok?mint:0xff912e40,ok?0xffdef8ec:0xffffeff2,true);
 String path=o.optString("mode")+"    "+o.optString("selected");
 if(o.optString("selected").isEmpty())path+="  •  "+o.optString("requested");
 label(path,14,gray,0,false);
 String rate=o.optDouble("speed")>0?String.format(Locale.US,"%.2f Mbps",o.optDouble("speed")):"— Mbps";
 String latency=o.optInt("replies")>0?String.format(Locale.US,"%.0f ms",o.optDouble("ms")):"— ms";
 TextView metrics=label(rate+"    •    "+latency+"    •    "+o.optInt("replies")+"/"+o.optInt("probes",3),15,ink,paper,false);metrics.setGravity(Gravity.CENTER);
 int checks=o.optInt("checks"),pct=o.optInt("ip",-1);String details="ثبات آی‌پی   •   "+(pct<0?"اندازه‌گیری نشد":pct+"٪ بدون تغییر   •   "+Math.round(checks*pct/100f)+" از "+checks+" مقایسه");
 if(o.optInt("confidence",-1)>=0)details+="\nکران اطمینان سابقهٔ مسیر  "+o.optInt("confidence")+"٪";if(o.optLong("connectMs")>0)details+=String.format(Locale.US,"\nزمان اتصال  %.2f s",o.optLong("connectMs")/1000.0);
 if(o.optDouble("jitter",-1)>=0)details+=String.format(Locale.US,"\nنوسان پاسخ وب  %.0f ms",o.optDouble("jitter"));
 if(o.optInt("distinct")>0){details+="\n"+(checks+1)+" اتصال • "+o.optInt("distinct")+" آی‌پی متفاوت • "+(checks<4?"نمونهٔ محدود":"بررسی کوتاه‌مدت");if(o.optLong("ipChange")>0)details+="\nآخرین تغییر مشاهده‌شده "+android.text.format.DateFormat.format("HH:mm:ss",o.optLong("ipChange"));}if(ok)details+="\nعدم پاسخ وب "+Math.round(100-100.0*o.optInt("replies")/Math.max(1,o.optInt("probes",5)))+"٪";
 if(o.has("elapsedMs"))details+=String.format(Locale.US,"\nزمان آزمون   •   %.1f ثانیه",o.optLong("elapsedMs")/1000.0);
 if(!o.optString("actual").isEmpty())details+="\nاتصال گزارش‌شده   •   "+o.optString("actual");
 label(details,14,gray,0,true);
 if(ok)button("اتصال به این مسیر",mint,v->launchScan(true,false,o.optInt("index")));
 column=parent;}
 if(rows.size()>40)button("صفحهٔ بعد",ink,v->directRows(offset+40));});}).start();}
 
}


