# Shape Sort VR — Unity VR Developer Assessment

A short VR task for Meta Quest 3 / 3S / Pro. You pick up a **cube**, a **sphere** and a **cylinder** from a work table and place each one in its matching socket. Each correct placement snaps in and turns the socket green. A wrong placement shows an error and the shape flies back. When all three are placed, the door opens and a "Task Completed" panel appears.

You can play with **hand tracking** or **Touch controllers**. The app switches between them automatically.

| | |
|---|---|
| Engine | Unity **6000.3.10f1** (Unity 6), URP 17.3 |
| XR | Meta XR SDK All-in-One **201.0.0** (Core, Interaction SDK, Haptics) on **OpenXR 1.16.1** with the Meta XR feature |
| Target | Android / Meta Quest 3, 3S, Pro — IL2CPP, ARM64, Vulkan, single-pass instanced |
| Scene | `Assets/_Project/Scenes/ShapeSort.unity` (the only scene in the build) |

---

## 1. Setup

1. Install **Unity 6000.3.10f1** with **Android Build Support** (OpenJDK + Android SDK/NDK).
2. Open the project folder in Unity Hub. On the first import, Unity resolves the Meta XR SDK and OpenXR packages from `Packages/manifest.json`.
3. **File → Build Profiles**: make sure **Android** is the active platform. Switch to it if it isn't.
4. Open `Assets/_Project/Scenes/ShapeSort.unity`.
5. Optional check: **Meta → Tools → Project Setup Tool** should show no required fixes for Android. The project already sets OpenXR with the Meta XR Feature, controllers + hands, Vulkan, ARM64 and Linear color.

### Running in the editor (Quest Link, Windows)
Connect the headset with Quest Link / Air Link and press Play. On macOS the Meta runtime is not available in the editor, so you have to build to the device.

## 2. Build & install

1. **File → Build Profiles → Android → Build**. Choose an output name such as `ShapeSortVR.apk`.
   - Player settings are already set: IL2CPP, ARM64, min API 32 / target API 34, Vulkan, ASTC.
2. Put the headset in developer mode, connect it over USB, and install:
   ```bash
   adb install -r ShapeSortVR.apk
   ```
3. On the headset: **Library → Unknown Sources → Shape Sort VR**.

---

## 3. How to play

| Action | Hands | Controllers |
|---|---|---|
| Grab / throw | Palm grab (cylinder) or pinch (cube, sphere). Release to throw. | Grip button. Release to throw. |
| Distance grab | Point your open hand at a shape and pinch/grab: it flies into your hand | Point at a shape and press grip: it flies into your hand |
| Two-handed grab | Grab the same shape with both hands | Both grips on the same shape |
| Press UI buttons | Point and pinch (ray). The wrist menu can also be poked with the other index finger | Point and trigger |
| Wrist menu | Turn your **left palm toward your face** | Turn the left controller "palm-up" toward your face (controller-driven hand) |
| Quick reset (bonus) | **Pinch with both hands and hold for 1.5 s** (a ring fills up) | — |

- **Reset Scene** sends every *loose* shape back to the table. Placed shapes, the timer and saved progress stay as they are. Use it when a shape rolls out of reach.
- **Restart Task** starts over: it empties the sockets, closes the door, resets the timer, clears saved progress and replays the voice instruction.

---

## 4. Requirements → implementation

| # | Requirement | Where / how |
|---|---|---|
| 1 | Hand tracking + controllers, auto-switch | `OVRCameraRig` + `OVRInteractionComprehensive`. Hand-tracking support is set to *Controllers and Hands* (frequency: High). The Interaction SDK switches interactor sets on its own when you put down or pick up the controllers. |
| 1 | Hand Grab snap poses on every interactable | Each shape has a `HandGrabInteractable` for each hand (`…_mirror`) with recorded `HandGrabPose`s on a **grab surface**: a cylinder grip on the cylinder, and a sphere-surface pinch on the sphere and on the cube. Each pose comes in 3 hand scales. With controllers, the controller-driven hands (*Conforming To Controller*) snap to the same poses. Each shape also has a `DistanceHandGrabInteractable` per hand and a controller `DistanceGrabInteractable`, so you can pull a shape into your hand from a distance. |
| 2 | Grabbable + throwable shapes, auto-return | `Grabbable` (throw on release) with a `GrabFreeTransformer` for one- and two-hand grabs, plus `ShapeItem`. When a shape is released outside a socket, it waits until it settles. If it comes to rest outside the `PlacementZone` trigger, or touches the floor (`ReturnSurface`), it flies back along an arc. |
| 3 | Socket validation | `ShapeSocket`. **Wrong:** red flash, error banner ("Wrong socket! The Sphere does not fit the Cube socket."), error sound + strong haptic, shape returns home. **Correct:** ease-out-back snap animation, all grab interactables turned off, success sound, socket turns **green**, particle burst. |
| 3 | All three placed | `PuzzleManager` stops the timer, `DoorController` plays the door-open animation, the "Task Completed" panel fades in (with the final time), and a voice line plays. |
| 4 | Floating dashboard | `DashboardUI`: objects remaining (`n / 3`), live timer (mm:ss), status line, **Reset** and **Restart** buttons. |
| 5 | Wrist menu | `WristMenu`: Reset Scene, Restart Task, Toggle Hand Visualization (`HandVisualToggle`). It shows and hides based on the palm normal, and its buttons are only active while it is visible. |
| 6 | Hover / grab / place / wrong / complete feedback + haptics | Hover/grab emission highlight (`MaterialPropertyBlock`). `AudioFeedback` (pooled 3D sources). `ControllerHaptics` (hover + select pulses from interactor state events). `FeedbackDirector` sends the puzzle events to sounds and haptics. |
| 7 | Room | Walls, floor, table, placement mat with labelled sockets and ghost outlines, door, instruction board, one directional light. |
| 8 | Animations | Door open (`Animator`, `DoorOpen`/`DoorClosed` clips). Snap animation (ease-out-back + scale pop). Arc return. `UIFader` fade in/out for banners, panels, wrist menu and reset ring. |
| 9 | Performance | See section 6. |

