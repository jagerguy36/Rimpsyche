using RimWorld;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using Verse;


namespace Maux36.RimPsyche
{
    public class CompPsyche : ThingComp
    {
        //Internals
        public Pawn parentPawn;
        private float? _minAdultAge = null;
        private float? _fullAdultAge = null;
        public float MinAdultAge
        {
            get
            {
                if (!_minAdultAge.HasValue)
                {
                    _minAdultAge = Rimpsyche_Utility.GetMinAdultAge(parentPawn);
                }
                return _minAdultAge.Value;
            }
        }
        public float FullAdultAge
        {
            get
            {
                if (!_fullAdultAge.HasValue)
                {
                    _fullAdultAge = Rimpsyche_Utility.GetFullAdultAge(parentPawn);
                }
                return _fullAdultAge.Value;
            }
        }
        public override void Initialize(CompProperties props)
        {
            base.Initialize(props);
            parentPawn = parent as Pawn;
        }
        private bool psycheShouldCheckEnabled = true;
        private bool psycheEnabledInternal = false;
        public bool Enabled
        {
            get
            {
                if (psycheShouldCheckEnabled)
                {
                    psycheEnabledInternal = CheckEnabled();
                    psycheShouldCheckEnabled = false;
                }
                if (!psycheEnabledInternal) return false;
                return !parentPawn.IsSubhuman;
            }
        }
        public bool IsAdult => parentPawn.DevelopmentalStage == DevelopmentalStage.Adult;
        private Pawn_PersonalityTracker personality;
        private Pawn_InterestTracker interests;
        private Pawn_SexualityTracker sexuality;
        private Pawn_RelationshipTracker relationship;

        //Lovers Cache
        private bool loversCacheDirty = true;
        private readonly Dictionary<int, PawnRelationDef> _loversCache = new();
        public Dictionary<int, PawnRelationDef> LoversCache
        {
            get
            {
                if (loversCacheDirty) BuildLoversCache();
                return _loversCache;
            }
        }
        public void BuildLoversCache()
        {
            _loversCache.Clear();
            bool hasCasualLover = false;
            loversCacheDirty = false;
            List<DirectPawnRelation> relations = parentPawn.relations?.DirectRelations;
            if (relations == null) return;
            for (int i = 0; i < relations.Count; i++)
            {
                var relation = relations[i];
                if (!SexualityHelper.LoverDefHash.Contains(relation.def) || relation.otherPawn == null) continue;
                _loversCache[relation.otherPawn.thingIDNumber] = relation.def;
                if (RimpsycheDatabase.RelationCullTick.ContainsKey(relation.def)) hasCasualLover = true;
            }
            shouldTick = hasCasualLover;
        }
        public bool TryGetRomanticRelationDef(Pawn target, out PawnRelationDef def) => LoversCache.TryGetValue(target.thingIDNumber, out def);
        public void DirtyLoversCache()
        {
            loversCacheDirty = true;
        }
        private const int CullCheckInterval = 60000; // daily
        private bool shouldTick = false;
        public bool ShouldTick => shouldTick;
        //DirectRelation Change invalidates LoversCache but does not rebuild it until called.
        //StartTicking allows the ticking to begin without building the cache immediately.
        public void StartTicking() { shouldTick = true; }
        public override void CompTickInterval(int delta)
        {
            base.CompTickInterval(delta);
            if (!shouldTick) return;
            if (!parentPawn.IsHashIntervalTick(CullCheckInterval, delta)) return;
            Relationship.CullStaleRelations();
        }
        //Activities
        private int busyUntilTick = -1;
        public bool IsBusy => Find.TickManager.TicksGame < busyUntilTick;
        public bool TryClaimBusy(int maxTicks = 20000)
        {
            if (IsBusy) return false;
            busyUntilTick = Find.TickManager.TicksGame + maxTicks;
            return true;
        }
        public bool ReleaseBusy()
        {
            if (!IsBusy)
            {
                busyUntilTick = -1;
                return false;
            }
            busyUntilTick = -1;
            return true;
        }

        //Progress
        public int progressTick = -1;
        public string progressLastCause = null;
        public int progressLastCauseIndex = 1;//Skill=1, Quality=2, ColonyEvent=3

