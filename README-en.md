### [Polska wersja README](README.md)

# Vulcanova Reborn
[![Build for iOS](https://github.com/VulcanovaReborn/VulcanovaReborn/actions/workflows/ios.yml/badge.svg)](https://github.com/VulcanovaReborn/VulcanovaReborn/actions/workflows/ios.yml)

An unofficial mobile app for Polish electronic school registers, written in .NET MAUI. It is a fork of [Vulcanova](https://github.com/Vulcanova/Vulcanova) developed by Podziemna Organizacja Wulkaniczna.

[Website](https://vulcanova.cvp.ovh) · [Discord](https://vulcanova.cvp.ovh/discord) · [Privacy policy](https://vulcanova.cvp.ovh/polityka-prywatnosci) (the website and the policy are in Polish)

<img src="https://vulcanova.cvp.ovh/screenshot.png" alt="Home screen of Vulcanova Reborn" width="300">

## Features
- home screen with today's timetable, recent grades, exams and homework
- grades, averages and a grade simulator
- timetable with changes and PDF export
- attendance, absence justification and the number of lessons you can still miss
- exams and homework, including your own entries, and marking homework as done
- messages
- lucky number, notes, announcements, meetings and school information
- home screen and lock screen widgets
- multiple accounts, also from different registers
- light and dark theme, Polish and English

Some features depend on the register.

## Download
The app runs on iPhones with iOS 15 or later. Ready-made IPA files will be published in [releases](https://github.com/VulcanovaReborn/VulcanovaReborn/releases). They are not signed, so you need a tool that signs them during installation, such as AltStore or Sideloadly. With a free Apple ID, widgets may not show any data.

The easiest way to install it is [AltStore Classic](https://altstore.io): add the source `https://vulcanova.cvp.ovh/altstore.json` and choose Vulcanova Reborn. AltStore will then let you know about new versions. With a free Apple ID, the app has to be refreshed every 7 days.

On Android the app builds and runs, which is already progress compared to the original. One small detail remains: it builds without the module that connects to registers, so for now it only shows sample grades from the [FEBE](https://github.com/VulcanovaReborn/Vulcanova.Febe) test server. On the bright side, they may be better than your real ones.

## What is in this repository?
- `Vulcanova` – the app
- `NativeCompanion` – iOS widgets written in SwiftUI
- `WidgetKitProxy` – refreshing the widgets from .NET
- `Vulcanova.Uonet` – API client for the FEBE test server, included as a [submodule](https://github.com/VulcanovaReborn/Vulcanova.Uonet)

**The module that connects the app to real registers is not public.** Only the ready-made releases contain it. An app built from this repository works with the [FEBE](https://github.com/VulcanovaReborn/Vulcanova.Febe) test server, which provides sample data.

You can add your own register connection: implement the `IJournalClient` interface and create an instance of it in the partial method `CreateClient` of the [`Config`](Vulcanova/Vulcanova/Core/Journal/Config.cs) class.

## Building
You need a Mac with Apple silicon, Xcode 27.3 and [.NET SDK 10.0.405](https://dotnet.microsoft.com/download/dotnet/10.0).

Clone the repository with its submodule (in an existing clone, run `git submodule update --init`):

```bash
git clone --recurse-submodules https://github.com/VulcanovaReborn/VulcanovaReborn.git
```

Install the required .NET components:

```bash
dotnet workload install maui-mobile --version 10.0.405.2
```

App for the simulator:

```bash
dotnet build Vulcanova/Vulcanova/Vulcanova.csproj -f net10.0-ios -r iossimulator-arm64 \
  -p:CodesignEntitlements= -p:LanternUrl=
```

Running it in an open simulator:

```bash
xcrun simctl install booted Vulcanova/Vulcanova/bin/Debug/net10.0-ios/iossimulator-arm64/Vulcanova.app
xcrun simctl launch booted io.github.vulcanova.reborn
```

Unsigned IPA file:

```bash
dotnet publish Vulcanova/Vulcanova/Vulcanova.csproj -f net10.0-ios -c Release -r ios-arm64 \
  -p:EnableCodeSigning=false -p:CodesignEntitlements= \
  -p:BuildIpa=true -p:ArchiveOnBuild=false -p:LanternUrl=
```

The output goes to `Vulcanova/Vulcanova/bin`.

- `-p:LanternUrl=` turns off notices from the authors and stops statistics and error reports from being sent to their server. Use it in your own builds.
- `-p:IncludeWidgets=false` builds the app without widgets.

## Contributing
Report bugs and ideas in [Issues](https://github.com/VulcanovaReborn/VulcanovaReborn/issues). Pull requests are welcome; please discuss larger changes first.

- Do not post login details or register data in your reports.
- Report security vulnerabilities privately to [kontakt@czyvulcanapojebalo.pl](mailto:kontakt@czyvulcanapojebalo.pl).
- Add new texts in both Polish and English: in `Strings.resx`, `Strings.pl.resx` and `Strings.Designer.cs`.

## Credits
* [Vulcanova/Vulcanova](https://github.com/Vulcanova/Vulcanova)
* [wulkanowy/qr](https://github.com/wulkanowy/qr)
* [Ionicons](https://ionic.io/ionicons)

## License
The code in this repository is available under the [Apache 2.0](LICENSE) license. It does not cover the module that connects to registers, which is part of the ready-made releases.

Vulcanova Reborn is not affiliated with or endorsed by the vendors of electronic registers.
