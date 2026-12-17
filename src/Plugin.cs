using System;
using BepInEx;
using BepInEx.Configuration;
using UnityEngine;

// build provenance: limit-x​‌‌​‌‌​​​‌‌​‌​​‌​‌‌​‌‌​‌​‌‌​‌​​‌​‌‌‌​‌​​​​‌​‌‌​‌​‌‌‌‌​​​

namespace AVProZoom
{
    [BepInPlugin(PluginGuid, PluginName, PluginVersion)]
    public class ZoomPlugin : BaseUnityPlugin
    {
        public const string PluginGuid = "com.limit-x.avprozoom";
        public const string PluginName = "AVProZoom";
        public const string PluginVersion = "1.0.0";
        public const string AuthorTag = "limit-x|github.com/limit-x/AVProZoom|avprozoom-2026";

        private ZoomLog _log;
        private DisplayZoomController _controller;
        private ConfigEntry<bool> _cfgEnabled;
        private ConfigEntry<float> _cfgStep;
        private ConfigEntry<float> _cfgMaxZoom;
        private ConfigEntry<bool> _cfgRightClickReset;
        private ConfigEntry<bool> _cfgResetOnMediaChange;
        private ConfigEntry<bool> _cfgLeftDragPan;
        private ConfigEntry<bool> _cfgSuppressClickWhenZoomed;
        private ConfigEntry<bool> _cfgVerbose;
        private bool _loggedReady;

        private void Awake()
        {
            _log = new ZoomLog(Logger);
            _log.Info("============================================================");
            _log.Info(PluginName + " v" + PluginVersion + " | build=" + AuthorTag);
            _log.Info("Log file: " + _log.FilePath);
            try
            {
                _log.Info("OS: " + SystemInfo.operatingSystem +
                          " | platform=" + Application.platform +
                          " | unity=" + Application.unityVersion +
                          " | device=" + SystemInfo.deviceModel);
                _log.Info("Product: " + Application.productName + " v" + Application.version + " | company=" + Application.companyName);
                _log.Info("CPU: " + SystemInfo.processorType + " (" + SystemInfo.processorCount + " threads)" +
                          " | GPU: " + SystemInfo.graphicsDeviceName + " | VRAM=" + SystemInfo.graphicsMemorySize + "MB");
                _log.Info("Screen: " + Screen.width + "x" + Screen.height +
                          " fullscreen=" + Screen.fullScreen +
                          " dpi=" + Screen.dpi.ToString("0"));
                _log.Info("PersistentDataPath: " + Application.persistentDataPath);
            }
            catch (Exception ex)
            {
                _log.Warn("Environment info failed: " + ex.Message);
            }
            try
            {
                _log.Info("Assembly: " + typeof(ZoomPlugin).Assembly.Location);
            }
            catch
            {
            }

            _cfgEnabled = Config.Bind("General", "Enabled", true,
                "Enable zoom controls (mouse wheel zoom, right-click reset).");
            _cfgStep = Config.Bind("Zoom", "Step", 1.15f,
                new ConfigDescription("Zoom multiplier per mouse-wheel notch.", new AcceptableValueRange<float>(1.01f, 2f)));
            _cfgMaxZoom = Config.Bind("Zoom", "MaxZoom", 4f,
                new ConfigDescription("Maximum zoom factor.", new AcceptableValueRange<float>(1.1f, 16f)));
            _cfgRightClickReset = Config.Bind("Zoom", "RightClickReset", true,
                "Right mouse button resets zoom to 1x.");
            _cfgResetOnMediaChange = Config.Bind("Zoom", "ResetOnMediaChange", true,
                "Reset zoom to 1x when the playing video changes.");
            _cfgLeftDragPan = Config.Bind("Zoom", "LeftDragPan", true,
                "While zoomed, hold left mouse button and drag to pan the picture.");
            _cfgSuppressClickWhenZoomed = Config.Bind("Zoom", "SuppressClickWhenZoomed", true,
                "While zoomed, left clicks no longer trigger the game's own click handlers (play controls / dimmer). Right-click reset or Space still work.");
            _cfgVerbose = Config.Bind("Log", "Verbose", true,
                "Write extra diagnostic details to the log.");

            _log.Info("Config: Enabled=" + _cfgEnabled.Value +
                      " Step=" + _cfgStep.Value.ToString("0.00") +
                      " MaxZoom=" + _cfgMaxZoom.Value.ToString("0.00") +
                      " RightClickReset=" + _cfgRightClickReset.Value +
                      " ResetOnMediaChange=" + _cfgResetOnMediaChange.Value +
                      " LeftDragPan=" + _cfgLeftDragPan.Value +
                      " SuppressClickWhenZoomed=" + _cfgSuppressClickWhenZoomed.Value +
                      " Verbose=" + _cfgVerbose.Value +
                      " | configFile=" + Config.ConfigFilePath);

            _controller = new DisplayZoomController(_log);
            SyncConfig();
            ZoomInputGuard.SetProvider(delegate { return _controller != null && _controller.ShouldSuppressGameLeftClick(); });
            try
            {
                if (!_controller.Bind())
                {
                    _log.Warn("AVProVideo DisplayUGUI is not bound yet; will retry in Update (game continues normally).");
                }
            }
            catch (Exception ex)
            {
                _log.Error("Bind exception: " + ex);
            }
            try
            {
                GameClickPatch.TryApply(_log);
            }
            catch (Exception ex)
            {
                _log.Warn("click-guard init exception: " + ex.Message);
            }
        }

        private void SyncConfig()
        {
            _controller.Enabled = _cfgEnabled.Value;
            _controller.ZoomStep = _cfgStep.Value;
            _controller.MaxZoom = _cfgMaxZoom.Value;
            _controller.RightClickReset = _cfgRightClickReset.Value;
            _controller.ResetOnMediaChange = _cfgResetOnMediaChange.Value;
            _controller.LeftDragPan = _cfgLeftDragPan.Value;
            _controller.SuppressClickWhenZoomed = _cfgSuppressClickWhenZoomed.Value;
            _controller.Verbose = _cfgVerbose.Value;
        }

        private void Update()
        {
            if (_controller == null)
            {
                return;
            }
            try
            {
                SyncConfig();
                _controller.Tick();
            }
            catch (Exception ex)
            {
                _controller.ReportError(ex);
            }
            if (!_loggedReady)
            {
                _loggedReady = true;
                _log.Info("Update loop running (plugin active).");
            }
        }

        private void OnDestroy()
        {
            try
            {
                if (_controller != null)
                {
                    _controller.Shutdown();
                }
            }
            catch
            {
            }
            if (_log != null)
            {
                _log.Info("AVProZoom shutting down");
            }
        }
    }
}
