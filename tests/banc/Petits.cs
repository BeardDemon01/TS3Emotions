// LittleBench : bebes et bambins avec les vraies classes du jeu, dans le monde minimal de Monde.cs.
using System; using System.Collections.Generic; using System.Reflection;
using Sims3.Gameplay.Actors; using Sims3.Gameplay.ActorSystems; using Sims3.Gameplay.ActorSystems.Children; using Sims3.Gameplay.CAS; using Sims3.Gameplay.Core; using Sims3.Gameplay.Interactions; using Sims3.SimIFace.CAS; using EmotionsTS3;
static class LittleBench {
  static Lot lot; static Sim mum, baby, tot;
  static SimState St(Sim s) { return Store.Get(s.SimDescription.SimDescriptionId); }
  static bool Is(Sim s, Emotion e) { return St(s).Emotion == (int)e && St(s).Level > 0 && s.BuffManager.HasElement(EmotionBuff.GuidOf(e)); }
  static bool Feels(Sim s, Emotion e) { return St(s).Feelings.Exists(f => f.Emotion == (int)e); }
  static string Say(Sim s) { return " (" + (Emotion)St(s).Emotion + " " + St(s).Level + ", " + St(s).Cause + ")"; }
  static void Begin() {
    Monde.New(); Little.Reset(); lot = Monde.NewLot(77); mum = Monde.NewSim(lot, CASAgeGenderFlags.Adult); baby = Monde.NewSim(lot, CASAgeGenderFlags.Baby); tot = Monde.NewSim(lot, CASAgeGenderFlags.Toddler); Monde.Parent(mum, baby); Monde.Parent(mum, tot);
    foreach (Sim s in Monde.Sims) { var home = Household.sHouseholdList[0]; s.SimDescription.mHousehold = home; if (!home.mMembers.mSimDescriptions.Contains(s.SimDescription)) home.mMembers.mSimDescriptions.Add(s.SimDescription); EmotionEngine.Update(s); }
  }
  static void Live(float hours, params Sim[] who) { for (float h = 0; h < hours; h += 0.25f) { Monde.Wait(0.25f); foreach (Sim s in who) EmotionEngine.Update(s); } }
  static BuffNames Need(Emotion e, int weight) { var n = Monde.Moodlet(500 + (int)e, -20, MoodAxis.Happy); var map = (Dictionary<ulong, MapEntry>)typeof(EmotionMap).GetField("sMap", BindingFlags.NonPublic | BindingFlags.Static).GetValue(null); map[(ulong)n] = new MapEntry { Emotion = e, Weight = weight }; return n; }
  static void Put(Sim s, BuffNames n) { s.BuffManager.mValues[(ulong)n] = BuffManager.BuffDictionary[(ulong)n]; }

