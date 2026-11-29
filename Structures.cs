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
using static Cave.Traits;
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
using static Cave.Villages;

namespace Cave
{
    public partial class Globals
    {
        public static string[] nameArray = new string[]
        {
                "ka",
                "ko",
                "ku",
                "ki",
                "ke",
                "ro",
                "ra",
                "re",
                "ru",
                "ri",
                "do",
                "da",
                "de",
                "du",
                "di",
                "va",
                "vo",
                "ve",
                "vu",
                "vi",
                "sa",
                "so",
                "se",
                "su",
                "si",
                "in",
                "on",
                "an",
                "en",
                "un",
        };
    }
    public class Structures
    {
        public class Structure
        {
            public Screens.Screen screen;
            public int id;
            public (int type, int subType, int subSubType) type;
            public StructureTraits traits;
            public long seed;
            public (int x, int y) pos;
            public (int x, int y) size = (0, 0);
            public string name = "";
            public bool isDynamic = false;
            public int state = 0;
            public Structure sisterStructure = null;
            public Dictionary<(int x, int y), (int type, int subType)> structureDict = new Dictionary<(int x, int y), (int type, int subType)>();
            public HashSet<(int x, int y)> chunkPresence = new HashSet<(int x, int y)>();
            public HashSet<(int x, int y)> megaChunkPresence = new HashSet<(int x, int y)>();

            public float timeAtBirth = -999;

            public OneAnimation animation = null;

            // loading and unloading management
            public bool isImmuneToUnloading = false;
            public bool isErasedFromTheWorld = false;   // serves both for deletion and when creating the structure if it's not valid and doesn't get added to the world

