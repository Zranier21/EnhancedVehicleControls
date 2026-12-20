# 🚘 EnhancedVehicleControls (for GTAVXR)

**EnhancedVehicleControls** adds intuitive, menu-free vehicle controls to **Grand Theft Auto V** in VR, built specifically for **GTAVXR** on Quest 3 and gamepads.

Operate your headlights, convertible roof, windows, underglow neons, dome light, hood, engine shutoff, fuel tank leak, radio mute, and engine-running exit using quick multi-tap and tap-and-hold gestures—without opening a trainer menu.

## ✨ Features

- **3-State Headlight Cycle:** Switch cleanly between **OFF**, **Low Beams**, and **High Beams** regardless of the time of day.
- **Convertible Roof & Underglow Neons:** Lower or raise convertible roofs mid-motion and toggle underglow neons with dedicated gestures.
- **Windows, Hood & Interior Dome Light:** Roll windows up or down anytime, pop the hood while parked, and toggle the interior cabin light.
- **Engine Shutoff & Engine-Running Exit:** Kill the engine without leaving the driver's seat (accelerate to restart), or exit your car leaving the engine and lights running—automatically restoring **Self Radio** when you get back in.
- **Fuel Tank Leak Trigger:** Open or seal a physical fuel leak on demand (pairs seamlessly with **FuelVR**).
- **Unobtrusive VR Prompts & Auto Language:** Displays brief color-coded notifications in GTA V's native top-left help box, auto-detecting your game language (`AUTO`, `EN`, or `ES`).

## 🛠 Installation (via GTAVXR Suite)

1. Download `EnhancedVehicleControls_v1.0.0.zip` from the **Releases** tab (containing `scripts\EnhancedVehicleControls.dll` and `scripts\EnhancedVehicleControls.ini`).
2. Open **GTAVXR Suite** and go to the **Mods** section.
3. Import the `.zip` package directly through the launcher.
4. *(Optional)* Enable/disable individual actions, tune tap timings, or set your language inside `GTA V\scripts\EnhancedVehicleControls.ini`.

## 🎮 Default Controls (Quest 3 / Xbox / PlayStation)

### D-Pad Left (`L-Thumbrest + R-Stick Left` / Control `85`)
- **Tap (1x) / Hold:** Native next radio station / radio wheel.
- **Tap + Hold:** Roll all windows **Down / Up** (stopped or moving).
- **Triple Tap (3x):** Mute / Restore vehicle radio.

### D-Pad Right (`L-Thumbrest + R-Stick Right` / Control `74`)
- **Tap (1x):** 3-state headlight cycle (**OFF -> Low Beams -> High Beams**).
- **Hold:** Lower / Raise **Convertible Roof**.
- **Tap + Hold:** Toggle **Underglow Neons** ON / OFF.
- **Triple Tap (3x):** Toggle **Interior Dome Light** ON / OFF.

### D-Pad Down (`L-Thumbrest + R-Stick Down` / Control `48`)
- **Tap (1x) / Hold:** Reserved for **FuelVR** fuel gauge HUD.
- **Tap + Hold:** Open / Close **Hood (Bonnet)** while stopped.
- **Triple Tap (3x):** Turn **Engine OFF** (accelerate to restart).

### Handbrake & Exit Vehicle
- **Hold Handbrake (`Right A` / `76`) + Triple Tap `B` (`80`):** Open / Seal **Fuel Tank Leak**.
- **Tap `Y` (`75`):** Standard exit (turns engine off).
- **Double Tap `Y` or Hold `Y` (`75`):** Exit leaving **engine and headlights running**.

## ⚙ Configuration (`EnhancedVehicleControls.ini`)

- `[General]`: Set `Language` to `AUTO` (detects game language), `EN`, or `ES`.
- `[Controls]`: Remap any control ID (`LeftControl`, `RightControl`, `DownControl`, `ExitControl`, `HandbrakeControl`, `FuelLeakTapControl`).
- `[Timings]`: Adjust `MultiTapWindowMs` (`450` ms default), `HoldThresholdMs` (`520` ms default), and `StoppedSpeedThreshold`.
- `[Features_ON_OFF]`: Independently toggle `ShowHelpNotifications`, `RollAllFourWindows`, and every individual vehicle function (`true` / `false`).

## 💻 Building from Source

1. Reference `ScriptHookVDotNet3.dll`.
2. Compile `EnhancedVehicleControls.cs` as an **x64 Class Library (`.dll`)** targeting **.NET Framework 4.8**.
3. Place `EnhancedVehicleControls.dll` and `EnhancedVehicleControls.ini` inside your `GTA V\scripts\` directory.

## 📄 License

Open-source release. Feel free to use, adapt, or bundle in your VR setups with credit.