  static int Main() {
    Monde.Open(); typeof(EmotionMap).GetField("sMap", BindingFlags.NonPublic | BindingFlags.Static).SetValue(null, new Dictionary<ulong, MapEntry>());
    EmotionsTS3.Main.kNpcReactions = false; EmotionsTS3.Main.kDreamChance = 0;

    Begin(); Monde.Ok(!EmotionEngine.CanFeel(baby) && !EmotionEngine.CanFeel(tot) && EmotionEngine.HasMood(baby) && EmotionEngine.HasMood(tot), "ils ont une emotion, mais rien de ce que le mod reserve aux plus grands");
    Monde.Ok(St(baby).Level == 0 && St(tot).Level == 0, "sans raison, rien");
    Little.Happened(tot, Care.Tickle, mum); Little.Happened(baby, Care.Snuggle, mum); Monde.Ok(Is(tot, Emotion.Playful) && Is(baby, Emotion.Happy), "chatouilles et calin" + Say(tot) + Say(baby));
    int n = St(baby).Feelings.Count; Little.Happened(baby, Care.Snuggle, mum); Monde.Ok(St(baby).Feelings.Count == n, "le meme calin ne se cumule pas");
    Live(8, tot, baby); Monde.Ok(St(tot).Level == 0 && St(baby).Level == 0 && !tot.BuffManager.HasElement(EmotionBuff.GuidOf(Emotion.Playful)), "cela passe, et le moodlet aussi");
    foreach (Emotion e in new[] { Emotion.Flirty, Emotion.InLove, Emotion.Jealous, Emotion.Craving }) Feelings.Add(St(tot), e, 9f, 2f, "x"); EmotionEngine.Update(tot); Monde.Ok(St(tot).Level == 0, "jamais de seduction" + Say(tot));

    Begin(); Pets.OnNoise(mum, 60); Monde.Ok(Is(baby, Emotion.Scared) && Is(tot, Emotion.Scared), "des cris dans la piece : peur" + Say(baby));
    Little.Happened(baby, Care.Rock, mum); Monde.Ok(Is(baby, Emotion.Happy), "berce : la peur s'en va" + Say(baby));
    Little.See(tot, null); var cry = Monde.Raw<TimedCry>(); cry.mCryingReasons = IdleManager.CryingReasons.Fell; Begin(); Little.See(tot, cry); Monde.Ok(Is(tot, Emotion.Sad), "une chute" + Say(tot));
    var play = Monde.Raw<PlayPeekAboo>(); var pair = Monde.Raw<Sims3.Gameplay.Autonomy.InteractionObjectPair>(); Monde.Set(pair, "mTarget", tot); play.InteractionObjectPair = pair; Little.See(mum, play); Monde.Ok(Is(tot, Emotion.Playful), "coucou cache" + Say(tot));

    Begin(); BuffNames hungry = Need(Emotion.Uncomfortable, 9); Put(baby, hungry); EmotionEngine.Update(baby); Monde.Ok(Is(baby, Emotion.Uncomfortable) && St(baby).Level == 2, "affame : deux niveaux au plus" + Say(baby));
    Little.Happened(baby, Care.Snuggle, mum); Monde.Ok(Is(baby, Emotion.Uncomfortable), "un calin ne remplace pas un biberon" + Say(baby));
    EmotionEngine.Update(mum); Monde.Ok(Is(mum, Emotion.Tense), "sa mere s'inquiete" + Say(mum));
    Live(2, baby); bool early = Feels(mum, Emotion.Guilty); St(baby).Shift(50); Monde.Ok(St(baby).DistressSince > 140, "voyage : l'heure suit"); St(baby).Shift(-50); Live(2, baby); Monde.Ok(!early && Feels(mum, Emotion.Guilty), "apres trois heures, elle s'en veut");
    Save.Read(Save.Write()); Monde.Ok(Save.Lost.Count == 0 && St(baby).DistressSince > 0, "enregistre puis relu");
    baby.BuffManager.mValues.Remove((ulong)hungry); Live(6, baby); Monde.Ok(St(baby).DistressSince == 0 && St(baby).Level == 0, "nourri : tout va bien" + Say(baby));

    Begin(); Put(tot, Need(Emotion.Angry, 4)); Put(baby, Need(Emotion.Angry, 4)); EmotionEngine.Update(tot); EmotionEngine.Update(baby); Monde.Ok(Is(tot, Emotion.Angry) && Is(baby, Emotion.Uncomfortable), "colere du bambin, malaise du bebe");
    Begin(); Little.Progress(tot); Monde.Ok(Is(tot, Emotion.Proud) && Feels(mum, Emotion.Proud), "premiers pas : fiers tous les deux" + Say(tot));
    EmotionEngine.Update(mum); string j = Little.Journal(tot, St(tot)); Monde.Ok(j.Contains("LittleEffect21"), "etat du bambin");
    EmotionsTS3.Main.kLittleOnes = false; EmotionEngine.Update(tot); Monde.Ok(St(tot).Level == 0 && !EmotionEngine.HasMood(tot) && !tot.BuffManager.HasElement(EmotionBuff.GuidOf(Emotion.Proud)) && !Little.Happened(tot, Care.Hug, mum), "reglage coupe : plus rien"); EmotionsTS3.Main.kLittleOnes = true;
    Begin(); Little.Happened(tot, Care.Hug, mum); Monde.Set(tot.SimDescription, "mSimFlags", CASAgeGenderFlags.Child | CASAgeGenderFlags.Human | CASAgeGenderFlags.Male); EmotionEngine.Update(tot); Monde.Ok(EmotionEngine.CanFeel(tot) && Is(tot, Emotion.Happy), "il grandit : son emotion continue");

    Console.WriteLine(Monde.Failed == 0 ? "Tout est bon" : Monde.Failed + " echec(s)"); return Monde.Failed == 0 ? 0 : 1;
  }
}
