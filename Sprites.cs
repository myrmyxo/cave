using System;
using System.Collections;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Security.Policy;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;

using static Cave.Form1;
using static Cave.Globals;
using static Cave.MathF;
using static Cave.Sprites;
using static Cave.Structures;
using static Cave.Nests;
using static Cave.Entities;
using static Cave.Files;
using static Cave.Plants;
using static Cave.Screens;
using static Cave.Chunks;
using static Cave.Players;
using static Cave.Particles;
using static Cave.Dialogues;

namespace Cave
{
    public class Sprites
    {
        public static Dictionary<(int, int, int, int), Bitmap> lightBitmaps;

        public static Dictionary<(int, int), OneSprite> tileSprites;
        public static Dictionary<(int, int), OneSprite> entitySprites;
        public static Dictionary<(int, int), OneSprite> plantSprites;
        public static Dictionary<(int, int), OneSprite> materialSprites;
        public static Dictionary<(int, int), OneSprite> toolsSprites;
        public static Dictionary<(int, int), OneSprite> attacksSprites;
        public static Dictionary<(int, int), OneSprite> portraitSprites;
        public static OneSprite numbersSprite;
        public static OneSprite lettersUpSprite;
        public static OneSprite lettersLowSprite;
        public static OneSprite arrowsSprite;
        public static OneSprite operationSignsSprite;
        public static OneSprite symbolsSprite;
        public static Dictionary<int, OneSprite> numberSprites;
        public static Dictionary<string, OneSprite> letterUpSprites;
        public static Dictionary<string, OneSprite> letterLowSprites;
        public static Dictionary<int, OneSprite> arrowSprites;
        public static Dictionary<string, OneSprite> operationSignSprites;
        public static Dictionary<string, OneSprite> symbolsSprites;
        public static Dictionary<string, OneSprite> allCharacterSprites;
        public static OneSprite overlayBackground;
        public static OneSprite errorSprite;
        public static OneSprite cursorSprite;

