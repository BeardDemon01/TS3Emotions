using System.Reflection;
using Sims3.SimIFace;

[assembly: AssemblyTitle("EmotionsTS3")]
// Toujours 0.0.0.0 : le Mono du jeu exige sinon la meme version dans les mods compiles avec cette DLL, et plante
// au demarrage. Le numero de version du mod est dans Log.cs.
[assembly: AssemblyVersion("0.0.0.0")]
[assembly: Tunable]            // sans cela le jeu ne charge pas le script
[assembly: PersistableStatic]  // autorise la sauvegarde des champs [PersistableStatic]
