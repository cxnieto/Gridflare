using UnityEngine;

public class CarLooks : MonoBehaviour
{
    public Mesh[] bodies;
    public Material palette;
    public MeshRenderer body;
    public Renderer[] glow;

    public void Apply(int model, int livery)
    {
        body.GetComponent<MeshFilter>().sharedMesh = bodies[model];
        var primary = new Material(palette.shader) { color = ComicUi.Hex(Catalog.Liveries[livery, 0]) };
        primary.SetFloat("_Smoothness", 0.6f);
        var secondary = new Material(palette.shader) { color = ComicUi.Hex(Catalog.Liveries[livery, 1]) };
        secondary.SetFloat("_Smoothness", 0.4f);
        body.sharedMaterials = new[] { palette, primary, secondary };
    }
}
