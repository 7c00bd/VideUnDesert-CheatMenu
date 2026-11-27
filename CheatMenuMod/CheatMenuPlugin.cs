using System;
using System.Collections.Generic;
using BepInEx;
using BepInEx.Unity.Mono;
using HarmonyLib;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using VideUnDesert.Core;
using VideUnDesert.DebugTools;
using VideUnDesert.Gameplay;
using VideUnDesert.Player;
using VideUnDesert.Progression;
using VideUnDesert.UI;

namespace VideUnDesertCheatMenu
{
    [BepInPlugin("com.videundesert.cheatmenu", "Vide Un Desert Cheat Menu", "4.0.0")]
    public class CheatMenuPlugin : BaseUnityPlugin
    {
        private enum Tab
        {
            Economie,
            Joueur,
            Outils,
            Usine,
            Monde,
            Sable,
            Misc,
            Reglages
        }

        private readonly UiTheme theme = new UiTheme();
        private Harmony harmony;

        private bool showMenu;
        private Tab currentTab = Tab.Economie;
        private Rect windowRect = new Rect(30f, 30f, 790f, 600f);
        private bool isDragging;
        private Vector2 dragOffset;

        private Vector2 mainScroll;
        private Vector2 toolsScroll;
        private Vector2 structuresScroll;
        private Vector2 bonusScroll;

        private string statusMessage = "Pret · F1 Menu · F2 Freecam · F3 Foreuse · F4 Dune";
        private float toastTimer;

        // Reglages
        private bool showMiniHud = true;
        private bool extraHotkeys = true;
        private float uiScale = 1.0f;

        // Economie
        private string customAmountStr = "100000";

        // Joueur & Vol
        private bool flyMode;
        private float flySpeed = 24f;
        private bool infiniteBattery;
        private float speedMultiplier = 1f;
        private float jumpMultiplier = 1f;
        private float gravityValue = -1f;
        private float interactRangeMultiplier = 1f;
        private float customFov = -1f;
        private float timeScale = 1f;

        // Outils & Pelleteuse
        private float toolRadiusMult = 1f;
        private float toolSpeedMult = 1f;
        private float toolRangeMult = 1f;
        private bool toolZeroEnergy;
        private bool toolNoCooldown;
        private float machineSpeedMult = 1f;
        private float machineBucketMult = 1f;
        private bool instantMachineCycle;
        private string bonusAmountStr = "5";

        // Usine & Ouvriers illimites
        internal static bool UnlimitedSlotsEnabled;
        internal static bool PlaceAnywhereEnabled;
        private bool unlimitedWorkersEnabled;
        private float workerSpeedMult = 1f;
        private float workerLoadMult = 1f;

        // Sable & Partie
        private string customGrainsStr = "1000000";
        private float laserRadius = 12f;
        private float laserVolume = 800f;
        private bool confirmClearDesert;
        private float confirmClearUntil;
        private bool confirmNewGame;
        private float confirmNewGameUntil;

        // Misc & Fun
        private float playerScale = 1f;
        private float toolScale = 1f;
        private float workerScale = 1f;
        private float marcelScale = 1f;
        private float moundRadius = 10f;
        private float moundHeight = 5f;
        private bool autoDigAura;
        private float autoDigRadius = 6f;
        private bool bounceMode;
        private bool drunkCam;
        private bool meteorShower;
        private bool scarabSpam;
        private bool infiniteFever;
        private bool autoSell;
        private bool fastDayNight;
        private bool freezeTime;
        private bool bigHeadMode;
        private bool spinChaos;
        private bool discoSky;
        private bool giftRain;
        private int modelTargetIdx;
        private CustomModelKind marcelModel = CustomModelKind.Original;
        private CustomModelKind workerModel = CustomModelKind.Original;
        private CustomModelKind playerModel = CustomModelKind.Original;
        private string selectedObjPath;
        private int lastStyledWorkerCount;
        private string customSpeechStr = "TUNG TUNG TUNG SAHUR !!";
        private float chaosTimer;
        private float giftRainTimer;
        private float autoSellTimer;
        private bool ambientCaptured;
        private Color baseAmbientLight;
        private Color baseFogColor;

        // Backups
        private struct ToolBackup
        {
            public float radius, range, litersPerAction, actionsPerSecond, litersPerSecond, energyPerSecond, useDuration;
        }

        private struct MachineBackup
        {
            public float bucketLiters, capacityLiters, driveSpeed, reverseSpeed, swingSpeed, digRadius;
            public float plungeSeconds, crowdSeconds, liftSeconds, dumpSeconds, returnSeconds;
        }

        private bool playerDefaultsCaptured;
        private float baseWalkSpeed, baseSprintSpeed, baseJumpSpeed, baseGravity, baseInteractRange, baseFov;

        private bool crewDefaultsCaptured;
        private int baseMaxWorkers;
        private float baseCrewWalk, baseCrewLoaded, baseCrewDig, baseCrewLoadLiters, baseCrewStrokeLiters;

        private readonly Dictionary<string, ToolBackup> toolBackups = new Dictionary<string, ToolBackup>();
        private readonly Dictionary<string, MachineBackup> machineBackups = new Dictionary<string, MachineBackup>();
        internal static readonly Dictionary<Stat, float> CustomStatBonuses = new Dictionary<Stat, float>();

        // Scene refs
        private PlayerInputReader cachedInput;
        private PlayerLook cachedLook;
        private PlayerMotor cachedMotor;
        private PauseMenu cachedPause;
        private ShopPanel cachedShop;
        private HudController cachedHud;
        private bool prevGameplayEnabled = true;
        private bool prevLookEnabled = true;
        private CursorLockMode prevLockMode = CursorLockMode.Locked;
        private bool prevCursorVisible;

        private float fpsSmooth = 60f;

        private void Awake()
        {
            harmony = new Harmony("com.videundesert.cheatmenu");

            PatchMethod(typeof(Bonus), "Get", nameof(BonusGetPostfix));
            PatchMethod(typeof(CinemachineBrain), "LateUpdate", nameof(BrainLateUpdatePostfix));
            PatchMethod(typeof(Structures), "Slots", nameof(StructuresSlotsPostfix));
            PatchMethod(typeof(StructureSite), "CanPlace", nameof(CanPlacePostfix));
            PatchMethod(typeof(StructureSite), "CanPlaceBelt", nameof(CanPlaceBeltPostfix));

            Logger.LogInfo("VideUnDesert Cheat Menu v4.0 charge !");
        }

        private void PatchMethod(Type targetType, string methodName, string postfixName)
        {
            var target = AccessTools.Method(targetType, methodName);
            var postfix = AccessTools.Method(typeof(CheatMenuPlugin), postfixName);
            if (target != null && postfix != null)
            {
                harmony.Patch(target, postfix: new HarmonyMethod(postfix));
            }
        }

        private static void BonusGetPostfix(Stat stat, ref float __result)
        {
            if (CustomStatBonuses.TryGetValue(stat, out float extra)) __result += extra;
        }

        private static void BrainLateUpdatePostfix(CinemachineBrain __instance)
        {
            MiscExploits.ApplyThirdPersonPostCinemachine(__instance);
        }

        private static void StructuresSlotsPostfix(ref int __result)
        {
            if (UnlimitedSlotsEnabled) __result = 9999;
        }

        private static void CanPlacePostfix(ref string reason, ref bool __result)
        {
            if (PlaceAnywhereEnabled)
            {
                reason = null;
                __result = true;
            }
        }

        private static void CanPlaceBeltPostfix(ref string reason, ref bool __result)
        {
            if (PlaceAnywhereEnabled)
            {
                reason = null;
                __result = true;
            }
        }

        private void Update()
        {
            float dt = Time.unscaledDeltaTime;
            if (dt > 0.0001f) fpsSmooth = Mathf.Lerp(fpsSmooth, 1f / dt, 0.1f);
            if (toastTimer > 0f) toastTimer -= dt;
            if (confirmClearDesert && Time.unscaledTime > confirmClearUntil) confirmClearDesert = false;
            if (confirmNewGame && Time.unscaledTime > confirmNewGameUntil) confirmNewGame = false;

            var kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.f1Key.wasPressedThisFrame || kb.insertKey.wasPressedThisFrame)
                {
                    ToggleMenu();
                }
                else if (extraHotkeys && Game.State != null)
                {
                    if (kb.f2Key.wasPressedThisFrame) ToggleFreecam();
                    else if (kb.f3Key.wasPressedThisFrame) DigAtCrosshair();
                    else if (kb.f4Key.wasPressedThisFrame) SpawnMoundAtCrosshair();
                    else if (kb.f5Key.wasPressedThisFrame)
                    {
                        var mode = MiscExploits.CyclePerspective();
                        Notify(mode == CameraPerspective.FirstPerson
                            ? "Vue : 1ere personne"
                            : (mode == CameraPerspective.ThirdPersonBack ? "Vue : 3eme personne (Dos)" : "Vue : 3eme personne (Face)"));
                    }
                }
            }

