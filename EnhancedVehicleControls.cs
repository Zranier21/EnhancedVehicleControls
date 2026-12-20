using System;
using System.Globalization;
using System.IO;
using GTA;
using GTA.Native;

public class EnhancedVehicleControls : Script
{
    private string languageMode = "AUTO";
    private int leftControl = 85;
    private int rightControl = 74;
    private int downControl = 48;
    private int exitControl = 75;
    private int handbrakeControl = 76;
    private int fuelLeakTapControl = 80;

    private int multiTapWindowMs = 450;
    private int holdThresholdMs = 520;
    private float stoppedSpeedThreshold = 0.6f;

    private bool showHelpNotifications = true;
    private bool rollAllFourWindows = true;

    private bool enableWindowsToggle = true;
    private bool enableRadioMuteToggle = true;

    private bool enableHeadlightCycle = true;
    private bool enableConvertibleRoof = true;
    private bool enableNeonToggle = true;
    private bool enableInteriorLight = true;

    private bool enableBonnetStopped = true;
    private bool enableEngineOff = true;
    private bool enableFuelLeakToggle = true;

    private bool enableExitLeaveEngineOn = true;
    private bool leaveDoorOpenOnEngineExit = false;

    private struct ButtonTracker
    {
        public bool WasPressed;
        public DateTime PressStart;
        public DateTime LastRelease;
        public int TapCount;
        public bool HoldTriggered;
        public bool PrecededByTap;
    }

    private ButtonTracker leftBtn;
    private ButtonTracker rightBtn;
    private ButtonTracker downBtn;
    private ButtonTracker exitBtn;
    private ButtonTracker leakTapBtn;

    private bool windowsDown = false;
    private bool interiorLightOn = false;
    private bool convertibleRoofOpen = false;
    private bool neonsOn = false;
    private bool fuelLeakOpen = false;
    private int headlightState = 0;
    private string savedRadioStation = "RADIO_19_USER";
    private int savedSelfRadioVeh = 0;
    private int trackedVeh = 0;

    private int keepEngineRunningVeh = 0;
    private DateTime keepEngineUntil = DateTime.MinValue;
    private DateTime blockCharWheelUntil = DateTime.MinValue;
    private bool radioWheelHeld = false;
    private string helpBannerText = null;
    private DateTime helpBannerUntil = DateTime.MinValue;

    public EnhancedVehicleControls()
    {
        LoadConfig();
        Interval = 25;
        Tick += OnTick;
    }
    private void LoadConfig()
    {
        try
        {
            string iniPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"scripts\EnhancedVehicleControls.ini");
            if (!File.Exists(iniPath))
                iniPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "EnhancedVehicleControls.ini");
            if (!File.Exists(iniPath)) return;

