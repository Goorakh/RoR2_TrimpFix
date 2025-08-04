using BepInEx;
using Mono.Cecil.Cil;
using MonoMod.Cil;
using RoR2;
using System.Diagnostics;
using UnityEngine;

namespace TrimpFix
{
    [BepInPlugin(PluginGUID, PluginName, PluginVersion)]
    [BepInDependency(R2API.R2API.PluginGUID)]
    public class TrimpFixPlugin : BaseUnityPlugin
    {
        public const string PluginGUID = $"com.{PluginAuthor}.{PluginName}";
        public const string PluginAuthor = "Gorakh";
        public const string PluginName = "TrimpFix";
        public const string PluginVersion = "1.0.0";

        static TrimpFixPlugin _instance;
        internal static TrimpFixPlugin Instance => _instance;

        void Awake()
        {
            Stopwatch stopwatch = Stopwatch.StartNew();

            SingletonHelper.Assign(ref _instance, this);

            Log.Init(Logger);

            // LanguageFolderHandler.Register(System.IO.Path.GetDirectoryName(Info.Location));

            // if (RiskOfOptionsCompat.Enabled)
            // {
            //     RiskOfOptionsCompat.AddOptions();
            // }

            stopwatch.Stop();
            Log.Message_NoCallerPrefix($"Initialized in {stopwatch.Elapsed.TotalMilliseconds:F0}ms");
        }

        void OnEnable()
        {
            IL.RoR2.GlobalEventManager.OnCharacterHitGroundServer += GlobalEventManager_OnCharacterHitGroundServer;
        }

        void OnDisable()
        {
            IL.RoR2.GlobalEventManager.OnCharacterHitGroundServer -= GlobalEventManager_OnCharacterHitGroundServer;
        }

        void OnDestroy()
        {
            SingletonHelper.Unassign(ref _instance, this);
        }

        static void GlobalEventManager_OnCharacterHitGroundServer(ILContext il)
        {
            ILCursor c = new ILCursor(il);

            if (!c.TryFindNext(out ILCursor[] foundCursors,
                               x => x.MatchLdfld<CharacterMotor.HitGroundInfo>(nameof(CharacterMotor.HitGroundInfo.velocity)),
                               x => x.MatchCallOrCallvirt<Mathf>(nameof(Mathf.Abs))))
            {
                Log.Error("Failed to find patch location");
                return;
            }

            c.Goto(foundCursors[1].Next, MoveType.Before);

            c.EmitDelegate(ignoreUpwards);
            static float ignoreUpwards(float yVelocity)
            {
                if (yVelocity > 0f)
                {
                    Log.Debug($"Prevented upwards fall damage (velocity.y = {yVelocity})");
                    return 0f;
                }

                return yVelocity;
            }
        }
    }
}
