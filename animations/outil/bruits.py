"""Les sons du jeu de base joues pendant chaque geste : (instant en secondes, son). Le A final : voix d'adulte."""
from choregraphies import POP
SONS = {
 1: [(1.7, 'vo_fire_panic_lpaA'), (2.3, 'foot_step'), (3.2, 'foot_step'), (4.75, 'vo_react_sigh_standA')], # un seul cri, aussi long que le geste (2,3 s)
 2: [(.8, 'hwork_write_table'), (2.4, 'hwork_write_table'), (1.2, 'vo_idle_grumpy_mutteraA'), (4.7, 'npaper_clip_coupon'), (5.4, 'npaper_clip_coupon'), (6.3, 'mail_carrier_throw'), (6.5, 'vo_react_sigh_standA')],
 3: [(.5, 'food_eat_fork_neat_in'), (1.7, 'vo_food_eat_neat_forkA'), (2.9, 'food_eat_fork_neat_in'), (5.3, 'food_eat_fork_neat_in'), (6.5, 'vo_react_yum_standA')],
 4: [(1.2, 'vo_trait_dreamerA'), (4.5, 'vo_react_sigh_standA')],
 5: [(.9, 'vo_mirror_play_facesA'), (5.5, 'vo_idle_laughA')],
 6: [(.6, 'vo_idle_partyanimalA'), (4.5, 'hand_clap'), (5.5, 'hand_clap'), (6.5, 'vo_react_cheerA')],
 7: [(.5, 'vo_idle_neu_awkaA'), (2.9, 'vo_comp_type_ahaA'), (4.3, 'book_open'), (5.0, 'hwork_write_table')],
 8: [(.7, 'vo_phone_talk_chat_excA'), (3.2, 'vo_phone_talk_chat_hiA'), (6.6, 'vo_trait_exciteA')],
 9: [(.7, 'vo_react_shrugA'), (2.4, 'head_hit_hand'), (2.6, 'vo_react_whymeA'), (5.3, 'vo_mirror_play_pointA'), (7.1, 'vo_idle_neu_chuckleA')],
 10: [(.9, 'vo_idle_carryA'), (4.4, 'vo_react_awkwardA'), (7.0, 'vo_idle_carrycA')],
 11: [(.9, 'washerknob_oper'), (2.0, 'washerknob_oper'), (5.3, 'vo_react_startled_sitA'), (6.5, 'vo_react_sigh_standA')],
 12: [(.4, 'vo_trait_cowardA'), (2.7, 'vo_phone_talk_chat_medA'), (5.2, 'vo_idle_neu_biglaughA')],
 13: [(5.6, 'vo_idle_rockoutaA'), (7.9, 'vo_idle_neu_chuckleA')],
 14: [(1.2, 'book_open'), (1.8, 'hwork_write_table'), (2.8, 'vo_comp_type_chinrubA'), (4.3, 'hwork_write_table'), (6.1, 'vo_trait_dreamerA')],
 15: [(.8, 'vo_phone_talk_chataA'), (3.2, 'vo_phone_talk_chat_excA'), (6.8, 'vo_react_cheerbA')],
 16: [(.7, 'vo_phone_talk_chatbA'), (3.3, 'trait_material_coin_tossa'), (4.65, 'hand_slap'), (6.9, 'vo_react_pump_fistA')],
 17: [(1.2, 'vo_trait_athleticA'), (4.3, 'vo_trait_athleticbA'), (7.3, 'vo_react_cheercA')] + [(t, 'foot_step') for t in (1.3, 1.8, 2.35, 3.9, 4.4)],
 18: [(.9, 'vo_trait_excitableA'), (6.0, 'vo_react_cheerA'), (7.2, 'vo_toilet_whewA')] + [(1.47 + .48 * i, 'foot_jump') for i in range(9)],
 19: [(1.1, 'book_open'), (1.65, 'hwork_write_table'), (3.6, 'vo_idle_neu_nodA'), (4.0, 'hwork_write_table')],
 20: [(.8, 'vo_comp_type_chinrubA'), (4.0, 'vo_trait_geniusaA'), (7.0, 'vo_chess_reactaA'), (8.2, 'vo_chess_winA')],
 21: [(.5, 'vo_react_boredA'), (5.3, 'vo_react_shrugA'), (6.6, 'vo_react_sigh_standA')],
 22: [(2.2, 'food_eat_fork_sloppy_in'), (2.7, 'vo_food_eat_sloppy_handA'), (4.0, 'vo_react_yum_standA')],
 23: [(1.0, 'drink_glass'), (3.9, 'vo_buff_coldshowerA'), (6.4, 'vo_toilet_whewA')],
 24: [(.7, 'vo_idle_neu_awkbA'), (5.6, 'vo_react_surpriseaA'), (7.3, 'vo_toilet_whewA')],
 25: [(t + .05, 'dominoes_fingers_rap') for t in POP] + [(3.0, 'vo_idle_neu_chuckleA'), (6.5, 'vo_react_sigh_standA')],
 26: [(1.0, 'vo_trait_neatA'), (4.5, 'vo_trait_neatbA'), (7.4, 'vo_idle_neu_nodA')] + [(t, 'toyblocks_block_put') for t in (1.6, 2.6, 3.6, 4.6, 5.6)],
 27: [(1.0, 'vo_trait_couchpotA'), (4.0, 'vo_react_boredbA'), (7.0, 'vo_react_sigh_standA')],
 28: [(.8, 'vo_idle_ins_uncomfaA'), (3.0, 'vo_trait_hotheadedA'), (6.3, 'vo_idle_grumpy_mutterbA')],
 29: [(.6, 'vo_mirror_primp_lpaA'), (4.0, 'vo_idle_am_pointA'), (6.0, 'vo_trait_flirtybA')],
 30: [(.4, 'vo_trait_dreamerA'), (2.7, 'book_open'), (3.4, 'hwork_write_table'), (5.5, 'vo_idle_am_chestA'), (7.0, 'vo_trait_virtuosoA')],
 31: [(.7, 'vo_idle_am_flirtaA'), (4.5, 'vo_idle_am_flirtbA'), (8.6, 'vo_idle_am_shyA')] + [(1.5 + 1.2 * i, 'foot_step') for i in range(6)],
 32: [(.6, 'sink_sbath_wash_dip'), (1.75, 'pool_splashee_neu'), (2.0, 'vo_buff_coldshowerA'), (3.05, 'pool_splashee_neu'), (6.5, 'vo_toilet_whewA')],
 33: [(.8, 'vo_react_paranoidA'), (5.5, 'vo_comp_type_ahaA'), (7.2, 'vo_comp_type_chinrubA')],
 34: [(.6, 'vo_react_hbrokenA'), (3.05, 'npaper_clip_coupon'), (3.3, 'vo_idle_ins_pissedA'), (3.95, 'npaper_clip_coupon'), (4.9, 'mail_carrier_throw'), (6.0, 'vo_react_sigh_standA')],
 35: [(.5, 'npaper_clip_coupon'), (1.85, 'dominoes_fingers_rap'), (5.25, 'dominoes_fingers_rap'), (2.4, 'vo_food_eat_neat_handA'), (6.2, 'vo_react_yum_standA')],
 60: [(.4, 'npaper_clip_coupon'), (1.4, 'npaper_clip_coupon'), (6.3, 'vo_react_sigh_standA')],
 36: [(.8, 'vo_phone_talk_chat_hiA'), (5.4, 'vo_trait_view_loveA'), (6.9, 'vo_idle_neu_chuckleA')],
 37: [(0.5, 'npaper_clip_coupon'), (3.0, 'hand_slap'), (3.6, 'hand_slap'), (5.3, 'vo_idle_neu_admireA'), (7.0, 'vo_react_pump_fistA')],
 38: [(1.1, 'vo_trait_dreamerA'), (4.1, 'hwork_write_table'), (7.3, 'vo_idle_am_chestA')],
 39: [(3.9, 'vo_trait_view_loveA'), (7.8, 'vo_react_sigh_standA')],
 40: [(0.7, 'food_cboard_spread_spread'), (1.9, 'food_cboard_spread_spread'), (5.0, 'food_eat_fork_sloppy_in'), (5.6, 'vo_food_eat_neat_handA'), (7.0, 'vo_react_yum_standA')],
 41: [(1.1, 'vo_idle_neu_checkoutA'), (5.5, 'vo_idle_neu_admireA'), (8.2, 'vo_idle_laughA')],
 42: [(1.0, 'vo_fridge_choose_foodA'), (3.0, 'fridge_get'), (6.1, 'vo_react_smellsbadA'), (8.5, 'vo_comp_type_ahaA')],
 43: [(0.8, 'vo_react_cheerA'), (2.3, 'foot_step'), (2.8, 'foot_step'), (3.0, 'vo_idle_partyanimalA'), (3.3, 'foot_step'), (3.8, 'foot_step'), (4.4, 'foot_step'), (4.85, 'foot_step'), (5.3, 'foot_step'), (5.7, 'foot_step'), (5.9, 'vo_react_cheerbA'), (7.6, 'vo_idle_neu_chuckleA')],
 44: [(0.55, 'vo_react_startled_sitA'), (2.5, 'vo_toilet_whewA'), (4.8, 'vo_idle_neu_biglaughA'), (5.5, 'hand_slap'), (6.15, 'hand_slap')],
 45: [(0.9, 'vo_phone_talk_chat_lowA'), (2.9, 'vo_react_awkwardA'), (4.2, 'vo_phone_talk_chat_medA'), (6.3, 'vo_react_whymeA'), (8.2, 'vo_react_sigh_standA')],
 46: [(0.9, 'vo_comp_type_chinrubA'), (2.6, 'vo_idle_bad_headshakeA'), (5.5, 'vo_react_sigh_standA'), (7.9, 'vo_idle_neu_nodA')],
 47: [(0.7, 'vo_phone_talk_chat_hiA'), (2.4, 'vo_phone_talk_chataA'), (5.3, 'vo_idle_neu_nodA'), (6.9, 'vo_idle_am_pointA'), (8.1, 'vo_idle_laughA')],
 48: [(0.7, 'vo_phone_talk_chat_hiA'), (3.6, 'vo_phone_talk_chat_excA'), (7.0, 'vo_idle_neu_chuckleA'), (8.85, 'hand_clap')],
}


# Le C final : voix d'enfant. Celles que le jeu n'a pas sont remplacees par une voix d'enfant proche.
CHILD = {'idle_partyanimal': 'react_exciteda', 'idle_neu_awka': 'idle_neu_awkb', 'react_shrug': 'idle_shrugnod', 'idle_carry': 'trait_vaina', 'idle_carryc': 'idle_neu_chuckle', 'idle_rockouta': 'react_cheer', 'trait_athletic': 'idle_pumped',
         'trait_athleticb': 'idle_ins_fists', 'trait_geniusa': 'trait_perfect', 'trait_couchpot': 'react_bored', 'idle_am_chest': 'trait_vaina', 'fridge_choose_food': 'idle_neu_checkout', 'idle_am_point': 'mirror_play_point'}


def child(s):
    return 'vo_%sC' % CHILD.get(s[3:-1], s[3:-1]) if s.startswith('vo_') else s
