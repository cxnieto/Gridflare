using UnityEngine;

public class GhostCar : MonoBehaviour
{
    public Ghost ghost;
    public float lapStart = -1f;
    public CarLooks looks;
    public Material ghostMaterial;

    Renderer[] parts;

    void Start()
    {
        parts = GetComponentsInChildren<Renderer>();
        looks.body.GetComponent<MeshFilter>().sharedMesh = looks.bodies[Session.Car];
        looks.body.sharedMaterials = new[] { ghostMaterial, ghostMaterial, ghostMaterial };
    }

    void Update()
    {
        bool ok = ghost != null && lapStart >= 0f && RaceManager.Instance && ghost.Sample(RaceManager.Instance.RaceTime - lapStart, out var p, out var r);
        if (ok)
        {
            ghost.Sample(RaceManager.Instance.RaceTime - lapStart, out p, out r);
            transform.SetPositionAndRotation(p, r);
        }
        foreach (var rend in parts) rend.enabled = ok;
    }
}
