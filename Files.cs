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
using static Cave.Traits;
using static Cave.Dialogues;
using static Cave.Villages;

namespace Cave
{
    public class Files
    {
        public class SettingsJson
        {
            public int nestId;
            public int entityId;
            public int plantId;
            public int structureId;
            public int dimensionId;
            public float time;
            public PlayerJson player;
            public int livingDimensionId;
            public SettingsJson(Game game)
            {
                time = timeElapsed;
                plantId = currentPlantId;
                dimensionId = currentDimensionId;
                entityId = currentEntityId;
                structureId = currentStructureId;
                player = new PlayerJson(game.playerList[0]);
            }
            public SettingsJson() { }
        }
        public class DimensionJson
        {
            public long seed;
            public int id;
            public (int biome, int subBiome) type;
            public bool isMono;
            public DimensionJson(Screens.Screen screen)
            {
                seed = screen.seed;
                id = screen.id;
                type = screen.type;
                isMono = screen.isMonoBiome;
            }
            public DimensionJson() { }
        }
        public class MegaChunk
        {
            public (int x, int y) pos;
            public bool doneGeneratingStructures = false;
            public List<(int x, int y, long seed, (int type, int subType, int subSubType)? forceType)> structuresLeftToGenerate;
            public List<int> structures = new List<int>();
            [NonSerialized] public bool isImmuneToUnloading = false;
            [NonSerialized] public Screens.Screen screen;
            public MegaChunk(Screens.Screen screenToPut, (int x, int y) posToPut)
            {
                pos = posToPut;
                screen = screenToPut;
            }
            public MegaChunk() { }
            public bool generateStructuresInTheBackground() // returns true if done generating
            {
                if (doneGeneratingStructures) { return true; }
                if (structuresLeftToGenerate == null) { createStructuresToGenerate(); }
                for (int i = 0; i < 1; i++)
                {
                    if (generateNextStructure()) { doneGeneratingStructures = true; break; }
                }
                saveMegaChunk(this);
                return doneGeneratingStructures;
            }
            public void promoteFromExtraToFullyLoaded() // Load all stuff in it (structures/nest -> and so their chunks if they're dynamic)
            {
                if (!doneGeneratingStructures)
                {
                    if (structuresLeftToGenerate == null) { createStructuresToGenerate(); }
                    forceGenerateAllStructures();
                    saveMegaChunk(this);
                }
                if (loadAllStructures()) { saveMegaChunk(this); }
            }
            public void unloadAllNestsAndStructuresAndChunks(HashSet<(int x, int y)> chunksToRemove)
            {
                (int x, int y) playerPos = (ChunkIdx(screen.game.playerList[0].posX), ChunkIdx(screen.game.playerList[0].posY));
                Structure structure;
                foreach (int structureId in structures)
                {
                    if (screen.dynamicStructures.ContainsKey(structureId))
                    {
                        structure = screen.dynamicStructures[structureId];
                        structure.isImmuneToUnloading = false;
                        structure.saveStructure();
                        structure.removeReferenceFromAllEntitiesDueToUnloading();
                        foreach ((int x, int y) pososo in screen.dynamicStructures[structureId].chunkPresence) // this unloads the chunks in nests that are getting unloaded, as the magachunk would get reloaded again if not as they wouldn't be counted as nest loaded chunks anymore
                        {
                            if (Distance(pososo, playerPos) * 32 > 1.6f * screen.game.effectiveRadius) { chunksToRemove.Add(pososo); }
                        }
                        screen.dynamicStructures.Remove(structureId);
                    }
                    if (screen.inertStructures.ContainsKey(structureId)) { screen.inertStructures.Remove(structureId); }
                }
            }
            public bool loadAllStructures()
            {
                bool triedLoadingErasedStructures = false;
                List<int> structuresToRemove = new List<int>();
                Structure structure;
                foreach (int structureId in structures)
                {
                    if (screen.inertStructures.ContainsKey(structureId) || screen.dynamicStructures.ContainsKey(structureId)) { continue; }  // don't load if already in the dicts
                    structure = loadStructure(screen.game, structureId); // loadStructure already adds the structure to the right dicto so no need to do it here
                    if (structure.isErasedFromTheWorld)
                    {

                        triedLoadingErasedStructures = true;    // This happens if structures were incorrectly deleted from MegaChunks. Not a big deal as this takes care of it, but still indicative of a problem somewhere
                        structuresToRemove.Add(structureId);
                    }
                }
                foreach (int structureId in structuresToRemove) { structures.Remove(structureId); }
                return triedLoadingErasedStructures;
            }
            public void forceGenerateAllStructures() { while (!generateNextStructure()) ; doneGeneratingStructures = true; }
            public bool generateNextStructure() // we assume that structuresLeftToGenerate is not null. Returns true is the megaChunk has generated all the structures it needed and is now complete
            {
                if (structuresLeftToGenerate.Count == 0) { structuresLeftToGenerate = null; return true; }
                (int x, int y, long seed, (int type, int subType, int subSubType)? forceType) item = structuresLeftToGenerate[0];
                structuresLeftToGenerate.RemoveAt(0);
                if (item.forceType is null) { new Structure(screen, (item.x, item.y), item.seed, null); return false; }
                StructureTraits structureTraits = getStructureTraits(item.forceType.Value);
                if (structureTraits.isHouse) { new House(screen, (item.x, item.y), item.seed, item.forceType.Value); }
                else if (structureTraits.isVillage) { new Village(screen, (item.x, item.y), item.seed, item.forceType.Value); }
                else if (structureTraits.isNest) { new Nest(screen, (item.x, item.y), item.seed, item.forceType.Value); }
                else { new Structure(screen, (item.x, item.y), item.seed, item.forceType); return false; }
                return false;
            }
            public void createStructuresToGenerate()
            {
                structuresLeftToGenerate = new List<(int x, int y, long seed, (int type, int subType, int subSubType)? forceType)>();
                if (loadStructuresYesOrNo)
                {
                    int validatedStructureCount = 0;
                    int totalStructureTestedCount = 0;

                    long seed = LCGxy((pos, screen.id), screen.seed);   // the screen.id might cause stupid shite l8r. . . .. such as dimensions varying depending on ID ?? which might be something good actually idk ??
                    if (seed > 0) {; }

                    createOneStructuresToGenerate(seed, null, spawnNormalStructures ? (int)(seed % 3 + 1) : 0, ref totalStructureTestedCount);
                    createOneStructuresToGenerate(seed, (0, 0, 0), spawnLakes ? (int)(15 + seed % 150) : 0, ref totalStructureTestedCount);
                    createOneStructuresToGenerate(seed, (5, 0, 0), spawnVillages ? Max(0, (int)(seed % 4 - 2)) : 0, ref totalStructureTestedCount);
                    createOneStructuresToGenerate(seed, (6, 0, 0), spawnLoneHouses ? Max(0, (int)(seed % 7 - 4)) : 0, ref totalStructureTestedCount);
                    createOneStructuresToGenerate(seed, (4, 0, 0), spawnNests ? Max(0, (int)(seed % 3 - 1)) : 0, ref totalStructureTestedCount);

                    // if (pos == (0, 0)) { createOneStructuresToGenerate(seed, (4, 0, 0), 1, ref totalStructureTestedCount, 0, 0); }  // to have a specific structure spawn at (0, 0) for testing shit 
                    screen.game.structureGenerationLogs.Add($"-- Created {validatedStructureCount}/{totalStructureTestedCount} structures at Dimension {screen.id}, MegaChunk ({pos.x}, {pos.y}) --\n");
                }
            }
            public void createOneStructuresToGenerate(long seed, (int type, int subType, int subSubType)? typeToGenerate, int amountToGenerate, ref int totalStructureTestedCount, int? forceX = null, int? forceY = null)
            {
                totalStructureTestedCount += amountToGenerate;
                for (int i = 0; i < amountToGenerate; i++)
                {                           // Don't mind    /\_/\
                    seed = LCGxPos(seed);   // the mogege   ( ^o^ )
                    structuresLeftToGenerate.Add((forceX ?? pos.x * 512 + 16 + (int)(seed % 480), forceY ?? pos.y * 512 + 16 + (int)(LCGxNeg(seed) % 480), seed, typeToGenerate));
                }
            }
        }

