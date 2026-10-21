using UnityEngine;

// Lleva la cuenta de las pantallas que bloquean el juego (inspeccionar, puzzles...)
// para que mientras estén abiertas no se pueda interactuar ni abrir el inventario.
public static class Modal
{
    private static int openCount;

    public static bool IsOpen => openCount > 0;

    // Frame en que se cerró la última, para que la misma tecla no active otra cosa en ese frame
    public static int ClosedFrame { get; private set; } = -1;

    public static bool BlocksInput => IsOpen || Time.frameCount == ClosedFrame;

    public static void Push()
    {
        openCount++;
    }

    public static void Pop()
    {
        openCount = Mathf.Max(0, openCount - 1);
        ClosedFrame = Time.frameCount;
    }

    // Al cargar una escena no queda ninguna pantalla abierta
    public static void Reset()
    {
        openCount = 0;
    }
}
