using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;

public static class AuditAllUI
{
    public static string RunAudit()
    {
        var sb = new StringBuilder();
        string originalScene = SceneManager.GetActiveScene().path;

        // 1. Check Build Settings
        sb.AppendLine("=== BUILD SETTINGS ===");
        var buildScenes = EditorBuildSettings.scenes;
        var buildSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < buildScenes.Length; i++)
        {
            sb.AppendLine($"[{i}] enabled={buildScenes[i].enabled} path={buildScenes[i].path}");
            buildSet.Add(buildScenes[i].path);
        }

        string[] allSceneGuids = AssetDatabase.FindAssets("t:Scene", new[] { "Assets/Scenes" });
        foreach (string guid in allSceneGuids)
        {
            string p = AssetDatabase.GUIDToAssetPath(guid);
            if (!buildSet.Contains(p))
            {
                sb.AppendLine($"[MISSING FROM BUILD SETTINGS] {p}");
            }
        }

        // 2. Audit each scene
        sb.AppendLine("\n=== SCENE AUDIT ===");
        foreach (string guid in allSceneGuids)
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            sb.AppendLine($"\n--- Scene: {scene.name} ({path}) ---");

            var roots = scene.GetRootGameObjects();
            int missingScripts = 0;
            int brokenPersistentEvents = 0;
            int nullScrollRefs = 0;
            int totalButtons = 0;
            int buttonsNoListenersAndNoCode = 0;

            bool hasCanvas = false;
            bool hasResponsiveScaler = false;
            bool hasSafeArea = false;
            bool hasEventSystem = false;

            foreach (var root in roots)
            {
                if (root.GetComponentInChildren<UnityEngine.EventSystems.EventSystem>(true) != null)
                    hasEventSystem = true;

                var canvases = root.GetComponentsInChildren<Canvas>(true);
                foreach (var c in canvases)
                {
                    if (c.renderMode == RenderMode.ScreenSpaceOverlay || c.renderMode == RenderMode.ScreenSpaceCamera)
                    {
                        hasCanvas = true;
                        var rcs = c.GetComponent<ResponsiveCanvasScaler>();
                        if (rcs != null) hasResponsiveScaler = true;
                        var scaler = c.GetComponent<CanvasScaler>();
                        sb.AppendLine($"  Canvas '{c.name}': mode={c.renderMode}, scaler={(scaler != null ? $"{scaler.uiScaleMode} {scaler.referenceResolution.x}x{scaler.referenceResolution.y} match={scaler.matchWidthOrHeight}" : "NONE")}, ResponsiveScaler={rcs != null}");

                        var saf = c.GetComponentInChildren<SafeAreaFitter>(true);
                        if (saf != null) hasSafeArea = true;
                    }
                }

                var transforms = root.GetComponentsInChildren<Transform>(true);
                foreach (var tf in transforms)
                {
                    var comps = tf.GetComponents<Component>();
                    for (int i = 0; i < comps.Length; i++)
                    {
                        if (comps[i] == null)
                        {
                            missingScripts++;
                            sb.AppendLine($"  [MISSING SCRIPT] {GetPath(tf)}");
                        }
                    }

                    var sr = tf.GetComponent<ScrollRect>();
                    if (sr != null && (sr.content == null || sr.viewport == null))
                    {
                        nullScrollRefs++;
                        sb.AppendLine($"  [SCROLLRECT NULL] {GetPath(tf)} content={sr.content != null} viewport={sr.viewport != null}");
                    }

                    var btn = tf.GetComponent<Button>();
                    if (btn != null)
                    {
                        totalButtons++;
                        int pCount = btn.onClick.GetPersistentEventCount();
                        for (int p = 0; p < pCount; p++)
                        {
                            var tgt = btn.onClick.GetPersistentTarget(p);
                            var m = btn.onClick.GetPersistentMethodName(p);
                            if (tgt == null || string.IsNullOrEmpty(m))
                            {
                                brokenPersistentEvents++;
                                sb.AppendLine($"  [BROKEN ONCLICK] {GetPath(tf)} slot={p} tgt={(tgt == null ? "NULL" : tgt.name)} method='{m}'");
                            }
                        }

                        // Check if button is inactive or has 0 persistent events (might be wired by code)
                        if (pCount == 0)
                        {
                            buttonsNoListenersAndNoCode++;
                            sb.AppendLine($"  [BTN 0 PERSISTENT] {GetPath(tf)} activeSelf={tf.gameObject.activeSelf} activeInHierarchy={tf.gameObject.activeInHierarchy}");
                        }
                        else
                        {
                            string listeners = "";
                            for (int p = 0; p < pCount; p++)
                            {
                                var tgt = btn.onClick.GetPersistentTarget(p);
                                listeners += $"{(tgt != null ? tgt.GetType().Name : "NULL")}.{btn.onClick.GetPersistentMethodName(p)}; ";
                            }
                            sb.AppendLine($"  [BTN PERSISTENT] {GetPath(tf)} -> {listeners}");
                        }
                    }
                }

                // Check custom UI scripts Inspector serialization
                CheckSerializedRefs(root, sb);
            }

            sb.AppendLine($"  Summary: EventSystem={hasEventSystem}, Canvas={hasCanvas}, ResponsiveScaler={hasResponsiveScaler}, SafeArea={hasSafeArea}, Buttons={totalButtons} (0-persistent={buttonsNoListenersAndNoCode}), MissingScripts={missingScripts}, BrokenEvents={brokenPersistentEvents}, NullScrolls={nullScrollRefs}");
        }

        if (!string.IsNullOrEmpty(originalScene))
        {
            EditorSceneManager.OpenScene(originalScene, OpenSceneMode.Single);
        }

        string outPath = @"C:\Users\dinhhoang\.gemini\antigravity\brain\434a7dc4-4dc0-4e35-b4d8-9db3d10c5c2a\scratch\audit_report.txt";
        File.WriteAllText(outPath, sb.ToString(), Encoding.UTF8);
        return "Audit written to " + outPath;
    }

    private static void CheckSerializedRefs(GameObject root, StringBuilder sb)
    {
        var mbs = root.GetComponentsInChildren<MonoBehaviour>(true);
        foreach (var mb in mbs)
        {
            if (mb == null) continue;
            string typeName = mb.GetType().Name;
            if (typeName == "MainScreenUI" || typeName == "BottomTabManager" || typeName == "SubTabGroupManager" ||
                typeName == "PhuBanManager" || typeName == "StageSelectManager" || typeName == "StageChestUI" ||
                typeName == "CombatSceneUI" || typeName == "LoadingManager" || typeName == "BagFilterTabUI" ||
                typeName == "SceneBackButton" || typeName == "FloatingFlame" || typeName == "ScrollingMistLayer" ||
                typeName == "SpiritEmberSpawner" || typeName == "RuneGlowPulse")
            {
                var so = new SerializedObject(mb);
                var prop = so.GetIterator();
                var nulls = new List<string>();
                while (prop.NextVisible(true))
                {
                    if (prop.name == "m_Script") continue;
                    if (prop.propertyType == SerializedPropertyType.ObjectReference && prop.objectReferenceValue == null)
                    {
                        nulls.Add(prop.propertyPath);
                    }
                }
                sb.AppendLine($"  [SCRIPT] {typeName} on {GetPath(mb.transform)} | nullRefs={(nulls.Count == 0 ? "NONE" : string.Join(", ", nulls))}");
            }
        }
    }

    private static string GetPath(Transform tf)
    {
        var names = new Stack<string>();
        while (tf != null)
        {
            names.Push(tf.name);
            tf = tf.parent;
        }
        return string.Join("/", names);
    }
}
