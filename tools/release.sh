#!/bin/bash
# Build every platform and pack the downloads. Publishing stays a separate, deliberate step.
#   tools/release.sh <version>       writes dist/while-youre-up-there-<version>-{mac,windows,linux}.zip, -android.apk and -ios-unsigned.ipa, dist/SHA256SUMS.txt and dist/pages (the website with the game in play/)
#   PLATFORMS="Web Mac" tools/release.sh <version>     builds only those again and packs everything that has been built
#   PLATFORMS=none tools/release.sh <version>          only packs, for instance after a change to the website
# Run it on a Mac: the web sounds are packed with afconvert, the Mac app is signed with codesign, the iPhone app is made by Xcode.
# The version must be the one in Editor/Setup.cs. Versions and file sizes on the website and in the README are filled in here.
set -euo pipefail
ROOT="$(cd "$(dirname "$0")/.." && pwd)"; V="${1:?usage: tools/release.sh <version>}"; DIST="$ROOT/dist"; mkdir -p "$DIST"; B="$ROOT/build/out"; N="while-youre-up-there"; T="While You're Up There"; export WYUT_OUT="$B"
grep -q "Version = \"$V\"" "$ROOT/game/Assets/Editor/Setup.cs" || { echo "The game says it is another version: change Version in Editor/Setup.cs to $V first."; exit 1; }
IFS=. read -r A1 A2 A3 <<< "$V"; CODE=$((A1 * 10000 + A2 * 100 + A3)); S_="$ROOT/game/ProjectSettings/ProjectSettings.asset"
grep -q "bundleVersion: $V\$" "$S_" && grep -q "AndroidBundleVersionCode: $CODE\$" "$S_" && grep -q "iPhone: $CODE\$" "$S_" || { echo "ProjectSettings.asset has another version: it needs bundleVersion $V and build number $CODE (Android and iPhone)."; exit 1; }
[ ! -d "$ROOT/build/out/mac/While You're Up There.app" ] || [ "${PLATFORMS:-all}" != none ] || [ "$(defaults read "$ROOT/build/out/mac/While You're Up There.app/Contents/Info.plist" CFBundleShortVersionString)" = "$V" ] || { echo "What is in build/out is another version: build it again."; exit 1; }
make() { PROJ="$("$ROOT/tools/twin.sh" "$1")" LOG="$ROOT/build/logs/$2.log" "$ROOT/tools/unity.sh" "Build.$2" -buildTarget "$3"; }
for P in ${PLATFORMS:-Web Mac Windows Linux Android iOS}; do case "$P" in none) ;; Android) "$ROOT/tools/android.sh";; iOS) "$ROOT/tools/ios.sh";; Web) make web Web WebGL;; Mac) make desk Mac OSXUniversal;; Windows) make desk Windows Win64;; Linux) make desk Linux Linux64;; esac; done

