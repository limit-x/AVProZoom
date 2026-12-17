using System;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEngine;

namespace AVProZoom
{
    /// <summary>
    /// Reflection binding to AVProVideo's DisplayUGUI. We intentionally avoid a compile-time
    /// reference to AVProVideo assemblies so the same plugin DLL loads on Windows and macOS
    /// (and tolerates minor AVProVideo version differences).
    /// </summary>
    internal sealed class DisplayBinding
    {
        public Type DisplayType;

        // DisplayUGUI (UnityEngine.UI.MaskableGraphic subclass)
        public PropertyInfo PropUvRect;          // lowercase uvRect: setter calls SetVerticesDirty()
        public PropertyInfo PropUvRectUpper;     // uppercase UVRect: setter does NOT dirty vertices
        public FieldInfo FieldUvRect;
        public MethodInfo MethodSetVerticesDirty;
        public PropertyInfo PropPlayer;          // MediaPlayer Player
        public PropertyInfo PropScaleMode;       // UnityEngine.ScaleMode ScaleMode
        public PropertyInfo PropMainTexture;     // Texture mainTexture
        public MethodInfo MethodHasValidTexture; // bool HasValidTexture()

        // MediaPlayer
        public PropertyInfo PropTextureProducer;
        public PropertyInfo PropMediaPath;
        public PropertyInfo PropMediaPathPath;
        public PropertyInfo PropControl;
        public PropertyInfo PropInfo;

        // IMediaControl
        public MethodInfo MethodIsPlaying;
        public MethodInfo MethodIsPaused;

        // IMediaInfo
        public MethodInfo MethodGetVideoWidth;
        public MethodInfo MethodGetVideoHeight;
        public MethodInfo MethodGetDuration;

        // ITextureProducer
        public MethodInfo MethodGetTexturePixelAspectRatio;
        public MethodInfo MethodGetTextureAlphaPacking;
        public MethodInfo MethodGetTextureStereoPacking;
        public MethodInfo MethodRequiresVerticalFlip;

        public static DisplayBinding TryCreate(ZoomLog log, out string whyNot)
        {
            whyNot = null;
            Type displayType = null;
            Assembly[] assemblies;
            try
            {
                assemblies = AppDomain.CurrentDomain.GetAssemblies();
            }
            catch (Exception ex)
            {
                whyNot = "GetAssemblies failed: " + ex.Message;
                return null;
            }

            foreach (Assembly asm in assemblies)
            {
                try
                {
                    Type t = asm.GetType("RenderHeads.Media.AVProVideo.DisplayUGUI", false);
                    if (t != null)
                    {
                        displayType = t;
                        break;
                    }
                }
                catch
                {
                }
            }
            if (displayType == null)
            {
                whyNot = "type RenderHeads.Media.AVProVideo.DisplayUGUI not found in loaded assemblies (AVProVideo not loaded yet or different video plugin)";
                return null;
            }

            DisplayBinding b = new DisplayBinding();
            b.DisplayType = displayType;
            const BindingFlags pub = BindingFlags.Public | BindingFlags.Instance;

            b.PropUvRect = displayType.GetProperty("uvRect", pub);
            b.PropUvRectUpper = displayType.GetProperty("UVRect", pub);
            b.FieldUvRect = displayType.GetField("_uvRect", BindingFlags.NonPublic | BindingFlags.Instance);
            b.MethodSetVerticesDirty = displayType.GetMethod("SetVerticesDirty", pub, null, Type.EmptyTypes, null);
            b.PropPlayer = displayType.GetProperty("Player", pub);
            b.PropScaleMode = displayType.GetProperty("ScaleMode", pub);
            b.PropMainTexture = displayType.GetProperty("mainTexture", pub);
            b.MethodHasValidTexture = displayType.GetMethod("HasValidTexture", pub, null, Type.EmptyTypes, null);

            log.Info("Binding DisplayUGUI: assembly=" + SafeAssemblyName(displayType) +
                     " uvRect=" + (b.PropUvRect != null) +
                     " UVRect=" + (b.PropUvRectUpper != null) +
                     " _uvRect=" + (b.FieldUvRect != null) +
                     " SetVerticesDirty=" + (b.MethodSetVerticesDirty != null) +
                     " Player=" + (b.PropPlayer != null) +
                     " ScaleMode=" + (b.PropScaleMode != null) +
                     " mainTexture=" + (b.PropMainTexture != null) +
                     " HasValidTexture=" + (b.MethodHasValidTexture != null));

            Type playerType = b.PropPlayer != null ? b.PropPlayer.PropertyType : null;
            if (playerType != null)
            {
                b.PropTextureProducer = playerType.GetProperty("TextureProducer", pub);
                b.PropMediaPath = playerType.GetProperty("MediaPath", pub);
                b.PropControl = playerType.GetProperty("Control", pub);
                b.PropInfo = playerType.GetProperty("Info", pub);
                if (b.PropMediaPath != null)
                {
                    b.PropMediaPathPath = b.PropMediaPath.PropertyType.GetProperty("Path", pub);
                }
                if (b.PropControl != null)
                {
                    b.MethodIsPlaying = b.PropControl.PropertyType.GetMethod("IsPlaying", pub, null, Type.EmptyTypes, null);
                    b.MethodIsPaused = b.PropControl.PropertyType.GetMethod("IsPaused", pub, null, Type.EmptyTypes, null);
                }
                if (b.PropInfo != null)
                {
                    b.MethodGetVideoWidth = b.PropInfo.PropertyType.GetMethod("GetVideoWidth", pub, null, Type.EmptyTypes, null);
                    b.MethodGetVideoHeight = b.PropInfo.PropertyType.GetMethod("GetVideoHeight", pub, null, Type.EmptyTypes, null);
                    b.MethodGetDuration = b.PropInfo.PropertyType.GetMethod("GetDuration", pub, null, Type.EmptyTypes, null);
                }
                if (b.PropTextureProducer != null)
                {
                    Type tp = b.PropTextureProducer.PropertyType;
                    b.MethodGetTexturePixelAspectRatio = tp.GetMethod("GetTexturePixelAspectRatio", pub, null, Type.EmptyTypes, null);
                    b.MethodGetTextureAlphaPacking = tp.GetMethod("GetTextureAlphaPacking", pub, null, Type.EmptyTypes, null);
                    b.MethodGetTextureStereoPacking = tp.GetMethod("GetTextureStereoPacking", pub, null, Type.EmptyTypes, null);
                    b.MethodRequiresVerticalFlip = tp.GetMethod("RequiresVerticalFlip", pub, null, Type.EmptyTypes, null);
                }
            }

            log.Info("Binding MediaPlayer: TextureProducer=" + (b.PropTextureProducer != null) +
                     " MediaPath=" + (b.PropMediaPath != null) +
                     " MediaPath.Path=" + (b.PropMediaPathPath != null) +
                     " Control=" + (b.PropControl != null) +
                     " Info=" + (b.PropInfo != null) +
                     " IsPlaying=" + (b.MethodIsPlaying != null) +
                     " PixelAspect=" + (b.MethodGetTexturePixelAspectRatio != null) +
                     " AlphaPacking=" + (b.MethodGetTextureAlphaPacking != null) +
                     " StereoPacking=" + (b.MethodGetTextureStereoPacking != null) +
                     " RequiresVerticalFlip=" + (b.MethodRequiresVerticalFlip != null));

            if (b.PropUvRect == null && b.PropUvRectUpper == null && b.FieldUvRect == null)
            {
                whyNot = "DisplayUGUI has no uvRect/UVRect/_uvRect member";
                return null;
            }
            if (b.PropPlayer == null)
            {
                whyNot = "DisplayUGUI has no Player property";
                return null;
            }
            return b;
        }

