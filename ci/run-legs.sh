#!/usr/bin/env bash
# usage: run-legs.sh <apk> <results-dir>. A failing leg must never stop the others, so there is no `set -e`.
set -u -o pipefail

apk="${1:?usage: run-legs.sh <apk> <results-dir>}"
results="${2:?usage: run-legs.sh <apk> <results-dir>}"
package=com.example.scrolloffsetrepro
mkdir -p "$results"

adb logcat -G 16M
adb shell getprop ro.build.fingerprint | tr -d '\r' > "$results/fingerprint.txt"
timeout 300 adb install -r "$apk" > "$results/install.txt" 2>&1 || { sleep 10; timeout 300 adb install -r "$apk" > "$results/install.txt" 2>&1; }
cat "$results/install.txt"

# The first launch after emulator boot can restart the activity, which would run a leg twice. One unasserted launch absorbs that.
adb logcat -c
adb shell am force-stop "$package"
timeout 60 adb shell am start -W -n "$package/com.example.scrolloffsetrepro.MainActivity" --es leg warmup > "$results/warmup.am-start.txt" 2>&1
waited=0
while [ "$waited" -lt 120 ]; do
    adb logcat -d -s C29:I | tr -d '\r' | grep -Eq "DONE leg=warmup[[:space:]]*\$" && break
    sleep 2
    waited=$((waited + 2))
done
adb logcat -d -s C29:I > "$results/warmup.log"
adb shell am force-stop "$package"
sleep 5

for leg in $(python3 -I -c 'import json; print(" ".join(json.load(open("ci/expected.json"))))'); do
    adb logcat -c
    adb logcat -b crash -c
    adb shell am force-stop "$package"
    timeout 60 adb shell am start -W -n "$package/com.example.scrolloffsetrepro.MainActivity" --es leg "$leg" > "$results/$leg.am-start.txt" 2>&1

    waited=0
    while [ "$waited" -lt 120 ]; do
        adb logcat -d -s C29:I | tr -d '\r' | grep -Eq "DONE leg=$leg[[:space:]]*\$" && break
        if [ -z "$(adb shell pidof "$package" | tr -d '\r')" ] && [ "$waited" -gt 15 ]; then
            echo "Process gone without DONE for $leg: it crashed."
            break
        fi
        sleep 2
        waited=$((waited + 2))
    done

    adb logcat -d -s C29:I > "$results/$leg.log"
    adb logcat -d > "$results/$leg.logcat-full.txt"
    adb logcat -d -b crash > "$results/$leg.crash.txt"
    echo "--- $leg"
    cat "$results/$leg.log"
done
adb shell am force-stop "$package"
