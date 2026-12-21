using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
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
using static Cave.Attacks;
using static Cave.Chunks;
using static Cave.Dialogues;
using static Cave.Entities;
using static Cave.Files;
using static Cave.Form1;
using static Cave.Globals;
using static Cave.MathF;
using static Cave.Nests;
using static Cave.Particles;
using static Cave.Plants;
using static Cave.Players;
using static Cave.Screens;
using static Cave.Sprites;
using static Cave.Structures;
using static Cave.Traits;
using static Cave.Villages;

namespace Cave
{
    public class Villages
    {
        public class Room
        {
            public bool isToBeDestroyed = false;
            public House house;
            public int id;
            public int type;
            public long seed;
            public (int x, int y) position;

            public HashSet<(int x, int y)> tiles = new HashSet<(int x, int y)>();
            public HashSet<(int x, int y)> borders = new HashSet<(int x, int y)>();
            public HashSet<(int x, int y)> entrances = new HashSet<(int x, int y)>();
            public HashSet<(int x, int y)> ladderTiles;
            public bool containsDebris;

            public HashSet<Entity> assignedEntities = new HashSet<Entity>();

            public bool inConstruction = false;

            protected Room() { }    // for NestRooms
            public Room(House houseToPut, RoomJson roomJson)
            {
                house = houseToPut;
                id = roomJson.id;
                type = roomJson.type;
                seed = roomJson.seed;
                position = roomJson.pos;
                tiles = arrayToTileHashSet(roomJson.t);
                borders = arrayToTileHashSet(roomJson.b);
                entrances = arrayToTileHashSet(roomJson.e);
                ladderTiles = arrayToTileHashSet(roomJson.l);
                findBorders();
                foreach (int entityId in roomJson.ent)
                {
                    if (house.screen.activeEntities.ContainsKey(entityId)) { assignedEntities.Add(house.screen.activeEntities[entityId]); }
                }
            }
            public Room((int x, int y) posToPut, int typeToPut, int idToPut, House houseToPut)
            {
                house = houseToPut;
                type = typeToPut;
                id = idToPut;
                position = posToPut;
                findSeed();

                if (type == 0) { makeBubbleRoom(posToPut, 125, house.pos.y, false, true, false); }
                else
                {
                    int? minFloor = null;
                    if (house.traits.isWaterHouse) { minFloor = house.pos.y; }
                    makeBubbleRoom(posToPut, 75, minFloor, false, true, false);
                }
                smoothenTiles();
                findBorders();
                smoothenBorders();
                if (!carveEntrance(type != 0)) { isToBeDestroyed = true; }
            }

