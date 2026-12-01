using System;
using System.Collections.Generic;
using System.Linq;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Core;
using TaleWorlds.Library;
using TaleWorlds.MountAndBlade;

namespace Peasants
{
    public class SubModule : MBSubModuleBase
    {
        private static readonly List<Action> ActionsToExecuteNextTick = new List<Action>();

        protected override void OnBeforeInitialModuleScreenSetAsRoot()
        {
            base.OnBeforeInitialModuleScreenSetAsRoot();
            PeasantsLogger.Info("OnBeforeInitialModuleScreenSetAsRoot called.");
        }

        protected override void OnGameStart(Game game, IGameStarter gameStarterObject)
        {
            try
            {
                PeasantsLogger.Info($"OnGameStart called. GameType: {game?.GameType?.GetType().Name ?? "NULL"}");
                if (game.GameType is Campaign)
                {
                    ((CampaignGameStarter)gameStarterObject).AddBehavior(new PeasantsBehavior());
                    PeasantsLogger.Info("PeasantsBehavior successfully registered in CampaignGameStarter.");
                }
            }
            catch (Exception ex)
            {
                PeasantsLogger.Error("SubModule.OnGameStart", ex);
                PeasantsLogger.Chat("[Peasants] OnGameStart error: " + ex.Message, Colors.Red);
            }
        }

        public static void ExecuteActionOnNextTick(Action action)
        {
            if (action != null)
            {
                ActionsToExecuteNextTick.Add(action);
                PeasantsLogger.Info($"Action queued for next tick. Queue size: {ActionsToExecuteNextTick.Count}");
            }
        }

        protected override void OnApplicationTick(float dt)
        {
            base.OnApplicationTick(dt);

            if (ActionsToExecuteNextTick.Count == 0) return;

            List<Action> snapshot = ActionsToExecuteNextTick.ToList();
            ActionsToExecuteNextTick.Clear();
            PeasantsLogger.Info($"Executing {snapshot.Count} queued tick action(s).");

            foreach (Action action in snapshot)
            {
                try
                {
                    action?.Invoke();
                }
                catch (Exception ex)
                {
                    PeasantsLogger.Error("SubModule.OnApplicationTick", ex);
                    PeasantsLogger.Chat("[Peasants] Tick action error: " + ex.Message, Colors.Red);
                }
            }
        }

        protected override void OnSubModuleLoad()
        {
            base.OnSubModuleLoad();
            PeasantsLogger.Info("SubModule loaded (Peasants).");
        }
    }
}