        public class FireJson
        {
            public (int x, int y) p;
            public int i;
            public int pT;
            public int pTD;
            public int dT;
            public FireJson(Fire fire)
            {
                p = fire.pos;
                i = fire.intensity;
                pT = fire.propagationThreshold;
                pTD = fire.propagationThresholdDiag;
                dT = fire.destructionThreshold;
            }
            public FireJson() { }
        }
        public class ChunkJson
        {
            public long seed;
            public (int, int) pos;
            public int[,,] fore;
            public int[,,] fill;
            public int[,,] back;
            public int mt;
            public List<int> eLst;
            public List<int> pLst;
            public int explLvl;
            public bool[,] fog;
            public List<FireJson> f;
            public int[] nRT;
            public ChunkJson(Chunk chunk)
            {
                seed = chunk.chunkSeed;
                pos = chunk.pos;
                fore = ChunkToChunkJsonfillStates(chunk.foregroundFillStates);
                fill = ChunkToChunkJsonfillStates(chunk.fillStates);
                back = ChunkToChunkJsonfillStates(chunk.backgroundFillStates);
                mt = chunk.maturity;
                eLst = new List<int>();
                foreach (Entity entity in chunk.entityList)
                {
                    saveEntity(entity);
                    eLst.Add(entity.id);
                    entity.hasBeenUnloadedOrKilled = true;
                }
                chunk.entityList = new List<Entity>();
                pLst = new List<int>();
                foreach (Plant plant in chunk.plants.Values)
                {
                    savePlant(plant);
                    pLst.Add(plant.id);
                }
                chunk.plants = new Dictionary<int, Plant>();
                explLvl = chunk.explorationLevel;
                if (explLvl == 1)
                {
                    fog = chunk.fogOfWar;
                }
                else { fog = null; }
                if (chunk.fireDict is null) { f = null; }
                else
                {
                    f = new List<FireJson>();
                    foreach (Fire fire in chunk.fireDict.Values) { f.Add(new FireJson(fire)); }
                }
                if (chunk.nonReplacableTiles != null && chunk.nonReplacableTiles.Any())
                {
                    nRT = new int[2 * chunk.nonReplacableTiles.Count];
                    int c = 0;
                    foreach ((int x, int y) pos in chunk.nonReplacableTiles) { nRT[c] = pos.x; nRT[c + 1] = pos.y; c += 2; }
                }
            }
            public ChunkJson() { }
        }
        public class PlayerJson
        {
            public int currentDimension;
            public (float x, float y) pos;
            public (float x, float y) speed;
            public int[,] inv;
            public (float x, float y) lastDP;
            public PlayerJson(Player player)
            {
                currentDimension = player.screen.id;
                pos = (player.realPosX, player.realPosY);
                speed = (player.speedX, player.speedY);
                inv = inventoryToArray(player.inventoryQuantities, player.inventoryElements);
                lastDP = (player.timeAtLastDig, player.timeAtLastPlace);
            }
            public PlayerJson() { }
        }
        public class EntityJson
        {
            public int seed;
            public int id;
            public int hId;
            public int vId;
            public (int, int) type;
            public (int, int) bB;
            public int state;
            public (float, float) pos;
            public (int, int) hPos;
            public (int, int)? tPos;
            public (float, float) speed;
            public int[,] inv;
            public (float, float) lastDP;
            public float hp;
            public float brth;
            public float sttCh;
            public float tp;
            public EntityJson(Entity entity)
            {
                seed = entity.seed;
                id = entity.id;
                hId = entity.homeId;
                vId = entity.villageId;
                type = entity.type;
                bB = entity.birthBiome;
                state = entity.state;
                hPos = entity.homePosition;
                pos = (entity.realPosX, entity.realPosY);
                if (entity.isCurrentlyMovingTowardsTarget) { tPos = null; }
                tPos = entity.targetPos;
                speed = (entity.speedX, entity.speedY);
                inv = inventoryToArray(entity.inventoryQuantities, entity.inventoryElements);
                lastDP = (entity.timeAtLastDig, entity.timeAtLastPlace);
                hp = entity.hp;
                brth = entity.timeAtBirth;
                sttCh = entity.timeAtLastStateChange;
                tp = entity.timeAtLastTeleportation;
            }
            public EntityJson() { }
        }
        public class PlantJson
        {
            public int seed;
            public int rand;
            public int id;
            public (int, int) type;
            public (int, int) pos;
            public int grLvl;
            public float lastGr;