        public static OneAnimation cursorSprite2;
        public static OneAnimation fireAnimation;
        public static OneAnimation livingPortalAnimation;
        public static void loadSpriteDictionaries()
        {
            errorSprite = new OneSprite("Error", true);
            cursorSprite = new OneSprite("Cursor", true);
            cursorSprite2 = new OneAnimation("Cursor2", true, 7);
            tileSprites = new Dictionary<(int type, int subType), OneSprite>
            {
                { (-9, 0), new OneSprite("CaramelLiquid", true) },
                { (-8, 0), new OneSprite("Slime", true) },
                { (-7, 0), new OneSprite("Acid", true) },
                { (-6, 1), new OneSprite("DeoxygenatedBlood", true) },
                { (-6, 0), new OneSprite("Blood", true) },
                { (-5, 0), new OneSprite("Honey", false) },
                { (-4, 0), new OneSprite("Lava", false) },
                { (-3, 0), new OneSprite("FairyLiquid", false) },
                { (-2, 0), new OneSprite("Water", true) },
                { (-2, 2), new OneSprite("SaltyWater", false) },
                { (-2, -2), new OneSprite("IceLadderTile", true) },
                { (-2, -1), new OneSprite("Ice", true) },
                { (-1, 0), new OneSprite("Piss", false) },
                { (0, -3), errorSprite },
                { (0, -2), errorSprite },
                { (0, -1), errorSprite },
                { (0, 0), errorSprite },
                { (1, 0), new OneSprite("BasicTile", false) },
                { (1, 1), new OneSprite("DenseRockTile", true) },
                { (1, 2), new OneSprite("DenseRockLadderTile", true) },
                { (2, 0), new OneSprite("DirtTile", false) },
                { (2, 1), new OneSprite("MudTile", false) },
                { (2, 2), new OneSprite("LitterTile", false) },
                { (2, 3), new OneSprite("PeatTile", false) },
                { (3, 0), new OneSprite("PlantMatter", false) },
                { (3, 1), new OneSprite("Wood", false) },
                { (3, 2), new OneSprite("Charcoal", false) },
                { (3, 3), new OneSprite("Wood", false) },
                { (3, 4), new OneSprite("LadderTile", true) },
                { (4, 0), new OneSprite("FleshTile", true) },
                { (4, 1), new OneSprite("BoneTile", true) },
                { (4, 2), new OneSprite("SkinTile", true) },
                { (4, 3), new OneSprite("FleshLadderTile", true) },
                { (4, 4), new OneSprite("BoneLadderTile", true) },
                { (5, 0), new OneSprite("MoldTile", true) },
                { (6, 0), new OneSprite("SaltTile", true) },
                { (6, 1), new OneSprite("SaltTile", true) },
                { (7, 0), new OneSprite("AshTile", true) },
                { (8, 0), new OneSprite("SandTile", true) },
                { (8, 1), new OneSprite("SandOrangeTile", true) },
                { (8, 2), new OneSprite("SandRedTile", true) },
                { (8, 3), new OneSprite("SandGrayTile", true) },
                { (8, 4), new OneSprite("SandBrownTile", true) },
                { (9, 0), new OneSprite("SandstoneTile", true) },
                { (9, 1), new OneSprite("SandstoneOrangeTile", true) },
                { (9, 2), new OneSprite("SandstoneRedTile", true) },
                { (9, 3), new OneSprite("SandstoneGrayTile", true) },
                { (9, 4), new OneSprite("SandstoneBrownTile", true) },
                { (10, 0), new OneSprite("HardCandyTileWhite", true) },
                { (10, 1), new OneSprite("IcingTile", true) },
                { (10, 2), new OneSprite("SugarPinkTile", true) },
                { (10, 3), new OneSprite("CaramelTile", true) },
                { (10, 4), new OneSprite("HardCandyTileMauve", true) },
                { (11, 0), new OneSprite("SugarPowderedTile", true) },
                { (11, 1), new OneSprite("SugarGranulatedPinkTile", true) },
                { (12, 0), new OneSprite("GingerbreadTile", true) },
                { (12, 1), new OneSprite("GingerbreadCrustTile", true) },
                { (12, 2), new OneSprite("LadderTile", true) },
                { (13, 0), new OneSprite("HoneycombTile", true) },
            };
            entitySprites = new Dictionary<(int type, int subType), OneSprite>
            {
                { (-1, 0), errorSprite },
                { (0, 0), new OneSprite("Fairy", false) },
                { (0, 1), new OneSprite("ObsidianFairy", false) },
                { (0, 2), new OneSprite("FrostFairy", false) },
                { (0, 3), new OneSprite("SkeletonFairy", true) },
                { (1, 0), new OneSprite("Frog", false) },
                { (2, 0), new OneSprite("Fish", false) },
                { (2, 1), new OneSprite("SkeletonFish", true) },
                { (2, 2), new OneSprite("Pufferfish", true) },
                { (3, 0), new OneSprite("HornetEgg", true) },
                { (3, 1), new OneSprite("HornetLarva", true) },
                { (3, 2), new OneSprite("HornetCocoon", true) },
                { (3, 3), new OneSprite("Hornet", false) },
                { (4, 0), new OneSprite("Worm", true) },
                { (4, 2), new OneSprite("SaltWorm", true) },
                { (4, 3), new OneSprite("IceWorm", true) },
                { (4, 4), new OneSprite("IcealtWorm", true) },
                { (4, 5), new OneSprite("DesertWorm", true) },
                { (5, 0), new OneSprite("WaterSkipper", true) },
                { (6, 0), new OneSprite("Goblin", true) },
                { (8, 0), new OneSprite("Shark", true) },
                { (9, 0), new OneSprite("WaterDog", true) },
                { (10, 0), new OneSprite("Dragonfly", true) },
                { (100, 0), new OneSprite("Anglerfish", true) },
                { (200, 0), new OneSprite("Carnal", true) },
                { (200, 1), new OneSprite("Skeletal", true) },
                { (201, 0), new OneSprite("Nematode", true) },
                { (202, 0), new OneSprite("Louse", true) },
                { (300, 0), new OneSprite("GingerbreadMan", true) },
                { (301, 0), new OneSprite("Fluffer", true) },
            };                                                               
            plantSprites = new Dictionary<(int type, int subType), OneSprite>
            {
                { (-1, 0), errorSprite },
                { (0, 0), new OneSprite("Grass", false) },
                { (0, 1), new OneSprite("Wheat", false) },
                { (0, 2), new OneSprite("Cortaderia", false) },
                { (0, 3), new OneSprite("RedGlasswort", false) },
                { (0, 4), new OneSprite("FeatherGrass", false) },
                { (0, 5), new OneSprite("BigBluestem", false) },
                { (0, 6), new OneSprite("Switchgrass", false) },
                { (0, 7), new OneSprite("Woodgrass", false) },
                { (0, 8), new OneSprite("Vetiver", false) },
                { (1, 0), new OneSprite("TulipSuave", false) },
                { (1, 1), new OneSprite("Allium", false) },
                { (1, 2), new OneSprite("BigFlower", false) },
                { (1, 3), new OneSprite("Bluebell", false) },
                { (1, 4), new OneSprite("DragonsMouthOrchid", false) },
                { (1, 5), new OneSprite("RosePogonia", false) },
                { (1, 6), new OneSprite("SmallWhiteLadysSlipper", false) },
                { (1, 7), new OneSprite("PoisonFlag", false) },
                { (1, 8), new OneSprite("Goldenrod", false) },
                { (1, 9), new OneSprite("SageWild", false) },
                { (1, 10), new OneSprite("SageNodding", false) },
                { (1, 11), new OneSprite("TulipWild", false) },
                { (1, 12), new OneSprite("ThistleNodding", false) },
                { (2, 0), new OneSprite("Cattail", false) },
                { (2, 1), new OneSprite("Rice", false) },
                { (2, 2), new OneSprite("Reed", false) },
                { (2, 3), new OneSprite("Papyrus", false) },
                { (2, 4), new OneSprite("Bladderwort", false) },
                { (3, 0), new OneSprite("Rush", false) },
                { (3, 1), new OneSprite("Butomus", false) },
                { (3, 2), new OneSprite("MarshPea", false) },
                { (3, 3), new OneSprite("CardinalFlower", false) },
                { (3, 4), new OneSprite("WhorlGrass", false) },
                { (3, 5), new OneSprite("GlaucousParnassia", false) },
                { (3, 6), new OneSprite("MarshCinquefoil", false) },
                { (4, 0), new OneSprite("Algae", false) },
                { (4, 10), new OneSprite("YuccaBeaked", true) },
                { (4, 11), new OneSprite("YuccaBeaked", true) },
                { (4, 12), new OneSprite("YuccaBeaked", true) },
                { (4, 20), new OneSprite("DesertThumb", true) },
                { (4, 30), new OneSprite("CistancheDeserticola", true) },
                { (4, 40), new OneSprite("Saltbush", true) },
                { (5, 0), new OneSprite("SphagnumMoss", true) },
                { (5, 1), new OneSprite("SphagnumMossRed", true) },
                { (10, 0), new OneSprite("Tree", false) },
                { (10, 1), new OneSprite("JungleTree", true) },
                { (10, 2), new OneSprite("WeepingWillow", true) },
                { (10, 3), new OneSprite("Alder", false) },
                { (11, 0), new OneSprite("Fir", true) },
                { (11, 1), new OneSprite("UpFir", true) },
                { (12, 0), new OneSprite("MangroveTree", true) },
                { (12, 1), new OneSprite("BaldCypress", true) },
                { (13, 0), new OneSprite("CheeringWillow", true) },
                { (14, 0), new OneSprite("Baobab", true) },
                { (14, 1), new OneSprite("BaobabSuarez", true) },
                { (14, 10), new OneSprite("YuccaTree", true) },
                { (14, 11), new OneSprite("YuccaBeaked", true) },
                { (14, 20), new OneSprite("DesertRose", true) },
                { (14, 30), new OneSprite("SaxaulBlack", true) },
                { (14, 31), new OneSprite("SaxaulWhite", true) },
                { (14, 40), new OneSprite("QuiverTree", true) },
                { (14, 41), new OneSprite("QuiverTreeGiant", true) },
                { (20, 0), new OneSprite("Vines", false) },
                { (20, 1), new OneSprite("ObsidianVines", false ) },
                { (20, 2), new OneSprite("IceVines", false ) },
                { (20, 3), new OneSprite("BluebellVines", false) },
                { (30, 0), new OneSprite("KelpUpwards", false) },
                { (30, 1), new OneSprite("KelpDownwards", false) },
                { (31, 0), new OneSprite("Algae", false) },
                { (31, 1), new OneSprite("AlgaeTree", false) },
                { (31, 2), new OneSprite("AlgaeCeiling", false) },
                { (40, 0), new OneSprite("Mushroom", false) },
                { (41, 0), new OneSprite("Mold", true) },
                { (50, 0), new OneSprite("ObsidianPlant", false) },
                { (60, 0), new OneSprite("IceGrass", false) },
                { (60, 1), new OneSprite("IceBrutic", false) },
                { (61, 0), new OneSprite("IceTromel", false) },
                { (61, 1), new OneSprite("IceKital", false) },
                { (62, 0), new OneSprite("IceFlokan", false) },
                { (62, 1), new OneSprite("IceOctam", false) },
                { (100, 0), new OneSprite("LanternTree", false) },
                { (100, 1), new OneSprite("LanternVine", false) },
                { (100, 2), new OneSprite("LanternSide", false) },
                { (101, 0), new OneSprite("Candle", false) },
                { (101, 1), new OneSprite("Chandelier", false) },
                { (101, 2), new OneSprite("Candelabrum", false) },
                { (200, 0), new OneSprite("FleshVine", true) },
                { (200, 1), new OneSprite("FleshTendril", true) },
                { (200, 2), new OneSprite("FleshTree1", true) },
                { (200, 3), new OneSprite("FleshTree2", true) },
                { (201, 0), new OneSprite("BoneStalactite", true) },
                { (201, 1), new OneSprite("BoneStalagmite", true) },
                { (202, 0), new OneSprite("HairBody", true) },
                { (202, 1), new OneSprite("HairLong", true) },
                { (300, 0), new OneSprite("LollipopSpiral", true) },
                { (300, 1), new OneSprite("LollipopRay", true) },
                { (300, 10), new OneSprite("LollipopRound", true) },
                { (301, 0), new OneSprite("CandyCaneSmall", true) },
                { (301, 1), new OneSprite("CandyCaneMedium", true) },
                { (302, 0), new OneSprite("CottonCandyTree", true) },
                { (302, 1), new OneSprite("CottonCandyBush", true) },
                { (302, 2), new OneSprite("CottonCandyVine", true) },
            };
            materialSprites = new Dictionary<(int type, int subType), OneSprite>
            {
                { (-1, 0), errorSprite },
                { (1, -1), new OneSprite("ObsidianPlantMatter", true) },
                { (1, 0), new OneSprite("PlantMatter", false) },
                { (1, 1), new OneSprite("Wood", false) },
                { (1, 2), new OneSprite("Kelp", false) },
                { (1, 3), new OneSprite("ObsidianPlantMatter", true) },
                { (1, 4), new OneSprite("Grain", true) },
                { (2, 0), new OneSprite("FlowerPetal", false) },
                { (2, 1), new OneSprite("Pollen", false) },
                { (3, 0), new OneSprite("MushroomStem", false) },
                { (3, 1), new OneSprite("MushroomCap", false) },
                { (3, 2), new OneSprite("Mold", true) },
                { (4, 0), new OneSprite("Charcoal", true) },
                { (8, 0), new OneSprite("Flesh", true) },
                { (8, 1), new OneSprite("Bone", true ) },
                { (8, 2), new OneSprite("Hair", true) },
                { (8, 3), new OneSprite("Skin", true ) },
                { (10, 0), new OneSprite("MagicRock", true) },
                { (11, 0), new OneSprite("Metal", true ) },
                { (11, 1), new OneSprite("LightBulb", true ) },
                { (12, 0), new OneSprite("Wax", true ) },
                { (13, 0), new OneSprite("Candy", true ) },
                { (13, 1), new OneSprite("CottonCandy", true ) },
            };
            toolsSprites = new Dictionary<(int type, int subType), OneSprite>
            {
                { (-1, 0), errorSprite },
                { (0, 0), new OneSprite("Sword", true) },
                { (1, 0), new OneSprite("Pickaxe", true) },
                { (2, 0), new OneSprite("Scythe", true) },
                { (3, 0), new OneSprite("WandMagic", true) },
                { (3, 1), new OneSprite("WandCarnal", true) },
                { (3, 2), new OneSprite("WandFloral", true) },
                { (3, 3), new OneSprite("WandTeleport", true) },
                { (3, 4), new OneSprite("WandDig", true) },
                { (3, 5), new OneSprite("WandPlace", true) },
                { (3, 6), new OneSprite("WandHerbicide", true) },
                { (3, 7), new OneSprite("WandFire", true) },
                { (4, 0), new OneSprite("Axe", true) },
            };
            attacksSprites = new Dictionary<(int type, int subType), OneSprite>
            {
                { (-1, 0), errorSprite },
                { (3, 0), new OneSprite("HornetPortrait", true) },
                { (3, 1), new OneSprite("Mandibles", true) },
                { (3, 2), new OneSprite("Stinger", true) },
                { (6, 0), new OneSprite("GoblinHand", true) },
            };
            portraitSprites = new Dictionary<(int type, int subType), OneSprite>
            {
                { (-1, 0), errorSprite },
                { (0, 0), new OneSprite("FairyPortrait", true) },
                { (0, 1), new OneSprite("FairyPortrait", true) },
                { (0, 2), new OneSprite("FairyPortrait", true) },
                { (0, 3), new OneSprite("FairyPortrait", true) },
                { (3, 3), new OneSprite("HornetPortrait", true) },
                { (6, 0), new OneSprite("GoblinPortrait", true) },
            };
            foreach ((int type, int subType) key in entitySprites.Keys) { if (!portraitSprites.ContainsKey(key)) { portraitSprites[key] = entitySprites[key]; } }
            overlayBackground = new OneSprite("OverlayBackground", false);

            numbersSprite = new OneSprite("Numbers", false);
            lettersUpSprite = new OneSprite("LettersUp", true);
            lettersLowSprite = new OneSprite("LettersLow", true);   // be careful also it's LettersMin and not LettersLow that are 2 different fonts ! LetterMin look better so i chose it lol
            arrowsSprite = new OneSprite("Arrows", true);
            operationSignsSprite = new OneSprite("OperationSigns", true);
            symbolsSprite = new OneSprite("Symbols", true);

            fireAnimation = new OneAnimation("Fire", false, 6, (-1, 0));
            livingPortalAnimation = new OneAnimation("LivingPortal", true, 4);

            Bitmap[] numberBitmapArray = slice(numbersSprite.bitmap, 11, 1);
            numberSprites = new Dictionary<int, OneSprite>();
            for (int i = 0; i < numberBitmapArray.Length; i++) { numberSprites.Add(i, new OneSprite(numberBitmapArray[i])); }

            Bitmap[] letterUpBitmapArray = slice(lettersUpSprite.bitmap, 26, 1);
            letterUpSprites = new Dictionary<string, OneSprite>();
            for (int i = 0; i < letterUpBitmapArray.Length; i++) { letterUpSprites.Add("ABCDEFGHIJKLMNOPQRSTUVWXYZ"[i].ToString(), new OneSprite(letterUpBitmapArray[i])); }

            Bitmap[] letterLowBitmapArray = slice(lettersLowSprite.bitmap, 26, 1);
            letterLowSprites = new Dictionary<string, OneSprite>();
            for (int i = 0; i < letterLowBitmapArray.Length; i++) { letterLowSprites.Add("abcdefghijklmnopqrstuvwxyz"[i].ToString(), new OneSprite(letterLowBitmapArray[i])); }
            
            Bitmap[] symbolsBitmapArray = slice(symbolsSprite.bitmap, 27, 1);
            symbolsSprites = new Dictionary<string, OneSprite>();
            for (int i = 0; i < symbolsBitmapArray.Length; i++) { symbolsSprites.Add(" !?.…,;:'-—_()[]{}<>/\\*&#%°"[i].ToString(), new OneSprite(symbolsBitmapArray[i])); }

            Bitmap[] operationSignBitmapArray = slice(operationSignsSprite.bitmap, 6, 1);
            operationSignSprites = new Dictionary<string, OneSprite>();
            for (int i = 0; i < operationSignBitmapArray.Length; i++) { operationSignSprites.Add("+-×÷/%"[i].ToString(), new OneSprite(operationSignBitmapArray[i])); }

            Bitmap[] arrowBitmapArray = slice(arrowsSprite.bitmap, 4, 1);
            arrowSprites = new Dictionary<int, OneSprite>();
            for (int i = 0; i < arrowBitmapArray.Length; i++) { arrowSprites.Add(i, new OneSprite(arrowBitmapArray[i])); }

            allCharacterSprites = new Dictionary<string, OneSprite>();
            foreach (int key in numberSprites.Keys) { allCharacterSprites[key.ToString()] = numberSprites[key]; }
            foreach (string key in letterUpSprites.Keys) { allCharacterSprites[key] = letterUpSprites[key]; }
            foreach (string key in letterLowSprites.Keys) { allCharacterSprites[key] = letterLowSprites[key]; }
            foreach (char key in "+-×÷/%") { allCharacterSprites[key.ToString()] = operationSignSprites[key.ToString()]; }
            foreach (char key in " !?.…,;:'-—_()[]{}<>/\\*&#%°") { allCharacterSprites[key.ToString()] = symbolsSprites[key.ToString()]; }
        }