            if (Game.State != null)
            {
                TickContinuousCheats(dt);
                RefreshSceneReferences();
                bool menuBlocking = showMenu
                    || MiscExploits.FreecamEnabled
                    || (cachedPause != null && cachedPause.IsOpen)
                    || (cachedShop != null && cachedShop.IsOpen);
                WeaponsMod.Tick(dt, menuBlocking);
            }
        }

        private void TickContinuousCheats(float dt)
        {
            if (MiscExploits.FreecamEnabled)
            {
                MiscExploits.UpdateFreecam(dt, showMenu);
            }
            else if (flyMode && !showMenu)
            {
                UpdateFlyMovement(dt);
            }

            if (infiniteBattery && Game.State.battery < 1f) Game.State.battery = 1f;
            if (infiniteFever && Game.State.feverSeconds < 25f) Game.State.feverSeconds = 30f;

            if (DayCycle.Instance != null)
            {
                if (freezeTime) DayCycle.Instance.Held = true;
                else if (fastDayNight) DayCycle.Instance.AddHours(dt * 8f);
            }

            RefreshSceneReferences();

            if (drunkCam && cachedLook != null && !MiscExploits.FreecamEnabled)
            {
                float t = Time.time;
                cachedLook.SetFeel(Mathf.Sin(t * 2.2f) * 0.18f, Mathf.Sin(t * 1.7f) * 14f, 0f);
            }

            if (bounceMode && cachedMotor != null && cachedMotor.Grounded && !flyMode && !MiscExploits.FreecamEnabled)
            {
                cachedMotor.Nudge(Vector3.up * 0.25f);
                var vert = AccessTools.Field(typeof(PlayerMotor), "vertical");
                vert?.SetValue(cachedMotor, 18f);
            }

            if (autoDigAura && cachedMotor != null && SandField.Instance != null)
            {
                SandField.Instance.Remove(cachedMotor.transform.position, autoDigRadius, 120f * dt);
            }

            if (autoSell)
            {
                autoSellTimer += dt;
                if (autoSellTimer >= 0.35f)
                {
                    autoSellTimer = 0f;
                    if (Game.State.carriedGrains > 1.0)
                    {
                        DebugActions.Sell(Game.State.carriedGrains);
                        Game.State.carriedGrains = 0;
                        Game.State.NotifyChanged();
                    }
                }
            }

            if (meteorShower || scarabSpam)
            {
                chaosTimer += dt;
                if (chaosTimer >= 0.85f)
                {
                    chaosTimer = 0f;
                    if (meteorShower && Happenings.Instance != null && cachedMotor != null)
                    {
                        Vector2 rnd = UnityEngine.Random.insideUnitCircle * 38f;
                        Happenings.Instance.StartMeteor(cachedMotor.transform.position + new Vector3(rnd.x, 0f, rnd.y));
                    }
                    if (scarabSpam && Happenings.Instance != null)
                    {
                        if (Happenings.Instance.ActiveScarab != null) Happenings.Instance.Catch();
                        Happenings.Instance.SpawnScarab();
                    }
                }
            }

            if (giftRain)
            {
                giftRainTimer += dt;
                if (giftRainTimer >= 1.2f)
                {
                    giftRainTimer = 0f;
                    DebugActions.AddGift();
                }
            }

            if (spinChaos)
            {
                float spinAngle = 360f * dt;
                if (Merchant.Instance != null) Merchant.Instance.transform.Rotate(0f, spinAngle, 0f);
                if (Excavator.Instance != null) Excavator.Instance.transform.Rotate(0f, spinAngle * 0.7f, 0f);
                if (Crew.Instance != null)
                {
                    foreach (var w in Crew.Instance.Workers)
                        if (w != null) w.transform.Rotate(0f, spinAngle * 1.4f, 0f);
                }
            }

            if (discoSky)
            {
                if (!ambientCaptured)
                {
                    baseAmbientLight = RenderSettings.ambientLight;
                    baseFogColor = RenderSettings.fogColor;
                    ambientCaptured = true;
                }
                Color rgb = Color.HSVToRGB(Mathf.Repeat(Time.time * 0.45f, 1f), 0.75f, 1f);
                RenderSettings.ambientLight = rgb;
                RenderSettings.fogColor = rgb * 0.65f;
            }

            // Applique automatiquement le modele aux nouveaux ouvriers embauches
            if (workerModel != CustomModelKind.Original && Crew.Instance != null && Crew.Instance.Workers.Count != lastStyledWorkerCount)
            {
                lastStyledWorkerCount = Crew.Instance.Workers.Count;
                foreach (var w in Crew.Instance.Workers)
                {
                    if (w != null) ModelChanger.ApplyModel(w.transform, workerModel, selectedObjPath);
                }
            }
        }

        private void LateUpdate()
        {
            if (!showMenu) return;
            Cursor.visible = true;
            Cursor.lockState = CursorLockMode.None;
            if (cachedLook != null && cachedLook.enabled) cachedLook.enabled = false;
        }

        private void OnDestroy()
        {
            if (showMenu) SetMenuOpen(false);
            if (flyMode) SetFlyMode(false);
            WeaponsMod.CleanupAll();
            MiscExploits.Cleanup();
            RestoreAllModifiers();
            harmony?.UnpatchSelf();
            theme.Dispose();
        }

        private void ToggleMenu() => SetMenuOpen(!showMenu);

        private void ToggleFreecam()
        {
            if (flyMode) SetFlyMode(false);
            MiscExploits.SetFreecam(!MiscExploits.FreecamEnabled);
            Notify(MiscExploits.FreecamEnabled
                ? "Freecam activee (ZQSD · Espace/Ctrl · Shift turbo · Molette vitesse)"
                : "Freecam desactivee.");
        }

        private void SetMenuOpen(bool open)
        {
            if (showMenu == open) return;
            showMenu = open;
            DebugState.MenuOpen = open;
            RefreshSceneReferences();

            if (open)
            {
                prevCursorVisible = Cursor.visible;
                prevLockMode = Cursor.lockState;
                if (cachedInput != null)
                {
                    prevGameplayEnabled = cachedInput.GameplayEnabled;
                    cachedInput.GameplayEnabled = false;
                }
                if (cachedLook != null)
                {
                    prevLookEnabled = cachedLook.enabled;
                    cachedLook.enabled = false;
                }
                Cursor.visible = true;
                Cursor.lockState = CursorLockMode.None;
            }
            else if (!MiscExploits.FreecamEnabled)
            {
                bool pauseOpen = cachedPause != null && cachedPause.IsOpen;
                if (!pauseOpen)
                {
                    if (cachedInput != null) cachedInput.GameplayEnabled = prevGameplayEnabled;
                    if (cachedLook != null) cachedLook.enabled = prevLookEnabled;
                    Cursor.visible = prevCursorVisible;
                    Cursor.lockState = prevLockMode;
                }
            }
        }

        private void RefreshSceneReferences()
        {
            if (cachedInput == null) cachedInput = FindAnyObjectByType<PlayerInputReader>();
            if (cachedLook == null) cachedLook = FindAnyObjectByType<PlayerLook>();
            if (cachedMotor == null) cachedMotor = FindAnyObjectByType<PlayerMotor>();
            if (cachedPause == null) cachedPause = FindAnyObjectByType<PauseMenu>();
            if (cachedShop == null) cachedShop = FindAnyObjectByType<ShopPanel>();
            if (cachedHud == null) cachedHud = FindAnyObjectByType<HudController>();
        }

        private void SetFlyMode(bool enabled)
        {
            if (enabled && MiscExploits.FreecamEnabled) MiscExploits.SetFreecam(false);
            RefreshSceneReferences();
            if (cachedMotor == null) { flyMode = false; Notify("Joueur introuvable."); return; }

            flyMode = enabled;
            cachedMotor.enabled = !enabled;
            var cc = cachedMotor.GetComponent<CharacterController>();
            if (cc != null) cc.enabled = !enabled;
            Notify(enabled ? "Mode Vol / Noclip actif." : "Mode Vol desactive.");
        }

        private void UpdateFlyMovement(float dt)
        {
            RefreshSceneReferences();
            if (cachedMotor == null) return;
            var kb = Keyboard.current;
            if (kb == null) return;

            Transform cam = Camera.main != null ? Camera.main.transform : cachedMotor.transform;
            Vector3 dir = Vector3.zero;
            if (kb.wKey.isPressed || kb.zKey.isPressed || kb.upArrowKey.isPressed) dir += cam.forward;
            if (kb.sKey.isPressed || kb.downArrowKey.isPressed) dir -= cam.forward;
            if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) dir += cam.right;
            if (kb.aKey.isPressed || kb.qKey.isPressed || kb.leftArrowKey.isPressed) dir -= cam.right;
            if (kb.spaceKey.isPressed) dir += Vector3.up;
            if (kb.leftCtrlKey.isPressed || kb.cKey.isPressed) dir += Vector3.down;

            if (dir.sqrMagnitude > 0.001f)
            {
                float mult = kb.leftShiftKey.isPressed ? 2.5f : 1f;
                cachedMotor.transform.position += dir.normalized * (flySpeed * mult * dt);
            }
        }

        private void OnGUI()
        {
            theme.EnsureInitialized();

            Matrix4x4 prevMatrix = GUI.matrix;
            if (!Mathf.Approximately(uiScale, 1f))
            {
                GUI.matrix = Matrix4x4.Scale(new Vector3(uiScale, uiScale, 1f));
            }

            var prevScroll = GUI.skin.verticalScrollbar;
            var prevThumb = GUI.skin.verticalScrollbarThumb;
            GUI.skin.verticalScrollbar = theme.ScrollbarStyle;
            GUI.skin.verticalScrollbarThumb = theme.ScrollbarThumbStyle;

            if (showMiniHud) DrawMiniHud();
            if (showMenu) DrawFramelessMenu();

            GUI.skin.verticalScrollbar = prevScroll;
            GUI.skin.verticalScrollbarThumb = prevThumb;
            GUI.matrix = prevMatrix;
        }

        private void DrawMiniHud()
        {
            float sw = Screen.width / uiScale;
            float w = 232f;
            float h = Game.State != null ? 64f : 42f;
            Rect r = new Rect(sw - w - 14f, 14f, w, h);

            GUILayout.BeginArea(r, theme.MiniHudStyle);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Vide un Desert · F1", theme.SectionTitleStyle);
            GUILayout.FlexibleSpace();
            GUILayout.Label($"{fpsSmooth:0} fps", theme.MutedLabelStyle);
            GUILayout.EndHorizontal();

            if (Game.State != null)
            {
                var tags = new List<string>();
                if (MiscExploits.FreecamEnabled) tags.Add("Freecam");
                if (flyMode) tags.Add("Vol");
                if (MiscExploits.ThirdPersonEnabled) tags.Add(MiscExploits.Perspective == CameraPerspective.ThirdPersonFront ? "3e Face" : "3e Dos");
                if (WeaponsMod.CurrentWeapon != WtfWeaponKind.None) tags.Add("Arme");
                if (autoDigAura) tags.Add("Aura");
                if (infiniteBattery) tags.Add("Bat ∞");

                string baseInfo = $"{Game.EmptiedRatio * 100.0:0.0}% vide · {Game.State.money:N0} sous";
                GUILayout.Label(tags.Count > 0 ? $"{baseInfo} [{string.Join(", ", tags)}]" : baseInfo, theme.MutedLabelStyle);
            }
            GUILayout.EndArea();
        }

        private void DrawFramelessMenu()
        {
            HandleWindowDrag();
            ClampWindowToScreen();

            GUI.BeginGroup(windowRect, theme.WindowStyle);
            GUILayout.BeginArea(new Rect(0f, 0f, windowRect.width, windowRect.height));

            // Header
            GUILayout.BeginHorizontal(theme.HeaderStyle);
            GUILayout.Label("Vide un Desert", theme.TitleStyle);
            GUILayout.Label("v4.0", theme.BadgeStyle, GUILayout.Width(38f));
            GUILayout.Space(10f);
            GUILayout.Label("F1 Menu · F2 Freecam · F3 Foreuse · F4 Dune · F5 Vue", theme.MutedLabelStyle);
            GUILayout.FlexibleSpace();
            if (GUILayout.Button("Sauvegarder", theme.ButtonStyle, GUILayout.Width(96f))) SaveNow();
            if (GUILayout.Button("×", theme.CloseButtonStyle, GUILayout.Width(30f))) SetMenuOpen(false);
            GUILayout.EndHorizontal();
            theme.DrawDivider();

            // Stats Strip
            DrawStatsStrip();
            theme.DrawDivider();

            // Split Sidebar + Content
            GUILayout.BeginHorizontal(GUILayout.ExpandHeight(true));
            DrawSidebar();

            GUILayout.BeginVertical(GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            GUILayout.Space(8f);
            mainScroll = GUILayout.BeginScrollView(mainScroll, GUILayout.ExpandWidth(true), GUILayout.ExpandHeight(true));
            GUILayout.BeginHorizontal();
            GUILayout.Space(10f);
            GUILayout.BeginVertical(GUILayout.ExpandWidth(true));

            switch (currentTab)
            {
                case Tab.Economie: DrawEconomyTab(); break;
                case Tab.Joueur: DrawPlayerTab(); break;
                case Tab.Outils: DrawToolsTab(); break;
                case Tab.Usine: DrawFactoryTab(); break;
                case Tab.Monde: DrawWorldTab(); break;
                case Tab.Sable: DrawSandAndSaveTab(); break;
                case Tab.Misc: DrawMiscTab(); break;
                case Tab.Reglages: DrawConfigTab(); break;
            }

            GUILayout.EndVertical();
            GUILayout.Space(10f);
            GUILayout.EndHorizontal();
            GUILayout.EndScrollView();
            GUILayout.EndVertical();
            GUILayout.EndHorizontal();

            // Footer
            theme.DrawDivider();
            GUILayout.BeginHorizontal(theme.FooterStyle);
            GUILayout.Label(statusMessage, toastTimer > 0f ? theme.SectionTitleStyle : theme.MutedLabelStyle);
            GUILayout.EndHorizontal();

            GUILayout.EndArea();
            GUI.EndGroup();
        }

        private void HandleWindowDrag()
        {
            Event e = Event.current;
            if (e == null) return;

            Vector2 mousePos = e.mousePosition;
            Rect dragBar = new Rect(windowRect.x, windowRect.y, windowRect.width - 140f, 40f);

            if (e.type == EventType.MouseDown && e.button == 0 && dragBar.Contains(mousePos))
            {
                isDragging = true;
                dragOffset = mousePos - new Vector2(windowRect.x, windowRect.y);
                e.Use();
            }
            else if (e.type == EventType.MouseDrag && isDragging)
            {
                windowRect.x = mousePos.x - dragOffset.x;
                windowRect.y = mousePos.y - dragOffset.y;
                e.Use();
            }
            else if (e.type == EventType.MouseUp && isDragging)
            {
                isDragging = false;
            }
        }

        private void ClampWindowToScreen()
        {
            float sw = Screen.width / uiScale;
            float sh = Screen.height / uiScale;
            windowRect.x = Mathf.Clamp(windowRect.x, 0f, Mathf.Max(0f, sw - windowRect.width));
            windowRect.y = Mathf.Clamp(windowRect.y, 0f, Mathf.Max(0f, sh - windowRect.height));
        }

        private void DrawStatsStrip()
        {
            GUILayout.BeginHorizontal(theme.HeaderStyle);
            var st = Game.State;
            if (st == null)
            {
                GUILayout.Label("Charge une partie pour activer les cheats en jeu", theme.MutedLabelStyle);
            }
            else
            {
                GUILayout.Label($"Sous : {st.money:N0}", theme.StatPillStyle);
                GUILayout.Label($"Eclats : {st.eclats:N0}", theme.StatPillStyle);
                GUILayout.Label($"Grains restants : {Game.RemainingGrains:N0}", theme.StatPillStyle);
                GUILayout.Label($"Marcel Nv.{st.marcelLevel}", theme.StatPillStyle);
                GUILayout.Label($"Ouvriers : {st.workers}", theme.StatPillStyle);
            }
            GUILayout.EndHorizontal();
        }

        private void DrawSidebar()
        {
            GUILayout.BeginVertical(theme.SidebarStyle, GUILayout.Width(138f), GUILayout.ExpandHeight(true));
            DrawSideTab("Economie", Tab.Economie);
            DrawSideTab("Joueur & Freecam", Tab.Joueur);
            DrawSideTab("Outils & Pelleteuse", Tab.Outils);
            DrawSideTab("Usine & Ouvriers", Tab.Usine);
            DrawSideTab("Monde & Temps", Tab.Monde);
            DrawSideTab("Sable & Partie", Tab.Sable);
            DrawSideTab("Misc & Fun", Tab.Misc);
            GUILayout.FlexibleSpace();
            DrawSideTab("Reglages", Tab.Reglages);
            GUILayout.EndVertical();
        }

        private void DrawSideTab(string label, Tab tab)
        {
            bool active = currentTab == tab;
            if (GUILayout.Button(label, active ? theme.TabActiveStyle : theme.TabButtonStyle))
            {
                currentTab = tab;
                mainScroll = Vector2.zero;
            }
        }

        // ==================== TAB 1 : ECONOMIE ====================
        private void DrawEconomyTab()
        {
            theme.BeginCard("Argent & Eclats");
            GUILayout.BeginHorizontal();
            GUILayout.Label("Montant :", theme.LabelStyle, GUILayout.Width(65f));
            customAmountStr = GUILayout.TextField(customAmountStr, theme.TextFieldStyle, GUILayout.Width(130f));
            if (GUILayout.Button("+ Sous", theme.AccentButtonStyle))
            {
                if (TryParseNumber(customAmountStr, out double v)) RunInGame($"+{v:N0} Sous", () => DebugActions.AddMoney(v));
            }
            if (GUILayout.Button("Fixer Sous", theme.ButtonStyle))
            {
                if (TryParseNumber(customAmountStr, out double v)) RunInGame($"Sous fixes a {v:N0}", () => { Game.State.money = v; Game.State.NotifyChanged(); });
            }
            if (GUILayout.Button("+ Eclats", theme.AccentButtonStyle))
            {
                if (TryParseNumber(customAmountStr, out double v)) RunInGame($"+{v:N0} Eclats", () => DebugActions.AddEclats(v));
            }
            if (GUILayout.Button("Fixer Eclats", theme.ButtonStyle))
            {
                if (TryParseNumber(customAmountStr, out double v)) RunInGame($"Eclats fixes a {v:N0}", () => { Game.State.eclats = v; Game.State.NotifyChanged(); });
            }
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+10K Sous", theme.ButtonStyle)) RunInGame("+10K Sous", () => DebugActions.AddMoney(10000));
            if (GUILayout.Button("+1M Sous", theme.ButtonStyle)) RunInGame("+1M Sous", () => DebugActions.AddMoney(1000000));
            if (GUILayout.Button("+1B Sous", theme.ButtonStyle)) RunInGame("+1B Sous", () => DebugActions.AddMoney(1000000000));
            if (GUILayout.Button("+1K Eclats", theme.ButtonStyle)) RunInGame("+1K Eclats", () => DebugActions.AddEclats(1000));
            if (GUILayout.Button("+100K Eclats", theme.ButtonStyle)) RunInGame("+100K Eclats", () => DebugActions.AddEclats(100000));
            GUILayout.EndHorizontal();
            theme.EndCard();

            theme.BeginCard("Sac / Conteneur & Vente");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Remplir sac 100%", theme.AccentButtonStyle))
                RunInGame("Sac rempli a 100%.", () => { Game.State.carriedGrains = Game.CapacityGrains; Game.State.NotifyChanged(); });
            if (GUILayout.Button("Vendre le sac", theme.ButtonStyle))
                RunInGameFunc(() =>
                {
                    double grains = Game.State.carriedGrains > 0 ? Game.State.carriedGrains : Game.CapacityGrains;
                    double gained = DebugActions.Sell(grains);
                    Game.State.carriedGrains = 0;
                    Game.State.NotifyChanged();
                    return $"Vendu {grains:N0} grains (+{gained:N0} Sous)";
                });
            if (GUILayout.Button("Vider le sac", theme.ButtonStyle))
                RunInGame("Sac vide.", () => { Game.State.carriedGrains = 0; Game.State.NotifyChanged(); });
            GUILayout.EndHorizontal();
            theme.EndCard();

            theme.BeginCard("Progression, Marcel & Recherches");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Tout debloquer (Shop)", theme.AccentButtonStyle)) RunInGame("Tout debloque !", () => DebugActions.UnlockAll());
            if (GUILayout.Button("Toutes les recherches", theme.AccentButtonStyle)) RunInGameFunc(() => DebugActions.AllResearch());
            if (GUILayout.Button("Remplir la vitrine", theme.ButtonStyle)) RunInGameFunc(() => DebugActions.FillShowcase());
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Marcel +1 Niveau", theme.ButtonStyle)) RunInGameFunc(() => DebugActions.MarcelUp());
            if (GUILayout.Button("Marcel Niveau Max", theme.AccentButtonStyle)) RunInGameFunc(() => DebugActions.MarcelMax());
            if (GUILayout.Button("Finir les commandes", theme.ButtonStyle)) RunInGameFunc(() => DebugActions.CompleteOrders());
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+1 Cadeau", theme.ButtonStyle)) RunInGame("Cadeau ajoute.", () => DebugActions.AddGift());
            if (GUILayout.Button("+10 Cadeaux", theme.ButtonStyle)) RunInGame("+10 Cadeaux.", () => { for (int i = 0; i < 10; i++) DebugActions.AddGift(); });
            if (GUILayout.Button("Tous les Perks Marcel", theme.AccentButtonStyle))
                RunInGame("Tous les perks appliques !", () =>
                {
                    var perks = GameConfig.Instance?.marcel?.perks;
                    if (perks != null) foreach (var p in perks) if (p != null) Marcel.TakeGift(p);
                    Game.State.NotifyChanged();
                });
            GUILayout.EndHorizontal();
            theme.EndCard();
        }

        // ==================== TAB 2 : JOUEUR & FREECAM ====================
        private void DrawPlayerTab()
        {
            theme.BeginCard("Freecam & Vol / Noclip");
            bool nextFree = MiscExploits.FreecamEnabled;
            if (theme.ToggleRow("Freecam libre (F2)", ref nextFree, "ZQSD bouger · Espace/Ctrl hauteur · Shift x3 · Molette vitesse"))
                ToggleFreecam();

            if (MiscExploits.FreecamEnabled)
            {
                MiscExploits.FreecamSpeed = theme.SliderRow("Vitesse Freecam", MiscExploits.FreecamSpeed, 4f, 150f, "0");
                if (GUILayout.Button("Teleporter mon joueur sur la Freecam", theme.AccentButtonStyle))
                    RunInGameFunc(() => MiscExploits.TeleportPlayerToFreecam());
            }

            GUILayout.Space(4f);
            bool nextFly = flyMode;
            if (theme.ToggleRow("Mode Vol / Noclip joueur", ref nextFly, "Fait voler ton personnage avec ses outils"))
                SetFlyMode(nextFly);
            if (flyMode) flySpeed = theme.SliderRow("Vitesse de vol", flySpeed, 5f, 120f, "0");

            GUILayout.Space(4f);
            theme.ToggleRow("Batterie infinie", ref infiniteBattery);
            if (GUILayout.Button("Recharger batterie 100%", theme.ButtonStyle))
                RunInGame("Batterie a 100%.", () => { Game.State.battery = 1f; Game.State.NotifyChanged(); });
            theme.EndCard();

            theme.BeginCard("Physique & Camera");
            CapturePlayerDefaults();

            float nSpd = theme.SliderRow("Vitesse de deplacement", speedMultiplier, 0.5f, 15f);
            if (!Mathf.Approximately(nSpd, speedMultiplier)) { speedMultiplier = Mathf.Round(nSpd * 10f) / 10f; ApplyPlayerDefaults(); }

            float nJmp = theme.SliderRow("Puissance de saut", jumpMultiplier, 0.5f, 8f);
            if (!Mathf.Approximately(nJmp, jumpMultiplier)) { jumpMultiplier = Mathf.Round(nJmp * 10f) / 10f; ApplyPlayerDefaults(); }

            if (playerDefaultsCaptured)
            {
                if (gravityValue < 0f) gravityValue = baseGravity;
                float nGrv = theme.SliderRow("Gravite", gravityValue, 1f, 45f);
                if (!Mathf.Approximately(nGrv, gravityValue)) { gravityValue = Mathf.Round(nGrv * 10f) / 10f; ApplyPlayerDefaults(); }

                float nRng = theme.SliderRow("Portee d'interaction", interactRangeMultiplier, 1f, 10f);
                if (!Mathf.Approximately(nRng, interactRangeMultiplier)) { interactRangeMultiplier = Mathf.Round(nRng * 10f) / 10f; ApplyPlayerDefaults(); }

                if (customFov < 0f) customFov = baseFov;
                float nFov = theme.SliderRow("Champ de vision (FOV)", customFov, 50f, 125f, "0");
                if (!Mathf.Approximately(nFov, customFov)) { customFov = Mathf.Round(nFov); ApplyPlayerDefaults(); }
            }

            if (GUILayout.Button("Reinitialiser physique joueur", theme.ButtonStyle))
            {
                RestorePlayerDefaults();
                Notify("Physique reinitialisee.");
            }
            theme.EndCard();

            theme.BeginCard("Teleportations");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Point vise (Sable)", theme.AccentButtonStyle)) TeleportToCrosshair();
            if (GUILayout.Button("Marchand", theme.ButtonStyle)) RunInGame("Teleporte au marchand.", () => DebugActions.TeleportToMerchant());
            if (GUILayout.Button("Sommet le plus haut", theme.ButtonStyle))
                RunInGame("Teleporte au sommet.", () => DebugActions.Teleport(DebugActions.HighestSand(200f) + Vector3.up * 2f));
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Tresor enfoui", theme.ButtonStyle)) RunInGameFunc(() => DebugActions.GoToFind());
            if (GUILayout.Button("Cratere", theme.ButtonStyle)) RunInGameFunc(() => DebugActions.GoToCrater());
            if (GUILayout.Button("Empire", theme.ButtonStyle)) RunInGameFunc(() => DebugActions.GoToEmpire());
            GUILayout.EndHorizontal();
            theme.EndCard();
        }

        // ==================== TAB 3 : OUTILS & PELLETEUSE ====================
        private void DrawToolsTab()
        {
            theme.BeginCard("Booster les Outils (Super Pelle)");
            float nRad = theme.SliderRow("Rayon d'action", toolRadiusMult, 1f, 20f);
            float nSpd = theme.SliderRow("Debit & vitesse d'utilisation", toolSpeedMult, 1f, 30f);
            float nRng = theme.SliderRow("Portee de l'outil", toolRangeMult, 1f, 15f);
            bool changedTool = !Mathf.Approximately(nRad, toolRadiusMult)
                || !Mathf.Approximately(nSpd, toolSpeedMult)
                || !Mathf.Approximately(nRng, toolRangeMult);
            if (changedTool)
            {
                toolRadiusMult = Mathf.Round(nRad * 10f) / 10f;
                toolSpeedMult = Mathf.Round(nSpd * 10f) / 10f;
                toolRangeMult = Mathf.Round(nRng * 10f) / 10f;
                ApplyToolModifiers();
            }
            if (theme.ToggleRow("Zero consommation d'energie", ref toolZeroEnergy)) ApplyToolModifiers();
            if (theme.ToggleRow("Zero cooldown (Spam instantane)", ref toolNoCooldown)) ApplyToolModifiers();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Preset God Tool (x15)", theme.AccentButtonStyle))
            {
                toolRadiusMult = 10f;
                toolSpeedMult = 25f;
                toolRangeMult = 8f;
                toolZeroEnergy = true;
                toolNoCooldown = true;
                ApplyToolModifiers();
                Notify("Preset God Tool active !");
            }
            if (GUILayout.Button("Reinitialiser les outils", theme.ButtonStyle))
            {
                RestoreToolModifiers();
                Notify("Outils reinitialises.");
            }
            GUILayout.EndHorizontal();
            theme.EndCard();

            theme.BeginCard("Equiper Outil / Conteneur");
            var cfg = GameConfig.Instance;
            if (cfg != null)
            {
                toolsScroll = GUILayout.BeginScrollView(toolsScroll, GUILayout.Height(130f));
                if (cfg.tools != null)
                {
                    GUILayout.Label("Outils :", theme.MutedLabelStyle);
                    GUILayout.BeginHorizontal();
                    int c = 0;
                    foreach (var tool in cfg.tools)
                    {
                        if (tool == null) continue;
                        bool eq = Game.State != null && Game.State.toolId == tool.id;
                        if (GUILayout.Button(string.IsNullOrEmpty(tool.displayName) ? tool.id : tool.displayName, eq ? theme.AccentButtonStyle : theme.ButtonStyle))
                        {
                            string tid = tool.id;
                            RunInGame($"Outil : {tid}", () => { DebugActions.SetTool(tid); ApplyToolModifiers(); });
                        }
                        if (++c % 3 == 0) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
                    }
                    GUILayout.EndHorizontal();
                }

                if (cfg.containers != null)
                {
                    GUILayout.Space(4f);
                    GUILayout.Label("Conteneurs :", theme.MutedLabelStyle);
                    GUILayout.BeginHorizontal();
                    int c = 0;
                    foreach (var cont in cfg.containers)
                    {
                        if (cont == null) continue;
                        bool eq = Game.State != null && Game.State.containerId == cont.id;
                        if (GUILayout.Button(string.IsNullOrEmpty(cont.displayName) ? cont.id : cont.displayName, eq ? theme.AccentButtonStyle : theme.ButtonStyle))
                        {
                            string cid = cont.id;
                            RunInGame($"Conteneur : {cid}", () => DebugActions.SetContainer(cid));
                        }
                        if (++c % 3 == 0) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
                    }
                    GUILayout.EndHorizontal();
                }
                GUILayout.EndScrollView();
            }
            theme.EndCard();

            theme.BeginCard("Pelleteuse Boostee (Excavator)");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Debloquer Pelleteuse", theme.AccentButtonStyle)) RunInGame("Pelleteuse debloquee.", () => DebugActions.GiveMachine());
            if (GUILayout.Button("TP devant moi", theme.ButtonStyle)) TeleportExcavatorInFront();
            GUILayout.EndHorizontal();

            float mSpd = theme.SliderRow("Vitesse conduite & bras", machineSpeedMult, 1f, 12f);
            float mBkt = theme.SliderRow("Capacite godet & rayon", machineBucketMult, 1f, 50f);
            if (!Mathf.Approximately(mSpd, machineSpeedMult) || !Mathf.Approximately(mBkt, machineBucketMult))
            {
                machineSpeedMult = Mathf.Round(mSpd * 10f) / 10f;
                machineBucketMult = Mathf.Round(mBkt * 10f) / 10f;
                ApplyMachineModifiers();
            }
            if (theme.ToggleRow("Cycle de creusage instantane (0.03s)", ref instantMachineCycle, "Creuse et vide a la vitesse de l'eclair"))
                ApplyMachineModifiers();
            if (GUILayout.Button("Reinitialiser pelleteuse", theme.ButtonStyle)) { RestoreMachineModifiers(); Notify("Pelleteuse reinitialisee."); }
            theme.EndCard();

            theme.BeginCard("Bonus de Stats permanents");
            GUILayout.BeginHorizontal();
            GUILayout.Label("Valeur :", theme.LabelStyle, GUILayout.Width(58f));
            bonusAmountStr = GUILayout.TextField(bonusAmountStr, theme.TextFieldStyle, GUILayout.Width(72f));
            GUILayout.Label("Clique sur une stat :", theme.MutedLabelStyle);
            GUILayout.EndHorizontal();

            bonusScroll = GUILayout.BeginScrollView(bonusScroll, GUILayout.Height(105f));
            GUILayout.BeginHorizontal();
            int bc = 0;
            foreach (Stat st in Enum.GetValues(typeof(Stat)))
            {
                if (GUILayout.Button($"+{st} ({Bonus.Get(st):0.#})", theme.ButtonStyle))
                {
                    if (TryParseNumber(bonusAmountStr, out double amt))
                    {
                        Stat target = st;
                        RunInGame($"Bonus +{amt} sur {target}", () =>
                        {
                            CustomStatBonuses.TryGetValue(target, out float cur);
                            CustomStatBonuses[target] = cur + (float)amt;
                            Bonus.Invalidate();
                        });
                    }
                }
                if (++bc % 3 == 0) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
            }
            GUILayout.EndHorizontal();
            GUILayout.EndScrollView();
            theme.EndCard();
        }

        // ==================== TAB 4 : USINE & OUVRIERS ====================
        private void DrawFactoryTab()
        {
            theme.BeginCard("Ouvriers Illimites");
            if (theme.ToggleRow("Supprimer la limite d'ouvriers (Max 99 999)", ref unlimitedWorkersEnabled, "Permet d'embaucher autant d'ouvriers que tu veux !"))
            {
                ApplyCrewModifiers();
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+10 Ouvriers", theme.ButtonStyle)) HireUnlimited(10);
            if (GUILayout.Button("+50 Ouvriers", theme.AccentButtonStyle)) HireUnlimited(50);
            if (GUILayout.Button("+200 Ouvriers !", theme.DangerButtonStyle)) HireUnlimited(200);
            GUILayout.EndHorizontal();

            float wSpd = theme.SliderRow("Vitesse des ouvriers", workerSpeedMult, 1f, 15f);
            float wLoad = theme.SliderRow("Capacite par trajet", workerLoadMult, 1f, 25f);
            if (!Mathf.Approximately(wSpd, workerSpeedMult) || !Mathf.Approximately(wLoad, workerLoadMult))
            {
                workerSpeedMult = Mathf.Round(wSpd * 10f) / 10f;
                workerLoadMult = Mathf.Round(wLoad * 10f) / 10f;
                ApplyCrewModifiers();
            }
            if (GUILayout.Button("Reinitialiser boosts ouvriers", theme.ButtonStyle)) { RestoreCrewModifiers(); Notify("Ouvriers reinitialises."); }
            theme.EndCard();

            theme.BeginCard("Structures & Pelleteuses Automatiques Illimitees");
            theme.ToggleRow("Slots illimites (9999 structures)", ref UnlimitedSlotsEnabled, "Plus aucune limite sur les grues, drones, pompes, convoyeurs...");
            theme.ToggleRow("Placer partout sans restriction", ref PlaceAnywhereEnabled, "Ignore les collisions / zones / distances lors du placement");

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Donner structures", theme.AccentButtonStyle)) RunInGame("Structures ajoutees.", () => DebugActions.GiveStructures());
            if (GUILayout.Button("Construire un Empire", theme.AccentButtonStyle)) RunInGameFunc(() => DebugActions.BuildEmpire());
            if (GUILayout.Button("Placer une Pompe", theme.ButtonStyle)) RunInGameFunc(() => DebugActions.PlacePump());
            GUILayout.EndHorizontal();

            var sDefs = GameConfig.Instance?.structures?.definitions;
            if (sDefs != null && sDefs.Length > 0)
            {
                GUILayout.Space(4f);
                GUILayout.Label("Ajouter +20 au stock :", theme.MutedLabelStyle);
                structuresScroll = GUILayout.BeginScrollView(structuresScroll, GUILayout.Height(110f));
                GUILayout.BeginHorizontal();
                int col = 0;
                foreach (var def in sDefs)
                {
                    if (def == null) continue;
                    string lbl = string.IsNullOrEmpty(def.title) ? def.id : def.title;
                    if (GUILayout.Button($"+20 {lbl}", theme.ButtonStyle))
                    {
                        string id = def.id;
                        RunInGame($"+20 {lbl} en stock !", () =>
                        {
                            for (int i = 0; i < 20; i++) Game.State.stock.Add(id);
                            Structures.NotifyChanged();
                            Game.State.NotifyChanged();
                        });
                    }
                    if (++col % 3 == 0) { GUILayout.EndHorizontal(); GUILayout.BeginHorizontal(); }
                }
                GUILayout.EndHorizontal();
                GUILayout.EndScrollView();
            }
            theme.EndCard();
        }

        // ==================== TAB 5 : MONDE & TEMPS ====================
        private void DrawWorldTab()
        {
            theme.BeginCard("Evenements & Tresors");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Spawn Scarabee", theme.AccentButtonStyle)) RunInGameFunc(() => DebugActions.ScarabNote());
            if (GUILayout.Button("Capturer Scarabee", theme.ButtonStyle)) RunInGame("Scarabee capture.", () => Happenings.Instance?.Catch());
            if (GUILayout.Button("Exposer un Tresor", theme.ButtonStyle)) RunInGameFunc(() => DebugActions.ExposeFindNote());
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Lancer Meteorite", theme.AccentButtonStyle)) RunInGameFunc(() => DebugActions.MeteorNote());
            if (GUILayout.Button("Meteorite sur curseur", theme.ButtonStyle)) LaunchMeteorAtCrosshair();
            if (GUILayout.Button("Fievre 120s", theme.AccentButtonStyle)) RunInGame("Fievre lancee !", () => GameDirector.Instance?.StartFever(120f));
            GUILayout.EndHorizontal();
            theme.EndCard();

            theme.BeginCard("Cycle Jour / Nuit");
            if (DayCycle.Instance != null)
            {
                GUILayout.Label($"Heure actuelle : {DayCycle.Instance.Hour:0.0}h", theme.MutedLabelStyle);
                if (theme.ToggleRow("Figer l'heure", ref freezeTime)) DayCycle.Instance.Held = freezeTime;
                GUILayout.BeginHorizontal();
                if (GUILayout.Button("8h", theme.ButtonStyle)) SetHourSafe(8f);
                if (GUILayout.Button("12h", theme.ButtonStyle)) SetHourSafe(12f);
                if (GUILayout.Button("18h", theme.ButtonStyle)) SetHourSafe(18f);
                if (GUILayout.Button("23h", theme.ButtonStyle)) SetHourSafe(23f);
                if (GUILayout.Button("+2h", theme.ButtonStyle)) RunInGameFunc(() => DebugActions.AddHours(2f));
                GUILayout.EndHorizontal();
            }
            theme.EndCard();

            theme.BeginCard("Vitesse du Jeu (TimeScale)");
            GUILayout.Label($"Actuelle : x{timeScale:0.#}", theme.MutedLabelStyle);
            GUILayout.BeginHorizontal();
            foreach (float s in new[] { 0.2f, 0.5f, 1f, 2f, 5f, 10f, 25f })
            {
                if (GUILayout.Button($"x{s:0.#}", Mathf.Approximately(timeScale, s) ? theme.AccentButtonStyle : theme.ButtonStyle))
                    SetGameTimeScale(s);
            }
            GUILayout.EndHorizontal();
            theme.EndCard();
        }

        // ==================== TAB 6 : SABLE & PARTIE ====================
        private void DrawSandAndSaveTab()
        {
            theme.BeginCard("Progression & Grains de Sable");
            if (Game.State != null)
            {
                float ratio = (float)Math.Clamp(Game.EmptiedRatio, 0.0, 1.0);
                theme.ProgressBar(ratio, $"{ratio * 100.0:0.00}% vide · {Game.RemainingGrains:N0} grains restants");
            }
            else GUILayout.Label("Aucune partie active.", theme.MutedLabelStyle);

            GUILayout.Space(6f);
            GUILayout.BeginHorizontal();
            GUILayout.Label("Grains :", theme.LabelStyle, GUILayout.Width(58f));
            customGrainsStr = GUILayout.TextField(customGrainsStr, theme.TextFieldStyle, GUILayout.Width(130f));
            if (GUILayout.Button("+ Ajouter Grains", theme.AccentButtonStyle))
            {
                if (TryParseNumber(customGrainsStr, out double g)) RunInGameFunc(() => MiscExploits.AddGrainsOnly(g));
            }
            if (GUILayout.Button("- Retirer Grains", theme.ButtonStyle))
            {
                if (TryParseNumber(customGrainsStr, out double g)) RunInGameFunc(() => MiscExploits.AddGrainsOnly(-g));
            }
            GUILayout.EndHorizontal();

            GUILayout.BeginHorizontal();
            if (GUILayout.Button("+1M Grains", theme.ButtonStyle)) RunInGameFunc(() => MiscExploits.AddGrainsOnly(1_000_000));
            if (GUILayout.Button("+100M Grains", theme.ButtonStyle)) RunInGameFunc(() => MiscExploits.AddGrainsOnly(100_000_000));
            if (GUILayout.Button("Re-remplir 100% du sable", theme.AccentButtonStyle)) RunInGameFunc(() => MiscExploits.RestoreAllSand());
            GUILayout.EndHorizontal();
            theme.EndCard();

            theme.BeginCard("Sculpting : Foreuse (F3) & Dunes (F4)");
            laserRadius = theme.SliderRow("Rayon Foreuse (m)", laserRadius, 1f, 60f, "0.0");
            laserVolume = theme.SliderRow("Volume retire par tir", laserVolume, 10f, 15000f, "0");
            moundRadius = theme.SliderRow("Rayon Dune ajoutee (m)", moundRadius, 3f, 35f, "0.0");
            moundHeight = theme.SliderRow("Hauteur Dune ajoutee (m)", moundHeight, 1f, 20f, "0.0");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Creuser devant moi (F3)", theme.ButtonStyle)) DigAtCrosshair();
            if (GUILayout.Button("+ Ajouter Dune + Grains (F4)", theme.AccentButtonStyle)) SpawnMoundAtCrosshair();
            GUILayout.EndHorizontal();
            theme.EndCard();

            theme.BeginCard("Nettoyage massif");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Donner le balai", theme.ButtonStyle)) RunInGameFunc(() => DebugActions.GiveBroom());
            if (GUILayout.Button("Balayer maintenant", theme.AccentButtonStyle)) RunInGameFunc(() => DebugActions.SweepNow());
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("-25% sable", theme.ButtonStyle)) RunInGame("-25% sable.", () => DebugActions.RemoveShare(0.25f));
            if (GUILayout.Button("Reduire a 10%", theme.ButtonStyle)) RunInGameFunc(() => DebugActions.ThinTo(0.10));
            if (GUILayout.Button("Presque fini", theme.ButtonStyle)) RunInGameFunc(() => DebugActions.NearlyDone());
            if (GUILayout.Button("Laisser 1 grain", theme.ButtonStyle)) RunInGameFunc(() => DebugActions.LeaveOneGrain());
            GUILayout.EndHorizontal();

            string clearLbl = confirmClearDesert ? "Confirmer : Vider 100% du sable !" : "Vider 100% du desert instantanement";
            if (GUILayout.Button(clearLbl, theme.DangerButtonStyle))
            {
                if (!confirmClearDesert) { confirmClearDesert = true; confirmClearUntil = Time.unscaledTime + 4f; Notify("Clique encore dans les 4s pour vider le desert."); }
                else { confirmClearDesert = false; RunInGame("Desert vide !", () => SandField.Instance?.Clear()); }
            }
            theme.EndCard();

            theme.BeginCard("Gestion de la Partie");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Sauvegarder maintenant", theme.AccentButtonStyle)) SaveNow();
            if (GUILayout.Button("Retour au Menu Principal", theme.ButtonStyle)) MiscExploits.ReturnToMainMenu();
            GUILayout.EndHorizontal();

            string newGameLbl = confirmNewGame ? "Confirmer : Supprimer la save et Recommencer !" : "Recommencer une Nouvelle Partie (Reset complet)";
            if (GUILayout.Button(newGameLbl, theme.DangerButtonStyle))
            {
                if (!confirmNewGame) { confirmNewGame = true; confirmNewGameUntil = Time.unscaledTime + 4f; Notify("Clique encore dans les 4s pour tout recommencer."); }
                else { confirmNewGame = false; RestoreAllModifiers(); MiscExploits.RestartNewGame(); }
            }
            theme.EndCard();
        }

        // ==================== TAB 7 : MISC & FUN ====================
        private void DrawMiscTab()
        {
            theme.BeginCard("Changeur de Modele 3D (Marcel, Ouvriers, Joueur)");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Cible : Marcel", modelTargetIdx == 0 ? theme.AccentButtonStyle : theme.ButtonStyle)) modelTargetIdx = 0;
            if (GUILayout.Button("Cible : Ouvriers", modelTargetIdx == 1 ? theme.AccentButtonStyle : theme.ButtonStyle)) modelTargetIdx = 1;
            if (GUILayout.Button("Cible : Joueur (3e Pers)", modelTargetIdx == 2 ? theme.AccentButtonStyle : theme.ButtonStyle)) modelTargetIdx = 2;
            GUILayout.EndHorizontal();

            GUILayout.Space(4f);
            CustomModelKind activeKind = modelTargetIdx == 0 ? marcelModel : (modelTargetIdx == 1 ? workerModel : playerModel);
            GUILayout.BeginHorizontal();
            DrawModelButton("Original", CustomModelKind.Original, activeKind);
            DrawModelButton("Tung Tung Sahur", CustomModelKind.TungTungSahur, activeKind);
            DrawModelButton("Sonic", CustomModelKind.Sonic, activeKind);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            DrawModelButton("Among Us", CustomModelKind.AmongUs, activeKind);
            DrawModelButton("Steve (MC)", CustomModelKind.Steve, activeKind);
            DrawModelButton("Creeper", CustomModelKind.Creeper, activeKind);
            DrawModelButton("Statue Or", CustomModelKind.GoldStatue, activeKind);
            GUILayout.EndHorizontal();

            var objFiles = ModelChanger.ListAvailableObjFiles();
            if (objFiles.Length > 0)
            {
                GUILayout.Label("Modeles .OBJ detectes (BepInEx/plugins/models) :", theme.MutedLabelStyle);
                GUILayout.BeginHorizontal();
                foreach (string f in objFiles)
                {
                    string name = System.IO.Path.GetFileNameWithoutExtension(f);
                    if (GUILayout.Button(name, theme.ButtonStyle))
                    {
                        selectedObjPath = f;
                        ApplySelectedModel(CustomModelKind.CustomObj, f);
                    }
                }
                GUILayout.EndHorizontal();
            }
            else
            {
                GUILayout.Label("Astuce : depose tes propres .obj dans BepInEx/plugins/models/", theme.MutedLabelStyle);
            }
            theme.EndCard();

            theme.BeginCard("Faire parler Marcel & les Ouvriers");
            GUILayout.BeginHorizontal();
            customSpeechStr = GUILayout.TextField(customSpeechStr, theme.TextFieldStyle);
            if (GUILayout.Button("Marcel dit", theme.AccentButtonStyle, GUILayout.Width(92f))) MakeMarcelSpeak(customSpeechStr);
            if (GUILayout.Button("Ouvriers crient", theme.ButtonStyle, GUILayout.Width(106f))) MakeWorkersSpeak(customSpeechStr);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("TUNG TUNG SAHUR !", theme.ButtonStyle)) { customSpeechStr = "TUNG TUNG TUNG SAHUR !!"; MakeMarcelSpeak(customSpeechStr); MakeWorkersSpeak(customSpeechStr); }
            if (GUILayout.Button("GOTTA GO FAST !", theme.ButtonStyle)) { customSpeechStr = "GOTTA GO FAST !!"; MakeMarcelSpeak(customSpeechStr); MakeWorkersSpeak(customSpeechStr); }
            if (GUILayout.Button("SUS AMONG US", theme.ButtonStyle)) { customSpeechStr = "C'est toi l'imposteur !!"; MakeMarcelSpeak(customSpeechStr); MakeWorkersSpeak(customSpeechStr); }
            GUILayout.EndHorizontal();
            theme.EndCard();

            theme.BeginCard("Armes WTF (Clic Gauche pour creuser !)");
            GUILayout.BeginHorizontal();
            DrawWeaponButton("Aucune (Pelle)", WtfWeaponKind.None);
            DrawWeaponButton("Bazooka Meteorite", WtfWeaponKind.MeteorBazooka);
            DrawWeaponButton("Laser Orbital", WtfWeaponKind.OrbitalLaser);
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            DrawWeaponButton("Pistolet Trou Noir", WtfWeaponKind.BlackHoleGun);
            DrawWeaponButton("Lance-TNT", WtfWeaponKind.TntLauncher);
            DrawWeaponButton("Batte Tung Tung", WtfWeaponKind.TungTungBat);
            GUILayout.EndHorizontal();
            if (WeaponsMod.CurrentWeapon != WtfWeaponKind.None)
            {
                WeaponsMod.PowerMultiplier = theme.SliderRow("Puissance d'excavation de l'arme", WeaponsMod.PowerMultiplier, 0.5f, 8f);
            }
            theme.EndCard();

            theme.BeginCard("Camera 3eme Personne (Touche F5 comme Minecraft)");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("1ere Personne", MiscExploits.Perspective == CameraPerspective.FirstPerson ? theme.AccentButtonStyle : theme.ButtonStyle))
            {
                MiscExploits.Perspective = CameraPerspective.FirstPerson;
                MiscExploits.SetPlayerThirdPersonModel(playerModel, selectedObjPath);
            }
            if (GUILayout.Button("3e Pers (Dos)", MiscExploits.Perspective == CameraPerspective.ThirdPersonBack ? theme.AccentButtonStyle : theme.ButtonStyle))
            {
                MiscExploits.Perspective = CameraPerspective.ThirdPersonBack;
                MiscExploits.SetPlayerThirdPersonModel(playerModel, selectedObjPath);
            }
            if (GUILayout.Button("3e Pers (Face)", MiscExploits.Perspective == CameraPerspective.ThirdPersonFront ? theme.AccentButtonStyle : theme.ButtonStyle))
            {
                MiscExploits.Perspective = CameraPerspective.ThirdPersonFront;
                MiscExploits.SetPlayerThirdPersonModel(playerModel, selectedObjPath);
            }
            GUILayout.EndHorizontal();
            if (MiscExploits.ThirdPersonEnabled)
            {
                MiscExploits.ThirdPersonDistance = theme.SliderRow("Distance camera", MiscExploits.ThirdPersonDistance, 2f, 12f);
                MiscExploits.ThirdPersonHeight = theme.SliderRow("Hauteur camera", MiscExploits.ThirdPersonHeight, -0.5f, 3f);
            }
            if (theme.ToggleRow("Big Head Mode (Grosses Tetes)", ref bigHeadMode, "Agrandit la tete de Marcel et de tous les ouvriers"))
                ApplyBigHeadMode(bigHeadMode);
            if (theme.ToggleRow("Mode Toupie (Spin Chaos)", ref spinChaos, "Fait tourner Marcel, ouvriers et pelleteuse sur eux-memes")) { }
            if (theme.ToggleRow("Ciel Disco RGB", ref discoSky, "Change les couleurs de la lumiere et du brouillard en arc-en-ciel"))
            {
                if (!discoSky && ambientCaptured)
                {
                    RenderSettings.ambientLight = baseAmbientLight;
                    RenderSettings.fogColor = baseFogColor;
                }
            }
            if (theme.ToggleRow("Camera Bourree (Drunk Cam)", ref drunkCam))
            {
                if (!drunkCam && cachedLook != null) cachedLook.SetFeel(0f, 0f, 0f);
            }
            theme.EndCard();

            theme.BeginCard("Tailles & Delires");
            float nPScale = theme.SliderRow("Taille du Joueur", playerScale, 0.25f, 5f);
            if (!Mathf.Approximately(nPScale, playerScale))
            {
                playerScale = Mathf.Round(nPScale * 10f) / 10f;
                RefreshSceneReferences();
                if (cachedMotor != null) cachedMotor.transform.localScale = Vector3.one * playerScale;
            }
            float nTScale = theme.SliderRow("Taille de l'Outil en main", toolScale, 0.25f, 8f);
            if (!Mathf.Approximately(nTScale, toolScale))
            {
                toolScale = Mathf.Round(nTScale * 10f) / 10f;
                var tvm = FindAnyObjectByType<ToolViewModel>();
                if (tvm != null) tvm.transform.localScale = Vector3.one * toolScale;
            }
            float nWScale = theme.SliderRow("Taille des Ouvriers", workerScale, 0.3f, 5f);
            if (!Mathf.Approximately(nWScale, workerScale))
            {
                workerScale = Mathf.Round(nWScale * 10f) / 10f;
                if (Crew.Instance != null) foreach (var w in Crew.Instance.Workers) if (w != null) w.transform.localScale = Vector3.one * workerScale;
            }
            float nMScale = theme.SliderRow("Taille de Marcel", marcelScale, 0.3f, 6f);
            if (!Mathf.Approximately(nMScale, marcelScale))
            {
                marcelScale = Mathf.Round(nMScale * 10f) / 10f;
                if (Merchant.Instance != null) Merchant.Instance.transform.localScale = Vector3.one * marcelScale;
            }
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Faire celebrer les Ouvriers", theme.AccentButtonStyle))
                RunInGame("Les ouvriers celebrent !", () =>
                {
                    RefreshSceneReferences();
                    Vector3 pos = cachedMotor != null ? cachedMotor.transform.position : Vector3.zero;
                    if (Crew.Instance != null) foreach (var w in Crew.Instance.Workers) w?.Cheer(pos, 0f);
                });
            if (GUILayout.Button("TP Ouvriers autour de moi", theme.ButtonStyle)) TeleportWorkersToPlayer();
            if (GUILayout.Button("Reset Tailles", theme.ButtonStyle)) { ResetScales(); Notify("Tailles reinitialisees."); }
            GUILayout.EndHorizontal();
            theme.EndCard();

            theme.BeginCard("Exploits Automatiques & Chaos");
            theme.ToggleRow("Aura de Creusage Auto", ref autoDigAura, "Aspire le sable autour de toi en continu");
            if (autoDigAura) autoDigRadius = theme.SliderRow("Rayon de l'aura (m)", autoDigRadius, 2f, 25f, "0.0");
            theme.ToggleRow("Vente Automatique Continue", ref autoSell);
            theme.ToggleRow("Mode Trampoline", ref bounceMode);
            theme.ToggleRow("Pluie de Meteorites", ref meteorShower);
            theme.ToggleRow("Spam Scarabees + Capture Auto", ref scarabSpam);
            theme.ToggleRow("Pluie de Cadeaux Marcel", ref giftRain, "Donne un cadeau en boucle toutes les secondes");
            theme.ToggleRow("Fievre Infinie", ref infiniteFever);
            theme.ToggleRow("Soleil Disco (Jour/Nuit rapide)", ref fastDayNight);

            GUILayout.Space(4f);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("TP Pelleteuse sur Marcel", theme.ButtonStyle))
                RunInGame("Pelleteuse envoyee sur Marcel !", () =>
                {
                    if (Excavator.Instance != null && Merchant.Instance != null)
                        Excavator.Instance.Place(Merchant.Instance.TalkPoint.position + Vector3.up * 2f, 0f);
                });
            if (GUILayout.Button("Catapulter la Pelleteuse", theme.ButtonStyle))
                RunInGame("Pelleteuse catapultee !", () =>
                {
                    if (Excavator.Instance != null)
                        Excavator.Instance.Place(Excavator.Instance.transform.position + Vector3.up * 25f, UnityEngine.Random.Range(0f, 360f));
                });
            GUILayout.EndHorizontal();
            theme.EndCard();

            theme.BeginCard("Cinematique de Fin & Mode Photo");
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Avant la fin", theme.ButtonStyle)) RunInGameFunc(() => DebugActions.BeforeEnding());
            if (GUILayout.Button("Jouer la fin", theme.AccentButtonStyle)) RunInGameFunc(() => DebugActions.PlayEnding());
            if (GUILayout.Button("Sequence suivante", theme.ButtonStyle)) RunInGameFunc(() => DebugActions.NextBeat());
            GUILayout.EndHorizontal();
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Afficher Recu", theme.ButtonStyle)) RunInGameFunc(() => DebugActions.ShowReceipt());
            if (GUILayout.Button("Cacher HUD Jeu", theme.ButtonStyle)) RunInGame("HUD masque.", () => DebugActions.ShowInterface(false));
            if (GUILayout.Button("Afficher HUD Jeu", theme.ButtonStyle)) RunInGame("HUD affiche.", () => DebugActions.ShowInterface(true));
            if (GUILayout.Button("Screenshot HD", theme.AccentButtonStyle)) RunInGameFunc(() => DebugActions.Screenshot(DebugActions.ScreenshotPath(), 2));
            GUILayout.EndHorizontal();
            theme.EndCard();
        }

        // ==================== TAB 8 : REGLAGES ====================
        private void DrawConfigTab()
        {
            theme.BeginCard("Interface & Raccourcis");
            theme.ToggleRow("Afficher le Mini-HUD", ref showMiniHud);
            theme.ToggleRow("Raccourcis F2 (Freecam), F3 (Foreuse), F4 (Dune)", ref extraHotkeys);

            float newScale = theme.SliderRow("Echelle du menu", uiScale, 0.8f, 1.45f, "0.00");
            if (!Mathf.Approximately(newScale, uiScale)) uiScale = Mathf.Round(newScale * 20f) / 20f;

            GUILayout.Space(6f);
            GUILayout.Label("Theme de couleur :", theme.MutedLabelStyle);
            GUILayout.BeginHorizontal();
            if (GUILayout.Button("Ambre", theme.Preset == MenuThemePreset.Amber ? theme.AccentButtonStyle : theme.ButtonStyle)) theme.SetPreset(MenuThemePreset.Amber);
            if (GUILayout.Button("Cyan", theme.Preset == MenuThemePreset.Cyan ? theme.AccentButtonStyle : theme.ButtonStyle)) theme.SetPreset(MenuThemePreset.Cyan);
            if (GUILayout.Button("Emeraude", theme.Preset == MenuThemePreset.Emerald ? theme.AccentButtonStyle : theme.ButtonStyle)) theme.SetPreset(MenuThemePreset.Emerald);
            if (GUILayout.Button("Violet", theme.Preset == MenuThemePreset.Violet ? theme.AccentButtonStyle : theme.ButtonStyle)) theme.SetPreset(MenuThemePreset.Violet);
            if (GUILayout.Button("Rubis", theme.Preset == MenuThemePreset.Crimson ? theme.AccentButtonStyle : theme.ButtonStyle)) theme.SetPreset(MenuThemePreset.Crimson);
            GUILayout.EndHorizontal();
            theme.EndCard();

            theme.BeginCard("Reinitialiser les options du Cheat Menu");
            if (GUILayout.Button("Desactiver et remettre TOUS les cheats a zero", theme.DangerButtonStyle))
            {
                RestoreAllModifiers();
                Notify("Toutes les options du cheat menu ont ete reinitialisees !");
            }
            theme.EndCard();
        }

        // ==================== HELPERS METIER ====================
        private bool TryParseNumber(string raw, out double value)
        {
            string cleaned = (raw ?? "").Replace(" ", "").Replace(',', '.');
            if (double.TryParse(cleaned, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out value))
                return true;
            Notify("Nombre invalide.");
            return false;
        }

        private void CapturePlayerDefaults()
        {
            if (playerDefaultsCaptured) return;
            var p = GameConfig.Instance?.player;
            if (p == null) return;
            baseWalkSpeed = p.walkSpeed;
            baseSprintSpeed = p.sprintSpeed;
            baseJumpSpeed = p.jumpSpeed;
            baseGravity = p.gravity;
            baseInteractRange = p.interactRange;
            baseFov = p.fieldOfView;
            playerDefaultsCaptured = true;
        }

        private void ApplyPlayerDefaults()
        {
            CapturePlayerDefaults();
            var p = GameConfig.Instance?.player;
            if (!playerDefaultsCaptured || p == null) return;
            p.walkSpeed = baseWalkSpeed * speedMultiplier;
            p.sprintSpeed = baseSprintSpeed * speedMultiplier;
            p.jumpSpeed = baseJumpSpeed * jumpMultiplier;
            if (gravityValue > 0f) p.gravity = gravityValue;
            p.interactRange = baseInteractRange * interactRangeMultiplier;
            if (customFov > 0f)
            {
                p.fieldOfView = customFov;
                RefreshSceneReferences();
                cachedLook?.ApplyFieldOfView(customFov);
            }
        }

        private void RestorePlayerDefaults()
        {
            speedMultiplier = 1f;
            jumpMultiplier = 1f;
            interactRangeMultiplier = 1f;
            if (!playerDefaultsCaptured) return;
            var p = GameConfig.Instance?.player;
            if (p == null) return;
            p.walkSpeed = baseWalkSpeed;
            p.sprintSpeed = baseSprintSpeed;
            p.jumpSpeed = baseJumpSpeed;
            p.gravity = baseGravity;
            p.interactRange = baseInteractRange;
            p.fieldOfView = baseFov;
            gravityValue = baseGravity;
            customFov = baseFov;
            cachedLook?.ApplyFieldOfView(baseFov);
        }

        private void CaptureCrewDefaults()
        {
            if (crewDefaultsCaptured) return;
            var c = GameConfig.Instance?.crew;
            if (c == null) return;
            baseMaxWorkers = c.maxWorkers;
            baseCrewWalk = c.walkSpeed;
            baseCrewLoaded = c.loadedSpeed;
            baseCrewDig = c.digSpeed;
            baseCrewLoadLiters = c.loadLiters;
            baseCrewStrokeLiters = c.strokeLiters;
            crewDefaultsCaptured = true;
        }

        private void ApplyCrewModifiers()
        {
            CaptureCrewDefaults();
            var c = GameConfig.Instance?.crew;
            if (!crewDefaultsCaptured || c == null) return;
            c.maxWorkers = unlimitedWorkersEnabled ? 99999 : baseMaxWorkers;
            c.walkSpeed = baseCrewWalk * workerSpeedMult;
            c.loadedSpeed = baseCrewLoaded * workerSpeedMult;
            c.digSpeed = baseCrewDig * workerSpeedMult;
            c.loadLiters = baseCrewLoadLiters * workerLoadMult;
            c.strokeLiters = baseCrewStrokeLiters * workerLoadMult;
        }

        private void RestoreCrewModifiers()
        {
            unlimitedWorkersEnabled = false;
            workerSpeedMult = 1f;
            workerLoadMult = 1f;
            if (!crewDefaultsCaptured) return;
            var c = GameConfig.Instance?.crew;
            if (c == null) return;
            c.maxWorkers = baseMaxWorkers;
            c.walkSpeed = baseCrewWalk;
            c.loadedSpeed = baseCrewLoaded;
            c.digSpeed = baseCrewDig;
            c.loadLiters = baseCrewLoadLiters;
            c.strokeLiters = baseCrewStrokeLiters;
        }

        private void HireUnlimited(int count)
        {
            RunInGame($"+{count} ouvriers ajoutes !", () =>
            {
                unlimitedWorkersEnabled = true;
                ApplyCrewModifiers();
                Game.State.workers += count;
                Game.State.NotifyChanged();
            });
        }

        private void ApplyToolModifiers()
        {
            var tools = GameConfig.Instance?.tools;
            if (tools == null) return;
            foreach (var t in tools)
            {
                if (t == null) continue;
                if (!toolBackups.TryGetValue(t.id, out var bk))
                {
                    bk = new ToolBackup
                    {
                        radius = t.radius,
                        range = t.range,
                        litersPerAction = t.litersPerAction,
                        actionsPerSecond = t.actionsPerSecond,
                        litersPerSecond = t.litersPerSecond,
                        energyPerSecond = t.energyPerSecond,
                        useDuration = t.useDuration
                    };
                    toolBackups[t.id] = bk;
                }
                t.radius = bk.radius * toolRadiusMult;
                t.range = bk.range * toolRangeMult;
                t.litersPerAction = bk.litersPerAction * toolSpeedMult;
                t.actionsPerSecond = bk.actionsPerSecond * (toolNoCooldown ? 25f : Mathf.Min(toolSpeedMult, 12f));
                t.litersPerSecond = bk.litersPerSecond * toolSpeedMult;
                t.useDuration = toolNoCooldown ? 0.02f : bk.useDuration;
                t.energyPerSecond = toolZeroEnergy ? 0f : bk.energyPerSecond;
            }
        }

        private void RestoreToolModifiers()
        {
            toolRadiusMult = 1f;
            toolSpeedMult = 1f;
            toolRangeMult = 1f;
            toolZeroEnergy = false;
            toolNoCooldown = false;
            var tools = GameConfig.Instance?.tools;
            if (tools == null) return;
            foreach (var t in tools)
            {
                if (t != null && toolBackups.TryGetValue(t.id, out var bk))
                {
                    t.radius = bk.radius;
                    t.range = bk.range;
                    t.litersPerAction = bk.litersPerAction;
                    t.actionsPerSecond = bk.actionsPerSecond;
                    t.litersPerSecond = bk.litersPerSecond;
                    t.energyPerSecond = bk.energyPerSecond;
                    t.useDuration = bk.useDuration;
                }
            }
        }

        private void ApplyMachineModifiers()
        {
            var machines = GameConfig.Instance?.machines;
            if (machines == null) return;
            foreach (var m in machines)
            {
                if (m == null) continue;
                if (!machineBackups.TryGetValue(m.id, out var bk))
                {
                    bk = new MachineBackup
                    {
                        bucketLiters = m.bucketLiters,
                        capacityLiters = m.capacityLiters,
                        driveSpeed = m.driveSpeed,
                        reverseSpeed = m.reverseSpeed,
                        swingSpeed = m.swingSpeed,
                        digRadius = m.digRadius,
                        plungeSeconds = m.plungeSeconds,
                        crowdSeconds = m.crowdSeconds,
                        liftSeconds = m.liftSeconds,
                        dumpSeconds = m.dumpSeconds,
                        returnSeconds = m.returnSeconds
                    };
                    machineBackups[m.id] = bk;
                }
                m.bucketLiters = bk.bucketLiters * machineBucketMult;
                m.capacityLiters = bk.capacityLiters * machineBucketMult;
                m.digRadius = bk.digRadius * Mathf.Min(machineBucketMult, 6f);
                m.driveSpeed = bk.driveSpeed * machineSpeedMult;
                m.reverseSpeed = bk.reverseSpeed * machineSpeedMult;
                m.swingSpeed = bk.swingSpeed * machineSpeedMult;
                m.plungeSeconds = instantMachineCycle ? 0.03f : bk.plungeSeconds;
                m.crowdSeconds = instantMachineCycle ? 0.03f : bk.crowdSeconds;
                m.liftSeconds = instantMachineCycle ? 0.03f : bk.liftSeconds;
                m.dumpSeconds = instantMachineCycle ? 0.03f : bk.dumpSeconds;
                m.returnSeconds = instantMachineCycle ? 0.03f : bk.returnSeconds;
            }
        }

        private void RestoreMachineModifiers()
        {
            machineSpeedMult = 1f;
            machineBucketMult = 1f;
            instantMachineCycle = false;
            var machines = GameConfig.Instance?.machines;
            if (machines == null) return;
            foreach (var m in machines)
            {
                if (m != null && machineBackups.TryGetValue(m.id, out var bk))
                {
                    m.bucketLiters = bk.bucketLiters;
                    m.capacityLiters = bk.capacityLiters;
                    m.driveSpeed = bk.driveSpeed;
                    m.reverseSpeed = bk.reverseSpeed;
                    m.swingSpeed = bk.swingSpeed;
                    m.digRadius = bk.digRadius;
                    m.plungeSeconds = bk.plungeSeconds;
                    m.crowdSeconds = bk.crowdSeconds;
                    m.liftSeconds = bk.liftSeconds;
                    m.dumpSeconds = bk.dumpSeconds;
                    m.returnSeconds = bk.returnSeconds;
                }
            }
        }

        private void ResetScales()
        {
            playerScale = 1f;
            toolScale = 1f;
            workerScale = 1f;
            marcelScale = 1f;
            RefreshSceneReferences();
            if (cachedMotor != null) cachedMotor.transform.localScale = Vector3.one;
            var tvm = FindAnyObjectByType<ToolViewModel>();
            if (tvm != null) tvm.transform.localScale = Vector3.one;
            if (Merchant.Instance != null) Merchant.Instance.transform.localScale = Vector3.one;
            if (Crew.Instance != null)
            {
                foreach (var w in Crew.Instance.Workers) if (w != null) w.transform.localScale = Vector3.one;
            }
        }

        private void DrawWeaponButton(string label, WtfWeaponKind weapon)
        {
            if (GUILayout.Button(label, WeaponsMod.CurrentWeapon == weapon ? theme.AccentButtonStyle : theme.ButtonStyle))
            {
                RunInGame($"Arme equipee : {label}", () => WeaponsMod.Equip(weapon));
            }
        }

        private void DrawModelButton(string label, CustomModelKind kind, CustomModelKind activeKind)
        {
            if (GUILayout.Button(label, activeKind == kind ? theme.AccentButtonStyle : theme.ButtonStyle))
            {
                ApplySelectedModel(kind, null);
            }
        }

        private Transform GetMarcelModelTransform()
        {
            var anim = FindAnyObjectByType<MerchantAnimator>();
            if (anim != null) return anim.transform;
            var head = FindAnyObjectByType<MerchantHead>();
            if (head != null) return head.transform;
            return Merchant.Instance != null ? Merchant.Instance.transform : null;
        }

        private void ApplySelectedModel(CustomModelKind kind, string objPath)
        {
            RunInGame("", () =>
            {
                if (modelTargetIdx == 0)
                {
                    marcelModel = kind;
                    var marcelTr = GetMarcelModelTransform();
                    if (marcelTr != null)
                    {
                        ModelChanger.ApplyModel(marcelTr, kind, objPath);
                        Notify($"Modele de Marcel : {kind}");
                    }
                    else Notify("Marcel introuvable.");
                }
                else if (modelTargetIdx == 1)
                {
                    workerModel = kind;
                    if (Crew.Instance != null)
                    {
                        lastStyledWorkerCount = Crew.Instance.Workers.Count;
                        foreach (var w in Crew.Instance.Workers)
                            if (w != null) ModelChanger.ApplyModel(w.transform, kind, objPath);
                        Notify($"Modele des ouvriers : {kind}");
                    }
                    else Notify("Aucun ouvrier actif.");
                }
                else
                {
                    playerModel = kind;
                    MiscExploits.SetPlayerThirdPersonModel(kind, objPath);
                    if (kind != CustomModelKind.Original && !MiscExploits.ThirdPersonEnabled)
                        MiscExploits.ThirdPersonEnabled = true;
                    Notify($"Modele joueur : {kind}");
                }
            });
        }

        private void MakeMarcelSpeak(string text)
        {
            RunInGame("", () =>
            {
                var speech = FindAnyObjectByType<MerchantSpeech>();
                if (speech != null)
                {
                    speech.SayLine(text, true, 4f);
                    Notify("Marcel parle !");
                }
                else Notify("Marcel introuvable.");
            });
        }

        private void MakeWorkersSpeak(string text)
        {
            RunInGame("", () =>
            {
                var crewSpeech = FindAnyObjectByType<CrewSpeech>();
                if (crewSpeech != null && Crew.Instance != null)
                {
                    int n = 0;
                    foreach (var w in Crew.Instance.Workers)
                    {
                        if (w != null) { crewSpeech.SayLine(w, text); n++; if (n >= 6) break; }
                    }
                    Notify(n > 0 ? "Les ouvriers parlent !" : "Aucun ouvrier.");
                }
                else Notify("Ouvriers introuvables.");
            });
        }

        private void ApplyBigHeadMode(bool enabled)
        {
            RunInGame("", () =>
            {
                Vector3 headScale = enabled ? Vector3.one * 3.2f : Vector3.one;
                var mHead = FindAnyObjectByType<MerchantHead>();
                if (mHead != null)
                {
                    var headField = AccessTools.Field(typeof(MerchantHead), "head");
                    var tr = headField?.GetValue(mHead) as Transform;
                    if (tr != null) tr.localScale = headScale;
                }
                if (Crew.Instance != null)
                {
                    var boneField = AccessTools.Field(typeof(Worker), "headBone");
                    foreach (var w in Crew.Instance.Workers)
                    {
                        if (w == null) continue;
                        var tr = boneField?.GetValue(w) as Transform;
                        if (tr != null) tr.localScale = headScale;
                    }
                }
                Notify(enabled ? "Big Head Mode active !" : "Tetes normales.");
            });
        }

        private void TeleportWorkersToPlayer()
        {
            RunInGame("", () =>
            {
                RefreshSceneReferences();
                if (cachedMotor == null || Crew.Instance == null) { Notify("Impossible."); return; }
                Vector3 center = cachedMotor.transform.position;
                int count = Crew.Instance.Workers.Count;
                for (int i = 0; i < count; i++)
                {
                    var w = Crew.Instance.Workers[i];
                    if (w == null) continue;
                    float ang = (i / (float)Mathf.Max(1, count)) * Mathf.PI * 2f;
                    w.transform.position = center + new Vector3(Mathf.Cos(ang) * 3.5f, 0.3f, Mathf.Sin(ang) * 3.5f);
                }
                Notify($"{count} ouvriers teleportes autour de toi !");
            });
        }

        private void RestoreAllModifiers()
        {
            if (MiscExploits.FreecamEnabled) MiscExploits.SetFreecam(false);
            if (flyMode) SetFlyMode(false);
            WeaponsMod.CleanupAll();
            MiscExploits.ThirdPersonEnabled = false;
            RestorePlayerDefaults();
            RestoreToolModifiers();
            RestoreMachineModifiers();
            RestoreCrewModifiers();
            ResetScales();
            UnlimitedSlotsEnabled = false;
            PlaceAnywhereEnabled = false;
            CustomStatBonuses.Clear();
            Bonus.Invalidate();
            infiniteBattery = false;
            freezeTime = false;
            autoDigAura = false;
            bounceMode = false;
            drunkCam = false;
            meteorShower = false;
            scarabSpam = false;
            infiniteFever = false;
            autoSell = false;
            fastDayNight = false;
            giftRain = false;
            spinChaos = false;
            if (bigHeadMode) { bigHeadMode = false; ApplyBigHeadMode(false); }
            if (discoSky)
            {
                discoSky = false;
                if (ambientCaptured)
                {
                    RenderSettings.ambientLight = baseAmbientLight;
                    RenderSettings.fogColor = baseFogColor;
                }
            }
            if (marcelModel != CustomModelKind.Original)
            {
                marcelModel = CustomModelKind.Original;
                var marcelTr = GetMarcelModelTransform();
                if (marcelTr != null) ModelChanger.RestoreOriginal(marcelTr);
            }
            if (workerModel != CustomModelKind.Original && Crew.Instance != null)
            {
                workerModel = CustomModelKind.Original;
                foreach (var w in Crew.Instance.Workers) if (w != null) ModelChanger.RestoreOriginal(w.transform);
            }
            playerModel = CustomModelKind.Original;
            MiscExploits.SetPlayerThirdPersonModel(CustomModelKind.Original);
            if (cachedLook != null) cachedLook.SetFeel(0f, 0f, 0f);
            if (DayCycle.Instance != null) DayCycle.Instance.Held = false;
            SetGameTimeScale(1f);
        }

        private bool TryRaycastSand(out Vector3 point)
        {
            point = Vector3.zero;
            Camera cam = Camera.main;
            if (cam == null || SandField.Instance == null) return false;
            return SandField.Instance.Raycast(new Ray(cam.transform.position, cam.transform.forward), 500f, out point);
        }

        private void TeleportToCrosshair()
        {
            RunInGame("", () =>
            {
                if (TryRaycastSand(out Vector3 pt))
                {
                    DebugActions.Teleport(pt + Vector3.up * 1.5f);
                    Notify($"Teleporte en ({pt.x:0}, {pt.y:0}, {pt.z:0}).");
                }
                else Notify("Vise du sable !");
            });
        }

        private void DigAtCrosshair()
        {
            RunInGame("", () =>
            {
                if (TryRaycastSand(out Vector3 pt))
                {
                    float removed = SandField.Instance.Remove(pt, laserRadius, laserVolume);
                    Notify($"Foreuse : {removed:0.0} m3 retires.");
                }
                else Notify("Vise du sable !");
            });
        }

        private void SpawnMoundAtCrosshair()
        {
            RunInGame("", () =>
            {
                Vector3 pt;
                if (!TryRaycastSand(out pt))
                {
                    RefreshSceneReferences();
                    pt = cachedMotor != null ? cachedMotor.transform.position + cachedMotor.transform.forward * 10f : Vector3.zero;
                }
                Notify(MiscExploits.AddSandMoundAndGrains(pt, moundRadius, moundHeight));
            });
        }

        private void LaunchMeteorAtCrosshair()
        {
            RunInGame("", () =>
            {
                if (Happenings.Instance == null) { Notify("Systeme indisponible."); return; }
                if (TryRaycastSand(out Vector3 pt))
                    Notify(Happenings.Instance.StartMeteor(pt) ? "Meteorite lancee !" : "Une meteorite tombe deja.");
                else Notify("Vise du sable !");
            });
        }

        private void TeleportExcavatorInFront()
        {
            RunInGame("", () =>
            {
                if (Excavator.Instance == null) { Notify("Debloque d'abord la pelleteuse."); return; }
                Camera cam = Camera.main;
                Vector3 target = cam != null ? cam.transform.position + cam.transform.forward * 10f : Vector3.zero;
                if (TryRaycastSand(out Vector3 pt)) target = pt;
                Excavator.Instance.Place(target, cam != null ? cam.transform.eulerAngles.y : 0f);
                Notify("Pelleteuse placee devant toi !");
            });
        }

        private void SetHourSafe(float hour) => RunInGame($"Heure : {hour:0}h", () => DayCycle.Instance?.SetHour(hour));

        private void SetGameTimeScale(float scale)
        {
            timeScale = scale;
            RunAction($"Vitesse du jeu : x{scale:0.#}", () => DebugActions.SetTimeScale(scale));
        }

        private void SaveNow()
        {
            RunInGame("", () =>
            {
                var autoSave = FindAnyObjectByType<AutoSave>();
                Notify(autoSave != null && autoSave.SaveNow() ? "Partie sauvegardee !" : "Impossible de sauvegarder ici.");
            });
        }

        private void Notify(string msg)
        {
            statusMessage = msg;
            toastTimer = 4f;
            if (!showMenu && cachedHud != null && !string.IsNullOrEmpty(msg)) cachedHud.Toast(msg);
        }

        private void RunInGame(string okMessage, Action action)
        {
            if (Game.State == null) { Notify("Charge d'abord une partie !"); return; }
            RunAction(okMessage, action);
        }

        private void RunInGameFunc(Func<string> func)
        {
            if (Game.State == null) { Notify("Charge d'abord une partie !"); return; }
            RunAction("", () =>
            {
                string result = func();
                Notify(string.IsNullOrEmpty(result) ? "Action executee." : result);
            });
        }

        private void RunAction(string okMessage, Action action)
        {
            try
            {
                action();
                if (!string.IsNullOrEmpty(okMessage)) Notify(okMessage);
            }
            catch (Exception ex)
            {
                Notify($"Erreur : {ex.Message}");
                Logger.LogError(ex);
            }
        }
    }
}
