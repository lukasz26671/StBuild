# StBuild

StBuild to narzędzie CLI do powtarzalnego budowania i pakowania aplikacji .NET na podstawie jednego pliku konfiguracyjnego: `pipeline.json`.

Nie jest to system CI/CD ani zamiennik MSBuilda.
To **lokalny runner pipeline** – wykonuje kroki (restore, publish, versioning, manifest, diff, zip) w określonej kolejności i pilnuje artefaktów.

Najważniejsza zasada:

> Kod aplikacji opisuje aplikację.
> `pipeline.json` opisuje proces jej dostarczenia.

---

## Co rozwiązuje

Typowy problem deployu aplikacji:

* pełny publish jest duży
* aktualizacje trwają długo
* ręczne kroki są kruche
* batch/PowerShell skrypty gniją

StBuild wprowadza:

* jeden punkt wejścia
* jeden plik konfiguracyjny
* jeden artefakt

Dodatkowo umożliwia **deploy delta (trimmed)** – wysyłanie tylko zmienionych plików względem poprzedniego builda.

---

## Wymagania

* .NET SDK 8+
* Git
* GitVersion jako local tool w repo

Jeśli repo zawiera `.config/dotnet-tools.json`:

```bash
dotnet tool restore
```

---

## Szybki start

Uruchom w katalogu repo (tam gdzie jest `pipeline.json`):

```bash
dotnet run --project StBuild -- build --mode full
```

lub

```bash
StBuild build --mode full
```

```powershell
StBuild.exe build --mode full
```

Po pierwszym uruchomieniu powstaną:

```
publish/
  backend/
  frontend/
  _state/
artifacts/
  APP-<version>.zip
```

---

## Tryby builda

### Full build

Buduje aplikację i zapisuje stan plików (baseline).

```bash
dotnet run --project StBuild -- build --mode full
```

```bash
StBuild build --mode full
```

```powershell
StBuild.exe build --mode full
```

Tworzy:

* publish aplikacji
* baseline manifest
* pełną paczkę zip

---

### Trimmed build (delta)

Tworzy paczkę zawierającą **tylko zmienione pliki** względem poprzedniego full builda.

```bash
dotnet run --project StBuild -- build --mode trimmed
```

```bash
StBuild build --mode trimmed
```

```powershell
StBuild.exe build --mode trimmed
```

Wymaga wcześniejszego `full`.

Tworzy wg. configu:

```
artifacts/APP-<version>-trimmed.zip
```

To jest główne zastosowanie narzędzia – szybkie aktualizacje produkcyjne.

---

## Mobile build

Można uruchomić inne pipeline niż `full` i `trimmed`.

Release:

```bash
dotnet run --project StBuild -- build --pipelineName mobile-release
```

UAT:

```bash
dotnet run --project StBuild -- build --pipelineName mobile-uat
```

---

## Jak działa pipeline

PublishTrimmer:

1. ładuje `pipeline.json`
2. wybiera pipeline
3. wykonuje kroki po kolei
4. pokazuje live status

Tool nie ma logiki projektu.
Projekt jest konfiguracją.

---

## Struktura katalogów

```
repo/
 ├─ APP.Api
 ├─ APP
 ├─ APP.MobileApp
 ├─ StBuild
 ├─ pipeline.json
 ├─ publish/
 │   ├─ backend
 │   ├─ frontend
 │   └─ _state
 └─ artifacts/
```

---

## pipeline.json

To serce narzędzia.

Składa się z:

* `vars` – zmienne
* `pipelines` – lista kroków

---

### Zmienne

Można używać `{var}` w każdej ścieżce i argumencie:

```
{publish}/backend
{artifacts}/APP-{version}.zip
```

Źródła zmiennych:

* sekcja `vars`
* kroki (np. `version` ustawia `{version}`)

---

## Typy kroków

### dotnet

Uruchamia `dotnet`:

```json
{
  "type": "dotnet",
  "name": "restore",
  "args": ["restore"],
  "cwd": "{repo}"
}
```

---

### version (GitVersion)

Ustawia zmienną `{version}`:

```json
{
  "type": "version",
  "strategy": "gitversion",
  "showVariable": "FullSemVer",
  "outVar": "version",
  "cwd": "{repo}"
}
```

---

### manifest

Tworzy baseline:

```json
{
  "type": "manifest",
  "root": "{publish}",
  "out": "{state}/baseline.json"
}
```

---

### diff

Tworzy delta:

```json
{
  "type": "diff",
  "root": "{publish}",
  "baseline": "{state}/baseline.json",
  "outDir": "{trimmed}"
}
```

---

### zip

Tworzy archiwum:

```json
{
  "type": "zip",
  "root": "{publish}",
  "out": "{artifacts}/APP-{version}.zip"
}
```

---

## Baseline i trimmed

Baseline zapisany jest w:

```
publish/_state/baseline.json
```

Nie należy usuwać `_state`.

Jeśli baseline zniknie, trimmed build nie będzie możliwy

Aby naprawić:

```
uruchom ponownie full build
```

---

## Najczęstsze problemy

### Trimmed build nie działa

Nie było wcześniejszego `full`.

### GitVersion nie działa

Nie wykonano:

```bash
dotnet tool restore
```

### Publish uruchamia się w złym katalogu

Uruchamiaj tool z katalogu repo (tam gdzie `pipeline.json`).

---

## Filozofia

To nie jest CI/CD, tylko runner deployu.

Zamiast wiedzy "w głowie" i ręcznych kroków masz jeden opisany proces.

---

## Podsumowanie

`pipeline.json` = definicja deployu
`StBuild` = wykonawca
