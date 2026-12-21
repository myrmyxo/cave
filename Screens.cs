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
using static Cave.Traits;
using static Cave.Attacks;
using static Cave.Files;
using static Cave.Plants;
using static Cave.Screens;
using static Cave.Chunks;
using static Cave.Players;
using static Cave.Particles;
using static Cave.Dialogues;
using static Cave.Villages;

namespace Cave
{
    public class Screens
    {
        public class GameManager
        {
            public Game currentGame;

            public GameManager()
            {
                makeBiomeDiagrams();
                loadGame();
            }

            public void makeBiomeDiagrams()
            {
                // to make biome diagrams for testinggggg       order : temp, humi, acid, toxi, sali, illu, ocea
                for (int i = 0; i < 0; i++)
                {
                    int a = rand.Next(4);
                    int b = 0;
                    while (b == a) { b = rand.Next(4); }
                    int c = rand.Next(1024);
                    int d = rand.Next(1024);
                    makeBiomeDiagram((0, 0), (a, b), new int[] { c, d, 512, 512, 512 }, "-");
                }
                int counti = 0;
                for (int i = -512; i < -1000/*1536*/; i += 64)
                {
                    makeBiomeDiagram((0, 0), (0, 1), new int[] { 512, 512, 512, 512, i }, counti.ToString());
                    counti++;
                }

            }
            public void runGameManager(PictureBox gamePictureBox, PictureBox overlayPictureBox)
            {
                if (currentGame != null) { currentGame.runGame(gamePictureBox, overlayPictureBox); }
            }
            public void loadGame()
            {
                // Setting game Rules
                bool devMode = true;
                bool doBackgroundStructureGeneration = false;
                bool moveLiquids = true;

                bool loadStructuresYesOrNo = false;
                bool spawnLakes = false;
                bool spawnNormalStructures = false;
                bool spawnNests = false;
                bool spawnVillages = false;
                bool spawnLoneHouses = false;
                bool spawnEntitiesBool = false;
                bool spawnPlants = false;

                bool spawnNOTHING = false;
                bool spawnEVERYTHING = false;
                if (spawnNOTHING) { loadStructuresYesOrNo = false; spawnLakes = false; spawnNormalStructures = false; spawnNests = false; spawnVillages = false; spawnLoneHouses = false; spawnEntitiesBool = false; spawnPlants = false; }
                if (spawnEVERYTHING) { loadStructuresYesOrNo = true; spawnLakes = true; spawnNormalStructures = true; spawnNests = true; spawnVillages = true; spawnLoneHouses = true; spawnEntitiesBool = true; spawnPlants = true; }

                int chunkLoadMininumRadius = 6;

                // Setting start dimension type
                ((int type, int subType) type, bool isMonoBiome)? forceDimensionType = null;
                if (false) { forceDimensionType = ((3, 0), false); }
                if (false) { forceDimensionType = ((2, 1), true); }

                long? forceSeed = null;
                forceSeed = 123456;

                // To export PNG
                int? PNGsize = null;
                // PNGsize = 100;

                currentGame = new Game(forceSeed, forceDimensionType, PNGsize, devMode, doBackgroundStructureGeneration, moveLiquids, loadStructuresYesOrNo,
                    spawnLakes, spawnNormalStructures, spawnNests, spawnVillages, spawnLoneHouses, spawnEntitiesBool, spawnPlants, chunkLoadMininumRadius);
            }
        }

        public class Game
        {
            // Game Rules
            public bool devMode;
            public bool doBackgroundStructureGeneration;
            public bool moveLiquids;

            public bool loadStructuresYesOrNo;
            public bool spawnLakes;
            public bool spawnNormalStructures;
            public bool spawnNests;
            public bool spawnVillages;
            public bool spawnLoneHouses;
            public bool spawnEntitiesBool;
            public bool spawnPlants;

            public int chunkLoadMininumRadius;

            // Other
            public List<string> DebugMessageLogs = new List<string>();
            public List<string> structureGenerationLogs = new List<string>();
            public Dictionary<(int dim, int x, int y), int> structureGenerationLogsStructureUpdateCount = new Dictionary<(int dim, int x, int y), int>();

            public HashSet<((int x, int y) pos, Color col)> miscDebugList = new HashSet<((int x, int y) pos, Color col)>();

            public Dictionary<int, Screen> loadedScreens = new Dictionary<int, Screen>();
            public List<Player> playerList = new List<Player>();

            public Dictionary<int, Structure> structuresToAdd = new Dictionary<int, Structure>();
            public Dictionary<int, Structure> structuresToRemove = new Dictionary<int, Structure>();

            public Bitmap overlayBitmap;
            public long seed;
            public int livingDimensionId = -1;
            public int currentStructureId = 0;
            public int currentEntityId = 0;
            public int currentPlantId = 0;
            public int currentDimensionId = 0;

            public int zoomLevel;
            public float realZoomLevel;
            public int effectiveRadius;
            public int PNGmultiplicator;
            public float zoomingSpeed = 0;

            public Entity targetEntity;
            public (int x, int y) mousePosition;
            public bool mouseInGamePictureBox;
            public (int x, int y) overlayMousePosition;
            public bool mouseInOverlayPictureBox;
            public (int x, int y) screenMousePosition;

            public Dialogue currentDialogue;

            public Bitmap gameBitmap;
            public Bitmap foregroundBitmap;
            public Bitmap lightBitmap;
            public Bitmap finalBitmap;
            public bool isLight = true;

            public HashSet<(int x, int y)> foregroundHidingPositions;

