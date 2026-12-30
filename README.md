### [English version of README](README-en.md)

# Vulcanova Reborn
[![Build for iOS](https://github.com/VulcanovaReborn/VulcanovaReborn/actions/workflows/ios.yml/badge.svg)](https://github.com/VulcanovaReborn/VulcanovaReborn/actions/workflows/ios.yml) [![Discord](https://discord.com/api/guilds/1281950252320030721/widget.png?style=shield)](https://vulcanova.cvp.ovh/discord)

Nieoficjalna aplikacja mobilna do dzienników elektronicznych, napisana w .NET MAUI. Jest forkiem [Vulcanovej](https://github.com/Vulcanova/Vulcanova), rozwijanym przez Podziemną Organizację Wulkaniczną.

[Strona internetowa](https://vulcanova.cvp.ovh) · [Discord](https://vulcanova.cvp.ovh/discord) · [Polityka prywatności](https://vulcanova.cvp.ovh/polityka-prywatnosci)

<img src="https://vulcanova.cvp.ovh/screenshot.png" alt="Ekran główny aplikacji Vulcanova Reborn" width="300">

## Funkcje
- ekran główny z planem dnia, ostatnimi ocenami, sprawdzianami i zadaniami domowymi
- oceny, średnie i symulator ocen
- plan lekcji ze zmianami i eksportem do PDF
- frekwencja, usprawiedliwianie nieobecności i informacja, ile lekcji można jeszcze opuścić
- sprawdziany i zadania domowe, także własne, oraz odhaczanie zrobionych zadań
- wiadomości
- szczęśliwy numerek, uwagi, ogłoszenia, zebrania i informacje o szkole
- widżety na ekran główny i ekran blokady iPhone'a
- wiele kont, także z różnych dzienników
- jasny i ciemny motyw, język polski i angielski

Dostępność części funkcji zależy od dziennika.

## Pobieranie
Gotowe pliki są w [wydaniach](https://github.com/VulcanovaReborn/VulcanovaReborn/releases).

### iPhone (iOS 15 lub nowszy)
Najwygodniej zainstalować aplikację przez [AltStore Classic](https://altstore.io): dodaj źródło `https://vulcanova.cvp.ovh/altstore.json` i wybierz Vulcanova Reborn. AltStore powiadomi Cię też o nowych wersjach.

Możesz też pobrać plik IPA i zainstalować go innym programem, który go podpisze, np. Sideloadly.

Przy darmowym Apple ID aplikację trzeba odświeżać co 7 dni, a widżety mogą nie pokazywać danych.

### Android (9 lub nowszy)
Pobierz plik APK i otwórz go na telefonie. System może poprosić o zgodę na instalowanie aplikacji spoza sklepu. Wersja na Androida jest nowsza i mniej sprawdzona niż ta na iPhone'a. Nie ma też widżetów.

## Co jest w tym repozytorium?
- `Vulcanova` – aplikacja
- `NativeCompanion` – widżety iOS napisane w SwiftUI
- `WidgetKitProxy` – odświeżanie widżetów z poziomu .NET
- `Vulcanova.Uonet` – klient API serwera testowego FEBE, dołączony jako [submodule](https://github.com/VulcanovaReborn/Vulcanova.Uonet)

**Moduł, który łączy aplikację z prawdziwymi dziennikami, nie jest publiczny.** Zawierają go tylko gotowe wydania. Aplikacja zbudowana z tego repozytorium działa z serwerem testowym [FEBE](https://github.com/VulcanovaReborn/Vulcanova.Febe), który udostępnia przykładowe dane.

Możesz dodać własne połączenie z dziennikiem: zaimplementuj interfejs `IJournalClient` i utwórz jego obiekt w metodzie częściowej `CreateClient` klasy [`Config`](Vulcanova/Vulcanova/Core/Journal/Config.cs).

## Budowanie
Potrzebujesz [.NET SDK 10](https://dotnet.microsoft.com/download/dotnet/10.0), a do tego:
- na iPhone'a: Maca z Xcode w wersji wymaganej przez zainstalowany pakiet .NET dla iOS
- na Androida: JDK 21 i Android SDK

Dokładne wersje, na których powstają automatyczne kompilacje, są w [`.github/workflows`](.github/workflows).

Pobierz repozytorium razem z submodułem i zainstaluj składniki .NET:

```bash
git clone --recurse-submodules https://github.com/VulcanovaReborn/VulcanovaReborn.git
cd VulcanovaReborn
dotnet workload install maui-mobile
```

### Symulator iPhone'a
Na Macu z procesorem Intel zamień `iossimulator-arm64` na `iossimulator-x64`. Przed instalacją uruchom symulator.

```bash
dotnet build Vulcanova/Vulcanova/Vulcanova.csproj -f net10.0-ios -r iossimulator-arm64 \
  -p:CodesignEntitlements= -p:LanternUrl=
xcrun simctl install booted Vulcanova/Vulcanova/bin/Debug/net10.0-ios/iossimulator-arm64/Vulcanova.app
xcrun simctl launch booted io.github.vulcanova.reborn
```

### Niepodpisany plik IPA
```bash
dotnet publish Vulcanova/Vulcanova/Vulcanova.csproj -f net10.0-ios -c Release -r ios-arm64 \
  -p:EnableCodeSigning=false -p:CodesignEntitlements= \
  -p:BuildIpa=true -p:ArchiveOnBuild=false -p:LanternUrl=
```

### Plik APK
Zmienne `JAVA_HOME` i `ANDROID_HOME` muszą wskazywać foldery JDK i Android SDK.

```bash
dotnet publish Vulcanova/Vulcanova/Vulcanova.csproj -f net10.0-android -c Release \
  -p:AndroidPackageFormat=apk -p:LanternUrl= \
  -p:JavaSdkDirectory="$JAVA_HOME" -p:AndroidSdkDirectory="$ANDROID_HOME"
```

### Opcje
Pliki wynikowe trafiają do `Vulcanova/Vulcanova/bin`.

- `-p:LanternUrl=` wyłącza komunikaty od twórców oraz wysyłanie statystyk i raportów o błędach na ich serwer. Używaj tej opcji we własnych kompilacjach.
- `-p:IncludeWidgets=false` buduje aplikację na iPhone'a bez widżetów.

## Współpraca
Błędy i pomysły zgłaszaj w [Issues](https://github.com/VulcanovaReborn/VulcanovaReborn/issues). Pull requesty są mile widziane, a większe zmiany najlepiej najpierw omówić.

- Nie publikuj w zgłoszeniach danych logowania ani danych z dziennika.
- Luki w zabezpieczeniach zgłaszaj prywatnie na adres [kontakt@czyvulcanapojebalo.pl](mailto:kontakt@czyvulcanapojebalo.pl).
- Nowe teksty dodawaj po polsku i po angielsku: w `Strings.resx`, `Strings.pl.resx` i `Strings.Designer.cs`.

## Wykorzystane projekty
* [Vulcanova/Vulcanova](https://github.com/Vulcanova/Vulcanova)
* [wulkanowy/qr](https://github.com/wulkanowy/qr)
* [Ionicons](https://ionic.io/ionicons)

## Licencja
Kod w tym repozytorium jest dostępny na licencji [Apache 2.0](LICENSE). Nie obejmuje ona modułu łączącego z dziennikami, który jest częścią gotowych wydań.

Vulcanova Reborn nie jest powiązana z producentami dzienników elektronicznych ani przez nich wspierana.