            protected Structure() { }   // for inheritance (for Nests)
            public Structure(Game game, StructureJson structureJson)
            {
                setAllStructureJsonVariables(game, structureJson);
                applyTraitsToStructure();
                if (isErasedFromTheWorld) { return; }

                findChunkPresence();
                addStructureToTheRightDictInTheScreen();

                if (structureJson.sis != -1)  // important to load here else infinite loop :(
                {
                    sisterStructure = game.getStructure(structureJson.sis);
                }
            }
            public void setAllStructureJsonVariables(Game game, StructureJson structureJson)
            {
                screen = game.getScreen(structureJson.dim);
                id = structureJson.id;
                if (screen.dynamicStructures.ContainsKey(id) || screen.inertStructures.ContainsKey(id)) { return; }

                type = structureJson.type;
                traits = getStructureTraits(type);
                isErasedFromTheWorld = structureJson.isE;
                seed = structureJson.seed;
                pos = structureJson.pos;
                size = structureJson.size;
                name = structureJson.name;
                timeAtBirth = structureJson.brth;
                state = structureJson.state;
                structureDict = arrayToFillstates(structureJson.fS);

                makeBitmap();
            }
            public Structure(Screens.Screen screenToPut, (int x, int y) posToPut, long seedToPut, (int type, int subType, int subSubType)? forceType, bool isPlayerGenerated = false, Dictionary<(int x, int y), (int type, int subType)> forceStructure = null)
            {
                seed = seedToPut;
                screen = screenToPut;
                pos = posToPut;
                id = currentStructureId;

                if (forceType != null) { type = forceType.Value; }
                else { type = findStructureType(); }
                traits = getStructureTraits(type);
                applyTraitsToStructure();
                testStructureVariation();

                if (isPlayerGenerated && forceStructure != null) { structureDict = forceStructure; }
                if (!isPlayerGenerated) { drawStructure(); } // contains imprintChunks()

                if (isErasedFromTheWorld) { return; }   // if the structure FAILED, don't do anything. Don't add it or anything else
                currentStructureId++;

                if (isPlayerGenerated) { return; } // if structure is player generated, don't save it and add to dicts YET
                saveStructure();
                addToMegaChunks();
                addStructureToTheRightDictInTheScreen();
            }
            public virtual void saveStructure()
            {
                JsonSerializer serializer = new JsonSerializer();
                serializer.Converters.Add(new JavaScriptDateTimeConverter());
                serializer.NullValueHandling = NullValueHandling.Ignore;

                StructureJson structureJson = new StructureJson(this);

                using (StreamWriter sw = new StreamWriter($"{currentDirectory}\\CaveData\\{screen.game.seed}\\StructureData\\{id}.json"))
                using (JsonWriter writer = new JsonTextWriter(sw))
                {
                    serializer.Serialize(writer, structureJson);
                }
            }
            public virtual int setClassTypeInJson() { return 0; }
            public void applyTraitsToStructure()
            {
                isDynamic = traits.isDynamic;
            }
            public bool testStructureVariation()
            {
                if (traits.biomeVariationByType != null)
                {
                    BiomeTraits biomeTraits = screen.getChunkFromChunkPos(pos, true).biomeIndex[PosMod(pos.x), PosMod(pos.y)][0].traits;
                    if (traits.biomeVariationByType.ContainsKey(biomeTraits.type)) { variateStructure(traits.biomeVariationByType[biomeTraits.type]); return true; }
                }
                if (traits.biomeVariationByCharacteristic != null)
                {
                    foreach (string characteristic in screen.getChunkFromChunkPos(pos, true).biomeIndex[PosMod(pos.x), PosMod(pos.y)][0].traits.characteristics)
                    {
                        if (traits.biomeVariationByCharacteristic.ContainsKey(characteristic)) { variateStructure(traits.biomeVariationByCharacteristic[characteristic]); return true; }
                    }
                }
                return false;
            }
            public void variateStructure((int type, int subType, int subSubType) newType)
            {
                type = newType;
                traits = getStructureTraits(type);
                applyTraitsToStructure();
                testStructureVariation();
            }
            public (int type, int subType, int subSubType) findStructureType()
            {
                int seedo = Abs((int)(seed % 79461537)) % 200;
                if (seedo < 50) { type = (1, 0, 0); }       // cubeAmalgam
                else if (seedo < 150) { type = (2, 0, 0); } // circularBlade
                else { type = (2, 1, 0); }                  // star 
                return type;
            }
            public void addStructureToTheRightDictInTheScreen()
            {
                if (isDynamic)
                {
                    screen.dynamicStructures[id] = this;
                    foreach ((int, int) chunkPos in chunkPresence) { screen.getChunkFromChunkPos(chunkPos, false); }
                    isImmuneToUnloading = false;
                }
                else { screen.inertStructures[id] = this; }
            }
            public void findChunkPresence()
            {
                chunkPresence = new HashSet<(int x, int y)>();
                foreach ((int x, int y) posToTest in structureDict.Keys) { chunkPresence.Add(ChunkIdx(posToTest)); }
                megaChunkPresence = new HashSet<(int x, int y)>();
                foreach ((int x, int y) poso in chunkPresence) { megaChunkPresence.Add(MegaChunkIdxFromChunkPos(poso)); }
            }
            public bool drawLakeNew() // thank you papa still for base code <3
            {
                BiomeTraits biomeTraitsFirst = screen.getChunkFromPixelPos(pos).biomeIndex[PosMod(pos.x), PosMod(pos.y)][0].traits;
                bool inverted = biomeTraitsFirst.invertedLakes;
                int invInt = inverted ? 1 : -1;

                (int x, int y) posToTest;
                TileTraits tile = screen.getTileContent(pos);
                if (inverted ? !tile.isLiquid : !tile.isAir) { return false; } // if start tile isn't empty, fail

                (int type, int subType) forceType = (0, 0);

                int modY = invInt;
                int modX = 0;
                int count = 0;
                while (true) // go down (can flow left/right) until finding a solid tile.
                {
                    if (count > 96) { return false; } // If moved more than 96 tiles, fail
                    tile = screen.getTileContent((pos.x + modX, pos.y + modY));
                    if (inverted ? tile.isAir : tile.isLiquid) { forceType = tile.type; return false; } // for now if it bumps into already present liquid, do not try to extend the lake... might change in ze futur
                    if (inverted ? tile.isLiquid : tile.isAir) { modY += invInt; count++; }
                    else if (!screen.getTileContent((pos.x + modX - 1, pos.y + modY)).isSolid && screen.getTileContent((pos.x + modX - 1, pos.y + modY - invInt)).isAir) { modX--; count++; }
                    else if (!screen.getTileContent((pos.x + modX + 1, pos.y + modY)).isSolid && screen.getTileContent((pos.x + modX + 1, pos.y + modY - invInt)).isAir) { modX++; count++; }
                    else { break; } // Wait a minute. The thing on top is USELESS in the case of going right ?? like it goes right by 1, then left by 1, infinitely... zamn...
                }
                posToTest = (pos.x + modX, pos.y + modY - invInt); // because uh this one was solid lol so need to fill the one ABOVE it
                int currentY = posToTest.y;

                BiomeTraits biomeTraits = screen.getChunkFromPixelPos(posToTest).biomeIndex[PosMod(posToTest.x), PosMod(posToTest.y)][0].traits;
                (int type, int subType) material = biomeTraits.lakeType;

                long seedo = seed % 79461537;
                int howManyTilesToFill = 1 + Min((int)(seedo % biomeTraitsFirst.lakeSize.maxTiles), (int)(seedo % (biomeTraitsFirst.lakeSize.maxTiles + 211)));
                if (false && seedo % 250 == 0) { howManyTilesToFill += 3000; }  // Has been set as false as when making village update it started throwing stack overflows around for some reason (maybe Chunk size increased due to fore/background
                else if (seedo % 50 == 0) { howManyTilesToFill += 1500; }

                int[] tilesFilled = new int[] { 0, howManyTilesToFill }; // just a way to update the amount of tiles filled recursively not to go too high lolol. 2nd is maximum not to go over.
                Dictionary<(int x, int y), Chunk> chunkDict = new Dictionary<(int x, int y), Chunk>();
                Dictionary<(int x, int y), bool> tilesToFill = new Dictionary<(int x, int y), bool>(); // All tiles added there WILL be filled after no matter what
                Dictionary<(int x, int y), bool> newTilesToFill = new Dictionary<(int x, int y), bool> { { posToTest, false } }; // New layer of tiles to fill tested this iteration. True means will be added to tilesToFill if the layer is valid, False means it will be tested next row (y was too high)
                Dictionary<(int x, int y), bool> babyNewTilesToFill; // baby dict. Will become the new newTilesToFill after. Goo goo ga ga
                bool proceed = true;
                int lakeHeight = -1;    // due to code below it's NORMAL that's it's -1, to have the correct height !!
                while (proceed && newTilesToFill.Count > 0) // until he gets a STOP by a floodPixel that bumped into a liquid tile or he filled too much, he continues filling new rows
                {
                    babyNewTilesToFill = new Dictionary<(int x, int y), bool>();
                    foreach ((int x, int y) key in newTilesToFill.Keys)
                    {
                        if (newTilesToFill[key]) { tilesToFill[key] = true; }
                        else { proceed = proceed && floodPixel(key, currentY, biomeTraits.invertedLakes, biomeTraits.invertedLakes, tilesToFill, babyNewTilesToFill, chunkDict, tilesFilled); }
                    }
                    newTilesToFill = babyNewTilesToFill;
                    currentY -= invInt;
                    lakeHeight++;
                }
                if (lakeHeight < biomeTraitsFirst.lakeSize.minHeight && tilesToFill.Count > 0)   // check again if lake too low in height, as it might actually be high enough ! Because lakeHeight is the minimum, as if it floods under the 1st flood point it's not counter as height !
                {
                    int mini = getRandomKey(tilesToFill).y;
                    int maxi = mini;
                    foreach ((int x, int y) poso in tilesToFill.Keys) { mini = Min(mini, poso.y); maxi = Max(maxi, poso.y); }
                    lakeHeight = maxi - mini + 1;
                }
                if (tilesToFill.Count < biomeTraitsFirst.lakeSize.minTiles || lakeHeight < biomeTraitsFirst.lakeSize.minHeight) { return false; } // No laketches ?

                seedo = LCGyNeg(LCGxNeg(seedo));
                if (material == (0, 0)) { } // to not replace accidentally air by smth else lmfao
                else if (seedo % 1000 == 0) { material = (-1, 0); }
                else if (seedo % 1000 < 4) { material = (-3, 0); }

                foreach ((int x, int y) poso in tilesToFill.Keys) { structureDict[poso] = material; }

                name = "";
                int syllables = 2 + Min((int)(seedo % 13), (int)(seedo % 3));
                for (int i = 0; i < syllables; i++)
                {
                    name += nameArray[seedo % nameArray.Length];
                    seedo = LCGz(seedo);
                }

                return true;
            }
            bool floodPixel((int x, int y) pos, int maxY, bool inverted, bool isAirLake, Dictionary<(int x, int y), bool> tilesToFill, Dictionary<(int x, int y), bool> newTilesToFill, Dictionary<(int x, int y), Chunk> chunkDict, int[] tilesFilled)
            {
                if (tilesToFill.ContainsKey(pos) || newTilesToFill.ContainsKey(pos)) { return true; } // already tried to filled this one, don't try to fill it but continue the fill
                if (tilesFilled[0] > tilesFilled[1]) { return false; } // lake tooo biiig, ABORT ABORT

                Chunk chunkToTest = screen.getChunkFromPixelPos(pos, true, false, extraDict:chunkDict);
                TileTraits traits = chunkToTest.fillStates[PosMod(pos.x), PosMod(pos.y)];

                if (isAirLake ? traits.isAir : traits.isLiquid) { return false; } // bumped on a liquid tile, ABORT ABORT
                if (isAirLake ? traits.isLiquid : traits.isAir)
                {
                    if (inverted ? pos.y >= maxY : pos.y <= maxY) { newTilesToFill[pos] = true; }
                    else { newTilesToFill[pos] = false; return true; } // if too high, keep it as a test for later but don't fill it and try neighbours YET
                    tilesFilled[0]++;
                    return 
                    floodPixel((pos.x - 1, pos.y), maxY, inverted, isAirLake, tilesToFill, newTilesToFill, chunkDict, tilesFilled) &&
                    floodPixel((pos.x + 1, pos.y), maxY, inverted, isAirLake, tilesToFill, newTilesToFill, chunkDict, tilesFilled) &&
                    floodPixel((pos.x, pos.y - 1), maxY, inverted, isAirLake, tilesToFill, newTilesToFill, chunkDict, tilesFilled) &&
                    floodPixel((pos.x, pos.y + 1), maxY, inverted, isAirLake, tilesToFill, newTilesToFill, chunkDict, tilesFilled);
                }
                return true; // return true even if fill not worked, just stop if tile is liquid or if filled too much
            }
            public void drawStructure()
            {
                long seedo = seed % 79461537;
                name = "";
                int syllables = 2 + Min((int)(seedo % 13), (int)(seedo % 3));
                for (int i = 0; i < syllables; i++)
                {
                    name += nameArray[seedo % nameArray.Length];
                    seedo = LCGz(seedo);
                }

                bool success;
                if (type.type == 0) { success = drawLakeNew(); }
                else if (type == (1, 0, 0)) { success = cubeAmalgam(); }
                else if (type == (2, 0, 0)) { success = sawBlade(); }
                else if (type == (2, 1, 0)) { success = star(); }
                else { success = false; }   // if not in these structure is not validated

                if (success)
                {
                    findChunkPresence();
                    imprintChunks(); 
                }
                else { isErasedFromTheWorld = true; }
            }
            public (int type, int subType) getFillType()
            {
                (int x, int y) fillType = traits.baseFillType;
                BiomeTraits mainStructureChunkBiomeTraits = screen.getChunkFromPixelPos(pos, true, false).biomeIndex[PosMod(pos.x), PosMod(pos.y)][0].traits;
                if (traits.biomeDependantFillType != null && traits.biomeDependantFillType.ContainsKey(mainStructureChunkBiomeTraits.type)) { fillType = traits.biomeDependantFillType[mainStructureChunkBiomeTraits.type]; }
                else if (traits.dimensionDependantFillType != null && !screen.isMonoBiome && traits.dimensionDependantFillType.ContainsKey(screen.type)) { fillType = traits.dimensionDependantFillType[screen.type]; }
                else if (traits.takeBiomeTileTypeAsFillType) { fillType = mainStructureChunkBiomeTraits.realTileTypeForStructures; }
                return fillType;
            }
            public void initAfterStructureValidated()
            {
                if (type.type == 3) { portal(); }
                timeAtBirth = timeElapsed;

                findChunkPresence();
                imprintChunks();

                saveStructure();
                addToMegaChunks();
                addStructureToTheRightDictInTheScreen();
            }
            public void addToMegaChunks()
            {
                MegaChunk megaChunk;
                foreach ((int x, int y) pos in megaChunkPresence)
                {
                    megaChunk = screen.getMegaChunkFromMegaPos(pos);
                    if (!megaChunk.structures.Contains(id)) // should always be the case but whatever
                    {
                        megaChunk.structures.Add(id);
                        screen.megaChunksToSave.Add(pos);
                        (int dim, int x, int y) location = (megaChunk.screen.id, pos.x, pos.y);
                        if (!screen.game.structureGenerationLogsStructureUpdateCount.ContainsKey(location)) { screen.game.structureGenerationLogsStructureUpdateCount[location] = 0; }
                        screen.game.structureGenerationLogsStructureUpdateCount[location] += 1;
                    }
                }
            }
            public bool cubeAmalgam()
            {
                (int x, int y) typeToFill = getFillType();
                size = ((int)(seed % 5) + 1, (int)(LCGxPos(seed) % 5) + 1);
                int squaresToDig = (int)(seed % (10 + (size.x * size.y))) + (int)(size.x * size.y * 0.2f) + 1;
                long seedoX = seed;
                long seedoY = seed;

                (int x, int y) posToTest;
                for (int gu = 0; gu < squaresToDig; gu++)
                {
                    seedoX = LCGxNeg(seedoX);
                    seedoY = LCGyNeg(seedoY);
                    int sizo = (int)((LCGxNeg(seedoY)) % 7 + 7) % 7 + 1;
                    int centerX = (int)(pos.x + sizo + seedoX % (size.x * 32 - 2 * sizo));
                    int centerY = (int)(pos.y + sizo + seedoY % (size.y * 32 - 2 * sizo));
                    for (int i = -sizo; i <= sizo; i++)
                    {
                        for (int j = -sizo; j <= sizo; j++)
                        {
                            posToTest = (centerX + i, centerY + j);
                            if (Abs(i) == sizo || Abs(j) == sizo) { structureDict[posToTest] = typeToFill; }
                            else { structureDict[posToTest] = (0, 0); }
                        }
                    }
                }
                return true;
            }
            public bool sawBlade()
            {
                (int x, int y) typeToFill = getFillType();
                int sizeX = (int)(seed % 5) + 1;
                size = (sizeX, sizeX);

                int angleOfShape = (int)LCGz(seed) % 360;
                (int x, int y) posToTest;

                for (int i = -size.x * 16; i < size.x * 16; i++)
                {
                    for (int j = -size.y * 16; j < size.y * 16; j++)
                    {
                        int angleMod = (int)(Math.Atan2(i, j) * 180 / Math.PI);
                        int angle = (3600 + angleOfShape - angleMod) % 360;
                        float distance = (float)Math.Sqrt(i * i + j * j);

                        float sizo = (size.x * (8 - sawBladeSeesaw(angle, 72) * 0.1f));

                        if (distance < sizo)
                        {
                            structureDict[(pos.x + i, pos.y + j)] = (0, 0);
                            //outline
                            foreach ((int x, int y) mod in neighbourArray)
                            {
                                posToTest = (pos.x + i + mod.x, pos.y + j + mod.y);
                                if (!structureDict.ContainsKey(posToTest))
                                {
                                    structureDict[posToTest] = typeToFill;
                                }
                            }
                        }
                    }
                }
                // lil X thingy in the middle
                structureDict[(pos.x, pos.y)] = typeToFill;
                foreach ((int x, int y) mod in diagArray)
                {
                    structureDict[(pos.x + mod.x, pos.y + mod.y)] = typeToFill;
                }
                return true;
            }
            public bool star()
            {
                (int x, int y) typeToFill = getFillType();
                int sizeX = (int)(seed % 5) + 1;
                size = (sizeX, sizeX);

                int angleOfShape = (int)LCGz(seed) % 360;
                (int x, int y) posToTest;

                for (int i = -size.x * 16; i < size.x * 16; i++)
                {
                    for (int j = -size.y * 16; j < size.y * 16; j++)
                    {
                        int angleMod = (int)(Math.Atan2(i, j) * 180 / Math.PI);
                        int angle = (3600 + angleOfShape - angleMod) % 360;
                        float distance = (float)Math.Sqrt(i * i + j * j);

                        float sizo = (size.x * (8 - Seesaw(angle, 72) * 0.1f));

                        if (distance < sizo)
                        {
                            structureDict[(pos.x + i, pos.y + j)] = (0, 0);
                            //outline
                            foreach ((int x, int y) mod in neighbourArray)
                            {
                                posToTest = (pos.x + i + mod.x, pos.y + j + mod.y);
                                if (!structureDict.ContainsKey(posToTest))
                                {
                                    structureDict[posToTest] = typeToFill;
                                }
                            }
                        }
                    }
                }
                return true;
            }
            public void portal()
            {
                isDynamic = true;
                if (type.subSubType == 0)
                {
                    for (int i = -2; i <= 2; i++)
                    {
                        for (int j = -2; j <= 2; j++)
                        {
                            if (Abs(i) == Abs(j) && Abs(i) == 2) { continue; }
                            structureDict[(pos.x + i, pos.y + j)] = (0, 0);
                        }
                    }
                    new Particle(screen, pos, pos, (1, 4, 0));
                    Screens.Screen livingDimensionScreen;
                    if (screen.game.livingDimensionId == -1) { livingDimensionScreen = screen.game.loadDimension(currentDimensionId, false, false, 2, 0); }
                    else { livingDimensionScreen = screen.game.loadDimension(screen.game.livingDimensionId); }
                    Structure sister = new Structure(livingDimensionScreen, pos, seed, (3, 0, 1), true);
                    screen.game.structuresToAdd[sister.id] = sister;
                    sisterStructure = sister;
                    sister.sisterStructure = this;
                }
                else
                {
                    for (int i = -4; i <= 4; i++)
                    {
                        for (int j = -5; j <= 3; j++)
                        {
                            float dist = Distance((i, j), (0, -1));
                            if (dist > 4.5f) { continue; }
                            if (dist > 3.5f) { structureDict[(pos.x + i, pos.y + j)] = (4, 0); }
                            else { structureDict[(pos.x + i, pos.y + j)] = (0, 0); }
                        }
                    }
                    imprintChunks();
                    structureDict = new Dictionary<(int x, int y), (int type, int subType)>();
                    for (int i = -2; i <= 2; i++)
                    {
                        for (int j = -2; j <= 2; j++)
                        {
                            if (Abs(i) == Abs(j) && Abs(i) == 2) { continue; }
                            structureDict[(pos.x + i, pos.y + j)] = (0, 0);
                        }
                    }
                }
                makeBitmap();
            }
            public virtual void moveStructure() // it's not actually moving but whatever lmfao
            {
                if (type.type == 3)
                {
                    if (state == 0)
                    {
                        if (rand.Next(3) == 0 || timeElapsed > 3 + timeAtBirth)
                        {
                            ((int x, int y) pos, bool success) result = tryRandomConversion((-6, 0), (-6, 1));
                            if (result.success) { new Particle(screen, result.pos, this.pos, (2, -6, 0)); }
                        }
                        if (!structureDict.Values.Contains((-6, 0))) { state = 1; }
                    }
                    else
                    {
                        (int x, int y) pos = structureDict.Keys.ToArray()[rand.Next(structureDict.Count)];
                        (int type, int subType) material = structureDict[pos];
                        if (material.type == -6)
                        {
                            new Particle(screen, pos, this.pos, (2, material.type, material.subType));
                        }
                    }
                    tryTeleportation();
                }
                // add time at birth for structs, for portal, make it so when it's created tiles around the portal disappear in like 2-3 seconds,
                // then blood particles start moving from the blood, going to the center position, agregate into a portal. The blood particles come continiously from the portal
                // even after it's been created, but there's a lot more at the start. After the portal is done it can be used.
            }
            public virtual void addEntityToStructure(Entity entity)
            {
                return; // lol
            }
            public virtual void removeReferenceFromAllEntitiesDueToUnloading() { return; }  // not perfect but ehhhhh...
            public virtual Nest getItselfAsNest() { return null; }          // not perfect but ehhhhh... for debug
            public virtual Village getItselfAsVillage() { return null; }    // not perfect but ehhhhh... for debug
            public virtual House getItselfAsHouse() { return null; }        // not perfect but ehhhhh... for debug
            public void tryTeleportation()
            {
                int idToTeleportTo = sisterStructure.screen.id;
                foreach (Entity entity in screen.activeEntities.Values)
                {
                    int diffX = Abs(entity.posX - pos.x);
                    int diffY = Abs(entity.posY - pos.y);
                    if (diffX <= 2 && diffY <= 2 && structureDict.ContainsKey((entity.posX, entity.posY))) // if inside the portal.
                    {
                        if (entity.timeAtLastTeleportation + 1 > timeElapsed) // do not TP if last TP was less than 1 second ago
                        {
                            if (entity.timeAtLastTeleportation + 0.5f > timeElapsed) { entity.timeAtLastTeleportation = timeElapsed; } // if last TP was less than 1/2 second ago, reinitialize timer (so entity needs to stay out of the portal for 0.5s to be able to teleport again, to not get stuck in a loop)
                            continue;
                        }
                        entity.teleport((entity.posX, entity.posY), idToTeleportTo);
                    }
                }
                foreach (Player player in screen.game.playerList)
                {
                    if (player.screen != screen) { continue; }
                    int diffX = Abs(player.posX - pos.x);
                    int diffY = Abs(player.posY - pos.y);
                    if (diffX <= 2 && diffY <= 2 && structureDict.ContainsKey((player.posX, player.posY))) // if inside the portal.
                    {
                        if (player.timeAtLastTeleportation + 1 > timeElapsed) // do not TP if last TP was less than 1 second ago
                        {
                            if (player.timeAtLastTeleportation + 0.5f > timeElapsed) { player.timeAtLastTeleportation = timeElapsed; } // if last TP was less than 1/2 second ago, reinitialize timer (so entity needs to stay out of the portal for 0.5s to be able to teleport again, to not get stuck in a loop)
                            continue;
                        }
                        player.teleport((player.posX, player.posY), idToTeleportTo);
                    }
                }

                screen.addRemoveEntities();
            }
            public ((int x, int y) pos, bool success) tryRandomConversion((int type, int subType) typeToConvert, (int type, int subType) newType)
            {
                (int x, int y) pos = structureDict.Keys.ToArray()[rand.Next(structureDict.Count)];
                (int type, int subType) material = structureDict[pos];
                if (material == typeToConvert)
                {
                    structureDict[pos] = newType;
                    screen.setTileContent(pos, newType);
                    return ((pos.x, pos.y), true);
                }
                return ((0, 0), false);
            }
            public void imprintChunks()
            {
                HashSet<Chunk> chunkSet = new HashSet<Chunk>();
                Chunk chunkToTest;
                
                foreach ((int x, int y) chunkPos in chunkPresence)
                {
                    chunkToTest = screen.getChunkFromChunkPos(chunkPos, true, false);
                    chunkSet.Add(chunkToTest);
                    if (chunkToTest.nonReplacableTiles is null && chunkToTest.maturity < 2) { chunkToTest.nonReplacableTiles = new HashSet<(int x, int y)>(); }
                }

                foreach ((int x, int y) posToTest in structureDict.Keys)
                {
                    chunkToTest = screen.getChunkFromPixelPos(posToTest, true, false);
                    chunkToTest.fillStates[PosMod(posToTest.x), PosMod(posToTest.y)] = getTileTraits(structureDict[posToTest]);
                    if (chunkToTest.nonReplacableTiles != null) { chunkToTest.nonReplacableTiles.Add((PosMod(posToTest.x), PosMod(posToTest.y))); }
                    chunkToTest.modificationCount = 1;
                    chunkToTest.findTileColor(PosMod(posToTest.x), PosMod(posToTest.y));
                }

                foreach (Chunk chunk in chunkSet) { saveChunk(chunk); }
            }
            public void EraseFromTheWorld()
            {
                if (isErasedFromTheWorld) { return; }
                foreach ((int x, int y) pos in megaChunkPresence)
                {
                    MegaChunk megaChunk = screen.getMegaChunkFromMegaPos(pos);
                    megaChunk.structures.Remove(id);
                    saveMegaChunk(megaChunk);
                }
                if (screen.dynamicStructures.ContainsKey(id)) { screen.dynamicStructures.Remove(id); }
                isErasedFromTheWorld = true;
                saveStructure();
                if (sisterStructure != null) { sisterStructure.EraseFromTheWorld(); }
            }
            public void makeBitmap()    // not actually makebitmap but whatever
            {
                if (type.type == 3) { animation = livingPortalAnimation; }
                else { animation = null; }
            }
        }
        public static bool testForBloodAltar(Screens.Screen screen, (int x, int y) startPos)
        {
            Dictionary<(int x, int y), (int type, int subType)> dicto = new Dictionary<(int x, int y), (int type, int subType)>();

            (int x, int y) posToTest;
            TileTraits tile = screen.getTileContent(startPos);
            if (tile.type != (4, 0)) { return false; } // if start tile isn't fleshTile, fail
            dicto[startPos] = (0, 0);

            foreach ((int x, int y) mod in directionPositionArray)
            {
                posToTest = (startPos.x + mod.x, startPos.y + mod.y);
                if (!screen.getChunkFromPixelPos(posToTest).fillStates[PosMod(posToTest.x), PosMod(posToTest.y)].isAir) { return false; }
            }

            int count = 1;
            while (true) // go down until finding a blood tile.
            {
                if (count > 12) { return false; } // If went down more than 5 tiles, fail
                posToTest = (startPos.x, startPos.y - count);
                tile = screen.getTileContent(posToTest);
                if (!tile.isAir)
                {
                    if (tile.type == (-6, 0)) // if bumps on blood tile, proceed
                    {
                        dicto[posToTest] = tile.type;
                        break;
                    }
                    else { return false; } // if bumps on a tile other than air or blood, fail
                }
                count++;
            }
            if (count < 5) { return false; }

            (bool left, bool right) validity = (false, false);
            count = 1; // Length of the blood pool. 1 at first because blood tile it bumped on needs to be counted
            int currentX = 1;

            while (validity != (true, true) && count <= 15)
            {
                if (!validity.left)
                {
                    tile = screen.getTileContent((posToTest.x - currentX, posToTest.y));
                    if (tile.type == (-6, 0)) // if blood :
                    {
                        if (screen.getTileContent((posToTest.x - currentX, posToTest.y - 1)).type != (1, 1)) { return false; } // test if tile under it is denseRock (if not fail)
                        if (!screen.getTileContent((posToTest.x - currentX, posToTest.y + 1)).isAir) { return false; } // test if tile over it is air (if not fail)
                        dicto.Add((posToTest.x - currentX, posToTest.y - 1), (1, 1));
                        dicto.Add((posToTest.x - currentX, posToTest.y + 1), (0, 0));
                        count++;
                    }
                    else if (tile.type == (1, 1)) { validity = (true, validity.right); } // if dense rock, continue and stop testing on the left (no blood so don't count it)
                    else { return false; } // if other than dense rock or blood, fail
                    dicto.Add((posToTest.x - currentX, posToTest.y), tile.type);
                }
                if (!validity.right)
                {
                    tile = screen.getTileContent((posToTest.x + currentX, posToTest.y));
                    if (tile.type == (-6, 0)) // if blood :
                    {
                        if (screen.getTileContent((posToTest.x - currentX, posToTest.y - 1)).type != (1, 1)) { return false; } // test if tile under it is denseRock (if not fail)
                        if (!screen.getTileContent((posToTest.x - currentX, posToTest.y + 1)).isAir) { return false; } // test if tile over it is air (if not fail)
                        dicto.Add((posToTest.x + currentX, posToTest.y - 1), (1, 1));
                        dicto.Add((posToTest.x + currentX, posToTest.y + 1), (0, 0));
                        count++;
                    }
                    else if (tile.type == (1, 1)) { validity = (validity.left, true); } // if dense rock, continue and stop testing on the right (no blood so don't count it)
                    else { return false; } // if other than dense rock or blood, fail
                    dicto.Add((posToTest.x + currentX, posToTest.y), tile.type);
                }
                currentX++;
            }
            if (count < 3 || count > 15) { return false; } // if blood pool is longer than 15 tiles, fail... bro it's too long lol stop trolling

            // AFTER THIS, THE BLOOD ALTAR IS CONSIDERED VALID AND THE STRUCTURE WILL BE GENERATED

            Structure altar = new Structure(screen, startPos, 0, (3, 0, 0), true, dicto);
            screen.game.structuresToAdd[altar.id] = altar;

            return true; // blood altar is valid ! yay ! that was suprisingly easy to do. now test if bugs (i hope not i hate bunny (it's a joke i love bunnies yay !))
        }
    }
}