        //Room
        public float roomRoleFactor = 1f;
        public int organizedMood = -1;
        
        //Resilience
        public int lastResilientSpiritTick = -3600000;

        //Experiment
        public float insight = 0f;
        public void NotifyExperimentFailedAtQuality(int lvl, SkillDef skill)
        {
            float insightGain = 0.03f * lvl;
            insight = Mathf.Clamp(insight + insightGain, 0f, 0.5f);
            parentPawn.skills?.Learn(skill, 2000f * lvl, direct: true);
        }
        public void NotifyExperimentSuccessAtQuality(int lvl)
        {
            float insightSpent = 0.03f * lvl;
            insight = Mathf.Clamp(insight - insightSpent, 0f, 0.5f);
        }

        //Shame
        public float shame = 0f;
        public int tickOverwhelmed = 0;
        private bool shamethoughtDirty = true;
        private Dictionary<ThoughtDef, int> activeShameThoughts = new();
        public Dictionary<ThoughtDef, int> ShameThoughts
        {
            get
            {
                if(shamethoughtDirty)
                {
                    RefreshShameThoughts();
                }
                return activeShameThoughts;
            }
        }
        private List<Thought> temp_allMoodThoughts = new();
        public void RefreshShameThoughts()
        {
            activeShameThoughts.Clear();
            temp_allMoodThoughts.Clear();
            parentPawn.needs.mood.thoughts.GetAllMoodThoughts(temp_allMoodThoughts);
            for (int i = 0; i < temp_allMoodThoughts.Count; i++)
            {
                if (temp_allMoodThoughts[i] is Thought_Situational_Shame shamethought)
                {
                    activeShameThoughts.TryGetValue(shamethought.def, out int count);
                    activeShameThoughts[shamethought.def] = count + 1;
                }
            }
            temp_allMoodThoughts.Clear();
            shamethoughtDirty = false;
        }
        public void Notify_ShameThoughtBecameActive(ThoughtDef def)
        {
            if (shamethoughtDirty) return;
            activeShameThoughts.TryGetValue(def, out int count);
            activeShameThoughts[def] = count + 1;
        }
        public void Notify_ShameThoughtBecameInactive(ThoughtDef def)
        {
            if (shamethoughtDirty) return;
            if (activeShameThoughts.TryGetValue(def, out int count))
            {
                if (count > 1)
                {
                    activeShameThoughts[def] = count - 1;
                }
                else
                {
                    activeShameThoughts.Remove(def);
                }
            }
            else
            {
                shamethoughtDirty = true;
            }
        }
        public void CleanShame()
        {
            shamethoughtDirty = true;
        }

        public Pawn_PersonalityTracker Personality
        {
            get
            {
                if (personality == null)
                {
                    personality = new Pawn_PersonalityTracker(parentPawn, this);
                    personality.Initialize();
                }
                return personality;
            }
            set => personality = value;
        }
        public Pawn_InterestTracker Interests
        {
            get
            {
                if (interests == null)
                {
                    interests = new Pawn_InterestTracker(parentPawn, this);
                    interests.Initialize();
                }
                return interests;
            }
            set => interests = value;
        }
        public Pawn_SexualityTracker Sexuality
        {
            get
            {
                if (sexuality == null)
                {
                    sexuality = new Pawn_SexualityTracker(parentPawn, this);
                    sexuality.Initialize();
                }
                if (sexuality.shouldValidate) sexuality.Validate();
                return sexuality;
            }
            set => sexuality = value;
        }
        public Pawn_RelationshipTracker Relationship
        {
            get
            {
                if (relationship == null)
                {
                    relationship = new Pawn_RelationshipTracker(parentPawn, this);
                    relationship.Initialize();
                }
                return relationship;
            }
            set => relationship = value;
        }
        [MethodImpl(MethodImplOptions.NoInlining)]
        public bool CheckEnabled()
        {
            //Core only checks for inhumanized and shambler.
            //Other mods should postfix this method and add nullifyCheck method to add their own restrictions.
            if (parentPawn.Inhumanized()) return false;
            return true;
        }
        public void NullifyCheck()
        {
            psycheShouldCheckEnabled = true;
        }


