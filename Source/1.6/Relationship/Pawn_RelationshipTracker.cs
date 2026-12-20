using RimWorld;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Verse;

namespace Maux36.RimPsyche
{
    public class Pawn_RelationshipTracker : IExposable
    {
        public readonly Pawn pawn;
        public readonly CompPsyche compPsyche;

        public Pawn_RelationshipTracker(Pawn p, CompPsyche comp)
        {
            pawn = p;
            compPsyche = comp;
        }
        public void Initialize(PsycheData psycheData = null)
        {

        }
        public int crushPawnIdNumber = -1;
        public int crushEndTick = -1;
        public void RegisterCrush(Pawn target, int durationTicks)
        {
            crushEndTick = Find.TickManager.TicksGame + durationTicks;
            crushPawnIdNumber = target.thingIDNumber;
            var sexualityRelationship = compPsyche.Sexuality.relationship;
            if (!sexualityRelationship.ContainsKey(target.thingIDNumber)) sexualityRelationship[target.thingIDNumber] = 0f;
        }
        
        //Flirt
        private int lastFlirtedTick = -60000;
        public int TicksSinceLastFlirt => Find.TickManager.TicksGame - lastFlirtedTick;
        public void Notify_Flirted()
        {
            lastFlirtedTick = Find.TickManager.TicksGame;
        }
        //DateHangout
        //To check activity cooldown.
        //Used by both Date and Hangout
        private int lastDateHangoutTick = -60000;
        public int TicksSinceLastDateHangout => Find.TickManager.TicksGame - lastDateHangoutTick;
        public void Notify_Hangout()
        {
            int tick = Find.TickManager.TicksGame;
            lastDateHangoutTick = tick;
        }
        //Used by ShowAffection Interaction to Calculate DatePull.
        private readonly Dictionary<int, int> lastDateTickWith = new();
        private bool lastDateTickWithDirty = true;
        public Dictionary<int, int> LastDateTickWith
        {
            get
            {
                if (lastDateTickWithDirty) InitializeDateCache();
                return lastDateTickWith;
            }
        }
        private void InitializeDateCache()
        {
            lastDateTickWithDirty = false;
            lastDateTickWith.Clear();
            var memories = pawn.needs?.mood?.thoughts?.memories?.Memories;
            if (memories == null || RimpsycheDatabase.DateThoughtHash.Count == 0) return;
            int currentTick = Find.TickManager.TicksGame;
            for (int i = 0; i < memories.Count; i++)
            {
                Thought_Memory memory = memories[i];
                if (!RimpsycheDatabase.DateThoughtHash.Contains(memory.def.shortHash) || memory.otherPawn == null) continue;
                int partnerId = memory.otherPawn.thingIDNumber;
                int dateTick = currentTick - memory.age;
                if (!lastDateTickWith.TryGetValue(partnerId, out int existingTick) || dateTick > existingTick)
                    lastDateTickWith[partnerId] = dateTick;
            }
        }
        public void Notify_DateWith(Pawn otherPawn)
        {
            int tick = Find.TickManager.TicksGame;
            lastDateHangoutTick = tick;
            if (lastDateTickWithDirty) InitializeDateCache();
            lastDateTickWith[otherPawn.thingIDNumber] = tick;
        }

