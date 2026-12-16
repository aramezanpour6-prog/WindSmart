<p align="center"><img src="docs/logo.png" width="100" alt="WindSmart"></p>
<h1 align="center">WindSmart</h1>
<p align="center"><strong>مسیر مناسب هر اینترنت را پیدا کنید و برای دفعهٔ بعد نگه دارید.</strong><br>
Find a working Windscribe route and save it for the network you use.</p>

<p align="center">
<a href="https://github.com/aramezanpour6-prog/WindSmart/releases/latest/download/WindSmart-Windows.exe"><img width="218" src="docs/Windows.svg" alt="Download Windows EXE"></a> &nbsp;
<a href="https://github.com/aramezanpour6-prog/WindSmart/releases/latest/download/WindSmart-Android.apk"><img width="218" src="docs/Android.svg" alt="Download Android APK"></a>
</p>
<p align="center"><a href="#fa">راهنمای فارسی</a> · <a href="#en">English guide</a> · <a href="https://github.com/aramezanpour6-prog/WindSmart/releases">Releases &amp; SHA-256</a> · <a href="https://github.com/aramezanpour6-prog/WindSmart/issues">گزارش مشکل / Issues</a></p>

<p align="center"><b>Windows 9.0 · Android 8.0</b>　<a href="CHANGELOG.md">تغییرات کامل · Full changelog</a>　<a href="https://github.com/aramezanpour6-prog/WindSmart/releases/latest/download/SHA256.txt">SHA-256</a></p>

### Ultra · انتخاب ترتیب اسکن
در تنظیمات اسکن، ترتیب دلخواه را انتخاب و ذخیره کنید. برای استفاده از Ultra اسکن تازه بسازید. ادامهٔ صف، ترتیب قبلی را نگه می‌دارد. برای مقایسهٔ حالت‌ها به «عملکرد موتور اسکن» بروید.

Choose Ultra in Scan settings, save, then start a new scan. Resume retains the saved strategy. Compare results under عملکرد موتور اسکن (Engine performance). Saved network summaries are optional and unencrypted. Keep WS1 and WS2 exports private.

<table><tr><td width="50%"><img src="settings90.png" alt="Windows 9 scan settings"></td><td><img src="picker90.png" alt="Windows 9 strategy picker"></td></tr></table>

<img src="docs/dashboard.png" alt="Windows dashboard with illustrative measurements" width="100%">

<table><tr><td width="74%" align="center"><img src="docs/networks.png" alt="My Networks on Windows"><br><b>شبکه‌های من · My Networks</b><br>Windows 7.1 · Sample data / داده‌های نمونه</td><td align="center"><img src="docs/android.jpg" alt="Android protocol list from an earlier version"><br>Android · Earlier build<br>فهرست پروتکل‌ها در نسخهٔ قبلی</td></tr></table>

<a id="fa"></a>
<div dir="rtl">

## راهنمای فارسی

وینداسمارت ابزار مستقلی با رابط فارسی برای کنترل برنامهٔ رسمی Windscribe است. روی اینترنت خانه و اینترنت سیم‌کارت ممکن است دو مسیر کاملاً متفاوت جواب بدهند. برای هرکدام یک نام انتخاب کنید تا دفعهٔ بعد مستقیماً از «شبکه‌های من» به مسیر موفق برگردید.

**پیش از اسکن** بازی و دانلود حساس را متوقف کنید. برنامه اتصال و تنظیمات را تغییر می‌دهد. بین آزمون‌ها ممکن است ترافیک خارج از VPN عبور کند. توقف اسکن الزاماً اتصال قبلی را برنمی‌گرداند. برای شروع سریع، ابتدا یک کشور و چند پورت را امتحان کنید.

### چه چیزهایی را می‌توان سنجید؟

- فهرست همراه برنامه شامل ۱۹۹ سرور و ۳۶ ترکیب پورت و پروتکل است. دسترسی واقعی به حساب، شبکه و نسخهٔ Windscribe بستگی دارد.
- پروتکل‌ها شامل WireGuard، IKEv2، UDP، TCP، Stealth و WStunnel هستند. تنظیمات ضدسانسور A تا K را فقط در حالت‌های پشتیبانی‌شده بررسی کنید.
- نتایج زنده شامل کشور، شهر، نام سرور، پورت، پروتکل، وضعیت آزمون، سرعت، زمان پاسخ و امتیاز هستند. با فیلتر «فقط موفق‌ها» مسیرهای قابل استفاده را جدا کنید.
- اولویت متعادل، سرعت، پایداری یا ثبات آی‌پی را انتخاب کنید و «اتصال به بهترین مسیر» را بزنید. بازیابی پس از قطعی و تعویض هنگام افت مداوم کیفیت دو گزینهٔ جدا هستند.