        public class OneSprite
        {
            public Bitmap bitmap;
            public OneSprite(Bitmap bitmapToPut)
            {
                bitmap = bitmapToPut;
                (int, int) dimensions = (bitmapToPut.Width, bitmapToPut.Height);
                List<Color> paletteList = new List<Color>();
                for (int j = 0; j < dimensions.Item2; j++)
                {
                    for (int i = 0; i < dimensions.Item1; i++)
                    {
                        Color pixelColor = bitmapToPut.GetPixel(i, j);
                        for (int k = 0; k < paletteList.Count; k++) { if (pixelColor == paletteList[k]) { goto afterTest; } }
                        paletteList.Add(pixelColor);
                    afterTest:;
                    }
                }
                Color[] palette = new Color[paletteList.Count];
                for (int i = 0; i < paletteList.Count; i++) { palette[i] = paletteList[i]; }
            }
            public OneSprite(string contentString, bool isFileName)
            {
                if (isFileName || true)
                {
                    contentString = findSpritesPath() + $"\\{contentString}";
                    turnPngIntoStringFromFilepath(contentString);
                    contentString += ".txt";
                    try { using (StreamReader f = new StreamReader(contentString)) { contentString = f.ReadToEnd(); } }
                    catch { using (StreamReader f = new StreamReader(findSpritesPath() + $"\\Error.txt")) { contentString = f.ReadToEnd(); } }                    
                }
                else { contentString = SpriteStrings.spriteStringsDict[contentString]; }
                bitmap = makeBitmapFromContentString(contentString);
            }
            public OneSprite(string sentence) { bitmap = letterLowSprites["f"].bitmap; }
        }
        public class OneAnimation
        {
            public Bitmap[] frames;
            public int frameCount;
            public (int x, int y) offset;
            public OneAnimation(Bitmap[] framesToPut, (int x, int y)? offsetToPut = null)
            {
                frames = framesToPut;
                frameCount = frames.Length;
                offset = offsetToPut ?? (0, 0);
            }
            public OneAnimation(string contentString, bool isFileName, int amountOfFrames, (int x, int y)? offsetToPut = null)
            {
                frameCount = amountOfFrames;
                if (isFileName || true)
                {
                    contentString = findSpritesPath() + $"\\{contentString}";
                    turnPngIntoStringFromFilepath(contentString);
                    contentString += ".txt";
                    using (StreamReader f = new StreamReader(contentString)) { contentString = f.ReadToEnd(); }
                }
                else { contentString = SpriteStrings.spriteStringsDict[contentString]; }

                Bitmap motherBitmap = makeBitmapFromContentString(contentString);
                frames = slice(motherBitmap, frameCount, 1);

                foreach (Bitmap bitmap in frames) { bitmap.RotateFlip(RotateFlipType.RotateNoneFlipY); }

                offset = offsetToPut ?? (- ((frames[0].Width - 1) / 2), - ((frames[0].Height - 1) / 2));
            }
        }


