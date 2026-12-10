using BepInEx.Configuration;

namespace TrypHorizon
{
    /// <summary>Tous les réglages, éditables dans BepInEx/config/fr.robinood.tryphorizon.cfg</summary>
    internal class Settings
    {
        // Général
        public ConfigEntry<bool> Enabled;
        public ConfigEntry<string> ToggleKey;
        public ConfigEntry<string> OverlayKey;
        public ConfigEntry<bool> StartOn;

        // Radio (joystick Windows / winmm)
        public ConfigEntry<int> JoystickId;
        public ConfigEntry<int> RollAxis;
        public ConfigEntry<int> PitchAxis;
        public ConfigEntry<bool> InvertRoll;
        public ConfigEntry<bool> InvertPitch;
        public ConfigEntry<float> Deadband;
        public ConfigEntry<int> AuxAxis;
        public ConfigEntry<float> AuxThreshold;
        public ConfigEntry<int> AuxButton;

        // Horizon (équivalents Betaflight)
        public ConfigEntry<float> LevelStrength;
        public ConfigEntry<float> AngleLimit;
        public ConfigEntry<float> LimitSticks;
        public ConfigEntry<float> LimitDegrees;
        public ConfigEntry<float> MaxCorrectionRate;
        public ConfigEntry<float> TransitionMs;

        // Drone
        public ConfigEntry<string> DroneObjectName;

        public Settings(ConfigFile cfg)
        {
            Enabled = cfg.Bind("1 - General", "Enabled", true, "Active le mod.");
            ToggleKey = cfg.Bind("1 - General", "ToggleKey", "H", "Touche clavier pour activer/couper le mode Horizon (A-Z, 0-9, F1-F12 ou code VK hexa ex: 0x48).");
            OverlayKey = cfg.Bind("1 - General", "OverlayKey", "F8", "Touche pour afficher la fenêtre de debug (axes radio, angles).");
            StartOn = cfg.Bind("1 - General", "StartOn", false, "Horizon actif dès le lancement.");

            JoystickId = cfg.Bind("2 - Radio", "JoystickId", -1, "ID joystick Windows (0-15). -1 = premier trouvé.");
            RollAxis = cfg.Bind("2 - Radio", "RollAxis", 0, "Axe du roll : 0=X 1=Y 2=Z 3=R 4=U 5=V. Vérifie avec l'overlay F8.");
            PitchAxis = cfg.Bind("2 - Radio", "PitchAxis", 1, "Axe du pitch : 0=X 1=Y 2=Z 3=R 4=U 5=V.");
            InvertRoll = cfg.Bind("2 - Radio", "InvertRoll", false, "Inverse le roll (manche à droite doit donner une valeur positive).");
            InvertPitch = cfg.Bind("2 - Radio", "InvertPitch", true, "Inverse le pitch (manche poussé vers l'avant doit donner une valeur positive).");
            Deadband = cfg.Bind("2 - Radio", "Deadband", 0.02f, "Zone morte au centre (0-0.2).");
            AuxAxis = cfg.Bind("2 - Radio", "AuxAxis", -1, "Axe d'un inter AUX pour activer Horizon (comme dans l'onglet Modes de Betaflight). -1 = désactivé. 0=X ... 5=V.");
            AuxThreshold = cfg.Bind("2 - Radio", "AuxThreshold", 0.3f, "Horizon actif quand l'axe AUX dépasse cette valeur (-1..1).");
            AuxButton = cfg.Bind("2 - Radio", "AuxButton", -1, "Bouton joystick (0-31) qui active Horizon tant qu'il est enfoncé/basculé. -1 = désactivé.");

            LevelStrength = cfg.Bind("3 - Horizon", "LevelStrength", 6f, "Force de remise à plat, en °/s par degré d'erreur (≈ angle_p_gain / horizon_level_strength). 4 = doux, 10 = sec.");
            AngleLimit = cfg.Bind("3 - Horizon", "AngleLimit", 55f, "Inclinaison visée à plein manche pour la partie auto-level (angle_limit Betaflight).");
            LimitSticks = cfg.Bind("3 - Horizon", "LimitSticks", 0.75f, "Débattement manche (0-1) où l'auto-level est totalement coupé → flips possibles (horizon_limit_sticks = 75).");
            LimitDegrees = cfg.Bind("3 - Horizon", "LimitDegrees", 135f, "Inclinaison (°) au-delà de laquelle l'auto-level est coupé, pour finir les flips (horizon_limit_degrees = 135).");
            MaxCorrectionRate = cfg.Bind("3 - Horizon", "MaxCorrectionRate", 400f, "Vitesse de rotation max de la correction (°/s).");
            TransitionMs = cfg.Bind("3 - Horizon", "TransitionMs", 60f, "Lissage du retour de l'auto-level après un flip (horizon_delay_ms, en ms).");

            DroneObjectName = cfg.Bind("4 - Drone", "DroneObjectName", "", "Nom exact du GameObject du drone si la détection auto échoue (trouvable avec UnityExplorer). Vide = auto (Rigidbody parent de la caméra FPV).");
        }
    }
}
