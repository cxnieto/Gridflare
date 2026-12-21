using UnityEngine;

public class TagPickup : MonoBehaviour
{
    public int index;
    Transform can;
    bool taken;

    void Start()
    {
        can = transform.GetChild(0);
        if (Save.Data.tags.Contains($"{Session.track}:{index}")) Dim();
    }

    void Dim()
    {
        taken = true;
        foreach (var r in GetComponentsInChildren<Renderer>()) r.enabled = false;
    }

    void Update()
    {
        if (can) can.localRotation = Quaternion.Euler(0f, Time.time * 120f, 0f);
        if (can) can.localPosition = new Vector3(0f, 1.6f + Mathf.Sin(Time.time * 3f) * 0.25f, 0f);
    }

    void OnTriggerEnter(Collider other)
    {
        if (taken || !RaceManager.Instance) return;
        var car = other.attachedRigidbody ? other.attachedRigidbody.GetComponent<CarController>() : null;
        if (car != RaceManager.Instance.player) return;
        Dim();
        RaceManager.Instance.TagFound(index);
    }
}
