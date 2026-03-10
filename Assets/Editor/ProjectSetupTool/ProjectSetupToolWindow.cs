using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;
using UnityEngine.Networking;

namespace ProjectSetupTool.Editor
{
    /// <summary>
    /// Окно настройки проекта: галочки для установки пакетов (VContainer, R3, PrimeTween, UniTask),
    /// статус установки (✓/✗), кнопка Resolve. Работает без TemplateStorage (пакеты из регистров).
    /// Меню: Tools → Project Setup
    /// </summary>
    public class ProjectSetupToolWindow : EditorWindow
    {
        private const string ManifestPath = "Packages/manifest.json";
        private const string R3StoragePath = "Assets/TemplateStorage/com.cysharp.r3";
        private const string R3GitZipUrl = "https://github.com/Cysharp/R3/zipball/1.3.0";
        private const string R3NuGetUrl = "https://api.nuget.org/v3-flatcontainer/r3/1.3.0/r3.1.3.0.nupkg";
        private const string BclTimeProviderNuGetUrl = "https://api.nuget.org/v3-flatcontainer/microsoft.bcl.timeprovider/8.0.1/microsoft.bcl.timeprovider.8.0.1.nupkg";
        private const string BclAsyncInterfacesNuGetUrl = "https://api.nuget.org/v3-flatcontainer/microsoft.bcl.asyncinterfaces/8.0.0/microsoft.bcl.asyncinterfaces.8.0.0.nupkg";
        private const string SystemThreadingChannelsNuGetUrl = "https://api.nuget.org/v3-flatcontainer/system.threading.channels/10.0.3/system.threading.channels.10.0.3.nupkg";

        private bool _vcontainer = true;
        private bool _r3 = false;
        private bool _primetween = true;
        private bool _unitask = true;
        private bool _createFolderStructure;
        private Vector2 _scroll;
        private string _status = "";

        [MenuItem("Tools/Project Setup")]
        public static void ShowWindow()
        {
            var w = GetWindow<ProjectSetupToolWindow>(false, "Project Setup", true);
            w.minSize = new Vector2(400, 380);
        }

        private void OnGUI()
        {
            _scroll = EditorGUILayout.BeginScrollView(_scroll);

            GUILayout.Space(8);
            EditorGUILayout.LabelField("Пакеты", EditorStyles.boldLabel);
            EditorGUILayout.HelpBox(
                "Галочка — что установить по Apply. Статус справа: ✓ в manifest, ✗ не в manifest. Resolve — переразрешить зависимости (может помочь после установки).",
                MessageType.Info);
            GUILayout.Space(4);

            DrawPackageRow("VContainer (DI)", ref _vcontainer, IsPackageInManifest("jp.hadashikick.vcontainer"));
            DrawPackageRow("R3", ref _r3, IsPackageInManifest("com.cysharp.r3"));
            if (_r3)
            {
                if (TemplateStorageHasR3())
                    EditorGUILayout.HelpBox("Будет использован пакет из Assets/TemplateStorage/com.cysharp.r3.", MessageType.Info);
                else if (!PackageR3Exists())
                    EditorGUILayout.HelpBox("По Apply: скачается Unity-часть с Git и R3.dll (и BCL) с NuGet, пакет соберётся в Packages/com.cysharp.r3.", MessageType.Info);
            }
            DrawPackageRow("PrimeTween", ref _primetween, IsPackageInManifest("com.kyrylokuzyk.primetween"));
            DrawPackageRow("UniTask", ref _unitask, IsPackageInManifest("com.cysharp.unitask"));

            GUILayout.Space(12);
            EditorGUILayout.LabelField("Дополнительно", EditorStyles.boldLabel);
            _createFolderStructure = EditorGUILayout.ToggleLeft("Создать структуру папок (Scripts/Interfaces, Models, Services, Views, Presenters, Infrastructure) и asmdef", _createFolderStructure);

            GUILayout.Space(16);
            EditorGUILayout.BeginHorizontal();
            if (GUILayout.Button("Apply", GUILayout.Height(28)))
                Apply();
            if (GUILayout.Button("Resolve", GUILayout.Height(28), GUILayout.Width(90)))
                ResolvePackages();
            EditorGUILayout.EndHorizontal();

            GUILayout.Space(4);
            EditorGUILayout.HelpBox("Resolve — переразрешить пакеты. R3: из TemplateStorage или авто-скачивание (Git + NuGet).", MessageType.None);

            if (!string.IsNullOrEmpty(_status))
            {
                GUILayout.Space(8);
                EditorGUILayout.HelpBox(_status, MessageType.None);
            }

            EditorGUILayout.EndScrollView();
        }