            public void spawnEntities((int type, int subType) typeToSpawn, (int x, int y) posToPut, int amountToSpawn)
            {
                for (int i = 0; i < amountToSpawn; i++)
                {
                    Entity newEntity = new Entity(house.screen, posToPut, typeToSpawn);
                    house.screen.entitiesToAdd[newEntity.id] = newEntity;
                    house.addEntityToStructure(newEntity);
                    saveEntity(newEntity);
                }
            }
            public long findSeed()
            {
                seed = LCGxy((position, house.seed), house.screen.seed);
                return seed;
            }
            public void smoothenTiles()
            {
                bool modified = true;
                while (modified)
                {
                    modified = false;
                    HashSet<(int x, int y)> posToRemove = new HashSet<(int x, int y)>();
                    foreach ((int x, int y) pos in tiles)
                    {
                        int counto = 0;
                        foreach ((int x, int y) mod in neighbourArray)
                        {
                            if (tiles.Contains((pos.x + mod.x, pos.y + mod.y))) { counto++; }
                        }
                        if (counto < 2) { posToRemove.Add(pos); modified = true; }
                    }
                    foreach ((int x, int y) pos in posToRemove) { tiles.Remove(pos); }
                }
            }
            public void smoothenBorders()
            {
                bool modified = true;
                while (modified)
                {
                    modified = false;
                    HashSet<(int x, int y)> posToTurnIntoTiles = new HashSet<(int x, int y)>();
                    foreach ((int x, int y) pos in borders)
                    {
                        int tileCounto = 0;
                        int borderCounto = 0;
                        foreach ((int x, int y) mod in neighbourArray)
                        {
                            if (tiles.Contains((pos.x + mod.x, pos.y + mod.y))) { tileCounto++; }
                            else if (borders.Contains((pos.x + mod.x, pos.y + mod.y))) { borderCounto++; }
                        }
                        if (borderCounto + tileCounto == 4 || tileCounto >= 3) { posToTurnIntoTiles.Add(pos); modified = true; }
                    }
                    foreach ((int x, int y) pos in posToTurnIntoTiles) { borders.Remove(pos); tiles.Add(pos); }
                    if (modified) { findBorders(); }
                }
            }
            public virtual void findBorders()
            {
                List<(int x, int y)> tilesToTest = new List<(int x, int y)>(tiles);
                HashSet<(int x, int y)> bordersDict = new HashSet<(int x, int y)>();
                (int x, int y) tileToTest;
                (int x, int y) currentTile;
                while (tilesToTest.Count > 0)
                {
                    currentTile = tilesToTest[0];
                    tilesToTest.RemoveAt(0);

                    foreach ((int x, int y) mod in neighbourArray)
                    {
                        tileToTest = (currentTile.x + mod.x, currentTile.y + mod.y);
                        if (!tiles.Contains(tileToTest)) { bordersDict.Add(tileToTest); }
                    }
                }
                borders = bordersDict;
            }
            public virtual void fillTiles(bool fillTiles = true, bool fillBorders = true, bool fillEntrances = true, bool fillLadders = true)
            {
                house.setupNonReplaceableTilesInChunks();

                HashSet<Chunk> chunkSet = new HashSet<Chunk>();
                if (fillTiles) { house.fillTilesHashSet(tiles, chunkSet, false, true, true); }
                if (fillBorders) { house.fillTilesHashSet(borders, chunkSet, true, true); }  // Will put foreground on entrance, but entrances fills it back to air
                if (fillEntrances) { house.fillTilesHashSet(entrances, chunkSet, false, type > 0, true); }   // When the entrance is the entrance to outside, don't fill foreground. Else if room to room entrance, fill foreground (it's in the house)
                if (fillLadders && ladderTiles != null) { house.fillTilesHashSet(ladderTiles, chunkSet, null, null, true, house.traits.ladderType); }

                foreach (Chunk chunk in chunkSet) { saveChunk(chunk); }
            }
            public void addToQueue(List<((int x, int y) position, float cost)> queue, ((int x, int y) position, float cost) valueToAdd)
            {
                int idx = 0;
                while (idx < queue.Count)
                {
                    if (valueToAdd.position == queue[idx].position) { return; }
                    if (valueToAdd.cost < queue[idx].cost) { queue.Insert(idx, valueToAdd); return; }
                    idx++;
                }
                queue.Add(valueToAdd);
            }
            public float heuristic((int x, int y) posToTest, (int x, int y) targetPos, float shape)
            {
                int diffX = Abs(posToTest.x - targetPos.x);
                int diffY = Abs(posToTest.y - targetPos.y);
                int diagNumber = Min(diffX, diffY);
                return (int)(diffX + diffY - 2 * diagNumber + shape * diagNumber);
            }
            public float heuristic((int x, int y) posToTest, (int x, int y)[] targets, float shape)
            {
                int mini = 999999999;

                foreach ((int x, int y) pos in targets)
                {
                    int diffX = Abs(posToTest.x - pos.x);
                    int diffY = Abs(posToTest.y - pos.y);
                    int diagNumber = Min(diffX, diffY);
                    mini = Min((int)(diffX + diffY - 2 * diagNumber + shape * diagNumber), mini);
                }
                return mini;
            }
            public (int x, int y)[] makeHeuristicTargets((int x, int y) centerPos, int targetDistance)
            {
                (int x, int y)[] arrayo = new (int x, int y)[seed % 4 + 5];
                long seedo = seed;
                if (type == 2)
                {
                    targetDistance = (int)(targetDistance * 0.5f);
                    for (int i = 0; i < seed % 4 + 5; i++)
                    {
                        seedo = LCGxNeg(seedo);
                        arrayo[i] = (centerPos.x + (int)(seedo % targetDistance) - (int)(0.5f * targetDistance), centerPos.y + i * 2);
                    }
                }
                else if (type == 3)
                {
                    targetDistance = (int)(targetDistance * 0.5f);
                    for (int i = 0; i < seed % 4 + 5; i++)
                    {
                        int modX = (((i % 2) * 2) - 1) * i;
                        seedo = LCGxNeg(seedo);
                        arrayo[i] = (centerPos.x + modX, centerPos.y + (int)((Abs(modX) + i) * 0.5f));
                    }
                }
                else
                {
                    for (int i = 0; i < seed % 4 + 5; i++)
                    {
                        seedo = LCGxNeg(seedo);
                        arrayo[i] = (centerPos.x + (int)(seedo % targetDistance) - (int)(0.5f * targetDistance), centerPos.y + (int)(LCGxPos(seedo) % targetDistance) - (int)(0.5f * targetDistance));
                    }
                }
                return arrayo;
            }
            public virtual void makeBubbleRoom((int x, int y) centerPos, int forceSize, int? minFloor = null, bool failIfNeighborsNotSolid = true, bool failIfLiquid = true, bool failIfSolid = false)
            {
                int tileAmount;
                if (forceSize == 0) { tileAmount = (int)(25 + (seed % 750)); }
                else { tileAmount = forceSize; }

                int targetDistance = (int)Math.Sqrt(tileAmount * 0.5f) + 2;
                (int x, int y)[] heuristicTargets = makeHeuristicTargets(centerPos, targetDistance);

                HashSet<(int x, int y)> tilesToFill = new HashSet<(int x, int y)>();
                List<((int x, int y) pos, float cost)> tilesToTest = new List<((int x, int y) pos, float cost)> { (centerPos, 0) };
                (int x, int y) currentTile;
                (int x, int y) posToAdd;
                (int x, int y) posToTest;
                int repeatCounter = 0;
                TileTraits traits;
                while (tilesToTest.Count > 0 && repeatCounter < tileAmount)
                {
                    currentTile = tilesToTest[0].pos;
                    tilesToTest.RemoveAt(0);

                    traits = house.screen.getTileContent(currentTile);
                    if (((minFloor != null && currentTile.y < minFloor) || traits.isLiquid && failIfLiquid) || (traits.isSolid && failIfSolid) || (house.village is null ? house.forbiddenTiles.Contains(currentTile): house.village.forbiddenTiles.Contains(currentTile))) { goto SkipToNextIteration; }
                    if (failIfNeighborsNotSolid)
                    {
                        foreach ((int x, int y) mod in neighbourArray)
                        {
                            for (int mult = 1; mult <= 2; mult++)
                            {
                                posToTest = (currentTile.x + mod.x, currentTile.y + mod.y);
                                traits = house.screen.getTileContent(posToTest);
                                if (!traits.isSolid) { goto SkipToNextIteration; }
                            }
                        }
                    }

                    tilesToFill.Add(currentTile);
                    foreach ((int x, int y) mod in neighbourArray)
                    {
                        posToAdd = (currentTile.x + mod.x, currentTile.y + mod.y);
                        if (!tilesToFill.Contains(posToAdd) && (house.village is null ? !house.tiles.Contains(posToAdd) : !house.village.tiles.Contains(posToAdd)))
                        {
                            addToQueue(tilesToTest, (posToAdd, repeatCounter + 20 * heuristic(posToAdd, heuristicTargets, house.village is null ? 1.41f : house.village.shape)));
                        }
                    }

                SkipToNextIteration:;
                    repeatCounter++;
                }

                tiles = tilesToFill;
                if (tiles.Count == 0)
                {
                    isToBeDestroyed = true;
                    return;
                }
            }
            public bool carveEntrance(bool linkToAnotherRoom) // shuffle borders, foreach to find one that has >=2 empty tiles on neighbours, make sure it isn't another house/room that shares the border
            {
                Room linkedRoom = null;
                List<(int x, int y)> borderListo = shuffleList(borders.ToList());
                foreach ((int x, int y) pos in borderListo)
                {
                    if (!linkToAnotherRoom && house.traits.isWaterHouse && pos.y >= house.pos.y) { continue; }  // For water houses, only make main entrance from UNDER the house
                    bool airValidated = false;
                    foreach ((int x, int y) mod in neighbourArray) { if (tiles.Contains((pos.x + mod.x, pos.y + mod.y)) && house.screen.getTileContent((pos.x - mod.x, pos.y - mod.y)).isAir) { airValidated = true; break; } }
                    if (!airValidated) { continue; }
                    if (linkToAnotherRoom)
                    {
                        bool isLinked = false;
                        foreach (Room otherRoom in house.rooms.Values) { if (otherRoom != this && otherRoom.borders.Contains(pos)) { isLinked = true; linkedRoom = otherRoom; break; } }
                        if (!isLinked) { continue; }
                        
                    }
                    if (house.village != null) { foreach (House otherHouse in house.village.houses.Values) { if (otherHouse != house && otherHouse.borders.Contains(pos)) { goto SkipPos; } } }
                    // Position validated as entrance
                    entrances.Add(pos);
                    foreach ((int x, int y) mod in neighbourArray)
                    {
                        if (borders.Contains((pos.x + mod.x, pos.y + mod.y)) && !tiles.Contains((pos.x - mod.x, pos.y - mod.y)) && !house.tiles.Contains((pos.x - mod.x, pos.y - mod.y))) { borders.Add((pos.x - mod.x, pos.y - mod.y)); }
                    }
                    if (linkedRoom != null) { linkedRoom.entrances.Add(pos); }
                    return true;
                SkipPos:;
                }
                return false;
            }
            public bool makeInteriorLadder((int x, int y) entrancePos)
            {
                (int x, int y) tileToTest;
                int j = 1;
                int i = 0;
                int diagRemovalCount = 0;
                List<(int x, int y)> ladderList = new List<(int x, int y)>();
                while (j < 100)
                {
                    tileToTest = (entrancePos.x + i, entrancePos.y - j);
                    if (!tiles.Contains(tileToTest))
                    {
                        i++;
                        tileToTest = (entrancePos.x + i, entrancePos.y - j);
                        if (!tiles.Contains(tileToTest))
                        {
                            i -= 2;
                            tileToTest = (entrancePos.x + i, entrancePos.y - j);
                            if (!tiles.Contains(tileToTest)) { break; }
                        }
                        diagRemovalCount++;
                    }
                    else
                    {
                        if (diagRemovalCount > 1) { diagRemovalCount--; while (diagRemovalCount > 0) { diagRemovalCount--; ladderList.RemoveAt(ladderList.Count - 2); } }
                        diagRemovalCount = 0;
                    }
                    ladderList.Add(tileToTest);
                    j++;
                }
                if (j == 1) { return false; }    // If ladder was not done due to any reason (if no tile was filed due to hitting solid)
                while (diagRemovalCount > 0) { diagRemovalCount--; ladderList.RemoveAt(ladderList.Count - 1); }

                if (ladderTiles is null) { ladderTiles = new HashSet<(int x, int y)>(); }
                foreach ((int x, int y) pos in ladderList) { ladderTiles.Add(pos); }
                if (!borders.Contains((entrancePos.x, entrancePos.y - 1)) &&
                    !(house.tiles.Contains((entrancePos.x - 1, entrancePos.y)) && house.borders.Contains((entrancePos.x - 1, entrancePos.y - 1))) &&
                    !(house.tiles.Contains((entrancePos.x + 1, entrancePos.y)) && house.borders.Contains((entrancePos.x + 1, entrancePos.y - 1)))) { ladderTiles.Add(entrancePos); }

                return true;
            }
            public ((int x, int y) pos, bool found) findTileOfTypeInRoom((int type, int subType) tileToFind)
            {
                List<(int x, int y)> tileList = new List<(int x, int y)>(tiles);
                (int x, int y) posToTest;
                int idxToTest;
                while (tileList.Count > 0)
                {
                    idxToTest = rand.Next(tileList.Count);
                    posToTest = tileList[idxToTest];
                    tileList.RemoveAt(idxToTest);
                    TileTraits tile = house.screen.getTileContent(posToTest);
                    if (tile.type == tileToFind) { return (posToTest, true); }
                }
                return ((0, 0), false);
            }
        }

