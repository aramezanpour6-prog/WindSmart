# WindSmart

Persian-language companion for the official Windscribe apps. Independent project. No Windscribe credentials are required by WindSmart.

## Windows 7.0 (Windows 10/11)
Run Windows/build.ps1 with Windows PowerShell and .NET Framework 4.8 installed. Start the signed-in Windscribe desktop client first. New scans use the 6.8 sequence. Resuming preserves the saved queue order.

## Android 5.4 (API 26+)
Open Android in Android Studio with SDK 35, Gradle 8.7 and Java 17. Build the app module. Signing keys are private and are not part of this repository. Third-party notices are under Android/app/src/main/assets/licenses.

Set Windscribe to English and connect once manually. Direct scanning needs user-enabled Accessibility to read and operate Windscribe on screen. Keep it visible and unlocked. Enable notifications for live progress and Stop. UI automation depends on Windscribe version and layout. New full scans use the available catalogue. Choose suggested, shuffled or fixed rounds before starting. Resume keeps the previous order.

## Privacy and limits
Scanning changes VPN settings, interrupts connectivity and can send traffic outside the VPN between tests. Read the key deletion warning before confirming. Network names, successful routes and results are local. Verify the editable network name for hotspots and mixed connections. Each scan uses one name. To change networks, stop and resume under the new name. Removing a saved route does not erase the scan log. Speed probes contact Cloudflare. No guarantee of a static IP or successful connection.

## Queue test
From the repository root run with JDK 17

    javac -encoding UTF-8 -d build Android/app/src/main/java/ScanOrder.java tests/Audit54.java
    java -cp build app.windsmart.monitor.Audit54