        public static Bitmap makeBitmapFromContentString(string contentString) // read string content, and put it in the variables I guess
        {
            // contenu du contentString :
            // ligne 1 dimensions, x puis y séparés par un *.
            // ligne 2 palette, ints chacun suivis d'un ; ( se finit par x; ), format RGBA, 4 à la suite = 1 couleur.
            // ligne 3 chaque case, int tous suivis d'un ; ( se finit par x; ), avec int = l'emplacement dans la palette.

            int currentIdx = 0;
            int startIdx = 0;
            int lengthOfSub = 0;
            (int, int) dimensions = (1, 1); ;
            List<string> subStrings = new List<string>();
            while (currentIdx < contentString.Length)
            {
                if (contentString[currentIdx] == '\n')
                {
                    subStrings.Add(contentString.Substring(startIdx, lengthOfSub));
                    startIdx = currentIdx + 1; // current idx not yet +1ed
                    lengthOfSub = -1; // it will get +1ed after
                }
                currentIdx++;
                lengthOfSub++;
            }
            subStrings.Add(contentString.Substring(startIdx));
            string firstLine = subStrings[0];
            string secondLine = subStrings[1];
            string thirdLine = subStrings[2];

            currentIdx = 0;
            while (currentIdx < firstLine.Length)
            {
                if (firstLine[currentIdx] == '*')
                {
                    dimensions = (int.Parse(firstLine.Substring(0, currentIdx)), int.Parse(firstLine.Substring(currentIdx + 1)));
                    break;
                }
                currentIdx++;
            }

            currentIdx = 0;
            startIdx = 0;
            lengthOfSub = 0;
            List<int> secondLineInts = new List<int>();
            while (currentIdx < secondLine.Length)
            {
                if (secondLine[currentIdx] == ';')
                {
                    secondLineInts.Add(int.Parse(secondLine.Substring(startIdx, lengthOfSub)));
                    startIdx = currentIdx + 1; // current idx not yet +1ed
                    lengthOfSub = -1; // it will get +1ed after
                }
                currentIdx++;
                lengthOfSub++;
            }

            currentIdx = 0;
            startIdx = 0;
            lengthOfSub = 0;
            int currentArrayIdx = 0;
            int[] thirdLineInts = new int[dimensions.Item1 * dimensions.Item2];
            while (currentIdx < thirdLine.Length)
            {
                if (thirdLine[currentIdx] == ';')
                {
                    thirdLineInts[currentArrayIdx] = int.Parse(thirdLine.Substring(startIdx, lengthOfSub));
                    startIdx = currentIdx + 1; // current idx not yet +1ed
                    lengthOfSub = -1; // it will get +1ed after
                    currentArrayIdx++;
                }
                currentIdx++;
                lengthOfSub++;
            }


            Color[] palette = new Color[secondLineInts.Count / 4];
            for (int i = 0; i < secondLineInts.Count / 4; i++) { palette[i] = Color.FromArgb(secondLineInts[i * 4 + 3], secondLineInts[i * 4], secondLineInts[i * 4 + 1], secondLineInts[i * 4 + 2]); }

            Bitmap bitmapToReturn = new Bitmap(dimensions.Item1, dimensions.Item2);
            for (int i = 0; i < dimensions.Item1; i++)
            {
                for (int j = 0; j < dimensions.Item2; j++)
                {
                    bitmapToReturn.SetPixel(i, j, palette[thirdLineInts[i + j * dimensions.Item1]]);
                }
            }
            return bitmapToReturn;
        }
        public static Bitmap[] slice(Bitmap bitmap, int columnAmount, int lineAmount)
        {
            (int x, int y) dimensionsChild = (bitmap.Width / columnAmount, bitmap.Height / lineAmount);
            Bitmap[] tempArray = new Bitmap[columnAmount * lineAmount];
            for (int j = 0; j < lineAmount; j++)
            {
                for (int i = 0; i < columnAmount; i++)
                {
                    tempArray[i + columnAmount * j] = new Bitmap(dimensionsChild.x, dimensionsChild.y);
                    Bitmap Child = tempArray[i + columnAmount * j];
                    // remplace les valeurs du sprite
                    using (Graphics grD = Graphics.FromImage(Child)) //thanks Amen Ayach on stack overfloww w w
                    {
                        Rectangle srcRegion = new Rectangle(dimensionsChild.x * i, dimensionsChild.y * j, dimensionsChild.x, dimensionsChild.y);
                        Rectangle destRegion = new Rectangle(0, 0, dimensionsChild.x, dimensionsChild.y);
                        grD.DrawImage(bitmap, destRegion, srcRegion, GraphicsUnit.Pixel);
                    }
                }
            }
            return tempArray;
        }
        public static void drawSpriteOnCanvas(Bitmap bigBitmap, Bitmap smallBitmap, (int, int) posToDraw, int scaleFactor, bool centeredDraw)
        {
            if (scaleFactor <= 0) { return; }
            int[] drawRange = new int[4]; //OF THE SMALL SPRITE, startX (if cropped) (0-length), stopX (0-length), startY, stopY. Example, if it is [0,8,4,8], it will go from beginning on sprite to 8th pixel of sprite not included, and from 4th pixel of sprite (vertical) to 8th pixel of sprite not included
                                          // test les positions si ça dépasse pas
            if (centeredDraw) { posToDraw = ((int)(posToDraw.Item1 - (smallBitmap.Width * scaleFactor * 0.5f)), (int)(posToDraw.Item2 - (smallBitmap.Height * scaleFactor * 0.5f))); }
            drawRange[0] = -Min(posToDraw.Item1, 0);
            drawRange[1] = Min(bigBitmap.Width - posToDraw.Item1, smallBitmap.Width * scaleFactor);
            drawRange[2] = -Min(posToDraw.Item2, 0); ;
            drawRange[3] = Min(bigBitmap.Height - posToDraw.Item2, smallBitmap.Height * scaleFactor);
            if (drawRange[0] >= drawRange[1] || drawRange[2] >= drawRange[3]) { return; }

            // Resizing
            Bitmap resizedBitmap;
            if (scaleFactor == 1) { resizedBitmap = smallBitmap; }
            else
            {
                resizedBitmap = new Bitmap(smallBitmap.Width * scaleFactor, smallBitmap.Height * scaleFactor);
                using (Graphics g = Graphics.FromImage(resizedBitmap))
                {
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                    g.DrawImage(smallBitmap, 0, 0, resizedBitmap.Width, resizedBitmap.Height);
                }
            }

            // remplace les valeurs du sprite
            using (Graphics grD = Graphics.FromImage(bigBitmap)) //thanks Amen Ayach on stack overfloww w w
            {
                Rectangle srcRegion = new Rectangle(drawRange[0], drawRange[2], drawRange[1] - drawRange[0], drawRange[3] - drawRange[2]);
                Rectangle destRegion = new Rectangle(posToDraw.Item1 + drawRange[0], posToDraw.Item2 + drawRange[2], drawRange[1] - drawRange[0], drawRange[3] - drawRange[2]);
                grD.DrawImage(resizedBitmap, destRegion, srcRegion, GraphicsUnit.Pixel);
            }
        }