        public class House : Structure
        {
            public bool isToBeDestroyed = false;
            public Village village;
            public int currentRoomId;

            public HashSet<(int x, int y)> tiles = new HashSet<(int x, int y)>();
            public HashSet<(int x, int y)> borders = new HashSet<(int x, int y)>();
            public HashSet<(int x, int y)> entrances = new HashSet<(int x, int y)>();
            public HashSet<(int x, int y)> forbiddenTiles = new HashSet<(int x, int y)>();
            public HashSet<(int x, int y)> cosmeticTiles = new HashSet<(int x, int y)>();
            public bool containsDebris;

            public HashSet<Entity> assignedEntities = new HashSet<Entity>();
            public HashSet<int> outsideEntities = new HashSet<int>();

            public bool inConstruction = true;
            public Dictionary<int, Room> rooms = new Dictionary<int, Room>();

            public House() { }
            public House(Game game, HouseJson houseJson, Village villageToPut)
            {
                village = villageToPut;
                setAllStructureJsonVariables(game, houseJson);
                applyTraitsToStructure();
                if (isErasedFromTheWorld) { return; }

                foreach (RoomJson roomJson in houseJson.rooms) { rooms[roomJson.id] = new Room(this, roomJson); }
                currentRoomId = houseJson.roomId;
                inConstruction = false;

                foreach (int entityId in houseJson.ent)
                {
                    if (screen.activeEntities.ContainsKey(entityId)) { addEntityToStructure(screen.activeEntities[entityId]); }
                    else { outsideEntities.Add(entityId); }
                }

                cosmeticTiles = arrayToTileHashSet(houseJson.cos);

                updateTiles();
                if (village is null) { addStructureToTheRightDictInTheScreen(); }
            }
            public House(Screens.Screen screenToPut, (int x, int y) posToPut, long seedToPut, (int type, int subType, int subSubType) typeToPut)    // When creating independant house structures
            {
                screen = screenToPut;
                type = typeToPut;
                seed = seedToPut;

                pos = posToPut;
                if (!initAndMakeRooms(false)) { return; }

                saveStructure();
                addToMegaChunks();
                addStructureToTheRightDictInTheScreen();
            }
            public House(Village villageToPut, (int x, int y) posToPut, (int type, int subType, int subSubType) typeToPut)  // When creating house structures as part of villages
            {
                village = villageToPut;
                screen = village.screen;
                pos = posToPut;
                type = typeToPut;
                seed = village.seed;

                traits = getStructureTraits(type);
                applyTraitsToStructure();
                // testStructureVariation();    // Don't test structure variation for houses generated as part of villages ? To prevent mixed normal/piloti houses villages

                initAndMakeRooms(true);
            }
            public override void saveStructure()
            {
                JsonSerializer serializer = new JsonSerializer();
                serializer.Converters.Add(new JavaScriptDateTimeConverter());
                serializer.NullValueHandling = NullValueHandling.Ignore;

                HouseJson houseJson = new HouseJson(this);

                using (StreamWriter sw = new StreamWriter($"{currentDirectory}\\CaveData\\{screen.game.seed}\\StructureData\\{id}.json"))
                using (JsonWriter writer = new JsonTextWriter(sw)) { serializer.Serialize(writer, houseJson); }
            }
            public override int setClassTypeInJson() { return 3; }
            public override void addEntityToStructure(Entity entity)
            {
                assignedEntities.Add(entity);
                if (outsideEntities.Contains(entity.id)) { outsideEntities.Remove(entity.id); }
                setHouseAsEntitysHouse(entity);
            }
            public virtual void removeEntityFromHouse(Entity entity)
            {
                assignedEntities.Remove(entity);
                outsideEntities.Remove(entity.id);
            }
            public virtual void setEntityAsOutside(Entity entity)
            {
                assignedEntities.Remove(entity);
                outsideEntities.Add(entity.id);
            }
            public void setHouseAsEntitysHouse(Entity entity)
            {
                entity.home = this;
                entity.homeId = id;
                entity.villageId = village is null ? -1 : village.id;
            }
            public override void removeReferenceFromAllEntitiesDueToUnloading()
            {
                foreach (Entity entity in assignedEntities) { entity.home = null; }
            }
            public override House getItselfAsHouse() { return this; } // not perfect but ehhhhh... for debug
            public bool initAndMakeRooms(bool isPartOfVillage)
            {
                traits = getStructureTraits(type);
                applyTraitsToStructure();
                testStructureVariation();
                currentRoomId = 0;
                id = screen.game.currentStructureId;    // id is STRUCTURE id, in the game, roomId is room ID in the VILLAGE. BC Houses are both structures, and parts of villages

                (int x, int y)? posToSpawn = findNextHousePosition(screen, pos, null, traits);
                if (posToSpawn is null) { isToBeDestroyed = true; return false; }
                pos = posToSpawn.Value;

                Room mainRoom = new Room(pos, 0, currentRoomId, this);
                if (mainRoom.isToBeDestroyed) { isToBeDestroyed = true; return false; }
                currentRoomId++;

                // House validated if the first room is validated
                screen.game.currentStructureId++;
                if (isPartOfVillage) { village.houses[id] = this; }
                commonPostStructureValidationInit();

                mainRoom.fillTiles();
                rooms.Add(mainRoom.id, mainRoom);
                updateTiles();
                if (isPartOfVillage) { village.updateTiles(); }

                Room newRoom;
                int extraRoomCount = rand.Next(7) - 3 + (rand.Next(10) == 0 ? 10 : 0) + (rand.Next(1000) == 0 ? 50 : 0);
                for (int i = 0; i < extraRoomCount; i++)
                {
                    (int x, int y) posToAddTo = getRandomItem(borders.ToList());
                    posToAddTo = (posToAddTo.x + rand.Next(3) - 1, posToAddTo.y + rand.Next(3) - 1);
                    int counto = 0;
                    while (counto < 50)
                    {
                        if (tiles.Contains(posToAddTo) || borders.Contains(posToAddTo))
                        {
                            posToAddTo = getRandomItem(borders.ToList());
                            posToAddTo = (posToAddTo.x + rand.Next(5) - 2, posToAddTo.y + rand.Next(5) - 2);
                            counto++;
                            continue;
                        }
                        break;
                    }
                    if (counto == 50) { continue; }
                    newRoom = new Room(posToAddTo, 1, currentRoomId, this);
                    if (newRoom.isToBeDestroyed) { continue; }
                    currentRoomId++;
                    newRoom.fillTiles();
                    rooms.Add(newRoom.id, newRoom);
                    updateTiles();
                    if (isPartOfVillage) { village.updateTiles(); }
                }

                foreach (Room room in rooms.Values) { foreach ((int x, int y) pos in room.entrances) { room.makeInteriorLadder(pos); } }
                foreach (Room room in rooms.Values) { room.fillTiles(false, false, false, true); }
                if (traits.isWaterHouse) { makePilotis(); }
                makeExteriorLadder();

                inConstruction = false;
                updateTiles();
                if (isPartOfVillage) { village.updateTiles(); }

                spawnEntities(mainRoom);

                return true;
            }