            public Game(long? forceSeed = null, ((int type, int subType) type, bool isMonoBiome)? forceDimensionType = null, int? PNGsize = null, bool devModeToPut = true,
                bool doBackgroundStructureGenerationToPut = true, bool moveLiquidsToPut = true, bool loadStructuresYesOrNoToPut = true, bool spawnLakesToPut = true,
                bool spawnNormalStructuresToPut = true, bool spawnNestsToPut = true, bool spawnVillagesToPut = true, bool spawnLoneHousesToPut = true,
                bool spawnEntitiesBoolToPut = true, bool spawnPlantsToPut = true, int chunkLoadMininumRadiusToPut = 6)
            {
                // Game rules
                devMode = devModeToPut;
                doBackgroundStructureGeneration = doBackgroundStructureGenerationToPut;
                moveLiquids = moveLiquidsToPut;

                loadStructuresYesOrNo = loadStructuresYesOrNoToPut;
                spawnLakes = spawnLakesToPut;
                spawnNormalStructures = spawnNormalStructuresToPut;
                spawnNests = spawnNestsToPut;
                spawnVillages = spawnVillagesToPut;
                spawnLoneHouses = spawnLoneHousesToPut;
                spawnEntitiesBool = spawnEntitiesBoolToPut;
                spawnPlants = spawnPlantsToPut;

                chunkLoadMininumRadius = chunkLoadMininumRadiusToPut;

                // Find seed and load save
                if (forceSeed is null)
                {
                    seed = rand.Next(1000000);
                    for (int i = rand.Next(1000); i > 0; i--) { seed = LCGxPos(seed); }
                }
                else { seed = forceSeed.Value; }
                Files.createFolders(seed);

                SaveJson saveJson = tryLoadSave(this);
                int playerDimensionID = applySave(saveJson);    // If there's no save, playerDimensionID will be equal to 0

                // Loading player dimension THEN player
                overlayBitmap = new Bitmap(512, 128);
                setBaseZoomLevel();
                makeGameBitmaps();

                Screen playerDimension = loadDimension(playerDimensionID, forceDimensionType ?? ((0, 0), false));
                Player player = makePlayer(playerDimension, saveJson);
                playerDimension.postPlayerLoadingScreenInit();

                // PNG export
                if (PNGsize != null)
                {
                    debugMode = true;
                    setBaseZoomLevel(16 * PNGsize.Value);
                    makeGameBitmaps();

                    runGame(null, null);
                    loadedScreens[playerDimensionID].updateScreen(true);
                    upscaleGameBitmap(loadedScreens[playerDimensionID], player, true).Save($"{currentDirectory}\\caveMap.png");

                    debugMode = false;
                    setBaseZoomLevel();
                    makeGameBitmaps();
                }

                // Misc Debugging Shit
                if (false) { makeSTATS(loadedScreens.Values.ToList()[0], 100000); }
                if (false) { makeBiomeMap(loadedScreens.Values.ToList()[0], 250); }
            }
            public void setBaseZoomLevel(int zoomLevelToPut = 42)
            {
                zoomLevel = zoomLevelToPut;
                realZoomLevel = zoomLevel;
                findEffectiveChunkLoadingRadius();
            }
            public Player makePlayer(Screen playerDimension, SaveJson saveJson)
            {
                playerList = new List<Player>();
                Player player;
                if (saveJson is null) { player = new Player(playerDimension, (6, 0)); } // Either create new player (Goblin)
                else { player = new Player(playerDimension, saveJson.player); }         // Or load player
                playerList.Add(player);
                return player;
            }
            public void movePlayerStuff(Player player)
            {
                if (inventoryChangePress[0]) { inventoryChangePress[0] = false; player.moveInventoryCursor(-1); }
                if (inventoryChangePress[1]) { inventoryChangePress[1] = false; player.moveInventoryCursor(1); }

                player.movePlayer();
            }
            public int applySave(SaveJson save)
            {
                if (save == null) { timeElapsed = 0; return 0; }
                timeElapsed = save.time;
                currentStructureId = save.structureId;
                currentEntityId = save.entityId;
                currentPlantId = save.plantId;
                currentDimensionId = save.dimensionId;
                livingDimensionId = save.livingDimensionId;
                return save.player.currentDimension;
            }
            public void makeChunkLoadingPoints(HashSet<int> testedStructures, int currentMagnitude, Structure structureToTest = null)
            {
                int newMagnitude;
                Screen currentScreen;
                if (structureToTest == null) // first recursion : testing from PLAYER
                {
                    Player player = playerList[0];
                    currentScreen = player.screen;
                    currentScreen.chunkLoadingPoints[ChunkIdx(player.posX, player.posY)] = currentMagnitude;
                    foreach (Structure structure in currentScreen.dynamicStructures.Values)
                    {
                        if (testedStructures.Contains(structure.id)) { continue; }
                        (int x, int y) chunkPos = ChunkIdx(structure.pos);
                        newMagnitude = currentMagnitude - (int)(Distance(chunkPos, ChunkIdx(player.posX, player.posY)));
                        if (newMagnitude <= 0) { continue; }
                        makeChunkLoadingPoints(testedStructures, newMagnitude, structure);
                    }
                }
                else if (structureToTest.type.type == 3 && structureToTest.sisterStructure != null) // next recursions : testing from a STRUCTURE
                {
                    testedStructures.Add(structureToTest.id);
                    structureToTest = structureToTest.sisterStructure; // select sister structure of portal to test for that dimension
                    currentScreen = structureToTest.screen;

                    currentScreen.chunkLoadingPoints[ChunkIdx(structureToTest.pos)] = currentMagnitude;
                    testedStructures.Add(structureToTest.id);

                    foreach (Structure structure in currentScreen.dynamicStructures.Values)
                    {
                        if (testedStructures.Contains(structure.id)) { continue; }
                        (int x, int y) chunkPos = ChunkIdx(structure.pos);
                        newMagnitude = currentMagnitude + 1 - (int)(Distance(chunkPos, ChunkIdx(structureToTest.pos))); // + 1 to counteract float point value int rounding loss, and ensure portals don't have chunks that need to be rendered not loaded when entering
                        if (newMagnitude <= 0) { continue; }
                        makeChunkLoadingPoints(testedStructures, newMagnitude, structure);
                    }
                }
            }
            public void runGame(PictureBox gamePictureBox, PictureBox overlayPictureBox)
            {
                if (pausePress) { return; }

                int framesFastForwarded = 0;
            LoopStart:;

                if (specificDebugTestPress3)    // Slow Motion
                {
                    slowMoTimer++;
                    if (slowMoTimer >= 10) { slowMoTimer = 0; timeElapsed += 0.02f; }
                    else { return; }
                }
                else { timeElapsed += 0.02f; }

                foreach (Screen screen in loadedScreens.Values.ToArray())
                {
                    screen.liquidsThatCantGoLeft = new HashSet<(int, int)>();
                    screen.liquidsThatCantGoRight = new HashSet<(int, int)>();
                    screen.entitiesToRemove = new Dictionary<int, Entity>();
                    screen.entitiesToAdd = new Dictionary<int, Entity>();
                    screen.particlesToRemove = new HashSet<Particle>();
                    screen.particlesToAdd = new List<Particle>();
                    screen.attacksToDo = new List<((int x, int y) pos, Attack attack)>();
                    screen.attacksToDraw = new List<((int x, int y) pos, Color color)>();
                }

                liquidSlideCount = 0;

                Player player = playerList[0];

                if (specificDebugTestPress && false)
                {
                    if (player.screen.activePlants.Count >= 3)
                    {
                        for (int k = 0; k < 1000; k++)
                        {
                            // savePlant1(player.screen.activePlants[0]);
                            // savePlant2(player.screen.activePlants[1]);
                            // savePlant3(player.screen.activePlants[2]);
                        }
                    }
                    specificDebugTestPress = false;
                }
                if (dimensionChangePress)
                {
                    if (dimensionSelection) { setPlayerDimension(player, currentTargetDimension); }
                    dimensionSelection = !dimensionSelection;
                    dimensionChangePress = false;
                }
                if (craftPress)
                {
                    craftSelection = !craftSelection;
                    craftPress = false;
                }
                zoomUpdate();

                // Mouse stuff (need to put here white plants/entities in chunks)
                Screen playerScreen = getScreen(player.dimension);
                findMousePos(gameBitmap, gamePictureBox, overlayBitmap, overlayPictureBox, player);

                if (dimensionSelection && player.timeAtLastMenuChange + 0.2f < timeElapsed)
                {
                    if (arrowKeysState[0] || arrowKeysState[2]) { currentTargetDimension--; player.timeAtLastMenuChange = timeElapsed; }
                    if (arrowKeysState[1] || arrowKeysState[3]) { currentTargetDimension++; player.timeAtLastMenuChange = timeElapsed; }
                }
                else if (craftSelection && player.timeAtLastMenuChange + 0.2f < timeElapsed)
                {
                    if (arrowKeysState[0] || arrowKeysState[2]) { player.moveCraftCursor(-1); player.timeAtLastMenuChange = timeElapsed; }
                    if (arrowKeysState[1] || arrowKeysState[3]) { player.moveCraftCursor(1); player.timeAtLastMenuChange = timeElapsed; }
                }
                movePlayerStuff(player); // move player, test craft, and stuff
                playerScreen.chunkX = ChunkIdx(player.posX);
                playerScreen.chunkY = ChunkIdx(player.posY);




                foreach (Screen screen in loadedScreens.Values) { screen.chunkLoadingPoints = new Dictionary<(int x, int y), int>(); }
                makeChunkLoadingPoints(new HashSet<int>(), playerScreen.game.effectiveRadius);

                (BaseTraits traits, TileTraits foregroundTile, TileTraits backgroundTile) thingPointedAt = (null, null, null);
                List<int> dimensionsToUnload = new List<int>();
                foreach (Screen screen in loadedScreens.Values.ToArray())
                {
                    if (screen == playerScreen) { thingPointedAt = findMouseTarget(gameBitmap, gamePictureBox, playerScreen, player); }
                    screen.putEntitiesAndPlantsInChunks();
                    screen.removeEntitiesAndPlantsFromChunks(true);
                    screen.addRemoveEntities();
                    if (screen == playerScreen) { playerScreen.forceLoadChunksForOnePoint(ChunkIdx(player.posX, player.posY), playerScreen.game.effectiveRadius); }

                    screen.loadCloseChunks();
                    
                    screen.addRemoveEntities();

                    // GINGERBREAD caused this to be REMOVED there will now be 109402349 bugs
                    // foreach ((int x, int y) pos in screen.chunksToMature) { if (screen.loadedChunks.ContainsKey(pos)) { screen.loadedChunks[pos].matureChunkToLevelTwo(); } }
                    // screen.chunksToMature = new HashSet<(int x, int y)>();

                    foreach (Plant plant in screen.activePlants.Values) { plant.testPlantGrowth(false); }
                    screen.putPlantsInChunks();
                    foreach ((int x, int y) pos in screen.plantFullDestructionsToDo) { foreach (Plant plant in screen.getChunkFromPixelPos(pos).plants.Values) { plant.totalDestructionAtOnePos(pos); } }
                    screen.plantFullDestructionsToDo = new HashSet<(int x, int y)>();

                    foreach (Entity entity in screen.activeEntities.Values) { entity.moveEntity(); }
                    screen.addRemoveEntities();

                    screen.attacksToRemove = new HashSet<Attack>();
                    for (int i = 0; i < screen.activeAttacks.Count; i++) { screen.activeAttacks[i].updateAttack(); }
                    foreach (Attack attack in screen.attacksToRemove) { screen.activeAttacks.Remove(attack); }

                    foreach (Particle particle in screen.activeParticles) { particle.moveParticle(); }
                    foreach (Structure structure in screen.dynamicStructures.Values) { structure.moveStructure(); }
                    screen.addRemoveEntities();
                    if (moveLiquids) { foreach ((int x, int y) pos in screen.loadedChunks.Keys)
                    {
                        if (rand.Next(200) == 0) { screen.loadedChunks[(pos.x, pos.y)].unstableLiquidCount++; }
                        screen.loadedChunks[(pos.x, pos.y)].moveLiquids();
                    } }
                    foreach (Chunk chunk in screen.loadedChunks.Values) { chunk.applyRandomTileEffects(); }

                    screen.makeBitmapsOfPlants();
                    screen.putEntitiesInChunks();
                    screen.attacksToRemove = new HashSet<Attack>();
                    foreach (((int x, int y) pos, Attack attack) attack in screen.attacksToDo) { attack.attack.sendAttack(attack.pos); }
                    foreach (Attack attack in screen.attacksToRemove) { screen.activeAttacks.Remove(attack); }
                    screen.addRemoveEntities();
                    screen.removePlants();
                    screen.makeBitmapsOfPlants();

                    foreach ((int x, int y) pos in screen.firesToAdd) { screen.getChunkFromPixelPos(pos, onlyGetIfFullyLoaded: true).tryAddFire(pos); }
                    screen.firesToAdd = new HashSet<(int x, int y)>();
                    foreach (Chunk chunk in screen.loadedChunks.Values) { chunk.moveFires(); }
                    screen.moveFireEffects();
                    foreach ((int x, int y) pos in screen.firesToAdd) { Chunk chunko = screen.getChunkFromPixelPos(pos, onlyGetIfFullyLoaded: true); if (chunko != null) { chunko.tryAddFire(pos); } }
                    screen.firesToAdd = new HashSet<(int x, int y)>();

                    while (structuresToAdd.Count > 0)
                    {
                        Dictionary<int, Structure> structuresToAddNow = new Dictionary<int, Structure>(structuresToAdd);
                        structuresToAdd = new Dictionary<int, Structure>();
                        foreach (Structure structure in structuresToAddNow.Values)
                        {
                            MegaChunk megaChunk = screen.getMegaChunkFromPixelPos(structure.pos, false);
                            foreach (int id in megaChunk.structures) // this checks is there is already a structure of the same type overlapping with the chunks of the new one (not to make duplicates for portals n shite)
                            {
                                if (!structure.screen.dynamicStructures.ContainsKey(id)) { continue; }
                                Structure structo = structure.screen.dynamicStructures[id];
                                if (structo.type != structure.type) { continue; }
                                foreach ((int x, int y) pos in structo.chunkPresence) { if (structure.chunkPresence.Contains(pos)) { goto doNotAddStructure; } }
                            }
                            // after this the structure is VALID and WILL be added to existing structures
                            structure.initAfterStructureValidated();
                        doNotAddStructure:;
                        }
                    }
                    foreach (Structure structure in screen.game.structuresToRemove.Values) { structure.EraseFromTheWorld(); }
                    structuresToRemove = new Dictionary<int, Structure>();
                }

                foreach (Screen screen in loadedScreens.Values.ToArray()) { screen.unloadFarawayChunks(); }
                foreach (Screen screen in loadedScreens.Values.ToArray()) { screen.manageExtraLoadedChunksAndMegaChunks(); }
                setUnloadingImmunity(); // Prevent MegaChunks/Chunks/Structures to be unloaded when they should not be
                foreach (Screen screen in loadedScreens.Values.ToArray()) { screen.addRemoveEntities(); }

                foreach (Screen screen in loadedScreens.Values.ToArray())
                {
                    screen.unloadMegaChunks();

                    foreach (Particle particle in screen.particlesToAdd) { screen.activeParticles.Add(particle); }
                    foreach (Particle particle in screen.particlesToRemove) { screen.activeParticles.Remove(particle); }
                    screen.particlesToRemove = new HashSet<Particle>();
                    screen.particlesToAdd = new List<Particle>();

                    if (screen != playerScreen && screen.loadedChunks.Count == 0) { dimensionsToUnload.Add(screen.id); }
                }
                foreach (int id in dimensionsToUnload) { unloadDimension(id); }

                updateCurrentDialogue(player);
                if (relationshipsDict.Count > 100) { relationshipsDict = new Dictionary<(int entityId1, int entityId2), OneRelationship>(); }   // To prevent it becoming infinite (would not happen but whatever)

                saveSave(this);

                // go back 10 times if fastForward
                if (fastForward && framesFastForwarded < 10)
                {
                    framesFastForwarded++;
                    goto LoopStart;
                }


                // render screen and update game image box thing
                Bitmap screenBitmap = playerScreen.updateScreen();
                drawGameMouseCursors(screenBitmap, player);
                drawOverlay(overlayPictureBox, player, thingPointedAt);
                
                leftMouseClick = false;

                gamePictureBox.Image = upscaleGameBitmap(playerScreen, player);
                gamePictureBox.Refresh();

                updateStructureLogFile(this);

                int gouga = liquidSlideCount;
                gouga = gouga + 1 - 1;
            }
            public Bitmap upscaleGameBitmap(Screen playerScreen, Player player, bool isPngToBeExported = false)
            {
                // Upscale 1*1 bitmap into the pngmult*pngmult bitmap !
                if (PNGmultiplicator > 1) { playerScreen.pasteImage(finalBitmap, gameBitmap, (0, 0), (0, 0), PNGmultiplicator); }

                if (debugMode && !isPngToBeExported) { playerScreen.drawChunksAndMegachunksDebugOnScreen(finalBitmap, player); } // debug shit for chunks and megachunks

                finalBitmap.RotateFlip(RotateFlipType.RotateNoneFlipY);
                return finalBitmap;
            }
            public void findMousePos(Bitmap gameBitmap, PictureBox gamePictureBox, Bitmap overlayBitmap, PictureBox overlayPictureBox, Player player)
            {
                Point mousePoint = gamePictureBox.PointToClient(Control.MousePosition);
                Point overlayMousePoint = overlayPictureBox.PointToClient(Control.MousePosition);
                
                mousePosition = ((int)((mousePoint.X * gameBitmap.Width / 512f) + 0.5f), (int)(((gamePictureBox.Height - mousePoint.Y) * gameBitmap.Height / 512f) + 0.5f));
                mouseInGamePictureBox = mousePosition.x >= 0 && mousePosition.x < 512 && mousePosition.y >= 0 && mousePosition.y < 512;
                
                overlayMousePosition = ((int)((overlayMousePoint.X * overlayBitmap.Width / 512f) + 0.5f), (int)((overlayMousePoint.Y * overlayBitmap.Height / 128f) + 0.5f));
                mouseInOverlayPictureBox = overlayMousePosition.x >= 0 && overlayMousePosition.x < 512 && overlayMousePosition.y >= 0 && overlayMousePosition.y < 512;
                
                screenMousePosition = (player.camPosX - zoomLevel + mousePosition.x - 1, player.camPosY - zoomLevel + mousePosition.y - 1);
            }
            public (BaseTraits traits, TileTraits foregroundTile, TileTraits backgroundTile) findMouseTarget(Bitmap gameBitmap, PictureBox gamePictureBox, Screen playerScreen, Player player)
            {
                Chunk targetedChunk = playerScreen.getChunkFromPixelPos(screenMousePosition);

                if (targetEntity != null && (targetEntity.hasBeenUnloadedOrKilled || targetEntity.isDeadAndShouldDisappear)) { targetEntity = null; }
                if (leftMouseClick && mouseInGamePictureBox)
                {
                    targetEntity = null;
                    leftMouseClick = false;
                    foreach (Entity entity in targetedChunk.entityList)
                    {
                        if (Abs(entity.posX - screenMousePosition.x) <= 2 && Abs(entity.posY - screenMousePosition.y) <= 2)
                        {
                            targetEntity = entity;
                            return (entity.traits, null, null);
                        }
                    }
                }
                foreach (Entity entity in targetedChunk.entityList) { if ((entity.posX, entity.posY) == screenMousePosition) { return (entity.traits, null, null); } }
                foreach (Plant plant in targetedChunk.plants.Values)
                {
                    if (plant.returnAllPlantElementsWhichMaterialsAtPos(screenMousePosition).Count > 0) { return (plant.traits, null, null); }
                }
                return playerScreen.getFullTileContent(screenMousePosition);
            }
            public void updateCurrentDialogue(Player player)
            {
                if (currentDialogue == null)
                {
                    if (talkPress != false && targetEntity != null) { currentDialogue = new Dialogue(this, new Entity[] { player, targetEntity }); }    // if no current dialogue, having selected an entity with cursor, and pressing T, make new Dialogue
                    goto Aftertest;
                }

                if (escapePress) { currentDialogue = null; goto Aftertest; } // If exiting talk mode, exit out of current dialogue (might change in future)
                if (backPress) { currentDialogue.goBack(); goto Aftertest; }   // If pressing back, go back one sentence
                if (currentDialogue.currentSentence is OneChoice)
                {
                    OneChoice currentChoice = (OneChoice)currentDialogue.currentSentence;
                    if (!currentChoice.choiceDone)  // If choiceDone, it behaves like a normal currentDialogue and can proceed with enter/talk, if not it needs clicking
                    {
                        if (leftMouseClick && mouseInOverlayPictureBox)
                        {
                            Dialogues.TextBox selectedTextBox = currentChoice.returnTextBoxClicked();
                            if (selectedTextBox != null)
                            {
                                currentChoice.setChoiceDone(true, selectedTextBox);
                                selectedTextBox.setHasBeenSelected(true);
                                currentDialogue.updateDialogue(selectedTextBox.nextSentenceType);
                                currentDialogue.proceed();
                                leftMouseClick = false;
                            }
                        }
                    }
                }
                if (enterPress || talkPress || (leftMouseClick && mouseInOverlayPictureBox))   // If pressing enter, proceed
                {
                    if (currentDialogue.proceed()) { currentDialogue = null; }  // If the talk finished, exit dialogue
                }
            Aftertest:;
                leftMouseClick = false; talkPress = false; enterPress = false; backPress = false; escapePress = false;

                // Make it so if it dies it says ARRRRGHHH and it's not possible to do anything else
            }
            public void drawGameMouseCursors(Bitmap gameBitmap, Player player)
            {
                Sprites.drawSpriteOnCanvas(gameBitmap, cursorSprite.bitmap, mousePosition, 1, true);
                if (targetEntity != null) { Sprites.drawSpriteOnCanvas(gameBitmap, cursorSprite2.frames[(int)(timeElapsed * 20) % cursorSprite2.frameCount], (zoomLevel - player.camPosX + targetEntity.posX + 1, zoomLevel - player.camPosY + targetEntity.posY + 1), 1, true); }
            }
            public void drawOverlayMouseCursors(Bitmap overlayBitmap)
            {
                Sprites.drawSpriteOnCanvas(overlayBitmap, cursorSprite.bitmap, overlayMousePosition, 4, true);
            }
            public void drawOverlay(PictureBox overlayPictureBox, Player player, (BaseTraits traits, TileTraits foregroundTile, TileTraits backgroundTile) thingPointedAt)
            {
                overlayPictureBox.Image = overlayBitmap;
                Sprites.drawSpriteOnCanvas(overlayBitmap, overlayBackground.bitmap, (0, 0), 4, false);

                if (dimensionSelection) { drawNumber(overlayBitmap, currentTargetDimension, (200, 64), 4, true); }
                else if (craftSelection) { drawCraftRecipe(this, craftRecipes[player.craftCursor]); }
                
                drawInventory(player.screen.game, player.inventoryQuantities, player.inventoryElements, player.inventoryCursor);

                if (debugMode)
                {
                    (BiomeTraits traits, int percentage)[] biomeArray = player.screen.getChunkFromPixelPos(screenMousePosition).getBiomeArrayAtPos(screenMousePosition);
                    string stringToPrint = "Biomes : ";
                    foreach ((BiomeTraits traits, int percentage) tuple in biomeArray) { stringToPrint += "(" + tuple.traits.name + ":" + tuple.percentage / 10 + "%)"; }
                    drawString(overlayBitmap, stringToPrint, (90, 28), 1, true);
                }

                if (currentDialogue != null)
                {
                    currentDialogue.renderSpeakerSprite(overlayBitmap, (40, 60));
                    if (currentDialogue.currentSentence is OneChoice)
                    {
                        OneChoice choice = (OneChoice)currentDialogue.currentSentence;
                        choice.drawTextBoxesBehind(overlayBitmap);
                    }
                    currentDialogue.currentSentence.renderSentence(overlayBitmap, (90, 40));
                }
                else if (targetEntity != null)
                {
                    Sprites.drawSpriteOnCanvas(overlayBitmap, entitySprites[targetEntity.traits.type].bitmap, (40, 60), 4, true);
                    drawString(overlayBitmap, "Name : " + (targetEntity.GetName() == "" ? targetEntity.traits.name : targetEntity.GetName() + " (" + targetEntity.traits.name + ")"), (90, 40), 1, true);
                    drawString(overlayBitmap, "HP : " + targetEntity.hp.ToString(), (90, 52), 1, true);
                    if (debugMode)
                    {
                        drawString(overlayBitmap, "Food : " + targetEntity.food.ToString(), (90, 64), 1, true);
                        drawString(overlayBitmap, "ID : " + targetEntity.id, (90, 76), 1, true);
                        drawString(overlayBitmap, "Home ID : " + targetEntity.homeId, (90, 88), 1, true);
                        drawString(overlayBitmap, "Village ID : " + targetEntity.villageId, (90, 100), 1, true);;
                        drawString(overlayBitmap, "Home : " + (targetEntity.home is null ? "Homeless :(" : targetEntity.home.traits.name + " ID " + targetEntity.home.id.ToString() + (targetEntity.home.village is null ? "" : ", " + targetEntity.home.village.traits.name + " ID " + targetEntity.home.village.id.ToString())), (90, 112), 1, true);
                    }
                }
                else
                {
                    BaseTraits traitsToDraw = thingPointedAt.traits;
                    int thingPointedAtLayer = 0;
                    Dictionary<(int type, int subType), OneSprite> dictToUse = null;
                    if (thingPointedAt.traits.megaType == 0)
                    {
                        if (!thingPointedAt.foregroundTile.isAir && !foregroundHidingPositions.Contains(screenMousePosition)) { traitsToDraw = thingPointedAt.foregroundTile; thingPointedAtLayer = 1; }
                        else if (!((TileTraits)thingPointedAt.traits).isAir) { traitsToDraw = thingPointedAt.traits; }
                        else if (!thingPointedAt.backgroundTile.isAir) { traitsToDraw = thingPointedAt.backgroundTile; thingPointedAtLayer = -1; }
                        else if (thingPointedAt.traits.type == (0, 0)) { goto Skip; }   // If all 3 are Air, and fillStates not smth like Airror, don't draw anything
                        dictToUse = tileSprites;
                    }
                    else if (traitsToDraw.megaType == 1) { dictToUse = entitySprites; }
                    else if (traitsToDraw.megaType == 2) { dictToUse = plantSprites; }
                    else if (traitsToDraw.megaType == 3) { dictToUse = materialSprites; }
                    else if (traitsToDraw.megaType == 4) { dictToUse = toolsSprites; }
                    else if (traitsToDraw.megaType == 5) { dictToUse = attacksSprites; }
                    if (dictToUse is null) { Sprites.drawSpriteOnCanvas(overlayBitmap, errorSprite.bitmap, (40, 60), 4, true); }
                    else { Sprites.drawSpriteOnCanvas(overlayBitmap, dictToUse[traitsToDraw.type].bitmap, (40, 60), 4, true); }

                    string layerText = thingPointedAtLayer == 1 ? " (Foreground)" : (thingPointedAtLayer == -1 ? " (Background)" : "");
                    drawString(overlayBitmap, "Name : " + traitsToDraw.name + layerText, (90, 40), 1, true);
                }
            Skip:;
                drawOverlayMouseCursors(overlayBitmap);

                overlayPictureBox.Refresh();
            }
            public void setUnloadingImmunity()
            {
                // Shit to go through chunks, megachunks, nests/structures broad search and mark them immune to unloading as it progresses.
                foreach (Screen screen in loadedScreens.Values)
                {
                    foreach (Structure structure in screen.inertStructures.Values) { structure.isImmuneToUnloading = false; }
                    foreach (Structure structure in screen.dynamicStructures.Values) { structure.isImmuneToUnloading = false; }
                    foreach (MegaChunk megaChunk in screen.megaChunks.Values) { megaChunk.isImmuneToUnloading = false; }
                }

                HashSet<Chunk> newImmuneChunks = new HashSet<Chunk>();
                HashSet<MegaChunk> newImmuneMegaChunks = new HashSet<MegaChunk>();
                HashSet<Nest> newImmuneNests = new HashSet<Nest>();
                HashSet<Structure> newImmuneStructures = new HashSet<Structure>();

                foreach (Screen screen in loadedScreens.Values.ToArray())
                {
                    // 1. non nest/structure chunks set MegaChunks as Immune
                    MegaChunk megaChunk;
                    foreach (Chunk chunk in screen.loadedChunks.Values.ToArray())
                    {
                        if (!screen.dynamicStructureLoadedChunkIndexes.Contains(chunk.pos))
                        {
                            chunk.isImmuneToUnloading = true;
                            megaChunk = chunk.getMegaChunk();
                            megaChunk.isImmuneToUnloading = true;
                            newImmuneMegaChunks.Add(megaChunk);
                        }
                        else { chunk.isImmuneToUnloading = false; }
                    }
                }
                while (newImmuneMegaChunks.Count > 0)
                {
                    Chunk chunkToTest;
                    Screen screen;

                    // 2. new Immune megaChunks set structures/nests as Immune
                    foreach (MegaChunk megaChunk in newImmuneMegaChunks)
                    {
                        screen = megaChunk.screen;
                        Structure structure;
                        foreach (int structureId in megaChunk.structures)
                        {
                            if (!screen.dynamicStructures.ContainsKey(structureId)) { continue; }
                            structure = screen.dynamicStructures[structureId];
                            if (structure.isImmuneToUnloading) { continue; } // To not do the same one twice -> infinite loop
                            structure.isImmuneToUnloading = true;
                            newImmuneStructures.Add(structure);
                            if (structure.sisterStructure != null)  // REPLACE THIS PART WITH THE LIST OF SISTER STUCTURES WHERE STRUCTURES WILL HAVE MULTIPLE SISTER STRUCTURES (so in 7 years)
                            {
                                structure.sisterStructure.isImmuneToUnloading = true;
                                newImmuneStructures.Add(structure.sisterStructure);
                            }
                        }
                    }
                    newImmuneMegaChunks = new HashSet<MegaChunk>();

                    // 3. new Immune structures/nests set chunks as Immune
                    foreach (Structure structure in newImmuneStructures)
                    {
                        screen = structure.screen;
                        foreach ((int x, int y) chunkPos in structure.chunkPresence)
                        {
                            chunkToTest = screen.getChunkFromChunkPos(chunkPos);
                            if (chunkToTest.isImmuneToUnloading || chunkToTest == theFilledChunk) { continue; } // To not do the same one twice -> infinite loop, or if chunk wasn't loaded (impossible but better safe than salsifi
                            chunkToTest.isImmuneToUnloading = true;
                            newImmuneChunks.Add(chunkToTest);
                        }
                    }
                    newImmuneStructures = new HashSet<Structure>();
                    foreach (Nest nest in newImmuneNests)
                    {
                        screen = nest.screen;
                        foreach ((int x, int y) chunkPos in nest.chunkPresence)
                        {
                            chunkToTest = screen.getChunkFromChunkPos(chunkPos);
                            if (chunkToTest.isImmuneToUnloading || chunkToTest == theFilledChunk) { continue; } // To not do the same one twice -> infinite loop, or if chunk wasn't loaded (impossible but better safe than salsifi
                            chunkToTest.isImmuneToUnloading = true;
                            newImmuneChunks.Add(chunkToTest);
                        }
                    }
                    newImmuneNests = new HashSet<Nest>();

                    // 4. new Immune chunks set MegaChunks as Immune
                    MegaChunk megaChunkToTest;
                    foreach (Chunk chunk in newImmuneChunks)
                    {
                        megaChunkToTest = chunk.getMegaChunk();
                        if (megaChunkToTest.isImmuneToUnloading) { continue; } // To not do the same one twice -> infinite loop
                        megaChunkToTest.isImmuneToUnloading = true;
                        newImmuneMegaChunks.Add(megaChunkToTest);
                    }
                    newImmuneChunks = new HashSet<Chunk>();
                }
            }
            public void zoomUpdate()
            {
                if (zoomPress[0] == zoomPress[1]) { zoomingSpeed = Sign(zoomingSpeed) * Max(0.7f * Abs(zoomingSpeed) - 1, 0); }
                else
                {
                    float factor = realZoomLevel / 50;
                    float limit = Max(1, factor * 3);
                    int sign = zoomPress[0] ? 1 : -1;
                    zoomingSpeed = Clamp(-limit, zoomingSpeed, limit) + sign * factor;
                }
                if (zoomingSpeed != 0)
                {
                    realZoomLevel = Max(2, realZoomLevel + zoomingSpeed);
                    zoomLevel = (int)Floor(realZoomLevel, 1);
                    findEffectiveChunkLoadingRadius();
                    makeGameBitmaps();
                }
            }
            public void findEffectiveChunkLoadingRadius() { effectiveRadius = Max(chunkLoadMininumRadius, RoundUp(zoomLevel, 32) / 32); }
            public void makeGameBitmaps()
            {
                PNGmultiplicator = Max(1, 320 / zoomLevel);
                gameBitmap = new Bitmap(2 * zoomLevel + 1, 2 * zoomLevel + 1);
                foregroundBitmap = new Bitmap(2 * zoomLevel + 1, 2 * zoomLevel + 1);
                lightBitmap = new Bitmap(2 * zoomLevel + 1, 2 * zoomLevel + 1);
                finalBitmap = PNGmultiplicator == 1 ? gameBitmap : new Bitmap(2 * PNGmultiplicator * zoomLevel + 1, 2 * PNGmultiplicator * zoomLevel + 1); ;
            }
            public void setPlayerDimension(Player player, int targetDimension)
            {
                if (targetDimension > currentDimensionId) { targetDimension = currentDimensionId; currentTargetDimension = currentDimensionId; }
                if (!loadedScreens.ContainsKey(targetDimension)) { loadDimension(targetDimension); }
                player.screen = loadedScreens[targetDimension];
                player.dimension = targetDimension;
                // unloadAllDimensions(false);
            }
            public Screen loadDimension(int idToLoad, ((int type, int subType) type, bool isMonoBiome)? forceDimensionType = null)
            {
                if (!loadedScreens.ContainsKey(idToLoad))
                {
                    Screen newScreen = new Screen(this, idToLoad, forceDimensionType);
                    loadedScreens[idToLoad] = newScreen;
                    return newScreen;
                }
                return loadedScreens[idToLoad];
            }
            public void unloadDimension(int id)
            {
                Screen screen = loadedScreens[id];
                screen.putEntitiesAndPlantsInChunks();  // Should have been already put in chunks due to cursor update but i'll leave it in case
                saveAllChunks(screen);
                loadedScreens.Remove(id);
            }
            public void unloadAllDimensions(bool unloadDimensionPlayerIsInAsWell)
            {
                foreach (int id in loadedScreens.Keys.ToList())
                {
                    if (unloadDimensionPlayerIsInAsWell || playerList[0].dimension != id) { unloadDimension(id); }
                }
            }
            public Screen getScreen(int id)
            {
                if (!loadedScreens.ContainsKey(id)) { loadDimension(id); }
                return loadedScreens[id];
            }
            public Structure getStructure(int id)
            {
                foreach (Screen screen in loadedScreens.Values)
                {
                    if (screen.dynamicStructures.ContainsKey(id)) { return screen.dynamicStructures[id]; }
                    if (screen.inertStructures.ContainsKey(id)) { return screen.inertStructures[id]; }
                }
                return loadStructure(this, id);
            }
        }
        public class Screen
        {
            public Game game;