        public readonly Dictionary<int, float> EvaluationCache = new();
        public readonly Dictionary<int, float> ThoughtEvaluationCache = new();
        public readonly Dictionary<int, float> OpinionEvaluationCache = new();
        public readonly Dictionary<int, float> JoyChanceEvaluationCache = new();
        public readonly Dictionary<int, float> TopicOpinionCache = new();
        public float Evaluate(RimpsycheFormula rimpsycheMultiplier)
        {
            if (EvaluationCache.TryGetValue(rimpsycheMultiplier.formulaId, out float cachedValue))
            {
                return cachedValue;
            }
            else
            {
                float calculatedValue = rimpsycheMultiplier.calculationFunction(this.Personality);
                EvaluationCache[rimpsycheMultiplier.formulaId] = calculatedValue;
                //Log.Message($"calculating {pawn.Name}'s {rimpsycheMultiplier.formulaName} : {calculatedValue} || {nameof(rimpsycheMultiplier)}");
                return calculatedValue;
            }
        }


        public void PersonalitySetup()
        {
            if (personality == null)
            {
                personality = new Pawn_PersonalityTracker(parentPawn, this);
                personality.Initialize();
            }
        }
        public void InterestSetup()
        {
            if (interests == null)
            {
                interests = new Pawn_InterestTracker(parentPawn, this);
                interests.Initialize();
            }
        }
        public void SexualitySetup(bool generate = false, bool allowGay = true)
        {
            sexuality ??= new Pawn_SexualityTracker(parentPawn, this);
            //Initialize even when not null for save-game trait safety with Sexuality Module.
            sexuality.Initialize(generate, allowGay);
        }
        public void RelationshipSetup()
        {
            if (relationship == null)
            {
                relationship = new Pawn_RelationshipTracker(parentPawn, this);
                relationship.Initialize();
            }
        }
        public void InjectPsycheData(PsycheData psyche, bool preserveMemory, bool randomizeSexualityIfUndefined = true)
        {
            loversCacheDirty = true;
            personality ??= new Pawn_PersonalityTracker(parentPawn, this);
            personality.Initialize(psyche);
            interests ??= new Pawn_InterestTracker(parentPawn, this);
            interests.Initialize(psyche);
            if (Rimpsyche.SexualityModuleLoaded)
            {
                sexuality ??= new Pawn_SexualityTracker(parentPawn, this);
                sexuality.InjectData(psyche, preserveMemory, randomizeSexualityIfUndefined);
            }
            relationship ??= new Pawn_RelationshipTracker(parentPawn, this);
            relationship.Initialize(psyche);
        }

