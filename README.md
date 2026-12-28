# While You're Up There

![The title sign in front of the mountain](docs/cover.jpg)

Your wife asked you to change the lightbulb. She said it would take five minutes. It has been seven hours.

**[Play it in your browser](https://nearbycoder.github.io/while-youre-up-there/play/)** · **[Website and trailer](https://nearbycoder.github.io/while-youre-up-there/)**

One dad, one 20-foot extension ladder and one mountain with a lightbulb on top. Your hands work separately. The ladder is a loose object with weight: lean it, bridge with it, hook it over an edge, swing it, vault off it. Drop it and it falls without you.

There are no checkpoints, no stamina bar and no random slips. The game saves exactly where you are, even halfway through a fall.

![Nine places on the way up](docs/places.jpg)

## Download

| | | |
| --- | --- | --- |
| [Mac](https://github.com/nearbycoder/while-youre-up-there/releases/download/v1.0.1/while-youre-up-there-1.0.1-mac.zip) | 112 MB | Apple silicon, M1 or newer |
| [Windows](https://github.com/nearbycoder/while-youre-up-there/releases/download/v1.0.1/while-youre-up-there-1.0.1-windows.zip) | 121 MB | Windows 10 or 11, 64-bit |
| [Linux](https://github.com/nearbycoder/while-youre-up-there/releases/download/v1.0.1/while-youre-up-there-1.0.1-linux.zip) | 122 MB | 64-bit x86 |
| [Android](https://github.com/nearbycoder/while-youre-up-there/releases/download/v1.0.1/while-youre-up-there-1.0.1-android.apk) | 89 MB | Phones and tablets |
| [iPhone and iPad](https://github.com/nearbycoder/while-youre-up-there/releases/download/v1.0.1/while-youre-up-there-1.0.1-ios-unsigned.ipa) | 74 MB | iOS 16 or newer. Unsigned: you sign it yourself with AltStore, Sideloadly or Xcode |

None of these has a paid certificate, so Mac and Windows warn you the first time. The README in each zip says what to click. On an iPhone the browser version is the easy way.

## Controls

| | Keyboard and mouse | Keyboard and trackpad | Controller | Touch |
| --- | --- | --- | --- | --- |
| Left hand, right hand | Hold the left and right mouse button | One click shuts or opens both. Z and X do one hand each | LT and RT | The two hand buttons |
| Look, and swing the ladder | Mouse | One finger, or the arrow keys | Right stick | Drag |
| Walk, climb | WASD | WASD | Left stick | Left thumb |
| Longer, shorter | E and Q | E and Q | RB and LB | The ladder buttons |

The game shows the rest when you need it, and Controls in the menu lists everything.

## Streamer Mode

Twitch or YouTube chat can send you a leaf blower, rush hour, butterfingers, a call from home, a safety inspection and, rarely, some help. You choose what is allowed and how often.

## Building it

You need Unity 7000.0.0b2 with the modules for the platforms you want, on a Mac.

```sh
tools/dev.sh                      # a build that the test scripts can drive
tools/play.sh "new; skip; wait 2; shot start"   # plays it without a window and takes a picture
tools/course.sh                   # a robot climbs all 64 parts of the route
tools/release.sh 1.0.1            # every platform, packed into dist/
```

The world is built by code (`game/Assets/Scripts/World`), the models are text files (`models/`), and everything solid shares one shader. The trailer is filmed in the real game by `trailer/shots.py` and cut by `trailer/edit.py`.

## Licence

MIT, see [LICENSE](LICENSE). Fonts, textures and sounds are listed in [CREDITS.md](CREDITS.md).