            // public HashSet<(int x, int y)> chunksToMature = new HashSet<(int x, int y)>();   // Gingernbread made this remov
            public Dictionary<(int x, int y), Chunk> loadedChunks = new Dictionary<(int x, int y), Chunk>();
            public Dictionary<(int x, int y), Chunk> extraLoadedChunks = new Dictionary<(int x, int y), Chunk>();
            public Dictionary<(int x, int y), MegaChunk> megaChunks = new Dictionary<(int x, int y), MegaChunk>();
            public Dictionary<(int x, int y), MegaChunk> extraLoadedMegaChunks = new Dictionary<(int x, int y), MegaChunk>();

            public Dictionary<((int x, int y) pos, int layer), int> LCGCacheDict = new Dictionary<((int x, int y) pos, int layer), int>();
            public Dictionary<(int x, int y), ((int x, int y) pos, float ponderation)> VoronoiCacheDict = new Dictionary<(int x, int y), ((int x, int y) pos, float ponderation)>();

            public long seed;
            public int id;
            public (int type, int subType) type;
            public DimensionTraits traits;
            public bool isMonoBiome; // if yes, then the whole-ass dimension is only made ouf of ONE biome, that is of the type of... well type. If not, type is the type of dimension and not the biome (like idk normal, frozen, lampadaire, shitpiss world...)

            public (float x, float y) playerStartPos = (0, 0);

            public Dictionary<(int x, int y), int> chunkLoadingPoints = new Dictionary<(int x, int y), int>();
            public (int x, int y)? generatingMegachunk;

            public Dictionary<int, Entity> activeEntities = new Dictionary<int, Entity>();
            public Dictionary<int, Entity> entitiesToRemove = new Dictionary<int, Entity>();
            public Dictionary<int, Entity> entitiesToAdd = new Dictionary<int, Entity>();
            public Dictionary<int, Plant> activePlants = new Dictionary<int, Plant>();
            public Dictionary<int, Plant> plantsToRemove = new Dictionary<int, Plant>();
            public Dictionary<int, Plant> plantsToMakeBitmapsOf = new Dictionary<int, Plant>();
            public HashSet<(int x, int y)> plantFullDestructionsToDo = new HashSet<(int x, int y)>();
            public List<Particle> activeParticles = new List<Particle>();
            public List<Particle> particlesToAdd = new List<Particle>();
            public HashSet<Particle> particlesToRemove = new HashSet<Particle>();
            public Dictionary<int, Structure> inertStructures = new Dictionary<int, Structure>(); // structures that are just terrain and don't need to be tested for shit (lakes, cubes...)
            public Dictionary<int, Structure> dynamicStructures = new Dictionary<int, Structure>(); // structures that are active and can do shit to other shit (like portals)
            public List<Attack> activeAttacks = new List<Attack>();
            public HashSet<Attack> attacksToRemove = new HashSet<Attack>();
            public HashSet<(int x, int y)> firesToAdd = new HashSet<(int x, int y)>();