        private void DrawPackageRow(string label, ref bool checkbox, bool installed)
        {
            EditorGUILayout.BeginHorizontal();
            checkbox = EditorGUILayout.ToggleLeft(label, checkbox, GUILayout.ExpandWidth(true));
            var style = new GUIStyle(EditorStyles.label) { alignment = TextAnchor.MiddleRight };
            style.normal.textColor = installed ? new Color(0.2f, 0.7f, 0.2f) : new Color(0.9f, 0.3f, 0.2f);
            EditorGUILayout.LabelField(installed ? "✓" : "✗", style, GUILayout.Width(20));
            EditorGUILayout.EndHorizontal();
        }

        private static bool IsPackageInManifest(string packageId)
        {
            string path = Path.Combine(Application.dataPath, "..", ManifestPath);
            if (!File.Exists(path)) return false;
            string json = File.ReadAllText(path);
            return json.IndexOf("\"" + packageId + "\"", StringComparison.Ordinal) >= 0;
        }

        private void ResolvePackages()
        {
            Client.Resolve();
            _status = "Resolve запущен. Дождитесь окончания разрешения пакетов (см. статус внизу редактора).";
            Repaint();
        }

        private void Apply()
        {
            string manifestFullPath = Path.Combine(Application.dataPath, "..", ManifestPath);
            if (!File.Exists(manifestFullPath))
            {
                _status = "Ошибка: Packages/manifest.json не найден.";
                return;
            }

            bool manifestChanged = false;
            string json = File.ReadAllText(manifestFullPath);

            try
            {
                if (_r3)
                {
                    if (TemplateStorageHasR3())
                        CopyR3FromStorageIfNeeded();
                    else if (!PackageR3Exists())
                    {
                        if (!DownloadAndAssembleR3(out string err))
                        {
                            _status = "R3: " + err;
                            return;
                        }
                    }
                }

                if (_vcontainer || _r3 || _unitask || _primetween)
                    manifestChanged = MergeManifest(ref json);

                if (manifestChanged)
                {
                    File.WriteAllText(manifestFullPath, json);
                    AssetDatabase.Refresh();
                }

                bool foldersCreated = false;
                if (_createFolderStructure)
                    foldersCreated = EnsureFolderStructureAndAsmdefs();

                if (manifestChanged || foldersCreated)
                    _status = "Готово. Manifest обновлён. Перезапустите Unity или дождитесь разрешения пакетов.";
                else
                    _status = "Все выбранные пакеты уже в manifest; папки уже есть (если были выбраны).";
            }
            catch (Exception ex)
            {
                _status = "Ошибка: " + ex.Message;
            }
        }