            public PlantElementJson pE;
            public PlantJson(Plant plant)
            {
                seed = plant.seed;
                rand = plant.randValue;
                id = plant.id;
                type = plant.type;
                pos = (plant.posX, plant.posY);
                grLvl = plant.growthLevel;
                lastGr = plant.timeAtLastGrowth;
                pE = new PlantElementJson(plant.plantElement);
            }
            public PlantJson() { }
        }
        public class PlantElementJson
        {
            public int s;
            public (int, int, int) t;

            public float mG;
            public bool gF;
            public int gR;
            public (float, float)? fGSVF;

            public (int, int) pos;

            public (int, int) lGP;
            public (int, int) gD;
            public (int, int) bD;
            public ((int, int, int, int), (bool, bool, bool))? eW;

            public int[,] fS;
            public int[] oIA;       // offsets indexes array (for all the little ints)
            public float[] oIAF;    // offsets indexes array (for all the little floats)

            public List<PlantElementJson> pEs;
            public PlantElementJson(PlantElement plantElement)
            {
                s = plantElement.seed;
                t = plantElement.type;
                pos = plantElement.pos;
                lGP = plantElement.lastDrawPos;
                gD = plantElement.growthDirection;
                bD = plantElement.baseDirection;
                eW = plantElement.currentElementWidening;
                mG = plantElement.maxGrowthLevel;
                gF = plantElement.growthFinished;
                gR = plantElement.growthLevel;
                fGSVF = plantElement.forceGrowthSpeedVariationFactor;
                fS = fillstatesToArray(plantElement.fillStates);
                oIA = new int[6] { plantElement.currentFrameArrayIdx, plantElement.frameArrayOffset, plantElement.currentChildArrayIdx, plantElement.currentDirectionArrayIdx, plantElement.currentModArrayIdx, plantElement.currentElementWideningArrayIdx };
                oIAF = new float[4] { plantElement.childArrayOffset, plantElement.directionArrayOffset, plantElement.modArrayOffset, plantElement.ElementWideningArrayOffset };
                pEs = new List<PlantElementJson>();
                foreach (PlantElement childPlantElement in plantElement.childPlantElements)
                {
                    pEs.Add(new PlantElementJson(childPlantElement));
                }
            }
            public PlantElementJson() { }
        }
        public class StructureJson
        {
            public int c;   // for class, if it's a normal Structure, or a Nest etc...
            public int id;
            public int dim;
            public (int, int, int) type;
            public bool isE;
            public long seed;
            public (int, int) pos;
            public (int, int) size;
            public string name;
            public float brth;
            public int state;
            public int sis;

