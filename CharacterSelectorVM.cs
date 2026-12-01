using System;
using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.Library;

namespace Peasants
{
    public class CharacterSelectorVM : ViewModel
    {
        public MBBindingList<CharacterCard> Cards { get; set; }

        public CharacterSelectorVM(List<Hero> heroes)
        {
            Cards = new MBBindingList<CharacterCard>();
            PeasantsLogger.Info($"CharacterSelectorVM initializing with {heroes?.Count ?? 0} hero(es).");

            if (heroes == null) return;

            foreach (Hero hero in heroes)
            {
                try
                {
                    if (hero == null) continue;
                    Cards.Add(new CharacterCard(hero));
                }
                catch (Exception ex)
                {
                    PeasantsLogger.Error($"CharacterSelectorVM.ctor (hero: {hero?.Name})", ex);
                    PeasantsLogger.Chat("[Peasants] Card creation error: " + ex.Message, Colors.Red);
                }
            }

            PeasantsLogger.Info($"CharacterSelectorVM created {Cards.Count} card(s).");
        }

        public void Close()
        {
            PeasantsLogger.Info("CharacterSelectorVM.Close triggered by user (cancel/Esc).");
            try
            {
                PeasantsBehavior.CleanupUnusedCandidates(null);
            }
            catch (Exception ex)
            {
                PeasantsLogger.Error("CharacterSelectorVM.Close -> CleanupUnusedCandidates", ex);
                PeasantsLogger.Chat("[Peasants] Close/cleanup error: " + ex.Message, Colors.Red);
            }
            finally
            {
                try
                {
                    PeasantsBehavior.DeleteVMLayer();
                }
                catch (Exception ex)
                {
                    PeasantsLogger.Error("CharacterSelectorVM.Close -> DeleteVMLayer", ex);
                    PeasantsLogger.Chat("[Peasants] Close/DeleteVMLayer error: " + ex.Message, Colors.Red);
                }
            }
        }
    }
}