### ویندوز ۱۰ و ۱۱

۱. فایل EXE را از دکمهٔ بالای همین صفحه بگیرید. برنامهٔ رسمی دسکتاپ را اجرا کنید، وارد حساب شوید و یک بار اتصال دستی را امتحان کنید. WindSmart را باز کنید و «بررسی ارتباط» را بزنید.

۲. کشورها، اولویت و «تنظیمات اسکن» را تنظیم کنید. برای آزمون A تا K صفحهٔ Anti-Censorship را باز نگه دارید و Protocol Tweaks را روی Enabled بگذارید. برای حفظ اولین اتصال موفق، گزینهٔ توقف روی اولین موفقیت را فعال کنید.

۳. «شروع اسکن» را بزنید، نام اینترنت را بررسی کنید و هشدار را بخوانید. در ویندوز با تأیید اسکن، اگر سقف کلیدهای WireGuard پر باشد، قدیمی‌ترین کلید حساب ممکن است خودکار حذف و دستگاه دیگری قطع شود. اگر پیام Switch to Auto ظاهر شد، هنگام اسکن آن را تأیید یا لغو نکنید.

۴. پس از توقف، «ادامهٔ اسکن» صف قبلی را حفظ می‌کند. اسکن تازه جای صف و جدول قبلی را می‌گیرد. در «شبکه‌های من» یک شبکه را انتخاب کنید، نام شهر یا پورت را جست‌وجو کنید و مسیرها را بر اساس تازگی، سرعت یا تأخیر مرتب کنید.

### اندروید ۸ و بالاتر

۱. APK را از همین مخزن دریافت کنید. در صورت نیاز فقط برای منبع نصب مورد اعتماد، نصب برنامه‌های ناشناس را مجاز کنید. زبان Windscribe را انگلیسی کنید و یک بار دستی وصل شوید.

۲. از نوار پایین، «دسترسی» و سپس «باز کردن دسترس‌پذیری گوشی» را بزنید. اگر سرویس روشن‌ است اما متصل نشده، آن را خاموش و دوباره روشن کنید و «بررسی دوبارهٔ سرویس» را بزنید. در بخش برنامه‌های نصب‌شده، سرویس WindSmart را روشن کنید. این مجوز برای خواندن صفحه و انتخاب گزینه‌های Windscribe است. اگر Android دسترسی را محدود کرد، فقط پس از بررسی منبع نصب، در اطلاعات برنامه از منوی سه‌نقطه «اجازهٔ تنظیمات محدودشده» را انتخاب کنید. نام گزینه‌ها ممکن است متفاوت باشد.

۳. در تنظیمات گوشی ← برنامه‌ها ← WindSmart ← اعلان‌ها، نمایش اعلان را فعال کنید تا پیشرفت و دکمهٔ توقف را ببینید. خواندن اعلان‌ها برای اسکن مستقیم ضروری نیست.

۴. نوع ترتیب را انتخاب کنید. حالت پیشنهادی در اسکن کامل با WireGuard روی ۸۰ و ۵۳ شروع می‌شود. حالت تصادفی ترتیب را به هم می‌زند. در «دور کامل» یک ترکیب ثابت روی همهٔ مکان‌ها امتحان می‌شود. کارت «تنظیمات اسکن» را باز کنید. فیلترها، اولویت و ترتیب را مشخص کنید و «شروع اسکن» را بزنید. برای همهٔ سرورها فیلتر مکان را خالی و «فقط سرور فعلی» را خاموش کنید. می‌توانید تنظیمات را به‌عنوان پیش‌فرض ذخیره و دوباره بازیابی کنید.

۵. نام شبکه را بررسی کنید. اجازهٔ حذف قدیمی‌ترین کلید اختیاری است و پیش‌فرض خاموش است. هر دو برنامه را باز نگه دارید، Windscribe را در پیش‌زمینه بگذارید و گوشی را قفل نکنید. اسکن کامل می‌تواند ساعت‌ها یا بیشتر طول بکشد.

### شبکه‌های من و معنی نتایج

در هر اجرا یک نام برای شبکه ثبت می‌شود. در هات‌اسپات نام پیشنهادی را بررسی کنید. اگر اینترنت عوض شد، اسکن را متوقف و با نام جدید ادامه دهید. «اتصال» مسیر را نگه می‌دارد. «تست مجدد» پس از سنجش قطع می‌کند. «حذف» فقط همان مسیر ذخیره‌شده را حذف می‌کند و گزارش اسکن باقی می‌ماند.

