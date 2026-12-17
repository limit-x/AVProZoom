using System;
using System.Collections.Generic;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace AVProZoom
{
    /// <summary>
    /// Replacement called from patched game methods instead of UnityEngine.Input.GetMouseButtonDown.
    /// While the video is zoomed, left button down is hidden from the game's own click handlers
    /// (so it does not summon the play-control overlay / dimmer), while UGUI EventSystem and our
    /// own plugin still see the real input.
    /// </summary>
    internal static class ZoomInputGuard
    {
        private static Func<bool> _suppressProvider;

        public static void SetProvider(Func<bool> provider)
        {
            _suppressProvider = provider;
        }

        public static bool GetMouseButtonDown(int button)
        {
            bool raw = Input.GetMouseButtonDown(button);
            if (!raw || button != 0)
            {
                return raw;
            }
            Func<bool> provider = _suppressProvider;
            if (provider == null)
            {
                return true;
            }
            try
            {
                return !provider();
            }
            catch
            {
                return true;
            }
        }
    }

    /// <summary>
    /// Scans loaded game assemblies for methods that call UnityEngine.Input.GetMouseButtonDown and
    /// rewrites those calls to ZoomInputGuard.GetMouseButtonDown via a Harmony transpiler.
    /// No game class names are hardcoded; if the game has no such calls nothing is patched.
    /// </summary>
    internal static class GameClickPatch
    {
        private static readonly HashSet<MethodBase> Patched = new HashSet<MethodBase>();
        private static Harmony _harmony;
        private static bool _done;
        private static bool _failed;

        public static bool TryApply(ZoomLog log)
        {
            if (_done)
            {
                return true;
            }
            if (_failed)
            {
                return false;
            }
            try
            {
                if (_harmony == null)
                {
                    _harmony = new Harmony(ZoomPlugin.PluginGuid + ".clickpatch");
                }
                MethodInfo transpiler = typeof(GameClickPatch).GetMethod("Transpiler", BindingFlags.Public | BindingFlags.Static);
                if (transpiler == null)
                {
                    _failed = true;
                    log.Warn("click-guard transpiler method not found");
                    return false;
                }
                HarmonyMethod hm = new HarmonyMethod(transpiler);
                Type inputType = typeof(Input);

                Assembly[] assemblies = AppDomain.CurrentDomain.GetAssemblies();
                for (int ai = 0; ai < assemblies.Length; ai++)
                {
                    Assembly asm = assemblies[ai];
                    string asmName;
                    try
                    {
                        asmName = asm.GetName().Name ?? string.Empty;
                    }
                    catch
                    {
                        continue;
                    }
                    if (IsIgnoredAssembly(asmName) || asm == typeof(GameClickPatch).Assembly)
                    {
                        continue;
                    }

                    Type[] types;
                    try
                    {
                        types = asm.GetTypes();
                    }
                    catch (ReflectionTypeLoadException ex)
                    {
                        types = ex.Types;
                    }
                    catch
                    {
                        continue;
                    }
                    if (types == null)
                    {
                        continue;
                    }

                    for (int ti = 0; ti < types.Length; ti++)
                    {
                        Type t = types[ti];
                        if (t == null)
                        {
                            continue;
                        }
                        if (t.Namespace == "AVProZoom")
                        {
                            continue;
                        }
                        MethodInfo[] methods;
                        try
                        {
                            methods = t.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static | BindingFlags.DeclaredOnly);
                        }
                        catch
                        {
                            continue;
                        }
                        for (int mi = 0; mi < methods.Length; mi++)
                        {
                            MethodInfo m = methods[mi];
                            if (Patched.Contains(m))
                            {
                                continue;
                            }
                            if (!CallsGetMouseButtonDown(m, inputType))
                            {
                                continue;
                            }
                            try
                            {
                                _harmony.Patch(m, transpiler: hm);
                                Patched.Add(m);
                                log.Info("click-guard patched: " + t.FullName + "." + m.Name);
                            }
                            catch (Exception ex)
                            {
                                log.Warn("click-guard patch failed for " + t.FullName + "." + m.Name + ": " + ex.Message);
                            }
                        }
                    }
                }

                if (Patched.Count > 0)
                {
                    _done = true;
                    log.Info("click-guard active on " + Patched.Count + " game method(s): left click while zoomed will not summon game play controls.");
                    return true;
                }
            }
            catch (Exception ex)
            {
                _failed = true;
                log.Warn("click-guard scan failed: " + ex.Message);
            }
            return false;
        }

        private static bool IsIgnoredAssembly(string name)
        {
            if (string.IsNullOrEmpty(name))
            {
                return true;
            }
            return name.StartsWith("UnityEngine", StringComparison.Ordinal) ||
                   name.StartsWith("Unity.", StringComparison.Ordinal) ||
                   name.StartsWith("System", StringComparison.Ordinal) ||
                   name == "mscorlib" ||
                   name == "netstandard" ||
                   name == "WindowsBase" ||
                   name.StartsWith("Mono.", StringComparison.Ordinal) ||
                   name == "MonoBleedingEdge" ||
                   name.StartsWith("BepInEx", StringComparison.Ordinal) ||
                   name.StartsWith("0Harmony", StringComparison.Ordinal) ||
                   name.StartsWith("HarmonyX", StringComparison.Ordinal) ||
                   name == "AVProZoom" ||
                   name.StartsWith("Sentry", StringComparison.Ordinal) ||
                   name.StartsWith("Newtonsoft", StringComparison.Ordinal) ||
                   name.StartsWith("Google.", StringComparison.Ordinal) ||
                   name.StartsWith("DOTween", StringComparison.Ordinal) ||
                   name == "LitJson" ||
                   name.StartsWith("ICSharpCode", StringComparison.Ordinal) ||
                   name.StartsWith("Steamworks", StringComparison.Ordinal) ||
                   name.StartsWith("GameFramework", StringComparison.Ordinal) ||
                   name.StartsWith("UnityGameFramework", StringComparison.Ordinal);
        }

        private static bool CallsGetMouseButtonDown(MethodInfo method, Type inputType)
        {
            try
            {
                MethodBody body = method.GetMethodBody();
                if (body == null)
                {
                    return false;
                }
                byte[] il = body.GetILAsByteArray();
                if (il == null || il.Length < 5)
                {
                    return false;
                }
                Module module = method.Module;
                for (int i = 0; i <= il.Length - 5; i++)
                {
                    byte op = il[i];
                    if (op != 0x28 && op != 0x6A) // call / callvirt
                    {
                        continue;
                    }
                    int token = il[i + 1] | (il[i + 2] << 8) | (il[i + 3] << 16) | (il[i + 4] << 24);
                    MethodBase target;
                    try
                    {
                        target = module.ResolveMethod(token);
                    }
                    catch
                    {
                        continue;
                    }
                    if (target != null && target.Name == "GetMouseButtonDown" && target.DeclaringType == inputType)
                    {
                        return true;
                    }
                }
            }
            catch
            {
            }
            return false;
        }

        public static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
        {
            MethodInfo replacement = typeof(ZoomInputGuard).GetMethod("GetMouseButtonDown", BindingFlags.Public | BindingFlags.Static);
            Type inputType = typeof(Input);
            foreach (CodeInstruction ins in instructions)
            {
                if ((ins.opcode == OpCodes.Call || ins.opcode == OpCodes.Callvirt) &&
                    ins.operand is MethodBase &&
                    ((MethodBase)ins.operand).Name == "GetMouseButtonDown" &&
                    ((MethodBase)ins.operand).DeclaringType == inputType)
                {
                    ins.opcode = OpCodes.Call;
                    ins.operand = replacement;
                }
                yield return ins;
            }
        }
    }
}
