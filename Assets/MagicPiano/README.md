# Magic Piano · HoloLimb

A seated, untimed finger dexterity exercise for the HoloLimb academic prototype. It runs with a virtual keyboard on an ordinary table. No physical piano, MIDI connection or extra sensors are needed. The results describe performance in this game. Clinical effectiveness has not been evaluated.

## Start on a Mac

1. Open the **hololimb** project root in Unity Hub with **2022.3.62f3**. Let the import finish.
2. In Unity choose **Tools > HoloLimb > Play from Main Menu**. Click the **Game** tab if necessary.
3. Click **Play Magic Piano**, then **Lock position**, then **Practice · 5 notes**. Play one turquoise key at a time. Wait for the next cue after green feedback.

**Tools > HoloLimb > Play Magic Piano** starts directly at placement. Both commands open existing scenes. You can also open either scene and press Play. The instrument appears in Play Mode. There is no generation, prefab unpacking, TMP import or manual wiring step. Stop Play Mode before changing saved settings.

See [the short demo](DEMO.md) for a walkthrough.

| Control | Effect |
| --- | --- |
| Mouse or trackpad | Click a button or the labelled part of a white key |
| A S D F G H J | Play C4 D4 E4 F4 G4 A4 B4 respectively |
| Return | Open game, lock, start practice, resume, finish Free Play or replay, depending on screen |
| Escape | Pause or resume during a round, go back in setup or return from results |
| R | Restart the current exercise |
| M | Toggle sound in Magic Piano |

The top letter on a key is the note. The smaller badge is the laptop shortcut. The five dark rear accents are visual guides. Only the seven natural notes play. In a narrower Game view the camera widens to fit the instrument.

### Existing Mac plug-in messages

The shared OpenXR packages target Windows. This Mac already reported a missing MicrosoftOpenXRPlugin native library during assembly reload, plus missing UnityOpenXRHands on automatic XR startup. Windows speech providers also report that they are unavailable here. A Mac-only preview hook skips automatic XR startup for these two entry scenes, then restores the runtime settings reference before the first scene loads. It never writes XR assets. The MicrosoftOpenXRPlugin reload message can still appear before the game starts. If the Editor pauses there, turn off **Error Pause** in Console and resume. Investigate any other new exceptions or compiler errors separately.

## Choose a session

| Mode | Behaviour |
| --- | --- |
| Practice | Follow the sequence with any fingertip of an allowed hand. Each green key counts as one repetition. A wrong note sounds more softly, turns amber and leaves the target in place. |
| Fingers | Choose a hand and follow both the finger cue and the note. On the headset, both must match. On desktop only the note is checked. If tracking is inconsistent use **Pause > Exercises > Practice**. |
| Free play | Explore any of the seven notes. Select **Finish** to see a count and active time. |

| Level | Target range | Repetitions |
| --- | --- | --- |
| Easy | E F G | 5 |
| Medium | D E F G A | 10 |
| Hard | C D E F G A B | 15 |

The sequences are original, repeatable patterns. Dimmed outer notes are outside the target range. A press on any wrong note counts as an attempt. No countdown runs. Use **Pause** to rest, move the instrument, restart or return to **Menu**. During a break, **Move piano > Lock position > Resume** keeps the current round.

## On HoloLens 2

1. Sit facing the work surface. Aim the centre of your view at the launcher until the line fills. Look down at the table. Use head direction to choose buttons only. Look off a button before selecting again.
2. The piano starts 35 cm forward and 38 cm below eye level. Use **Find table** for an optional scan under its footprint. The scan stops after six seconds. It only accepts tracked, near-horizontal surfaces classified as tables with space for the keyboard. It leaves an already running plane observer alone.
3. If needed, use **Find table > Set by touch**. Rest one visible index pad at the intended centre and hold still for about 1.25 seconds. Keep the other hand clear. The position is estimated from the joint, so check the height visually.
4. **Adjust** works at any time during placement without scanning. Move by 1 cm, raise or lower by 5 mm, or turn by 5 degrees per selection. **Reset** recentres in front of you. **Lock position** keeps the pose fixed in world space for this scene. The pose is not persisted across scene changes.
5. Choose **Practice**. Lift a fingertip above the highlighted key, lower it toward the table and lift again. After tracking loss, raise the finger before retrying. Play with one hand at a time if preferred.

### Tuning

Select **Magic Piano** in the MagicPiano scene hierarchy before Play. Its Inspector exposes the three target counts and ranges, success interval, volume, CSV switch, initial placement, fingertip pad offset and touch tolerances. **Touch > Hand** defaults to **Either**. Choosing one hand restricts input and skips the hand choice in Fingers mode.

The case measures 350 × 156 mm. Keys are on 44 mm centres and sit 18 mm above the table. Default activation is 4 mm above the key top, with another 10 mm of lift required to re-arm. Adjust **Press Height** for earlier or later contact, **Release Travel** for the necessary lift and **Edge Margin** for seam rejection. The default 140 ms debounce suppresses near-simultaneous strikes. These are engineering defaults for device testing.

### Statistics and privacy

Completed guided and finger sessions report correct repetitions over total targets, incorrect presses, accuracy, average response and total active seconds. Accuracy is correct divided by all scored attempts. Mean response runs from each cue appearing until it is answered correctly, including retries. Rest and reposition time are excluded. Total time includes between-note feedback and stops on the last correct press.

**Save Local Csv** defaults off. When enabled, each completed practice session appends a row to `Application.persistentDataPath/MagicPiano.csv`. The columns contain difficulty number, targets, correct, incorrect, accuracy percentage, mean response seconds, active seconds, repetitions and finger cue setting. No names, identifiers, hand trajectories or timestamps are stored. No data is sent anywhere by the game. Free Play and abandoned rounds are excluded.