            public void spawnEntities(Room roomToSpawnIn)
            {
                foreach (((int type, int subType) type, (int baseValue, int variation) amount) tuple in traits.entitiesToSpawn)
                {
                    int amout = tuple.amount.baseValue + rand.Next(tuple.amount.variation + 1);
                    roomToSpawnIn.spawnEntities(tuple.type, roomToSpawnIn.position, amout);
                }
            }
            public bool makeExteriorLadder()
            {
                (int x, int y) entrancePos = rooms[0].entrances.First();
                (int x, int y) tileToTest;
                int j = 1;
                int i = 0;
                int diagRemovalCount = 0;
                bool tileUnderSolid;
                List<(int x, int y)> ladderList = new List<(int x, int y)>();
                HashSet<(int x, int y)> tileSetToUse = village is null ? tiles : village.tiles;
                HashSet<(int x, int y)> borderSetToUse = village is null ? borders : village.borders;
                while (j < 100)
                {
                    tileToTest = (entrancePos.x + i, entrancePos.y - j);
                    tileUnderSolid = screen.getTileContent(tileToTest).isSolid;
                    if (tileUnderSolid || tileSetToUse.Contains(tileToTest))    // Needs to check if house/village doesn't contain the tiles to prevent it from accidentally entering a house lol.
                    {
                        if (tileUnderSolid && !borderSetToUse.Contains(tileToTest)) { break; }  // If it hit a solid tile not part of the house/village, break. Needed ONLY here, not for diags (else it'd cancel without hitting the ground).
                        i++;
                        tileToTest = (entrancePos.x + i, entrancePos.y - j);
                        if (screen.getTileContent(tileToTest).isSolid || tileSetToUse.Contains(tileToTest))
                        {
                            i -= 2;
                            tileToTest = (entrancePos.x + i, entrancePos.y - j);
                            if (screen.getTileContent(tileToTest).isSolid || tileSetToUse.Contains(tileToTest)) { break; }
                        }
                        diagRemovalCount++;
                    }
                    else
                    {
                        if (diagRemovalCount > 1) { diagRemovalCount--; while (diagRemovalCount > 0) { diagRemovalCount--; ladderList.RemoveAt(ladderList.Count - 2); } }
                        diagRemovalCount = 0;
                    }
                    ladderList.Add(tileToTest);
                    j++;
                }
                if (j == 1) { return false; }    // If ladder was not done due to any reason (if no tile was filed due to hitting solid)
                while (diagRemovalCount > 0) { diagRemovalCount--; ladderList.RemoveAt(ladderList.Count - 1); }

                if (!borders.Contains((entrancePos.x, entrancePos.y - 1)) &&
                    !(tiles.Contains((entrancePos.x - 1, entrancePos.y)) && borders.Contains((entrancePos.x - 1, entrancePos.y - 1))) &&
                    !(tiles.Contains((entrancePos.x + 1, entrancePos.y)) && borders.Contains((entrancePos.x + 1, entrancePos.y - 1)))) { ladderList.Add(entrancePos); }

                setupNonReplaceableTilesInChunks();
                HashSet<Chunk> chunkSet = new HashSet<Chunk>();
                fillTilesHashSet(ladderList.ToHashSet(), chunkSet, null, null, true, traits.ladderType);
                foreach (Chunk chunk in chunkSet) { saveChunk(chunk); }

                foreach ((int x, int y) pos in ladderList) { cosmeticTiles.Add(pos); }
                return true;
            }
            public void makePilotis()
            {
                Dictionary<int, List<(int x, int y)>> dicto = new Dictionary<int, List<(int x, int y)>>();
                foreach ((int x, int y) pos in borders) { addToDictOfLists(dicto, (pos.x, pos)); }
                (int x, int y) lowest = getRandomValue(dicto)[0];
                int leftX = lowest.x;
                int rightX = leftX;
                (int x, int y) current;
                foreach (List<(int x, int y)> list in dicto.Values)
                {
                    lowest = list[0];
                    if (lowest.x < leftX) { leftX = lowest.x; }
                    else if (lowest.x > rightX) { rightX = lowest.x; }
                    while (list.Count > 1)
                    {
                        current = list[1];
                        if (current.y < lowest.y) { list.RemoveAt(0); lowest = current; }
                        else { list.RemoveAt(1); }
                    }
                }
                foreach ((int x, int y) entrance in entrances)  // Prevent positions near the entrance from being selected (there's a ladder)
                {
                    if (dicto.ContainsKey(entrance.x - 1)) { dicto.Remove(entrance.x - 1); }
                    if (dicto.ContainsKey(entrance.x)) { dicto.Remove(entrance.x); }
                    if (dicto.ContainsKey(entrance.x + 1)) { dicto.Remove(entrance.x + 1); }
                }

                int amountOfPilotis = 3 + (int)(rooms.Count * (0.5f + (float)rand.NextDouble())) + Max(0, rand.Next(4) - 1);
                int leftestX = rightX;
                int rightestX = leftX;
                for (int i = 0; i < amountOfPilotis; i++)
                {
                    if (dicto.Count == 0) { break; }
                    (int x, int y) borderPos = getRandomValue(dicto)[0];
                    dicto.Remove(borderPos.x);
                    if (!tryMakeOnePiloti(borderPos, ref leftestX, ref rightestX)) { i--; } // If it fail, don't deduce failed piloti from count
                    else { dicto.Remove(borderPos.x - 1); dicto.Remove(borderPos.x + 1); }  // Prevent other pilotis from spawning right around the new one (it ugly)
                }

                if (leftestX  > leftX  + 2) { for (int k = 2; k >= 0; k--) { if (dicto.ContainsKey(leftX + k) && tryMakeOnePiloti(dicto[leftX  + k][0], ref leftestX, ref rightestX)) { break; } } }
                if (rightestX < rightX - 2) { for (int k = 2; k >= 0; k--) { if (dicto.ContainsKey(rightX - k) && tryMakeOnePiloti(dicto[rightX - k][0], ref leftestX, ref rightestX)) { break; } } }

                setupNonReplaceableTilesInChunks();
                HashSet<Chunk> chunkSet = new HashSet<Chunk>();
                fillTilesHashSet(cosmeticTiles, chunkSet, null, null, true, traits.pilotiType);
                foreach (Chunk chunk in chunkSet) { saveChunk(chunk); }
            }
            public bool tryMakeOnePiloti((int x, int y) borderPos, ref int leftestX, ref int rightestX)
            {
                (int x, int y) tileToTest;
                int j = 1;
                while (j < 100)
                {
                    tileToTest = (borderPos.x, borderPos.y - j);
                    if (screen.getTileContent(tileToTest).isSolid || (village != null && village.tiles.Contains(tileToTest))) { break; }
                    cosmeticTiles.Add(tileToTest);
                    j++;
                }
                if (j == 1) { return false; }    // If piloti was not done due to any reason (if no tile was filed due to hitting solid)
                leftestX = Min(leftestX, borderPos.x);
                rightestX = Max(rightestX, borderPos.x);
                return true;
            }
            public void fillTilesHashSet(HashSet<(int x, int y)> setToUse, HashSet<Chunk> saveChunkSet, bool? fillTiles = false, bool? fillForeground = false, bool? fillBackground = false, (int type, int subType)? forceType = null)
            {
                Chunk chunkToTest;
                (int x, int y) posMod;
                TileTraits airTraits = getTileTraits((0, 0));
                TileTraits solidTraits = getTileTraits(forceType ?? getFillType());

                foreach ((int x, int y) posToTest in setToUse)
                {
                    chunkToTest = screen.getChunkFromPixelPos(posToTest, true, false);
                    saveChunkSet.Add(chunkToTest);

                    posMod = (PosMod(posToTest.x), PosMod(posToTest.y));    // Man this shit under is so ugly it becomes beautiful
                    if (fillForeground != null) { chunkToTest.foregroundFillStates[posMod.x, posMod.y] = fillForeground.Value ? solidTraits : airTraits; }
                    if (fillTiles      != null) { chunkToTest.          fillStates[posMod.x, posMod.y] = fillTiles     .Value ? solidTraits : airTraits; }
                    if (fillBackground != null) { chunkToTest.backgroundFillStates[posMod.x, posMod.y] = fillBackground.Value ? solidTraits : airTraits; }

                    if (chunkToTest.nonReplacableTiles != null) { chunkToTest.nonReplacableTiles.Add((PosMod(posToTest.x), PosMod(posToTest.y))); }
                    chunkToTest.modificationCount = 1;
                    chunkToTest.findTileColor(PosMod(posToTest.x), PosMod(posToTest.y));
                }
            }
            public void setupNonReplaceableTilesInChunks()
            {
                Chunk chunkToTest;
                foreach ((int x, int y) chunkPos in chunkPresence)
                {
                    chunkToTest = screen.getChunkFromChunkPos(chunkPos, true, false);
                    if (chunkToTest.nonReplacableTiles is null && chunkToTest.maturity < 2) { chunkToTest.nonReplacableTiles = new HashSet<(int x, int y)>(); }
                }
            }
            public virtual void updateTiles()
            {
                chunkPresence = new HashSet<(int x, int y)>();
                megaChunkPresence = new HashSet<(int x, int y)>();
                tiles = new HashSet<(int x, int y)>();
                borders = new HashSet<(int x, int y)>();
                entrances = new HashSet<(int x, int y)>();
                forbiddenTiles = new HashSet<(int x, int y)>();
                foreach (Room room in rooms.Values)
                {
                    foreach ((int x, int y) tile in room.tiles) { tiles.Add(tile); }
                    foreach ((int x, int y) tile in room.borders) { borders.Add(tile); }
                    foreach ((int x, int y) tile in room.entrances) { entrances.Add(tile); }
                }

                foreach ((int x, int y) tile in tiles) { forbiddenTiles.Add(tile); chunkPresence.Add(ChunkIdx(tile.x, tile.y)); }
                foreach ((int x, int y) tile in borders)
                {
                    forbiddenTiles.Add(tile);
                    chunkPresence.Add(ChunkIdx(tile.x, tile.y));
                    if (inConstruction || !traits.isWaterHouse) { continue; }
                    for (int i = -2; i <= 2; i+=4)
                    {
                        for (int j = -3; j <= 3; j++)
                        {
                            forbiddenTiles.Add((tile.x + i, tile.y + j));
                        }
                    }
                }
                foreach ((int x, int y) tile in entrances)
                {
                    forbiddenTiles.Add(tile);
                    chunkPresence.Add(ChunkIdx(tile.x, tile.y));
                    for (int i = -3; i <= 3; i++)
                    {
                        for (int j = -3; j <= 3; j++)
                        {
                            forbiddenTiles.Add((tile.x + i, tile.y + j));
                        }
                    }
                }
                foreach ((int x, int y) tile in cosmeticTiles) { forbiddenTiles.Add(tile); chunkPresence.Add(ChunkIdx(tile.x, tile.y)); }
                
                foreach ((int x, int y) poso in chunkPresence) { megaChunkPresence.Add(MegaChunkIdxFromChunkPos(poso)); }
            }
            public ((int x, int y) pos, bool found) findTileOfType((int type, int subType) tileToFind)
            {
                List<(int x, int y)> tileList = new List<(int x, int y)>(tiles);
                (int x, int y) posToTest;
                int idxToTest;
                while (tileList.Count > 0)
                {
                    idxToTest = rand.Next(tileList.Count);
                    posToTest = tileList[idxToTest];
                    tileList.RemoveAt(idxToTest);
                    TileTraits tile = screen.getTileContent(posToTest);
                    if (tile.type == tileToFind) { return (posToTest, true); }
                }
                return ((0, 0), false);
            }
        }

