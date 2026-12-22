# FleMot Android app

> **This app does not work with the current backend.** It was built for the old API, which was removed.
> Changing the URL is not enough: the app calls `/auth/register`, and this endpoint no longer exists.
> The code must first be changed to use `/api/v1` (see [docs/api-v1.md](../../docs/api-v1.md)).

The app is written in React Native and its interface is in French. Android is the only target. iOS does not work yet, because its Firebase and Google Sign-In configuration is incomplete.

The steps below build and start the app. Sign-up, sign-in and search fail until the code uses `/api/v1`.

## Prerequisites

- Node.js 20.19.4 or newer, and npm.
- Android Studio, a compatible JDK, and an emulator or a device with USB debugging. Configure `JAVA_HOME`, `ANDROID_HOME` and the platform tools.
- Android SDK and Build Tools 36, and NDK `27.1.12297006`. The minimum device API is 24.
- A Firebase project.

## Configure Firebase

1. Enable **Email/Password** in the Authentication settings of your Firebase project. Enable **Google** to use Google sign-in.
2. Register the Android app as `com.flemot.ia`, as in `android/app/build.gradle`.
3. Put your Android client configuration in `android/app/google-services.json`.
4. For Google sign-in, register the fingerprints of your signing certificate. Then replace `webClientId` in `index.js` with your **Web OAuth client ID**.

The backend must use the same Firebase project ID.

## API address

The address is written in three files:

- `src/services/api.ts`
- `src/screens/LoginScreen.tsx`
- `src/screens/SignUpScreen.tsx`

They point to an old tunnel and to paths under `/api`. The new paths are under `/api/v1`.
From an Android Studio emulator, the backend on your machine is at `http://10.0.2.2:5081`.

## Start the app

From this folder, install the packages and start Metro:

```sh
npm ci
npm start
```

In a second terminal, in the same folder, with an emulator running or a device connected:

```sh
npm run android
```

Metro uses port 8081. For a USB device, `adb reverse tcp:8081 tcp:8081` gives access to it.

## Checks

```sh
npm test -- --runInBand
npm run lint
npx --no-install tsc --noEmit
```

The tests check that the app renders and how sign-in failures are handled.

## Known problems

- Token refresh uses the Web Firebase SDK, but sign-in uses the native SDK. Both must use the native SDK.
- Saved words are cached on the device, but changes made offline are not sent later.
- The subscription screen is a placeholder.