        private static string SafeAssemblyName(Type t)
        {
            try
            {
                return t.Assembly.FullName;
            }
            catch
            {
                return "?";
            }
        }
    }

    internal sealed class DisplayZoomController
    {
        private sealed class Entry
        {
            public Component Component;
            public int InstanceId;
            public string Hierarchy;
            public string TransformInfo;
            public string MaskInfo;
            public string CanvasInfo;
            public string ScaleModeName;
            public Rect BaseUv;
            public Rect RectLocal;
            public float ScreenArea;

            public bool Active;
            public bool Eligible;
            public bool HasValidTexture;
            public Texture Texture;
            public object Player;
            public string MediaPath;
            public bool LoggedEligible;
        }

        private sealed class ZoomState
        {
            public int InstanceId;
            public UnityEngine.Object Component;
            public string Hierarchy;
            public Rect BaseUv;
            public float Zoom = 1f;
            public float CenterX = 0.5f;
            public float CenterY = 0.5f;
            public string LastMedia;
        }

        private struct Geometry
        {
            public Rect LocalQuad;   // displayed image area in the display's local coordinates
            public Rect E0;          // base visible UV window (full image for ScaleToFit, crop-adjusted for ScaleAndCrop)
            public float FW;
            public float FH;
            public bool CopyUvDirect; // ScaleToFit: raw uvRect == visible window
            public float TexAspect;
        }

        private const float Eps = 0.0001f;

        private readonly ZoomLog _log;
        private DisplayBinding _binding;
        private readonly List<Entry> _entries = new List<Entry>();
        private readonly Dictionary<int, ZoomState> _states = new Dictionary<int, ZoomState>();
        private float _nextScan;
        private float _nextBindAttempt;
        private int _bindAttempts;
        private bool _inputUnavailable;
        private float _nextInputWarn;
        private float _nextBoundaryLog;
        private bool _lastEnabled = true;

        public bool Enabled = true;
        public float ZoomStep = 1.15f;
        public float MaxZoom = 4f;
        public bool RightClickReset = true;
        public bool ResetOnMediaChange = true;
        public bool LeftDragPan = true;
        public bool SuppressClickWhenZoomed = true;
        public bool Verbose = true;

        private bool _guardPatched;
        private float _nextGuardAttempt;

        // Left-button drag panning while zoomed.
        private bool _dragActive;
        private int _dragInstanceId = -1;
        private bool _dragMoved;
        private Vector2 _dragLastLocal;

        public DisplayZoomController(ZoomLog log)
        {
            _log = log;
        }

        public bool Bind()
        {
            string why;
            _binding = DisplayBinding.TryCreate(_log, out why);
            if (_binding == null)
            {
                _log.Warn("Bind failed: " + why);
                return false;
            }
            return true;
        }

        public void Shutdown()
        {
            try
            {
                RestoreAllStates("plugin shutdown");
            }
            catch (Exception ex)
            {
                _log.Error("Shutdown error: " + ex);
            }
        }

        /// <summary>
        /// True while at least one video display is zoomed in: game click handlers then ignore
        /// left mouse button down so dragging does not summon the game's play-control overlay.
        /// </summary>
        public bool ShouldSuppressGameLeftClick()
        {
            if (!SuppressClickWhenZoomed || !Enabled || _states.Count == 0)
            {
                return false;
            }
            foreach (KeyValuePair<int, ZoomState> kv in _states)
            {
                if (kv.Value != null && kv.Value.Zoom > 1f + Eps)
                {
                    return true;
                }
            }
            return false;
        }