سرعت از دانلود کوتاه تخمین زده می‌شود. زمان پاسخ وب کمتر بهتر است. ۵ از ۵ یعنی هر پنج درخواست پاسخ گرفته‌اند. درصد بالاتر تکرار آی‌پی یعنی آی‌پی در نمونه‌های ثبت‌شده بیشتر تکرار شده است. این عدد تضمین آی‌پی ثابت نیست. برای مقایسه به بیش از یک نمونه نیاز است.

</div>

---

<a id="en"></a>

## English guide

WindSmart is an independent, Persian-language companion for the official Windscribe client. It tests routes on your connection and saves successful combinations under an editable network name. It is not affiliated with Windscribe.

> **Before scanning:** Pause sensitive downloads and games. Scans change VPN settings and connections. Traffic may leave the tunnel between attempts. Stopping does not guarantee restoration of the previous connection. Start with a small selection before running a full scan.

### Features

- The bundled catalogue contains 199 server locations and 36 protocol/port pairs across WireGuard, IKEv2, UDP, TCP, Stealth and WStunnel. Availability varies by account, network and client version. Test A–K protocol tweaks where supported.
- Follow live status, location, protocol, port, speed, response time and score. Filter successful routes and choose balanced, speed, stability or IP consistency ranking.
- Connect to the best measured route, resume a saved queue or stop on the first success. Recovery after a confirmed outage and switching after sustained quality loss are separate options.
- **My Networks / شبکه‌های من** keeps successful routes locally. Check the suggested name on hotspots. Stop and resume with a new name if you change networks. Connect keeps the route active. Retest disconnects after measuring. Deleting a saved route leaves the scan log intact.

### Windows 10 / 11

1. Download the EXE above. Open the official desktop app, sign in, connect manually once and leave it running. Start WindSmart and select **بررسی ارتباط** (Check connection).
2. Choose countries, ranking and **تنظیمات اسکن** (Scan settings). For A–K tests, leave Anti-Censorship open with Protocol Tweaks set to Enabled. Enable stop on first success if you want to keep the first working connection.
3. Select **شروع اسکن** (Start), verify the network name and read the warning. Confirming a Windows scan may allow automatic deletion of the oldest WireGuard key at the account limit, potentially disconnecting another device. Leave the Switch to Auto prompt untouched during scanning.
4. Use **ادامهٔ اسکن** to resume. A fresh scan replaces the previous queue and table. Open My Networks to search by city, protocol or port and sort by newest, fastest or lowest latency.

### Android 8+

1. Download the APK above. If prompted, allow installation only from a trusted source. Set Windscribe to English and connect manually once.
2. In WindSmart for Android, select دسترسی (Access) in the bottom bar and open system Accessibility settings. If enabled but disconnected, toggle the WindSmart service off and on, then recheck its status. Under Installed apps or Services, enable WindSmart so it can read and operate the Windscribe interface. If restricted, verify the APK source first, then look under App info → ⋮ → Allow restricted settings. Menu labels vary by device.
3. Enable notifications in Settings → Apps → WindSmart → Notifications for progress and Stop. Notification reading is optional for direct scanning.
4. Choose suggested order (WireGuard 80 and 53 first on full scans), shuffled order or fixed rounds across locations. Open **تنظیمات اسکن** (Scan settings) to choose locations, compatible ports and defaults. Leave the location blank and current-only off for all servers. **شروع اسکن** (Start scan) starts a new queue with the displayed filters. Resume preserves the previous selection and order.
5. Verify the network name. Oldest-key deletion is opt-in and off by default. Keep both apps open, Windscribe in front and the phone unlocked. A full scan can take many hours or longer. UI automation depends on the Windscribe layout.

### Measurements and privacy

Speed is an estimate from a short download. Lower web response time is better. 5/5 means all five probes replied. Higher IP repetition indicates more consistency in observed samples, not a guaranteed static address. Multiple samples are needed. Results and network names are stored locally. Cloudflare sees the exit address during speed tests. Redact IPs, network names and keys before sharing logs.

<details>
<summary><strong>Build from source and run queue tests</strong></summary>

**Windows** — Run Windows/build.ps1 with Windows PowerShell and .NET Framework 4.8 installed.

**Android** — Open Android in Android Studio with SDK 35, Gradle 8.7 and JDK 17. Build the app module. Signing keys are excluded. Third-party notices are in Android/app/src/main/assets/licenses.

**Queue test** — From the repository root with JDK 17

    javac -encoding UTF-8 -d build Android/app/src/main/java/ScanOrder.java tests/Audit54.java
    java -cp build app.windsmart.monitor.Audit54 tests/sites66.txt

</details>