        public class Village : Structure
        {
            public float shape = 1.2f;// 1.41421356237f; //the only one that has an actual effect LMFAO

            public HashSet<(int x, int y)> tiles = new HashSet<(int x, int y)>();
            public HashSet<(int x, int y)> borders = new HashSet<(int x, int y)>();
            public HashSet<(int x, int y)> entrances = new HashSet<(int x, int y)>();
            public HashSet<(int x, int y)> forbiddenTiles = new HashSet<(int x, int y)>();
            public Dictionary<int, House> houses = new Dictionary<int, House>();

            public Village(Game game, VillageJson villageJson)
            {
                setAllStructureJsonVariables(game, villageJson);
                applyTraitsToStructure();
                if (isErasedFromTheWorld) { return; }

                foreach (HouseJson houseJson in villageJson.houses) { houses[houseJson.id] = new House(game, houseJson, this); }

                updateTiles();
                addStructureToTheRightDictInTheScreen();
            }
            public Village(Screens.Screen screenToPut, (int x, int y) posToPut, long seedToPut, (int type, int subType, int subSubType) typeToPut)
            {
                screen = screenToPut;
                pos = posToPut;
                seed = seedToPut;
                type = typeToPut;
                id = screen.game.currentStructureId;
                traits = getStructureTraits(type);
                applyTraitsToStructure();
                testStructureVariation();

                if (!spawnHouses()) { return; }
                updateTiles();

                screen.game.currentStructureId++;
                commonPostStructureValidationInit();

                saveStructure();
                addToMegaChunks();
                addStructureToTheRightDictInTheScreen();
            }
            public override void saveStructure()
            {
                JsonSerializer serializer = new JsonSerializer();
                serializer.Converters.Add(new JavaScriptDateTimeConverter());
                serializer.NullValueHandling = NullValueHandling.Ignore;

                VillageJson villageJson = new VillageJson(this);

                using (StreamWriter sw = new StreamWriter($"{currentDirectory}\\CaveData\\{screen.game.seed}\\StructureData\\{id}.json"))
                using (JsonWriter writer = new JsonTextWriter(sw)) { serializer.Serialize(writer, villageJson); }
            }
            public override int setClassTypeInJson() { return 2; }
            public override void removeReferenceFromAllEntitiesDueToUnloading()
            {
                foreach (House house in houses.Values) { house.removeReferenceFromAllEntitiesDueToUnloading(); }
            }
            public override Village getItselfAsVillage() { return this; } // not perfect but ehhhhh... for debug
            public override void addEntityToStructure(Entity entity)
            {
                if (houses.ContainsKey(entity.homeId)) { houses[entity.homeId].addEntityToStructure(entity); }
            }

