using System.Runtime.InteropServices;

namespace HaxelTimer.App.Dwm;

/// <summary>
/// Aplica backdrop Mica (Windows 11) via DWM. Falha silenciosa em OS antigo / hwnd inválido.
/// </summary>
public static class MicaHelper
{
    private const int DwmwaSystemBackdropType = 38;
    private const int DwmsbtMainwindow = 2; // Mica

    /// <summary>
    /// Tenta ativar Mica na janela. Retorna false se hwnd inválido, OS sem suporte, ou DWM falhar.
    /// </summary>
    public static bool TryApply(IntPtr hwnd)
    {
        if (hwnd == IntPtr.Zero)
            return false;

        try
        {
            var backdropType = DwmsbtMainwindow;
            var hr = DwmSetWindowAttribute(
                hwnd,
                DwmwaSystemBackdropType,
                ref backdropType,
                sizeof(int));
            return hr == 0;
        }
        catch
        {
            return false;
        }
    }

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(
        IntPtr hwnd,
        int dwAttribute,
        ref int pvAttribute,
        int cbAttribute);
}
