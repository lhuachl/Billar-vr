using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace Billar.EditorTools
{
    /// <summary>
    /// Exporta la APK para Meta Quest 3 de forma repetible:
    ///   Billar → Exportar APK (Quest)              : sube la versión y genera Builds/Billar_v1.1.N.apk
    ///   Billar → Exportar APK e instalar en Quest  : igual, y la instala por adb si hay un Quest conectado
    ///   Billar → Instalar última APK en Quest      : instala Builds/Billar_ultima.apk
    /// Cada exportación se apunta en Builds/historial.txt. Builds/estado.txt indica si hay una en curso.
    /// Desde la línea de comandos (Editor cerrado):  -executeMethod Billar.EditorTools.BillarApk.BuildFromCommandLine
    /// </summary>
    public static class BillarApk
    {
        public const string VersionPrefix = "1.1.";
        /// <summary>Código de versión Android con el que empezó la serie 1.1 (v1.1.0); la 1.0 llegó hasta el 9.</summary>
        public const int VersionBase = 10;
        public static string BuildsDir => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds"));
        public static string LatestApk => Path.Combine(BuildsDir, "Billar_ultima.apk");
        private static string StatusFile => Path.Combine(BuildsDir, "estado.txt");
        private static string HistoryFile => Path.Combine(BuildsDir, "historial.txt");

        [MenuItem("Billar/Exportar APK (Quest)", priority = 20)]
        public static void ExportMenu() => Schedule(false);

        [MenuItem("Billar/Exportar APK e instalar en Quest", priority = 21)]
        public static void ExportAndInstallMenu() => Schedule(true);

        [MenuItem("Billar/Instalar última APK en Quest", priority = 22)]
        public static void InstallLatestMenu()
        {
            if (!File.Exists(LatestApk)) { Debug.LogWarning("[Billar] Aún no hay ninguna APK exportada."); return; }
            Install(LatestApk);
        }

        /// <summary>Programa la exportación para el siguiente tick del Editor (así quien la llama no se queda bloqueado).</summary>
        public static void Schedule(bool install)
        {
            Directory.CreateDirectory(BuildsDir);
            File.WriteAllText(StatusFile, "en curso " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            EditorApplication.delayCall += () => Export(install);
        }

        public static void BuildFromCommandLine()
        {
            var report = Export(false);
            EditorApplication.Exit(report != null && report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        public static BuildReport Export(bool install)
        {
            Directory.CreateDirectory(BuildsDir);
            var started = DateTime.Now;
            try
            {
                if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
                {
                    Debug.Log("[Billar] Cambiando la plataforma a Android (la primera vez reimporta todo)...");
                    if (!EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android))
                        throw new Exception("No se pudo cambiar la plataforma a Android.");
                }
                EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle;
                EditorUserBuildSettings.buildAppBundle = false;

                // Versión: 1.1.<código − 10>. El código sube en cada exportación (Android exige que crezca para actualizar).
                int code = PlayerSettings.Android.bundleVersionCode + 1;
                PlayerSettings.Android.bundleVersionCode = code;
                PlayerSettings.bundleVersion = VersionPrefix + Mathf.Max(0, code - VersionBase);
                AssetDatabase.SaveAssets();

                string version = PlayerSettings.bundleVersion;
                string apk = Path.Combine(BuildsDir, $"Billar_v{version}.apk");
                var scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray();
                if (scenes.Length == 0) throw new Exception("No hay escenas en Build Settings (ejecuta Billar → Construir escenas).");

                var options = new BuildPlayerOptions
                {
                    scenes = scenes,
                    locationPathName = apk,
                    target = BuildTarget.Android,
                    targetGroup = BuildTargetGroup.Android,
                    options = BuildOptions.None,
                };
                Debug.Log($"[Billar] Exportando APK v{version} ({scenes.Length} escenas)...");
                var report = BuildPipeline.BuildPlayer(options);
                var s = report.summary;
                double minutes = (DateTime.Now - started).TotalMinutes;

                string line;
                if (s.result == BuildResult.Succeeded)
                {
                    File.Copy(apk, LatestApk, true);
                    float mb = new FileInfo(apk).Length / (1024f * 1024f);   // tamaño real del .apk (el del informe no lo es)
                    line = $"{started:yyyy-MM-dd HH:mm}  v{version}  OK  {mb:F1} MB  {minutes:F1} min  {Path.GetFileName(apk)}";
                    Debug.Log("[Billar] APK lista: " + apk);
                }
                else
                {
                    string firstError = report.steps.SelectMany(st => st.messages).FirstOrDefault(m => m.type == LogType.Error || m.type == LogType.Exception).content;
                    line = $"{started:yyyy-MM-dd HH:mm}  v{version}  {s.result.ToString().ToUpper()}  {s.totalErrors} errores  {minutes:F1} min  {firstError}";
                    Debug.LogError("[Billar] La exportación de la APK falló: " + firstError);
                }
                File.AppendAllText(HistoryFile, line + Environment.NewLine);
                File.WriteAllText(StatusFile, "terminado " + line);

                if (install && s.result == BuildResult.Succeeded) Install(apk);
                return report;
            }
            catch (Exception e)
            {
                string line = $"{started:yyyy-MM-dd HH:mm}  ERROR  {e.Message}";
                File.AppendAllText(HistoryFile, line + Environment.NewLine);
                File.WriteAllText(StatusFile, "terminado " + line);
                Debug.LogException(e);
                return null;
            }
        }

        // ------------------------------------------------------------------ adb

        public static string AdbPath
        {
            get
            {
                string sdk = Path.Combine(EditorApplication.applicationContentsPath, "PlaybackEngines", "AndroidPlayer", "SDK");
                return Path.Combine(sdk, "platform-tools", Application.platform == RuntimePlatform.WindowsEditor ? "adb.exe" : "adb");
            }
        }

        /// <summary>Instala la APK en el Quest conectado por USB (modo desarrollador y depuración USB activados).</summary>
        public static bool Install(string apk)
        {
            if (!File.Exists(AdbPath)) { Debug.LogWarning("[Billar] No encuentro adb en " + AdbPath); return false; }
            string devices = RunAdb("devices");
            int count = devices.Split('\n').Count(l => l.Trim().EndsWith("device"));
            if (count == 0)
            {
                Debug.LogWarning("[Billar] No hay ningún Quest conectado por adb. Conéctalo por USB con el modo desarrollador activo, " +
                                 "acepta 'Permitir depuración USB' en el casco y vuelve a probar. APK: " + apk);
                return false;
            }
            string result = RunAdb($"install -r \"{apk}\"");
            bool ok = result.Contains("Success");
            if (ok) Debug.Log("[Billar] APK instalada en el Quest. Búscala en Biblioteca → Orígenes desconocidos.");
            else Debug.LogError("[Billar] adb install falló:\n" + result);
            return ok;
        }

        private static string RunAdb(string args)
        {
            var psi = new ProcessStartInfo(AdbPath, args)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true,
            };
            using (var p = Process.Start(psi))
            {
                string output = p.StandardOutput.ReadToEnd() + p.StandardError.ReadToEnd();
                p.WaitForExit(120000);
                return output;
            }
        }
    }
}
