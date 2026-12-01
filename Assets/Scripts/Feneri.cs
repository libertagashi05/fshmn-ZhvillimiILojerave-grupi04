using UnityEngine;

// Feneri i botës së dimrit (Dimri.Fener): drita e ngrohtë e xhamit.
// Ndezja/fikja (vetëm 6-8 dritat më të afërta përpara Artës) dhe "frymëmarrja" si qiri brenda xhamit
// bëhen nga DritatAfer (një skript i vetëm për të gjitha dritat, pa Update te çdo fener).
public class Feneri : MonoBehaviour
{
    public Light drita;

    void Start() { DritatAfer.Regjistro(drita, true); }
}