            public int[,] fS;
            public StructureJson(Structure structure)
            {
                setAllStructureJsonVariables(structure);
            }
            public void setAllStructureJsonVariables(Structure structure)
            {
                c = structure.setClassTypeInJson();
                id = structure.id;
                dim = structure.screen.id;
                type = structure.type;
                isE = structure.isErasedFromTheWorld;
                seed = structure.seed;
                pos = structure.pos;
                size = structure.size;
                name = structure.name;
                brth = structure.timeAtBirth;
                state = structure.state;
                if (structure.sisterStructure != null) { sis = structure.sisterStructure.id; }
                else { sis = -1; }
                fS = fillstatesToArray(structure.structureDict);
            }
            public StructureJson() { }
        }
        public class RoomJson
        {
            public int id;
            public int type;
            public long seed;
            public (int x, int y) pos;

            public int[,] t;
            public int[,] b;
            public int[,] e;
            public int[,] l;

            public int[] ent;
            public RoomJson(Room room)
            {
                id = room.id;
                seed = room.seed;
                type = room.type;
                pos = room.position;
                t = tileListToArray(room.tiles);
                b = tileListToArray(room.borders);
                e = tileListToArray(room.entrances);
                l = tileListToArray(room.ladderTiles);
                ent = new int[room.assignedEntities.Count];
                int idx = 0;
                foreach (Entity entity in room.assignedEntities) { ent[idx] = entity.id; idx++; }
            }
            public RoomJson() { }
        }
        public class HouseJson : StructureJson
        {
            public RoomJson[] rooms;
            public int roomId = 0;      // The current roomId to create new rooms
            public bool stable = false;
            public int[,] cos;          // Cosmetic tiles

            public int[] ent;
            public HouseJson(House house)
            {
                setAllStructureJsonVariables(house);
                setAllHouseJsonVariables(house);
            }
            public void setAllHouseJsonVariables(House house)
            {
                Room[] allRooms = house is Nest ? ((Nest)house).rooms.Values.ToArray() : allRooms = house.rooms.Values.ToArray();
                rooms = new RoomJson[allRooms.Length];
                for (int i = 0; i < allRooms.Length; i++) { rooms[i] = new RoomJson(allRooms[i]); }
                roomId = house.currentRoomId;

                ent = new int[house.outsideEntities.Count + house.assignedEntities.Count];
                int idx = 0;
                foreach (int entityID in house.outsideEntities) { ent[idx] = entityID; idx++; }
                foreach (Entity entity in house.assignedEntities) { ent[idx] = entity.id; idx++; }

                cos = tileListToArray(house.cosmeticTiles);
            }
            public HouseJson() { }
        }
        public class NestJson : HouseJson
        {
            public NestJson(Nest nest)
            {
                setAllStructureJsonVariables(nest);
                setAllHouseJsonVariables(nest);

                ent = new int[nest.outsideEntities.Count + nest.adults.Count + nest.larvae.Count];
                int idx = 0;
                foreach (int entityID in nest.outsideEntities) { ent[idx] = entityID; idx++; }
                foreach (Entity entity in nest.adults) { ent[idx] = entity.id; idx++; }
                foreach (Entity entity in nest.larvae) { ent[idx] = entity.id; idx++; }
            }
            public NestJson() { }
        }
        public class VillageJson : StructureJson
        {
            public HouseJson[] houses;
            public int houseId;
            public int[] ent;

            public VillageJson(Village village)
            {
                setAllStructureJsonVariables(village);

                House[] allHouses = village.houses.Values.ToArray();
                houses = new HouseJson[allHouses.Length];
                for (int i = 0; i < allHouses.Length; i++) { houses[i] = new HouseJson(allHouses[i]); }
            }
            public VillageJson() { }
        }
        public class OneRelationshipJson
        {
            public int[] V;
            public OneRelationshipJson(OneRelationship oneRelationship)
            {
                V = new int[2] { oneRelationship.reputation1, oneRelationship.reputation2 };
            }
            public OneRelationshipJson() { }
        }
        
        
        