## Integration and file inventory

The verified base was `d163faa`. All five enabled scenes initially contained identical MRTK starter content. There was no menu controller or Resources/MiniGames catalog. The two existing scene GUIDs and Build Settings entries are preserved. If the team later adds a catalog, remove the **Magic Piano Launcher** object from MainMenu and point the team entry at **MagicPiano**. Keep the return scene named **MainMenu**.

Only the two scene files below were modified. All other listed source files are new under `Assets/MagicPiano`, with Unity metadata. No extra rigs, cameras, audio listeners, EventSystems or external packages are required.

| File | Responsibility |
| --- | --- |
| `Assets/_Shared/Scenes/MainMenu.unity` | Adds one removable launcher with font and shader references |
| `Scenes/MagicPiano.unity` | Adds the game root, resource references and Inspector defaults |
| `Scripts/PianoLauncher.cs` | Opens the piano from the team menu |
| `Scripts/MagicPianoGame.cs` | Builds the scene once, coordinates states, routes input and exits |
| `Scripts/PianoView.cs` | Reuses the MRTK camera, frames the desktop view and reads Input System devices |
| `Scripts/PianoPlacement.cs`, `Scripts/PianoTableScan.cs` | World pose, adjustments, finger calibration and optional OpenXR planes |
| `Scripts/PianoTouches.cs` | Reads MRTK3 HandsAggregator joint lists and resolves one downward crossing per strike |
| `Scripts/PianoSession.cs` | Guided patterns, finger cues, timing, statistics and optional local CSV |
| `Scripts/PianoKeyboard.cs` | Seven animated keys, hit regions, labels and colours |
| `Scripts/PianoArt.cs`, `Art/PianoFinish.shader` | Shared rounded meshes, procedural material, stereo rendering and UI shapes |
| `Scripts/PianoPanel.cs`, `Scripts/PianoScreens.cs` | Reusable world-space graphics, dwell and click controls, prompts and results |
| `Scripts/PianoAudio.cs` | Generates seven PCM tones once and reuses a bounded pool of five voices |
| `Editor/MagicPianoTools.cs`, `Editor/MacPianoPreview.cs` | Editor shortcuts and Mac preview startup |
| `Editor/PianoChecks.cs`, `Editor/PianoPlayChecks.cs` | Logic tests and automated Play Mode smoke test |
| `README.md`, `DEMO.md` | Setup, architecture, verification and teammate demo |

The keyboard uses the same local coordinates for desktop ray intersections and tracked fingertips. This avoids contact physics and collider setup. Meshes, colours, UI and sounds are generated in memory and released with the scene. The Selawik font is referenced from the installed MRTK Standard Assets package.

The project uses Unity 2022.3.62f3 Built-In, MRTK Core and Input 3.2.2, Microsoft Mixed Reality OpenXR 1.11.2, Unity OpenXR 1.14.3, AR Foundation 5.2.0 and Input System 1.14.0. Active Input Handling is Both. The Metro profile has hand tracking, Microsoft hand interaction, Mixed Reality features and SpatialPerception. Eye gaze and motion controllers are disabled and unnecessary here.

[Magic Keys](https://magickeys.app/) informed the untimed cue design. [HoloLensBoxAndBlocks](https://github.com/hcilab/HoloLensBoxAndBlocks/blob/master/Assets/README.md) informed the placement and session flow. No code, music, hardware integrations or assets were copied from those projects.

## Verification

Run **Tools > HoloLimb > Check Magic Piano** for deterministic checks. To repeat the full Mac test, close the project in Unity and run the following command at the repository root. It opens Play Mode, injects test controls and exits automatically. Screenshots go in the ignored `Library/MagicPianoChecks` directory.

```sh
/Applications/Unity/Hub/Editor/2022.3.62f3/Unity.app/Contents/MacOS/Unity \
  -batchmode -projectPath "$PWD" -logFile /tmp/magic-piano.log \
  -executeMethod HoloLimb.MagicPiano.Editor.PianoPlayChecks.RunBatch
```

**Verified on Apple Silicon, 2 January 2027.** Unity compiled the scripts and Metal shader. Logic tests covered the three levels, scoring, CSV row formatting, pauses, wrong hands, hold and slide suppression, loss and reacquisition, debounce, simultaneous tips, seams and tabletop bounds. Play Mode covered launcher and return, rig counts, missing script checks, materials, manual adjustment, dwell selection, one complete Easy exercise with a retry, replay, rest, Hard finger prompts, Free Play, all seven keyboard and mouse notes, PCM fundamentals, AudioSource playback, mute and restart. These were synthetic inputs. They are not patient data.

**Still to verify on Windows and device.** Use the team's Windows Unity 2022.3.62f3 installation with UWP support. Confirm ARM64, D3D, Release, OpenXR and a valid local signing certificate before deployment. ARM64 is a build-machine selection. A separate C# compile with WSA symbols on the Mac does not validate IL2CPP, UWP packaging or the native modules. On device, test the menu, both hands, neighbouring fingers, low reacquisition, table classification, touch calibration, manual fallback, stability after head motion, brightness, legibility, sound latency and optional CSV writing in LocalState. Adjust tolerances using bench tests before any participant session.

For Git review, include the MagicPiano directory and the one MainMenu scene. Keep generated folders and any unrelated certificate change separate. Suggested commit message is `feat(magicpiano): add tabletop piano practice with MRTK hand tracking and Mac preview`.
