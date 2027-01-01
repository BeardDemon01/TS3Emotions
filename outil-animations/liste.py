"""Les animations des Sims 4 jouees par chaque emotion : uniquement des noms, aucun contenu du jeu.

Un nom d'emotion peut finir par _F (femmes) ou _M (hommes). Le second mot est l'intonation choisie pour les voix qui en ont plusieurs.
Le mod lit jusqu'a 9 animations par ligne, numerotees dans cet ordre."""
ANIMATIONS = {
    'Happy': [
        ('a_react_happy_chuckle_x', '_ehi'),
        ('a_react_happy_high_giddy_x', '_ehi'),
        ('a_react_happy_sighPerky_x', ''),
    ],
    'Confident': [
        ('a_react_confident_superhero_x', ''),
        ('a_react_confident_high_armCross_x', ''),
        ('a_react_confident_high_fistPump_x', ''),
    ],
    'Energized': [
        ('a_react_cheer_fistPump_x', '_ehi'),
        ('a_react_happy_high_heelClick_x', '_ehi'),
        ('a_react_excited_lookAround_x', '_happy'),
    ],
    'Flirty_F': [
        ('a_react_flirty_f_shySmile_x', '_elo'),
        ('a_react_flirty_f_mildFanSelf_x', '_elo'),
    ],
    'Flirty_M': [
        ('a_react_flirty_m_cockHeadAndSway_x', '_elo'),
        ('a_react_flirty_m_strokeHair_x', ''),
    ],
    'Focused': [
        ('a_react_inspired_handOnChin_x', '_neutral'),
        ('a_react_inspired_handOnTemples_x', ''),
    ],
    'Inspired': [
        ('a_react_eurekaMoment_x', ''),
        ('a_react_creativity_x', '_happy'),
    ],
    'Playful': [
        ('a_react_laugh_snicker_x', '_ehi'),
        ('a_react_mildLaugh3_x', '_ehi'),
        ('a_react_mildLaugh5_x', '_ehi'),
    ],
    'Angry': [
        ('a_react_angry_high_fistShake_x', ''),
        ('a_react_angry_failure_tantrum_x', ''),
        ('a_react_angry_yellAt_x', ''),
    ],
    'Bored': [
        ('a_react_bored_yawn_x', '_elo'),
        ('a_react_bored_slump_x', '_elo'),
        ('a_react_bored_lookUp_x', '_elo'),
    ],
    'Dazed': [
        ('a_idle_injuryFatigue_major_dizzy_x', ''),
    ],
    'Embarrassed': [
        ('a_react_embarrassed_high_facePalm_x', ''),
        ('a_react_embarrassed_nervousLaugh_x', '_elo'),
        ('a_react_embarrassed_turnAway_x', '_elo'),
    ],
    'Sad': [
        ('a_react_sad_wipeTear_x', ''),
        ('a_react_sad_high_sobbing_x', ''),
        ('a_react_sad_high_weeping_x', ''),
    ],
    'Scared': [
        ('a_react_scared_worried_x', ''),
        ('a_react_scared_recoil_x', ''),
    ],
    'Tense': [
        ('a_react_angry_massageTemples_x', ''),
        ('a_react_angry_massageNeck_x', ''),
    ],
    'Uncomfortable': [
        ('a_react_uncomfortable_high_squirm_x', ''),
        ('a_react_uncomfortable_stretchGrimace_x', ''),
    ],
    'Desire_F': [
        ('a_react_romantic_fanSelf_x', '_ehi'),
    ],
    'Desire_M': [
        ('a_react_swoon_fanSelf_male_x', '_ehi'),
    ],
    'InLove_F': [
        ('a_react_romantic_swoon_x', ''),
        ('a_react_flirty_f_hand2Heart_x', '_ehi'),
    ],
    'InLove_M': [
        ('a_react_swoon_weakKnees_male_x', '_ehi'),
    ],
    'Jealous': [
        ('a_react_angry_jealous_x', ''),
    ],
    'Fulfilled': [
        ('a_react_happy_sighMellow_x', '_happy'),
        ('a_react_happy_daydream_x', ''),
    ],
}
