using System;
using System.Runtime.InteropServices;

namespace TrypHorizon
{
    /// <summary>
    /// Lecture directe de la radio (USB joystick) et du clavier via l'API Windows.
    /// Indépendant du système d'input du jeu (Input Manager ou Input System).
    /// </summary>
    internal static class WinInput
    {
        [StructLayout(LayoutKind.Sequential)]
        private struct JOYINFOEX
        {
            public int dwSize;
            public int dwFlags;
            public int dwXpos, dwYpos, dwZpos, dwRpos, dwUpos, dwVpos;
            public int dwButtons;
            public int dwButtonNumber;
            public int dwPOV;
            public int dwReserved1, dwReserved2;
        }

        private const int JOY_RETURNALL = 0xFF;
        private const int JOYERR_NOERROR = 0;

        [DllImport("winmm.dll")]
        private static extern int joyGetPosEx(int uJoyID, ref JOYINFOEX pji);

        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        /// <summary>Remplit axes[0..5] en -1..1 et renvoie les boutons. false si radio absente.</summary>
        public static bool ReadJoystick(int id, float[] axes, out int buttons, out int usedId)
        {
            buttons = 0;
            usedId = -1;
            int first = id < 0 ? 0 : id;
            int last = id < 0 ? 15 : id;
            for (int j = first; j <= last; j++)
            {
                var info = new JOYINFOEX();
                info.dwSize = Marshal.SizeOf(typeof(JOYINFOEX));
                info.dwFlags = JOY_RETURNALL;
                if (joyGetPosEx(j, ref info) != JOYERR_NOERROR) continue;

                axes[0] = Norm(info.dwXpos);
                axes[1] = Norm(info.dwYpos);
                axes[2] = Norm(info.dwZpos);
                axes[3] = Norm(info.dwRpos);
                axes[4] = Norm(info.dwUpos);
                axes[5] = Norm(info.dwVpos);
                buttons = info.dwButtons;
                usedId = j;
                return true;
            }
            return false;
        }

        // winmm renvoie 0..65535 par défaut
        private static float Norm(int v)
        {
            float f = (v - 32767.5f) / 32767.5f;
            return f < -1f ? -1f : (f > 1f ? 1f : f);
        }

        public static bool IsKeyDown(int vk)
        {
            if (vk <= 0) return false;
            return (GetAsyncKeyState(vk) & 0x8000) != 0;
        }

        /// <summary>"H", "7", "F8", "0x48" → code virtual-key Windows.</summary>
        public static int ParseKey(string s)
        {
            if (string.IsNullOrEmpty(s)) return 0;
            s = s.Trim().ToUpperInvariant();
            if (s.StartsWith("0X"))
            {
                try { return Convert.ToInt32(s.Substring(2), 16); } catch { return 0; }
            }
            if (s.Length == 1)
            {
                char c = s[0];
                if ((c >= 'A' && c <= 'Z') || (c >= '0' && c <= '9')) return c;
            }
            if (s.Length >= 2 && s[0] == 'F')
            {
                int n;
                if (int.TryParse(s.Substring(1), out n) && n >= 1 && n <= 24) return 0x70 + n - 1;
            }
            return 0;
        }
    }
}