readme() {
  echo "WHILE YOU'RE UP THERE $V for $1"; echo; echo "$2"; echo
  cat <<'TXT'
Keyboard with a mouse or a trackpad, or an Xbox controller. Left mouse button is your left hand,
right mouse button is your right hand: hold them to hold on. On a trackpad nothing has to be held
down: one click shuts or opens both hands, and Z and X do one hand each. Look around to swing the
ladder, E and Q make it longer and shorter, W climbs. The game shows every other button as you need
it. It saves exactly where you are, all the time, on this computer. That includes halfway through a
fall.

Free and open source (MIT, see LICENSE.txt). The typefaces have their own free licences,
see FONT-LICENSES.txt. Website and source code: https://github.com/nearbycoder/while-youre-up-there
TXT
}
# The same folder for everybody: the game, how to start it, the licences. Debug symbols are for us, not for players.
stage() {
  S="$DIST/stage/$1/$T"; mkdir -p "$S"; rsync -a --delete --exclude '*DoNotShip*' --exclude '*BackUpThisFolder*' --exclude '.DS_Store' "$B/$1/" "$S/"; cp "$ROOT/LICENSE" "$S/LICENSE.txt"
  for f in "$ROOT"/game/Assets/Fonts/*{OFL,LICENSE}.txt; do cat "$f"; printf '\n\n'; done > "$S/FONT-LICENSES.txt"; readme "$2" "$3" > "$S/README.txt"; python3 "$ROOT/tools/scrub.py" "$S" "$HOME/"; [ "$1" != windows ] || perl -pi -e 's/\n/\r\n/' "$S"/*.txt
}
done_zip() { mv -f "$DIST/$1.new" "$DIST/$1"; ls -la "$DIST/$1" | awk '{printf "%.0f MB  %s\n", $5/1e6, $9}'; }

if [ -d "$B/mac/$T.app" ]; then
  stage mac "Mac (Apple silicon, M1 or newer)" "Drag While You're Up There into your Applications folder and open it.

The first time, macOS says that Apple could not verify the app. That is because this free game has
no paid Apple certificate. To open it all the same, on macOS 15 or newer:
  1. Open While You're Up There once and click Done.
  2. Open System Settings, Privacy & Security, and scroll down to Security.
  3. Next to the line about While You're Up There, click Open Anyway, then confirm with your password.
On macOS 14 or older: hold Control, click the app, choose Open, then Open again.
You only have to do this once. If you would rather use Terminal, this one line does the same:
  xattr -dr com.apple.quarantine \"/Applications/While You're Up There.app\""
  # An app whose seal is broken is called 'damaged' and cannot be allowed at all, so it is sealed again after packing up (without a certificate) and checked.
  xattr -cr "$S/$T.app"; codesign --force --deep --sign - "$S/$T.app" 2>/dev/null; codesign --verify --deep --strict "$S/$T.app"
  (cd "$DIST/stage/mac" && rm -f "$DIST/$N-$V-mac.zip.new" && zip -qry -X "$DIST/$N-$V-mac.zip.new" "$T"); done_zip "$N-$V-mac.zip"
fi
if [ -d "$B/windows" ]; then
  stage windows "Windows 10 or 11 (64-bit)" "Unpack the whole zip first (right-click it, Extract All), then start WhileYoureUpThere.exe in the folder.

Windows may show a blue box, 'Windows protected your PC', because this free game has no paid
certificate. Click More info, then Run anyway. You only have to do this once."
  (cd "$DIST/stage/windows" && rm -f "$DIST/$N-$V-windows.zip.new" && zip -qry -X "$DIST/$N-$V-windows.zip.new" "$T"); done_zip "$N-$V-windows.zip"
fi
if [ -d "$B/linux" ]; then
  stage linux "Linux (64-bit x86)" "Unpack the zip and start WhileYoureUpThere.x86_64, or from a terminal in this folder:
  ./WhileYoureUpThere.x86_64
If your unpacker dropped the permission to run it:  chmod +x WhileYoureUpThere.x86_64"
  chmod +x "$S/WhileYoureUpThere.x86_64"; (cd "$DIST/stage/linux" && rm -f "$DIST/$N-$V-linux.zip.new" && zip -qry -X "$DIST/$N-$V-linux.zip.new" "$T"); done_zip "$N-$V-linux.zip"
fi
# Phones get the file itself: a zip round it would only be one more thing to open on a small screen.
[ ! -f "$B/android/$N.apk" ] || { cp "$B/android/$N.apk" "$DIST/$N-$V-android.apk.new"; done_zip "$N-$V-android.apk"; }
[ ! -f "$B/$N-unsigned.ipa" ] || { cp "$B/$N-unsigned.ipa" "$DIST/$N-$V-ios-unsigned.ipa.new"; done_zip "$N-$V-ios-unsigned.ipa"; }
(cd "$DIST" && ls "$N-$V"-* | grep -E '\.(zip|apk|ipa)$' | xargs shasum -a 256 > SHA256SUMS.txt)
for F in "$ROOT/site/index.html" "$ROOT/README.md"; do perl -pi -e 's#releases/download/v[\d.]+/while-youre-up-there-[\d.]+-#releases/download/v'"$V"'/while-youre-up-there-'"$V"'-#g' "$F"; done
for K in mac.zip windows.zip linux.zip android.apk ios-unsigned.ipa; do [ ! -f "$DIST/$N-$V-$K" ] || MB=$(($(stat -f %z "$DIST/$N-$V-$K") / 1000000)) K="$K" perl -pi -e 's/\d+ MB/$ENV{MB} MB/ if /-\Q$ENV{K}\E/' "$ROOT/site/index.html" "$ROOT/README.md"; done

if [ -d "$B/web" ]; then
  PAGES="$DIST/pages"; mkdir -p "$PAGES/play"; rsync -a --delete --exclude play --exclude '*.py' --exclude '.DS_Store' "$ROOT/site/" "$PAGES/"; rsync -a --delete "$B/web/" "$PAGES/play/"; touch "$PAGES/.nojekyll"
  grep -q '"phone":' "$PAGES/play/index.html" || { echo "The browser game has no pictures for phones: build it without -quick."; exit 1; }
  BIG=$(find "$PAGES" -type f -size +99M); [ -z "$BIG" ] || { echo "GitHub will refuse these files (100 MB limit):"; echo "$BIG"; exit 1; }
  du -sh "$PAGES" | awk '{print $1 "  website and browser game"}'
fi
