using RimWorld;
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace Maux36.RimPsyche
{
    [StaticConstructorOnStartup]
    public class RimpsycheDatabase
    {
        public static HashSet<int> MindlessDefShorthashSet = new();
        public static Dictionary<string, InterestDomainDef> InterestDomainDict = new();
        public static Dictionary<int, InterestDomainDef> InterestDomainIdDict = new();
        public static Dictionary<int, string> InterstTopicStringDict = new();
        public static List<Interest> InterestList = new();
        public static Dictionary<string, Topic> TopicDict = new();
        public static Dictionary<int, Topic> TopicIdDict = new();
        public static Dictionary<string, PersonalityDef> PersonalityDict = new();
        //public static HashSet<ushort> conditionalEffects = new();
        public static Dictionary<int, int> PersonalityOrder = new();
        public static Dictionary<int, List<(int, float, float)>> TraitScopeDatabase = new();
        public static Dictionary<int, List<FacetGate>> TraitGateDatabase = new() { };
        public static Dictionary<int, List<FacetGate>> GeneGateDatabase = new() { };

        public static HashSet<int> activePreferenceHashSet = [];
        public static List<PreferenceDef> OrderedRomPreferenceDefs = new();
        public static List<PreferenceDef> OrderedSexPreferenceDefs = new();

        public static float preferenceGap = 10f;
        public static Facet[] AllFacets = (Facet[])Enum.GetValues(typeof(Facet));
        public static float maxFacetLabelWidth = 110f;
        public static float maxPersonalityLabelWidth = 110f;
        public static float maxDescriptorLabelWidth = 0f;
        public static float maxInterestLabelWidth = 110f;
        public static float maxSexualityTabLabelWidth = 70f;
        public static float maxEditSexualityLabelWidth;
        public static float orientationLabelWidth = 0f;
        public static float maxPersonalityIntensityWidth = 0f;
        public static float totalPreferenceEditorfHeight = 0f;
        public static float dispositionIntensityWidth;

        //Relationship Module Defs
        public static ThoughtDef WentNowhereThoughtDef = null;
        public static ThoughtDef ShutDownThoughtDef = null;
        public static Dictionary<PawnRelationDef, int> RelationCullTick = new();
        public static Dictionary<PawnRelationDef, int> RelationMaxAgeTick = new();
        public static Dictionary<PawnRelationDef, float> RelationshipCeiling = new();
        public static HashSet<ushort> DateThoughtHash = new();
        public static HashSet<ushort> RebuffThoughtHash = new();
        public static HashSet<ushort> FlirtRebuffDecidingThoughtHash = new();
        public static HashSet<ushort> RomanceBlockThoughtHash = new();

        //Base Hashset
        public static HashSet<InteractionDef> SelfLoggingInteractionDefs = new();

        public static Dictionary<string, string> IntensityKeysDefault = new Dictionary<string, string>()
        {
            { "RimPsycheIntensityExtremely", "Extremely" },
            { "RimPsycheIntensityVery", "Very" },
            { "RimPsycheIntensitySomewhat", "Somewhat" },
            { "RimPsycheIntensityMarginally", "Marginally" },
            { "RimPsycheIntensityNeutral", "Neutral" }
        };
        public static string conversationMemoryString = "Conversation about {0}";

        static RimpsycheDatabase()
        {
            Initialize();
            RegisterBaseGates();
            ModCompat();
            try
            {
                PsycheSaveManager.LoadSlotsOnStartup();
            }
            catch (Exception ex)
            {
                Log.Error($"[RimPsyche] Failed to initialize psyche slots: {ex}");
            }
        }

        public static void Initialize()
        {
            Rimpsyche.ToggleDescriptors();
            GameFont oldFont = Text.Font;
            Text.Font = GameFont.Small;
            InteractionDefOf.Chitchat = DefOfRimpsyche.Rimpsyche_Smalltalk;
            InteractionDefOf.DeepTalk = DefOfRimpsyche.Rimpsyche_StartConversation;
            PersonalityOrder = DefDatabase<PersonalityDef>.AllDefsListForReading.Select((p, index) => new { p.shortHash, index }).ToDictionary(x => (int)x.shortHash, x =>x.index);
            dispositionIntensityWidth = Text.CalcSize("●●●").x;
            maxPersonalityIntensityWidth = Mathf.Max(Text.CalcSize("RimPsycheIntensityKeyNeutral".Translate()).x, maxPersonalityIntensityWidth);
            maxPersonalityIntensityWidth = Mathf.Max(Text.CalcSize("RimPsycheIntensityKeyExtremely".Translate()).x, maxPersonalityIntensityWidth);
            maxPersonalityIntensityWidth = Mathf.Max(Text.CalcSize("RimPsycheIntensityKeyVery".Translate()).x, maxPersonalityIntensityWidth);
            maxPersonalityIntensityWidth = Mathf.Max(Text.CalcSize("RimPsycheIntensityKeySomewhat".Translate()).x, maxPersonalityIntensityWidth);
            maxPersonalityIntensityWidth = Mathf.Max(Text.CalcSize("RimPsycheIntensityKeyMarginally".Translate()).x, maxPersonalityIntensityWidth);

            //HashSetConstruction
            SelfLoggingInteractionDefs.Add(DefOfRimpsyche.Rimpsyche_StartConversation);
            RebuffThoughtHash.Add(ThoughtDefOf.RebuffedMyRomanceAttempt.shortHash);

            //Sexuality Label consideration
            if (Rimpsyche.SexualityModuleLoaded)
            {
                var sexualityLabelWith = Text.CalcSize("RPC_Orientation".Translate()).x;
                maxSexualityTabLabelWidth = Mathf.Max(sexualityLabelWith, maxSexualityTabLabelWidth);
                var maleLabelWith = Text.CalcSize("RPC_AttractionMale".Translate()).x;
                maxSexualityTabLabelWidth = Mathf.Max(maleLabelWith, maxSexualityTabLabelWidth);
                var femaleLabelWith = Text.CalcSize("RPC_AttractionFemale".Translate()).x;
                maxSexualityTabLabelWidth = Mathf.Max(femaleLabelWith, maxSexualityTabLabelWidth);
                var driveLabelWith = Text.CalcSize("RPC_SexDrive".Translate()).x;
                maxSexualityTabLabelWidth = Mathf.Max(driveLabelWith, maxSexualityTabLabelWidth);
                maxEditSexualityLabelWidth = Math.Max(Text.CalcSize("RPC_MaxAttraction".Translate()).x, Text.CalcSize("RPC_SexDrive".Translate()).x);
                orientationLabelWidth = Mathf.Max(orientationLabelWidth, Text.CalcSize("RPC_Heterosexual".Translate()).x);
                orientationLabelWidth = Mathf.Max(orientationLabelWidth, Text.CalcSize("RPC_Bisexual".Translate()).x);
                orientationLabelWidth = Mathf.Max(orientationLabelWidth, Text.CalcSize("RPC_Homosexual".Translate()).x);
                orientationLabelWidth += 35f; //: (#) length around 35
            }
            if (LanguageDatabase.activeLanguage.HaveTextForKey("MemoryReportString"))
            {
                conversationMemoryString = "MemoryReportString".Translate();
            }

            foreach (var facet in InterfaceComponents.FacetNotation)
            {
                var (_, leftLabel, rightLabel, _, _) = facet.Value;
                maxFacetLabelWidth = Mathf.Max(maxFacetLabelWidth, 5f + Text.CalcSize(leftLabel.CapitalizeFirst()).x);
                maxFacetLabelWidth = Mathf.Max(maxFacetLabelWidth, 5f + Text.CalcSize(rightLabel.CapitalizeFirst()).x);
            }

            //Interest and Topic
            foreach (var interestdomain in DefDatabase<InterestDomainDef>.AllDefsListForReading)
            {
                foreach (var interest in interestdomain.interests)
                {
                    List<string> topicStrings = [];
                    InterestList.Add(interest);
                    interest.id = InterestList.Count;
                    interest.topicPool = new List<int>[5];
                    for (int i = 0; i < 5; i++)
                    {
                        interest.topicPool[i] = new List<int>();
                    }
                    maxInterestLabelWidth = Mathf.Max(maxInterestLabelWidth, 5f + Text.CalcSize(interest.label).x);
                    InterestDomainDict.Add(interest.name, interestdomain);
                    InterestDomainIdDict.Add(interest.id, interestdomain);

                    for (int i = 0; i < interest.topics.Count; i++)
                    {
                        var topic = interest.topics[i];
                        topicStrings.Add("  - " + topic.label.CapitalizeFirst());
                        topic.id = TopicIdDict.Count();
                        TopicDict[topic.name] = topic;
                        TopicIdDict[topic.id] = topic;
                        float absoluteWeightSum = 0f;
                        var mask = interest.topics[i].GetValidParticipants();
                        
                        // Check bits and add the topic index 'i' to the relevant pools
                        if ((mask & ParticipantMask.AA)  != 0) interest.topicPool[0].Add(i);
                        if ((mask & ParticipantMask.AAs) != 0) interest.topicPool[1].Add(i);
                        if ((mask & ParticipantMask.AC)  != 0) interest.topicPool[2].Add(i);
                        if ((mask & ParticipantMask.CA)  != 0) interest.topicPool[3].Add(i);
                        if ((mask & ParticipantMask.CC)  != 0) interest.topicPool[4].Add(i);
                        var ws = topic.weights;
                        for (int j = 0; j < ws.Count; j++)
                        {
                            var w = ws[j];
                            absoluteWeightSum += Mathf.Abs(w.weight);
                        }
                        if (Math.Abs(absoluteWeightSum - 1) > 0.001f) // Use a small tolerance due to floating-point precision
                        {
                            Log.Error($"Personality weight absolute sum for topic {topic.name} is not 1. It is {absoluteWeightSum}");
                        }
                    }
                    InterstTopicStringDict[interest.id] = string.Join("\n", topicStrings);
                }
            }

            //Personality 
            foreach (var personalityDef in DefDatabase<PersonalityDef>.AllDefsListForReading)
            {
                maxPersonalityLabelWidth = Mathf.Max(maxPersonalityLabelWidth, 5f + Text.CalcSize(personalityDef.low.CapitalizeFirst()).x);
                maxPersonalityLabelWidth = Mathf.Max(maxPersonalityLabelWidth, 5f + Text.CalcSize(personalityDef.high.CapitalizeFirst()).x);

                //Check Personality weight sum
                float absoluteWeightSum = 0f;
                var score = personalityDef.scoreWeight;
                if (score == null || score.Count == 0)
                {
                    Log.Error($"PersonalityDef {personalityDef.defName} has null or empty scoreWeights. This will cause critical NRE and needs to be fixed in the xml file.");
                    continue;
                }
                for (int i = 0; i < score.Count; i++)
                {
                    absoluteWeightSum += Mathf.Abs(score[i].weight);
                }
                if (Mathf.Abs(absoluteWeightSum - 1f) > 0.0001f) // Use a small tolerance due to floating-point precision
                {
                    Log.Error($"Facet weight absolute sum for topic {personalityDef.defName} is not 1. It is {absoluteWeightSum}");
                }

                //Scope
                var scopeList = personalityDef.scopes;
                if (scopeList != null)
                {
                    var seenTraits = new HashSet<int>();
                    for (int i = 0; i < scopeList.Count; i++)
                    {
                        var scopeData = scopeList[i];
                        var scopeCenter = scopeData.centerOffset;
                        var scopeRange = scopeData.range;
                        if (scopeRange <= 0 || scopeCenter - scopeRange < -1 || scopeCenter + scopeRange > 1)
                        {
                            Log.Error($"Error parsing Scope data of {personalityDef.label}. Either its range is not positive or Its range gets outside of -1 ~ 1.");
                            continue;
                        }
                        var traitDef = DefDatabase<TraitDef>.GetNamed(scopeData.traitDefname, false);
                        if (traitDef == null)
                        {
                            Log.Warning($"[Rimpsyche] Could not find TraitDef named '{scopeData.traitDefname}'.");
                            continue;
                        }
                        if (scopeData.degree < -256 || 256 < scopeData.degree)
                        {
                            Log.Error($"[Rimpsyche] A scope for {scopeData.traitDefname} has a degree of {scopeData.degree}. Rimpsyche only supports trait degree between -256 ~ 256. Report this to the mod author.");
                            continue;
                        }
                        int key = (traitDef.shortHash << 16) | (scopeData.degree + 256);
                        if (seenTraits.Contains(key))
                        {
                            Log.Error($"[Rimpsyche] PersonalityDef {personalityDef.defName} is being double-scoped by {scopeData.traitDefname} ({scopeData.degree}). It is possible multiple mods are trying to scope this personality using the same trait. This will incur inconsistency and critical error during Personality evaluation.");
                        }
                        seenTraits.Add(key);
                        if (!TraitScopeDatabase.ContainsKey(key))
                        {
                            TraitScopeDatabase[key] = new List<(int, float, float)>();
                        }
                        TraitScopeDatabase[key].Add((personalityDef.shortHash, scopeData.centerOffset, scopeData.range));
                    }
                }
                PersonalityDict[personalityDef.defName] = personalityDef;
            }

            //Disposition
            foreach (var descriptorDef in DefDatabase<PsycheDescriptorDef>.AllDefsListForReading)
            {
                maxDescriptorLabelWidth = Mathf.Max(maxDescriptorLabelWidth, 5f + Text.CalcSize(descriptorDef.positiveLabel.CapitalizeFirst()).x);
                maxDescriptorLabelWidth = Mathf.Max(maxDescriptorLabelWidth, 5f + Text.CalcSize(descriptorDef.negativeLabel.CapitalizeFirst()).x);
            }

            Text.Font = oldFont;
            if (Rimpsyche.SexualityModuleLoaded)
            {
                //Preference
                var allPreference = DefDatabase<PreferenceDef>.AllDefsListForReading;
                foreach (var pref in allPreference)
                {
                    bool isActive = RimpsycheSexualitySettings.activePreferences.Contains(pref.defName);
                    pref.isActive = isActive;
                    if (isActive)
                        activePreferenceHashSet.Add(pref.shortHash);
                }
                var OrderedPreferenceDefs = DefDatabase<PreferenceDef>.AllDefsListForReading.Where(prefDef => prefDef.isActive).OrderByDescending(prefDef => prefDef.priority).ToList();
                try
                {
                    foreach (var prefDef in OrderedPreferenceDefs)
                    {
                        totalPreferenceEditorfHeight += prefDef.worker.EditorHeight;
                    }
                    totalPreferenceEditorfHeight += Mathf.Max(0, OrderedPreferenceDefs.Count - 1) * preferenceGap;
                    OrderedRomPreferenceDefs = OrderedPreferenceDefs.Where(prefDef => (prefDef.category == RimpsychePrefCategory.Romantic || prefDef.category == RimpsychePrefCategory.Mix)).ToList();
                    OrderedSexPreferenceDefs = OrderedPreferenceDefs.Where(prefDef => (prefDef.category == RimpsychePrefCategory.Physical || prefDef.category == RimpsychePrefCategory.Mix)).ToList();
                }
                catch (Exception ex)
                {
                    Log.Error(ex.Message);
                }
            }
        }

        public static RimpsycheFormula SocialFightChanceMultiplier = new(
            "SocialFightChanceMultiplier",
            (tracker) =>
            {
                float aggressiveness = 1f +  tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Aggressiveness) * 0.4f; // 0.6~1.4
                float emotionality = 1f + tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Emotionality) * 0.2f; // 0.8~1.2
                float compassion = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Compassion);
                float compassionMult = compassion > 0 ? 1f - compassion * 0.5f : 1f; //0.5~1
                return aggressiveness * emotionality * compassionMult;// 0.24~1.68
            },
            RimpsycheFormulaManager.FormulaIdDict
        );

        public static RimpsycheFormula TalkFactor = new(
            "TalkFactor",
            (tracker) =>
            {
                float talkativeness = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Talkativeness);
                float playfulness = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Playfulness);
                float gravity = Mathf.Min(0, playfulness) * (Mathf.Min(0f, talkativeness) - 1f);
                return 1.5f + 0.5f * (talkativeness + gravity); //1~[1.75]~2.5
            },
            RimpsycheFormulaManager.FormulaIdDict
        );

        public static RimpsycheFormula AssertBase = new(
            "AssertBase",
            (tracker) =>
            {
                float tact = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Tact);
                float talkativeness = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Talkativeness);
                return tact * (talkativeness + 1) * 0.5f;
            },
            RimpsycheFormulaManager.FormulaIdDict
        );

        public static RimpsycheFormula ReceiveBase = new(
            "ReceiveBase",
            (tracker) =>
            {
                float openness = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Openness);
                float trust = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Trust);
                return openness * (trust + 1) * 0.5f;
            },
            RimpsycheFormulaManager.FormulaIdDict
        );

        public static RimpsycheFormula Fervor = new(
            "Fervor",
            (tracker) =>
            {
                float passion = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Passion);
                float aggressiveness = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Aggressiveness);
                return 0.1f * (passion - aggressiveness);
            },
            RimpsycheFormulaManager.FormulaIdDict
        );
        public static RimpsycheFormula InitIntentFactor = new(
            "InitIntentFactor",
            (tracker) =>
            {
                var aggressiveness = 1.7f * tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Aggressiveness);
                var coldheartedness = -1.3f * tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Compassion);
                var tension = 0.5f * tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Tension);
                var cooperationM = -0.6f * Mathf.Min(0f, tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Competitiveness));
                var sociabilityM = 0.4f * Mathf.Max(0f, tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Sociability));
                float intentFactor = (aggressiveness + coldheartedness + tension - cooperationM - sociabilityM); // -4.5~3.5
                return intentFactor;
            },
            RimpsycheFormulaManager.FormulaIdDict
        );

        public static RimpsycheFormula reciNegativeChanceMultiplier = new(
            "reciNegativeChanceMultiplier",
            (tracker) =>
            {
                float securityFactor = (tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Tension) - tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Stability) - tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Confidence)); // -3~3
                //securityFactor = securityFactor > 0f ? 1f + (securityFactor / 30f) : 1f + (securityFactor / 10f); // 0.9~1.1
                securityFactor = 1f + securityFactor / 30f;
                return securityFactor;
            },
            RimpsycheFormulaManager.FormulaIdDict
        );
        public static RimpsycheFormula LoverArgumentBase = new(
            "LoverArgumentBase",
            (tracker) =>
            {
                var aggressiveness = 1.7f * tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Aggressiveness);
                var coldheartedness = -1.3f * tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Compassion);
                var tension = 0.5f * tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Tension);
                var cooperationM = -0.6f * Mathf.Min(0f, tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Competitiveness));
                var sociabilityM = 0.4f * Mathf.Max(0f, tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Sociability));
                float intentFactor = (aggressiveness + coldheartedness + tension - cooperationM - sociabilityM); // -4.5~3.5
                float initLoyalty = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Loyalty) * 3.5f; // -3.5f ~ 3.5f
                intentFactor -= initLoyalty; // -8~7
                return intentFactor;
            },
            RimpsycheFormulaManager.FormulaIdDict
        );

        public static RimpsycheFormula MinOpinionLoverArgumentFactor = new(
            "MinOpinionLoverArgumentFactor",
            (tracker) =>
            {
                //Higher: More fights
                float intentFactor = tracker.Evaluate(LoverArgumentBase); // -8~7
                float opinionFactor = -3f; // -3~3 > -3
                intentFactor -= opinionFactor; // -11~10 > -5~10
                intentFactor = intentFactor > 0f ? 1f + (intentFactor * 0.2f) : 1f + (intentFactor * 0.085f); //0.065~3 > 0.575~3
                float deliveryFactor = 1f - tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Tact) * 0.15f; // 0.85~1.15
                return intentFactor * deliveryFactor; //0.05525~3.45 > 0.48875~3.45
            },
            RimpsycheFormulaManager.FormulaIdDict
        );

        public static RimpsycheFormula RelationshipPatience = new(
            "RelationshipPatience",
            (tracker) =>
            {
                float loyalty = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Loyalty);
                float passion = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Passion);
                float pursuit = loyalty * (1 + passion) * 0.5f; //-1~1
                float trust = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Trust);
                return 1f + 0.25f * pursuit + 0.05f * trust; //0.7~1.3
            },
            RimpsycheFormulaManager.FormulaIdDict
        );

        public static RimpsycheFormula CommitmentAskFactor = new(
            "CommitmentAskFactor",
            (tracker) =>
            {
                float loyalty = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Loyalty);
                float passion = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Passion);
                float loveC = loyalty * (3f + passion) / 4f; // -1 ~ 1
                float confidence = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Confidence);
                float social = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Sociability);
                float lovedFactor = 1f + loveC * 0.25f; //0.75~1.25
                float confidenceFactor = 1f + confidence * 0.15f; //0.85~1.15
                float socialFactor = 1f + social * 0.05f; //0.95~1.05
                return lovedFactor * confidenceFactor * socialFactor; //0.605625 ~ 1.509375
            },
            RimpsycheFormulaManager.FormulaIdDict
        );

        public static RimpsycheFormula CommitmentAcceptFactor = new(
            "CommitmentAcceptFactor",
            (tracker) =>
            {
                float loyalty = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Loyalty);
                float passion = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Passion);
                float loveC = loyalty * (3f + passion) / 4f; // -1 ~ 1
                float social = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Sociability);
                float lovedFactor = 1f + loveC * 0.25f; //0.75~1.25
                float socialFactor = 1f + social * 0.05f; //0.95~1.05
                return lovedFactor * socialFactor; //0.7125 ~ 1.3125
            },
            RimpsycheFormulaManager.FormulaIdDict
        );

        public static RimpsycheFormula RebuffTolerance = new( //What pct of the rebuff thought the pawn can overcome
            "RebuffTolerance",
            (tracker) =>
            {
                float confidence = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Confidence);
                float passion = tracker.GetPersonality(PersonalityDefOf.Rimpsyche_Passion);
                return 0.1f * (3f + 2f * confidence + passion); //0 timid ~ 0.3 ~ 0.6 confident
            },
            RimpsycheFormulaManager.FormulaIdDict
        );
        public static void RegisterTraitScope(PersonalityDef personalityDef, Scope scopeData)
        {
            var scopeCenter = scopeData.centerOffset;
            var scopeRange = scopeData.range;
            if (scopeRange <= 0 || scopeCenter - scopeRange < -1 || scopeCenter + scopeRange > 1)
            {
                Log.Error($"[Rimpsyche] Error Registering Scope data of {personalityDef.defName}. Either its range is not positive or Its range gets outside of -1 ~ 1.");
                return;
            }
            var traitDef = DefDatabase<TraitDef>.GetNamed(scopeData.traitDefname, false);
            if (traitDef == null)
            {
                Log.Warning($"[Rimpsyche] Could not find TraitDef named '{scopeData.traitDefname}'.");
                return;
            }
            if (scopeData.degree < -256 || 256 < scopeData.degree)
            {
                Log.Error($"[Rimpsyche] A scope for {scopeData.traitDefname} has a degree of {scopeData.degree}. Rimpsyche only supports trait degree between -256 ~ 256. Report this to the mod author.");
                return;
            }
            int key = (traitDef.shortHash << 16) | (scopeData.degree + 256);
            // Direct Register does not check for double-scope. Modders should use this at their own discretion
            // if (seenTraits.Contains(key))
            // {
            //     Log.Error($"[Rimpsyche] PersonalityDef {personalityDef.defName} is being double-scoped by {scopeData.traitDefname} ({scopeData.degree}). It is possible multiple mods are trying to scope this personality using the same trait. This will incur inconsistency and critical error during Personality evaluation.");
            // }
            if (!TraitScopeDatabase.ContainsKey(key))
            {
                TraitScopeDatabase[key] = new List<(int, float, float)>();
            }
            TraitScopeDatabase[key].Add((personalityDef.shortHash, scopeData.centerOffset, scopeData.range));
        }
        public static void RegisterTraitGate(Pair<string, int> traitPair, List<FacetGate> gate)
        {
            string defName = traitPair.First;
            int degree = traitPair.Second;
            var traitDef = DefDatabase<TraitDef>.GetNamed(defName, false);
            if (traitDef != null)
            {
                if (degree < -256 || 256 < degree)
                {
                    Log.Error($"[Rimpsyche] A gate for {traitDef.defName} has a degree of {degree}. Rimpsyche only supports trait degree between -256 ~ 256. Report this to the mod author.");
                    return;
                }
                int key = (traitDef.shortHash << 16) | (degree + 256);
                TraitGateDatabase[key] = gate;
            }
            else
            {
                Log.Warning($"[Rimpsyche] Could not find TraitDef named '{defName}'.");
            }
        }
        public static void RegisterGeneGate(string defName, List<FacetGate> gate)
        {
            var geneDef = DefDatabase<GeneDef>.GetNamed(defName, false);
            if (geneDef != null)
            {
                GeneGateDatabase[geneDef.shortHash] = gate;
            }
            else
            {
                Log.Warning($"[Rimpsyche] Could not find GeneDef named '{defName}'.");
            }
        }
        public static void RegisterBaseGates()
        {
            RegisterTraitGate(new Pair<string, int>("Psychopath", 0), new List<FacetGate>
            {
                new(Facet.Compassion, -45f, 5f, 5),
                new(Facet.Humbleness, -25f, 25f, 5),
                new(Facet.Integrity, -45f, 5f, 5),
                new(Facet.Volatility, -45f, 5f, 5),
                new(Facet.Pessimism, -25f, 25f),
                new(Facet.Insecurity, -25f, 25f)
            });
            RegisterTraitGate(new Pair<string, int>("TooSmart", 0), new List<FacetGate>
            {
                new(Facet.Intellect, 25f, 25f)
            });
            RegisterTraitGate(new Pair<string, int>("Jealous", 0), new List<FacetGate>
            {
                new(Facet.Humbleness, -25f, 25f)
            });
            RegisterTraitGate(new Pair<string, int>("TorturedArtist", 0), new List<FacetGate>
            {
                new(Facet.Imagination, 25f, 25f)
            });
            RegisterTraitGate(new Pair<string, int>("NaturalMood", -2), new List<FacetGate>
            {
                new(Facet.Pessimism, 25f, 25f)
            });
            RegisterTraitGate(new Pair<string, int>("NaturalMood", -1), new List<FacetGate>
            {
                new(Facet.Pessimism, 25f, 25f)
            });
            RegisterTraitGate(new Pair<string, int>("NaturalMood", 1), new List<FacetGate>
            {
                new(Facet.Pessimism, -25f, 25f)
            });
            RegisterTraitGate(new Pair<string, int>("NaturalMood", 2), new List<FacetGate>
            {
                new(Facet.Pessimism, -25f, 25f)
            });
            RegisterTraitGate(new Pair<string, int>("Nerves", -2), new List<FacetGate>
            {
                new (Facet.Volatility, 25f, 25f)
            });
            RegisterTraitGate(new Pair<string, int>("Nerves", -1), new List<FacetGate>
            {
                new (Facet.Volatility, 25f, 25f)
            });
            RegisterTraitGate(new Pair<string, int>("Nerves", 1), new List<FacetGate>
            {
                new(Facet.Volatility, -25f, 25f)
            });
            RegisterTraitGate(new Pair<string, int>("Nerves", 2), new List<FacetGate>
            {
                new(Facet.Volatility, -25f, 25f)
            });
            RegisterTraitGate(new Pair<string, int>("Neurotic", 1), new List<FacetGate>
            {
                new(Facet.Orderliness, 25f, 25f)
            });
            RegisterTraitGate(new Pair<string, int>("Neurotic", 2), new List<FacetGate>
            {
                new(Facet.Orderliness, 25f, 25f)
            });
            RegisterTraitGate(new Pair<string, int>("Industriousness", -2), new List<FacetGate>
            {
                new(Facet.Industriousness, -25f, 25f)
            });
            RegisterTraitGate(new Pair<string, int>("Industriousness", -1), new List<FacetGate>
            {
                new(Facet.Industriousness, -25f, 25f)
            });
            RegisterTraitGate(new Pair<string, int>("Industriousness", 1), new List<FacetGate>
            {
                new(Facet.Industriousness, 25f, 25f)
            });
            RegisterTraitGate(new Pair<string, int>("Industriousness", 2), new List<FacetGate>
            {
                new(Facet.Industriousness, 25f, 25f)
            });
            RegisterTraitGate(new Pair<string, int>("Bloodlust", 0), new List<FacetGate>
            {
                new(Facet.Compassion, -25f, 25f)
            });
            RegisterTraitGate(new Pair<string, int>("Kind", 0), new List<FacetGate>
            {
                new(Facet.Compassion, 25f, 25f)
            });
        }

        public static void ModCompat()
        {
            if (ModsConfig.BiotechActive)
            {
                RegisterTraitGate(new Pair<string, int>("Recluse", 0), new List<FacetGate>
                {
                    new(Facet.Sociability, -25f, 25f)
                });
                //Genes
                RegisterGeneGate("Learning_Slow", new List<FacetGate>
                {
                    new(Facet.Intellect, -25f, 25f)
                });
                RegisterGeneGate("Learning_Fast", new List<FacetGate>
                {
                    new(Facet.Intellect, 25f, 25f)
                });
                RegisterGeneGate("Mood_Depressive", new List<FacetGate>
                {
                    new(Facet.Pessimism, 25f, 25f)
                });
                RegisterGeneGate("Mood_Pessimist", new List<FacetGate>
                {
                    new(Facet.Pessimism, 25f, 25f)
                });
                RegisterGeneGate("Mood_Optimist", new List<FacetGate>
                {
                    new(Facet.Pessimism, -25f, 25f)
                });
                RegisterGeneGate("Mood_Sanguine", new List<FacetGate>
                {
                    new(Facet.Pessimism, -25f, 25f)
                });
                RegisterGeneGate("Aggression_DeadCalm", new List<FacetGate>
                {
                    new(Facet.Assertiveness, -25f, 25f),
                    new(Facet.Volatility, -25f, 25f)
                });
                RegisterGeneGate("Aggression_Aggressive", new List<FacetGate>
                {
                    new(Facet.Assertiveness, 25f, 25f),
                    new(Facet.Volatility, 25f, 25f)
                });
                RegisterGeneGate("Aggression_HyperAggressive", new List<FacetGate>
                {
                    new(Facet.Assertiveness, 25f, 25f),
                    new(Facet.Volatility, 25f, 25f)
                });
                RegisterGeneGate("KillThirst", new List<FacetGate>
                {
                    new(Facet.Compassion, -25f, 25f)
                });
            }

            if (Rimpsyche_Utility.IsModActive("vanillaexpanded.vanillatraitsexpanded"))
            {
                Log.Message("[Rimpsyche] VTE gate data added");
                RegisterTraitGate(new Pair<string, int>("VTE_Eccentric", 0), new List<FacetGate>
                {
                    new FacetGate(Facet.Intellect, 25f, 25f)
                });
                RegisterTraitGate(new Pair<string, int>("VTE_Submissive", 0), new List<FacetGate>
                {
                    new FacetGate(Facet.Assertiveness, -25f, 25f)
                });
                RegisterTraitGate(new Pair<string, int>("VTE_Dunce", 0), new List<FacetGate>
                {
                    new FacetGate(Facet.Intellect, -25f, 25f)
                });
                RegisterTraitGate(new Pair<string, int>("VTE_Snob", 0), new List<FacetGate>
                {
                    new FacetGate(Facet.Humbleness, -25f, 25f)
                });
                RegisterTraitGate(new Pair<string, int>("VTE_Anxious", 0), new List<FacetGate>
                {
                    new FacetGate(Facet.Insecurity, 25f, 25f)
                });
                RegisterTraitGate(new Pair<string, int>("VTE_Prodigy", 0), new List<FacetGate>
                {
                    new FacetGate(Facet.Intellect, 25f, 25f)
                });
                RegisterTraitGate(new Pair<string, int>("VTE_MadSurgeon", 0), new List<FacetGate>
                {
                    new FacetGate(Facet.Compassion, -45f, 5f, 5)
                });
                RegisterTraitGate(new Pair<string, int>("VTE_WorldWeary", 0), new List<FacetGate>
                {
                    new FacetGate(Facet.Pessimism, 25f, 25f)
                });
                RegisterTraitGate(new Pair<string, int>("VTE_Academian", 0), new List<FacetGate>
                {
                    new FacetGate(Facet.Intellect, 25f, 25f)
                });
            }

            if (Rimpsyche_Utility.IsModActive("vanillaracesexpanded.android"))
            {
                Log.Message("[Rimpsyche] VRE Android gate data added");
                RegisterGeneGate("VREA_PsychologyDisabled", new List<FacetGate>
                {
                    new FacetGate(Facet.Imagination, 0f, 0f, 10),
                    new FacetGate(Facet.Intellect, 0f, 0f, 10),
                    new FacetGate(Facet.Curiosity, 0f, 0f, 10),
                    new FacetGate(Facet.Industriousness, 20f, 0f, 10),
                    new FacetGate(Facet.Orderliness, 0f, 0f, 10),
                    new FacetGate(Facet.Integrity, 20f, 0f, 10),
                    new FacetGate(Facet.Sociability, 20f, 0f, 10),
                    new FacetGate(Facet.Assertiveness, 0f, 0f, 10),
                    new FacetGate(Facet.Enthusiasm, 0f, 0f, 10),
                    new FacetGate(Facet.Compassion, 30f, 0f, 10),
                    new FacetGate(Facet.Cooperation, 30f, 0f, 10),
                    new FacetGate(Facet.Humbleness, 30f, 0f, 10),
                    new FacetGate(Facet.Volatility, -30f, 0f, 10),
                    new FacetGate(Facet.Pessimism, -30f, 0f, 10),
                    new FacetGate(Facet.Insecurity, 0f, 0f, 10),
                });
            }

            if (Rimpsyche_Utility.IsModActive("consolidatedtraits.lc.rw"))
            {
                Log.Message("[Rimpsyche] ConsolidatedTraits gate data added");
                RegisterTraitGate(new Pair<string, int>("RCT_Aesthete", 0), new List<FacetGate>
                {
                    new FacetGate(Facet.Imagination, 40f, 10f)
                });
                RegisterTraitGate(new Pair<string, int>("RCT_Dunce", 0), new List<FacetGate>
                {
                    new FacetGate(Facet.Intellect, -25f, 25f)
                });
                RegisterTraitGate(new Pair<string, int>("RCT_Savant", 0), new List<FacetGate>
                {
                    new FacetGate(Facet.Intellect, 40f, 10f)
                });
            }

            if (Rimpsyche_Utility.IsModActive("avius.badpeople"))
            {
                Log.Message("[Rimpsyche] BadPeople gate data added");
                RegisterTraitGate(new Pair<string, int>("BadPeople_Evil", 0), new List<FacetGate>
                {
                    new FacetGate(Facet.Compassion, -35f, 15f),
                    new FacetGate(Facet.Integrity, -35f, 15f)
                });
                RegisterTraitGate(new Pair<string, int>("BadPeople_Kinslayer", 0), new List<FacetGate>
                {
                    new FacetGate(Facet.Compassion, -35f, 15f),
                    new FacetGate(Facet.Integrity, -35f, 15f)
                });
            }

            if (Rimpsyche_Utility.IsModActive("hautarche.hautstraits"))
            {
                RegisterTraitGate(new Pair<string, int>("HVT_Aestheticist", 0), new List<FacetGate>
                {
                    new FacetGate(Facet.Imagination, 25, 25)
                });
                RegisterTraitGate(new Pair<string, int>("HVT_Drudge", 0), new List<FacetGate>
                {
                    new FacetGate(Facet.Intellect, -25, 25)
                });
                RegisterTraitGate(new Pair<string, int>("HVT_Sadist", 0), new List<FacetGate>
                {
                    new FacetGate(Facet.Compassion, -35, 15),
                    new FacetGate(Facet.Integrity, -35, 15)
                });
                RegisterTraitGate(new Pair<string, int>("HVT_Staid", 0), new List<FacetGate>
                {
                    new FacetGate(Facet.Imagination, -35, 15)
                });
                RegisterTraitGate(new Pair<string, int>("HVT_Tempestophile", 0), new List<FacetGate>
                {
                    new FacetGate(Facet.Curiosity, 25, 25)
                });
                RegisterTraitGate(new Pair<string, int>("HVT_Tranquil", 0), new List<FacetGate>
                {
                    new FacetGate(Facet.Volatility, -35, 15)
                });
                RegisterTraitGate(new Pair<string, int>("HVT_Visionary", 0), new List<FacetGate>
                {
                    new FacetGate(Facet.Intellect, 25, 25)
                });
                RegisterTraitGate(new Pair<string, int>("HVT_Prideful", 1), new List<FacetGate>
                {
                    new FacetGate(Facet.Humbleness, -35, 15)
                });
                RegisterTraitGate(new Pair<string, int>("HVT_Prideful", 2), new List<FacetGate>
                {
                    new FacetGate(Facet.Humbleness, -35, 15)
                });
                RegisterTraitGate(new Pair<string, int>("HVT_Humble", 2), new List<FacetGate>
                {
                    new FacetGate(Facet.Humbleness, 35, 15)
                });

                //Royalty
                if (ModsConfig.RoyaltyActive)
                {
                    RegisterTraitGate(new Pair<string, int>("HVT_Anarchist", 0), new List<FacetGate>
                    {
                        new FacetGate(Facet.Cooperation, -25, 25)
                    });
                        RegisterTraitGate(new Pair<string, int>("HVT_Servile", 0), new List<FacetGate>
                    {
                        new FacetGate(Facet.Assertiveness, -35, 15),
                        new FacetGate(Facet.Humbleness, 25, 25)
                    });
                }

                //Ideology
                if (ModsConfig.IdeologyActive)
                {
                    RegisterTraitGate(new Pair<string, int>("HVT_Subjugator", 0), new List<FacetGate>
                    {
                        new FacetGate(Facet.Humbleness, -25, 25)
                    });
                        RegisterTraitGate(new Pair<string, int>("HVT_Conformist", 0), new List<FacetGate>
                    {
                        new FacetGate(Facet.Integrity, -25, 25)
                    });
                        RegisterTraitGate(new Pair<string, int>("HVT_Proclaimer", 0), new List<FacetGate>
                    {
                        new FacetGate(Facet.Assertiveness, 25, 25)
                    });
                        RegisterTraitGate(new Pair<string, int>("HVT_RadicalThinker", 0), new List<FacetGate>
                    {
                        new FacetGate(Facet.Intellect, 25, 25)
                    });
                }

                //Anomaly
                if (ModsConfig.AnomalyActive)
                {
                    RegisterTraitGate(new Pair<string, int>("HVT_Twisted", 0), new List<FacetGate>
                    {
                        new FacetGate(Facet.Sociability, -25, 25)
                    });
                }
            }

            if (Rimpsyche_Utility.IsModActive("goji.thesimstraits"))
            {
                Log.Message("[Rimpsyche] The Sims Traits gate data added");
                RegisterTraitGate(new Pair<string, int>("ST_Shy", 0), new List<FacetGate>
                {
                    new FacetGate(Facet.Assertiveness, -35f, 15f)
                });
                RegisterTraitGate(new Pair<string, int>("ST_Zen", 0), new List<FacetGate>
                {
                    new FacetGate(Facet.Imagination, 25f, 25f)
                });
                if (ModsConfig.RoyaltyActive)
                {
                    RegisterTraitGate(new Pair<string, int>("ST_Virtuoso", 0), new List<FacetGate>
                    {
                        new FacetGate(Facet.Imagination, 35f, 15f)
                    });
                }
                if (Rimpsyche_Utility.IsModActive("vanillaexpanded.vanillatraitsexpanded"))
                {
                    RegisterTraitGate(new Pair<string, int>("ST_Submissive", 0), new List<FacetGate>
                    {
                        new FacetGate(Facet.Assertiveness, -35f, 15f)
                    });
                }
                // MayRequire="VanillaExpanded.VanillaTraitsExpanded"
            }
            
            if (Rimpsyche_Utility.IsModActive("redmattis.bigsmall.core"))
            {
                Log.Message("[Rimpsyche] Big and Small gate data added");
                RegisterTraitGate(new Pair<string, int>("BS_Gentle", 0), new List<FacetGate>
                {
                    new FacetGate(Facet.Compassion, 25f, 25f)
                });
            }

            if (Rimpsyche_Utility.IsModActive("chjees.androids14"))
            {
                var BattleDroiddef = DefDatabase<ThingDef>.GetNamed("ChjBattleDroid", false);
                if (BattleDroiddef != null)
                    MindlessDefShorthashSet.Add(BattleDroiddef.shortHash);
                else
                    Log.Warning("[Rimpsyche] chjees.androids14 is loaded but ChjBattleDroid Def is not found.");
                var Droiddef = DefDatabase<ThingDef>.GetNamed("ChjDroid", false);
                if (Droiddef != null)
                    MindlessDefShorthashSet.Add(Droiddef.shortHash);
                else
                    Log.Warning("[Rimpsyche] chjees.androids14 is loaded but ChjDroid Def is not found.");
            }
        }
    }
}

