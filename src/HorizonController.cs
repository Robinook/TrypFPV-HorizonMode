using System;
using UnityEngine;

namespace TrypHorizon
{
    /// <summary>
    /// Mode Horizon façon Betaflight, ajouté par-dessus le mode acro de Tryp FPV :
    ///  - manches au centre  → le drone revient à plat (ou vers l'angle demandé par le manche),
    ///  - plus on pousse le manche, plus l'auto-level s'efface (coupé à LimitSticks) → flips/rolls possibles,
    ///  - au-delà de LimitDegrees d'inclinaison, plus d'auto-level pour laisser finir le flip.
    /// Les rates acro du jeu restent inchangés : on corrige seulement l'attitude à chaque pas physique.
    /// </summary>
    public class HorizonController : MonoBehaviour
    {
#if IL2CPP
        public HorizonController(IntPtr ptr) : base(ptr) { }
#endif
        internal static Settings S;
        internal static Action<string> LogInfo;

        private Rigidbody _rb;
        private Transform _drone;
        private float _nextSearch;

        private bool _horizonOn;
        private bool _toggleWasDown, _overlayWasDown, _showOverlay, _init;

        private readonly float[] _axes = new float[6];
        private int _buttons, _joyId = -1;
        private bool _joyOk;

        private float _roll, _pitch, _k, _inclination, _error;

        private void Update()
        {
            if (S == null || !S.Enabled.Value) return;
            if (!_init) { _horizonOn = S.StartOn.Value; _init = true; }
            if (!Application.isFocused) return;

            bool t = WinInput.IsKeyDown(WinInput.ParseKey(S.ToggleKey.Value));
            if (t && !_toggleWasDown) _horizonOn = !_horizonOn;
            _toggleWasDown = t;

            bool o = WinInput.IsKeyDown(WinInput.ParseKey(S.OverlayKey.Value));
            if (o && !_overlayWasDown) _showOverlay = !_showOverlay;
            _overlayWasDown = o;
        }

        private void FixedUpdate()
        {
            if (S == null || !S.Enabled.Value) return;

            // --- Radio ---
            _joyOk = WinInput.ReadJoystick(S.JoystickId.Value, _axes, out _buttons, out _joyId);
            if (!_joyOk) { _roll = _pitch = 0f; _k = 0f; return; }

            _roll = Stick(S.RollAxis.Value, S.InvertRoll.Value);
            _pitch = Stick(S.PitchAxis.Value, S.InvertPitch.Value);

            // Interrupteur AUX éventuel (prioritaire sur la touche clavier)
            int aux = S.AuxAxis.Value;
            if (aux >= 0 && aux < 6) _horizonOn = _axes[aux] > S.AuxThreshold.Value;
            int btn = S.AuxButton.Value;
            if (btn >= 0 && btn < 32) _horizonOn = (_buttons & (1 << btn)) != 0;

            // --- Drone ---
            if (_drone == null && Time.unscaledTime >= _nextSearch)
            {
                _nextSearch = Time.unscaledTime + 1f;
                FindDrone();
            }
            if (_drone == null) return;

            float dt = Time.fixedDeltaTime;
            Vector3 up = _drone.up;
            _inclination = Vector3.Angle(up, Vector3.up);

            // --- Facteur d'atténuation Horizon ---
            float stickMax = Mathf.Max(Mathf.Abs(_roll), Mathf.Abs(_pitch));
            float stickFactor = 1f - Mathf.Clamp01(stickMax / Mathf.Max(0.05f, S.LimitSticks.Value));
            float angleFactor = 1f - Mathf.Clamp01(_inclination / Mathf.Max(1f, S.LimitDegrees.Value));
            float kTarget = _horizonOn ? stickFactor * angleFactor : 0f;

            // Lissage : chute immédiate quand on pousse le manche, retour progressif après
            float tau = Mathf.Max(0f, S.TransitionMs.Value) / 1000f;
            if (kTarget < _k || tau <= 0f) _k = kTarget;
            else _k += (kTarget - _k) * (dt / (tau + dt));

            if (_k <= 0.001f) { _error = 0f; return; }

            // --- Attitude cible : cap conservé, roll/pitch = manche × AngleLimit ---
            Vector3 fwd = _drone.forward;
            Vector3 fwdH = Vector3.ProjectOnPlane(fwd, Vector3.up);
            if (fwdH.sqrMagnitude < 1e-4f) // nez à la verticale : le dessus du drone donne le cap
                fwdH = Vector3.ProjectOnPlane(up * -Mathf.Sign(fwd.y), Vector3.up);
            if (fwdH.sqrMagnitude < 1e-6f) return;

            float lim = S.AngleLimit.Value;
            Quaternion level = Quaternion.LookRotation(fwdH.normalized, Vector3.up);
            // Unity : +X = nez vers le bas, -Z = aile droite vers le bas
            Quaternion target = level * Quaternion.Euler(_pitch * lim, 0f, -_roll * lim);
            Vector3 targetUp = target * Vector3.up;

            _error = Vector3.Angle(up, targetUp);
            if (_error < 0.01f) return;

            Vector3 axis = Vector3.Cross(up, targetUp);
            if (axis.sqrMagnitude < 1e-8f) return; // exactement à l'envers : on laisse l'acro gérer
            axis.Normalize();

            float rate = Mathf.Min(_error * S.LevelStrength.Value, S.MaxCorrectionRate.Value) * _k; // °/s
            float step = Mathf.Min(rate * dt, _error);
            Quaternion delta = Quaternion.AngleAxis(step, axis);

            if (_rb != null)
            {
                if (_rb.isKinematic) _rb.MoveRotation(delta * _rb.rotation);
                else _rb.rotation = delta * _rb.rotation;
            }
            else
            {
                _drone.rotation = delta * _drone.rotation;
            }
        }

