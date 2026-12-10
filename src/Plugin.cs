using BepInEx;
using UnityEngine;
#if IL2CPP
using BepInEx.Unity.IL2CPP;
#endif

namespace TrypHorizon
{
    [BepInPlugin(Guid, Name, Version)]
#if IL2CPP
    public class Plugin : BasePlugin
    {
        public const string Guid = "fr.robinood.tryphorizon";
        public const string Name = "Tryp Horizon Mode";
        public const string Version = "1.0.0";

        public override void Load()
        {
            HorizonController.S = new Settings(Config);
            HorizonController.LogInfo = s => Log.LogInfo(s);
            AddComponent<HorizonController>();
            Log.LogInfo(Name + " " + Version + " chargé (IL2CPP).");
        }
    }
#else
    public class Plugin : BaseUnityPlugin
    {
        public const string Guid = "fr.robinood.tryphorizon";
        public const string Name = "Tryp Horizon Mode";
        public const string Version = "1.0.0";

        private void Awake()
        {
            HorizonController.S = new Settings(Config);
            HorizonController.LogInfo = s => Logger.LogInfo(s);
            var go = new GameObject("TrypHorizon");
            Object.DontDestroyOnLoad(go);
            go.hideFlags = HideFlags.HideAndDontSave;
            go.AddComponent<HorizonController>();
            Logger.LogInfo(Name + " " + Version + " chargé (Mono).");
        }
    }
#endif
}
