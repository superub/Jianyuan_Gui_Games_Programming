using UnityEngine;

public static class UiInputBlocker
{
    private static int escapeConsumedFrame = -1;

    public static bool WasEscapeConsumedThisFrame => escapeConsumedFrame == Time.frameCount;

    public static void ConsumeEscapeThisFrame()
    {
        escapeConsumedFrame = Time.frameCount;
    }
}
