using System;
using System.Collections.Generic;
using Sims3.Gameplay.ActorSystems;
using Sims3.Gameplay.Socializing;
using Sims3.Gameplay.Utilities;
using Sims3.SimIFace;
using Sims3.SimIFace.CAS;

namespace EmotionsTS3
{
    // Le moodlet affiche dans le panneau. Il vaut 0 : il ne modifie pas l'humeur du jeu.
    public class EmotionBuff : Buff
    {
        private const ulong kBaseGuid = 0x7E3A51C0D4F20000;

        public EmotionBuff(BuffData info) : base(info) { }

        // Une emotion ajoutee par un autre mod utilise le moodlet de son modele, avec son propre texte et sa propre icone :
        // la sauvegarde ne contient donc jamais de moodlet inconnu si l'autre mod est retire.
        public static BuffNames GuidOf(Emotion e) { return (BuffNames)(kBaseGuid + (ulong)(int)Emotions.Base(e)); }

        public static bool IsOurs(ulong guid)
        {
            return guid > kBaseGuid && guid < kBaseGuid + EmotionResolver.Count;
        }

        public static void Register()
        {
            Dictionary<ulong, BuffInstance> all = GenericManager<BuffNames, BuffInstance, BuffInstance>.sDictionary;
            if (all == null) return;

            for (int i = 1; i < EmotionResolver.Count; i++)
            {
                Emotion e = (Emotion)i;
                BuffNames guid = GuidOf(e);
                if (all.ContainsKey((ulong)guid)) continue;

                BuffData data = new BuffData();
                data.mBuffGuid = guid;
                data.mBuffName = "EmotionsTS3" + e;
                data.mDescription = "";
                data.mHelpText = "";
                data.mBuffCategory = BuffCategory.Mental;
                data.mAxisEffected = MoodAxis.None;
                data.mPolarityOverride = Polarity.NoOverride;
                data.mEffectValue = 0;
                data.mTimeoutSimMinutes = kNoBuffTimeout;
                data.mSolveCommodity = Sims3.Gameplay.Autonomy.CommodityKind.None;
                data.mSolveTime = kNoBuffMotiveFailure;
                data.mProductVersion = ProductVersion.BaseGame;
                data.mAvailabilityFlags = (CASAGSAvailabilityFlags)127;
                data.mJazzStateSuffix = data.mBuffName;
                data.mTopic = "";
                data.mFacialIdles = new string[0];
                // Le jeu parcourt ces listes sans tester null : elles doivent exister, meme vides.
                data.mIncreasedEffectivenessList = new List<SocialManager.SocialEffectiveness>();
                data.mReducedEffectivenessList = new List<SocialManager.SocialEffectiveness>();
                data.mNeededTraitList = new List<TraitNames>();
                data.mThumbString = EmotionStyle.Icon(e, 1);
                data.mThumbKey = EmotionStyle.IconKey(e, 1);

                all.Add((ulong)guid, new EmotionBuff(data).CreateBuffInstance());
                BuffManager.sBuffEnumValues.AddNewEnumValue(data.mBuffName, guid);
            }
        }

        public override BuffInstance CreateBuffInstance()
        {
            return new EmotionBuffInstance(this, BuffGuid, EffectValue, TimeoutSimMinutes);
        }
    }

    public class EmotionBuffInstance : BuffInstance
    {
        public string mTitle = "";
        public string mDetail = "";

        public EmotionBuffInstance() { }
        public EmotionBuffInstance(Buff buff, BuffNames guid, int value, float timeout)
            : base(buff, guid, value, timeout) { SetKeys(); }

        // L'infobulle du jeu traduit mBuffName et mDescription comme des cles, en leur passant ces parametres.
        // Nos deux cles (tools/make_package.py) contiennent seulement {1.String} et {2.String}.
        public const string kNameKey = "Gameplay/Excel/buffs/BuffList:EmotionsTS3Name";
        public const string kTextKey = "Gameplay/Excel/buffs/BuffList:EmotionsTS3Text";

        public override string BuffName { get { return mTitle; } }
        public override string Description { get { return mDetail; } }
        public override string BuffNameParameter3 { get { return mTitle; } }
        public override object DescriptionParameter3 { get { return mDetail; } }
        public override string InstanceDescription { get { return kTextKey; } }

        public void SetKeys() { mBuffName = kNameKey; mDescription = kTextKey; }

        // Au chargement, remettre les cles sans attendre le prochain calcul.
        public override bool OnLoadFixup(Sims3.Gameplay.Actors.Sim actor)
        {
            SetKeys();
            return base.OnLoadFixup(actor);
        }

        public override BuffInstance Clone()
        {
            return new EmotionBuffInstance(mBuff, mBuffGuid, mEffectValue, mTimeoutCount);
        }
    }
}