        private bool MergeManifest(ref string json)
        {
            bool changed = false;

            if (!json.Contains("package.openupm.com"))
            {
                const string block = "\"scopedRegistries\": [{\"name\": \"package.openupm.com\",\"url\": \"https://package.openupm.com\",\"scopes\": [\"jp.hadashikick\",\"com.cysharp\"]},{\"name\": \"npm\",\"url\": \"https://registry.npmjs.org/\",\"scopes\": [\"com.kyrylokuzyk\"]}], ";
                int pos = json.IndexOf("\"dependencies\"", StringComparison.Ordinal);
                if (pos > 0)
                {
                    json = json.Insert(pos, block);
                    changed = true;
                }
            }
            else if (!json.Contains("registry.npmjs.org"))
            {
                string old = "\"com.cysharp\"]\n    }\n  ]";
                string replacement = "\"com.cysharp\"]\n    },\n    {\n      \"name\": \"npm\",\n      \"url\": \"https://registry.npmjs.org/\",\n      \"scopes\": [\"com.kyrylokuzyk\"]\n    }\n  ]";
                if (json.Contains(old))
                {
                    json = json.Replace(old, replacement);
                    changed = true;
                }
            }

            string r3Value = GetR3InstallValue();
            var deps = new (bool use, string key, string value)[]
            {
                (_vcontainer, "jp.hadashikick.vcontainer", "1.15.2"),
                (_r3 && !string.IsNullOrEmpty(r3Value), "com.cysharp.r3", r3Value ?? ""),
                (_primetween, "com.kyrylokuzyk.primetween", "1.3.8"),
                (_unitask, "com.cysharp.unitask", "2.5.2")
            };

            int depStart = json.IndexOf("\"dependencies\":", StringComparison.Ordinal);
            if (depStart < 0) return changed;
            int brace = json.IndexOf('{', depStart);
            if (brace < 0) return changed;
            int insertPos = brace + 1;

            foreach (var (use, key, value) in deps)
            {
                if (!use) continue;
                if (json.IndexOf("\"" + key + "\"", StringComparison.Ordinal) >= 0) continue;
                string dep = "\"" + key + "\": \"" + value + "\"";
                json = json.Insert(insertPos, dep + ", ");
                insertPos += dep.Length + 2;
                changed = true;
            }

            return changed;
        }

        private static bool TemplateStorageHasR3()
        {
            string storagePath = Path.Combine(Application.dataPath, "..", R3StoragePath);
            return Directory.Exists(storagePath);
        }

        private static bool PackageR3Exists()
        {
            string path = Path.Combine(Application.dataPath, "..", "Packages", "com.cysharp.r3", "package.json");
            return File.Exists(path);
        }

        private string GetR3InstallValue()
        {
            if (TemplateStorageHasR3() || PackageR3Exists())
                return "file:./com.cysharp.r3";
            return null;
        }

        private static void CopyR3FromStorageIfNeeded()
        {
            string storagePath = Path.Combine(Application.dataPath, "..", R3StoragePath);
            string packagesR3 = Path.Combine(Application.dataPath, "..", "Packages", "com.cysharp.r3");
            if (!Directory.Exists(storagePath)) return;
            if (Directory.Exists(packagesR3)) return;
            CopyDirectory(storagePath, packagesR3);
        }

