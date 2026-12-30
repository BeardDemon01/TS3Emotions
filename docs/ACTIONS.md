# Actions et activités liées aux émotions

*[English version](ACTIONS.en.md) · [Retour au README](../README.fr.md)*

Deux façons d'agir sur les émotions, ajoutées dans la 0.8.0. Une émotion ajoutée par un autre mod suit la ligne de son modèle. Les ados et les enfants n'ont jamais les cinq émotions d'adultes (Désir, Amour, Jalousie, Manque, Comblé).

## Actions réservées à une émotion
Clique sur ton propre Sim. Le menu porte le nom de l'émotion en cours, par exemple « Tristesse... ».

- Le menu n'apparaît pas si l'émotion est trop faible, ou si l'action a servi il y a moins de 12 heures.
- Sur un autre Sim, à partir du niveau 2, le même menu propose ce que l'émotion permet de faire avec lui (`kMoves`).
- Un Sim qui n'a personne vers qui aller peut aussi la faire de lui-même.
- Réglage : `kEmotionActions`.

| Émotion | Action | Effet sur l'émotion |
|---|---|---|
| Joyeux | Savourer l'instant | La prolonge, libère un peu ce qui est refoulé |
| Confiant | Bomber le torse | La prolonge |
| Énergique | Se défouler sur place | La prolonge, donne de l'énergie à la pièce, libère ce qui est refoulé |
| Séducteur | Prendre la pose | Donne confiance |
| Concentré | Se concentrer à fond | La prolonge |
| Inspiré | Creuser une idée | La prolonge |
| Enjoué | Faire le pitre | La prolonge, égaie la pièce |
| En colère (niveau 2 ou 3) | Hurler un bon coup | L'apaise et libère beaucoup de ce qui est refoulé, mais tend la pièce et abîme l'ambiance du foyer |
| Ennuyé | Rêvasser | L'apaise et donne de l'inspiration |
| Étourdi | Reprendre ses esprits | L'apaise |
| Gêné | Rire de soi-même | L'apaise et rend enjoué |
| Triste (niveau 2 ou 3) | Pleurer un bon coup | L'apaise et libère beaucoup de ce qui est refoulé |
| Effrayé | Se donner du courage | L'apaise et donne confiance |
| Tendu | Respirer profondément | L'apaise, libère ce qui est refoulé |
| Mal à l'aise | Se détendre un peu | L'apaise |
| Désir | Calmer ses ardeurs | L'apaise, mais refoule un peu |
| Amour | Soupirer d'amour | La prolonge |
| Jalousie | Se faire une raison | L'apaise et calme le doute, mais refoule un peu |
| Manque | Penser à autre chose | L'apaise, mais refoule un peu |
| Comblé | Se prélasser | La prolonge et réchauffe l'ambiance du foyer |

## Interactions liées aux souvenirs
Clique sur un autre Sim. Le menu « Souvenirs... » n'apparaît que si ton Sim a un souvenir à partager avec lui, et montre trois interactions au plus, les plus graves d'abord (`kMemoryTalks`, 0 pour les couper).

| Souvenir | Avec le Sim concerné | Avec un proche |
|---|---|---|
| Deuil | - | Se confier sur la perte |
| Tromperie | Reprocher sa trahison | Se confier sur la trahison |
| Mariage | Se rappeler le mariage | - |
| Naissance | - | Se rappeler la naissance |
| Bagarre | S'excuser pour la bagarre | - |
| Première nuit (adultes) | Reparler de la première nuit | - |
| Premier baiser | Reparler du premier baiser | - |
| Craquage | S'excuser d'avoir craqué | - |
| Rancune de famille | Défendre sa famille | - |
| Changement de caractère | - | Raconter ce qui a changé en soi |
| Œuvre marquante | - | Parler de son œuvre |
| Émotion très forte | - | Raconter un moment fort |
| Dispute subie | S'expliquer sur la dispute | - |
| Dispute provoquée | S'excuser pour la dispute | - |

- Une dispute, une bagarre ou une tromperie se raconte aussi à un autre Sim que le tien connaît un peu (relation d'au moins 10, ou même foyer). Il prend parti pour celui qu'il préfère. S'il croit ton Sim, son opinion de l'absent baisse et il peut répéter l'histoire. Au plus une fois toutes les 4 heures, trois fois par souvenir, et jamais deux fois au même Sim. Une rumeur s'arrête après quatre récits (`kRumors`).
- Un proche est un Sim du même foyer ou une relation d'au moins 30.
- L'autre Sim peut mal réagir : l'amitié augmente les chances, la rancune réduit celles des excuses.
- Un même souvenir se rouvre au plus une fois par jour et trois fois en tout. Les bons souvenirs, tous les trois jours, sans autre limite.

## Activités qui agissent sur l'émotion
Une activité apaise d'abord l'émotion en cours, si elle le peut. Sinon, elle donne la sienne.

- Quand une durée minimum est indiquée, une séance plus courte ne fait rien.
- Une même activité agit au plus une fois toutes les 6 heures.
- Réglage : `kActionEffects`.

| Activité | Minimum | Apaise | Sinon, donne |
|---|---|---|---|
| Faire du sport | 30 min | En colère, Tendu, Jalousie, Manque | Énergique |
| Méditer | 30 min | En colère, Tendu, Effrayé, Triste, Jalousie, Étourdi | Concentré |
| Nager | 20 min | Tendu, En colère, Ennuyé | Énergique |
| Danser | 20 min | Triste, Ennuyé, Tendu | Enjoué |
| Danser un slow | - | Triste, Tendu | Joyeux |
| Bain ou douche | 8 min | Mal à l'aise, Étourdi, Tendu, Désir | - |
| Lire | 45 min | Ennuyé, Tendu | Concentré |
| Peindre | 45 min | Triste, Ennuyé | Inspiré |
| Jouer d'un instrument | 30 min | Triste, En colère, Ennuyé, Manque | Inspiré |
| Jardiner | - | Tendu, En colère, Triste | Joyeux |
| Pêcher | 45 min | Tendu, En colère, Effrayé | Concentré |
| Gagner une partie | - | Gêné, Ennuyé | Confiant |
| Perdre une partie | - | - | Tendu |
| Brûler un plat | - | - | Gêné |
| Réparer un objet | - | Ennuyé | Confiant |
| Jeux vidéo ou ordinateur | 45 min | Ennuyé, Triste | Enjoué |
| Regarder la télé | 60 min | Ennuyé, Tendu | - |
| Observer les étoiles | - | Tendu, Effrayé, Ennuyé | Inspiré |
| Nettoyer | - | En colère, Tendu | - |
| Gagner un niveau de compétence | - | Ennuyé, Gêné | Confiant |
| Répéter un discours | - | Gêné, Effrayé | Confiant |
| Jouer avec un jouet | 20 min | Ennuyé, Triste, Effrayé | Enjoué |
| Se recueillir | - | Triste | - |
| Recevoir un câlin amical | - | Triste, Effrayé, Tendu, Gêné | Joyeux |
| Se faire remonter le moral | - | Triste, Tendu, Ennuyé, Effrayé | Joyeux |
| Recevoir un compliment | - | Gêné | Confiant |
| Entendre une blague | - | Ennuyé, Tendu | Enjoué |

Les dosages et durées exacts sont dans [`src/ActionCore.cs`](../src/ActionCore.cs). Pour les changer, voir la [documentation pour développeurs](DEVELOPPEURS.md).