        public void ReportError(Exception ex)
        {
            float now = Time.unscaledTime;
            if (now >= _nextInputWarn)
            {
                _nextInputWarn = now + 5f;
                _log.Error("Tick exception: " + ex);
            }
        }

        public void Tick()
        {
            float now = Time.unscaledTime;
            EnsureBinding(now);
            if (_binding == null)
            {
                return;
            }

            if (now >= _nextScan)
            {
                _nextScan = now + 0.25f;
                Scan();
            }

            if (!Enabled && _lastEnabled && _states.Count > 0)
            {
                RestoreAllStates("config disabled");
            }
            _lastEnabled = Enabled;

            CleanupStates();

            if (!_guardPatched && now >= _nextGuardAttempt)
            {
                _nextGuardAttempt = now + 1f;
                _guardPatched = GameClickPatch.TryApply(_log);
            }

            if (Enabled)
            {
                HandleInput(now);
                HandleDrag(now);
            }
            else if (_dragActive)
            {
                EndDrag("config disabled");
            }

            ApplyStates();
        }

        private void EnsureBinding(float now)
        {
            if (_binding != null || now < _nextBindAttempt || _bindAttempts >= 40)
            {
                return;
            }
            _nextBindAttempt = now + 2f;
            _bindAttempts++;
            if (_bindAttempts > 1)
            {
                _log.Info("Retrying AVProVideo binding (attempt " + _bindAttempts + ")");
            }
            Bind();
        }

        private void Scan()
        {
            UnityEngine.Object[] found;
            try
            {
                found = UnityEngine.Object.FindObjectsOfType(_binding.DisplayType);
            }
            catch (Exception ex)
            {
                _log.Error("FindObjectsOfType failed: " + ex.Message);
                return;
            }

            List<Entry> previous = new List<Entry>(_entries);
            List<Entry> next = new List<Entry>(found != null ? found.Length : 0);
            HashSet<int> seen = new HashSet<int>();

            if (found != null)
            {
                for (int i = 0; i < found.Length; i++)
                {
                    UnityEngine.Object obj = found[i];
                    if (obj == null)
                    {
                        continue;
                    }
                    Component comp = obj as Component;
                    if (comp == null)
                    {
                        continue;
                    }
                    int id = comp.GetInstanceID();
                    if (!seen.Add(id))
                    {
                        continue;
                    }

                    Entry entry = FindEntry(previous, id);
                    if (entry == null)
                    {
                        entry = DescribeEntry(comp, id);
                        if (entry != null)
                        {
                            _log.Info("[display] new active DisplayUGUI '" + entry.Hierarchy + "' " +
                                      "scaleMode=" + entry.ScaleModeName +
                                      " uv=" + FmtRect(entry.BaseUv) +
                                      " " + entry.TransformInfo +
                                      " canvas={" + entry.CanvasInfo + "}" +
                                      " parentMasks={" + entry.MaskInfo + "}");
                        }
                    }
                    if (entry != null)
                    {
                        RefreshEntry(entry, comp);
                        next.Add(entry);
                    }
                }
            }

            for (int i = 0; i < previous.Count; i++)
            {
                if (!seen.Contains(previous[i].InstanceId))
                {
                    _log.Info("[display] removed/inactive DisplayUGUI '" + previous[i].Hierarchy + "'");
                }
            }

            _entries.Clear();
            _entries.AddRange(next);
        }

        private Entry DescribeEntry(Component comp, int id)
        {
            Entry e = new Entry();
            e.Component = comp;
            e.InstanceId = id;
            e.Hierarchy = BuildHierarchy(comp.transform);
            e.ScaleModeName = GetScaleModeName(comp);
            e.BaseUv = GetUv(comp);
            e.TransformInfo = DescribeTransform(comp);
            e.MaskInfo = FindParentMasks(comp.transform);
            e.CanvasInfo = DescribeCanvas(comp);
            e.Active = false;
            return e;
        }

        private void RefreshEntry(Entry e, Component comp)
        {
            e.Component = comp;
            e.Active = IsActiveDisplay(comp);
            e.RectLocal = (comp.transform as RectTransform) != null ? ((RectTransform)comp.transform).rect : default(Rect);
            e.ScreenArea = GetScreenArea(comp);
            e.ScaleModeName = GetScaleModeName(comp);
            e.HasValidTexture = InvokeHasValidTexture(comp);
            e.Texture = GetTexture(comp);
            e.Player = GetPropertyValue(_binding.PropPlayer, comp);
            e.MediaPath = GetMediaPath(e.Player);

            bool eligible = e.Active && e.HasValidTexture && e.Texture != null && e.Texture.width > 0 && e.Texture.height > 0;
            if (eligible != e.Eligible || (eligible && !e.LoggedEligible))
            {
                _log.Info("[display] '" + e.Hierarchy + "' eligible=" + eligible +
                          " active=" + e.Active +
                          " hasValidTexture=" + e.HasValidTexture +
                          " texture=" + (e.Texture != null ? e.Texture.width + "x" + e.Texture.height : "null") +
                          " media='" + (e.MediaPath ?? "") + "'" +
                          " area=" + e.ScreenArea.ToString("0"));
                if (eligible)
                {
                    e.LoggedEligible = true;
                }
            }
            e.Eligible = eligible;
        }

        private static Entry FindEntry(List<Entry> list, int id)
        {
            for (int i = 0; i < list.Count; i++)
            {
                if (list[i].InstanceId == id)
                {
                    return list[i];
                }
            }
            return null;
        }

        private Entry FindEntry(int id)
        {
            return FindEntry(_entries, id);
        }