            public bool spawnHouses()
            {
                StructureTraits houseTraits = getStructureTraits(traits.houseType ?? (6, 0, 0));
                (int x, int y)? newPos = findNextHousePosition(screen, pos, null, houseTraits, 150);
                if (newPos is null) { isErasedFromTheWorld = true; return false; }
                pos = newPos.Value;

                int amountToSpawn = 2;
                if (traits.amountOfHouses != null) { amountToSpawn = traits.amountOfHouses.Value.baseValue + rand.Next(traits.amountOfHouses.Value.variation + 1); }
                (int x, int y)? posToSpawn;
                for (int i = 0; i < amountToSpawn; i++)
                {
                    posToSpawn = findNextHousePosition(screen, pos, this, houseTraits);
                    if (posToSpawn == null) { continue; }
                    House newHouse = new House(this, posToSpawn.Value, houseTraits.type);
                }
                if (houses.Count == 0) { isErasedFromTheWorld = true; return false; }
                return true;
            }
            public void updateTiles()
            {
                chunkPresence = new HashSet<(int x, int y)>();
                megaChunkPresence = new HashSet<(int x, int y)>();
                tiles = new HashSet<(int x, int y)>();
                borders = new HashSet<(int x, int y)>();
                entrances = new HashSet<(int x, int y)>();
                forbiddenTiles = new HashSet<(int x, int y)>();
                foreach (House house in houses.Values)
                {
                    house.updateTiles();
                    foreach ((int x, int y) tile in house.tiles) { tiles.Add(tile); }
                    foreach ((int x, int y) tile in house.borders) { borders.Add(tile); }
                    foreach ((int x, int y) tile in house.entrances) { entrances.Add(tile); }
                    foreach ((int x, int y) tile in house.forbiddenTiles) { forbiddenTiles.Add(tile); }
                    foreach ((int x, int y) tile in house.chunkPresence) { chunkPresence.Add(tile); }
                }
                foreach ((int x, int y) poso in chunkPresence) { megaChunkPresence.Add(MegaChunkIdxFromChunkPos(poso)); }
            }
        }

