using System;
using BepInEx;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using SPTushonka.Reflection.Il2Cpp;
using SPTushonka.Reflection.Patching;
using UnityEngine;

namespace Choose2Extract
{
    [BepInPlugin("com.sirhroflstomp.choose2extract", "sirhroflstomp-Choose2Extract", "2.0.0")]
    public class Plugin : BasePlugin
    {
        internal static new ManualLogSource Log { get; private set; }

        public override void Load()
        {
            Log = base.Log;
            Settings.Bind(Config);

            Il2CppInjection.RegisterAll(typeof(Plugin).Assembly, Log);
            AddComponent<Choose2ExtractRunner>();

            // ProceedPatch goes last: if anything before it fails we never hold back an
            // extract that has no prompt to confirm it.
            var patches = new ModulePatch[]
            {
                new InteractionsPatch(),
                new ExitPatch(),
                new TimerPanelPatch(),
                new ProceedPatch()
            };

            try
            {
                foreach (var patch in patches)
                {
                    patch.Enable();
                }
            }
            catch (Exception e)
            {
                Log.LogError($"Could not apply patches, extracting works as normal: {e}");
            }
        }
    }

    // BasePlugin has no Update, so a component does the ticking
    public class Choose2ExtractRunner : MonoBehaviour
    {
        private bool _failed;

        public Choose2ExtractRunner(IntPtr pointer) : base(pointer) { }

        private void Update()
        {
            try
            {
                ExtractController.Tick();
            }
            catch (Exception e)
            {
                if (_failed) return;
                _failed = true;
                Plugin.Log.LogError($"Update failed: {e}");
            }
        }
    }
}