            public Dictionary<(int x, int y), int> fireEffects = new Dictionary<(int x, int y), int>();

            public HashSet<(int x, int y)> megaChunksToSave = new HashSet<(int x, int y)>();

            public List<((int x, int y) pos, Attack attack)> attacksToDo = new List<((int x, int y) pos, Attack attack)>();
            public List<((int x, int y) pos, Color color)> attacksToDraw = new List<((int x, int y), Color color)>();

            public Dictionary<(int, int), List<Plant>> outOfBoundsPlants = new Dictionary<(int, int), List<Plant>>(); // not used as of now but in some functions so can't remove LMAO

            public HashSet<(int, int)> liquidsThatCantGoLeft = new HashSet<(int, int)>();
            public HashSet<(int, int)> liquidsThatCantGoRight = new HashSet<(int, int)>();

            public HashSet<(int x, int y)> climbablePositions = new HashSet<(int x, int y)>();

            public bool initialLoadFinished = false;

            public int chunkX = 0;
            public int chunkY = 0;

            // debug shit
            public HashSet<(int x, int y)> inertStructureLoadedChunkIndexes = new HashSet<(int x, int y)>();
            public HashSet<(int x, int y)> dynamicStructureLoadedChunkIndexes = new HashSet<(int x, int y)>();

            public Screen(Game gameToPut, int idToPut, ((int type, int subType) type, bool isMonoBiome)? forceDimensionType = null)
            {
                game = gameToPut;
                id = idToPut;
                DimensionJson dimensionJson = tryLoadDimension(game, id);
                if (dimensionJson != null)
                {
                    type = dimensionJson.type;
                    isMonoBiome = dimensionJson.isMono;
                    seed = dimensionJson.seed;
                }
                else
                {
                    if (forceDimensionType != null)
                    {
                        type = forceDimensionType.Value.type;
                        isMonoBiome = forceDimensionType.Value.isMonoBiome;
                    }
                    else
                    {
                        if (rand.Next(2) == 0)
                        {
                            type = biomeTraitsDict.Keys.ToArray()[rand.Next(biomeTraitsDict.Count)];
                            isMonoBiome = true;
                        }
                        else
                        {
                            type = (rand.Next(4), 0);
                            isMonoBiome = false;
                        }
                    }
                    seed = game.seed + id;
                    game.currentDimensionId++;
                    if (game.livingDimensionId == -1 && isMonoBiome == false && type == (2, 0)) { game.livingDimensionId = id; }
                }
                traits = getDimensionTraits(type);
                saveDimensionData(this);
                createDimensionFolders(game, id);
                if (game.playerList != null && game.playerList.Count > 0) { postPlayerLoadingScreenInit(); }
            }
            public void postPlayerLoadingScreenInit()
            {
                Player player = game.playerList[0];
                chunkX = ChunkIdx(player.posX);
                chunkY = ChunkIdx(player.posY);
                if (player.dimension == id) { forceLoadChunksForOnePoint(ChunkIdx(player.posX, player.posY), game.effectiveRadius); }
                putEntitiesAndPlantsInChunks();

                // due to GINGERBREAD this has been REMOVING so now it will BUG
                // foreach ((int x, int y) pos in chunksToMature) { if (loadedChunks.ContainsKey(pos)) { loadedChunks[pos].matureChunkToLevelTwo(); } }
            }
            public int getLCGValue(((int x, int y) pos, int layer) key, int noiseAmplitude)
            {
                if (LCGCacheDict.Count > 1000) { LCGCacheDict = new Dictionary<((int x, int y) pos, int layer), int>(); }
                if (!LCGCacheDict.ContainsKey(key)) { LCGCacheDict[key] = (int)(LCGxy(key, seed) % noiseAmplitude); }
                return LCGCacheDict[key];
            }
            public ((int x, int y) pos, float ponderation) getVoronoiValue((int x, int y) key, (int x, int y) noiseAmplitude)
            {
                if (!VoronoiCacheDict.ContainsKey(key)) { VoronoiCacheDict[key] = (((int)(key.x * noiseAmplitude.x + LCGxy((key, 1234), seed) % noiseAmplitude.x), (int)(key.y * noiseAmplitude.y + LCGxy((key, 12345), seed) % noiseAmplitude.y)), 0.8f + ((float)(LCGxy((key, 5324), seed) * 0.01f % 0.45))); }
                return VoronoiCacheDict[key];
            }
            public void addPlantsToChunk(Chunk chunk)
            {
                if (outOfBoundsPlants.ContainsKey((chunk.pos.x, chunk.pos.y)))
                {
                    chunk.exteriorPlantList = outOfBoundsPlants[(chunk.pos.x, chunk.pos.y)];
                    outOfBoundsPlants.Remove((chunk.pos.x, chunk.pos.y));
                }
            }
            public void removePlantsFromChunk(Chunk chunk)
            {
                if (chunk.exteriorPlantList.Count > 0) { outOfBoundsPlants.Add((chunk.pos.x, chunk.pos.y), new List<Plant>()); }
                foreach (Plant plant in chunk.exteriorPlantList) { outOfBoundsPlants[(chunk.pos.x, chunk.pos.y)].Add(plant); }
            }
            public void addRemoveEntities()
            {
                foreach (Entity entity in entitiesToRemove.Values)
                {
                    activeEntities.Remove(entity.id);
                    if (entity.home != null) { entity.home.setEntityAsOutside(entity); }
                    getChunkFromPixelPos((entity.posX, entity.posY)).entityList.Remove(entity);
                }
                foreach (Entity entity in entitiesToAdd.Values)
                {
                    activeEntities[entity.id] = entity;
                    entity.testOrphanage();
                }
                entitiesToRemove = new Dictionary<int, Entity>();
                entitiesToAdd = new Dictionary<int, Entity>();
            }
            public void removePlants()
            {
                foreach (Plant plant in plantsToRemove.Values)
                {
                    foreach ((int x, int y) chunkPos in plant.chunkPresence) { getChunkFromChunkPos(chunkPos).plants.Remove(plant.id); }
                    activePlants.Remove(plant.id);
                }
                plantsToRemove = new Dictionary<int, Plant>();
            }
            public void makeBitmapsOfPlants()
            {
                foreach (Plant plant in plantsToMakeBitmapsOf.Values) { plant.makeBitmap(); }
                plantsToMakeBitmapsOf = new Dictionary<int, Plant>();
            }
            public void putPlantsInChunks()
            {
                climbablePositions = new HashSet<(int x, int y)>();

                Plant[] plantArray = activePlants.Values.ToArray();
                Plant plant;
                for (int i = 0; i < plantArray.Length; i++)
                {
                    plant = plantArray[i];
                    foreach ((int x, int y) chunkPos in plant.chunkPresence) { getChunkFromChunkPos(chunkPos).plants[plant.id] = activePlants[plant.id]; }
                    if (plant.traits.isClimbable)
                    {
                        foreach (PlantElement plantElement in plant.returnAllPlantElements())
                        if (plantElement.traits.isClimbable)
                        {
                            foreach ((int x, int y) pos in plantElement.fillStates.Keys)
                            {
                                (int x, int y) pososo = plantElement.getWorldPos(pos);
                                climbablePositions.Add(pososo);
                                foreach ((int x, int y) mod in neighbourArray) { climbablePositions.Add((pososo.x + mod.x, pososo.y + mod.y)); }
                            }
                        }
                    }
                    // activePlants.Remove(plant.id);
                }
            }
            public void putEntitiesInChunks()
            {
                (int, int) chunkIndex;
                List<Entity> cringeEntities = new List<Entity>();
                Entity[] entityArray = activeEntities.Values.ToArray();
                Entity entity;
                for (int i = 0; i < entityArray.Length; i++)
                {
                    entity = entityArray[i];
                    chunkIndex = ChunkIdx(entity.posX, entity.posY);
                    if (loadedChunks.ContainsKey(chunkIndex)) { getChunkFromChunkPos(chunkIndex).entityList.Add(activeEntities[entity.id]); }
                    else if (activeEntities.ContainsKey(id)) { cringeEntities.Add(activeEntities[id]); }    // Cuz sometimes they disappear ?????????? what ???
                    // activeEntities.Remove(entity.id);
                }
                foreach (Entity entito in cringeEntities) { activeEntities[entito.id] = entito; }
            }
            public void putEntitiesAndPlantsInChunks()
            {
                putEntitiesInChunks();
                putPlantsInChunks();
            }
            public void removeEntitiesAndPlantsFromChunks(bool reinitializeActivePlantsAndEntities)
            {
                if (reinitializeActivePlantsAndEntities)
                {
                    activeEntities = new Dictionary<int, Entity>();
                    activePlants = new Dictionary<int, Plant>();
                }
                foreach (Chunk chunko in loadedChunks.Values)
                {
                    foreach (Entity entity in chunko.entityList) { activeEntities[entity.id] = entity; }
                    foreach (Plant plant in chunko.plants.Values) { activePlants[plant.id] = plant; }
                    chunko.entityList = new List<Entity>();
                    chunko.plants = new Dictionary<int, Plant>();
                }
            }
            public void forceLoadChunksForOnePoint((int x, int y) chunkLoadingPos, int magnitude)
            {
                (int x, int y) posToTest;
                for (int i = -magnitude; i < magnitude; i++)
                {
                    for (int j = -magnitude; j < magnitude; j++)
                    {
                        posToTest = (chunkLoadingPos.x + i, chunkLoadingPos.y + j);
                        getChunkFromChunkPos(posToTest, false);
                    }
                }
            }
            public void forceLoadChunksForAllPoints()
            {
                (int x, int y) posToTest;
                int magnitude;
                foreach ((int x, int y) chunkLoadingPos in chunkLoadingPoints.Keys)
                {
                    magnitude = chunkLoadingPoints[chunkLoadingPos];
                    for (int i = -magnitude; i < magnitude; i++)
                    {
                        for (int j = -magnitude; j < magnitude; j++)
                        {
                            posToTest = (chunkLoadingPos.x + i, chunkLoadingPos.y + j);
                            getChunkFromChunkPos(posToTest, false);
                        }
                    }
                }
            }
            public void loadCloseChunks()
            {
                (int x, int y) posToTest;
                int magnitude;
                int count = 0;
                foreach ((int x, int y) chunkLoadingPos in chunkLoadingPoints.Keys)
                {
                    magnitude = chunkLoadingPoints[chunkLoadingPos];
                    for (int i = -1 - magnitude; i <= magnitude; i++)
                    {
                        for (int j = -1 - magnitude; j <= magnitude; j++)
                        {
                            posToTest = (chunkLoadingPos.x + i, chunkLoadingPos.y + j);
                            if (!loadedChunks.ContainsKey(posToTest))
                            {
                                getChunkFromChunkPos(posToTest, false);
                                count++;
                                if (count > 1 + 0.5 * (Abs(game.playerList[0].speedX) + Abs(game.playerList[0].speedY))) { return; }
                            }
                        }
                    }
                }
            }
            public void unloadFarawayChunks() // this function unloads random chunks, that are not in the always loaded square around the player or in nests. HOWEVER, while the farthest away a chunk is, the less chance it has to unload, it still is random. 
            {
                // for debug

                inertStructureLoadedChunkIndexes = new HashSet<(int x, int y)>();
                foreach (Structure structure in inertStructures.Values) { foreach ((int x, int y) tile in structure.chunkPresence) { inertStructureLoadedChunkIndexes.Add(tile); } }

                dynamicStructureLoadedChunkIndexes = new HashSet<(int x, int y)>();
                foreach (Structure structure in dynamicStructures.Values) { foreach ((int x, int y) tile in structure.chunkPresence) { dynamicStructureLoadedChunkIndexes.Add(tile); } }

                int magnitude = 0;
                foreach ((int x, int y) pos in chunkLoadingPoints.Keys) { magnitude = Max(magnitude, chunkLoadingPoints[pos]); }
                int minChunkAmount = Max(magnitude, 0) * magnitude + dynamicStructureLoadedChunkIndexes.Count; // if magnitude < 0 set magnitude squared to 0

                HashSet<(int x, int y)> chunksToRemove = new HashSet<(int x, int y)>();
                (int x, int y)[] chunkKeys = loadedChunks.Keys.ToArray();
                (int x, int y) currentIdx;
                float distanceToCenter;
                for (int i = loadedChunks.Count; i > minChunkAmount; i--)
                {
                    currentIdx = chunkKeys[rand.Next(loadedChunks.Count)];
                    if (!dynamicStructureLoadedChunkIndexes.Contains(currentIdx))
                    {
                        foreach ((int x, int y) pos in chunkLoadingPoints.Keys)
                        {
                            distanceToCenter = Distance(currentIdx, pos);
                            if ((float)(rand.NextDouble()) * distanceToCenter < 1.6f * chunkLoadingPoints[pos]) { goto Fail; } // if it's too close to ANY point of loading, do not unload
                        }
                        chunksToRemove.Add(currentIdx);
                    Fail:;
                    }
                }

                actuallyUnloadTheChunks(chunksToRemove);
            }
            public void actuallyUnloadTheChunks(HashSet<(int x, int y)> chunksDict)  // Be careful to have put entities and plants inside the chunk before or else they won't be unloaded !! ! ! ! !
            {
                Chunk chunk;
                if (chunksDict.Count > 0 && true)
                {
                    foreach ((int, int) chunkPos in chunksDict)
                    {
                        if (loadedChunks.ContainsKey(chunkPos))
                        {
                            //removePlantsFromChunk(loadedChunks[chunkPos]);
                            chunk = loadedChunks[chunkPos];
                            saveChunk(loadedChunks[chunkPos]);
                            chunk.demoteToExtra();
                            extraLoadedChunks[chunkPos] = chunk;
                            loadedChunks.Remove(chunkPos);
                        }
                    }
                }
            }
            public void testToLoadMegaChunkAsExtra(Dictionary<(int x, int y), MegaChunk> newExtraLoadedMegaChunks, (int x, int y) pos)
            {
                if (megaChunks.ContainsKey(pos)) { return; }
                newExtraLoadedMegaChunks[pos] = getMegaChunkFromMegaPos(pos);
            }
            public void manageExtraLoadedChunksAndMegaChunks()   // and MegaChunks
            {
                (int x, int y) playerChunkPos = (ChunkIdx(game.playerList[0].posX), ChunkIdx(game.playerList[0].posY));
                HashSet<((int x, int y) pos, bool loadNeighbours)> newExtraLoadedMegaChunksPoses = new HashSet<((int x, int y) pos, bool loadNeighbours)>();
                HashSet<(int x, int y)> extraLoadedChunksToRemove = new HashSet<(int x, int y)>();
                foreach (Chunk chunk in extraLoadedChunks.Values)
                {
                    chunk.framesSinceLastExtraGetting += 1;
                    (int x, int y) megaPos = MegaChunkIdxFromChunkPos(chunk.pos);
                    if (chunk.framesSinceLastExtraGetting > 5 && ChebyshevDistance(chunk.pos, playerChunkPos) > game.effectiveRadius + 3 && (generatingMegachunk is null || generatingMegachunk.Value != megaPos)) { extraLoadedChunksToRemove.Add(chunk.pos); continue; }
                    if (!megaChunks.ContainsKey(megaPos)) { newExtraLoadedMegaChunksPoses.Add((megaPos, false)); }
                }
                foreach ((int x, int y) pos in extraLoadedChunksToRemove) { extraLoadedChunks.Remove(pos); }



                foreach ((int x, int y) pos in megaChunks.Keys) { newExtraLoadedMegaChunksPoses.Add((pos, true)); }
                if (generatingMegachunk != null) { newExtraLoadedMegaChunksPoses.Add((generatingMegachunk.Value, false)); }
                Dictionary<(int x, int y), MegaChunk> newExtraLoadedMegaChunks = new Dictionary<(int x, int y), MegaChunk>();
                foreach (((int x, int y) pos, bool loadNeighbours) item in newExtraLoadedMegaChunksPoses)
                {
                    testToLoadMegaChunkAsExtra(newExtraLoadedMegaChunks, item.pos);
                    if (item.loadNeighbours) { foreach ((int x, int y) mod in directionPositionArray) { testToLoadMegaChunkAsExtra(newExtraLoadedMegaChunks, (item.pos.x + mod.x, item.pos.y + mod.y)); } }
                }
                extraLoadedMegaChunks = newExtraLoadedMegaChunks;

                if (game.doBackgroundStructureGeneration)
                {
                    if (generatingMegachunk is null)
                    {
                        Player player = game.playerList[0];
                        foreach (MegaChunk megaChunk in extraLoadedMegaChunks.Values)
                        {
                            if (manhattanDistance(megaChunk.pos, MegaChunkIdxFromPixelPos((player.posX, player.posY))) > 4) { continue; }
                            if (!megaChunk.doneGeneratingStructures) { generatingMegachunk = megaChunk.pos; break; }  // Break is SUPER IMPORTANT !! Need to STOP Because after generating structures it might have extra loaded new megachunks ! ! ! 
                        }
                    }
                    if (generatingMegachunk != null && getMegaChunkFromMegaPos(generatingMegachunk.Value).generateStructuresInTheBackground()) { generatingMegachunk = null; }
                }
            }
            public void unloadMegaChunks() // megachunk resolution : 512*512
            {
                Dictionary<(int x, int y), MegaChunk> newMegaChunks = new Dictionary<(int x, int y), MegaChunk>();
                (int x, int y) megaChunkPos;
                foreach ((int x, int y) chunkPos in loadedChunks.Keys.ToArray())
                {
                    megaChunkPos = MegaChunkIdxFromChunkPos(chunkPos);
                    if (newMegaChunks.ContainsKey(megaChunkPos)) { continue; }
                    if (dynamicStructureLoadedChunkIndexes.Contains(chunkPos)) { continue; }
                    newMegaChunks[megaChunkPos] = getMegaChunkFromMegaPos(megaChunkPos);
                    megaChunks.Remove(megaChunkPos);
                }
                HashSet<(int x, int y)> chunksToRemove = new HashSet<(int x, int y)>();
                foreach (MegaChunk megaChunk in megaChunks.Values)
                {
                    if (megaChunk.isImmuneToUnloading) // Don't unload the megaChunk if it is immune to unloading
                    {
                        newMegaChunks[megaChunk.pos] = megaChunks[megaChunk.pos];
                        continue;
                    }
                    Structure structure;
                    foreach (int structureId in megaChunk.structures)
                    {
                        if (!dynamicStructures.ContainsKey(structureId)) { continue; }
                        structure = dynamicStructures[structureId];
                        if (structure.isImmuneToUnloading)  // Don't unload the megaChunk if it has immune structures in it
                        {
                            newMegaChunks[megaChunk.pos] = megaChunks[megaChunk.pos];
                            continue;
                        }
                    }
                    megaChunk.unloadAllNestsAndStructuresAndChunks(chunksToRemove);
                    saveMegaChunk(megaChunk);
                    actuallyUnloadTheChunks(chunksToRemove);
                }
                megaChunks = newMegaChunks;
                foreach ((int x, int y) pos in megaChunksToSave)
                {
                    if (megaChunks.ContainsKey(pos)) { saveMegaChunk(megaChunks[pos]); } // Else it has been unloaded and has been saved when being unloaded, so no need to save it.
                }
                megaChunksToSave = new HashSet<(int x, int y)>();
            }
            public void moveFireEffects()
            {
                (int x, int y) posToTest;
                Dictionary<(int x, int y), int> newFireEffects = new Dictionary<(int x, int y), int>();
                foreach ((int x, int y) pos in fireEffects.Keys)
                {
                    int effectiveIntensity = fireEffects[pos];
                    int newValue = (int)(effectiveIntensity * 0.7f + ((float)rand.NextDouble() * 0.2f) + ((float)rand.NextDouble() * 0.1f));
                    if (newValue <= 0) { continue; }
                    if (rand.Next(10) > 0)  // To directly try moving diagonally in 10% of cases so that even without something solid on top fire spreads out a lil bit
                    {
                        posToTest = (pos.x, pos.y + 1);
                        if (!getTileContent(posToTest).isSolid) { goto Proceed; }
                    }
                    int xMod = rand.Next(2) == 0 ? -1 : 1;
                    posToTest = (pos.x + xMod, pos.y + 1);
                    if (!getTileContent(posToTest).isSolid) { goto Proceed; }
                    posToTest = (pos.x - xMod, pos.y + 1);
                    if (!getTileContent(posToTest).isSolid) { goto Proceed; }
                    posToTest = (pos.x + xMod, pos.y);
                    if (!getTileContent(posToTest).isSolid) { goto Proceed; }
                    posToTest = (pos.x - xMod, pos.y);
                    if (!getTileContent(posToTest).isSolid) { goto Proceed; }
                    continue;
                Proceed:;
                    newFireEffects[posToTest] = newValue;
                    if (effectiveIntensity >= rand.Next(10000)) { firesToAdd.Add(pos); }
                    if (effectiveIntensity >= rand.Next(5000)) { (int x, int y) mod = getRandomItem(directionPositionArray); firesToAdd.Add((pos.x + mod.x, pos.y + mod.y)); }
                    if (effectiveIntensity >= rand.Next(1000)) { new Particle(this, pos, pos, (6, 0, 0)); }
                }
                fireEffects = newFireEffects;
            }

