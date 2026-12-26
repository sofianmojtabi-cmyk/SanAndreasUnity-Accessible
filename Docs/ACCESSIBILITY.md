# Accessibility layer, and how this repo builds an APK

This fork is a clean copy of GTA-ASM/SanAndreasUnity at its last upstream commit (2022-09-30).
Everything under `Assets/Scripts/Accessibility/` is new and is the only thing this project adds
for a blind player. Nothing else is touched.

## What the layer does

- `GuideVoice` — the guide's audio bus. Everything else ducks to 18% while it speaks. It plays only
  recorded clips from `Assets/Resources/Audio/Guide/`, and it never calls the phone's text-to-speech.
  A line it does not have is reported, not faked.
- `AccessibleInput` — two hands, whole screen, no buttons. Left half drags to walk. Right half:
  one tap = where am I, two taps = who is near, two fingers = what is around, three fingers = the way.
  A resting thumb fires nothing: an ask must be short and still.
- `LiveReader` — answers those asks from the world through `IWorldFacts`. It only says what it knows:
  a street with no recording is called "this street", an unknown place type is not described, and with
  no facts source at all it says it does not know.
- `GuideBank` — the recorded lines and the street-name table, from `Resources/Guide/lines.json`.

A game mode makes the reader useful by supplying the facts:

```csharp
LiveReader.Instance.facts = myWorldFacts;
```

Until something does, every ask answers honestly that it does not know.

## Step 1 — the licence (once)

A Unity Personal licence is free. Activate it once and store it as repository secrets:

1. Run this workflow once with `workflow_dispatch`. It stops at the licence check and warns.
2. In a local Unity 2020.3.26f1 (Unity Hub, free Personal), sign in, then
   `Unity -quit -batchmode -createManualActivationFile` produces `Unity_v2020.3.26f1.alf`.
3. Upload that `.alf` to https://license.unity3d.com/manual, choose Personal, download the `.ulf`.
4. Store three repository secrets: `UNITY_LICENSE` (the .ulf contents), `UNITY_EMAIL`, `UNITY_PASSWORD`.

After that, every push to `accessibility` builds an APK and attaches it to the run.

## Step 2 — the game data (the real wall)

SanAndreasUnity ships no GTA assets. It reads them from an installation of GTA San Andreas the player
owns. On a phone that means copying the PC game files onto the device and pointing the game at them on
first run. This project cannot and will not ship those files.

## Step 3 — what is still missing

- A `SanAndreasUnity.Editor.BuildScripts.BuildAndroid` editor method (the workflow names it).
- An `IWorldFacts` implementation over the game's map, zones and peds.
- The clip bank is already in `Assets/Resources/Audio/Guide/` (157 clips, Mashriqi voice).
