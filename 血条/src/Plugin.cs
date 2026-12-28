using System;
using BepInEx;
using BepInEx.Configuration;
using GlobalEnums;
using UnityEngine;
using UnityEngine.SceneManagement;

[assembly: System.Reflection.AssemblyVersion(SilkHealthBars.Plugin.Version)]

namespace SilkHealthBars
{
    [BepInPlugin("local.silksong.silkhealthbars", "SilkHealthBars", Version)]
    [DefaultExecutionOrder(10000)]
    public sealed class Plugin : BaseUnityPlugin
    {
        public const string Version = "1.0.0";
        readonly ConfigEntry<int>[] entries = new ConfigEntry<int>[Options.Count];
        readonly Options settings = new();
        readonly HealthHud hud = new();
        readonly EnemyMonitor monitor = new();
        OptionsMenu menu;
        MenuScreen attached;
        Font fallback;
        EffigyGauge effigy;
        int scene = -1;
        bool drawingFailed, fontChecked;
        Font checkedFace;
        TeamCherry.Localization.LanguageCode checkedLanguage;

        void Awake()
        {
            Config.SaveOnConfigSet = false;
            for (int i = 0; i < entries.Length; i++)
            {
                var key = (Setting)i;
                entries[i] = Config.Bind("Bars", key.ToString(), settings[key], Options.Label(key, false));
                settings.Load(key, entries[i].Value);
            }
            SaveOptions();
            Logger.LogInfo($"SilkHealthBars {Version} / {Application.version}");
        }

        void SaveOptions()
        {
            try
            {
                for (int i = 0; i < entries.Length; i++) entries[i].Value = settings[(Setting)i];
                Config.Save();
            }
            catch (Exception error) { Logger.LogWarning("Cannot save health bar options. " + error.Message); }
        }

        void UpdateMenu(UIManager ui)
        {
            if (!ui || !ui.optionsMenuScreen || !ui.gameOptionsMenuScreen || !ui.optionsMenuScreen.backButton) return;
            if (attached != ui.optionsMenuScreen)
            {
                menu?.Dispose();
                attached = ui.optionsMenuScreen;
                menu = new OptionsMenu(this, ui, settings, SaveOptions);
                menu.Build();
                Logger.LogInfo("Registered Options > Enemy health bars");
            }
            menu?.Tick();
        }

        void LateUpdate()
        {
            var gm = GameManager.UnsafeInstance;
            try { if (gm) UpdateMenu(gm.ui); }
            catch (Exception ex)
            {
                Logger.LogError("Cannot register health bar options. " + ex);
                menu?.Dispose();
                menu = null;
            }

            if (drawingFailed)
            {
                if (SceneManager.GetActiveScene().handle == scene && settings.Active) return;
                drawingFailed = false;
                scene = -1;
            }
            try { UpdateBars(gm); }
            catch (Exception ex)
            {
                scene = SceneManager.GetActiveScene().handle;
                drawingFailed = true;
                hud.Hide();
                monitor.Clear();
                Logger.LogError("Health bars suspended until the next room. " + ex);
            }
        }

        void UpdateBars(GameManager gm)
        {
            if (!settings.Active || !gm || gm.GameState == GameState.MAIN_MENU)
            {
                if (scene != -1) { monitor.Clear(); effigy = null; scene = -1; }
                hud.Destroy();
                if (fallback) { Destroy(fallback); fallback = null; }
                fontChecked = false;
                return;
            }
            // Decode the atlas during room entry so the first hit doesn't have to upload it.
            if (gm.GameState == GameState.ENTERING_LEVEL) hud.Prepare();
            bool live = !gm.IsInSceneTransition && !gm.IsLoadingSceneTransition &&
                        !gm.RespawningHero && (gm.GameState == GameState.PLAYING || gm.GameState == GameState.PAUSED);
            int current = live ? SceneManager.GetActiveScene().handle : -1;
            if (current != scene)
            {
                monitor.Clear();
                scene = current;
                effigy = live ? EffigyGauge.Find(SceneManager.GetActiveScene()) : null;
            }
            if (!live || gm.isPaused || gm.GameState != GameState.PLAYING ||
                (PlayerData.HasInstance && PlayerData.instance.isInventoryOpen))
            {
                hud.Hide();
                return;
            }
            var cameras = GameCameras.SilentInstance;
            var hero = HeroController.UnsafeInstance;
            if (!cameras || !cameras.mainCamera || !cameras.mainCamera.isActiveAndEnabled ||
                !hero || hero.cState.dead || hero.cState.hazardRespawning || hero.cState.isInCutsceneMovement)
            {
                hud.Hide();
                return;
            }
            var camera = cameras.mainCamera;
            Rect area = camera.pixelRect;
            float scale = Mathf.Min(area.width / 700, area.height / 340) * settings.Scale;
            if (scale <= 0) { hud.Hide(); return; }
            double now = Time.unscaledTimeAsDouble * 1000;
            monitor.Update(camera, area, scale, settings, now);
            if (effigy != null && effigy.Read(settings, now)) monitor.Include(effigy);
            var face = menu?.HudFont;
            if (monitor.Bosses.Count > 0 || monitor.Elites.Count > 0)
            {
                var language = TeamCherry.Localization.Language.CurrentLanguage();
                if (!fontChecked || face != checkedFace || language != checkedLanguage)
                {
                    fontChecked = true;
                    checkedFace = face;
                    checkedLanguage = language;
                    if (fallback) { Destroy(fallback); fallback = null; }
                    if (!face || (BossNames.Chinese(language) && !face.HasCharacter('首')))
                        fallback = Font.CreateDynamicFontFromOSFont(new[] { "Microsoft YaHei UI", "SimHei", "Arial" }, 24);
                }
                if (fallback) face = fallback;
            }
            hud.Draw(monitor, settings, area, scale, face, now);
        }

        void OnDestroy()
        {
            menu?.Dispose();
            monitor.Clear();
            hud.Destroy();
            if (fallback) Destroy(fallback);
        }
    }
}
