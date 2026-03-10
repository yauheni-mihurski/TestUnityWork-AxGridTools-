using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Template.Editor
{
    /// <summary>
    /// Применяет подготовку проекта: манифест пакетов, R3 из хранилища, папки и asmdef.
    /// Меню: Template → Apply Project Setup
    /// </summary>
    public static class TemplateProjectSetup
    {
        private const string MenuName = "Template/Apply Project Setup";
        private const string R3StoragePath = "Assets/TemplateStorage/com.cysharp.r3";
        private const string R3PackagesPath = "Packages/com.cysharp.r3";
        private const string ManifestPath = "Packages/manifest.json";

        /// <summary>
        /// Копирует Packages/com.cysharp.r3 в Assets/TemplateStorage/ для последующего экспорта в .unitypackage.
        /// </summary>
        [MenuItem("Template/Prepare Template Storage (copy R3 for export)", false, 1)]
        public static void PrepareTemplateStorage()
        {
            string src = Path.Combine(Application.dataPath, "..", R3PackagesPath);
            string dst = Path.Combine(Application.dataPath, "TemplateStorage", "com.cysharp.r3");
            if (!Directory.Exists(src))
            {
                Debug.LogWarning("[Template] Packages/com.cysharp.r3 not found. Run Apply Project Setup in a project that has R3 first.");
                return;
            }
            if (Directory.Exists(dst))
                DeleteDirectory(dst);
            Directory.CreateDirectory(Path.GetDirectoryName(dst));
            CopyDirectory(src, dst);
            AssetDatabase.Refresh();
            Debug.Log("[Template] R3 copied to Assets/TemplateStorage/com.cysharp.r3. Export this folder + Editor/Template as .unitypackage.");
        }

        private static void DeleteDirectory(string path)
        {
            foreach (string f in Directory.GetFiles(path))
                File.Delete(f);
            foreach (string d in Directory.GetDirectories(path))
                DeleteDirectory(d);
            Directory.Delete(path);
        }

        [MenuItem(MenuName, false, 0)]
        public static void Apply()
        {
            int done = 0;
            if (MergeManifest()) done++;
            if (CopyR3PackageFromStorage()) done++;
            if (EnsureFolderStructureAndAsmdefs()) done++;

            string msg = done > 0
                ? $"Setup applied: manifest merge, R3 copy, folder/asmdefs (steps done: {done}). Restart Unity or wait for recompile."
                : "Nothing to do (all already applied or R3 storage missing).";
            Debug.Log($"[Template] {msg}");
            if (done > 0)
                AssetDatabase.Refresh();
        }

        private static bool MergeManifest()
        {
            string path = Path.Combine(Application.dataPath, "..", ManifestPath);
            if (!File.Exists(path)) return false;

            string json = File.ReadAllText(path);
            try
            {
                // Merge: add our scopedRegistry and deps if missing (string-based to avoid Newtonsoft dependency)
                bool changed = false;

                if (!json.Contains("package.openupm.com"))
                {
                    const string block = "\"scopedRegistries\": [{\"name\": \"package.openupm.com\",\"url\": \"https://package.openupm.com\",\"scopes\": [\"jp.hadashikick\",\"com.cysharp\"]},{\"name\": \"npm\",\"url\": \"https://registry.npmjs.org/\",\"scopes\": [\"com.kyrylokuzyk\"]}], ";
                    int pos = json.IndexOf("\"dependencies\"");
                    if (pos > 0)
                    {
                        json = json.Insert(pos, block);
                        changed = true;
                    }
                }
                else if (!json.Contains("registry.npmjs.org"))
                {
                    // Add npm registry for PrimeTween if only openupm was present
                    json = json.Replace(
                        "\"com.cysharp\"]\n    }\n  ]",
                        "\"com.cysharp\"]\n    },\n    {\n      \"name\": \"npm\",\n      \"url\": \"https://registry.npmjs.org/\",\n      \"scopes\": [\"com.kyrylokuzyk\"]\n    }\n  ]");
                    if (json.Contains("registry.npmjs.org"))
                        changed = true;
                }

                string[] ourDeps = new[]
                {
                    "\"com.cysharp.r3\": \"file:./com.cysharp.r3\"",
                    "\"com.cysharp.unitask\": \"2.5.2\"",
                    "\"jp.hadashikick.vcontainer\": \"1.15.2\"",
                    "\"com.kyrylokuzyk.primetween\": \"1.3.8\""
                };
                int depStart = json.IndexOf("\"dependencies\":");
                if (depStart >= 0)
                {
                    int brace = json.IndexOf('{', depStart);
                    if (brace >= 0)
                    {
                        int insertPos = brace + 1;
                        foreach (string dep in ourDeps)
                        {
                            int keyEnd = dep.IndexOf('"', 1) + 1;
                            string key = dep.Substring(1, keyEnd - 2);
                            if (json.IndexOf("\"" + key + "\"", StringComparison.Ordinal) < 0)
                            {
                                json = json.Insert(insertPos, dep + ", ");
                                insertPos += dep.Length + 2;
                                changed = true;
                            }
                        }
                    }
                }

                if (changed)
                    File.WriteAllText(path, json);
                return changed;
            }
            catch (Exception ex)
            {
                Debug.LogWarning($"[Template] Manifest merge failed: {ex.Message}");
                return false;
            }
        }

        private static bool CopyR3PackageFromStorage()
        {
            string src = Path.Combine(Application.dataPath, "..", R3StoragePath);
            string dst = Path.Combine(Application.dataPath, "..", R3PackagesPath);
            if (!Directory.Exists(src))
                return false;
            if (Directory.Exists(dst))
            {
                Debug.Log("[Template] Packages/com.cysharp.r3 already exists; skip copy.");
                return false;
            }
            CopyDirectory(src, dst);
            return true;
        }

        private static void CopyDirectory(string sourceDir, string targetDir)
        {
            Directory.CreateDirectory(targetDir);
            foreach (string file in Directory.GetFiles(sourceDir))
            {
                string name = Path.GetFileName(file);
                if (name.EndsWith(".meta")) continue;
                File.Copy(file, Path.Combine(targetDir, name));
            }
            foreach (string dir in Directory.GetDirectories(sourceDir))
            {
                string dirName = Path.GetFileName(dir);
                if (dirName == "obj" || dirName == ".git") continue;
                CopyDirectory(dir, Path.Combine(targetDir, dirName));
            }
        }

        private static bool EnsureFolderStructureAndAsmdefs()
        {
            string assets = Application.dataPath;
            string scripts = Path.Combine(assets, "Scripts");
            bool created = false;

            var folders = new[] { "Interfaces", "Models", "Services", "Views", "Presenters", "Infrastructure" };
            foreach (string f in folders)
            {
                string dir = Path.Combine(scripts, f);
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                    created = true;
                }
            }
            foreach (string name in new[] { "Configs", "Prefabs" })
            {
                string dir = Path.Combine(assets, name);
                if (!Directory.Exists(dir))
                {
                    Directory.CreateDirectory(dir);
                    created = true;
                }
            }

            var asmdefs = new (string folder, string content)[]
            {
                ("Interfaces", @"{
    ""name"": ""Core.Interfaces"",
    ""rootNamespace"": ""Core.Interfaces"",
    ""references"": [ ""UnityEngine"" ],
    ""includePlatforms"": [],
    ""excludePlatforms"": [],
    ""allowUnsafeCode"": false,
    ""overrideReferences"": false,
    ""precompiledReferences"": [],
    ""autoReferenced"": true,
    ""defineConstraints"": [],
    ""versionDefines"": [],
    ""noEngineReferences"": false
}"),
                ("Models", @"{
    ""name"": ""Core.Models"",
    ""rootNamespace"": ""Core.Models"",
    ""references"": [ ""Core.Interfaces"", ""UnityEngine"", ""R3"" ],
    ""includePlatforms"": [],
    ""excludePlatforms"": [],
    ""allowUnsafeCode"": false,
    ""overrideReferences"": false,
    ""precompiledReferences"": [],
    ""autoReferenced"": true,
    ""defineConstraints"": [],
    ""versionDefines"": [],
    ""noEngineReferences"": false
}"),
                ("Services", @"{
    ""name"": ""Core.Services"",
    ""rootNamespace"": ""Core.Services"",
    ""references"": [ ""Core.Interfaces"", ""Core.Models"", ""UnityEngine"", ""UniTask"" ],
    ""includePlatforms"": [],
    ""excludePlatforms"": [],
    ""allowUnsafeCode"": false,
    ""overrideReferences"": false,
    ""precompiledReferences"": [],
    ""autoReferenced"": true,
    ""defineConstraints"": [],
    ""versionDefines"": [],
    ""noEngineReferences"": false
}"),
                ("Views", @"{
    ""name"": ""Core.Views"",
    ""rootNamespace"": ""Core.Views"",
    ""references"": [ ""Core.Interfaces"", ""UnityEngine"", ""UnityEngine.UIElementsModule"" ],
    ""includePlatforms"": [],
    ""excludePlatforms"": [],
    ""allowUnsafeCode"": false,
    ""overrideReferences"": false,
    ""precompiledReferences"": [],
    ""autoReferenced"": true,
    ""defineConstraints"": [],
    ""versionDefines"": [],
    ""noEngineReferences"": false
}"),
                ("Presenters", @"{
    ""name"": ""Core.Presenters"",
    ""rootNamespace"": ""Core.Presenters"",
    ""references"": [ ""Core.Interfaces"", ""Core.Models"", ""Core.Views"", ""UnityEngine"", ""R3"", ""UniTask"" ],
    ""includePlatforms"": [],
    ""excludePlatforms"": [],
    ""allowUnsafeCode"": false,
    ""overrideReferences"": false,
    ""precompiledReferences"": [],
    ""autoReferenced"": true,
    ""defineConstraints"": [],
    ""versionDefines"": [],
    ""noEngineReferences"": false
}"),
                ("Infrastructure", @"{
    ""name"": ""Core.Infrastructure"",
    ""rootNamespace"": ""Core.Infrastructure"",
    ""references"": [ ""Core.Interfaces"", ""Core.Models"", ""Core.Services"", ""Core.Views"", ""Core.Presenters"", ""UnityEngine"", ""VContainer"" ],
    ""includePlatforms"": [],
    ""excludePlatforms"": [],
    ""allowUnsafeCode"": false,
    ""overrideReferences"": false,
    ""precompiledReferences"": [],
    ""autoReferenced"": true,
    ""defineConstraints"": [],
    ""versionDefines"": [],
    ""noEngineReferences"": false
}")
            };

            foreach (var (folder, content) in asmdefs)
            {
                string dir = Path.Combine(scripts, folder);
                string asmdefName = $"Core.{folder}.asmdef";
                string asmdefPath = Path.Combine(dir, asmdefName);
                if (!File.Exists(asmdefPath))
                {
                    File.WriteAllText(asmdefPath, content);
                    created = true;
                }
            }

            return created;
        }
    }
}
