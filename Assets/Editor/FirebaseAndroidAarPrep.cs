#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Ensures Firebase .srcaar packages are available as .aar for Android Gradle
/// (required for FirebaseCppApp native libs on device).
/// </summary>
public static class FirebaseAndroidAarPrep
{
    const string SourceRoot = "Assets/Firebase/m2repository/com/google/firebase";
    const string DestRoot = "Assets/GeneratedLocalRepo/Firebase/m2repository/com/google/firebase";
    const string Version = "13.14.0";

    static readonly string[] Packages =
    {
        "firebase-app-unity",
        "firebase-auth-unity",
        "firebase-database-unity"
    };
    public static void Prepare()
    {
        int copied = 0;
        foreach (string package in Packages)
        {
            string srcDir = Path.Combine(SourceRoot, package, Version);
            string dstDir = Path.Combine(DestRoot, package, Version);
            Directory.CreateDirectory(dstDir);

            string srcaar = Path.Combine(srcDir, $"{package}-{Version}.srcaar");
            string dstAar = Path.Combine(dstDir, $"{package}-{Version}.aar");
            string srcPom = Path.Combine(srcDir, $"{package}-{Version}.pom");
            string dstPom = Path.Combine(dstDir, $"{package}-{Version}.pom");

            if (File.Exists(srcaar))
            {
                File.Copy(srcaar, dstAar, overwrite: true);
                copied++;
            }

            if (File.Exists(srcPom))
                File.Copy(srcPom, dstPom, overwrite: true);

            string metaSrc = Path.Combine(SourceRoot, package, "maven-metadata.xml");
            string metaDstDir = Path.Combine(DestRoot, package);
            if (File.Exists(metaSrc))
            {
                Directory.CreateDirectory(metaDstDir);
                File.Copy(metaSrc, Path.Combine(metaDstDir, "maven-metadata.xml"), overwrite: true);
            }
        }

        AssetDatabase.Refresh();
        Debug.Log($"[FirebaseAndroidAarPrep] Prepared {copied} AAR(s) under Assets/GeneratedLocalRepo. " +
                  "Next: Assets → External Dependency Manager → Android Resolver → Force Resolve, then rebuild.");
    }

    [InitializeOnLoadMethod]
    static void EnsureOnLoad()
    {
        string probe = Path.Combine(DestRoot, "firebase-app-unity", Version, $"firebase-app-unity-{Version}.aar");
        if (!File.Exists(probe))
            Prepare();
    }
}
#endif