        private static bool DownloadAndAssembleR3(out string error)
        {
            error = null;
            string packagesDir = Path.Combine(Application.dataPath, "..", "Packages");
            string targetDir = Path.Combine(packagesDir, "com.cysharp.r3");
            string tempDir = Path.Combine(Path.GetTempPath(), "R3Setup_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            try
            {
                Directory.CreateDirectory(tempDir);

                byte[] zipBytes = DownloadBytes(R3GitZipUrl);
                if (zipBytes == null || zipBytes.Length == 0) { error = "Не удалось скачать архив с Git."; return false; }

                string unityPartPrefix = null;
                using (var zip = new ZipArchive(new MemoryStream(zipBytes), ZipArchiveMode.Read))
                {
                    var first = zip.Entries.FirstOrDefault(e => !string.IsNullOrEmpty(e.FullName));
                    if (first == null) { error = "Пустой архив Git."; return false; }
                    int slash = first.FullName.IndexOf('/');
                    string root = slash > 0 ? first.FullName.Substring(0, slash) : first.FullName;
                    unityPartPrefix = root + "/src/R3.Unity/Assets/R3.Unity/";

                    if (Directory.Exists(targetDir))
                        DeleteDirectory(targetDir);
                    Directory.CreateDirectory(targetDir);

                    foreach (var entry in zip.Entries)
                    {
                        if (string.IsNullOrEmpty(entry.Name) && entry.FullName.EndsWith("/")) continue;
                        if (!entry.FullName.StartsWith(unityPartPrefix, StringComparison.OrdinalIgnoreCase)) continue;
                        string relPath = entry.FullName.Substring(unityPartPrefix.Length).Replace('/', Path.DirectorySeparatorChar);
                        string destPath = Path.Combine(targetDir, relPath);
                        if (entry.Name == "")
                        {
                            Directory.CreateDirectory(destPath);
                            continue;
                        }
                        string destFolder = Path.GetDirectoryName(destPath);
                        if (!string.IsNullOrEmpty(destFolder) && !Directory.Exists(destFolder))
                            Directory.CreateDirectory(destFolder);
                        using (var src = entry.Open())
                        using (var dst = File.Create(destPath))
                            src.CopyTo(dst);
                    }
                }

                string pluginsDir = Path.Combine(targetDir, "Plugins");
                Directory.CreateDirectory(pluginsDir);

                ExtractDllFromNupkg(DownloadBytes(R3NuGetUrl), pluginsDir, "lib/netstandard2.0/R3.dll", "R3.dll");
                ExtractDllFromNupkg(DownloadBytes(BclTimeProviderNuGetUrl), pluginsDir, "lib/netstandard2.0/Microsoft.Bcl.TimeProvider.dll", "Microsoft.Bcl.TimeProvider.dll");
                ExtractDllFromNupkg(DownloadBytes(BclAsyncInterfacesNuGetUrl), pluginsDir, "lib/netstandard2.0/Microsoft.Bcl.AsyncInterfaces.dll", "Microsoft.Bcl.AsyncInterfaces.dll");
                ExtractDllFromNupkg(DownloadBytes(SystemThreadingChannelsNuGetUrl), pluginsDir, "lib/netstandard2.0/System.Threading.Channels.dll", "System.Threading.Channels.dll");

                return true;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
            finally
            {
                try { if (Directory.Exists(tempDir)) DeleteDirectory(tempDir); } catch { }
            }
        }

        private static byte[] DownloadBytes(string url)
        {
            using (var req = UnityWebRequest.Get(url))
            {
                req.SendWebRequest();
                while (!req.isDone) { }
                if (req.result != UnityWebRequest.Result.Success)
                    return null;
                return req.downloadHandler?.data;
            }
        }

        private static void ExtractDllFromNupkg(byte[] nupkgBytes, string pluginsDir, string entryPath, string destFileName)
        {
            if (nupkgBytes == null || nupkgBytes.Length == 0) return;
            using (var zip = new ZipArchive(new MemoryStream(nupkgBytes), ZipArchiveMode.Read))
            {
                var entry = zip.GetEntry(entryPath) ?? zip.Entries.FirstOrDefault(e => e.FullName.Replace('\\', '/').EndsWith("/" + destFileName, StringComparison.OrdinalIgnoreCase));
                if (entry == null) return;
                string destPath = Path.Combine(pluginsDir, destFileName);
                using (var src = entry.Open())
                using (var dst = File.Create(destPath))
                    src.CopyTo(dst);
            }
        }

        private static void DeleteDirectory(string path)
        {
            foreach (string f in Directory.GetFiles(path))
                File.Delete(f);
            foreach (string d in Directory.GetDirectories(path))
                DeleteDirectory(d);
            Directory.Delete(path);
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
                    Directory.CreateDirectory(dir);
                    File.WriteAllText(asmdefPath, content);
                    created = true;
                }
            }

            return created;
        }
    }
}