        //Romance block
        //A pawn doesn't romance the other pawn again until the blocking thought (went nowhere, shut down) expires.
        //Built from the memories like the date cache, so the thought stays the source of truth.
        private Dictionary<int, int> romanceBlockEndTick = new();
        private bool romanceBlockEndTickDirty = true;
        private void InitializeRomanceBlockCache()
        {
            romanceBlockEndTickDirty = false;
            romanceBlockEndTick.Clear();
            var memories = pawn.needs?.mood?.thoughts?.memories?.Memories;
            if (memories == null || RimpsycheDatabase.RomanceBlockThoughtHash.Count == 0) return;
            int currentTick = Find.TickManager.TicksGame;
            for (int i = 0; i < memories.Count; i++)
            {
                Thought_Memory memory = memories[i];
                if (!RimpsycheDatabase.RomanceBlockThoughtHash.Contains(memory.def.shortHash) || memory.otherPawn == null) continue;
                //The other pawn showed interest since the shutdown
                if (memory.def == RimpsycheDatabase.ShutDownThoughtDef && RejectionCount(memory.otherPawn) < HardShutdownCount) continue;
                int id = memory.otherPawn.thingIDNumber;
                int endTick = currentTick + memory.DurationTicks - memory.age;
                if (!romanceBlockEndTick.TryGetValue(id, out int existing) || endTick > existing) romanceBlockEndTick[id] = endTick;
            }
        }
        public void Notify_RomanceBlockChanged() => romanceBlockEndTickDirty = true;
        public bool RomanceBlockedWith(Pawn otherPawn)
        {
            if (romanceBlockEndTickDirty) InitializeRomanceBlockCache();
            if (!romanceBlockEndTick.TryGetValue(otherPawn.thingIDNumber, out int endTick)) return false;
            if (Find.TickManager.TicksGame < endTick) return true;
            romanceBlockEndTick.Remove(otherPawn.thingIDNumber);
            return false;
        }

