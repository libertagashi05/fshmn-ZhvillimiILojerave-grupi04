using System.Collections.Generic;
using UnityEngine;

// Tempulli i Humbur - dega e pazgjedhur e pirunit bie poshtë në re dhe fshihet (TrackSpawner.Rruget.cs).
public class Rrezimi : MonoBehaviour
{
    public List<Mesh> mesh;          // mesh-et e bashkuara të pjesës (fshihen bashkë me të)
    float v, koha;
    Vector3 rrotullimi;

    void Start()
    {
        rrotullimi = new Vector3(Random.Range(-6f, 6f), 0f, Random.Range(-8f, 8f));
        v = 0.5f;
    }

    void Update()
    {
        float dt = Time.deltaTime;
        koha += dt;
        if (koha < 0.25f) return;                 // pak dridhje para se të shembet
        v += 14f * dt;
        transform.position += Vector3.down * v * dt;
        transform.Rotate(rrotullimi * dt, Space.World);
        if (koha > 3.2f) Destroy(gameObject);
    }

    void OnDestroy()
    {
        if (mesh != null) foreach (var m in mesh) if (m != null) Destroy(m);
    }
}
// Krijohet nga TrackSpawner.HidheDegen.