        public static void drawElement(Bitmap bigBitmap, (int type, int subType, int megaType) element, (int, int) posToDraw, int scaleFactor, bool centeredDraw)
        {
            if (element.megaType == 0) { Sprites.drawSpriteOnCanvas(bigBitmap, tileSprites[(element.type, element.subType)].bitmap, posToDraw, scaleFactor, centeredDraw); }
            else if (element.megaType == 1) { Sprites.drawSpriteOnCanvas(bigBitmap, entitySprites[(element.type, element.subType)].bitmap, posToDraw, scaleFactor, centeredDraw); }
            else if (element.megaType == 2) { Sprites.drawSpriteOnCanvas(bigBitmap, plantSprites[(element.type, element.subType)].bitmap, posToDraw, scaleFactor, centeredDraw); }
            else if (element.megaType == 3) { Sprites.drawSpriteOnCanvas(bigBitmap, materialSprites[(element.type, element.subType)].bitmap, posToDraw, scaleFactor, centeredDraw); }
            else if (element.megaType == 4) { Sprites.drawSpriteOnCanvas(bigBitmap, toolsSprites[(element.type, element.subType)].bitmap, posToDraw, scaleFactor, centeredDraw); }
            else if (element.megaType == 5) { Sprites.drawSpriteOnCanvas(bigBitmap, attacksSprites[(element.type, element.subType)].bitmap, posToDraw, scaleFactor, centeredDraw); }
        }