            string[] lines = File.ReadAllLines(iniPath);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i].Trim();
                if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("[")) continue;
                int eq = line.IndexOf('=');
                if (eq <= 0) continue;

                string key = line.Substring(0, eq).Trim();
                string val = line.Substring(eq + 1).Trim();
                bool boolVal = val.Equals("true", StringComparison.OrdinalIgnoreCase) || val == "1";

                if (key.Equals("Language", StringComparison.OrdinalIgnoreCase)) languageMode = val.ToUpperInvariant();
                else if (key.Equals("LeftControl", StringComparison.OrdinalIgnoreCase)) int.TryParse(val, out leftControl);
                else if (key.Equals("RightControl", StringComparison.OrdinalIgnoreCase)) int.TryParse(val, out rightControl);
                else if (key.Equals("DownControl", StringComparison.OrdinalIgnoreCase)) int.TryParse(val, out downControl);
                else if (key.Equals("ExitControl", StringComparison.OrdinalIgnoreCase)) int.TryParse(val, out exitControl);
                else if (key.Equals("HandbrakeControl", StringComparison.OrdinalIgnoreCase)) int.TryParse(val, out handbrakeControl);
                else if (key.Equals("FuelLeakTapControl", StringComparison.OrdinalIgnoreCase)) int.TryParse(val, out fuelLeakTapControl);
                else if (key.Equals("MultiTapWindowMs", StringComparison.OrdinalIgnoreCase)) int.TryParse(val, out multiTapWindowMs);
                else if (key.Equals("HoldThresholdMs", StringComparison.OrdinalIgnoreCase)) int.TryParse(val, out holdThresholdMs);
                else if (key.Equals("StoppedSpeedThreshold", StringComparison.OrdinalIgnoreCase))
                    float.TryParse(val, NumberStyles.Float, CultureInfo.InvariantCulture, out stoppedSpeedThreshold);
                else if (key.Equals("ShowHelpNotifications", StringComparison.OrdinalIgnoreCase)) showHelpNotifications = boolVal;
                else if (key.Equals("RollAllFourWindows", StringComparison.OrdinalIgnoreCase)) rollAllFourWindows = boolVal;
                else if (key.Equals("EnableWindowsToggle", StringComparison.OrdinalIgnoreCase)) enableWindowsToggle = boolVal;
                else if (key.Equals("EnableRadioMuteToggle", StringComparison.OrdinalIgnoreCase)) enableRadioMuteToggle = boolVal;
                else if (key.Equals("EnableHeadlightCycle", StringComparison.OrdinalIgnoreCase)) enableHeadlightCycle = boolVal;
                else if (key.Equals("EnableConvertibleRoof", StringComparison.OrdinalIgnoreCase)) enableConvertibleRoof = boolVal;
                else if (key.Equals("EnableNeonToggle", StringComparison.OrdinalIgnoreCase)) enableNeonToggle = boolVal;
                else if (key.Equals("EnableInteriorLight", StringComparison.OrdinalIgnoreCase)) enableInteriorLight = boolVal;
                else if (key.Equals("EnableBonnetStopped", StringComparison.OrdinalIgnoreCase)) enableBonnetStopped = boolVal;
                else if (key.Equals("EnableEngineOff", StringComparison.OrdinalIgnoreCase)) enableEngineOff = boolVal;
                else if (key.Equals("EnableFuelLeakToggle", StringComparison.OrdinalIgnoreCase)) enableFuelLeakToggle = boolVal;
                else if (key.Equals("EnableExitLeaveEngineOn", StringComparison.OrdinalIgnoreCase)) enableExitLeaveEngineOn = boolVal;
                else if (key.Equals("LeaveDoorOpenOnEngineExit", StringComparison.OrdinalIgnoreCase)) leaveDoorOpenOnEngineExit = boolVal;
            }
        }
        catch { }
    }

    private bool IsSpanishActive()
    {
        if (languageMode == "ES") return true;
        if (languageMode == "EN") return false;
        int gameLang = Function.Call<int>((Hash)0x2BDD44CC428A7EAE); // GET_CURRENT_LANGUAGE
        return gameLang == 5 || gameLang == 11;
    }

    private void OnTick(object sender, EventArgs e)
    {
        if (Game.IsLoading) return;

        DateTime now = DateTime.UtcNow;

        if (showHelpNotifications && helpBannerText != null && now < helpBannerUntil)
        {
            Function.Call(Hash.BEGIN_TEXT_COMMAND_DISPLAY_HELP, "STRING");
            Function.Call(Hash.ADD_TEXT_COMPONENT_SUBSTRING_PLAYER_NAME, helpBannerText);
            Function.Call(Hash.END_TEXT_COMMAND_DISPLAY_HELP, 0, false, false, -1);
        }

        if (now < blockCharWheelUntil)
            Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, 19, true);

        if (keepEngineRunningVeh > 0)
        {
            if (now < keepEngineUntil && Function.Call<bool>(Hash.DOES_ENTITY_EXIST, keepEngineRunningVeh))
            {
                Function.Call(Hash.SET_VEHICLE_ENGINE_ON, keepEngineRunningVeh, true, true, false);
                Function.Call(Hash.SET_VEHICLE_LIGHTS, keepEngineRunningVeh, 0);
            }
            else
            {
                keepEngineRunningVeh = 0;
            }
        }

        int playerPed = Function.Call<int>(Hash.PLAYER_PED_ID);
        if (playerPed <= 0 || !Function.Call<bool>(Hash.DOES_ENTITY_EXIST, playerPed) ||
            Function.Call<bool>(Hash.IS_ENTITY_DEAD, playerPed, false) ||
            !Function.Call<bool>(Hash.IS_PED_IN_ANY_VEHICLE, playerPed, false))
        {
            trackedVeh = 0;
            ResetTrackers();
            return;
        }

        int veh = Function.Call<int>(Hash.GET_VEHICLE_PED_IS_IN, playerPed, false);
        if (veh <= 0 || !Function.Call<bool>(Hash.DOES_ENTITY_EXIST, veh)) return;

        int driver = Function.Call<int>(Hash.GET_PED_IN_VEHICLE_SEAT, veh, -1);
        if (driver != playerPed) return;

        if (trackedVeh != veh)
        {
            trackedVeh = veh;
            windowsDown = false;
            interiorLightOn = false;
            headlightState = 0;
            int roofState = Function.Call<int>(Hash.GET_CONVERTIBLE_ROOF_STATE, veh);
            convertibleRoofOpen = (roofState == 1 || roofState == 2);
            neonsOn = Function.Call<bool>((Hash)0x8C4B92553E4766A5, veh, 0);
            fuelLeakOpen = (Function.Call<float>(Hash.GET_VEHICLE_PETROL_TANK_HEALTH, veh) < 650.0f);

            if (savedSelfRadioVeh == veh)
            {
                Function.Call(Hash.SET_VEH_RADIO_STATION, veh, "RADIO_19_USER");
                savedSelfRadioVeh = 0;
            }
        }

        if (!radioWheelHeld && (enableWindowsToggle || enableRadioMuteToggle))
            Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, leftControl, true);
        if (enableHeadlightCycle || enableConvertibleRoof || enableNeonToggle || enableInteriorLight)
            Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, rightControl, true);

        ProcessLeftControl(veh, now);
        ProcessRightControl(veh, now);
        ProcessDownControl(veh, now);
        if (enableFuelLeakToggle)
            ProcessFuelLeakCombo(veh, now);
        if (enableExitLeaveEngineOn)
            ProcessExitControl(playerPed, veh, now);
    }

    private void Notify(string enText, string esText, int durationMs)
    {
        if (!showHelpNotifications) return;
        helpBannerText = IsSpanishActive() ? esText : enText;
        helpBannerUntil = DateTime.UtcNow.AddMilliseconds(durationMs);
    }

    private void UpdateButtonState(ref ButtonTracker btn, int controlId, DateTime now, out int completedTaps, out bool tapHoldJustTriggered, out bool directHoldJustTriggered)
    {
        completedTaps = 0;
        tapHoldJustTriggered = false;
        directHoldJustTriggered = false;

        bool pressed = Function.Call<bool>(Hash.IS_CONTROL_PRESSED, 0, controlId) ||
                       Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, controlId);

        if (pressed && !btn.WasPressed)
        {
            bool withinWindow = (btn.TapCount > 0 && (now - btn.LastRelease).TotalMilliseconds <= multiTapWindowMs);
            if (!withinWindow)
                btn.TapCount = 0;

            btn.WasPressed = true;
            btn.PressStart = now;
            btn.HoldTriggered = false;
            btn.PrecededByTap = withinWindow;
        }
        else if (pressed && btn.WasPressed)
        {
            double heldMs = (now - btn.PressStart).TotalMilliseconds;
            if (!btn.HoldTriggered && heldMs >= holdThresholdMs)
            {
                btn.HoldTriggered = true;
                if (btn.PrecededByTap)
                    tapHoldJustTriggered = true;
                else
                    directHoldJustTriggered = true;

                btn.TapCount = 0;
                btn.PrecededByTap = false;
            }
        }
        else if (!pressed && btn.WasPressed)
        {
            btn.WasPressed = false;
            btn.LastRelease = now;
            if (!btn.HoldTriggered)
            {
                btn.TapCount++;
                if (btn.TapCount >= 3)
                {
                    completedTaps = 3;
                    btn.TapCount = 0;
                }
            }
        }
        else if (!pressed && btn.TapCount > 0)
        {
            if ((now - btn.LastRelease).TotalMilliseconds > multiTapWindowMs)
            {
                completedTaps = btn.TapCount;
                btn.TapCount = 0;
            }
        }
    }
    private void ProcessLeftControl(int veh, DateTime now)
    {
        int taps;
        bool tapHold;
        bool directHold;
        UpdateButtonState(ref leftBtn, leftControl, now, out taps, out tapHold, out directHold);

        if (directHold)
            radioWheelHeld = true;
        if (!leftBtn.WasPressed)
            radioWheelHeld = false;

        if (tapHold && enableWindowsToggle)
        {
            windowsDown = !windowsDown;
            int count = rollAllFourWindows ? 4 : 2;
            for (int w = 0; w < count; w++)
            {
                if (windowsDown)
                    Function.Call(Hash.ROLL_DOWN_WINDOW, veh, w);
                else
                    Function.Call(Hash.ROLL_UP_WINDOW, veh, w);
            }
            Notify(
                windowsDown ? "Windows: ~g~Down~w~" : "Windows: ~c~Up~w~",
                windowsDown ? "Ventanillas: ~g~Bajadas~w~" : "Ventanillas: ~c~Subidas~w~",
                1200);
            return;
        }

        if (taps == 1)
        {
            int maxStations = Function.Call<int>(Hash.GET_NUM_UNLOCKED_RADIO_STATIONS);
            int curIdx = Function.Call<int>(Hash.GET_PLAYER_RADIO_STATION_INDEX);
            if (maxStations > 0)
                Function.Call(Hash.SET_RADIO_TO_STATION_INDEX, (curIdx + 1) % maxStations);
            return;
        }

        if (taps == 3 && enableRadioMuteToggle)
        {
            string current = Function.Call<string>(Hash.GET_PLAYER_RADIO_STATION_NAME);
            if (!string.IsNullOrEmpty(current) && !current.Equals("OFF", StringComparison.OrdinalIgnoreCase))
            {
                savedRadioStation = current;
                Function.Call(Hash.SET_VEH_RADIO_STATION, veh, "OFF");
                Notify("Radio: ~r~OFF~w~", "Radio: ~r~Apagada~w~", 1200);
            }
            else
            {
                string restore = string.IsNullOrEmpty(savedRadioStation) ? "RADIO_19_USER" : savedRadioStation;
                Function.Call(Hash.SET_VEH_RADIO_STATION, veh, restore);
                Notify("Radio: ~g~ON~w~", "Radio: ~g~Encendida~w~", 1200);
            }
        }
    }

    private void ProcessRightControl(int veh, DateTime now)
    {
        int taps;
        bool tapHold;
        bool directHold;
        UpdateButtonState(ref rightBtn, rightControl, now, out taps, out tapHold, out directHold);

        if (directHold && enableConvertibleRoof)
        {
            if (Function.Call<bool>(Hash.IS_VEHICLE_A_CONVERTIBLE, veh, false))
            {
                convertibleRoofOpen = !convertibleRoofOpen;
                if (convertibleRoofOpen)
                {
                    Function.Call(Hash.LOWER_CONVERTIBLE_ROOF, veh, false);
                    Notify("Convertible roof: ~g~Opening~w~", "Capota: ~g~Abriendo~w~", 1300);
                }
                else
                {
                    Function.Call(Hash.RAISE_CONVERTIBLE_ROOF, veh, false);
                    Notify("Convertible roof: ~c~Closing~w~", "Capota: ~c~Cerrando~w~", 1300);
                }
            }
            return;
        }

        if (tapHold && enableNeonToggle)
        {
            neonsOn = !neonsOn;
            for (int n = 0; n < 4; n++)
            {
                Function.Call((Hash)0x2AA720E4287BF269, veh, n, neonsOn);
            }
            Notify(
                neonsOn ? "Underglow neons: ~g~ON~w~" : "Underglow neons: ~c~OFF~w~",
                neonsOn ? "Neones inferiores: ~g~ON~w~" : "Neones inferiores: ~c~OFF~w~",
                1200);
            return;
        }

        if (taps == 3 && enableInteriorLight)
        {
            interiorLightOn = !interiorLightOn;
            Function.Call(Hash.SET_VEHICLE_INTERIORLIGHT, veh, interiorLightOn);
            Notify(
                interiorLightOn ? "Interior light: ~g~ON~w~" : "Interior light: ~c~OFF~w~",
                interiorLightOn ? "Luz interior: ~g~ON~w~" : "Luz interior: ~c~OFF~w~",
                1200);
            return;
        }

        if (taps == 1 && enableHeadlightCycle)
        {
            headlightState = (headlightState + 1) % 3;
            if (headlightState == 0)
            {
                Function.Call(Hash.SET_VEHICLE_LIGHTS, veh, 1);
                Function.Call(Hash.SET_VEHICLE_FULLBEAM, veh, false);
                Notify("Lights: ~c~OFF~w~", "Luces: ~c~Apagadas~w~", 1200);
            }
            else if (headlightState == 1)
            {
                Function.Call(Hash.SET_VEHICLE_LIGHTS, veh, 2);
                Function.Call(Hash.SET_VEHICLE_FULLBEAM, veh, false);
                Notify("Lights: ~g~Low Beams~w~", "Luces: ~g~Cortas~w~", 1200);
            }
            else
            {
                Function.Call(Hash.SET_VEHICLE_LIGHTS, veh, 2);
                Function.Call(Hash.SET_VEHICLE_FULLBEAM, veh, true);
                Notify("Lights: ~o~High Beams~w~", "Luces: ~o~Largas~w~", 1200);
            }
        }
    }

    private void ProcessDownControl(int veh, DateTime now)
    {
        if (downBtn.PrecededByTap && downBtn.WasPressed)
            blockCharWheelUntil = now.AddMilliseconds(800);

        int taps;
        bool tapHold;
        bool directHold;
        UpdateButtonState(ref downBtn, downControl, now, out taps, out tapHold, out directHold);

        if (tapHold && enableBonnetStopped)
        {
            blockCharWheelUntil = now.AddMilliseconds(1200);
            float speed = Function.Call<float>(Hash.GET_ENTITY_SPEED, veh);
            if (speed < stoppedSpeedThreshold)
            {
                float angle = Function.Call<float>(Hash.GET_VEHICLE_DOOR_ANGLE_RATIO, veh, 4);
                if (angle > 0.1f)
                {
                    Function.Call(Hash.SET_VEHICLE_DOOR_SHUT, veh, 4, false);
                    Notify("Bonnet: ~c~Closed~w~", "Capo: ~c~Cerrado~w~", 1200);
                }
                else
                {
                    Function.Call(Hash.SET_VEHICLE_DOOR_OPEN, veh, 4, false, false);
                    Notify("Bonnet: ~g~Opened~w~", "Capo: ~g~Abierto~w~", 1200);
                }
            }
            return;
        }

        if (taps == 3 && enableEngineOff)
        {
            Function.Call(Hash.SET_VEHICLE_ENGINE_ON, veh, false, true, true);
            Notify(
                "Engine: ~r~OFF~w~ (Accelerate to start)",
                "Motor: ~r~Apagado~w~ (Acelera para arrancar)",
                1500);
        }
    }

    private void ProcessFuelLeakCombo(int veh, DateTime now)
    {
        bool holdingHandbrake = Function.Call<bool>(Hash.IS_CONTROL_PRESSED, 0, handbrakeControl) ||
                                Function.Call<bool>(Hash.IS_DISABLED_CONTROL_PRESSED, 0, handbrakeControl);

        if (!holdingHandbrake)
        {
            leakTapBtn = new ButtonTracker();
            return;
        }

        Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, fuelLeakTapControl, true);

        int taps;
        bool tapHold;
        bool directHold;
        UpdateButtonState(ref leakTapBtn, fuelLeakTapControl, now, out taps, out tapHold, out directHold);

        if (taps == 3)
        {
            fuelLeakOpen = !fuelLeakOpen;
            if (fuelLeakOpen)
            {
                Function.Call(Hash.SET_VEHICLE_PETROL_TANK_HEALTH, veh, 450.0f);
                Notify("Fuel tank leak: ~r~OPEN~w~", "Fuga de deposito: ~r~ABIERTA~w~", 1400);
            }
            else
            {
                Function.Call(Hash.SET_VEHICLE_PETROL_TANK_HEALTH, veh, 1000.0f);
                Notify("Fuel tank leak: ~g~SEALED~w~", "Fuga de deposito: ~g~SELLADA~w~", 1400);
            }
        }
    }

    private void ProcessExitControl(int playerPed, int veh, DateTime now)
    {
        Function.Call(Hash.DISABLE_CONTROL_ACTION, 0, exitControl, true);

        int taps;
        bool tapHold;
        bool directHold;
        UpdateButtonState(ref exitBtn, exitControl, now, out taps, out tapHold, out directHold);

        if (directHold || tapHold || taps >= 2)
        {
            string station = Function.Call<string>(Hash.GET_PLAYER_RADIO_STATION_NAME);
            if (!string.IsNullOrEmpty(station) && station.Equals("RADIO_19_USER", StringComparison.OrdinalIgnoreCase))
            {
                savedSelfRadioVeh = veh;
            }

            int leaveFlags = leaveDoorOpenOnEngineExit ? 256 : 0;
            keepEngineRunningVeh = veh;
            keepEngineUntil = now.AddSeconds(3.5);
            Function.Call(Hash.SET_VEHICLE_ENGINE_ON, veh, true, true, false);
            Function.Call(Hash.TASK_LEAVE_VEHICLE, playerPed, veh, leaveFlags);
            Notify("Exiting with ~g~engine running~w~", "Saliendo con ~g~motor encendido~w~", 1400);
            ResetTrackers();
        }
        else if (taps == 1)
        {
            Function.Call(Hash.TASK_LEAVE_VEHICLE, playerPed, veh, 0);
            ResetTrackers();
        }
    }

    private void ResetTrackers()
    {
        leftBtn = new ButtonTracker();
        rightBtn = new ButtonTracker();
        downBtn = new ButtonTracker();
        exitBtn = new ButtonTracker();
        leakTapBtn = new ButtonTracker();
        radioWheelHeld = false;
    }
}
