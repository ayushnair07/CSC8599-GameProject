#if UNITY_EDITOR
using System.Diagnostics;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

/// <summary>
/// Ensures Plugins/Android/FirebaseApp.androidlib/res/values/google-services.xml
/// exists so Android builds can read Firebase options.
/// </summary>
public class FirebaseGoogleServicesAndroidPrep : IPreprocessBuildWithReport
{
    public int callbackOrder => 0;

    const string JsonPath = "Assets/google-services.json";
    const string OutXml = "Assets/Plugins/Android/FirebaseApp.androidlib/res/values/google-services.xml";
    const string GeneratorExe = "Assets/Firebase/Editor/generate_xml_from_google_services_json.exe";
    const string PackageName = "com.AyushNair.NewcastleUniversityARQuest";

    public void OnPreprocessBuild(BuildReport report)
    {
        if (report.summary.platform != BuildTarget.Android)
            return;

        EnsureGenerated();
    }
    public static void EnsureGenerated()
    {
        if (!File.Exists(JsonPath))
        {
            Debug.LogError("[Firebase] Missing Assets/google-services.json");
            return;
        }

        Directory.CreateDirectory(Path.GetDirectoryName(OutXml));

        string projectProps = "Assets/Plugins/Android/FirebaseApp.androidlib/project.properties";
        if (!File.Exists(projectProps))
        {
            File.WriteAllText(projectProps, "target=android-29\nandroid.library=true\n");
        }

        string manifest = "Assets/Plugins/Android/FirebaseApp.androidlib/AndroidManifest.xml";
        if (!File.Exists(manifest))
        {
            File.WriteAllText(manifest,
                "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" +
                "<manifest xmlns:android=\"http://schemas.android.com/apk/res/android\"\n" +
                "    package=\"com.google.firebase.app.unity\"\n" +
                "    android:versionCode=\"1\"\n" +
                "    android:versionName=\"1.0\">\n" +
                "</manifest>\n");
        }

        if (!File.Exists(GeneratorExe))
        {
            Debug.LogError("[Firebase] Missing generate_xml_from_google_services_json.exe");
            return;
        }

        var psi = new ProcessStartInfo
        {
            FileName = Path.GetFullPath(GeneratorExe),
            Arguments = $"-i \"{Path.GetFullPath(JsonPath)}\" -o \"{Path.GetFullPath(OutXml)}\" -p \"{PackageName}\"",
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };

        using (var process = Process.Start(psi))
        {
            string stdout = process.StandardOutput.ReadToEnd();
            string stderr = process.StandardError.ReadToEnd();
            process.WaitForExit();
            if (process.ExitCode != 0)
            {
                Debug.LogError($"[Firebase] google-services.xml generation failed ({process.ExitCode}): {stderr}\n{stdout}");
                return;
            }
        }

        // Do not AssetDatabase.Refresh() during preprocess build — it can fail the build
        // if a .meta is mid-import. The xml is already on disk for Gradle to pick up.
        Debug.Log("[Firebase] Generated " + OutXml);
    }

    [InitializeOnLoadMethod]
    static void EnsureOnLoad()
    {
        if (!File.Exists(OutXml) && File.Exists(JsonPath))
            EditorApplication.delayCall += EnsureGenerated;
    }
}
#endif