        public static int[,] tileListToArray(HashSet<(int x, int y)> hashSet)
        {
            if (hashSet is null) { return null; }
            int[,] arrayo = new int[hashSet.Count, 2];
            int i = 0;
            foreach ((int x, int y) pos in hashSet)
            {
                arrayo[i, 0] = pos.x;
                arrayo[i, 1] = pos.y;
                i++;
            }
            return arrayo;
        }
        public static int[,] fillstatesToArray(Dictionary<(int x, int y), (int type, int subType)> dicto)
        {
            int[,] arrayo = new int[dicto.Count, 4];
            (int type, int subType) current;
            int i = 0;
            foreach ((int x, int y) pos in dicto.Keys)
            {
                arrayo[i, 0] = pos.x;
                arrayo[i, 1] = pos.y;
                current = dicto[pos];
                arrayo[i, 2] = current.type;
                arrayo[i, 3] = current.subType;
                i++;
            }
            return arrayo;
        }
        public static int[,] inventoryToArray(Dictionary<(int index, int subType, int typeOfElement), int> dicto, List<(int index, int subType, int typeOfElement)> listo)
        {
            int[,] arrayo = new int[dicto.Count, 4];
            for (int i = 0; i < listo.Count; i++)
            {
                arrayo[i, 0] = listo[i].index;
                arrayo[i, 1] = listo[i].subType;
                arrayo[i, 2] = listo[i].typeOfElement;
                arrayo[i, 3] = dicto[listo[i]];
            }
            return arrayo;
        }
        public static Dictionary<(int x, int y), (int type, int subType)> arrayToFillstates(int[,] arrayo)
        {
            Dictionary<(int x, int y), (int type, int subType)> dicto = new Dictionary<(int x, int y), (int type, int subType)>();
            for (int i = 0; i < arrayo.GetLength(0); i++)
            {
                dicto[(arrayo[i, 0], arrayo[i, 1])] = (arrayo[i, 2], arrayo[i, 3]);
            }
            return dicto;
        }
        public static HashSet<(int x, int y)> arrayToTileHashSet(int[,] arrayo)
        {
            if (arrayo is null) { return null; }
            HashSet<(int x, int y)> listo = new HashSet<(int x, int y)>();
            for (int i = 0; i < arrayo.GetLength(0); i++)
            {
                listo.Add((arrayo[i, 0], arrayo[i, 1]));
            }
            return listo;
        }
        public static TileTraits[,] makeAirArray()
        {
            TileTraits[,] arrayo = new TileTraits[32, 32];
            for (int i = 0; i < 32; i++)
            {
                for (int j = 0; j < 32; j++)
                {
                    arrayo[i, j] = getTileTraits((0, 0));
                }
            }
            return arrayo;
        }
        public static TileTraits[,] ChunkJsonToChunkfillStates(int[,,] array)
        {
            TileTraits[,] arrayo = new TileTraits[32, 32];
            for (int i = 0; i < 32; i++)
            {
                for (int j = 0; j < 32; j++)
                {
                    arrayo[i, j] = getTileTraits((array[0, i, j], array[1, i, j]));
                }
            }
            return arrayo;
        }
        public static int[,,] ChunkToChunkJsonfillStates(TileTraits[,] array)
        {
            if (array is null) { return null; }
            int[,,] arrayo = new int[2, 32, 32];
            TileTraits traits;
            bool notAir = false;
            for (int i = 0; i < 32; i++)
            {
                for (int j = 0; j < 32; j++)
                {
                    traits = array[i, j];
                    arrayo[0, i, j] = traits.type.type;
                    arrayo[1, i, j] = traits.type.subType;
                    if (!notAir && array[i, j].type != (0, 0)) { notAir = true; }
                }
            }
            return notAir ? arrayo : null;
        }
        public static (Dictionary<(int index, int subType, int typeOfElement), int>, List<(int index, int subType, int typeOfElement)>) arrayToInventory(int[,] arrayo)
        {
            Dictionary<(int index, int subType, int typeOfElement), int> dicto = new Dictionary<(int index, int subType, int typeOfElement), int>();
            List<(int index, int subType, int typeOfElement)> listo = new List<(int index, int subType, int typeOfElement)>();
            for (int i = 0; i < arrayo.GetLength(0); i++)
            {
                dicto[(arrayo[i, 0], arrayo[i, 1], arrayo[i, 2])] = arrayo[i, 3];
                listo.Add((arrayo[i, 0], arrayo[i, 1], arrayo[i, 2]));
            }
            return (dicto, listo);
        }
        public static void saveMegaChunk(MegaChunk megaChunk)
        {
            JsonSerializer serializer = new JsonSerializer();
            serializer.Converters.Add(new JavaScriptDateTimeConverter());
            serializer.NullValueHandling = NullValueHandling.Ignore;

            using (StreamWriter sw = new StreamWriter($"{currentDirectory}\\CaveData\\{worldSeed}\\MegaChunkData\\{megaChunk.screen.id}\\{megaChunk.pos.x}.{megaChunk.pos.y}.json"))
            using (JsonWriter writer = new JsonTextWriter(sw))
            {
                serializer.Serialize(writer, megaChunk);
            }
        }
        public static MegaChunk loadMegaChunk(Screens.Screen screenToPut, (int x, int y) pos, bool isExtraLoading)
        {
            // --- IMPROVEMENT TO MAKE --- When CREATING a new megachunk, it loads all structure, to unload all of them, to reload them... a bit useless... TBH it might actually already not unload the structures LMFAO but idk
            MegaChunk newMegaChunk;
            if (!System.IO.File.Exists($"{currentDirectory}\\CaveData\\{worldSeed}\\MegaChunkData\\{screenToPut.id}\\{pos.x}.{pos.y}.json"))
            {
                newMegaChunk = new MegaChunk(screenToPut, pos);
                saveMegaChunk(newMegaChunk);
            }
            else
            {
                using (StreamReader f = new StreamReader($"{currentDirectory}\\CaveData\\{worldSeed}\\MegaChunkData\\{screenToPut.id}\\{pos.x}.{pos.y}.json"))
                {
                    string content = f.ReadToEnd();
                    newMegaChunk = JsonConvert.DeserializeObject<MegaChunk>(content);
                    newMegaChunk.screen = screenToPut;
                    newMegaChunk.pos = pos;
                }
            }
            if (isExtraLoading && !screenToPut.megaChunks.ContainsKey(pos)) { screenToPut.extraLoadedMegaChunks[pos] = newMegaChunk; }
            else
            {
                screenToPut.megaChunks[pos] = newMegaChunk;
                newMegaChunk.promoteFromExtraToFullyLoaded();
            }
            return newMegaChunk;
        }
        public static void saveChunk(Chunk chunk)
        {
            JsonSerializer serializer = new JsonSerializer();
            serializer.Converters.Add(new JavaScriptDateTimeConverter());
            serializer.NullValueHandling = NullValueHandling.Ignore;

            using (StreamWriter sw = new StreamWriter($"{currentDirectory}\\CaveData\\{chunk.screen.game.seed}\\ChunkData\\{chunk.screen.id}\\{chunk.pos.x}.{chunk.pos.y}.json"))
            {
                using (JsonWriter writer = new JsonTextWriter(sw))
                {
                    ChunkJson baby = new ChunkJson(chunk);
                    serializer.Serialize(writer, baby);
                }
            }
        }
        public static void saveAllChunks(Screens.Screen screen)
        {
            foreach (Chunk chunko in screen.loadedChunks.Values) { saveChunk(chunko); }
        }
        public static ChunkJson getChunkJson(Screens.Screen screen, (int x, int y) pos)
        {
            if (!System.IO.File.Exists($"{currentDirectory}\\CaveData\\{worldSeed}\\ChunkData\\{screen.id}\\{pos.x}.{pos.y}.json")) { return null; }
            using (StreamReader f = new StreamReader($"{currentDirectory}\\CaveData\\{worldSeed}\\ChunkData\\{screen.id}\\{pos.x}.{pos.y}.json"))
            {
                return JsonConvert.DeserializeObject<ChunkJson>(f.ReadToEnd());
            }
        }
        public static Chunk loadChunk(Screens.Screen screen, (int x, int y) pos, bool isExtraLoading)
        {
            bool firstLoading = false;
            Chunk newChunk;
            ChunkJson chunkJson = null;
            if (!System.IO.File.Exists($"{currentDirectory}\\CaveData\\{worldSeed}\\ChunkData\\{screen.id}\\{pos.x}.{pos.y}.json"))
            {
                firstLoading = true;
                newChunk = new Chunk(screen, pos);
            }
            else
            {
                chunkJson = getChunkJson(screen, pos);
                newChunk = new Chunk(screen, chunkJson);
            }
            if (isExtraLoading) { screen.extraLoadedChunks[pos] = newChunk; }
            else
            {
                screen.loadedChunks[pos] = newChunk;
                newChunk.promoteFromExtraToFullyLoaded(chunkJson);
            }
            if (firstLoading) { saveChunk(newChunk); }
            return newChunk;
        }
        public static Plant loadPlant(Screens.Screen screenToPut, int plantId)
        {
            if (screenToPut.activePlants.ContainsKey(plantId)) { return screenToPut.activePlants[plantId]; }
            using (StreamReader f = new StreamReader($"{currentDirectory}\\CaveData\\{worldSeed}\\PlantData\\{plantId}.json"))
            {
                string content = f.ReadToEnd();
                PlantJson plantJson = JsonConvert.DeserializeObject<PlantJson>(content);

                return new Plant(screenToPut, plantJson);
            }
        }
        public static Entity loadEntity(Screens.Screen screenToPut, int entityId)
        {
            using (StreamReader f = new StreamReader($"{currentDirectory}\\CaveData\\{worldSeed}\\EntityData\\{entityId}.json"))
            {
                string content = f.ReadToEnd();
                EntityJson entityJson = JsonConvert.DeserializeObject<EntityJson>(content);

                return new Entity(screenToPut, entityJson);
            }
        }
        public static void savePlant(Plant plant)
        {
            if (!plant.hasBeenModified) { return; }
            JsonSerializer serializer = new JsonSerializer();
            serializer.Converters.Add(new JavaScriptDateTimeConverter());
            serializer.NullValueHandling = NullValueHandling.Ignore;

            PlantJson plantJson = new PlantJson(plant);

            using (StreamWriter sw = new StreamWriter($"{currentDirectory}\\CaveData\\{plant.screen.game.seed}\\PlantData\\{plant.id}.json"))
            {
                using (JsonWriter writer = new JsonTextWriter(sw))
                {
                    serializer.Serialize(writer, plantJson);
                }
            }

            plant.hasBeenModified = false;
        }
        public static void saveEntity(Entity entity)
        {
            JsonSerializer serializer = new JsonSerializer();
            serializer.Converters.Add(new JavaScriptDateTimeConverter());
            serializer.NullValueHandling = NullValueHandling.Ignore;

            EntityJson entityJson = new EntityJson(entity);

            using (StreamWriter sw = new StreamWriter($"{currentDirectory}\\CaveData\\{entity.screen.game.seed}\\EntityData\\{entity.id}.json"))
            {
                using (JsonWriter writer = new JsonTextWriter(sw))
                {
                    serializer.Serialize(writer, entityJson);
                }
            }
        }
        public static Structure loadStructure(Game game, int id)
        {
            using (StreamReader f = new StreamReader($"{currentDirectory}\\CaveData\\{game.seed}\\StructureData\\{id}.json"))
            {
                string content = f.ReadToEnd();
                string classType = getSingleValueFromJsonString(content, "c");
                if (classType == "0")
                {
                    StructureJson structureJson = JsonConvert.DeserializeObject<StructureJson>(content);
                    return new Structure(game, structureJson);
                }
                else if (classType == "1")
                {
                    NestJson structureJson = JsonConvert.DeserializeObject<NestJson>(content);
                    return new Nest(game, structureJson);
                }
                else if (classType == "2")
                {
                    VillageJson structureJson = JsonConvert.DeserializeObject<VillageJson>(content);
                    return new Village(game, structureJson);
                }
                else if (classType == "3")
                {
                    HouseJson structureJson = JsonConvert.DeserializeObject<HouseJson>(content);
                    return new House(game, structureJson, null);
                }
                return null;
            }
        }
        public static void saveSettings(Game game)
        {
            if (game.playerList.Count == 0) { return; }

            JsonSerializer serializer = new JsonSerializer();
            serializer.Converters.Add(new JavaScriptDateTimeConverter());
            serializer.NullValueHandling = NullValueHandling.Ignore;

            SettingsJson settingsJson = new SettingsJson(game);

            using (StreamWriter sw = new StreamWriter($"{currentDirectory}\\CaveData\\{worldSeed}\\settings.json"))
            using (JsonWriter writer = new JsonTextWriter(sw))
            {
                serializer.Serialize(writer, settingsJson);
            }
        }
        public static SettingsJson tryLoadSettings(Game game)
        {
            if (!System.IO.File.Exists($"{currentDirectory}\\CaveData\\{game.seed}\\settings.json")) { return null; }

            SettingsJson settingsJson;
            using (StreamReader f = new StreamReader($"{currentDirectory}\\CaveData\\{game.seed}\\settings.json"))
            {
                string content = f.ReadToEnd();
                settingsJson = JsonConvert.DeserializeObject<SettingsJson>(content);
            }
            return settingsJson;
        }
        public static void saveDimensionData(Screens.Screen screen)
        {
            JsonSerializer serializer = new JsonSerializer();
            serializer.Converters.Add(new JavaScriptDateTimeConverter());
            serializer.NullValueHandling = NullValueHandling.Ignore;

            DimensionJson dimensionJson = new DimensionJson(screen);
            
            using (StreamWriter sw = new StreamWriter($"{currentDirectory}\\CaveData\\{screen.game.seed}\\DimensionData\\{screen.id}.json"))
            using (JsonWriter writer = new JsonTextWriter(sw))
            {
                serializer.Serialize(writer, dimensionJson);
            }
        }
        public static DimensionJson tryLoadDimension(Game game, int id)
        {
            if (!System.IO.File.Exists($"{currentDirectory}\\CaveData\\{game.seed}\\DimensionData\\{id}.json")) { return null; }

            DimensionJson dimensionJson;
            using (StreamReader f = new StreamReader($"{currentDirectory}\\CaveData\\{game.seed}\\dimensionData\\{id}.json"))
            {
                string content = f.ReadToEnd();
                dimensionJson = JsonConvert.DeserializeObject<DimensionJson>(content);
            }
            return dimensionJson;
        }
        public static void createDimensionFolders(Game game, int id)
        {
            testCreateOneFolder($"{currentDirectory}\\CaveData\\{game.seed}\\MegaChunkData\\{id}");
            testCreateOneFolder($"{currentDirectory}\\CaveData\\{game.seed}\\ChunkData\\{id}");
        }
        public static void createFolders(long seed)
        {
            testCreateOneFolder($"{currentDirectory}\\BiomeMaps");
            testCreateOneFolder($"{currentDirectory}\\BiomeDiagrams");
            testCreateOneFolder($"{currentDirectory}\\bitmapos");
            testCreateOneFolder($"{currentDirectory}\\CaveData\\{seed}\\ChunkNoise");
            testCreateOneFolder($"{currentDirectory}\\CaveData\\{seed}\\DimensionData");
            testCreateOneFolder($"{currentDirectory}\\CaveData\\{seed}\\MegaChunkData");
            testCreateOneFolder($"{currentDirectory}\\CaveData\\{seed}\\ChunkData");
            testCreateOneFolder($"{currentDirectory}\\CaveData\\{seed}\\StructureData");
            testCreateOneFolder($"{currentDirectory}\\CaveData\\{seed}\\PlantData");
            testCreateOneFolder($"{currentDirectory}\\CaveData\\{seed}\\EntityData");
            testCreateOneFolder($"{currentDirectory}\\CaveData\\{seed}\\RelationshipData");
        }
        public static void testCreateOneFolder(string path)
        {
            if (!Directory.Exists(path)) { Directory.CreateDirectory(path); }
        }
        public static string getSingleValueFromPath(string path, string valueToGet)
        {
            using (StreamReader f = new StreamReader(path))
            {
                string content = f.ReadToEnd();
                return (string)JObject.Parse(content)[valueToGet];
            }
        }
        public static string getSingleValueFromJsonString(string jsonString, string valueToGet)
        {
            return (string)JObject.Parse(jsonString)[valueToGet];
        }
        public static void updateStructureLogFile(Game game)
        {
            if (game.structureGenerationLogs.Count == 0 && game.structureGenerationLogsStructureUpdateCount.Count == 0) { return; }
            string path = $"{currentDirectory}\\CaveData\\{game.seed}\\StructureGenerationLog.txt";
            string text = "";

            if (System.IO.File.Exists(path)) { text = File.ReadAllText(path); }
            foreach (string stringo in game.structureGenerationLogs) { text += stringo; }

            foreach ((int dim, int x, int y) pos in game.structureGenerationLogsStructureUpdateCount.Keys)
            {
                text += $"    - {game.structureGenerationLogsStructureUpdateCount[pos]} new structures added in Dimension {pos.dim}, MegaChunk ({pos.x}, {pos.y})\n";
            }

            using (StreamWriter writetext = new StreamWriter(path))
            {
                writetext.Write(text + "\n");
            }
            game.structureGenerationLogs = new List<string>();
            game.structureGenerationLogsStructureUpdateCount = new Dictionary<(int dim, int x, int y), int>();
        }
        public static void saveOneRelationship(Game game, OneRelationship oneRelationship)
        {
            JsonSerializer serializer = new JsonSerializer();
            serializer.Converters.Add(new JavaScriptDateTimeConverter());
            serializer.NullValueHandling = NullValueHandling.Ignore;

            OneRelationshipJson oneRelationshipJson = new OneRelationshipJson(oneRelationship);

            using (StreamWriter sw = new StreamWriter($"{currentDirectory}\\CaveData\\{game.seed}\\RelationshipData\\{oneRelationship.entityId1}.{oneRelationship.entityId2}.json"))
            {
                using (JsonWriter writer = new JsonTextWriter(sw))
                {
                    serializer.Serialize(writer, oneRelationshipJson);
                }
            }
        }
        public static OneRelationshipJson tryLoadOneRelationship(Game game, int id1, int id2)
        {
            string fileName = $"{currentDirectory}\\CaveData\\{game.seed}\\RelationshipData\\{id1}.{id2}.json";

            if (!System.IO.File.Exists(fileName)) { return null; }

            OneRelationshipJson oneRelationshipJson;
            using (StreamReader f = new StreamReader(fileName))
            {
                string content = f.ReadToEnd();
                oneRelationshipJson = JsonConvert.DeserializeObject<OneRelationshipJson>(content);
            }
            return oneRelationshipJson;
        }
    }
}
