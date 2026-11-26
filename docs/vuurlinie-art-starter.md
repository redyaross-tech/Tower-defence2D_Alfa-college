# Vuurlinie · Eerste artcommit

Dit pakket bevat sprites en een schotgeluid voor de eerste speelbare versie van Asvallei. Het gebruikt dezelfde namen en Unity-metadata als het volledige art- en audiopakket.

## Importeren

1. Open de juiste teamrepository in GitHub Desktop en maak vanaf de integratiebranch een eigen branch, bijvoorbeeld `art-audio/asvallei-starter`.
2. Pak de ZIP uit. Kopieer de inhoud van `Assets` naar de bestaande map `Assets` van het Unity-project. Kopieer de Markdown-bestanden in de ZIP naar `docs` in de repository. Gebruik in Finder zo nodig **Voeg samen (Merge)** om de bestaande projectmappen te behouden.
3. Open het project in Unity en selecteer `Assets/Vuurlinie/Art/Tiles/Asvallei/Ground_01.png`. Controleer in de Inspector **Sprite (2D and UI)**, **Single** en **Pixels Per Unit = 64**. De kaart gebruikt vierkante cellen van **1 × 1 Unity-eenheid**.
4. Selecteer de nieuwe sprites, audio, documentatie en bijbehorende `.meta`-bestanden in **Changes**. Commit met `Voeg Asvallei-startassets toe` en kies **Publish branch**. Kies **Push origin** als de branch al bestaat op GitHub.

## Voor de eerste speltest

| Wie | Wat staat in de starter? | In Unity |
| --- | --- | --- |
| Yaro | `Tiles/Asvallei` en `Core/Energiekern.png` | Gebruik aparte Tilemaps voor grond, weg en bouwmarkeringen. Plaats de Energiekern als SpriteRenderer op het einde van het vijandpad. |
| Tarik | `Puls_Base.png`, `Puls_Turret.png`, `Enemies/Crawler/Walk_01.png`, de Puls-energiebolt en `Shoot_Puls.wav` | Plaats de torendelen op dezelfde lokale positie. De bovenkant en de energiebolt wijzen in rust naar rechts (+X). |
| Tom | `Icon_Health.png`, `Icon_Energy.png`, `Icon_Wave.png` en `Tower_Puls.png` | Vul de HUD en de Puls-kaart in de shop met deze sprites. |

Wegnamen geven de aansluitingen aan. `EW` is horizontaal, `NS` verticaal en `NE`, `ES`, `SW`, `NW` zijn de vier bochten. `E` staat voor oost. Gebruik bijvoorbeeld `Road_EW` aan een verticale rand van het speelveld om de route van buiten de kaart te laten beginnen.

Controleer in Play Mode of een wegbocht op de rechte weg aansluit, de draaibare Puls-bovenkant gecentreerd blijft en het schotgeluid hoorbaar is. De volgende levering voegt twee torens, de overige terreinen, animatieframes, effecten, geluiden en de muziekloop toe.
