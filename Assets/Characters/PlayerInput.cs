using UnityEngine;

/// <summary>A snapshot of player commands for a single frame.</summary>
public struct PlayerInput
{
    /// <summary>Local movement axes and mouse deltas, respectively.</summary>
    public Vector2 Move, Look;
    /// <summary>Jump, dash and reset are press events. Slide stays active while held.</summary>
    public bool Jump, Dash, Slide, Reset;
    /// <summary>Queues the next ground hop without repeatedly triggering air jumps.</summary>
    public bool JumpHeld;

    /// <summary>Samples Unity’s legacy input axes and keyboard bindings once per frame.</summary>
    public static PlayerInput Read() => new PlayerInput
    {
        Move = new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical")),
        Look = new Vector2(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")),
        Jump = Input.GetKeyDown(KeyCode.Space),
        JumpHeld = Input.GetKey(KeyCode.Space),
        Dash = Input.GetKeyDown(KeyCode.LeftShift),
        Slide = Input.GetKey(KeyCode.LeftControl),
        Reset = Input.GetKeyDown(KeyCode.Backspace)
    };
}