        public static void drawInventory(Game game, Dictionary<(int index, int subType, int typeOfElement), int> inventoryQuantities, List<(int index, int subType, int typeOfElement)> inventoryElements, int inventoryCursor)
        {                         
            if (inventoryElements.Count > 0)
            {
                (int type, int subType, int megaType) element = inventoryElements[inventoryCursor];
                drawElement(game.overlayBitmap, element, (394, 64), 4, true);

                int quantity = inventoryQuantities[element];
                if (quantity == -999) { Sprites.drawSpriteOnCanvas(game.overlayBitmap, numberSprites[10].bitmap, (456, 64), 4, true); }
                else
                {
                    int scaleFactor = 3;
                    if (quantity >= 10000) { scaleFactor = 1; }
                    else if (quantity >= 1000) { scaleFactor = 2; }
                    drawNumber(game.overlayBitmap, quantity, (444, 64), scaleFactor, true);
                }
            }

            Screens.Screen screen = game.playerList[0].screen;
            if (debugMode)
            {
                drawNumber(game.overlayBitmap, screen.dynamicStructures.Count, (420, 120), 1, true);    // Dynamic Structures count
                drawNumber(game.overlayBitmap, screen.dynamicStructureLoadedChunkIndexes.Count, (450, 120), 1, true);    // Dynamic Structures count
                // drawNumber(game.overlayBitmap, game.mousePosition.x, (320, 120), 1, true);    // Mouse pos X
                // drawNumber(game.overlayBitmap, game.mousePosition.y, (350, 120), 1, true);    // Mouse pos Y
                // drawNumber(game.overlayBitmap, game.screenMousePosition.x, (320, 108), 1, true);    // Mouse pos X
                // drawNumber(game.overlayBitmap, game.screenMousePosition.y, (350, 108), 1, true);    // Mouse pos Y
            }
        }
        public static void drawCraftRecipe(Game game, ((int type, int subType, int megaType) material, int count)[] Recipe)
        {
            List<((int type, int subType, int megaType) material, int count)> reactives = new List<((int type, int subType, int megaType) material, int count)>();
            List<((int type, int subType, int megaType) material, int count)> products = new List<((int type, int subType, int megaType) material, int count)>();

            int scaleCount = 1;

            foreach (((int type, int subType, int megaType) material, int count) tupel in Recipe)
            {
                if (tupel.count < 0) { reactives.Add(tupel); }
                else if (tupel.count > 0) { products.Add(tupel); }
                else { continue; }
                scaleCount++;
            }

            int scaleFactor = 4;
            if (scaleCount > 6) { scaleFactor = 1; }
            else if (scaleCount > 4) { scaleFactor = 2; }
            else if (scaleCount > 3) { scaleFactor = 3; }

            int posX = 5 * scaleFactor;
            for( int i = 0; i < reactives.Count; i++)
            {
                ((int type, int subType, int megaType) element, int count) tupel = reactives[i];
                posX += drawNumber(game.overlayBitmap, -tupel.count, (posX, 64), scaleFactor, true);         // -tuple.count cause it's negative it's not work lol if not minus
                drawElement(game.overlayBitmap, tupel.element, (posX + 4 * scaleFactor, 64), scaleFactor, true);
                posX += 16 * scaleFactor;
                if (i < reactives.Count - 1)
                {
                    posX += 2 * scaleFactor;
                    drawSpriteOnCanvas(game.overlayBitmap, operationSignSprites["+"].bitmap, (posX, 64), scaleFactor, true);
                    posX += 10 * scaleFactor;
                }
            }

            posX += 2 * scaleFactor;
            drawSpriteOnCanvas(game.overlayBitmap, arrowSprites[1].bitmap, (posX, 64), scaleFactor, true);
            posX += 10 * scaleFactor;

            for (int i = 0; i < products.Count; i++)
            {
                ((int type, int subType, int megaType) element, int count) tupel = products[i];
                posX += drawNumber(game.overlayBitmap, tupel.count, (posX, 64), scaleFactor, true);
                drawElement(game.overlayBitmap, tupel.element, (posX + 4 * scaleFactor, 64), scaleFactor, true);
                posX += 16 * scaleFactor;
                if (i < products.Count - 1)
                {
                    posX += 2 * scaleFactor;
                    drawSpriteOnCanvas(game.overlayBitmap, operationSignSprites["+"].bitmap, (posX, 64), scaleFactor, true);
                    posX += 10 * scaleFactor;
                }
            }

        }
        public static int drawNumber(Bitmap bitmap, int number, (int x, int y) pos, int scaleFactor, bool centeredDraw)
        {
            int counto = 0; // The count of pixels the print takes
            List<int> numberList = new List<int>();
            if (number == 0) { numberList.Add(0); }
            for (int i = 0; number > 0; i++)
            {
                numberList.Insert(0, number % 10);
                number /= 10;
            }
            for (int i = 0; i < numberList.Count; i++)
            {
                Sprites.drawSpriteOnCanvas(bitmap, numberSprites[numberList[i]].bitmap, (pos.x + i * 8 * scaleFactor, pos.y), scaleFactor, centeredDraw);
                counto += 8 * scaleFactor;
            }

            return counto;
        }
        public static int drawString(Bitmap bitmap, string stringo, (int x, int y) pos, int scaleFactor, bool centeredDraw, int letterHoverSpeed = 0, OneSentence sentence = null)
        {
            int counto = 0; // The count of pixels the print takes
            int printI = 0;
            int jMod = 0;
            for (int i = 0; i < stringo.Length; i++)
            {
                if (sentence != null && jMod < sentence.textWrappingIdx.Length && i == sentence.textWrappingIdx[jMod]) { printI = 0; jMod++; }
                Sprites.drawSpriteOnCanvas(bitmap, allCharacterSprites[stringo[i].ToString()].bitmap, (pos.x + printI * 7 * scaleFactor, pos.y + jMod * 12 + (letterHoverSpeed == 0 ? 0 : (int)(Sin(timeElapsed * 10 + i * letterHoverSpeed * 0.1f, 10) * 4.99f - 2))), scaleFactor, centeredDraw);
                counto += 8 * scaleFactor;
                printI++;
            }

            return counto;
        }
        public static string findSpritesPath(bool isPlantFrameSprite = false)
        {
            string filepath = currentDirectory;
            int foundo = 0;
            int idx = filepath.Length - 1;
            while (foundo < 2)
            {
                if (filepath[idx] == '\\') { filepath = filepath.Substring(0, idx); foundo++; }
                idx--;
            }
            return (filepath + $"\\Sprites" + (isPlantFrameSprite ? $"\\PlantFrameSprites" : ""));
        }
        public static void turnPngIntoString(string filename)
        {
            string filepath = findSpritesPath() + $"\\{filename}";
            turnPngIntoStringFromFilepath(filepath);
        }
        public static void turnPngIntoStringFromFilepath(string filepath)
        {
            if (!System.IO.File.Exists(filepath + ".png")) { return; }
            Bitmap bitmap = new Bitmap(filepath + ".png");
            (int, int) dimensions = (bitmap.Width, bitmap.Height);
            string firstLine = dimensions.Item1.ToString() + "*" + dimensions.Item2.ToString();
            List<Color> palette = new List<Color>();
            string thirdLine = "";
            for (int j = 0; j < dimensions.Item2; j++)
            {
                for (int i = 0; i < dimensions.Item1; i++)
                {
                    int colorIdx;
                    Color pixelColor = bitmap.GetPixel(i, j);
                    for (int k = 0; k < palette.Count; k++) { if (pixelColor == palette[k]) { colorIdx = k; goto afterTest; } }
                    colorIdx = palette.Count;
                    palette.Add(pixelColor);
                afterTest:;
                    thirdLine = thirdLine + colorIdx.ToString() + ";";
                }
            }
            string secondLine = "";
            for (int i = 0; i < palette.Count; i++)
            {
                secondLine = secondLine + palette[i].R.ToString() + ";";
                secondLine = secondLine + palette[i].G.ToString() + ";";
                secondLine = secondLine + palette[i].B.ToString() + ";";
                secondLine = secondLine + palette[i].A.ToString() + ";";
            }
            using (StreamWriter f = new StreamWriter(filepath + ".txt", false)) { f.Write(firstLine + "\n" + secondLine + "\n" + thirdLine); }
        }




