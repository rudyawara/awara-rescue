# Nürbur Rescue

![Nürbur Rescue, dépannage dans l’Eifel](ui/cover.jpg)

**[Télécharger le HUD Windows 64 bits · 1.5.1](https://github.com/rudyawara/awara-rescue/releases/download/v1.5.1/Nurbur-Rescue-1.5.1-HUD.zip)** · [Versions et empreintes](https://github.com/rudyawara/awara-rescue/releases) · [Signaler un problème](https://github.com/rudyawara/awara-rescue/issues)

Nürbur Rescue transforme le Free Roam de l’Eifel dans Assetto Corsa EVO en campagne de dépannage solo. Accepte un appel, trouve le client grâce au GPS et livre sa voiture le plus vite possible. Chaque choc réduit ton bénéfice. Ton patron, lui, a 94 répliques en réserve.

**Cette édition utilise un plateau virtuel.** Tu conduis une voiture du jeu. Le HUD simule le chargement, le transport et la livraison. Aucun véhicule 3D ni fichier du jeu n’est fourni. L’illustration de couverture représente l’univers de la campagne.

[Voir le lanceur](https://github.com/rudyawara/awara-rescue/blob/main/docs/lanceur.png) · [Voir la campagne et le GPS](https://github.com/rudyawara/awara-rescue/blob/main/docs/campagne.png) · Captures réalisées avec la télémétrie simulée.

## Démarrer sur Windows 64 bits

1. Installe Assetto Corsa EVO dans Steam et lance-le une fois. Le HUD utilise [Microsoft Edge WebView2 Runtime](https://developer.microsoft.com/microsoft-edge/webview2/), généralement déjà présent sur Windows.
2. Télécharge le ZIP **HUD** ci-dessus. Extrais tout son contenu dans un nouveau dossier et ouvre **Nurbur-Rescue.exe**. Garde les DLL, le dossier ui et jobs.json ensemble. Python, Node.js et le SDK sont inutiles pour jouer.
3. Clique sur **Lancer ACE** ou **Ouvrir le HUD** si le jeu tourne déjà. Sélectionne **Free Roam → Eifel → Solo** avec une voiture standard. Privilégie le mode fenêtre sans bordure et active les dégâts.

## Outils et diagnostic

- **Radio du patron** — règle le volume et utilise **Écouter** pour essayer les voix avant de lancer EVO.
- **Enregistrer le .txt** — exporte un diagnostic local. Relis-le avant de le joindre à un rapport de bug. Le HUD ne l’envoie pas.
- **Versions** — le lanceur consulte la dernière version publique sur GitHub au démarrage. Il ne transmet aucune donnée de conduite et n’installe aucune mise à jour. Pour mettre à jour, ferme le HUD et extrais le nouveau ZIP dans un dossier séparé.

## Spawn bloqué dans une barrière ou sous la carte

Au chargement du Free Roam, ton véhicule peut apparaître coincé, retourné ou sous le décor. Le HUD ne choisit pas le point d’apparition. Ce problème peut revenir même après une installation réussie.

**Avant de prendre l’appel**, ouvre la carte avec **M**, sélectionne un autre lieu déjà découvert (par exemple un garage) et utilise le voyage rapide. Vérifie que les roues sont dégagées. Si tu es encore bloqué, essaie un autre point. Tu peux commencer la mission directement sur place. Un voyage rapide en cours de mission peut mettre le résultat hors classement.

## Ta première intervention

1. Avec les flèches du petit HUD, choisis un appel puis clique sur **Prendre l’appel** ou appuie sur **Ctrl + Alt + Entrée**. Le briefing et le chrono attendent que tu sois au volant. Le lancement du jeu ne démarre aucune mission.
2. Suis le GPS jusqu’au point **A** orange. Gare-toi hors circulation, sous 1 km/h, et reste immobile trois secondes. Attends la confirmation du chargement dans le HUD. Fais la même chose au point **B** vert pour décharger.
3. Clique sur **Enchaîner** pour partir sur l’appel suivant. Tu peux aussi te déplacer librement avant de le prendre.

| Commande | Fonction |
| --- | --- |
| Ctrl + Alt + H | Alterner entre HUD, campagne et bilan |
| Ctrl + Alt + P | Déplacer le HUD ou changer d’écran |
| Ctrl + Alt + J | Masquer ou réafficher le HUD |
| Guide dans le panneau | Revoir les instructions et le dépannage du spawn |
| Radio dans le panneau | Activer ou couper les voix |

Laisse EVO au premier plan et le HUD compact visible pendant le trajet. Le mode compact accepte les clics entre deux missions et les laisse passer pendant la conduite. Si la souris est capturée par le jeu, utilise le raccourci clavier. En mission, les interruptions réinitialisent le décompte d’arrêt, le chrono continue.

## Radio du patron

Les **94 pistes locales** incluent les huit briefings de mission, enregistrés avec la voix Arlo dans Google AI Studio. La synthèse française de Windows sert de secours si un briefing ne peut pas être lu. Certaines répliques sont grossières.

- **Chocs.** Le patron réagit aux deux premiers impacts, s’énerve au troisième et passe aux vannes à partir du cinquième. En cas de chocs rapprochés, il finit sa phrase et retient la réaction la plus récente. Les messages de chargement et de livraison passent en priorité.
- **Vitesse.** Le patron intervient après 2,5 secondes à au moins 120 km/h à vide ou 100 km/h en charge. Ces seuils sont des choix de jeu, indépendants des panneaux.
- **Freinage et virages.** Le HUD estime les accélérations à partir de la vitesse et de l’orientation du véhicule sur environ une demi-seconde. Un freinage à partir de 50 km/h ou un virage en charge à partir de 40 km/h peut déclencher une remarque vers 0,65 g. Une vanne spécifique à la Porsche est réservée au coupé chargé.
- **Retard.** Le délai dépend de la distance au début de chaque étape. Le patron attend au moins une minute et peut te relancer deux fois par mission.

Ces commentaires de conduite sont espacés d’au moins 25 secondes et se taisent près des points de prise en charge et de livraison. Ils ne changent ni le score ni les pénalités.

## Dépôt et progression

Meuspath, côté Manthey, est une zone de livraison sur la carte de Nürbur Rescue. Le changement de voiture se fait dans les garages du jeu. Les distances du panneau excluent l’approche. La carte et les accès sont indicatifs.

| Appel | Prise en charge → Livraison | Trajet hors approche |
| --- | --- | ---: |
| 01 · Panne de quartier | Black Falcon → Meuspath | 158 m |
| 02 · Le dernier tour | Ancien paddock → BMW M Test Centre | 553 m |
| 03 · Kart en famille | Karting → Ancien paddock | 914 m |
| 04 · La frite de trop | Devil’s Diner → Meuspath | 1,8 km |
| 05 · La note du resto | Pistenklause → Meuspath | 3,2 km |
| 06 · Une jante en moins | Breidscheid → Meuspath | 5,7 km |
| 07 · Dernier contrôle | Adenau → Touristenfahrten | 6,3 km |
| 08 · Sauvetage sur le Ring | Touristenfahrten → Brünnchen → Touristenfahrten | 20,8 km |

En finale, passe par l’entrée touristique et suis le sens du tour. Passe Hocheichen et Breidscheid, dégage la trajectoire à Brünnchen, puis reviens par Galgenkopf et la sortie touristique. Les trois contrôles servent au classement.

Les deux premiers appels sont ouverts. Chaque livraison débloque la suivante. Le temps coûte 0,50 € par seconde. Chaque choc détecté coûte 100 €, plus 2 € par unité de dégât à vide ou 3 € en charge. Les chocs sont estimés à partir des variations de dégâts. Les contacts sans dégât ne sont pas détectés. Un saut de position ou une longue interruption peut rendre un essai hors classement. Il débloque quand même la suite.

Les records sont locaux et communs aux véhicules. La progression se trouve dans %LOCALAPPDATA%\AWARA\RescueCareer\progress-v2.json après une livraison. Au premier lancement, les missions ouvertes et déjà livrées sont reprises de progress.json. Les anciens chronos et gains restent dans ce fichier car les trajets ont changé.

## Compatibilité

Le plateau virtuel fonctionne sans raccourci de chargement. Si tu disposes déjà d’un véhicule compatible, le HUD reconnaît également les animations optionnelles K, U et I. Dans ce cas, il peut envoyer la touche correspondante à ACE au premier plan, sans confirmation visuelle de l’animation. Les réglages de clavier restent facultatifs. Toute modification proposée dans Outils exige une action de ta part et conserve une sauvegarde. Le HUD n’installe ni ne supprime de véhicule.

## Construire et vérifier

Sur Windows 64 bits avec le compilateur .NET Framework 4.x, lance **.\build.ps1** dans PowerShell à la racine du dépôt. Le ZIP du HUD est créé dans **out**. L’option **-Test** ajoute les tests C# et la simulation de radio sous Node.js. Le fichier jobs.json décrit les huit appels.

Dans une copie extraite, lance **.\Nurbur-Rescue.exe --selftest** et attends le fichier test-result.txt. Le test WebView2 décode les 94 pistes, vérifie l’aperçu en sourdine et parcourt huit missions simulées hors écran sans ouvrir EVO ou envoyer de touches. Il crée des captures et un profil de test dans la copie.

## Crédits

© [contributeurs OpenStreetMap](https://www.openstreetmap.org/copyright), ODbL 1.0. Tracé Nordschleife via Overpass, points d’intérêt et réseau routier via EifelRP. Voir EifelRP-LICENSE.txt. Microsoft WebView2 est accompagné de ses fichiers de licence et d’attribution.

Les ressources graphiques originales de Nürbur Rescue sont regroupées dans le [kit graphique](https://github.com/rudyawara/awara-rescue/tree/main/brand). Les trois silhouettes du HUD sont des dessins vectoriels génériques. La voix synthétique Arlo provient de Google AI Studio. Les noms de véhicules et de lieux identifient les missions fictives.

Projet communautaire indépendant, sans affiliation avec KUNOS Simulazioni, le Nürburgring ou les constructeurs cités.