        public void DirtyTraitCache(TraitDef def)
        {
            personality?.DirtyTraitCache();
            if(Rimpsyche.SexualityModuleLoaded) sexuality?.DirtyTraitCache(def);
        }
        private static readonly Dictionary<Facet, float> facetChanges = new Dictionary<Facet, float>();
        public bool AffectPawn(float resultOffset, float opinion, Topic topic, float direction = 1f, float scoreBoost = 1f)
        {
            float pawnTrust = Personality.GetPersonality(PersonalityDefOf.Rimpsyche_Trust); //-1~1
            float pawnAge = Rimpsyche_Utility.GetPawnAge(parentPawn); //0~100
            //score boost is for negative good talk.
            //multiplying resultOffset by 4 will negative good talk value 3.5(max for negGood) act similar to 14 positive good talk
            float score = resultOffset * scoreBoost; //0~20
            float ageFactor = 8f * MinAdultAge / (pawnAge + 0.6f * MinAdultAge) - 5f; //8.3333 ~ -5
            float scoreBase = Mathf.Max(0f, score - 5f + pawnTrust * 2f + ageFactor);
            float influenceChance = 0.5f * Mathf.Clamp01(scoreBase * scoreBase * (0.15f + opinion * 0.05f) / (pawnAge + 1f));
            //Log.Message($"{parentPawn.Name}| score: {score} (boost: {scoreBoost}) | scoreBase: {scoreBase} | influenceChance: {influenceChance} || opinion: {opinion} | direction: {direction}");
            if (Rand.Chance(influenceChance))
            {
                influenceChance *= direction;
                if (parentPawn.DevelopmentalStage.Juvenile())
                {
                    influenceChance *= 0.75f;
                }
                else
                {
                    influenceChance *= 0.5f;
                }
                //Log.Message($"Affect. magnitude: {influenceChance}");
                facetChanges.Clear();
                //If direction is bigger than 0, then the facetChange should move towards the direction that will make the attitude about the topic more positive
                //If direction is smaller than 0, then the facetChange should move towards the direction that will make the attitude about the topic more negative
                var topicWeights = topic.weights;
                for (int i = 0; i < topicWeights.Count; i++)
                {
                    var personalityWeight = topicWeights[i];
                    float contribution = influenceChance * personalityWeight.weight;
                    if (contribution != 0f)
                    {
                        var scores = personalityWeight.personalityDef.scoreWeight;
                        for (int j = 0; j < scores.Count; j++)
                        {
                            var scoreW = scores[j];
                            float totalWeight = scoreW.weight * contribution;
                            if (facetChanges.TryGetValue(scoreW.facet, out float current))
                                facetChanges[scoreW.facet] = current + totalWeight;
                            else
                                facetChanges[scoreW.facet] = totalWeight;
                        }
                    }
                }
                Personality.AffectFacetValue(facetChanges);

                return true;
            }
            return false;
        }
        public override void PostExposeData()
        {
            base.PostExposeData();
            Scribe_Values.Look(ref busyUntilTick, "busyUntilTick", -1);
            Scribe_Values.Look(ref progressTick, "progressTick", -1);
            Scribe_Values.Look(ref progressLastCause, "progressLastCause", null);
            Scribe_Values.Look(ref progressLastCauseIndex, "progressLastCauseIndex", 1);
            Scribe_Values.Look(ref roomRoleFactor, "roomRoleFactor", 1f);
            Scribe_Values.Look(ref organizedMood, "organizedMood", -1);
            Scribe_Values.Look(ref lastResilientSpiritTick, "lastResilientSpiritTick", -3600000);
            Scribe_Values.Look(ref insight, "insight", 0f);
            Scribe_Values.Look(ref shame, "shame", 0f);
            Scribe_Values.Look(ref tickOverwhelmed, "tickOverwhelmed", 0);

            Scribe_Deep.Look(ref personality, "personality", new object[] { parentPawn, this });
            Scribe_Deep.Look(ref interests, "interests", new object[] { parentPawn, this });
            Scribe_Deep.Look(ref sexuality, "sexuality", new object[] { parentPawn, this });
            Scribe_Deep.Look(ref relationship, "relationship", new object[] { parentPawn, this });

            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                PersonalitySetup();
                InterestSetup();
                SexualitySetup(generate: false);
                RelationshipSetup();
                if (Rimpsyche.DispositionModuleLoaded)
                {
                    if (progressTick < 0)
                    {
                        progressTick = Find.TickManager.TicksGame-1;
                    }
                }
                else
                {
                    progressTick = -1;
                    progressLastCause = null;
                    progressLastCauseIndex = 1;
                    roomRoleFactor = 1f;
                    organizedMood = -1;
                    //lastResilientSpiritTick = -3600000; Keep this in memory
                    insight = 0f;
                    shame = 0f;
                    tickOverwhelmed = 0;
                }
            }
        }

        public void ClearAllPsycheData()
        {
            progressTick = -1;
            progressLastCause = null;
            progressLastCauseIndex = 1;
            roomRoleFactor = 1f;
            organizedMood = -1;
            lastResilientSpiritTick = -3600000;
            insight = 0f;
            shame = 0f;
            tickOverwhelmed = 0;
            personality = new Pawn_PersonalityTracker(parentPawn, this);
            personality.Initialize();
            interests = new Pawn_InterestTracker(parentPawn, this);
            interests.Initialize();
            sexuality ??= new Pawn_SexualityTracker(parentPawn, this);
            sexuality.Initialize(generate: false);
            relationship = new Pawn_RelationshipTracker(parentPawn, this);
            relationship.Initialize();
            shouldTick = false;
            CleanShame();
            NullifyCheck();
        }
    }


}