        // Timestamp a romantic interaction for pairs actually in a romantic relationship.
        // Used to cull Non-exclusive Romantic Relations and adjust lovers activity chance.
        // Flirt and ShowAffection Both registers.
        // lastFlirtedTick and lastDateHangoutTick are pawn agnostic. This is Pawn specific.
        private Dictionary<int, int> lastRomanceInteractionTick = new();
        public void Notify_CasualRelationFormed(Pawn other)
        {
            lastRomanceInteractionTick[other.thingIDNumber] = Find.TickManager.TicksGame;
            compPsyche.StartTicking();
        }
        public void RegisterRomanceInteraction(Pawn other)
        {
            if (!compPsyche.TryGetRomanticRelationDef(other, out _)) return;
            lastRomanceInteractionTick[other.thingIDNumber] = Find.TickManager.TicksGame;
        }
        public int GetTickSinceLastRomanticInteractionWith(Pawn other)
        {
            if (lastRomanceInteractionTick.TryGetValue(other.thingIDNumber, out var tick))
            {
                return Find.TickManager.TicksGame - tick;
            }
            else
                return int.MaxValue;
        }
        public void Notify_BecameCommitted(Pawn other)
        {
            compPsyche.BuildLoversCache();
        }
        private static readonly List<(DirectPawnRelation rel, bool wentNowhere)> tmpToDissolve = [];
        public void CullStaleRelations()
        {
            int now = Find.TickManager.TicksGame;
            tmpToDissolve.Clear();
            // Casual relations past their window
            foreach (var kv in compPsyche.LoversCache)
            {
                if (!RimpsycheDatabase.RelationCullTick.TryGetValue(kv.Value, out int cullTick)) continue; //committed
                DirectPawnRelation rel = FindRelation(pawn, kv.Key, kv.Value);
                if (rel == null) continue;
                if (!lastRomanceInteractionTick.TryGetValue(kv.Key, out int last))
                {
                    last = rel.startTicks;
                    lastRomanceInteractionTick[kv.Key] = last;
                }
                if (lastLovinTick.TryGetValue(kv.Key, out int lovinTick) && lovinTick > last) last = lovinTick;

                if (now - last > cullTick) tmpToDissolve.Add((rel, false));
                else if (RimpsycheDatabase.RelationMaxAgeTick.TryGetValue(kv.Value, out int baseLifespan) && now - rel.startTicks > LifespanTicks(rel, baseLifespan))
                    tmpToDissolve.Add((rel, true));
            }

            // Dissolve. (LoverCache gets dirtied during Dissolve)
            for (int i = 0; i < tmpToDissolve.Count; i++)
                DissolveCasualRelation(tmpToDissolve[i].rel, tmpToDissolve[i].wentNowhere);
            tmpToDissolve.Clear();
        }
        // The other pawn culls on its own tick, so the less patient of the two ends it.
        private int LifespanTicks(DirectPawnRelation rel, int baseTicks)
        {
            return (int)(baseTicks * PatienceTowards(rel.otherPawn));
        }
        public float PatienceTowards(Pawn other)
        {
            float opinion = pawn.relations.OpinionOf(other);
            float opinionFactor = Mathf.Lerp(0.7f, 1.3f, Mathf.InverseLerp(-20f, 80f, opinion)); //0.7~1.3
            float inclinationFactor = compPsyche.Enabled ? compPsyche.Evaluate(RimpsycheDatabase.RelationshipPatience) : 1f; //0.7~1.3. Disabled psyche = no psyche

            return opinionFactor * inclinationFactor; // 0.49~1.69
        }
        public float AfterDateBreakOffFactor(Pawn other)
        {
            float opinion = pawn.relations.OpinionOf(other);
            float opinionFactor = Mathf.Lerp(1.5f, 0.5f, Mathf.InverseLerp(0f, 80f, opinion)); //0.5~1.5 .. 1 at 40
            float inclinationFactor = compPsyche.Enabled ? compPsyche.Evaluate(RimpsycheDatabase.RelationshipPatience) : 1f; //0.7~1.3. Disabled psyche = no psyche

            return opinionFactor / inclinationFactor; // 0.385~2.14
        }
        private static readonly List<int> tmpOrphans = [];
        public void PruneRecordsOnLoad()
        {
            tmpOrphans.Clear();
            foreach (int id in lastRomanceInteractionTick.Keys)
                if (!compPsyche.LoversCache.ContainsKey(id)) tmpOrphans.Add(id);
            for (int i = 0; i < tmpOrphans.Count; i++)
                lastRomanceInteractionTick.Remove(tmpOrphans[i]);
        }
        private static DirectPawnRelation FindRelation(Pawn pawn, int otherId, PawnRelationDef def)
        {
            List<DirectPawnRelation> rels = pawn.relations?.DirectRelations;
            if (rels == null) return null;
            for (int i = 0; i < rels.Count; i++)
                if (rels[i].def == def && rels[i].otherPawn?.thingIDNumber == otherId)
                    return rels[i];
            return null;
        }
        public void DissolveCasualRelation(DirectPawnRelation rel, bool wentNowhere)
        {
            Pawn other = rel.otherPawn;
            pawn.relations.RemoveDirectRelation(rel);   // reflexive: removes both sides
            lastRomanceInteractionTick.Remove(other.thingIDNumber);
            ConsumeRainCheck(other);

            var otherPsyche = other.compPsyche();
            var otherRelationship = otherPsyche?.Relationship;
            if (otherRelationship != null)
            {
                otherRelationship.lastRomanceInteractionTick.Remove(pawn.thingIDNumber);
                otherRelationship.ConsumeRainCheck(pawn);
            }

            //Relation clamping. Drifted apart gets no-relation ceiling (0.1). Went nowhere is like a breakup (0.05).
            float clampTo = wentNowhere ? 0.05f : 0.1f;
            compPsyche.Sexuality.ClampRelationshipWith(other, clampTo);
            otherPsyche?.Sexuality.ClampRelationshipWith(pawn, clampTo);

            if (wentNowhere && RimpsycheDatabase.WentNowhereThoughtDef != null)
            {
                //Add went nowhere thought that should prevent further romance until it expires.
                pawn.needs.mood?.thoughts.memories.TryGainMemory((Thought_Memory)ThoughtMaker.MakeThought(RimpsycheDatabase.WentNowhereThoughtDef), other);
                other.needs.mood?.thoughts.memories.TryGainMemory((Thought_Memory)ThoughtMaker.MakeThought(RimpsycheDatabase.WentNowhereThoughtDef), pawn);
                Notify_RomanceBlockChanged();
                otherRelationship?.Notify_RomanceBlockChanged();
            }
        }
        //RainCheck
        public const int RainCheckValidTick = 5 * 60000; //A raincheck holds for 5 days
        private Dictionary<int, int> rainCheckMemory = new();
        public void GiveRainCheck(Pawn otherPawn)
        {
            rainCheckMemory[otherPawn.thingIDNumber] = Find.TickManager.TicksGame + RainCheckValidTick;
        }
        public bool HasValidRainCheck(Pawn otherPawn)
        {
            if (rainCheckMemory.TryGetValue(otherPawn.thingIDNumber, out var checkTick))
            {
                if (Find.TickManager.TicksGame < checkTick) return true;
                rainCheckMemory.Remove(otherPawn.thingIDNumber);
            }
            return false;
        }
        public int TryGetRainCheck(Pawn otherPawn)
        {
            if (rainCheckMemory.TryGetValue(otherPawn.thingIDNumber, out var checkTick))
            {
                return checkTick;
            }
            return -1;
        }
        public bool ConsumeRainCheck(Pawn otherPawn)
        {
            return rainCheckMemory.Remove(otherPawn.thingIDNumber);
        }
        //Flirt rejections. How many times in a row each pawn turned this pawn down without showing interest since.
        public const int HardShutdownCount = 4; //Normal rejections in a row
        private Dictionary<int, int> rejectedCount = new();
        public int RejectionCount(Pawn rejecter) => rejectedCount.TryGetValue(rejecter.thingIDNumber, out int count) ? count : 0;
        public int Notify_Rejected(Pawn rejecter)
        {
            rejectedCount.TryGetValue(rejecter.thingIDNumber, out int count);
            count++;
            rejectedCount[rejecter.thingIDNumber] = count;
            return count;
        }
        public void ClearRejections(Pawn rejecter)
        {
            if (rejectedCount.Remove(rejecter.thingIDNumber)) romanceBlockEndTickDirty = true;
        }
        //Lovin record
        private Dictionary<int, int> lastLovinTick = new();
        public void Notify_LovinWith(Pawn other)
        {
            lastLovinTick[other.thingIDNumber] = Find.TickManager.TicksGame;
        }
        public bool HadLovinWith(Pawn other)
        {
            return lastLovinTick.ContainsKey(other.thingIDNumber);
        }
        public int TicksSinceLastLovinWith(Pawn other) //int.MaxValue when they never had lovin
        {
            if (lastLovinTick.TryGetValue(other.thingIDNumber, out int tick)) return Find.TickManager.TicksGame - tick;
            return int.MaxValue;
        }
        public void ExposeData()
        {
            if (Scribe.mode == LoadSaveMode.Saving)
            {
                foreach (int id in lastRomanceInteractionTick.Keys.ToList())
                {
                    if (VersionManager.DiscardedPawnThingIDnumber.Contains(id)) lastRomanceInteractionTick.Remove(id);
                }
                foreach (int id in rainCheckMemory.Keys.ToList())
                {
                    if (VersionManager.DiscardedPawnThingIDnumber.Contains(id)) rainCheckMemory.Remove(id);
                }
                foreach (int id in rejectedCount.Keys.ToList())
                {
                    if (VersionManager.DiscardedPawnThingIDnumber.Contains(id)) rejectedCount.Remove(id);
                }
                foreach (int id in lastLovinTick.Keys.ToList())
                {
                    if (VersionManager.DiscardedPawnThingIDnumber.Contains(id)) lastLovinTick.Remove(id);
                }
            }
            Scribe_Values.Look(ref lastFlirtedTick, "lastFlirtedTick", -60000);
            Scribe_Values.Look(ref lastDateHangoutTick, "lastHangoutTick", -60000);
            Scribe_Collections.Look(ref lastRomanceInteractionTick, "lastRomanceInteractionTick", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref rainCheckMemory, "rainCheckMemory", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref rejectedCount, "rejectedCount", LookMode.Value, LookMode.Value);
            Scribe_Collections.Look(ref lastLovinTick, "lastLovinTick", LookMode.Value, LookMode.Value);
            //Post load operations
            if (Scribe.mode == LoadSaveMode.PostLoadInit)
            {
                //Fix null memories
                lastRomanceInteractionTick ??= new();
                rainCheckMemory ??= new();
                rejectedCount ??= new();
                lastLovinTick ??= new();
                if (Rimpsyche.RelationshipModuleLoaded)
                {
                    compPsyche.BuildLoversCache(); //evaluate shouldTick
                    PruneRecordsOnLoad();
                }
            }
        }
    }
}
