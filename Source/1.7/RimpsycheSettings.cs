using System;
using System.Collections.Generic;
using Verse;

namespace Maux36.RimPsyche
{
    public class RimpsycheSettings : ModSettings
    {
        public const int facetCount = 15;
        public static bool ShowSummaryInBio => !hideSummaryInBio || !usePsycheTab;
        public static bool ShowDispositionInUI => showDispositionInUI && Rimpsyche.DispositionModuleLoaded;
        public static bool ShowThoughtTagEffect => showThoughtTagEffects && Rimpsyche.DispositionModuleLoaded;

        public static bool flavorfulConversationLog = false;
        public static int convoMemoryStop = 2;
        public static float negativeConvoMemoryWeight = 2f;
        public static readonly float[] NegativeConvoMemoryWeights = { 1f, 1.5f, 2f, 2.5f, 2.95f }; //Cozy ~ Drama | 2.95: +28.8 / -9.75 ceilings

        public static bool usePsycheTab = false;
        public static bool hideSummaryInBio = false;
        public static bool showSideInfoInSummary = true;

        public static bool showDeatiledPreference = false;
        public static bool showDispositionInUI = false;
        public static bool showFacetInUI = false;

        public static bool showEffectInDescription = true;
        public static bool showThoughtTagEffects = false;
        public static bool personalityAsBar = true;

        public static bool allowFacetEdit = false;
        public static bool showFacetGraph = false;
        public static bool confirmLoadSave = true;
        public static HashSet<DescriptorType> DescriptorTypesToShow = [.. (DescriptorType[])Enum.GetValues(typeof(DescriptorType))];
        private List<string> bannedDescriptors;
        public static int ExtraBioHeight => showSideInfoInSummary ? 87 : 68;

        public override void ExposeData()
        {
            base.ExposeData();

            Scribe_Values.Look(ref flavorfulConversationLog, "flavorfulConversationLog", false);
            Scribe_Values.Look(ref convoMemoryStop, "convoMemoryStop", 2);

            Scribe_Values.Look(ref usePsycheTab, "usePsycheTab", false);
            Scribe_Values.Look(ref hideSummaryInBio, "hideSummaryInBio", false);
            Scribe_Values.Look(ref showSideInfoInSummary, "showSideInfoInSummary", true);

            Scribe_Values.Look(ref showDeatiledPreference, "showDeatiledPreference", false);
            Scribe_Values.Look(ref showDispositionInUI, "showDispositionInUI", false);
            Scribe_Values.Look(ref showFacetInUI, "showFacetInUI", false);

            Scribe_Values.Look(ref showEffectInDescription, "showEffectInDescription", true);
            Scribe_Values.Look(ref showThoughtTagEffects, "showThoughtTagEffects", false);
            Scribe_Values.Look(ref personalityAsBar, "personalityAsBar", true);

            Scribe_Values.Look(ref allowFacetEdit, "allowFacetEdit", false);
            //Scribe_Values.Look(ref showFacetGraph, "showFacetGraph", false);
            Scribe_Values.Look(ref confirmLoadSave, "confirmLoadSave", true);
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                bannedDescriptors = new List<string>();
                foreach (DescriptorType descriptor in Enum.GetValues(typeof(DescriptorType)))
                {
                    if (!DescriptorTypesToShow.Contains(descriptor))
                    {
                        bannedDescriptors.Add(descriptor.ToString());
                    }
                }
            }
            Scribe_Collections.Look(ref bannedDescriptors, "descriptors",LookMode.Value);
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                DescriptorTypesToShow = [.. (DescriptorType[])Enum.GetValues(typeof(DescriptorType))];
                negativeConvoMemoryWeight = NegativeConvoMemoryWeights[convoMemoryStop];
                if (bannedDescriptors != null)
                {
                    foreach (string s in bannedDescriptors)
                    {
                        if (Enum.TryParse<DescriptorType>(s, out var value))
                        {
                            DescriptorTypesToShow.Remove(value);
                        }
                    }
                }
                bannedDescriptors = null;
            }
        }
    }
}