        public static Color ColorFromHSV(double hue, double saturation, double value) // thanks Greg from stackoverflow
        {
            int hi = Convert.ToInt32(Math.Floor(hue / 60)) % 6;
            double f = hue / 60 - Math.Floor(hue / 60);

            value *= 255;
            int v = Convert.ToInt32(value);
            int p = Convert.ToInt32(value * (1 - saturation));
            int q = Convert.ToInt32(value * (1 - f * saturation));
            int t = Convert.ToInt32(value * (1 - (1 - f) * saturation));

            if (hi == 0)
                return Color.FromArgb(255, v, t, p);
            else if (hi == 1)
                return Color.FromArgb(255, q, v, p);
            else if (hi == 2)
                return Color.FromArgb(255, p, v, t);
            else if (hi == 3)
                return Color.FromArgb(255, p, q, v);
            else if (hi == 4)
                return Color.FromArgb(255, t, p, v);
            else
                return Color.FromArgb(255, v, p, q);
        }



        public static Bitmap makeLightBitmap(int smallRadius, (int radius, int r, int g, int b) col)
        {
            int radiusSq = (int)((smallRadius + 0.5f) * (smallRadius + 0.5f));
            int bigRadius2 = col.radius * 2;
            int bigRadiusSq = (int)((col.radius + 0.5f) * (col.radius + 0.5f));
            Bitmap bitmap = new Bitmap(bigRadius2 + 1, bigRadius2 + 1/*, PixelFormat.Format8bppIndexed*/); // size 0 : 1*1 bitmap
            int length2;
            Color color;
            Color semiTransparent = Color.FromArgb(128, col.r, col.g, col.b);
            Color transparent = Color.FromArgb(255, col.r, col.g, col.b);
            for (int i = 0; i < bigRadius2 + 1; i++)
            {
                for (int j = 0; j < bigRadius2 + 1; j++)
                {
                    length2 = (i - col.radius) * (i - col.radius) + (j - col.radius) * (j - col.radius);
                    if (length2 <= bigRadiusSq)
                    {
                        if (length2 <= radiusSq) { color = transparent; }
                        else { color = semiTransparent; }
                        bitmap.SetPixel(i, j, color);
                    }
                }
            }
            return bitmap;
        }



        // the unsafe shit is NOT MY CODE !!! Thank you davidtbernal (i think)     I mean I modifier it a lot so it now is but idk yeah idk
        public static unsafe Bitmap replaceColor(Bitmap bitmap, Color colorToReplace, Color replacement)    // only to set transparency !
        {
            BitmapData bData = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadWrite, bitmap.PixelFormat);

            byte bitsPerPixel = (byte)System.Drawing.Image.GetPixelFormatSize(bData.PixelFormat);
            byte* scan0 = (byte*)bData.Scan0.ToPointer();

            byte* data;
            for (int i = 0; i < bData.Height; ++i)
            {
                for (int j = 0; j < bData.Width; ++j)
                {
                    data = scan0 + i * bData.Stride + j * bitsPerPixel / 8;
                    if (data[0] == colorToReplace.B && data[1] == colorToReplace.G && data[2] == colorToReplace.R && data[3] == colorToReplace.A)
                    {
                        data[0] = replacement.B;
                        data[1] = replacement.G;
                        data[2] = replacement.R;
                        data[3] = replacement.A;
                    }
                }
            }

            bitmap.UnlockBits(bData);