### Bonus features
- **Two-handed grab**: each `Grabbable` uses a `GrabFreeTransformer` in both its one-grab and two-grab slots, so a shape can be held, moved and turned with both hands.
- **Hand pinch to reset**: `PinchResetGesture`. Both index pinches held for 1.5 s calls *Reset Scene*. It only works in hand-tracking mode and is ignored while you are holding something.
- **Voice instruction at task start**, plus a voice line on completion.
- **Particle burst** on correct placement.
- **Save / restore progress**: `ProgressStore` (JSON in `PlayerPrefs`) saves placed shapes and elapsed time on each placement and on pause/quit. They are restored on the next launch.

---

## 5. Project structure

```
Assets/_Project/
  Scenes/ShapeSort.unity
  Prefabs/
    Shapes/      Shape_Cube, Shape_Sphere, Shape_Cylinder   (Grabbable, hand + controller grab, snap poses)
    Sockets/     Socket_Cube, Socket_Sphere, Socket_Cylinder (trigger, snap point, indicator, ghost, burst)
    Environment/ Door
  Scripts/ (assembly: ShapeSort.Runtime)
    Core/        PuzzleManager, TaskTimer, ProgressStore, ShapeType, QuestPerformanceSettings
    Interaction/ ShapeItem, ShapeSocket, PlacementZone, ReturnSurface, PinchResetGesture
    Environment/ DoorController
    Feedback/    AudioFeedback, ControllerHaptics, FeedbackDirector
    UI/          DashboardUI, WristMenu, MessageBanner, UIFader, HandVisualToggle
  Animations/    Door.controller, DoorOpen.anim, DoorClosed.anim
  Audio/         sfx_*.wav, vo_*.wav
  Materials/
```

### Architecture
- **`PuzzleManager` owns the state** (sockets filled, timer, completion, save). It exposes C# events: `TaskStarted`, `RemainingChanged`, `ShapePlaced`, `WrongPlacement`, `Notice`, `Completed`. UI, audio and haptics only *listen*, so none of them reference each other.
- **`ShapeItem`** is a small state machine (`Idle → Held → Settling → Returning / Placed`). It is driven by the Interaction SDK's `Grabbable.WhenPointerEventRaised`, so hand grab, controller grab, distance grab and two-hand grab all go through one path. Sockets ignore a shape while it is flying home, so a rejected shape is never judged again by a socket it passes on the way.
- **`ShapeSocket`** validates and owns its own visuals (indicator colour, ghost, burst). Kinematic state goes through the SDK's counted `LockKinematic/UnlockKinematic`, so it never fights `Grabbable`.
- **No `Update()` anywhere** in project code. The logic runs on SDK events, physics triggers and collisions, `IHand.WhenHandUpdated` (wrist menu, pinch gesture), and short coroutines (timer tick once per second, settle check every 0.1 s, animations).

---

## 6. Performance (target: stable 72 FPS on Quest 3)

- Android uses the **Mobile** quality level / `Mobile_RPAsset`: HDR off, 4x MSAA, no depth or opaque texture, no additional lights, 4 m shadow distance.
- Single-pass instanced stereo, Vulkan, IL2CPP/ARM64. **Fixed foveated rendering** (High, dynamic) and a **72 Hz** display are set at startup by `QuestPerformanceSettings`.
- Static room geometry is marked static (static batching). The scene uses a few simple meshes and one realtime light. Text is TextMeshPro.
- Physics fixed timestep is 1/72 s, to match the display rate.
- No per-frame scripts. Hover sounds have a cooldown, and the audio sources are pooled.

---

## 7. Notes
- The sound effects are synthesized procedurally, and the voice lines are text-to-speech. There are no third-party audio assets.
- Snap poses reuse the hand-grab poses recorded in Meta's Interaction SDK samples (cylinder grip, sphere pinch). The shapes are sized (~5 cm) to fit those poses.
