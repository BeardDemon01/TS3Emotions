# Actions et activités liées aux émotions

*[English version](ACTIONS.en.md) · [Retour au README](../README.fr.md)*

Deux façons d'agir sur les émotions, ajoutées dans la 0.8.0. Une émotion ajoutée par un autre mod suit la ligne de son modèle. Les ados et les enfants n'ont jamais les cinq émotions d'adultes (Désir, Amour, Jalousie, Manque, Comblé).

## Actions réservées à une émotion
Clique sur ton propre Sim. Le menu porte le nom de l'émotion en cours, par exemple « Tristesse... ».

- Le menu n'apparaît pas si l'émotion est trop faible, ou si l'action a servi il y a moins de 12 heures.
- Sur un autre Sim, [ce que l'émotion permet de faire avec lui](#interactions-selon-lhumeur) est rangé dans les catégories du jeu.
- Un Sim qui n'a personne vers qui aller peut aussi la faire de lui-même.
- Réglage : `kEmotionActions`.

### Animations supplémentaires
Par défaut, le Sim joue un geste du jeu. Un autre mod peut ajouter ses propres animations, enfants compris : voir [MODDEURS.md](MODDEURS.md#ajouter-une-animation). Il joue alors, une fois sur deux, une de ces animations ou un geste du jeu, au hasard et sans rejouer aussitôt le même. Sans animation ajoutée, rien ne change.

L'outil des [animations des Sims 4](ANIMATIONS.md) utilise des noms réservés, reconnus sans fichier XML :
- Nom du clip : `a_EmotionsTS3_<Émotion>_<numéro>_x`, par exemple `a_EmotionsTS3_Sad_1_x`. Les numéros commencent à 1, se suivent, et vont jusqu'à 9.
- Pour un seul genre : `a_EmotionsTS3_Flirty_F_1_x` (femmes) ou `a_EmotionsTS3_Flirty_M_1_x` (hommes).
- L'émotion porte son nom anglais du code (`Happy`, `Sad`, `Angry`...). Ressource de type `0x6B20C4F3`, groupe 0, instance FNV64 du nom.
- Seuls les ados et les adultes jouent celles-là.

| Émotion | Action | Effet sur l'émotion |
|---|---|---|
| Joyeux | Savourer l'instant | La prolonge, libère un peu ce qui est refoulé |
| Confiant | Bomber le torse | La prolonge |
| Énergique | Se défouler sur place | La prolonge, donne de l'énergie à la pièce, libère ce qui est refoulé |
| Séducteur (jeunes adultes et plus) | Prendre la pose | Donne confiance |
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
| Fier | S'applaudir en silence | La prolonge |
| Nostalgique | Se repasser le film du passé | La prolonge |
| Curieux | Se demander pourquoi | Donne de l'inspiration |
| Soulagé | Souffler enfin | La prolonge, libère ce qui est refoulé |
| Coupable | Se promettre de faire mieux | L'apaise, libère un peu ce qui est refoulé |
| Seul | Se tenir compagnie | L'apaise |

### Activités en solo
Chaque émotion a aussi une ou deux activités, avec un effet propre et un petit risque. Le chiffre est le niveau minimum. Chacune sert une fois par jour (24 heures de jeu), et n'apparaît que si le Sim a ce qu'il faut autour de lui. Les Sims les font aussi d'eux-mêmes.

Les activités qui ont un clip dans [`animations/`](../animations/README.md) jouent leur propre animation, créée pour ce mod, avec des sons du jeu. Pour dix-sept d'entre elles, le Sim tient un vrai objet, lui aussi créé pour ce mod : lettre, photo, carnet, pot de glace, oreiller, papier bulle... L'objet disparaît à la fin. Le sandwich se prépare d'abord au plan de travail, avec la planche à découper et les gestes de cuisine du jeu. Les autres jouent des gestes du jeu. Les enfants ont leurs propres animations, avec des voix d'enfant et des objets à leur taille.

| Émotion | Activité | Il faut | Si tout va bien | Le risque |
|---|---|---|---|---|
| Joyeux (1) | Chanter à tue-tête | - | Enjoué | 25 % : Gêné |
| Joyeux (2) | Faire la liste de ses petits bonheurs | - | Joyeux | 10 % : Triste |
| Confiant (1) | Faire un discours de champion au miroir | un miroir | Énergique | si quelqu'un est là : Gêné |
| Confiant (2) | Parier contre soi-même | - | Confiant | 40 % : Tendu |
| Énergique (1) | Boxer contre un adversaire invisible | - | Confiant | si quelqu'un est là : Gêné |
| Énergique (2) | Tenter un record absurde | - | Enjoué | 35 % : Mal à l'aise |
| Séducteur (1) | Charmer son reflet | un miroir | Confiant | si quelqu'un est là : Gêné |
| Concentré (1) | Planifier sa journée à la minute | - | Confiant | 30 % : Tendu |
| Concentré (2) | Jouer aux échecs dans sa tête | - | Inspiré | 30 % : Étourdi |
| Inspiré (1) | Noter une idée en pleine nuit | la nuit | Concentré | 30 % : Étourdi |
| Inspiré (2) | Refaire le monde à voix haute | - | Confiant | 25 % : Tendu |
| Enjoué (1) | Faire des grimaces au miroir | un miroir | Joyeux | si quelqu'un est là : Gêné |
| Enjoué (2) | Danser comme si personne ne regardait | - | Énergique | si quelqu'un est là : Gêné |
| En colère (1) | Crier dans un oreiller | un lit libre, chez soi | apaise | 20 % : Étourdi |
| En colère (2) | Écrire une lettre qui ne partira jamais | - | apaise, mais [un proche peut la retrouver](#la-lettre-retrouvée) | 20 % : Triste |
| Ennuyé (1) | Compter les taches au plafond | - | apaise, Concentré | 30 % : Étourdi |
| Ennuyé (1) | Inventer un sandwich impossible | un plan de travail libre, chez soi (un frigo pour un enfant) | apaise, Inspiré | 35 % : Mal à l'aise |
| Étourdi (1) | Boire un grand verre d'eau glacée | un frigo, chez soi | apaise, Énergique | 25 % : Mal à l'aise |
| Étourdi (2) | Marcher sur une ligne imaginaire | - | apaise, Enjoué | 35 % : Gêné |
| Gêné (1) | Rejouer la scène devant le miroir | un miroir | apaise, Confiant | 30 % : Gêné |
| Gêné (2) | Faire comme si de rien n'était | - | apaise, Enjoué | 25 % : Tendu |
| Triste (1) | Manger de la glace à même le pot | un frigo, chez soi | apaise, Joyeux | 30 % : Mal à l'aise |
| Triste (1) | Écouter tomber la pluie | la pluie (extension Saisons) | apaise, Inspiré | 25 % : Triste |
| Effrayé (1) | Vérifier toutes les portes | une porte, chez soi | apaise, Confiant | 25 % : Effrayé |
| Effrayé (1) | Se raconter une histoire drôle | - | apaise, Enjoué | 30 % : Tendu |
| Tendu (1) | Éclater du papier bulle | - | apaise | 20 % : Ennuyé |
| Tendu (2) | Tout classer par couleur | - | apaise, Concentré | 25 % : En colère |
| Mal à l'aise (1) | S'étirer comme un chat | - | apaise, Joyeux | 20 % : Tendu |
| Mal à l'aise (2) | Râler contre ses chaussures | - | apaise, Enjoué | 20 % : En colère |
| Désir (1) | S'asperger le visage d'eau froide | - | apaise | 20 % : Mal à l'aise |
| Amour (1) | Écrire un poème d'amour | - | Inspiré | 30 % : Gêné |
| Amour (2) | Danser avec un partenaire imaginaire | - | Joyeux | si quelqu'un est là : Gêné |
| Jalousie (1) | Mener sa petite enquête | - | apaise | 40 % : Tendu |
| Jalousie (2) | Déchirer une vieille photo | - | apaise, Confiant | 30 % : Triste |
| Manque (1) | Se consoler avec du chocolat | un frigo, chez soi | apaise, Joyeux | 30 % : Mal à l'aise |
| Comblé (1) | Raconter son bonheur aux plantes | - | Joyeux | si quelqu'un est là : Gêné |
| Fier (1) | Accrocher ses exploits au frigo | un frigo, chez soi | Joyeux | 25 % : Gêné |
| Fier (2) | Imaginer sa biographie | - | Inspiré | 30 % : Étourdi |
| Nostalgique (1) | Fredonner une vieille chanson | - | Joyeux | 25 % : Triste |
| Nostalgique (1) | Refaire un goûter d'enfance | un frigo, chez soi | Joyeux | 30 % : Triste |
| Curieux (1) | Observer un insecte de très près | - | Concentré | 30 % : Effrayé |
| Curieux (1) | Élucider le mystère du fond du frigo | un frigo, chez soi | Enjoué | 35 % : Mal à l'aise |
| Soulagé (1) | Faire une petite danse de la victoire | - | Enjoué | si quelqu'un est là : Gêné |
| Soulagé (2) | Rire de sa propre frayeur | - | Confiant | 20 % : Tendu |
| Coupable (1) | Répéter ses excuses au miroir | un miroir | apaise, Confiant | 30 % : Tendu |
| Coupable (2) | Faire son examen de conscience | - | apaise, Concentré | 35 % : Triste |
| Seul (1) | Discuter avec son reflet | un miroir | apaise, Enjoué | si quelqu'un est là : Gêné |
| Seul (1) | S'inventer un compagnon de route | - | apaise, Joyeux | 30 % : Triste |

- Certaines changent aussi les besoins : la glace nourrit, danser amuse mais fatigue.
- Si ça tourne mal, l'émotion ne s'apaise qu'à moitié.
- « Mener sa petite enquête » calme la jalousie, ou la nourrit.
- Séducteur, Désir, Amour, Jalousie, Manque et Comblé : jeunes adultes et plus seulement.

### La lettre retrouvée
Un Sim en colère a écrit une lettre qui ne partira jamais. Elle s'adresse à celui à qui il en veut le plus, ou à personne. Même déchirée, un autre Sim de la maison, enfant ou plus âgé, peut en retrouver les morceaux.

- Il la trouve chez lui, quand il est libre et que l'auteur n'est pas dans la pièce, entre 3 heures et 3 jours après. Si la lettre a été relue au lieu d'apaiser l'auteur, elle se trouve plus facilement. Un auteur tête en l'air ou négligé la laisse traîner, un auteur soigné ou perfectionniste la cache mieux.
- Un Sim que tu joues te demande quoi faire (`kChoices`). Les autres suivent leur caractère et leur relation avec l'auteur.

| La lettre parle | Choix | Si l'auteur le prend bien | S'il le prend mal |
|---|---|---|---|
| de celui qui la trouve | En parler | les deux sont soulagés, l'auteur pardonne en partie, la relation monte | l'un est triste, l'autre gêné |
| de celui qui la trouve | Demander des comptes | l'auteur se sent coupable | une vraie dispute |
| de celui qui la trouve | Ne rien dire | triste, et il garde tout pour lui | - |
| d'un autre, ou de personne | Réconforter l'auteur | l'auteur est soulagé | l'auteur est gêné |
| d'un autre qu'il connaît | La donner au destinataire | l'auteur lui en veut, et le destinataire choisit à son tour | - |
| d'un autre, ou de personne | Garder le secret | un peu tendu | - |

- Pour parler, il attend d'être libre et sur le même terrain que l'autre, réveillé lui aussi. Au bout de 24 heures sans occasion, il garde tout pour lui.
- Ados et adultes jouent une animation créée pour ce mod : ils rapprochent les deux moitiés pour lire.
- Réglage : `kLetterChance`, 4 par défaut. C'est la chance, en pour cent, de la trouver à chaque moment libre (la moitié si la lettre a été déchirée tout de suite). 0 pour que personne ne la trouve.

### En plus, pour certains Sims
- **Ados seulement :** « Rêvasser à son béguin », « Écrire dans son journal » et « Écouter de la musique pour se calmer », selon l'émotion.
- **Jeunes adultes et plus seulement :** « S'accorder un moment d'intimité », pour un Sim en manque (ou en proie au désir) et sans partenaire. Il doit être chez lui, avec un lit libre dans une pièce vide. Il se glisse sous la couette pendant 40 minutes, avec l'effet et la voix du crac-crac du jeu, puis sort du lit. Le manque et la pression retombent, mais si quelqu'un entre, c'est la gêne (`kPrivateTime`).

## Fier, Nostalgique, Curieux, Soulagé, Coupable et Seul
Six émotions pour tous les âges. Le choix s'inspire du Mood Pack de Lumpinou (Sims 4). Aucun texte, image ou code n'en est repris.

| Émotion | D'où elle vient |
|---|---|
| Fier | Un diplôme, une promotion, le diplôme d'un proche, un niveau de compétence, une bonne journée de travail, une œuvre faite sous une émotion forte |
| Nostalgique | Un bon souvenir d'au moins dix jours qui revient, en y repensant, en rêve ou sur les lieux. Cinq jours suffisent pour un aîné. Les mauvais souvenirs et les histoires d'amour gardent leur émotion |
| Curieux | Une rumeur toute fraîche, une découverte, une conférence intrigante, une aventure |
| Soulagé | La cause d'une émotion pénible disparaît. Il faut avoir été au moins « Très effrayé », « Très tendu » ou « Très coupable », ou au niveau 3 de « Mal à l'aise ». Un chagrin ne soulage pas, sauf quand un [deuil](#deuil) arrive à la paix |
| Coupable | S'être disputé ou battu avec quelqu'un qu'on aime bien ou de son foyer, ou l'avoir trompé. Elle apparaît une fois la colère passée. Les Sims mesquins ou diaboliques n'en ont pas pour une dispute |
| Seul | Le manque de contact du jeu, ou être ignoré |

- « Demander pardon » n'apparaît qu'envers un Sim qui se souvient encore du tort. Des excuses acceptées, même celles du jeu, effacent la culpabilité envers ce Sim.
- Entre un parent et son enfant, les disputes ne donnent pas cette émotion : le lien a déjà sa propre [jauge de culpabilité](#parents-enfants-et-crise-dadolescence).

## Deuil
Quand quelqu'un meurt, chaque Sim qui tenait à lui fait son deuil à son rythme (`kGriefStages`, `kGriefLength`). Le deuil commence avec le moodlet du jeu (celui du deuil, ou du cœur brisé pour l'être aimé), puis continue quand ce moodlet est parti.

| Étape | Émotion | Pour un proche |
|---|---|---|
| Déni | Étourdi | 12 heures |
| Colère | En colère, avec de la tristesse dessous | 1 jour |
| Tristesse | Triste, de plus en plus légèrement après le premier jour | 3 jours |
| Paix | Soulagé, puis Nostalgique | 2 jours |

- **Lien :** deux fois plus court pour une connaissance ou un animal, un quart plus long et plus fort pour l'être aimé. Un proche est un parent de sang, ou une relation d'au moins 60.
- **Traits :** une tête brûlée reste en colère deux fois plus longtemps et un Sim bon deux fois moins, un lâche ou un solitaire reste plus longtemps dans le déni, un névrosé ou un hypersensible reste triste plus longtemps, un insouciant ou un courageux avance plus vite. Comptent aussi : mesquin, diabolique, grincheux, sens de l'humour, esprit de famille.
- **Âge :** les enfants et les ados avancent plus vite, les aînés plus lentement.
- **Ce qui aide :** se confier sur la perte ou se recueillir sur la tombe fait gagner 12 heures sur l'étape en cours, un câlin amical ou se faire remonter le moral 4 heures, au plus une fois toutes les 6 heures. Le réconfort du jeu fait gagner 12 heures, une fois par perte. La paix n'est jamais raccourcie.
- Si le disparu revient à la vie, ou en fantôme dans un foyer, le deuil s'arrête avec un soulagement.
- Un Sim déjà en deuil dans une ancienne sauvegarde continue par la tristesse, puis la paix.

Les règles exactes sont dans [`src/GriefCore.cs`](../src/GriefCore.cs) et [`src/Grief.cs`](../src/Grief.cs).

## Agir en groupe
Quand plusieurs Sims parlent ensemble, clique sur l'un d'eux, puis **Amical** (`kGroupActions`). Rien n'est gardé dans la sauvegarde.

- **S'asseoir en groupe** : chacun va sur un siège libre proche des autres, dans la même pièce, et la discussion continue jusqu'à deux heures.
- **Manger en groupe** : chacun prend une part des plats servis autour, puis s'assoit à la même table s'il y a la place. L'action est grisée sans plat servi.
- Pas assez de sièges : les autres restent debout à côté. Pas assez de parts : les autres s'assoient avec le groupe, sans assiette. Un message donne leurs noms.
- Un Sim endormi, en service ou pris par une urgence ne vient pas. Un Sim que tu ne diriges pas refuse aussi s'il est l'ennemi ou le rival de ton Sim, ou s'il est furieux.
- Si tu annules avant que ton Sim soit installé, ceux qui sont encore en chemin s'arrêtent aussi. Ensuite, annuler ne concerne que ce Sim.

## Interactions selon l'humeur
Clique sur un autre Sim (`kMoves`). L'idée vient des Sims 4 et du Mood Pack de Lumpinou. Aucun texte, image ou code n'en est repris.

Chaque interaction est rangée dans la catégorie du jeu qui lui va, avec un coin à la couleur de l'émotion :

| Catégorie du jeu | Ce qu'on y trouve |
|---|---|
| Méchant | La colère (Vider son sac, Râler contre tout, Provoquer) et les reproches de la jalousie (Demander des comptes, Faire une remarque amère) |
| Drôle | Ce qui fait rire : Déclencher un fou rire, Taquiner gentiment, Faire une blague douteuse, Raconter n'importe quoi, En rire ensemble |
| Romantique | Tout ce qui vient de Séducteur, Désir, Amour, Manque et Comblé |
| Amical | Tout le reste, y compris demander pardon et réconforter |

| Émotion de ton Sim | D'origine (niveau 2) | Dès le niveau 1 | Niveau 2 |
|---|---|---|---|
| Joyeux | Partager sa joie | Remercier d'être là | Raconter une bonne nouvelle |
| Confiant | Donner confiance | Raconter ses exploits | Encourager à se lancer |
| Énergique | Motiver | Lancer un défi | Communiquer son enthousiasme |
| Séducteur | Lancer un regard brûlant | Complimenter avec charme | Plaisanter avec un clin d'œil |
| Concentré | - | Débattre d'une idée | Donner un conseil avisé |
| Inspiré | Partager une idée folle | Demander un avis sur une idée | Improviser une histoire |
| Enjoué | Déclencher un fou rire | Taquiner gentiment | Faire une blague douteuse |
| En colère | Vider son sac | Râler contre tout | Provoquer |
| Ennuyé | - | Se plaindre de l'ennui | Réclamer les derniers potins |
| Étourdi | - | Raconter n'importe quoi | Demander ce qui se passe |
| Gêné | Avouer sa gêne | En rire ensemble | Changer de sujet |
| Triste | Pleurer sur son épaule | Parler de ce qui ne va pas | Demander un câlin |
| Effrayé | Se faire rassurer | Avouer ses inquiétudes | Demander de rester à ses côtés |
| Tendu | Confier son stress | Se plaindre de sa journée | Demander conseil |
| Mal à l'aise | - | Se plaindre de son inconfort | Demander un coup de main |
| Désir | Murmurer une envie coquine | Admirer son charme | Proposer un moment à deux |
| Amour | Déclarer sa flamme | Dire « je t'aime » | Rêver de l'avenir ensemble |
| Jalousie | Demander des comptes | Demander à se faire rassurer | Faire une remarque amère |
| Manque | Avouer son désir | Demander de la tendresse | Laisser deviner son envie |
| Comblé | Se blottir tendrement | Remercier tendrement | Partager un secret complice |
| Fier | Dire sa fierté | Partager le mérite | Montrer ce qu'on a accompli |
| Nostalgique | Raconter le bon vieux temps | Demander si Paul se souvient | Avouer ce qui manque d'avant |
| Curieux | Poser mille questions | Demander l'histoire de sa vie | Poser une question indiscrète |
| Soulagé | Tomber dans ses bras | Raconter comment ça s'est fini | Remercier de son soutien |
| Coupable | Avouer ce qui pèse | Demander si on lui en veut. Et aussi : Demander pardon à Paul | - |
| Seul | Demander un peu de compagnie | Demander de ses nouvelles | Proposer de passer du temps ensemble |

Si l'autre Sim va mal et que les deux se connaissent, une interaction apparaît dans la catégorie Amical :

| Émotion de l'autre | Interaction |
|---|---|
| En colère | Calmer Paul |
| Ennuyé | Distraire Paul |
| Étourdi | Aider Paul à reprendre ses esprits |
| Gêné | Mettre Paul à l'aise |
| Triste | Consoler Paul |
| Effrayé | Rassurer Paul |
| Tendu | Aider Paul à décompresser |
| Mal à l'aise | Prendre soin de Paul |
| Coupable | Alléger la conscience de Paul |
| Seul | Tenir compagnie à Paul |

- L'autre peut bien ou mal le prendre, selon votre relation, son humeur et son caractère. Un Sim en colère apprécie rarement une blague. Sa réaction change ses émotions, celles de ton Sim et la relation.
- La même interaction avec le même Sim revient au bout de 4 heures.
- Les interactions romantiques restent entre adultes, et respectent l'orientation et les liens de famille. Celles de la jalousie visent le partenaire.
- Les Sims le font aussi d'eux-mêmes, si le libre arbitre le permet.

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
| Nouvel âge | - | Parler de son nouvel âge |
| Diplôme | - | Raconter son diplôme |
| Promotion | - | Parler de sa promotion |
| Perte d'emploi | - | Se confier sur la perte de son emploi |
| Mariage, naissance ou diplôme d'un parent | Féliciter | En parler |
| Perte d'emploi d'un parent | Offrir son soutien | Dire son inquiétude |

- Une dispute, une bagarre ou une tromperie se raconte aussi à un autre Sim que le tien connaît un peu (relation d'au moins 10, ou même foyer). Il prend parti pour celui qu'il préfère. S'il croit ton Sim, son opinion de l'absent baisse et il peut répéter l'histoire. Au plus une fois toutes les 4 heures, trois fois par souvenir, et jamais deux fois au même Sim. Une rumeur s'arrête après quatre récits (`kRumors`).
- Les Sims lancent aussi ces conversations d'eux-mêmes, joués ou non, si le libre arbitre le permet : au plus une fois toutes les 10 heures par Sim (`kMemoryRecall`, 0 pour couper).
- Un proche est un Sim du même foyer ou une relation d'au moins 30.
- L'autre Sim peut mal réagir : l'amitié augmente les chances, la rancune réduit celles des excuses.
- Un même souvenir se rouvre au plus une fois par jour et trois fois en tout. Les bons souvenirs, tous les trois jours, sans autre limite.

## Rivalités et trêves
Réglages : `kFeuds`, et `kPeaceGiftCost` pour le prix du cadeau.

**Devenir rivaux.** Les disputes, bagarres et trahisons entre deux Sims s'additionnent, et s'effacent quand tout reste calme. Plusieurs piques de suite comptent pour une seule dispute. Deux bagarres, ou une dispute par jour pendant environ six jours, en font des rivaux, tant que leurs souvenirs gardent de la rancune. De bons amis (relation de 40 ou plus) passent l'éponge. Un parent et son enfant ou son ado ont [leur propre lien](#parents-enfants-et-crise-dadolescence), et un couple ne devient jamais rival.

**Être rivaux.** Dans la même pièce, les deux sont tendus, ou en colère s'ils sont soupe au lait, grincheux ou méchants. D'eux-mêmes, ils changent de pièce, se provoquent parfois, et ne se choisissent plus pour les gestes amicaux du mod. Les discussions amicales du jeu restent possibles. Clique sur la plaque du Sim pour voir ses rivaux.

**Faire la paix.** Clique sur le rival. Les gestes sont dans les catégories Amical et Méchant du jeu.

| Geste | Quand | S'il est accepté |
|---|---|---|
| Proposer une trêve | Rivaux | Trêve |
| Présenter de vraies excuses | Rivaux | Trêve, et les mauvais souvenirs s'effacent de moitié |
| Offrir un cadeau de paix (50 §) | Rivaux, à partir de jeune adulte | Trêve. Les meilleures chances des trois, mais l'argent est dépensé dans tous les cas |
| Enterrer la hache de guerre | Pendant une trêve | La rivalité finit tout de suite, et les deux sont soulagés |
| Provoquer | Rivaux, à partir d'ado | Défoule un peu, et met l'autre en colère |

- Une trêve met fin à la rivalité après trois jours sans dispute. Une seule dispute la rompt, et la suivante est plus dure à obtenir.
- Attendre quelques jours, des excuses ordinaires et la bonne humeur de l'autre aident. La colère et les rancunes fraîches compliquent tout.
- Après un geste, le même Sim attend 12 heures avant d'en tenter un autre envers ce rival.
- Les Sims gentils font parfois le premier pas d'eux-mêmes. Dans le reste de la ville, une rivalité peut s'éteindre après dix jours de calme. Dans ton foyer, il faut un geste.

Les règles exactes sont dans [`src/FeudCore.cs`](../src/FeudCore.cs).

## Interactions sur les attirances
Clique sur un autre Sim. Le menu « Attirances... » n'apparaît qu'entre jeunes adultes et plus, et seulement s'il y a quelque chose à dire (`kTasteTalks`).

| Interaction | Quand | Effet |
|---|---|---|
| Demander ce qui l'attire | Relation d'au moins 10, hors famille | Ses goûts sont connus, et s'affichent au survol |
| Avouer un faible (« les yeux verts »...) | L'autre a ce qui plaît à ton Sim | L'autre gagne en confiance |
| Avouer son attirance | Forte attirance, pas encore en couple | Partagée : amour des deux côtés. Sinon : un peu de gêne, sans perte de relation |
| Parler de son orientation | Tu as choisi une orientation, et relation d'au moins 20 ou même foyer | Toujours bien reçu ; ton Sim est soulagé et confiant |

- Les deux interactions du milieu respectent l'orientation des deux Sims.
- La drague ordinaire du jeu compte aussi : elle plaît davantage venant de quelqu'un qui a ce qui attire, et moins venant de quelqu'un qui a ce qui refroidit.

## Bébés et bambins
Réglage : `kLittleOnes`. Leurs émotions s'affichent comme celles des autres (plaque, halo, survol), ne dépassent pas le niveau 2 et passent plus vite.

- **Un bébé** en a quatre : joyeux, triste, effrayé, mal à l'aise.
- **Un bambin** en a dix : les mêmes, plus espiègle, curieux, fier, en colère, ennuyé et seul.

| Ce qui arrive | Ce qu'il ressent |
|---|---|
| Faim, fatigue, couche sale, solitude (les moodlets du jeu) | Mal à l'aise, triste ou seul |
| Câlin, fauteuil à bascule | Joyeux |
| Bambin : chatouilles, lancer en l'air, coucou caché | Espiègle |
| Bambin : bavardage, jouets | Curieux |
| Bambin : progrès pour marcher, parler, aller au pot | Fier, et ses parents aussi |
| Chute | Triste |
| Cris ou bagarre dans la pièce, grosse frayeur | Effrayé |
| Bonbon volé | En colère, ou mal à l'aise pour un bébé |
| Ambiance de la maison, humeur des gens autour | Il la partage un peu |

- Un moment avec un adulte efface le chagrin, la peur, la solitude et la colère. Il ne remplace pas un biberon, une couche propre ou une sieste.
- Un parent dans la même pièce partage sa joie ou s'inquiète pour lui. Après trois heures de détresse, ses parents présents et éveillés se sentent coupables.
- Ils n'ont ni menu, ni activité, ni animation propres à une émotion. Un biberon ou une couche changée ne comptent que par le besoin qu'ils règlent, car le jeu ne les signale pas.

## Parents, enfants et crise d'adolescence
L'idée vient du pack « Être parents » des Sims 4. Aucun texte, image ou code n'en est repris. Réglages : `kFamilyBonds` pour les liens, `kTeenCrisis` et `kCrisisChance` pour la crise.

Clique sur ton parent, ou sur ton enfant ou ado : le menu « En famille... » ne montre que ce qui a un sens à ce moment-là. Il existe aussi entre un enfant et le conjoint marié de son parent.

**Chacun garde sa propre version du lien.** L'enfant a de la confiance, de la rancœur et de la culpabilité envers chaque parent. Le parent a de la confiance, une blessure, de la culpabilité et de l'inquiétude. Ces jauges se mélangent : on peut aimer son parent et lui en vouloir, ou lui en vouloir et s'en vouloir aussi. Le sentiment s'ajoute à l'émotion quand les deux sont dans la même pièce. Un clic sur la plaque du Sim les montre.

| Le parent peut | L'enfant ou l'ado peut |
|---|---|
| Encourager, dire sa fierté | Se confier, remercier |
| Écouter sans juger, s'excuser | S'excuser, dire ce qui fait mal |
| Fixer une limite, punir | Demander de l'attention |
| Ado : laisser de l'espace, accorder plus de liberté, raconter sa jeunesse | Ado : répondre, mentir, demander plus de liberté |
| Faire la paix | Faire la paix, dire « je t'aime quand même » |

- L'humeur des deux compte. Un parent en colère écoute mal, un ado triste vit mal qu'on le laisse seul, et une règle passe mal en pleine révolte.
- Avec Générations, « Punir » applique aussi la punition du jeu. Les punitions et les pardons du jeu agissent sur les liens, comme les disputes, les devoirs faits ensemble et les couvre-feux manqués.
- Trois jours sans un bon moment ensemble, et l'enfant joué se sent délaissé.
- Les Sims font une partie de ces gestes d'eux-mêmes, selon leur caractère. Punir et accorder plus de liberté restent ton choix.

**La crise d'adolescence** dure environ huit jours si personne ne fait rien. Plus la confiance est basse et la rancœur haute, plus elle a de chances de commencer.

| Étape | Ce qui se passe | Ce qui aide |
|---|---|---|
| Ça couve | Tendu, ennuyé | Écouter : la crise peut encore être évitée |
| Révolte | Répond, ment, claque la porte, change vite d'humeur | Laisser de l'espace, écouter |
| Repli | Boude, rêve de partir | Laisser de l'espace |
| Prête à s'apaiser | Voudrait revenir, sans oser | Faire la paix |

Faire la paix met fin à la crise et renforce le lien. Si personne ne fait le premier pas, la crise passe, mais la confiance baisse. Une nouvelle crise attend au moins une semaine.

**À l'âge adulte**, la façon dont le Sim a été élevé (tendre, stricte, à l'écoute avec des limites, absente) laisse une trace légère et durable sur certaines émotions, et une ligne dans sa frise de vie.

### Le caractère, point par point
Réglage : `kGrowth`. Un bambin, un enfant ou un ado construit cinq valeurs, de -100 à +100.

**Le panneau du caractère** montre une jauge et une icône par valeur, et les traits déjà gagnés. Pour l'ouvrir :
- Clique sur le jeune Sim, puis « Voir le caractère ». Cela marche aussi pour un bambin.
- Ou clique sur la plaque d'émotion d'un adulte du foyer, et choisis le jeune Sim dans la liste.

La jauge part du bas : elle monte en vert à droite, en orange à gauche. Passe la souris dessus pour savoir ce qui la fait bouger. Au-delà du repère blanc (50), elle donne un trait :

| Valeur | Trait en bien | Trait en mal |
|---|---|---|
| Manières | Savoir-vivre | Sans filtre |
| Responsabilité | Sens du devoir | Tête en l'air |
| Empathie | Grand cœur | Cœur fermé |
| Maîtrise de soi | Tête froide | Sang chaud |
| Gestion des conflits | Esprit de paix | Tête de mule |

Ces traits sont ceux du mod. Ils ne prennent pas de place parmi les traits du jeu. Ceux qui tiennent jusqu'à l'âge adulte restent, et le panneau de l'adulte les montre encore.

| Valeur | Monte avec | Baisse avec | Ce qu'elle change |
|---|---|---|---|
| Manières | Remercier, ranger | Répondre, faire des farces | L'accueil fait à ce qu'il dit, la confiance en soi |
| Responsabilité | Devoirs, ménage, liberté bien vécue | Devoirs copiés, couvre-feu manqué, mensonge | La liberté s'obtient mieux, plus de concentration, moins d'ennui |
| Empathie | Se confier, s'excuser, faire la paix | Blesser, se battre | La culpabilité, et l'effet des émotions des autres |
| Maîtrise de soi | Prendre l'air, être écouté | Exploser, claquer la porte | Moins de colère et de tension, moins de crises |
| Gestion des conflits | Faire la paix, s'excuser | Se battre, bouder | Les discussions passent mieux, moins de tension, moins de crises |

- Un bambin progresse aussi en apprenant à marcher, à parler et à aller au pot, et avec les câlins, chatouilles et bavardages.
- Plus une valeur est loin de zéro, plus elle avance lentement. Elle peut toujours redescendre.
- À l'âge adulte, seules les valeurs à 50 ou plus (en bien ou en mal) continuent d'agir. La plus marquée, à partir de 65, peut devenir un trait du jeu : tu acceptes ou non (`kEvolution`).

### Les questions au parent
Réglage : `kQuestionDays`, 2 par défaut : une question tous les deux jours environ pour tout le foyer, 0 pour les couper. Entre 7 h et 22 h, un enfant ou un ado du foyer joué vient demander quelque chose à son parent. Un ado peut appeler si aucun parent n'est là. Un bambin ne demande pas encore : c'est la situation qui pose la question (caprice, partage, mur colorié, coucher...).

- Il y a 26 situations, avec trois réponses chacune. Chaque réponse change des points, le lien et l'émotion, et compte dans la façon dont le parent élève.
- Une réponse n'est pas bonne ou mauvaise en soi : dire oui rend heureux, mais n'apprend pas toujours quelque chose.
- Selon la confiance, l'humeur de chacun et le ton choisi, une réponse peut être mal reçue. Elle apprend alors moitié moins, et froisse un peu.
- Certaines questions viennent d'un moment précis : en pleine révolte, pendant le repli, ou quand le parent va mal.

Il n'y a ni romance ni violence physique dans ces interactions. Les règles exactes sont dans [`src/FamilyCore.cs`](../src/FamilyCore.cs) et [`src/GrowthCore.cs`](../src/GrowthCore.cs).

## Chiens et chats
Réglage : `kPets`. Demande Animaux & Cie ; sans cette extension, rien ne change. Les chiens et chats adultes réagissent d'eux-mêmes, avec les gestes du jeu. Il n'y a rien à cliquer.

- **Consoler** : quand un Sim est triste, seul ou effrayé au niveau 2 ou plus, un chien ou un chat libre sur le même terrain peut venir le voir, si leur relation est d'au moins 20. L'émotion s'apaise, et les deux se rapprochent un peu. Un ado ou un adulte inoccupé parle à l'animal ; sinon, l'animal reste près de lui un moment. Au plus une fois toutes les 4 heures par Sim et par animal.
- **Se cacher** : quand un Sim se dispute, se bat ou craque, les animaux de la pièce peuvent filer sous le lit ou le canapé le plus proche. S'il n'y en a pas, ou si l'animal est dehors, il sursaute et s'enfuit. Au plus une fois toutes les 3 heures par animal.
- **Caractère** : un animal amical, loyal ou doux console plus souvent ; un animal indépendant, méchant ou tête en l'air, moins. Un animal craintif, timide ou nerveux prend peur plus facilement. Un animal agressif ou courageux, moins, et il gronde ou crache au lieu de se cacher.
- Un animal occupé à ce que tu lui as demandé n'est jamais interrompu. Si le libre arbitre des animaux est coupé, ils ne viennent pas consoler et ne se cachent pas ; ils peuvent encore sursauter.

Les règles exactes sont dans [`src/PetCore.cs`](../src/PetCore.cs).

## Activités qui agissent sur l'émotion
Une activité apaise d'abord l'émotion en cours, si elle le peut. Sinon, elle donne la sienne. Tant que la cause de l'émotion est là, apaiser ne fait perdre qu'un niveau.

- Quand une durée minimum est indiquée, une séance plus courte ne fait rien.
- Une même activité agit au plus une fois toutes les 6 heures.
- Réglage : `kActionEffects`.

| Activité | Minimum | Apaise | Sinon, donne |
|---|---|---|---|
| Faire du sport | 30 min | En colère, Tendu, Jalousie, Manque | Énergique |
| Méditer | 30 min | En colère, Tendu, Effrayé, Triste, Jalousie, Étourdi, Coupable | Concentré |
| Nager | 20 min | Tendu, En colère, Ennuyé | Énergique |
| Danser | 20 min | Triste, Ennuyé, Tendu | Enjoué |
| Danser un slow | - | Triste, Tendu, Seul | Joyeux |
| Bain ou douche | 8 min | Mal à l'aise, Étourdi, Tendu, Désir | - |
| Lire | - | Ennuyé, Tendu | Concentré |
| Peindre | 45 min | Triste, Ennuyé | Inspiré |
| Jouer d'un instrument | 30 min | Triste, En colère, Ennuyé, Manque | Inspiré |
| Jardiner | - | Tendu, En colère, Triste, Coupable | Joyeux |
| Pêcher | 45 min | Tendu, En colère, Effrayé | Concentré |
| Gagner une partie | - | Gêné, Ennuyé | Confiant |
| Perdre une partie | - | - | Tendu |
| Brûler un plat | - | - | Gêné |
| Réparer un objet | - | Ennuyé | Confiant |
| Jeux vidéo ou ordinateur | 45 min | Ennuyé, Triste | Enjoué |
| Regarder la télé | 60 min | Ennuyé, Tendu | - |
| Observer les étoiles | - | Tendu, Effrayé, Ennuyé | Inspiré |
| Nettoyer | - | En colère, Tendu, Coupable | - |
| Gagner un niveau de compétence | - | Ennuyé, Gêné | Fier |
| Explorer ou découvrir : pierre, métal, insecte ou coquillage ramassé, étoile, tombeau, grotte... | - | Ennuyé | Curieux |
| Répéter un discours | - | Gêné, Effrayé | Confiant |
| Jouer avec un jouet | 20 min | Ennuyé, Triste, Effrayé | Enjoué |
| Se recueillir | - | Triste | - |
| Recevoir un câlin amical | - | Triste, Effrayé, Tendu, Gêné, Coupable, Seul | Joyeux |
| Se faire remonter le moral | - | Triste, Tendu, Ennuyé, Effrayé, Coupable, Seul | Joyeux |
| Recevoir un compliment | - | Gêné | Confiant |
| Entendre une blague | - | Ennuyé, Tendu, Seul | Enjoué |

Les dosages et durées exacts sont dans [`src/ActionCore.cs`](../src/ActionCore.cs). Pour les changer, voir la [documentation pour développeurs](DEVELOPPEURS.md).
