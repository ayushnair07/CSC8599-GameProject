using System.IO;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEngine;

// Mapbox enables MAPBOX_NEW_INPUT_SYSTEM when Input System is installed,
// but MapboxExamples.asmdef forgets to reference Unity.InputSystem.
// This re-applies the missing reference after Library/PackageCache is rebuilt.
[InitializeOnLoad]
static class MapboxInputSystemAsmdefFix
{
    const string InputSystemRef = "Unity.InputSystem";

    static MapboxInputSystemAsmdefFix()
    {
        ApplyFix(requestRecompile: false);
        EditorApplication.delayCall += () => ApplyFix(requestRecompile: true);
        CompilationPipeline.compilationStarted += _ => ApplyFix(requestRecompile: false);
    }

    [MenuItem("NU Quest/Fix Mapbox Input System Reference")]
    static void FixFromMenu()
    {
        if (ApplyFix(requestRecompile: true))
            Debug.Log("[MapboxFix] MapboxExamples.asmdef now references Unity.InputSystem.");
        else
            Debug.Log("[MapboxFix] Nothing to change (already patched or Mapbox package not found).");
    }

    static bool ApplyFix(bool requestRecompile)
    {
        string packageCache = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Library", "PackageCache"));
        if (!Directory.Exists(packageCache))
            return false;

        string[] asmdefs;
        try
        {
            asmdefs = Directory.GetFiles(packageCache, "MapboxExamples.asmdef", SearchOption.AllDirectories);
        }
        catch
        {
            return false;
        }

        bool changedAny = false;
        for (int i = 0; i < asmdefs.Length; i++)
        {
            string path = asmdefs[i].Replace('\\', '/');
            if (!path.Contains("com.mapbox.sdk"))
                continue;

            if (PatchAsmdef(path))
                changedAny = true;
        }

        if (changedAny && requestRecompile)
            CompilationPipeline.RequestScriptCompilation();

        return changedAny;
    }

    static bool PatchAsmdef(string path)
    {
        string text;
        try
        {
            text = File.ReadAllText(path);
        }
        catch
        {
            return false;
        }

        if (text.Contains("\"" + InputSystemRef + "\""))
            return false;

        string patched = InsertReference(text, InputSystemRef);
        if (patched == null || patched == text)
            return false;

        try
        {
            File.WriteAllText(path, patched);
        }
        catch
        {
            return false;
        }

        Debug.Log("[MapboxFix] Added Unity.InputSystem reference to:\n" + path);
        return true;
    }

    static string InsertReference(string text, string reference)
    {
        const string marker = "\"GUID:8ba268152fd3143f59445711358cb12f\"";
        if (text.Contains(marker))
            return text.Replace(marker, marker + ",\n        \"" + reference + "\"");

        int refsIndex = text.IndexOf("\"references\"");
        if (refsIndex < 0)
            return null;

        int arrayStart = text.IndexOf('[', refsIndex);
        if (arrayStart < 0)
            return null;

        int arrayEnd = text.IndexOf(']', arrayStart);
        if (arrayEnd < 0)
            return null;

        string inside = text.Substring(arrayStart + 1, arrayEnd - arrayStart - 1).Trim();
        if (string.IsNullOrEmpty(inside))
        {
            return text.Substring(0, arrayStart + 1)
                + "\n        \"" + reference + "\"\n    "
                + text.Substring(arrayEnd);
        }

        return text.Substring(0, arrayEnd)
            + ",\n        \"" + reference + "\"\n    "
            + text.Substring(arrayEnd);
    }
}
