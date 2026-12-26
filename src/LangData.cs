using System.Collections.Generic;

namespace MooBox
{
    // French names and descriptions of this mod's config options (see LangConfig.cs).
    internal static partial class Lang
    {
        static readonly Dictionary<string, string> ConfigNamesFr = new Dictionary<string, string>
        {
            ["Language"] = "Langue",
            ["1. General"] = "1. Général",
            ["General"] = "Général",
            ["Enabled"] = "Activé",
            ["Volume"] = "Volume",
            ["2. Shop"] = "2. Magasin",
            ["PriceK"] = "Prix (K)",
            ["Chance"] = "Chance en magasin",
            ["MaxOwned"] = "Max possédées",
            ["3. Recording"] = "3. Enregistrement",
            ["Record"] = "Enregistrer",
            ["Seconds"] = "Durée max (s)",
            ["Sound"] = "Son",
            ["PlayRecordings"] = "Jouer les sons enregistrés",
            ["4. Monsters"] = "4. Monstres",
            ["Radius"] = "Portée (m)",
            ["5. Dev"] = "5. Dev",
            ["DevMenuEnabled"] = "Menu de test activé",
            ["DevMenuKey"] = "Touche du menu de test",
        };

        static readonly Dictionary<string, string> ConfigDescFr = new Dictionary<string, string>
        {
            ["1. General|Enabled"] = "Vend la boîte à meuh au magasin. Chaque joueur a besoin du mod. Prend effet après un redémarrage du jeu.",
            ["1. General|Volume"] = "Volume des boîtes à meuh sur cet ordinateur.",
            ["2. Shop|PriceK"] = "Prix au magasin, en milliers. 1K $ est le prix le plus bas permis par le jeu. Prend effet après un redémarrage du jeu.",
            ["2. Shop|Chance"] = "Fréquence de la boîte au magasin : 1 rarement, 2 environ une visite sur trois, 6 presque à chaque visite. Jamais plus d'une par visite.",
            ["2. Shop|MaxOwned"] = "Nombre max de boîtes que l'équipe peut posséder à la fois. Le magasin n'en propose plus au-delà.",
            ["3. Recording|Record"] = "Maintenir la touche d'interaction, boîte en main, enregistre un son avec ton micro.",
            ["3. Recording|Seconds"] = "Durée maximale d'un enregistrement, en secondes.",
            ["3. Recording|Sound"] = "Rendu de tes enregistrements. Voice : ta voix, coincée dans la boîte. Cow : c'est la vache qui le dit.",
            ["3. Recording|PlayRecordings"] = "Entendre les sons enregistrés par les joueurs. Si désactivé, toutes les boîtes font meuh sur cet ordinateur.",
            ["4. Monsters|Radius"] = "Distance à laquelle les monstres entendent la boîte, en mètres. 5 est la valeur du jeu pour la voix d'un joueur, 0 rend la boîte sans danger. Le réglage de l'hôte compte.",
            ["5. Dev|DevMenuEnabled"] = "Menu de test de l'hôte.",
            ["5. Dev|DevMenuKey"] = "Ouvre le menu de test (aussi accessible depuis le Sokenzane Dev Hub, F9).",
        };
    }
}