        public static (int x, int y)? findNextHousePosition(Screens.Screen screen, (int x, int y) startPos, Village village, StructureTraits houseTraits, int houseAmplitude = 50)
        {
            (int x, int y) posToTest = startPos;
            TileTraits tileTraits = screen.getTileContent(posToTest);   // these values are just there as placeholder because linter shitty poop
            int count = 0;
        tryAgain:;

            while (count < 50)
            {
                count++;
                posToTest = (startPos.x + rand.Next(101) - 50, startPos.y + rand.Next(101) - 50);
                tileTraits = screen.getTileContent(posToTest);
                if (tileTraits.isAir && (village is null || !village.tiles.Contains(posToTest))) { goto airFound; }
            }
            return null;
        airFound:;

            int count2 = 0;
            (int x, int y) posUnder;
            while (count2 < 100)
            {
                posUnder = (posToTest.x, posToTest.y - 1);
                tileTraits = screen.getTileContent(posUnder);
                if (tileTraits.isLiquid)
                {
                    if (houseTraits.isWaterHouse) { goto tileNeededFound; }
                    else { goto tryAgain; }
                }
                if (tileTraits.isSolid) { goto tileNeededFound; }
                posToTest = posUnder;
                count2++;
            }
            return null;
        tileNeededFound:;

            if (houseTraits.tileNeededToSpawn != null)
            {
                if (!houseTraits.tileNeededToSpawn.Contains(screen.getTileContent(posUnder).type)) { goto tryAgain; }
            }

            if (village != null && village.borders.Contains(posUnder)) { goto tryAgain; }
            (int x, int y) posToKeep = posToTest;
            posToTest = (posToTest.x, posToTest.y + count2);
            while (count2 < 20)
            {
                if (screen.getTileContent(posToTest).isSolid) { goto tryAgain; }    // if count < 12 try again
                posToTest = (posToTest.x, posToTest.y + 1);
                count2++;
            }

            if (houseTraits.isWaterHouse)
            {
                // Verify that the liquid pool is big enough
                bool failedOnce = false;
            testPoolAgain:;
                int xL = posToKeep.x;
                int xR = posToKeep.x;
                int yToTest = posToKeep.y - 1;

                int radius = 12;
                for (int i = 0; i < radius; i++)
                {
                    xL--;
                    xR++;
                    if (!screen.getTileContent((xL, yToTest)).isLiquid)
                    {
                        if (failedOnce) { goto tryAgain; }
                        posToKeep = (posToKeep.x + (radius - i), posToKeep.y);
                        failedOnce = true;
                        goto testPoolAgain;
                    }
                    if (!screen.getTileContent((xR, yToTest)).isLiquid)
                    {
                        if (failedOnce) { goto tryAgain; }
                        posToKeep = (posToKeep.x - (radius - i), posToKeep.y);
                        failedOnce = true;
                        goto testPoolAgain;
                    }
                }

                // Rise above liquid level
                posToKeep = (posToKeep.x, posToKeep.y + 3 + rand.Next(3));
            }

            return posToKeep;
        }
    }
}