        private static bool IsActiveDisplay(Component comp)
        {
            if (comp == null)
            {
                return false;
            }
            GameObject go = comp.gameObject;
            if (go == null || !go.activeInHierarchy)
            {
                return false;
            }
            Behaviour b = comp as Behaviour;
            if (b != null)
            {
                return b.isActiveAndEnabled;
            }
            return true;
        }

        private static float GetScreenArea(Component comp)
        {
            RectTransform rt = comp.transform as RectTransform;
            if (rt == null)
            {
                return 0f;
            }
            Rect r = rt.rect;
            Vector3 s = rt.lossyScale;
            return Mathf.Abs(r.width * r.height * s.x * s.y);
        }

        private bool IsPointerInside(Entry e, Vector3 mouse)
        {
            RectTransform rt = e.Component != null ? e.Component.transform as RectTransform : null;
            if (rt == null)
            {
                return false;
            }
            try
            {
                Camera cam = GetCanvasCamera(e.Component);
                return RectTransformUtility.RectangleContainsScreenPoint(rt, mouse, cam);
            }
            catch
            {
                return false;
            }
        }

        private static Camera GetCanvasCamera(Component comp)
        {
            try
            {
                Canvas canvas = comp.GetComponentInParent<Canvas>();
                if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay)
                {
                    return null;
                }
                return canvas.worldCamera;
            }
            catch
            {
                return null;
            }
        }

        private Entry SelectTarget(Vector3 mouse)
        {
            Entry bestContaining = null;
            float bestContainingArea = -1f;
            Entry bestAny = null;
            float bestAnyArea = -1f;
            for (int i = 0; i < _entries.Count; i++)
            {
                Entry e = _entries[i];
                if (!e.Eligible)
                {
                    continue;
                }
                float area = e.ScreenArea;
                if (area > bestAnyArea)
                {
                    bestAnyArea = area;
                    bestAny = e;
                }
                if (area > bestContainingArea && IsPointerInside(e, mouse))
                {
                    bestContainingArea = area;
                    bestContaining = e;
                }
            }
            return bestContaining ?? bestAny;
        }

        private void HandleInput(float now)
        {
            float wheel = 0f;
            bool rmbDown = false;
            try
            {
                if (_inputUnavailable)
                {
                    return;
                }
                wheel = Input.mouseScrollDelta.y;
                if (RightClickReset)
                {
                    rmbDown = Input.GetMouseButtonDown(1);
                }
            }
            catch (Exception ex)
            {
                _inputUnavailable = true;
                _log.Warn("Legacy UnityEngine.Input is unavailable (" + ex.GetType().Name + ": " + ex.Message + "); zoom input disabled.");
                return;
            }

            if (Mathf.Abs(wheel) < 0.001f && !rmbDown)
            {
                return;
            }

            Vector3 mouse = Input.mousePosition;
            Entry target = SelectTarget(mouse);
            if (target == null)
            {
                if (Verbose && Mathf.Abs(wheel) >= 0.001f && now >= _nextBoundaryLog)
                {
                    _nextBoundaryLog = now + 5f;
                    _log.Verbose("Wheel input ignored: no eligible DisplayUGUI with a valid video texture.");
                }
                return;
            }

            ZoomState state;
            if (!_states.TryGetValue(target.InstanceId, out state))
            {
                if (rmbDown)
                {
                    return;
                }
                state = CreateState(target);
            }

            if (rmbDown)
            {
                RemoveState(target, state, "right-click reset");
                return;
            }

            if (Mathf.Abs(wheel) < 0.001f)
            {
                return;
            }

            Geometry g = ComputeGeometry(target);
            if (g.LocalQuad.width <= 0f || g.LocalQuad.height <= 0f)
            {
                return;
            }

            float fx = 0.5f;
            float fy = 0.5f;
            RectTransform rt = target.Component.transform as RectTransform;
            if (rt != null)
            {
                Vector2 localMouse;
                Camera cam = GetCanvasCamera(target.Component);
                if (RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, mouse, cam, out localMouse))
                {
                    float nx = (localMouse.x - g.LocalQuad.xMin) / g.LocalQuad.width;
                    float ny = (localMouse.y - g.LocalQuad.yMin) / g.LocalQuad.height;
                    if (nx >= 0f && nx <= 1f && ny >= 0f && ny <= 1f)
                    {
                        fx = nx;
                        fy = ny;
                    }
                }
            }

            Rect current = ComputeWindow(g.E0, state.Zoom, state.CenterX, state.CenterY);
            float qx = current.xMin + fx * current.width;
            float qy = current.yMin + fy * current.height;

            float dir = wheel > 0f ? 1f : -1f;
            float oldZoom = state.Zoom;
            float newZoom = Mathf.Clamp(oldZoom * (dir > 0f ? ZoomStep : 1f / ZoomStep), 1f, MaxZoom);
            if (Mathf.Abs(newZoom - oldZoom) < Eps)
            {
                if (Verbose && now >= _nextBoundaryLog)
                {
                    _nextBoundaryLog = now + 1f;
                    _log.Verbose("Zoom limit reached: " + oldZoom.ToString("0.00") + "x (min=1 max=" + MaxZoom.ToString("0.00") + ")");
                }
                return;
            }

            float w2 = g.E0.width / newZoom;
            float h2 = g.E0.height / newZoom;
            float cx = qx + (0.5f - fx) * w2;
            float cy = qy + (0.5f - fy) * h2;
            cx = Mathf.Clamp(cx, g.E0.xMin + w2 * 0.5f, g.E0.xMax - w2 * 0.5f);
            cy = Mathf.Clamp(cy, g.E0.yMin + h2 * 0.5f, g.E0.yMax - h2 * 0.5f);

