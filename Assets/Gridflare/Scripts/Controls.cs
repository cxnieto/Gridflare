using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
using UnityEngine.UI;

public enum Act { Throttle, Brake, Left, Right, Handbrake, Boost, LookBack, Camera, Reset }

/// The keys in use, the gamepad and what it shakes.
public static class Controls
{
    static readonly Key[] usual = { Key.W, Key.S, Key.A, Key.D, Key.Space, Key.LeftShift, Key.B, Key.C, Key.R };
    static readonly Key[] keys = Load();
    static float buzz;
    static Vector3 lastSpot;

    static Keyboard K => Keyboard.current;
    static Gamepad G => Gamepad.current;

    /// The gamepad was the last thing touched.
    public static bool OnPad { get; private set; }
    /// The gamepad in use was unplugged or ran out of battery a moment ago.
    public static bool Lost { get; private set; }

    static Key[] Load()
    {
        var all = new Key[usual.Length];
        for (int i = 0; i < all.Length; i++)
        {
            var k = (Key)PlayerPrefs.GetInt("Gridflare.Key." + (Act)i, (int)usual[i]);
            all[i] = Enum.IsDefined(typeof(Key), k) && k != Key.None ? k : usual[i];
        }
        return all;
    }

    /// What is written on the key in the keyboard that is plugged in.
    public static string Name(Act a)
    {
        var k = keys[(int)a];
        string s = k switch { Key.Space => "SPACE", Key.LeftCtrl or Key.RightCtrl => "CTRL", Key.LeftShift or Key.RightShift => "SHIFT", _ => K?[k].displayName };
        return string.IsNullOrEmpty(s) ? k.ToString().ToUpper() : s.ToUpper();
    }

    /// Two actions never share a key: the other one takes the key this one had.
    public static void Set(Act a, Key k)
    {
        int other = Array.IndexOf(keys, k);
        if (other >= 0) Put(other, keys[(int)a]);
        Put((int)a, k);
        PlayerPrefs.Save();
    }

    public static void Usual()
    {
        for (int i = 0; i < keys.Length; i++) Put(i, usual[i]);
        PlayerPrefs.Save();
    }

    static void Put(int i, Key k)
    {
        keys[i] = k;
        PlayerPrefs.SetInt("Gridflare.Key." + (Act)i, (int)k);
    }

    /// The key that went down in this frame, or none. Escape is always the way out.
    public static Key Typed()
    {
        if (K == null || !K.anyKey.wasPressedThisFrame) return Key.None;
        foreach (var k in K.allKeys) if (k != null && k.wasPressedThisFrame && k.keyCode != Key.Escape) return k.keyCode;
        return Key.None;
    }

    static ButtonControl Of(Act a) => K?[keys[(int)a]];
    static bool Down(params ButtonControl[] b) { foreach (var x in b) if (x != null && x.wasPressedThisFrame) return true; return false; }
    static bool Held(params ButtonControl[] b) { foreach (var x in b) if (x != null && x.isPressed) return true; return false; }

    public static float Throttle => Held(Of(Act.Throttle), K?.upArrowKey) ? 1f : G?.rightTrigger.ReadValue() ?? 0f;
    public static float Brake => Held(Of(Act.Brake), K?.downArrowKey) ? 1f : G?.leftTrigger.ReadValue() ?? 0f;
    public static float Steer
    {
        get
        {
            float s = (Held(Of(Act.Right), K?.rightArrowKey) ? 1f : 0f) - (Held(Of(Act.Left), K?.leftArrowKey) ? 1f : 0f), stick = G?.leftStick.x.ReadValue() ?? 0f;
            return Mathf.Abs(stick) > Mathf.Abs(s) ? stick : s;
        }
    }
    public static bool Handbrake => Held(Of(Act.Handbrake), G?.buttonSouth);
    public static bool Boost => Held(Of(Act.Boost), G?.buttonWest, G?.rightShoulder);
    public static bool LookBack => Held(Of(Act.LookBack), G?.rightStickButton);
    public static bool Camera => Down(Of(Act.Camera), G?.buttonNorth);
    public static bool Reset => Down(Of(Act.Reset), G?.selectButton);
    public static bool Pause => Down(K?.escapeKey, G?.startButton);
    public static bool Back => Down(K?.escapeKey, G?.buttonEast);

    public static void Tick(float dt)
    {
        Lost = OnPad && G == null;
        if (Lost || Down(K?.anyKey, Mouse.current?.leftButton)) OnPad = false;
        else if (G is { } g && (g.leftStick.ReadValue().sqrMagnitude > 0.25f || g.dpad.ReadValue() != Vector2.zero || Held(g.buttonSouth, g.buttonEast, g.startButton, g.rightTrigger, g.leftTrigger))) OnPad = true;
        if (buzz > 0f && (buzz -= dt) <= 0f) G?.ResetHaptics();
    }

    public static void Rumble(float low, float high, float seconds)
    {
        if (!Options.Rumble || !OnPad || G == null) return;
        G.SetMotorSpeeds(low, high);
        buzz = seconds;
    }

    public static void Still()
    {
        buzz = 0f;
        G?.ResetHaptics();
    }

    /// When the chosen button is gone, because its page was drawn again, the closest one takes its place.
    public static void KeepFocus(RectTransform page)
    {
        var e = EventSystem.current;
        if (!e || !page) return;
        var now = e.currentSelectedGameObject;
        if (now && now.activeInHierarchy) { lastSpot = now.transform.position; return; }
        if (!OnPad && !Down(K?.upArrowKey, K?.downArrowKey, K?.leftArrowKey, K?.rightArrowKey)) return;
        Selectable best = null;
        foreach (var s in page.GetComponentsInChildren<Selectable>())
            if (s.IsInteractable() && (!best || (s.transform.position - lastSpot).sqrMagnitude < (best.transform.position - lastSpot).sqrMagnitude)) best = s;
        if (best) e.SetSelectedGameObject(best.gameObject);
    }
}