            return bitmap;
        }
        public static unsafe Bitmap pasteBitmapTransparenciesOnBitmap(Bitmap receiver, List<(int x, int y, int radius, Color color)> bitmapPos, (int x, int y) camPos)    // only to set transparency !
        {
            BitmapData bData1 = receiver.LockBits(new Rectangle(0, 0, receiver.Width, receiver.Height), ImageLockMode.ReadWrite, receiver.PixelFormat);

            byte bitsPerPixel1 = (byte)System.Drawing.Image.GetPixelFormatSize(bData1.PixelFormat);
            byte* scan01 = (byte*)bData1.Scan0.ToPointer();

            byte* data1;
            byte* data2;
            (int x, int y) pos;
            Bitmap bitmapToPaste;
            foreach ((int x, int y, int radius, Color color) posot in bitmapPos)
            {
                bitmapToPaste = getLightBitmap(posot.color, posot.radius);

                BitmapData bData2 = bitmapToPaste.LockBits(new Rectangle(0, 0, bitmapToPaste.Width, bitmapToPaste.Height), ImageLockMode.ReadWrite, bitmapToPaste.PixelFormat);
                byte bitsPerPixel2 = (byte)System.Drawing.Image.GetPixelFormatSize(bData2.PixelFormat);
                byte* scan02 = (byte*)bData2.Scan0.ToPointer();

                (int x, int y) poso = (posot.x - posot.radius - camPos.x, posot.y - posot.radius - camPos.y);
                for (int i = 0; i < bData2.Height; ++i)
                {
                    for (int j = 0; j < bData2.Width; ++j)
                    {
                        pos = (poso.x + j, poso.y + i);
                        if (pos.x < 0 || pos.y < 0 || receiver.Width <= pos.x || receiver.Height <= pos.y) { continue; }
                        data1 = scan01 + pos.y * bData1.Stride + pos.x * bitsPerPixel1 / 8;
                        data2 = scan02 + i * bData2.Stride + j * bitsPerPixel2 / 8;
                        for (int k = 0; k < 3; k++) { data1[k] = Max(data1[k], (byte)(data2[3]*data2[k]*_1On255)); }
                        data1[3] = 255;
                    }
                }

                bitmapToPaste.UnlockBits(bData2);
            }

            receiver.UnlockBits(bData1);

            return receiver;
        }
        public static unsafe Bitmap pasteLightBitmapOnGameBitmap(Bitmap receiver, Bitmap bitmapToPaste)
        {
            BitmapData bData1 = receiver.LockBits(new Rectangle(0, 0, receiver.Width, receiver.Height), ImageLockMode.ReadWrite, receiver.PixelFormat);
            BitmapData bData2 = bitmapToPaste.LockBits(new Rectangle(0, 0, bitmapToPaste.Width, bitmapToPaste.Height), ImageLockMode.ReadWrite, bitmapToPaste.PixelFormat);

            byte bitsPerPixel1 = (byte)System.Drawing.Image.GetPixelFormatSize(bData1.PixelFormat);
            byte bitsPerPixel2 = (byte)System.Drawing.Image.GetPixelFormatSize(bData2.PixelFormat);
            byte* scan01 = (byte*)bData1.Scan0.ToPointer();
            byte* scan02 = (byte*)bData2.Scan0.ToPointer();

            byte* data1;
            byte* data2;
            for (int i = 0; i < bData2.Height; ++i)
            {
                for (int j = 0; j < bData2.Width; ++j)
                {
                    data1 = scan01 + i * bData1.Stride + j * bitsPerPixel1 / 8;
                    data2 = scan02 + i * bData2.Stride + j * bitsPerPixel2 / 8;
                    for (int k = 0; k < 3; k++)
                    {
                        // data1[k] = (byte)(100 + k*50);
                        data1[k] = (byte)(Min((int)data2[3], 1)*data1[k]*data2[k]*_1On255);
                    }
                }
            }

            receiver.UnlockBits(bData1);
            bitmapToPaste.UnlockBits(bData2);

            return receiver;
        }
        public static unsafe Bitmap setPixelButFaster(Bitmap bitmap, (int x, int y) pos, Color colorToDraw)
        {
            BitmapData bData = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadWrite, bitmap.PixelFormat);

            byte bitsPerPixel = (byte)System.Drawing.Image.GetPixelFormatSize(bData.PixelFormat);
            byte* scan0 = (byte*)bData.Scan0.ToPointer();

            byte* data;
            data = scan0 + pos.y * bData.Stride + pos.x * bitsPerPixel / 8;
            //data[0] = Max(colorToDraw.B, data[0]);   // idk why this was there
            //data[1] = Max(colorToDraw.G, data[1]);
            //data[2] = Max(colorToDraw.R, data[2]);
            //data[3] = Max(colorToDraw.A, data[3]);
            data[0] = colorToDraw.B;
            data[1] = colorToDraw.G;
            data[2] = colorToDraw.R;
            data[3] = colorToDraw.A;

            bitmap.UnlockBits(bData);

            return bitmap;
        }
        public static unsafe Color getPixelButFaster(Bitmap bitmap, (int x, int y) pos)
        {
            BitmapData bData = bitmap.LockBits(new Rectangle(0, 0, bitmap.Width, bitmap.Height), ImageLockMode.ReadWrite, bitmap.PixelFormat);

            byte bitsPerPixel = (byte)System.Drawing.Image.GetPixelFormatSize(bData.PixelFormat);
            byte* scan0 = (byte*)bData.Scan0.ToPointer();

            byte* data;
            data = scan0 + pos.y * bData.Stride + pos.x * bitsPerPixel / 8;
            bitmap.UnlockBits(bData);

            return Color.FromArgb(data[3], data[2], data[1], data[0]);
        }

        public static void drawRectangle(Bitmap receiver, Color color, (int x, int y) posToDraw, (int x, int y) size)  // This is just a copy from the one in Screens
        {
            using (var g = Graphics.FromImage(receiver))
            {
                g.FillRectangle(new SolidBrush(color), posToDraw.x, posToDraw.y, size.x, size.y);
            }
        }


        public static Bitmap getLightBitmap(Color color, int radius)
        {
            (int radius, int r, int g, int b) col = (radius, (int)((color.R * _1On17) * 17), (int)((color.G * _1On17) * 17), (int)((color.B * _1On17) * 17));
            if (lightBitmaps.ContainsKey(col)) { return lightBitmaps[col]; }
            else
            {
                lightBitmaps[col] = makeLightBitmap((int)(radius * 0.5f + 0.6f), col);
                return lightBitmaps[col];
            }
        }
        public static void makeLightBitmaps()
        {
            lightBitmaps = new Dictionary<(int, int, int, int), Bitmap>();
            /*for (int i = 0; i <= 20; i++)
            {
                lightBitmaps[i] = makeLightBitmap((int)(i*0.5f+0.6f), i);
            }*/
        }
        public static void makeBlackBitmap()
        {
            black32Bitmap = new Bitmap(32, 32);
            for (int i = 0; i < 32; i++)
            {
                for (int j = 0; j < 32; j++) { black32Bitmap.SetPixel(i, j, Color.Black); }
            }
            Color colortoSet = Color.FromArgb(128, 0, 80, 255);
            transBlue32Bitmap = new Bitmap(32, 32);
            for (int i = 0; i < 32; i++)
            {
                for (int j = 0; j < 32; j++) { transBlue32Bitmap.SetPixel(i, j, colortoSet); }
            }
        }
    }
}