            state.Zoom = newZoom;
            state.CenterX = cx;
            state.CenterY = cy;
            state.LastMedia = target.MediaPath;

            ApplyState(target, state, g);

            Rect window = ComputeWindow(g.E0, newZoom, cx, cy);
            Rect raw = ToRawUv(window, g);
            _log.Info("zoom " + oldZoom.ToString("0.00") + "x -> " + newZoom.ToString("0.00") + "x" +
                      " anchor=(" + fx.ToString("0.00") + "," + fy.ToString("0.00") + ")" +
                      " window=(" + FmtRect(window) + ")" +
                      " rawUv=(" + FmtRect(raw) + ")" +
                      " mode=" + target.ScaleModeName +
                      " texAspect=" + g.TexAspect.ToString("0.000") +
                      " media='" + (target.MediaPath ?? "") + "'" +
                      " target='" + target.Hierarchy + "'");

            if (newZoom <= 1f + Eps)
            {
                RemoveState(target, state, "zoomed back to 1x");
            }
        }

        private void HandleDrag(float now)
        {
            if (!LeftDragPan)
            {
                if (_dragActive)
                {
                    EndDrag("drag-pan disabled");
                }
                return;
            }
            if (_inputUnavailable)
            {
                return;
            }

            bool held;
            try
            {
                held = Input.GetMouseButton(0);
            }
            catch
            {
                return;
            }

            if (!held)
            {
                if (_dragActive)
                {
                    EndDrag("released");
                }
                return;
            }

            if (!_dragActive)
            {
                bool down;
                try
                {
                    down = Input.GetMouseButtonDown(0);
                }
                catch
                {
                    return;
                }
                if (!down)
                {
                    return;
                }

                Vector3 mouseDown = Input.mousePosition;
                Entry target = SelectTarget(mouseDown);
                if (target == null || !IsPointerInside(target, mouseDown))
                {
                    return;
                }
                ZoomState st;
                if (!_states.TryGetValue(target.InstanceId, out st) || st.Zoom <= 1f + Eps)
                {
                    return;
                }
                RectTransform rt = target.Component != null ? target.Component.transform as RectTransform : null;
                if (rt == null)
                {
                    return;
                }
                Vector2 local;
                Camera cam = GetCanvasCamera(target.Component);
                if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt, mouseDown, cam, out local))
                {
                    return;
                }
                _dragActive = true;
                _dragInstanceId = target.InstanceId;
                _dragMoved = false;
                _dragLastLocal = local;
                return;
            }

            Entry entry = FindEntry(_dragInstanceId);
            ZoomState state;
            if (entry == null || !entry.Eligible || !_states.TryGetValue(_dragInstanceId, out state))
            {
                EndDrag("zoom target lost");
                return;
            }
            if (state.Zoom <= 1f + Eps)
            {
                EndDrag("zoom back to 1x");
                return;
            }

            RectTransform rt2 = entry.Component != null ? entry.Component.transform as RectTransform : null;
            if (rt2 == null)
            {
                EndDrag("target transform lost");
                return;
            }
            Vector2 localNow;
            Camera cam2 = GetCanvasCamera(entry.Component);
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rt2, Input.mousePosition, cam2, out localNow))
            {
                return;
            }
            Vector2 delta = localNow - _dragLastLocal;
            _dragLastLocal = localNow;
            if (Mathf.Abs(delta.x) < 1e-5f && Mathf.Abs(delta.y) < 1e-5f)
            {
                return;
            }

            Geometry g = ComputeGeometry(entry);
            if (g.LocalQuad.width <= 0f || g.LocalQuad.height <= 0f)
            {
                return;
            }
            Rect window = ComputeWindow(g.E0, state.Zoom, state.CenterX, state.CenterY);
            float w = g.E0.width / state.Zoom;
            float h = g.E0.height / state.Zoom;
            // Dragging the picture right moves the view window left in image UV space.
            float cx = state.CenterX - delta.x / g.LocalQuad.width * window.width;
            float cy = state.CenterY - delta.y / g.LocalQuad.height * window.height;
            cx = Mathf.Clamp(cx, g.E0.xMin + w * 0.5f, g.E0.xMax - w * 0.5f);
            cy = Mathf.Clamp(cy, g.E0.yMin + h * 0.5f, g.E0.yMax - h * 0.5f);

            if (!_dragMoved)
            {
                _dragMoved = true;
                _log.Info("drag start target='" + entry.Hierarchy + "' zoom=" + state.Zoom.ToString("0.00") + "x center=(" + state.CenterX.ToString("0.000") + "," + state.CenterY.ToString("0.000") + ")");
            }

            if (Mathf.Abs(cx - state.CenterX) > 1e-6f || Mathf.Abs(cy - state.CenterY) > 1e-6f)
            {
                state.CenterX = cx;
                state.CenterY = cy;
                ApplyState(entry, state, g);
            }
        }

        private void EndDrag(string reason)
        {
            if (!_dragActive)
            {
                return;
            }
            ZoomState st;
            bool hasState = _states.TryGetValue(_dragInstanceId, out st);
            bool moved = _dragMoved;
            _dragActive = false;
            _dragMoved = false;
            _dragInstanceId = -1;
            if (hasState && moved)
            {
                _log.Info("drag end (" + reason + ") zoom=" + st.Zoom.ToString("0.00") + "x center=(" + st.CenterX.ToString("0.000") + "," + st.CenterY.ToString("0.000") + ")");
            }
            else if (Verbose)
            {
                _log.Verbose("drag end (" + reason + ")" + (moved ? "" : " without movement"));
            }
        }

        private ZoomState CreateState(Entry target)
        {
            ZoomState st = new ZoomState();
            st.InstanceId = target.InstanceId;
            st.Component = target.Component;
            st.Hierarchy = target.Hierarchy;
            st.BaseUv = GetUv(target.Component);
            st.LastMedia = target.MediaPath;
            st.Zoom = 1f;
            st.CenterX = 0.5f;
            st.CenterY = 0.5f;
            _states[target.InstanceId] = st;
            _log.Info("zoom session start target='" + st.Hierarchy + "'" +
                      " baseUv=(" + FmtRect(st.BaseUv) + ")" +
                      " scaleMode=" + target.ScaleModeName +
                      " media='" + (target.MediaPath ?? "") + "'");
            if (Mathf.Abs(st.BaseUv.x) > 0.001f || Mathf.Abs(st.BaseUv.y) > 0.001f ||
                Mathf.Abs(st.BaseUv.width - 1f) > 0.001f || Mathf.Abs(st.BaseUv.height - 1f) > 0.001f)
            {
                _log.Warn("DisplayUGUI base uvRect is not (0,0,1,1): (" + FmtRect(st.BaseUv) + "); zoom math assumes full-image base and will restore this base on reset.");
            }
            return st;
        }

        private void CleanupStates()
        {
            if (_states.Count == 0)
            {
                return;
            }
            List<int> keys = new List<int>(_states.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                ZoomState st;
                if (!_states.TryGetValue(keys[i], out st))
                {
                    continue;
                }
                Entry e = FindEntry(keys[i]);
                if (e == null || !e.Active)
                {
                    if (e == null)
                    {
                        try
                        {
                            if (st.Component != null)
                            {
                                Component c = st.Component as Component;
                                if (c != null)
                                {
                                    SetUv(c, st.BaseUv);
                                    _log.Info("zoom state dropped (display disappeared) target='" + st.Hierarchy + "' restored base uv");
                                }
                            }
                        }
                        catch (Exception ex)
                        {
                            _log.Warn("restore on disappeared display failed: " + ex.Message);
                        }
                        _states.Remove(st.InstanceId);
                    }
                    else
                    {
                        RemoveState(e, st, "display inactive");
                    }
                    continue;
                }

                if (ResetOnMediaChange && !string.IsNullOrEmpty(st.LastMedia) && !string.IsNullOrEmpty(e.MediaPath) &&
                    !string.Equals(st.LastMedia, e.MediaPath, StringComparison.Ordinal))
                {
                    RemoveState(e, st, "media changed '" + st.LastMedia + "' -> '" + e.MediaPath + "'");
                }
            }
        }

        private void ApplyStates()
        {
            if (_states.Count == 0)
            {
                return;
            }
            List<int> keys = new List<int>(_states.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                ZoomState st;
                if (!_states.TryGetValue(keys[i], out st))
                {
                    continue;
                }
                Entry e = FindEntry(keys[i]);
                if (e == null || !e.Eligible)
                {
                    continue;
                }
                Geometry g = ComputeGeometry(e);
                ApplyState(e, st, g);
            }
        }

        private void ApplyState(Entry e, ZoomState st, Geometry g)
        {
            Rect window = ComputeWindow(g.E0, st.Zoom, st.CenterX, st.CenterY);
            Rect raw = ToRawUv(window, g);
            Rect current = GetUv(e.Component);
            if (!ApproxEqual(current, raw))
            {
                SetUv(e.Component, raw);
            }
        }

        private void RemoveState(Entry e, ZoomState st, string reason)
        {
            try
            {
                if (e != null && e.Component != null)
                {
                    SetUv(e.Component, st.BaseUv);
                }
                else if (st.Component != null)
                {
                    Component c = st.Component as Component;
                    if (c != null)
                    {
                        SetUv(c, st.BaseUv);
                    }
                }
            }
            catch (Exception ex)
            {
                _log.Warn("Restore uvRect failed: " + ex.Message);
            }
            _states.Remove(st.InstanceId);
            if (_dragActive && _dragInstanceId == st.InstanceId)
            {
                _dragActive = false;
                _dragMoved = false;
                _dragInstanceId = -1;
            }
            _log.Info("zoom reset to 1.00x (" + reason + ")" +
                      " target='" + (e != null ? e.Hierarchy : st.Hierarchy) + "'" +
                      " restoredUv=(" + FmtRect(st.BaseUv) + ")");
        }

        private void RestoreAllStates(string reason)
        {
            if (_states.Count == 0)
            {
                return;
            }
            List<int> keys = new List<int>(_states.Keys);
            for (int i = 0; i < keys.Count; i++)
            {
                ZoomState st;
                if (!_states.TryGetValue(keys[i], out st))
                {
                    continue;
                }
                Entry e = FindEntry(keys[i]);
                RemoveState(e, st, reason);
            }
        }

        // ---------- geometry / uv math ----------

        private Geometry ComputeGeometry(Entry e)
        {
            Geometry g = new Geometry();
            RectTransform rt = e.Component != null ? e.Component.transform as RectTransform : null;
            Rect local = rt != null ? rt.rect : new Rect(0f, 0f, 1f, 1f);
            float texAspect = GetTextureAspect(e);
            if (texAspect <= Eps)
            {
                texAspect = 16f / 9f;
            }
            g.TexAspect = texAspect;
            float rectAspect = local.height > 0f ? local.width / local.height : 1f;
            bool crop = string.Equals(e.ScaleModeName, "ScaleAndCrop", StringComparison.Ordinal);
            bool fit = string.Equals(e.ScaleModeName, "ScaleToFit", StringComparison.Ordinal);

            if (crop)
            {
                // Mirrors DisplayUGUI.GetDrawingDimensions: the raw uvRect is shrunk around
                // uv-center (0.5, 0.5) so the image fills the rect without distortion.
                float fw = 1f;
                float fh = 1f;
                if (rectAspect > texAspect)
                {
                    fh = texAspect / rectAspect;
                }
                else
                {
                    fw = rectAspect / texAspect;
                }
                g.FW = fw;
                g.FH = fh;
                g.E0 = new Rect(0.5f - 0.5f * fw, 0.5f - 0.5f * fh, fw, fh);
                g.LocalQuad = local;
                g.CopyUvDirect = false;
            }
            else if (fit)
            {
                // Mirrors DisplayUGUI.GetDrawingDimensions ScaleToFit: aspect-correct image inside rect.
                g.FW = 1f;
                g.FH = 1f;
                g.E0 = new Rect(0f, 0f, 1f, 1f);
                Vector2 pivot = rt != null ? rt.pivot : new Vector2(0.5f, 0.5f);
                if (texAspect > rectAspect)
                {
                    float nh = local.width / texAspect;
                    g.LocalQuad = new Rect(local.xMin, local.yMin + (local.height - nh) * pivot.y, local.width, nh);
                }
                else
                {
                    float nw = local.height * texAspect;
                    g.LocalQuad = new Rect(local.xMin + (local.width - nw) * pivot.x, local.yMin, nw, local.height);
                }
                g.CopyUvDirect = true;
            }
            else
            {
                // StretchToFill (or unknown): DisplayUGUI leaves the rect as-is and the image
                // stretches across the whole rect; uv maps linearly across localRect.
                g.FW = 1f;
                g.FH = 1f;
                g.E0 = new Rect(0f, 0f, 1f, 1f);
                g.LocalQuad = local;
                g.CopyUvDirect = true;
            }
            return g;
        }

        private static Rect ComputeWindow(Rect e0, float zoom, float cx, float cy)
        {
            if (zoom < 1f)
            {
                zoom = 1f;
            }
            float w = e0.width / zoom;
            float h = e0.height / zoom;
            float x = Mathf.Clamp(cx - w * 0.5f, e0.xMin, e0.xMax - w);
            float y = Mathf.Clamp(cy - h * 0.5f, e0.yMin, e0.yMax - h);
            return new Rect(x, y, w, h);
        }

        private static Rect ToRawUv(Rect window, Geometry g)
        {
            if (g.CopyUvDirect)
            {
                return window;
            }
            float fw = g.FW > Eps ? g.FW : 1f;
            float fh = g.FH > Eps ? g.FH : 1f;
            float x = 0.5f + (window.xMin - 0.5f) / fw;
            float y = 0.5f + (window.yMin - 0.5f) / fh;
            return new Rect(x, y, window.width / fw, window.height / fh);
        }

        private float GetTextureAspect(Entry e)
        {
            Texture tex = e.Texture;
            if (tex == null)
            {
                return 0f;
            }
            float vx = tex.width;
            float vy = tex.height;
            object player = e.Player;
            try
            {
                object producer = GetPropertyValue(_binding.PropTextureProducer, player);
                if (producer != null)
                {
                    if (_binding.MethodGetTexturePixelAspectRatio != null)
                    {
                        object raw = _binding.MethodGetTexturePixelAspectRatio.Invoke(producer, null);
                        if (raw is float)
                        {
                            float par = (float)raw;
                            if (par > 0f)
                            {
                                if (par > 1f)
                                {
                                    vx *= par;
                                }
                                else
                                {
                                    vy /= par;
                                }
                            }
                        }
                    }
                    string alpha = InvokeToString(producer, _binding.MethodGetTextureAlphaPacking);
                    string stereo = InvokeToString(producer, _binding.MethodGetTextureStereoPacking);
                    if (alpha == "LeftRight" || stereo == "LeftRight")
                    {
                        vx *= 0.5f;
                    }
                    else if (alpha == "TopBottom" || stereo == "TopBottom")
                    {
                        vy *= 0.5f;
                    }
                }
            }
            catch
            {
            }
            return vy > 0f ? vx / vy : 0f;
        }

        private static string InvokeToString(object target, MethodInfo method)
        {
            if (target == null || method == null)
            {
                return null;
            }
            try
            {
                object r = method.Invoke(target, null);
                return r != null ? r.ToString() : null;
            }
            catch
            {
                return null;
            }
        }

        // ---------- reflection helpers ----------

        private string GetScaleModeName(Component comp)
        {
            object v = GetPropertyValue(_binding.PropScaleMode, comp);
            return v != null ? v.ToString() : "ScaleToFit";
        }

        private Rect GetUv(Component comp)
        {
            try
            {
                if (_binding.PropUvRect != null)
                {
                    object v = _binding.PropUvRect.GetValue(comp, null);
                    if (v is Rect)
                    {
                        return (Rect)v;
                    }
                }
                if (_binding.PropUvRectUpper != null)
                {
                    object v = _binding.PropUvRectUpper.GetValue(comp, null);
                    if (v is Rect)
                    {
                        return (Rect)v;
                    }
                }
                if (_binding.FieldUvRect != null)
                {
                    object v = _binding.FieldUvRect.GetValue(comp);
                    if (v is Rect)
                    {
                        return (Rect)v;
                    }
                }
            }
            catch
            {
            }
            return new Rect(0f, 0f, 1f, 1f);
        }

        private void SetUv(Component comp, Rect raw)
        {
            try
            {
                if (_binding.PropUvRect != null)
                {
                    _binding.PropUvRect.SetValue(comp, raw, null);
                    return;
                }
                if (_binding.PropUvRectUpper != null)
                {
                    _binding.PropUvRectUpper.SetValue(comp, raw, null);
                    if (_binding.MethodSetVerticesDirty != null)
                    {
                        _binding.MethodSetVerticesDirty.Invoke(comp, null);
                    }
                    return;
                }
                if (_binding.FieldUvRect != null)
                {
                    _binding.FieldUvRect.SetValue(comp, raw);
                    if (_binding.MethodSetVerticesDirty != null)
                    {
                        _binding.MethodSetVerticesDirty.Invoke(comp, null);
                    }
                }
            }
            catch (Exception ex)
            {
                _log.Warn("SetUv failed: " + ex.Message);
            }
        }

        private bool InvokeHasValidTexture(Component comp)
        {
            if (_binding.MethodHasValidTexture == null)
            {
                return false;
            }
            try
            {
                object r = _binding.MethodHasValidTexture.Invoke(comp, null);
                return r is bool && (bool)r;
            }
            catch
            {
                return false;
            }
        }

        private Texture GetTexture(Component comp)
        {
            object v = GetPropertyValue(_binding.PropMainTexture, comp);
            return v as Texture;
        }

        private string GetMediaPath(object player)
        {
            if (player == null)
            {
                return string.Empty;
            }
            try
            {
                object mp = GetPropertyValue(_binding.PropMediaPath, player);
                if (mp == null)
                {
                    return string.Empty;
                }
                object path = GetPropertyValue(_binding.PropMediaPathPath, mp);
                return path as string ?? string.Empty;
            }
            catch
            {
                return string.Empty;
            }
        }

        private static object GetPropertyValue(PropertyInfo prop, object target)
        {
            if (prop == null || target == null)
            {
                return null;
            }
            try
            {
                return prop.GetValue(target, null);
            }
            catch
            {
                return null;
            }
        }

        // ---------- logging helpers ----------

        private static bool ApproxEqual(Rect a, Rect b)
        {
            return Mathf.Abs(a.x - b.x) < 1e-5f && Mathf.Abs(a.y - b.y) < 1e-5f &&
                   Mathf.Abs(a.width - b.width) < 1e-5f && Mathf.Abs(a.height - b.height) < 1e-5f;
        }

        private static string FmtRect(Rect r)
        {
            return r.x.ToString("0.000") + "," + r.y.ToString("0.000") + "," + r.width.ToString("0.000") + "," + r.height.ToString("0.000");
        }

        private static string BuildHierarchy(Transform t)
        {
            List<string> parts = new List<string>();
            int guard = 0;
            while (t != null && guard++ < 64)
            {
                string n = t.name;
                if (string.IsNullOrEmpty(n))
                {
                    n = "(unnamed)";
                }
                parts.Add(n + "[" + t.GetSiblingIndex() + "]");
                t = t.parent;
            }
            parts.Reverse();
            return string.Join("/", parts.ToArray());
        }

        private static string DescribeTransform(Component comp)
        {
            try
            {
                RectTransform rt = comp.transform as RectTransform;
                if (rt == null)
                {
                    return "rectTransform=null";
                }
                Rect r = rt.rect;
                Vector2 p = rt.pivot;
                Vector2 amin = rt.anchorMin;
                Vector2 amax = rt.anchorMax;
                Vector2 ap = rt.anchoredPosition;
                Vector3 ls = rt.localScale;
                Vector3 lossy = rt.lossyScale;
                return "rect=(" + r.x.ToString("0.0") + "," + r.y.ToString("0.0") + "," + r.width.ToString("0.0") + "," + r.height.ToString("0.0") + ")" +
                       " pivot=(" + p.x.ToString("0.00") + "," + p.y.ToString("0.00") + ")" +
                       " anchors=(" + amin.x.ToString("0.00") + "," + amin.y.ToString("0.00") + ")-(" + amax.x.ToString("0.00") + "," + amax.y.ToString("0.00") + ")" +
                       " anchoredPos=(" + ap.x.ToString("0.0") + "," + ap.y.ToString("0.0") + ")" +
                       " localScale=(" + ls.x.ToString("0.00") + "," + ls.y.ToString("0.00") + "," + ls.z.ToString("0.00") + ")" +
                       " lossyScale=(" + lossy.x.ToString("0.00") + "," + lossy.y.ToString("0.00") + ")";
            }
            catch (Exception ex)
            {
                return "transformInfoError=" + ex.Message;
            }
        }

        private static string FindParentMasks(Transform t)
        {
            List<string> masks = new List<string>();
            int guard = 0;
            Transform cur = t;
            while (cur != null && guard++ < 32)
            {
                Component[] comps = cur.GetComponents<Component>();
                for (int i = 0; i < comps.Length; i++)
                {
                    Component c = comps[i];
                    if (c == null)
                    {
                        continue;
                    }
                    string tn = c.GetType().Name;
                    if (tn == "Mask" || tn == "RectMask2D")
                    {
                        masks.Add(tn + "@" + cur.name);
                    }
                }
                if (cur.name == "Canvas" || cur.GetComponent<Canvas>() != null)
                {
                    break;
                }
                cur = cur.parent;
            }
            return masks.Count == 0 ? "none" : string.Join(",", masks.ToArray());
        }

        private static string DescribeCanvas(Component comp)
        {
            try
            {
                Canvas c = comp.GetComponentInParent<Canvas>();
                if (c == null)
                {
                    return "none";
                }
                Camera cam = c.renderMode == RenderMode.ScreenSpaceOverlay ? null : c.worldCamera;
                return "name=" + c.name +
                       " mode=" + c.renderMode +
                       " camera=" + (cam != null ? cam.name : "null") +
                       " sortingOrder=" + c.sortingOrder;
            }
            catch (Exception ex)
            {
                return "error:" + ex.Message;
            }
        }
    }
}