            public void fillBitmap(Bitmap receiver, Color color)
            {
                drawRectangle(receiver, color, (0, 0), (receiver.Size.Width, receiver.Size.Height));
            }
            public void drawRectangle(Bitmap receiver, Color color, (int x, int y) posToDraw, (int x, int y) size)
            {
                using (var g = Graphics.FromImage(receiver))
                {
                    g.FillRectangle(new SolidBrush(color), posToDraw.x, posToDraw.y, size.x, size.y);
                }
            }
            public void drawPixelFixed(Bitmap receiver, Color color, (int x, int y) posToDraw, (int x, int y) scaledOffset, int scale, bool fromTopRightCorner = false)
            {
                using (var g = Graphics.FromImage(receiver))
                {
                    g.FillRectangle(new SolidBrush(color), fromTopRightCorner ? receiver.Width - (1 + posToDraw.x + scaledOffset.x * scale) : posToDraw.x + scaledOffset.x * scale, fromTopRightCorner ? receiver.Width - (1 + posToDraw.y + scaledOffset.y * scale) : posToDraw.y + scaledOffset.y * scale, scale, scale);
                }
            }
            public void drawPixel(Bitmap receiver, Color color, (int x, int y) position, (int x, int y) camPos, int PNGmultiplicator = 1)
            {
                (int x, int y) posToDraw = (position.x - camPos.x, position.y - camPos.y);
                if (posToDraw.x >= 0 && posToDraw.x < receiver.Width && posToDraw.y >= 0 && posToDraw.y < receiver.Height)
                {
                    using (var g = Graphics.FromImage(receiver))
                    {
                        g.FillRectangle(new SolidBrush(color), posToDraw.x * PNGmultiplicator, posToDraw.y * PNGmultiplicator, PNGmultiplicator, PNGmultiplicator);
                    }
                }
            }
            public bool pasteImage(Bitmap receiver, Bitmap bitmapToDraw, (int x, int y) position, (int x, int y) camPos, int PNGmultiplicator = 1)
            {
                (int x, int y) posToDraw = (position.x - camPos.x, position.y - camPos.y);
                if (PNGmultiplicator != 1 || posToDraw.x + bitmapToDraw.Width >= 0 && posToDraw.x - bitmapToDraw.Width < receiver.Width && posToDraw.y + bitmapToDraw.Height >= 0 && posToDraw.y - bitmapToDraw.Height < receiver.Height)
                {
                    using (Graphics g = Graphics.FromImage(receiver))
                    {
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                        g.DrawImage(bitmapToDraw, posToDraw.x * PNGmultiplicator, posToDraw.y * PNGmultiplicator, bitmapToDraw.Width * PNGmultiplicator, bitmapToDraw.Height * PNGmultiplicator);
                    }
                }
                return true;
            }
            public unsafe void pasteImage(Bitmap receiver, Bitmap bitmapToDraw, Color colorToPaste, (int x, int y) position, (int x, int y) camPos, int PNGmultiplicator)
            {
                // Thank you Stephen from stackOverflow !! !! !
                //BitmapData bData = bitmapToDraw.LockBits(new Rectangle(0, 0, bitmapToDraw.Width, bitmapToDraw.Height), ImageLockMode.ReadWrite, bitmapToDraw.PixelFormat);

                /*if (false)
                {
                    ColorPalette oldPalette = bitmapToDraw.Palette;
                    ColorPalette newPalette = bitmapToDraw.Palette;
                    for (int i = 0; i < newPalette.Entries.Length; i++)
                    {
                        Color current = newPalette.Entries[i];
                        newPalette.Entries[i] = Color.FromArgb((int)(colorToPaste.A*current.A*_1On255), (int)(colorToPaste.R*current.R*_1On255), (int)(colorToPaste.G*current.G * _1On255), (int)(colorToPaste.B*current.B*_1On255));
                    }
                    bitmapToDraw.Palette = newPalette; // The crucial statement
                }*/

                (int x, int y) posToDraw = (position.x - camPos.x, position.y - camPos.y);
                if (true || posToDraw.x >= -bitmapToDraw.Width && posToDraw.x < game.effectiveRadius * 32 && posToDraw.y >= -bitmapToDraw.Height && posToDraw.y < game.effectiveRadius * 32)
                {
                    using (Graphics g = Graphics.FromImage(receiver))
                    {
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                        g.DrawImage(bitmapToDraw, posToDraw.x * PNGmultiplicator, posToDraw.y * PNGmultiplicator, bitmapToDraw.Width * PNGmultiplicator, bitmapToDraw.Height * PNGmultiplicator);
                    }
                }

                //bitmapToDraw.Palette = oldPalette; // The crucial statement

                //bitmapToDraw.UnlockBits(bData);
            }
            public Bitmap updateScreen(bool isPngToBeExported = false)
            {
                Bitmap gameBitmap = game.gameBitmap;
                Bitmap foregroundBitmap = game.foregroundBitmap;
                Bitmap lightBitmap = game.lightBitmap;

                Graphics gg = Graphics.FromImage(gameBitmap);
                gg.Clear(Color.White);
                gg.Dispose();
                Graphics gg2 = Graphics.FromImage(foregroundBitmap);
                gg2.Clear(Color.Transparent);
                gg2.Dispose();

                Player player = game.playerList[0];
                (int x, int y) camPos = (player.camPosX - game.zoomLevel, player.camPosY - game.zoomLevel);

                if (specificDebugTestPress)
                {
                    drawChunkScoresOnScreen(gameBitmap, camPos, isPngToBeExported);
                    return gameBitmap;
                }

                List<(int x, int y, int radius, Color color)> lightPositions = new List<(int x, int y, int radius, Color color)>();

                drawChunksOnScreen(gameBitmap, camPos, isPngToBeExported);

                foreach (Structure structure in dynamicStructures.Values) { drawStructureOnScreen(gameBitmap, camPos, lightPositions, structure); }

                foreach (Plant plant in MergeSortByPlantRenderingPriority(activePlants.Values.ToArray())) { drawPlantOnScreen(gameBitmap, camPos, lightPositions, plant); }
                foreach (Entity entity in activeEntities.Values) { drawEntityOnScreen(gameBitmap, camPos, lightPositions, entity); }
                foreach (Particle particle in activeParticles) { drawParticleOnScreen(gameBitmap, camPos, lightPositions, particle); }
                drawPlayerOnScreen(gameBitmap, camPos, lightPositions, player);
                drawAttacksOnScreen(gameBitmap, camPos);
                if (traits is null || traits.containsDarkBiomes) { addFireToLightPositions(lightPositions); }

                drawChunkEffectsOnScreen(gameBitmap, camPos, isPngToBeExported);
                findForegroundHiding();
                if (!debugMode)
                {
                    drawChunkForegroundOnScreen(foregroundBitmap, camPos, isPngToBeExported);
                    applyForegroundHiding(foregroundBitmap, camPos);
                    pasteImage(gameBitmap, foregroundBitmap, (0, 0), (0, 0));
                }
                if (traits is null || traits.containsDarkBiomes) { drawLightOnScreen(gameBitmap, lightBitmap, camPos, lightPositions); }
                drawChunkFireOnScreen(gameBitmap, camPos, isPngToBeExported);
                drawFogOfWarOnScreen(gameBitmap, camPos);

                if (debugMode && !isPngToBeExported && true) { drawAttacksDebugOnScreen(gameBitmap, camPos); } // debug for attacks
                if (debugMode && !isPngToBeExported && true) { drawDynamicStructureDebugOnScreen(gameBitmap, camPos); } // debug for dynamic structures (nests, villages, houses, will do nothing for portals even tho they're active)
                if (debugMode && !isPngToBeExported && true) { drawEntityPathDebugOnScreen(gameBitmap, camPos, player); } // debug for paths
                if (debugMode && !isPngToBeExported && false) { drawMiscDebugOnScreen(gameBitmap, camPos); } // debug misc
                if (true) { game.miscDebugList = new HashSet<((int x, int y) pos, Color col)>(); }  // For memory leak ig blah blah

                return gameBitmap;
            }
            public void drawChunkScoresOnScreen(Bitmap gameBitmap, (int x, int y) camPos, bool isPngToBeExported)
            {
                Chunk chunko;
                for (int i = -game.effectiveRadius; i <= game.effectiveRadius; i++)
                {
                    for (int j = -game.effectiveRadius; j <= game.effectiveRadius; j++)
                    {
                        chunko = getChunkFromChunkPos((chunkX + i, chunkY + j), !isPngToBeExported);
                        if (chunko.scoreBitmap is null) { continue; }
                        pasteImage(gameBitmap, chunko.scoreBitmap, (chunko.pos.x * 32, chunko.pos.y * 32), camPos);
                        //if (debugMode) { drawPixel(Color.Red, (chunko.position.x*32, chunko.position.y*32)); } // if want to show chunk origin
                    }
                }
            }
            public void drawChunksOnScreen(Bitmap gameBitmap, (int x, int y) camPos, bool isPngToBeExported)
            {
                Chunk chunko;
                for (int i = -game.effectiveRadius; i <= game.effectiveRadius; i++)
                {
                    for (int j = -game.effectiveRadius; j <= game.effectiveRadius; j++)
                    {
                        chunko = getChunkFromChunkPos((chunkX + i, chunkY + j), !isPngToBeExported);
                        pasteImage(gameBitmap, chunko.bitmap, (chunko.pos.x * 32, chunko.pos.y * 32), camPos);
                        //if (debugMode) { drawPixel(Color.Red, (chunko.position.x*32, chunko.position.y*32)); } // if want to show chunk origin
                    }
                }
            }
            public void drawChunkEffectsOnScreen(Bitmap gameBitmap, (int x, int y) camPos, bool isPngToBeExported)
            {
                Chunk chunko;
                for (int i = -game.effectiveRadius; i <= game.effectiveRadius; i++)
                {
                    for (int j = -game.effectiveRadius; j <= game.effectiveRadius; j++)
                    {
                        chunko = getChunkFromChunkPos((chunkX + i, chunkY + j), !isPngToBeExported);
                        pasteImage(gameBitmap, chunko.effectsBitmap, (chunko.pos.x * 32, chunko.pos.y * 32), camPos);
                    }
                }
            }
            public void drawChunkForegroundOnScreen(Bitmap gameBitmap, (int x, int y) camPos, bool isPngToBeExported)
            {

                Chunk chunko;
                for (int i = -game.effectiveRadius; i <= game.effectiveRadius; i++)
                {
                    for (int j = -game.effectiveRadius; j <= game.effectiveRadius; j++)
                    {
                        chunko = getChunkFromChunkPos((chunkX + i, chunkY + j), !isPngToBeExported);
                        pasteImage(gameBitmap, chunko.foregroundBitmap, (chunko.pos.x * 32, chunko.pos.y * 32), camPos);
                    }
                }
            }
            public void addFireToLightPositions(List<(int x, int y, int radius, Color color)> lightPositions)
            {
                Dictionary<(int x, int y), int> fireLightDict = new Dictionary<(int x, int y), int>();
                Chunk chunko;
                for (int i = -game.effectiveRadius; i <= game.effectiveRadius; i++)
                {
                    for (int j = -game.effectiveRadius; j <= game.effectiveRadius; j++)
                    {
                        chunko = getChunkFromChunkPos((chunkX + i, chunkY + j), onlyGetIfFullyLoaded:true);
                        if (chunko is null) { continue; }
                        if (chunko.fireDict is null) { continue; }
                        foreach ((int x, int y) pos in chunko.fireDict.Keys) { fireLightDict[pos] = Max(1, (int)(Math.Sqrt(chunko.fireDict[pos].effectiveIntensity) - 2)); }
                    }
                }

                int countBeforeSimplification = fireLightDict.Count;

                foreach ((int x, int y) pos in fireLightDict.Keys.ToArray())
                {
                    int fireValue = fireLightDict[pos];

                    foreach ((int x, int y) mod in directionPositionArray)
                    {
                        if (fireLightDict.ContainsKey((pos.x + mod.x, pos.y + mod.y)) && fireLightDict[(pos.x + mod.x, pos.y + mod.y)] >= fireValue) { fireLightDict.Remove(pos); break; }
                        if (fireLightDict.ContainsKey((pos.x + mod.x * 2, pos.y + mod.y * 2)) && fireLightDict[(pos.x + mod.x * 2, pos.y + mod.y * 2)] > fireValue) { fireLightDict.Remove(pos); break; }
                    }
                }

                int countAfterSimplification = fireLightDict.Count;
                float simplificationRatio = 100 * (1 - ((float)(countAfterSimplification) / countBeforeSimplification));
                
                foreach ((int x, int y) pos in fireLightDict.Keys) { lightPositions.Add((pos.x, pos.y + 2, fireLightDict[pos], fireColor)); }   // + 2 in y to make the flames go higher
            }
            public void drawChunkFireOnScreen(Bitmap gameBitmap, (int x, int y) camPos, bool isPngToBeExported)
            {
                foreach ((int x, int y) pos in fireEffects.Keys)
                {
                    int drawIntensity = fireEffects[pos];
                    if (drawIntensity > 50) { drawIntensity = 50 + (int)((drawIntensity - 50) * 0.5f); }
                    if (drawIntensity > 70) { drawIntensity = 70 + (int)((drawIntensity - 70) * 0.5f); }
                    drawPixel(gameBitmap, Color.FromArgb(Min(255, drawIntensity * 10), 255, Min(255, 150 + drawIntensity), Min(255, 50 + drawIntensity * 2)), pos, camPos);
                }

                Chunk chunko;
                for (int i = -game.effectiveRadius; i <= game.effectiveRadius; i++)
                {
                    for (int j = -game.effectiveRadius; j <= game.effectiveRadius; j++)
                    {
                        chunko = getChunkFromChunkPos((chunkX + i, chunkY + j), !isPngToBeExported);
                        chunko.makeFireBitmaps();
                        if (chunko.fireBitmap is null) { continue; }  
                        pasteImage(gameBitmap, chunko.fireBitmap, (chunko.pos.x * 32, chunko.pos.y * 32), camPos);
                    }
                }
            }
            public void drawStructureOnScreen(Bitmap gameBitmap, (int x, int y) camPos, List<(int x, int y, int radius, Color color)> lightPositions, Structure structure)
            {
                // NOT USED AND WAS NEVER USED but keep in case idk // if (structure.bitmap != null) { pasteImage(gameBitmap, structure.bitmap, (structure.pos.x + structure.posOffset.x, structure.pos.y + structure.posOffset.y), camPos); }
                if (structure.animation != null)
                {
                    int frame = ((int)(timeElapsed * 10) + (int)(structure.seed) % 100) % 4;
                    pasteImage(gameBitmap, structure.animation.frames[frame], (structure.pos.x + structure.animation.offset.x, structure.pos.y + structure.animation.offset.y), camPos);
                }
            }
            public void drawPlantOnScreen(Bitmap gameBitmap, (int x, int y) camPos, List<(int x, int y, int radius, Color color)> lightPositions, Plant plant)
            {
                if (plant.bounds.x.max + plant.outOfBoundsVisibility < camPos.x || plant.bounds.x.min - plant.outOfBoundsVisibility > camPos.x + game.zoomLevel * 2 + 1 || plant.bounds.y.max + plant.outOfBoundsVisibility < camPos.y || plant.bounds.y.min - plant.outOfBoundsVisibility > camPos.y + game.zoomLevel * 2 + 1) { return; }
                
                if (specificDebugTestPress2)
                {
                    Player player = plant.screen.game.playerList[0];
                    if (manhattanDistance((plant.posX, plant.posY), (player.posX, player.posY)) < 40) { plant.makeBitmap(true); }
                } 

                pasteImage(gameBitmap, plant.bitmap, (plant.posX + plant.posOffset.x, plant.posY + plant.posOffset.y), camPos);
                if (plant.animatedPlantElements != null && !debugMode)
                {
                    foreach (PlantElement plantElement in plant.animatedPlantElements)
                    {
                        int frame = ((int)(timeElapsed * 20) + plantElement.seed % 100) % 6;
                        (int x, int y) posToDraw = plantElement.motherPlant.getRealPos(plantElement.pos);
                        pasteImage(gameBitmap, plantElement.traits.animation.frames[frame], (posToDraw.x + plantElement.traits.animation.offset.x, posToDraw.y + plantElement.traits.animation.offset.y), camPos);
                    }
                }
                if (game.isLight && plant.lightPositions != null) { foreach ((int x, int y, int radius, Color color) item in plant.lightPositions) { lightPositions.Add(item); } }
            }
            public (int x, int y) findPreviousPastPosition(Entity entity, int segment, (int x, int y) segmentPos, (int segment, bool fromEnd, bool oriented, int angleMod, (int x, int y) pos, (bool isVariation, int? lightRadius, (int a, int r, int g, int b) value)? color) item)
            {
                if (entity.pastPositions.Count == 0) { return (entity.posX, entity.posY); }
                (int x, int y) tempPos = segmentPos;
                if (segment < 0) { return entity.pastPositions[0]; }
                if (segment == 0) { return (entity.posX, entity.posY); }
                else
                {
                    for (int i = Clamp(0, segment - 1, entity.pastPositions.Count); i < entity.pastPositions.Count && i >= 0; i--)
                    {
                        tempPos = entity.pastPositions[i];
                        if (tempPos != segmentPos) { return tempPos; }
                    }
                }
                return tempPos;
            }
            public void drawEntityOnScreen(Bitmap gameBitmap, (int x, int y) camPos, List<(int x, int y, int radius, Color color)> lightPositions, Entity entity, int forceLightRadius = 0)
            {
                if (entity.posX + entity.length < camPos.x || entity.posX - entity.length > camPos.x + game.zoomLevel * 2 + 1 || entity.posY + entity.length < camPos.y || entity.posY - entity.length > camPos.y + game.zoomLevel * 2 + 1) { return; }

                Color color = entity.color;
                if (entity.timeAtLastGottenHit > timeElapsed - 0.5f)
                {
                    float redMult = Min(1, (entity.timeAtLastGottenHit - timeElapsed + 0.5f) * 3);
                    float entityMult = 1 - redMult;
                    color = Color.FromArgb((int)(entityMult * color.R + redMult * 255), (int)(entityMult * color.G), (int)(entityMult * color.B));
                }
                if (game.isLight && (entity.traits.lightRadius != null || forceLightRadius > 0)) { lightPositions.Add((entity.posX, entity.posY, entity.traits.lightRadius is null ? forceLightRadius : entity.traits.lightRadius.Value, entity.lightColor)); }
                if (!entity.traits.transparentTail) { drawPixel(gameBitmap, color, (entity.posX, entity.posY), camPos); }
                if (entity.length > 0 || entity.traits.tailMap != null)
                {
                    if (!entity.traits.transparentTail)
                    {
                        int county = entity.pastPositions.Count;
                        for (int i = 0; i < entity.length - 1; i++)
                        {
                            if (i >= county) { break; }
                            drawPixel(gameBitmap, color, entity.pastPositions[i], camPos);
                        }
                    }

                    if (entity.traits.tailMap != null)
                    {
                        foreach ((int segment, bool fromEnd, bool oriented, int angleMod, (int x, int y) pos, (bool isVariation, int? lightRadius, (int a, int r, int g, int b) value)? color) tupelo in entity.traits.tailMap)
                        {
                            int segment = tupelo.fromEnd ? entity.pastPositions.Count - 1 - tupelo.segment : tupelo.segment - 1;
                            if (segment < -1 || entity.pastPositions.Count <= segment) { continue; }

                            (int x, int y) segmentPos = segment <= -1 ? (entity.posX, entity.posY) : entity.pastPositions[segment];
                            (int x, int y) previousSegmentPos = findPreviousPastPosition(entity, segment, segmentPos, tupelo);
                            int signX = tupelo.oriented ? 1 : SignZero(previousSegmentPos.x - segmentPos.x);
                            int angleModo = tupelo.oriented ? directionPositionDictionary[(SignZero(previousSegmentPos.x - segmentPos.x), SignZero(previousSegmentPos.y - segmentPos.y))] : 0;
                            (int x, int y) poso = rotate8(tupelo.pos, tupelo.angleMod + angleModo);

                            Color tailColor = color;
                            if (tupelo.color.HasValue)
                            {
                                if (tupelo.color.Value.isVariation == true) { tailColor = Color.FromArgb(ColorClamp(color.A + tupelo.color.Value.value.a), ColorClamp(color.R + tupelo.color.Value.value.r), ColorClamp(color.G + tupelo.color.Value.value.g), ColorClamp(color.B + tupelo.color.Value.value.b)); }
                                else { tailColor = Color.FromArgb(ColorClamp(tupelo.color.Value.value.a), ColorClamp(tupelo.color.Value.value.r), ColorClamp(tupelo.color.Value.value.g), ColorClamp(tupelo.color.Value.value.b)); }
                                if (tupelo.color.Value.lightRadius != null) { lightPositions.Add((segmentPos.x + signX * poso.x, segmentPos.y + poso.y, tupelo.color.Value.lightRadius.Value, entity.getLightColorFromColor(tailColor))); }
                            }

                            drawPixel(gameBitmap, tailColor, (segmentPos.x + signX * poso.x, segmentPos.y + poso.y), camPos);
                        }
                    }
                }
                if (entity.traits.wingTraits != null)
                {
                    Color wingColor;
                    if (entity.traits.wingTraits.Value.color.isVariation == true) { wingColor = Color.FromArgb(ColorClamp(color.A + entity.traits.wingTraits.Value.color.value.a), ColorClamp(color.R + entity.traits.wingTraits.Value.color.value.r), ColorClamp(color.G + entity.traits.wingTraits.Value.color.value.g), ColorClamp(color.B + entity.traits.wingTraits.Value.color.value.b)); }
                    else { wingColor = Color.FromArgb(ColorClamp(entity.traits.wingTraits.Value.color.value.a), ColorClamp(entity.traits.wingTraits.Value.color.value.r), ColorClamp(entity.traits.wingTraits.Value.color.value.g), ColorClamp(entity.traits.wingTraits.Value.color.value.b)); }
                    (int x, int y) wingPos = wingPosArray[(int)(entity.wingTimer / entity.traits.wingTraits.Value.period) % 8];
                    if (entity.traits.wingTraits.Value.type == 0)
                    {
                        int forceX = 0;
                        if (entity.speedX >= entity.traits.wingTraits.Value.turningSpeed * 2) { forceX = -1; }
                        else if (entity.speedX <= -entity.traits.wingTraits.Value.turningSpeed * 2) { forceX = 1; }
                        drawPixel(gameBitmap, wingColor, (entity.posX + (forceX == 0 ? (entity.speedX >= -entity.traits.wingTraits.Value.turningSpeed ? wingPos.x : 0) : forceX), entity.posY + wingPos.y), camPos);
                        drawPixel(gameBitmap, wingColor, (entity.posX + (forceX == 0 ? (entity.speedX <= entity.traits.wingTraits.Value.turningSpeed ? -wingPos.x : 0) : forceX), entity.posY + wingPos.y), camPos);
                    }
                    else if (entity.traits.wingTraits.Value.type == 1)
                    {
                        if (Abs(entity.speedX) > entity.traits.wingTraits.Value.turningSpeed || Abs(entity.speedY) > entity.traits.wingTraits.Value.turningSpeed)
                        {
                            wingPos = rotate8((1, 0), wingPos.y + directionPositionDictionary[(Abs(entity.speedY) >= 2 * Abs(entity.speedX) ? 0 : SignZero(entity.speedX), Abs(entity.speedX) >= 2 * Abs(entity.speedY) ? 0 : SignZero(entity.speedY))]);   // else if would never go orthoganal (even if speedX = 3 and speedY = 0.05 for example)
                            drawPixel(gameBitmap, wingColor, (entity.posX + wingPos.x, entity.posY + wingPos.y), camPos);
                        }
                    }
                }
            }
            public void drawPlayerOnScreen(Bitmap gameBitmap, (int x, int y) camPos, List<(int x, int y, int radius, Color color)> lightPositions, Player player)
            {
                drawEntityOnScreen(gameBitmap, camPos, lightPositions, player, 7);
                Color playerColor = player.color;
                if (!player.traits.isDigging && getChunkFromPixelPos((player.posX, player.posY)).fillStates[PosMod(player.posX), PosMod(player.posY)].isSolid) { drawPixel(gameBitmap, Color.Red, (player.posX, player.posY), camPos); }
                if (debugMode)
                {
                    Color directionColor = Color.FromArgb(100, playerColor.R, playerColor.G, playerColor.B);
                    for (int i = 1; i <= 3; i++) { drawPixel(gameBitmap, directionColor, (player.posX + player.direction.x * i, player.posY + player.direction.y * i), camPos); }
                }
            }
            public void drawParticleOnScreen(Bitmap gameBitmap, (int x, int y) camPos, List<(int x, int y, int radius, Color color)> lightPositions, Particle particle, int forceLightRadius = 0)
            {
                if (particle.posX < camPos.x || particle.posX > camPos.x + game.zoomLevel * 2 + 1 || particle.posY < camPos.y || particle.posY > camPos.y + game.zoomLevel * 2 + 1) { return; }

                Color color = particle.color;
                //if (game.isLight && entity.type == 0) { lightPositions.Add((particle.posX, particle.posY, 7, particle.lightColor)); }
                drawPixel(gameBitmap, color, (particle.posX, particle.posY), camPos);
            }
            public void drawAttacksOnScreen(Bitmap gameBitmap, (int x, int y) camPos)
            {
                foreach (((int x, int y) pos, Color color) item in attacksToDraw) { drawPixel(gameBitmap, item.color, item.pos, camPos); }
            }
            public void drawLightOnScreen(Bitmap gameBitmap, Bitmap lightBitmap, (int x, int y) camPos, List<(int x, int y, int radius, Color color)> lightPositions)
            {
                Chunk chunko;
                if (game.isLight && !debugMode) // light shit
                {
                    for (int i = -game.effectiveRadius; i <= game.effectiveRadius; i++)
                    {
                        for (int j = -game.effectiveRadius; j <= game.effectiveRadius; j++)
                        {
                            chunko = getChunkFromChunkPos((chunkX + i, chunkY + j));
                            pasteImage(lightBitmap, chunko.lightBitmap, (chunko.pos.x * 32, chunko.pos.y * 32), camPos, 1);
                        }
                    }

                    pasteBitmapTransparenciesOnBitmap(lightBitmap, lightPositions, camPos); // very slow for some reason !
                    /*else
                    {
                        foreach ((int x, int y, int radius, Color color) pos in lightPositions)
                        {
                            Bitmap bitmapo = Form1.getLightBitmap(pos.color, pos.radius);
                            for (int k = 0; k < 3; k++)
                            {
                                pasteImage(lightBitmap[k], bitmapo, pos.color, (pos.x - pos.radius, pos.y - pos.radius), camPos, 1);
                            }
                            pasteImage(lightBitmap2, bitmapo, pos.color, (pos.x - pos.radius, pos.y - pos.radius), camPos, 1);
                        }
                    }*/

                    Bitmap resizedBitmap = new Bitmap(gameBitmap.Width, gameBitmap.Height);
                    using (Graphics g = Graphics.FromImage(resizedBitmap))
                    {
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                        g.DrawImage(lightBitmap, 0, 0, resizedBitmap.Width, resizedBitmap.Height);
                    }
                    pasteLightBitmapOnGameBitmap(gameBitmap, resizedBitmap);
                }
            }
            public void drawFogOfWarOnScreen(Bitmap gameBitmap, (int x, int y) camPos)
            {
                Chunk chunko;
                if (!debugMode) // fog of war
                {
                    for (int i = -game.effectiveRadius; i <= game.effectiveRadius; i++)
                    {
                        for (int j = -game.effectiveRadius; j <= game.effectiveRadius; j++)
                        {
                            chunko = getChunkFromChunkPos((chunkX + i, chunkY + j));
                            if (chunko.explorationLevel == 0) { pasteImage(gameBitmap, black32Bitmap, (chunko.pos.x * 32, chunko.pos.y * 32), camPos); }
                            else if (chunko.explorationLevel == 1)
                            {                                           //    \/ \/ \/ THIS SHOULD NEVER HAPPEN ! Like actually what the fuck ! Due to switching from Debug mode to not debug it seems
                                pasteImage(gameBitmap, chunko.fogBitmap ?? transBlue32Bitmap, (chunko.pos.x * 32, chunko.pos.y * 32), camPos);
                            }
                        }
                    }
                }
            }
            public void drawAttacksDebugOnScreen(Bitmap gameBitmap, (int x, int y) camPos)
            {
                foreach (((int x, int y) pos, Attack attack) attack in attacksToDo)
                {
                    drawPixel(gameBitmap, Color.IndianRed, attack.pos, camPos);
                }
            }
            public void drawDynamicStructureDebugOnScreen(Bitmap gameBitmap, (int x, int y) camPos)
            {
                foreach (Structure structure in dynamicStructures.Values)
                {
                    if (!structure.isDynamic) { continue; }
                    if (structure is Nest) { drawNestDebugOnScreen(gameBitmap, camPos, structure.getItselfAsNest()); }
                    else if (structure is Village) { drawVillageDebugOnScreen(gameBitmap, camPos, structure.getItselfAsVillage()); }
                    else if (structure is House) { drawHouseDebugOnScreen(gameBitmap, camPos, structure.getItselfAsHouse()); }
                }
            }
            public void drawNestDebugOnScreen(Bitmap gameBitmap, (int x, int y) camPos, Nest nest)
            {
                if (nest == null) { return; }
                foreach ((int x, int y) posToDrawAt in nest.digErrands) { drawPixel(gameBitmap, Color.FromArgb(100, 255, 0, 0), posToDrawAt, camPos); }
                if (nest.rooms.ContainsKey(1)) { foreach ((int x, int y) posToDrawAt in nest.rooms[1].tiles) { drawPixel(gameBitmap, Color.FromArgb(100, 120, 0, 100), posToDrawAt, camPos); } }
                foreach (NestRoom room in nest.rooms.Values)
                {
                    if (room.type == 2) { foreach ((int x, int y) posToDrawAt in room.dropPositions) { drawPixel(gameBitmap, Color.FromArgb(100, 0, 0, 255), posToDrawAt, camPos); } }
                    else if (room.type == 3) { foreach ((int x, int y) posToDrawAt in room.dropPositions) { drawPixel(gameBitmap, Color.FromArgb(100, 220, 255, 150), posToDrawAt, camPos); } }
                }
            }
            public void drawVillageDebugOnScreen(Bitmap gameBitmap, (int x, int y) camPos, Village village)
            {
                if (village == null) { return; }
                Color? colorToUse = null;
                if (timeElapsed % 1 <= 0.2f) { colorToUse = village.displayColor; }
                foreach (House house in village.houses.Values) { drawHouseDebugOnScreen(gameBitmap, camPos, house, colorToUse); }
            }
            public void drawHouseDebugOnScreen(Bitmap gameBitmap, (int x, int y) camPos, House house, Color? forceDisplayColor = null)
            {
                if (house == null) { return; }
                foreach ((int x, int y) posToDrawAt in house.tiles) { drawPixel(gameBitmap, forceDisplayColor ?? house.displayColor, posToDrawAt, camPos); }
                foreach ((int x, int y) posToDrawAt in house.borders) { drawPixel(gameBitmap, Color.FromArgb(100, Color.Black), posToDrawAt, camPos); }
                foreach ((int x, int y) posToDrawAt in house.entrances) { drawPixel(gameBitmap, Color.FromArgb(100, Color.White), posToDrawAt, camPos); }
                foreach ((int x, int y) posToDrawAt in house.cosmeticTiles) { drawPixel(gameBitmap, Color.FromArgb(100, Color.Gray), posToDrawAt, camPos); }
            }
            public void drawEntityPathDebugOnScreen(Bitmap gameBitmap, (int x, int y) camPos, Player player)
            {
                Color simplifiedPathColor = Color.FromArgb(100, 200, 0, 100);
                Color collisionColor = Color.FromArgb(255 - (int)(510 * Seesaw(timeElapsed * 2.724f, 1)), 200, 100 + (int)(200 * Seesaw(timeElapsed * 2.724f, 1)), 100 + (int)(200 * Seesaw(timeElapsed * 2.724f, 1)));
                foreach (Entity entity in activeEntities.Values)
                {
                    foreach ((int x, int y) posToDrawAt in entity.pathToTarget) { drawPixel(gameBitmap, Color.FromArgb(100, entity.color.R, entity.color.G, entity.color.B), posToDrawAt, camPos); }
                    foreach ((int x, int y) posToDrawAt in entity.simplifiedPathToTarget) { drawPixel(gameBitmap, simplifiedPathColor, posToDrawAt, camPos); }
                    //foreach ((int x, int y) posToDrawAt in entity.traits.collisionPoints) { drawPixel(gameBitmap, collisionColor, (entity.posX + posToDrawAt.x, entity.posY + posToDrawAt.y), camPos); }
                    drawPixel(gameBitmap, Color.DarkBlue, entity.targetPos, camPos);
                }

                foreach ((int x, int y) posToDrawAt in player.pathToTarget) { drawPixel(gameBitmap, Color.FromArgb(100, player.color.R, player.color.G, player.color.B), posToDrawAt, camPos); }
                foreach ((int x, int y) posToDrawAt in player.simplifiedPathToTarget) { drawPixel(gameBitmap, simplifiedPathColor, posToDrawAt, camPos); }

                int signX = Sign(player.speedX);
                if (timeElapsed % 0.5f < 0.333f)
                {
                    foreach ((int x, int y) posToDrawAt in player.traits.collisionPoints.down) { drawPixel(gameBitmap, Color.Red, (player.posX + posToDrawAt.x * signX, player.posY + posToDrawAt.y), camPos); }
                }
                if (timeElapsed % 0.5f > 0.1666f)
                {
                    foreach ((int x, int y) posToDrawAt in player.traits.collisionPoints.side) { drawPixel(gameBitmap, Color.Blue, (player.posX + posToDrawAt.x * signX, player.posY + posToDrawAt.y), camPos); }
                }
                if (timeElapsed % 0.5f < 0.1666f || timeElapsed % 0.5f > 0.333)
                {
                    foreach ((int x, int y) posToDrawAt in player.traits.collisionPoints.up) { drawPixel(gameBitmap, Color.Green, (player.posX + posToDrawAt.x * signX, player.posY + posToDrawAt.y), camPos); }
                }
            }
            public void drawMiscDebugOnScreen(Bitmap gameBitmap, (int x, int y) camPos)
            {
                /*
                {   // Debug for plants exact Plant and PlantElement's positions
                    List<PlantElement> listo = new List<PlantElement>();
                    foreach (Plant plant in activePlants.Values)
                    {
                        listo.Add(plant.plantElement);
                        if (rand.Next(5) == 0) { game.miscDebugList.Add(((plant.posX, plant.posY), Color.Crimson)); }
                    }
                    while (listo.Count > 0)
                    {
                        PlantElement current = listo[0];
                        listo.RemoveAt(0);
                        foreach (PlantElement baby in current.childPlantElements) { listo.Add(baby); }
                        if (rand.Next(5) != 0) { game.miscDebugList.Insert(0, (current.motherPlant.getRealPos(current.pos), Color.MediumPurple)); }
                    }
                }*/
                foreach (Chunk chunkoko in loadedChunks.Values) { if (chunkoko.unstableLiquidCount > 0) { pasteImage(gameBitmap, transBlue32Bitmap, (chunkoko.pos.x * 32, chunkoko.pos.y * 32), camPos); } }
                foreach (((int x, int y) pos, Color col) item in game.miscDebugList) { drawPixel(gameBitmap, item.col, item.pos, camPos); }
                game.miscDebugList = new HashSet<((int x, int y) pos, Color col)>();
            }
            public void drawChunksAndMegachunksDebugOnScreen(Bitmap finalBitmap, Player player)
            {
                int xOffset = (game.loadedScreens.Count - 1) * 100;
                int scaleFactor = Max(1, 30 / (game.zoomLevel + 10));
                Color colorToDraw;
                (int x, int y) playerChunkPos = (ChunkIdx(player.posX), ChunkIdx(player.posY));
                foreach (Screen screenToDebug in game.loadedScreens.Values)
                {
                    foreach ((int x, int y) poso in screenToDebug.megaChunks.Keys)
                    {
                        if (player.screen == screenToDebug) { colorToDraw = Color.IndianRed; }
                        else { colorToDraw = Color.Crimson; }
                        drawPixelFixed(finalBitmap, colorToDraw, (100 + xOffset + playerChunkPos.x * 2, 100 + playerChunkPos.y * 2), (-poso.x, -poso.y), 32 * scaleFactor, true);
                    }
                    foreach ((int x, int y) poso in screenToDebug.extraLoadedMegaChunks.Keys)
                    {
                        if (player.screen == screenToDebug) { colorToDraw = Color.FromArgb(ColorClamp(255 - 1000 * Max(0, 0.25f - Seesaw(timeElapsed, 1))), Color.DarkRed); }
                        else { colorToDraw = Color.DarkRed; }
                        drawPixelFixed(finalBitmap, colorToDraw, (100 + xOffset + playerChunkPos.x * 2, 100 + playerChunkPos.y * 2), (-poso.x, -poso.y), 32 * scaleFactor, true);
                    }
                    if (screenToDebug.generatingMegachunk != null)
                    {
                        if (player.screen == screenToDebug) { colorToDraw = Color.FromArgb(ColorClamp(255 - 1000 * Max(0, 0.25f - Seesaw(timeElapsed, 1))), Color.Brown); }
                        else { colorToDraw = Color.Brown; }
                        drawPixelFixed(finalBitmap, colorToDraw, (100 + xOffset + playerChunkPos.x * 2, 100 + playerChunkPos.y * 2), (-screenToDebug.generatingMegachunk.Value.x, -screenToDebug.generatingMegachunk.Value.y), 32 * scaleFactor, true);
                    }
                    foreach ((int x, int y) poso in screenToDebug.dynamicStructureLoadedChunkIndexes)
                    {
                        colorToDraw = Color.FromArgb(100, 255, 255, 100);
                        drawPixelFixed(finalBitmap, colorToDraw, (100 + xOffset, 100), (-poso.x + playerChunkPos.x, -poso.y + playerChunkPos.y), 2 * scaleFactor, true);
                    }
                    foreach ((int x, int y) poso in screenToDebug.extraLoadedChunks.Keys)
                    {
                        if (screenToDebug.extraLoadedChunks[poso].maturity == 0) { colorToDraw = Color.FromArgb(ColorClamp(255 - 1000 * Max(0, 0.25f - Seesaw(timeElapsed, 1))), Color.Beige); ; }
                        else { colorToDraw = Color.FromArgb(ColorClamp(255 - 1000 * Max(0, 0.25f - Seesaw(timeElapsed, 1))), Color.DarkSeaGreen); }
                        drawPixelFixed(finalBitmap, colorToDraw, (100 + xOffset, 100), (-poso.x + playerChunkPos.x, -poso.y + playerChunkPos.y), 2 * scaleFactor, true);
                    }
                    foreach ((int x, int y) poso in screenToDebug.loadedChunks.Keys)
                    {
                        colorToDraw = Color.FromArgb(150, 0, 128, 0);
                        if (screenToDebug.loadedChunks[poso].unstableLiquidCount > 0) { colorToDraw = Color.DarkBlue; }
                        else if (screenToDebug.dynamicStructureLoadedChunkIndexes.Contains(poso)) { colorToDraw = Color.Cyan; }
                        else if (screenToDebug.inertStructureLoadedChunkIndexes.Contains(poso)) { colorToDraw = Color.FromArgb(130, 50, 130); }
                        drawPixelFixed(finalBitmap, colorToDraw, (100 + xOffset, 100), (-poso.x + playerChunkPos.x, -poso.y + playerChunkPos.y), 2 * scaleFactor, true);
                    }
                    drawPixelFixed(finalBitmap, Color.Red, (100 + xOffset, 100), (0, 0), 2 * scaleFactor, true);
                    xOffset -= 120;
                }
            }
            public void findForegroundHiding()
            {
                Player player = game.playerList[0];
                (float x, float y) poso = (player.posX + 0.5f, player.posY + 0.5f);
                game.foregroundHidingPositions = new HashSet<(int x, int y)> { (player.posX, player.posY) };
                (int lives, bool lifeLoss) life = (1, false);
                HashSet<Chunk> visitedChunks = new HashSet<Chunk>();

                List<((float x, float y) pos, (float x, float y) angle, (int lives, bool lifeLoss) life)> modsToTest = new List<((float x, float y) pos, (float x, float y) angle, (int lives, bool lifeLoss) life)>();
                int range = 13;
                (float x, float y) posToTest;
                foreach ((int x, int y) mod in neighbourPlusZeroArray)
                {
                    if (!getTileContent((player.posX + mod.x, player.posY + mod.y)).isTransparent) { continue; }
                    posToTest = (poso.x + mod.x, poso.y + mod.y);
                    for (float i = -range; i < range + 1; i++)
                    {
                        modsToTest.Add((posToTest, (-range, i), life));
                        modsToTest.Add((posToTest, (range, i), life));
                        modsToTest.Add((posToTest, (i, range), life));
                        modsToTest.Add((posToTest, (i, -range), life));
                    }
                }

                foreach (((float x, float y) pos, (float x, float y) angle, (int lives, bool lifeLoss) life) value in modsToTest) { player.rayCast(visitedChunks, value, 35, foregroundHidingPositions: game.foregroundHidingPositions); }
            }
            public void applyForegroundHiding(Bitmap foregroundBitmap, (int x, int y) camPos)
            {
                int ii;
                int jj;
                foreach ((int x, int y) pos in game.foregroundHidingPositions)
                {
                    ii = pos.x - camPos.x;
                    jj = pos.y - camPos.y;
                    if (ii < 0 || ii >= foregroundBitmap.Width || jj < 0 || jj >= foregroundBitmap.Height) { continue; }
                    foregroundBitmap.SetPixel(ii, jj, Color.Transparent);
                    // foregroundBitmap.SetPixel(ii, jj, Color.FromArgb(20, 0, 255, 0));
                }
            }
            public (BiomeTraits biome, (int x, int y) pos, int biomeSize)? findChunkWithBiome(Entity casterEntity, int minBiomeSize, (int x, int y) biomeToFind, string typeToFind = "")
            {
                HashSet<(int x, int y)> forbiddenPos = new HashSet<(int x, int y)>();
                (int x, int y) entityChunkPos = ChunkIdx(casterEntity.posX, casterEntity.posY);
                (int x, int y) currentSpiralPos = (0, 0);
                (int x, int y) posToTest;
                BiomeTraits mainBiome;

                for (int i = 0; i < 10000; i++)
                {
                    currentSpiralPos = spiralProgression(currentSpiralPos);
                    posToTest = (currentSpiralPos.x + entityChunkPos.x, currentSpiralPos.y + entityChunkPos.y);
                    if (forbiddenPos.Contains(posToTest)) { continue; }

                    mainBiome = new Chunk(this, posToTest, true).bottomLeftTileBiomeForStatsOnly[0].traits;
                    if (typeToFind == "" ? mainBiome.type == biomeToFind : mainBiome.characteristics.Contains(typeToFind))
                    {
                        int biomeSize = testIfBiomeBigEnough(posToTest, mainBiome, forbiddenPos);
                        if (biomeSize >= minBiomeSize) { return (mainBiome, posToTest, biomeSize); }
                    }
                }
                currentSpiralPos = (currentSpiralPos.x / 2, currentSpiralPos.y / 2);
                for (int i = 0; i < 10000; i++)
                {
                    currentSpiralPos = spiralProgression(currentSpiralPos);
                    posToTest = (currentSpiralPos.x * 2 + entityChunkPos.x, currentSpiralPos.y * 2 + entityChunkPos.y);
                    if (forbiddenPos.Contains(posToTest)) { continue; }

                    mainBiome = new Chunk(this, posToTest, true).bottomLeftTileBiomeForStatsOnly[0].traits;
                    if (typeToFind == "" ? mainBiome.type == biomeToFind : mainBiome.characteristics.Contains(typeToFind))
                    {
                        int biomeSize = testIfBiomeBigEnough(posToTest, mainBiome, forbiddenPos);
                        if (biomeSize >= minBiomeSize) { return (mainBiome, posToTest, biomeSize); }
                    }
                }
                return null;
            }
            public int testIfBiomeBigEnough((int x, int y) startPos, BiomeTraits traitsToFind, HashSet<(int x, int y)> forbiddenPos)
            {
                BiomeTraits currentBiomeTraits;
                (int x, int y) currentPos;
                (int x, int y) currentPos2;
                List<(int x, int y)> posToTestList = new List<(int x, int y)> { startPos };
                int count = 0;
                while (posToTestList.Any() && count < 5000)
                {
                    currentPos = posToTestList[0];
                    posToTestList.RemoveAt(0);
                    if (forbiddenPos.Contains(currentPos)) { continue; }
                    forbiddenPos.Add(currentPos);
                    currentBiomeTraits = new Chunk(this, currentPos, true).bottomLeftTileBiomeForStatsOnly[0].traits;
                    if (currentBiomeTraits != traitsToFind) { continue; }
                    foreach ((int x, int y) mod in neighbourArray)
                    {
                        currentPos2 = (currentPos.x + mod.x, currentPos.y + mod.y);
                        if (forbiddenPos.Contains(currentPos2)) { continue; }
                        posToTestList.Add(currentPos2);
                    }
                    count++;
                }
                return count;
            }
            public (TileTraits tileTraits, TileTraits foregroundTile, TileTraits backgroundTile) getFullTileContent((int x, int y) pos, bool forceMaturityLevelOne = true, bool onlyGetIfFullyLoaded = false)
            {
                if (onlyGetIfFullyLoaded && !loadedChunks.ContainsKey(ChunkIdx(pos))) { return (getTileTraits((0, -1)), getTileTraits((0, -1)), getTileTraits((0, -1))); }
                Chunk chunk = getChunkFromPixelPos(pos, forceMaturityLevelOne: forceMaturityLevelOne);
                return (chunk.fillStates[PosMod(pos.x), PosMod(pos.y)], chunk.foregroundFillStates[PosMod(pos.x), PosMod(pos.y)], chunk.backgroundFillStates[PosMod(pos.x), PosMod(pos.y)]);
            }
            public TileTraits getTileContent((int x, int y) pos, bool forceMaturityLevelOne = true, bool onlyGetIfFullyLoaded = false, int layer = 0)
            {
                if (onlyGetIfFullyLoaded && !loadedChunks.ContainsKey(ChunkIdx(pos))) { return getTileTraits((0, -1)); }
                if (layer == 0) { return getChunkFromPixelPos(pos, forceMaturityLevelOne:forceMaturityLevelOne).fillStates[PosMod(pos.x), PosMod(pos.y)]; }
                if (layer == -1) { return getChunkFromPixelPos(pos, forceMaturityLevelOne:forceMaturityLevelOne).backgroundFillStates[PosMod(pos.x), PosMod(pos.y)]; }
                if (layer == 1) { return getChunkFromPixelPos(pos, forceMaturityLevelOne:forceMaturityLevelOne).foregroundFillStates[PosMod(pos.x), PosMod(pos.y)]; }
                return getTileTraits((0, -1));  // This should never happen (if it does there's bug)
            }
            public TileTraits setTileContent((int x, int y) pos, (int type, int subType) typeToSet)
            {
                return getChunkFromPixelPos(pos).tileModification(pos.x, pos.y, typeToSet);
            }
            public TileTraits setTileContent((int x, int y) pos, TileTraits typeToSet)
            {
                return getChunkFromPixelPos(pos).tileModification(pos.x, pos.y, typeToSet);
            }
            public Chunk getChunkFromPixelPos((int x, int y) pos, bool isExtraGetting = true, bool onlyGetIfFullyLoaded = false, bool forceMaturityLevelOne = true, Dictionary<(int x, int y), Chunk> extraDict = null)
            {
                return getChunkFromChunkPos(ChunkIdx(pos), isExtraGetting, onlyGetIfFullyLoaded, forceMaturityLevelOne, extraDict);
            }
            public Chunk getChunkFromChunkPos((int x, int y) pos, bool isExtraGetting = true, bool onlyGetIfFullyLoaded = false, bool forceMaturityLevelOne = true, Dictionary<(int x, int y), Chunk> extraDict = null)  // Extradict is used
            {
                Chunk chunkToGet;
                if (loadedChunks.ContainsKey(pos))
                {
                    if (extraDict != null) { extraDict[pos] = loadedChunks[pos]; }
                    return loadedChunks[pos];
                }
                else if (onlyGetIfFullyLoaded) { return null; }
                if (extraLoadedChunks.ContainsKey(pos))
                {
                    chunkToGet = extraLoadedChunks[pos];
                    if (isExtraGetting)
                    {
                        if (forceMaturityLevelOne && chunkToGet.maturity == 0) { chunkToGet.matureChunkToLevelOne(); }
                        chunkToGet.framesSinceLastExtraGetting = 0;
                        if (extraDict != null) { extraDict[pos] = chunkToGet; }
                        return chunkToGet;
                    }
                    chunkToGet.promoteFromExtraToFullyLoaded(getChunkJson(this, pos));  // Upgrade the extraLoaded Chunk to a full Chunk, by loading all its entities, fog, plants... etc
                    loadedChunks[pos] = chunkToGet;
                    extraLoadedChunks.Remove(pos);
                    if (extraDict != null) { extraDict[pos] = chunkToGet; }
                    return chunkToGet;
                }
                chunkToGet = loadChunk(this, pos, isExtraGetting);
                if (extraDict != null) { extraDict[pos] = chunkToGet; }
                return chunkToGet;
            }
            public MegaChunk getMegaChunkFromPixelPos((int x, int y) pos, bool isExtraGetting = true)
            {
                return getMegaChunkFromMegaPos(MegaChunkIdxFromPixelPos(pos), isExtraGetting);
            }
            public MegaChunk getMegaChunkFromChunkPos((int x, int y) pos, bool isExtraGetting = true)
            {
                return getMegaChunkFromMegaPos(MegaChunkIdxFromChunkPos(pos), isExtraGetting);
            }
            public MegaChunk getMegaChunkFromMegaPos((int x, int y) pos, bool isExtraGetting = true)
            {
                if (megaChunks.ContainsKey(pos)) { return megaChunks[pos]; }
                if (extraLoadedMegaChunks.ContainsKey(pos))
                {
                    if (isExtraGetting) { return extraLoadedMegaChunks[pos]; }
                    MegaChunk megaChunkToGet = extraLoadedMegaChunks[pos];
                    megaChunks[pos] = megaChunkToGet;
                    extraLoadedMegaChunks.Remove(pos);
                    megaChunkToGet.promoteFromExtraToFullyLoaded();  // Upgrade the extraLoaded MegaChunk to a full MegaChunk, by loading all its contents and putting it in the other dict
                    return megaChunkToGet;
                }
                return loadMegaChunk(this, pos, isExtraGetting);
            }
        }
    }
}
