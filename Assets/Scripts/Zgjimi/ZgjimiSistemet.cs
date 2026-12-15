using UnityEngine;

// Tempulli i Humbur - pika e vetme ku sistemet e zgjimit lidhen me lojën: PlayerController.Awake thërret Shto()
// (lidhja "// ZGJIMI:"). Çdo sistem regjistrohet vetë te UKrijuaLojtari nga skedari i tij (RuntimeInitializeOnLoadMethod),
// që secila fazë të hiqet me "git revert" pa prekur të tjerat. Çdo sistem kontrollon vetë çelësin e tij.
public static class ZgjimiSistemet
{
    public static event System.Action<PlayerController> UKrijuaLojtari;

    // para regjistrimeve (AfterAssembliesLoaded): Domain reload është i fikur, ndaj eventi pastrohet në çdo Play
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Rinis() { UKrijuaLojtari = null; }

    public static void Shto(PlayerController p)
    {
        if (p != null) UKrijuaLojtari?.Invoke(p);
    }
}
