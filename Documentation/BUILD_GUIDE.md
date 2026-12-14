# Build
Install Unity 6000.0.62f1 with Android Build Support, SDK, NDK and OpenJDK. From the root use `Unity -batchmode -quit -projectPath "$PWD" -executeMethod TaxiProject.Generate` for scene generation. The generated folder is disposable. Keep custom content elsewhere.

Actions uses UNITY_LICENSE, UNITY_EMAIL and UNITY_PASSWORD. Run Android manually and download Taxi-APK from the run. The default APK is a development build. For a release bundle select AAB and provide ANDROID_KEYSTORE_BASE64, ANDROID_KEYSTORE_PASS, ANDROID_KEYALIAS_NAME, ANDROID_KEYALIAS_PASS in repository secrets. AAB fails closed without signing. Increase the version code above every previous upload. Check target SDK, signing certificate, Play pre-launch report and physical devices before publication.
