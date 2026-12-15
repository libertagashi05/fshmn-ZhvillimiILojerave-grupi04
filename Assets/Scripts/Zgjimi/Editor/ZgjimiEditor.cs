using UnityEditor;
using UnityEngine;

// Tempulli i Humbur - krijon Assets/Resources/ZgjimiCilesimet.asset kur mungon (pas çdo kompilimi) dhe
// i lidh shader-in e theksit, që të futet edhe në build-in WebGL (Resources e merr me vete).
[InitializeOnLoad]
static class ZgjimiEditor
{
    const string Rruga = "Assets/Resources/ZgjimiCilesimet.asset";
    const string RrugaShader = "Assets/Scripts/Zgjimi/TempulliTheksi.shader";

    static ZgjimiEditor() { EditorApplication.delayCall += () => Sigurohu(); }

    [MenuItem("Tempulli/Zgjimi/Zgjidh cilësimet")]
    static void Zgjidh() { Selection.activeObject = Sigurohu(); }

    static ZgjimiCilesimet Sigurohu()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return null;
        var c = AssetDatabase.LoadAssetAtPath<ZgjimiCilesimet>(Rruga);
        if (c == null)
        {
            if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
            c = ScriptableObject.CreateInstance<ZgjimiCilesimet>();
            AssetDatabase.CreateAsset(c, Rruga);
            Debug.Log("Tempulli: u krijua " + Rruga);
        }
        if (c.theksShader == null)
        {
            c.theksShader = AssetDatabase.LoadAssetAtPath<Shader>(RrugaShader);
            if (c.theksShader != null) { EditorUtility.SetDirty(c); AssetDatabase.SaveAssets(); }
        }
        return c;
    }
}
