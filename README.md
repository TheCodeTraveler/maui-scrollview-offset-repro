# maui-scrollview-offset-repro

When a `ScrollView` gets a new handler and platform view, `ScrollView.ScrollX` and `ScrollY` keep the old platform view's offsets. On Android the new view sits at 0, so `ScrollY` reports a position the view is not at, and no `Scrolled` event corrects it.

CI: [run 47292477229](https://github.com/TheCodeTraveler/maui-scrollview-offset-repro/actions/runs/47292477229)
Upstream issue: [dotnet/maui#41294](https://github.com/dotnet/maui/issues/41294)

## Repro

CI is the reference run (an Android emulator is needed). Locally, with an emulator or device attached, install the `maui-android` workload first (with `sudo` on a system-wide macOS install). `run-legs.sh` needs `timeout` (`brew install coreutils` on macOS). On Apple Silicon use `rid=android-arm64`.

```sh
rid=android-x64
dotnet build ScrollOffsetRepro.csproj -c Release -r "$rid" -p:EmbedAssembliesIntoApk=true &&
bash ci/run-legs.sh bin/Release/net11.0-android/"$rid"/*-Signed.apk results &&
python3 ci/assert-results.py ci/expected.json results local "$(adb shell getprop ro.build.version.sdk | tr -d '\r')"
```

## Observed vs expected

| | `ScrollY` | native offset |
|---|---|---|
| Before the new handler | 500 | 500 |
| After, observed | 500 | 0 |
| After, expected | equals the native offset (0 / 0, or 500 / 500 if MAUI restores the position) | same |

## Versions

.NET SDK 11.0.100 (`global.json`), `Microsoft.Maui.Controls` 11.0.10, `net11.0-android`, Release with the default CoreCLR runtime, emulator API 28 and 36 (x86_64, google_apis). The app logs the exact Controls version and API level, and CI fails a leg when they differ. The build job's summary lists `dotnet --version` and `dotnet workload list`, and each repro job's summary shows the emulator fingerprint.

## Legs

Each leg launches the same app with `--es leg <name>`. The app scrolls a `ScrollView` to 500 (checking `ScrollY` and the native offset both read 500), fires the trigger, then compares `ScrollY` with the native offset and logs `C29 leg=<name> ... RESULT=STALE|SYNCED|OTHER`. STALE means `ScrollY` still reads 500 while the native offset differs; OTHER is any other mismatch. Anything unexpected (handler not replaced when it should be, initial scroll failed, exception) logs `RESULT=INVALID`.

| Leg | Trigger | Expected |
|---|---|---|
| `bug-repush` | `Navigation.PushAsync(page)`, scroll, `PopAsync()` (the pop disconnects the handlers), then `PushAsync` of the same page instance | STALE |
| `bug-window-page` | `Window.Page = new ContentPage()`, wait until the `ScrollView` handler is disconnected, then `Window.Page = shell` again | STALE |
| `bug-disconnect` | Remove the `ScrollView` from its page, `scroll.DisconnectHandlers()` on the subtree, then re-add the `ScrollView` to its page | STALE |
| `control-reattach` | Remove and re-add the `ScrollView` without disconnecting: the handler is kept | SYNCED |
| `fix-repush` | `bug-repush` plus `((IScrollView)scroll).VerticalOffset = 0` | SYNCED |
| `fix-window-page` | `bug-window-page` plus the same line | SYNCED |
| `fix-disconnect` | `bug-disconnect` plus the same line | SYNCED |

The workflow is green only when every bug leg is STALE and every control and fix leg is SYNCED. A missing result line (app did not run or crashed) fails its leg. The job summary lists expected vs observed per leg, and the logs are uploaded as artifacts.

The fix legs are a user-code workaround and nearly tautological: they only show that writing the offset back resyncs the two values. Only Android is covered and only `ScrollY` is measured; `ScrollX` takes the same path by source (`ScrollViewHandler.Android.cs:118`). Not verified on iOS or Windows.

## Root cause

[`ScrollViewHandler.Android.cs`](https://github.com/dotnet/maui/blob/5e4acac29f253a7e969c2bf0f6479eb110783be2/src/Core/src/Handlers/ScrollView/ScrollViewHandler.Android.cs#L90-L120) (11.0.10) writes the virtual view's offsets only in the `ScrollChange` callback. A new `MauiScrollView` starts at 0 and raises no scroll change, and `ScrollView.OnHandlerChangedCore` does not sync offsets. The iOS and Windows `ConnectHandler` do not sync either (iOS republishes offsets later, on `Scrolled` and inset changes).

## Recommended fix

After a handler connects to a new platform view, publish that view's offsets to the virtual view (Android: `FromPixels(platformView.HorizontalScrollOffset)` and `FromPixels(platformView.ScrollY)`, because the horizontal offset lives in the inner `MauiHorizontalScrollView`; iOS already has `PublishScrollOffsets`), or reset them quietly in `ScrollView.OnHandlerChangedCore` through `IScrollOffsetReceiver.UpdateScrollOffsets`. Alternatively, apply the stored offsets to the new view, which would keep the position across a re-push or a new `Window.Page` (a behavior change, the team's call).