        private float Stick(int axis, bool invert)
        {
            if (axis < 0 || axis > 5) return 0f;
            float v = _axes[axis];
            float db = Mathf.Clamp(S.Deadband.Value, 0f, 0.5f);
            float a = Mathf.Abs(v);
            v = a <= db ? 0f : Mathf.Sign(v) * (a - db) / (1f - db);
            return invert ? -v : v;
        }

        private void FindDrone()
        {
            _rb = null;
            _drone = null;

            string name = S.DroneObjectName.Value;
            if (!string.IsNullOrEmpty(name))
            {
                var go = GameObject.Find(name);
                if (go != null)
                {
                    _drone = go.transform;
                    _rb = go.GetComponent<Rigidbody>();
                    Found("nom configuré");
                }
                return;
            }

            // Auto : la caméra FPV est montée sur le drone → Rigidbody parent
            var main = Camera.main;
            if (main != null)
            {
                var rb = main.GetComponentInParent<Rigidbody>();
                if (rb != null) { _rb = rb; _drone = rb.transform; Found("caméra principale"); return; }
            }
            var cams = Camera.allCameras;
            for (int i = 0; i < cams.Length; i++)
            {
                var c = cams[i];
                if (c == null || !c.isActiveAndEnabled) continue;
                var rb = c.GetComponentInParent<Rigidbody>();
                if (rb != null) { _rb = rb; _drone = rb.transform; Found("caméra " + c.name); return; }
            }
        }

        private void Found(string how)
        {
            if (LogInfo != null && _drone != null)
                LogInfo("Drone trouvé (" + how + ") : " + _drone.name + (_rb != null ? " [Rigidbody]" : " [Transform]"));
        }

        private static readonly string[] AxisNames = { "X", "Y", "Z", "R", "U", "V" };

        private void OnGUI()
        {
            if (S == null || !S.Enabled.Value) return;

            if (_horizonOn)
            {
                GUI.color = Color.green;
                GUI.Label(new Rect(Screen.width / 2f - 40f, 12f, 200f, 24f), "HORIZON");
                GUI.color = Color.white;
            }

            if (!_showOverlay) return;

            float x = 12f, y = 12f, w = 360f, lh = 20f;
            GUI.Box(new Rect(x, y, w, 270f), "Tryp Horizon — debug (" + S.OverlayKey.Value + ")");
            y += 26f;
            GUI.Label(new Rect(x + 8, y, w, lh), _joyOk ? "Radio : joystick #" + _joyId + "  boutons=0x" + _buttons.ToString("X") : "Radio : AUCUN JOYSTICK DÉTECTÉ"); y += lh;
            for (int i = 0; i < 6; i++)
            {
                string tag = i == S.RollAxis.Value ? "  ← roll" : i == S.PitchAxis.Value ? "  ← pitch" : i == S.AuxAxis.Value ? "  ← aux" : "";
                GUI.Label(new Rect(x + 8, y, w, lh), "Axe " + i + " (" + AxisNames[i] + ") : " + _axes[i].ToString("+0.00;-0.00") + tag); y += lh;
            }
            GUI.Label(new Rect(x + 8, y, w, lh), "Roll " + _roll.ToString("+0.00;-0.00") + "   Pitch " + _pitch.ToString("+0.00;-0.00") + "  (droite/avant = +)"); y += lh;
            GUI.Label(new Rect(x + 8, y, w, lh), "Drone : " + (_drone != null ? _drone.name : "non trouvé")); y += lh;
            GUI.Label(new Rect(x + 8, y, w, lh), "Inclinaison " + _inclination.ToString("0") + "°   Erreur " + _error.ToString("0") + "°"); y += lh;
            GUI.Label(new Rect(x + 8, y, w, lh), "Horizon " + (_horizonOn ? "ON" : "OFF") + "   force auto-level " + (_k * 100f).ToString("0") + " %"); y += lh;
        }
    }
}
