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

namespace Cave
{
    public class Plants
    {
        public class Plant
        {
            public Screens.Screen screen;
            public PlantElement plantElement;
            public PlantTraits traits;

            public int id;
            public (int type, int subType) type;
            public int seed;
            public int randValue;
            public int growthLevel;
            public int posX = 0;
            public int posY = 0;
            public int attachPoint; // 0 ground, 1 leftWall, 2 rightWall, 3 ceiling
            public (int r, int g, int b) fullPlantShade;
            public (int r, int g, int b) fullPlantHue;
            public Dictionary<(int type, int subType), Color> colorDict = new Dictionary<(int type, int subType), Color>();

            public float timeAtLastGrowth = timeElapsed;

            public PlantElement[] animatedPlantElements = null;
            public List<(int x, int y, int radius, Color color)> lightPositions = null;
            public int outOfBoundsVisibility = 0;

            public Bitmap bitmap = new Bitmap(1, 1);
            public Bitmap secondaryBitmap = new Bitmap(1, 1);

            public (int x, int y) posOffset = (0, 0);
            public ((int min, int max) x, (int min, int max) y) bounds = ((0, 0), (0, 0));

            public HashSet<(int x, int y)> chunkPresence = new HashSet<(int x, int y)>();

            public bool isDeadAndShouldDisappear = false;
            public bool isStable = false;
            public bool hasBeenModified = false;
            public Plant(Screens.Screen screenToPut, PlantJson plantJson)
            {
                screen = screenToPut;
                posX = plantJson.pos.Item1;
                posY = plantJson.pos.Item2;
                seed = plantJson.seed;
                randValue = plantJson.rand;
                id = plantJson.id;
                growthLevel = plantJson.grLvl;
                timeAtLastGrowth = plantJson.lastGr;
                transformPlant(plantJson.type);
                plantElement = new PlantElement(this, null, plantJson.pE);
                testAddExtraMaterialsToColorDict();     // In case fire turned wood into charcoal, so it doesn't forget to add charcoal to the dict
                makeBitmap();
            }
            public Plant(Chunk chunkToPut, (int x, int y) posToPut, (int type, int subType) typeToPut)
            {
                posX = posToPut.x;
                posY = posToPut.y;
                screen = chunkToPut.screen;
                seed = LCGint1(Abs((int)chunkToPut.chunkSeed));
                seed = Abs(seed + rand.Next(100000)); // TO CHANGE TOCHANGE cuz false randommmm
                randValue = seed;
                id = chunkToPut.screen.game.currentPlantId;
                growthLevel = 0;
                transformPlant(typeToPut);
                plantElement = new PlantElement(this, (0, 0), traits.plantElementType, seed, null, true);
                if (isDeadAndShouldDisappear) { return; }
                tryGrowToMaximum();
                if (isDeadAndShouldDisappear) { return; }
                makeBitmap();
                timeAtLastGrowth = timeElapsed;

                chunkToPut.screen.game.currentPlantId++;
                hasBeenModified = true;
            }
            public Plant(Screens.Screen screenToPut, (int, int) posToPut, (int type, int subType) typeToPut)
            {
                screen = screenToPut;
                posX = posToPut.Item1;
                posY = posToPut.Item2;
                seed = rand.Next(1000000000); //                               FALSE RANDOM NOT SEEDED ARGHHEHEEEE
                randValue = seed;
                id = screenToPut.game.currentPlantId;
                growthLevel = 0;
                transformPlant(typeToPut);
                if (!testIfPlantPositionValid()) { isDeadAndShouldDisappear = true; return; }
                plantElement = new PlantElement(this, (0, 0), traits.plantElementType, seed, null, true);
                if (isDeadAndShouldDisappear) { return; }
                testPlantGrowth(true);
                if (isDeadAndShouldDisappear) { return; }
                makeBitmap();
                timeAtLastGrowth = timeElapsed;

                screenToPut.game.currentPlantId++;
                hasBeenModified = true;
            }
            public int getplantRandValue(int mod = -1)
            {
                randValue = cashInt((seed, 7, 13), 0);
                if (mod == 0) { return 0; }
                return mod > 0 ? randValue % mod : randValue;
            }
            public (int x, int y) getRealPos((int x, int y) pos) { return (posX + pos.x, posY + pos.y); }
            public (int x, int y) getRelativePos((int x, int y) pos) { return (pos.x - posX, pos.y - posY); }
            public void findFullPlantShadeAndHue()
            {
                if (traits.fullPlantHue != null)
                {
                    float hueVar = (float)((LCGxNeg(seed) % 11) * 0.2f - 1);
                    fullPlantHue = ((int)(hueVar * traits.fullPlantHue.Value.r), (int)(hueVar * traits.fullPlantHue.Value.g), (int)(hueVar * traits.fullPlantHue.Value.b));
                }
                else { fullPlantHue = (0, 0, 0); return; }

                if (traits.fullPlantShade != null)
                {
                    float shadeVar = (float)((LCGxPos(seed) % 11) * 0.2f - 1);
                    fullPlantShade = ((int)(shadeVar * traits.fullPlantShade.Value.r), (int)(shadeVar * traits.fullPlantShade.Value.g), (int)(shadeVar * traits.fullPlantShade.Value.b));
                }
                else { fullPlantShade = (0, 0, 0); return; }

            }
            public void tryAddMaterialColor((int type, int subType) materialToAdd, ColorRange forceColorRange = null)
            {
                if (colorDict.ContainsKey(materialToAdd)) { return; }
                ColorRange c = forceColorRange ?? getMaterialTraits(materialToAdd).colorRange;
                float hueVar = (float)((seed % 201) * 0.01f - 1);
                float shadeVar = (float)((LCGz(seed) % 201) * 0.01f - 1);
                colorDict[materialToAdd] = Color.FromArgb(
                    ColorClamp(c.r.v + fullPlantHue.r + (traits.doesFPHOverride ? 0 : (int)(hueVar * c.r.h)) + fullPlantShade.r + (traits.doesFPSOverride ? 0 : (int)(shadeVar * c.r.s))),
                    ColorClamp(c.g.v + fullPlantHue.g + (traits.doesFPHOverride ? 0 : (int)(hueVar * c.g.h)) + fullPlantShade.g + (traits.doesFPSOverride ? 0 : (int)(shadeVar * c.g.s))),
                    ColorClamp(c.b.v + fullPlantHue.b + (traits.doesFPHOverride ? 0 : (int)(hueVar * c.b.h)) + fullPlantShade.b + (traits.doesFPSOverride ? 0 : (int)(shadeVar * c.b.s)))
                );
            }
            public void makeBitmap(bool flickeringPlantElements = false)
            {
                List<PlantElement> plantElements = returnAllPlantElements();
                Dictionary<(int x, int y), Color> fillDict = returnFullPlantFillDict(plantElements);
                animatedPlantElements = returnAnimatedPlantElements(plantElements);

                // To make a flickering effect when debugging
                Dictionary<(int x, int y), Color> flickerFillDict;
                if (flickeringPlantElements)
                {
                    List<PlantElement> flickerPlantElements = plantElements.ToList();
                    purgePlantElementsForFlickering(flickerPlantElements);
                    flickerFillDict = returnFullPlantFillDict(flickerPlantElements);
                }
                else { flickerFillDict = null; }

                outOfBoundsVisibility = 0;
                if (animatedPlantElements != null) { foreach (PlantElement plantElement in animatedPlantElements) { outOfBoundsVisibility = Max(outOfBoundsVisibility, plantElement.traits.animation.frames[0].Width, plantElement.traits.animation.frames[0].Height); } }

                int minX = 0;
                int maxX = 0;
                int minY = 0;
                int maxY = 0;

                Dictionary<(int x, int y), Color> fillDictToUseForRendering = flickerFillDict is null ? fillDict : flickerFillDict;
                foreach ((int x, int y) drawPos in fillDictToUseForRendering.Keys)
                {
                    if (drawPos.x < minX) { minX = drawPos.x; }
                    else if (drawPos.x > maxX) { maxX = drawPos.x; }
                    if (drawPos.y < minY) { minY = drawPos.y; }
                    else if (drawPos.y > maxY) { maxY = drawPos.y; }
                }

                int width = maxX - minX + 1;
                int height = maxY - minY + 1;

                bounds = ((posX + minX, posX + maxX), (posY + minY, posY + maxY));

                Bitmap bitmapToMake;
                bitmap = new Bitmap(width, height);
                bitmapToMake = bitmap;

                foreach ((int x, int y) drawPos in fillDictToUseForRendering.Keys)
                {
                    bitmapToMake.SetPixel(drawPos.x - minX, drawPos.y - minY, fillDictToUseForRendering[drawPos]);
                }

                posOffset = (minX, minY);

                findChunkPresence(fillDict);
                findLightPositions(plantElements);
                if (lightPositions != null) { foreach((int x, int y, int radius, Color color) item in lightPositions) { outOfBoundsVisibility = Max(outOfBoundsVisibility, item.radius); } }

                testDeath(fillDict);
            }
            public void purgePlantElementsForFlickering(List<PlantElement> plantElements)
            {
                float chance = Seesaw(timeElapsed * 0.25f, 1) * 2.4f - 0.2f;
                for (int i = plantElements.Count - 1; i >= 0; i--)
                {
                    if (rand.NextDouble() > chance) { plantElements.RemoveAt(i); }
                }
            }
            public void findChunkPresence(Dictionary<(int x, int y), Color> fillDict)
            {
                chunkPresence = new HashSet<(int x, int y)>();
                if (fillDict.Count == 0) { chunkPresence.Add(ChunkIdx(posX, posY)); }    // Needed if plant at stage 0 so it doesn't disappear forever lmfao !
                foreach ((int x, int y) posToTest in fillDict.Keys)
                {
                    chunkPresence.Add(ChunkIdx(getRealPos(posToTest)));
                }
            }
            public void findLightPositions(List<PlantElement> plantElements)
            {
                if (!traits.isLuminous) { lightPositions = null; return; }

                lightPositions = new List<(int x, int y, int radius, Color color)>();

                foreach (PlantElement element in plantElements)
                {
                    if (element.traits.lightRadius == 0 || !colorDict.ContainsKey(element.traits.lightElement)) { continue; }

                    Color col = colorDict[element.traits.lightElement];
                    Color lightColor = Color.FromArgb(255, (col.R + 255) / 2, (col.G + 255) / 2, (col.B + 255) / 2);

                    if (element.traits.forceLightAtPos) { lightPositions.Add((element.pos.x + posX, element.pos.y + posY, element.traits.lightRadius, lightColor)); }
                    foreach ((int x, int y) keyo in element.fillStates.Keys)
                    {
                        if (element.fillStates[keyo] == element.traits.lightElement)
                        {
                            lightPositions.Add((element.pos.x + posX, element.pos.y + posY, element.traits.lightRadius, lightColor));
                        }
                    }
                }
            }
            public void tryGrowToMaximum()
            {
                isStable = false;
                int maxIterations = -1;
                if (plantElement.traits.plantGrowthRules != null && plantElement.traits.plantGrowthRules.isPropagativeGrowth) { maxIterations = 2 + rand.Next(100); }
                int i = 0;
                while (!isStable && (maxIterations == -1 || i < maxIterations))
                {
                    isStable = !testPlantGrowth(true);
                    i++;
                }
                if (growthLevel < traits.minGrowthForValidity) { isDeadAndShouldDisappear = true; }
                hasBeenModified = true; // Might cause bug l8r lol but prolly not
            }
            public bool testPlantGrowth(bool forceGrowth)
            {
                // plantElement.tryToMakeParticle();
                if (forceGrowth || (!isStable && timeElapsed >= 0.2f + timeAtLastGrowth))
                {
                    int growthIncreaseInt = 0;

                    List<PlantElement> plantElementsToGrow = new List<PlantElement> { plantElement };
                    for (int i = 0; i < plantElementsToGrow.Count; i++)
                    {
                        PlantElement currentPlant = plantElementsToGrow[i];
                        growthIncreaseInt = Max(growthIncreaseInt, currentPlant.tryGrowth());
                        foreach (PlantElement plantElementToAdd in currentPlant.childPlantElements) { plantElementsToGrow.Add(plantElementToAdd); }
                    }
                    if (!forceGrowth) { makeBitmap(); }   // not to make bitmap when it's not needed (growing to max)
                    timeAtLastGrowth = timeElapsed;

                    if (growthIncreaseInt == 0) { isStable = true; return false; }
                    if (growthIncreaseInt == 1) { isStable = true; growthLevel++; hasBeenModified = true; return false; }
                    if (growthIncreaseInt == 2) { isStable = false; growthLevel++; hasBeenModified = true; return true; }
                }
                return false;
            }
            public bool testIfPositionEmpty((int x, int y) mod) // Improve for water (returns true for water, should only do that for plants)
            {
                (int x, int y) pixelPos = getRealPos(mod);
                (int x, int y) pixelTileIndex = PosMod(pixelPos);

                Chunk chunkToTest = screen.getChunkFromPixelPos(pixelPos);
                if (chunkToTest.fillStates[pixelTileIndex.x, pixelTileIndex.y].isSolid) { return false; }
                return true;
            }
            public bool testIfPlantPositionValid()
            {
                if (screen.getTileContent((posX, posY)).isSolid) { return false; } // Full tile -> Fail
                if (traits.isJesus) { if (screen.getTileContent((posX, posY)).isLiquid && screen.getTileContent((posX, posY + 1)).isAir) { return true; } }
                else if (traits.isEveryAttach)   // If not solid tile in the 8 neighbouring tile failscreen.getTileContent((posX, posY))
                {
                    foreach ((int x, int y) mod in neighbourArray) { if (screen.getTileContent((posX + mod.x, posY + mod.y)).isSolid) { return true; } }
                }
                else if (traits.isSide) { if (!screen.getTileContent((posX - 1, posY)).isAir || !screen.getTileContent((posX + 1, posY)).isAir) { return true; } }  // tile left XOR right full -> Success
                else if (screen.getTileContent((posX, posY + (traits.isCeiling ? 1 : -1))).isSolid) { return true; }    // tile under/over full -> Success
                return false;
            }
            public PlantElement[] returnAnimatedPlantElements(List<PlantElement> plantElements = null)
            {
                if (plantElements is null) { plantElements = returnAllPlantElements(); }
                foreach (PlantElement element in plantElements) { if (element.traits.animation != null) { goto animatedPEFound; } }
                return null;
            animatedPEFound:;
                List<PlantElement> animatedPlantElementList = new List<PlantElement>();
                foreach (PlantElement element in plantElements) { if (element.traits.animation != null) { animatedPlantElementList.Add(element); } }
                return animatedPlantElementList.ToArray();
            }
            public HashSet<(int x, int y)> returnAllMaterialsInPlant(List<PlantElement> plantElements = null)
            {
                if (plantElements is null) { plantElements = returnAllPlantElements(); }
                HashSet<(int type, int subType)> materialsHashSet = new HashSet<(int type, int subType)>();
                foreach (PlantElement element in plantElements) { foreach ((int type, int subType) value in element.fillStates.Values) { materialsHashSet.Add(value); } }
                return materialsHashSet;
            }
            public Dictionary<(int x, int y), Color> returnFullPlantFillDict(List<PlantElement> plantElements = null)
            {
                if (plantElements is null) { plantElements = returnAllPlantElements(); }
                Dictionary<(int x, int y), Color> fillDict = new Dictionary<(int x, int y), Color>();
                foreach (PlantElement element in plantElements)
                {
                    foreach ((int x, int y) keyo in element.fillStates.Keys)
                    {
                        (int type, int subType) material = element.fillStates[keyo];
                        if (element.colorOverrideDict != null && element.colorOverrideDict.ContainsKey(material)) { fillDict[(keyo.x + element.pos.x, keyo.y + element.pos.y)] = element.colorOverrideDict[material]; }
                        else { fillDict[(keyo.x + element.pos.x, keyo.y + element.pos.y)] = colorDict[material]; }
                    }
                }
                return fillDict;
            }
            public List<PlantElement> returnAllPlantElements()
            {
                List<PlantElement> plantElements = new List<PlantElement> { plantElement };
                for (int i = 0; i < plantElements.Count; i++)
                {
                    foreach (PlantElement plantElement in plantElements[i].childPlantElements) { plantElements.Add(plantElement); }
                }
                return plantElements;
            }
            public (int type, int subType) tryDig((int x, int y) posToDig, (int type, int subType, int typeOfElement)? currentItem = null, (int type, int subType)? targetMaterialNullable = null, bool toolRestrictions = true)
            {
                List<PlantElement> plantElements = returnAllPlantElements();

                (int x, int y) posToTest;
                foreach (PlantElement element in plantElements)
                {
                    posToTest = (posToDig.x - posX - element.pos.x, posToDig.y - posY - element.pos.y);
                    if (element.fillStates.TryGetValue((posToTest.x, posToTest.y), out (int type, int subType) value))
                    {
                        MaterialTraits traits = getMaterialTraits(value);
                        if ((targetMaterialNullable is null || targetMaterialNullable == value) && (!toolRestrictions || traits.toolGatheringRequirement == null || traits.toolGatheringRequirement.Value == currentItem))
                        {
                            element.fillStates.Remove((posToTest.x, posToTest.y));
                            screen.plantsToMakeBitmapsOf[id] = this;
                            hasBeenModified = true;
                            return value;
                        }
                    }
                }
                return (0, 0);
            }
            public void totalDestructionAtOnePos((int x, int y) posToDig, bool isFireDestruction = false)
            {
                List<PlantElement> plantElements = returnAllPlantElements();

                (int x, int y) posToTest;
                foreach (PlantElement element in plantElements)
                {
                    posToTest = (posToDig.x - posX - element.pos.x, posToDig.y - posY - element.pos.y);
                    if (element.fillStates.TryGetValue((posToTest.x, posToTest.y), out (int type, int subType) value))
                    {
                        if (isFireDestruction)
                        {
                            MaterialTraits traits = getMaterialTraits(value);
                            if (traits.flammability != null)
                            {
                                element.fillStates.Remove(posToTest);
                                if (traits.burnTransformation != null && rand.NextDouble() * 100 < traits.burnTransformation.Value.chance)
                                {
                                    if (traits.burnTransformation.Value.isTile) { screen.setTileContent(posToDig, traits.burnTransformation.Value.type); }
                                    else
                                    {
                                        element.forceFill(posToTest, traits.burnTransformation.Value.type);
                                        tryAddMaterialColor(traits.burnTransformation.Value.type);
                                    }
                                }
                                screen.plantsToMakeBitmapsOf[id] = this;
                                hasBeenModified = true;
                            }
                        }
                        else
                        {
                            element.fillStates.Remove(posToTest);
                            screen.plantsToMakeBitmapsOf[id] = this;
                            hasBeenModified = true;
                        }
                    }
                }
            }
            public List<(PlantElement, MaterialTraits)> returnAllPlantElementsWhichMaterialsAtPos((int x, int y) posToAssess)
            {
                List<PlantElement> plantElements = returnAllPlantElements();
                List<(PlantElement, MaterialTraits)> returnList = new List<(PlantElement, MaterialTraits)>();
                foreach (PlantElement element in plantElements)
                {
                    (int x, int y) posToTest = (posToAssess.x - posX - element.pos.x, posToAssess.y - posY - element.pos.y);
                    if (element.fillStates.ContainsKey(posToTest)) { returnList.Add((element, getMaterialTraits(element.fillStates[posToTest]))); }
                }
                return returnList;
            }
            public (bool found, int x, int y) findPointOfInterestInPlant((int type, int subType) elementOfInterest)
            {
                List<PlantElement> plantElements = returnAllPlantElements();

                foreach (PlantElement element in plantElements)
                {
                    if (element.fillStates.ContainsValue(elementOfInterest))
                    {
                        foreach ((int x, int y) pos in element.fillStates.Keys)
                        {
                            if (element.fillStates[pos] == elementOfInterest)
                            {
                                return (true, posX + element.pos.x + pos.x, posY + element.pos.y + pos.y);
                            }
                        }
                    }
                }

                return (false, 0, 0);
            }
            public void transformPlant((int type, int subType) newType)
            {
                type = newType;
                traits = plantTraitsDict.ContainsKey(type) ? plantTraitsDict[type] : plantTraitsDict[(-1, 0)];
                if (traits.isCeiling) { attachPoint = 1; }
                findFullPlantShadeAndHue();
                if (traits.colorOverrideArray != null)
                {
                    foreach (((int type, int subType) type, ColorRange colorRange) item in traits.colorOverrideArray) { tryAddMaterialColor(item.type, item.colorRange); }
                }
            }
            public void testAddExtraMaterialsToColorDict()
            {
                foreach ((int type, int subType) type in returnAllMaterialsInPlant()) { tryAddMaterialColor(type); }
            }
            public void testDeath(Dictionary<(int x, int y), Color> fillDict)
            {
                if (growthLevel > 0 && fillDict.Count == 0) { dieAndDrop(); }
            }
            public void dieAndDrop() { screen.plantsToRemove[id] = this; }
        }




        public class PlantElement
        {
            public Plant motherPlant;
            public PlantElement motherPlantElement;
            public PlantElementTraits traits;

            public List<PlantElement> childPlantElements = new List<PlantElement>();

            public int seed;
            public (int type, int subType, int subSubType) type;
            
            public float maxGrowthLevel;
            public int growthLevel;
            public bool growthFinished = false;
            public float growthSpeedVariation;
            public (float baseValue, float variation)? forceGrowthSpeedVariationFactor;

            public (int x, int y) pos;

            public (int x, int y) lastDrawPos = (0, 0);
            public (int x, int y) growthDirection = (0, 0);
            public (int x, int y) baseDirection = (0, 0);
            public ((int left, int right, int up, int down) width, (bool x, bool y, bool independant) canBeFlipped)? currentElementWidening;

            public int currentFrameArrayIdx = 0;
            public int frameArrayOffset = 0;

            public int currentChildArrayIdx = -1;
            public float childArrayOffset = 1;
            public int currentDirectionArrayIdx = -1;
            public float directionArrayOffset = 1;
            public int currentModArrayIdx = -1;
            public float modArrayOffset = 1;
            public int currentElementWideningArrayIdx = -1;
            public float ElementWideningArrayOffset = 1;

            public Dictionary<(int type, int subType), Color> colorOverrideDict = null;
            public Dictionary<(int x, int y), (int type, int subType)> fillStates = new Dictionary<(int x, int y), (int type, int subType)>();

            public bool isDeadAndShouldDisappear = false;
            public PlantElement(Plant motherPlantToPut, PlantElement motherPlantElementToPut, PlantElementJson plantElementJson)
            {
                motherPlant = motherPlantToPut;
                motherPlantElement = motherPlantElementToPut;

                seed = plantElementJson.s;
                type = plantElementJson.t;
                forceGrowthSpeedVariationFactor = plantElementJson.fGSVF;

                getTraitAndAddColors();

                maxGrowthLevel = plantElementJson.mG;
                growthLevel = plantElementJson.gR;
                growthFinished = plantElementJson.gF;

                pos = plantElementJson.pos;

                lastDrawPos = plantElementJson.lGP;
                growthDirection = plantElementJson.gD;
                baseDirection = plantElementJson.bD;

                currentFrameArrayIdx = plantElementJson.oIA[0];
                frameArrayOffset = plantElementJson.oIA[1];
                currentChildArrayIdx = plantElementJson.oIA[2];
                currentDirectionArrayIdx = plantElementJson.oIA[3];
                currentModArrayIdx = plantElementJson.oIA[4];
                currentElementWideningArrayIdx = plantElementJson.oIA[5];

                childArrayOffset = plantElementJson.oIAF[0];
                directionArrayOffset = plantElementJson.oIAF[1];
                modArrayOffset = plantElementJson.oIAF[2];
                ElementWideningArrayOffset = plantElementJson.oIAF[3];

                fillStates = arrayToFillstates(plantElementJson.fS);

                foreach (PlantElementJson baby in plantElementJson.pEs) { childPlantElements.Add(new PlantElement(motherPlant, this, baby)); }
            }
            public PlantElement(Plant motherPlantToPut, (int x, int y) posToPut, (int type, int subType, int subSubType) typeToPut, int seedToPut,
                PlantElement motherPlantElementToPut, bool isMainPlantElement = false, ((int x, int y) dir, bool isApplyAfter)? forceDirection = null,
                (float baseValue, float variation)? childMaxGrowthVariation = null, (float baseValue, float variation)? forceGrowthSpeedVariationFactorToPut = null,
                bool spawnStartBabiesToPut = true)
            {
                motherPlant = motherPlantToPut;
                motherPlantElement = motherPlantElementToPut;
                pos = posToPut;
                type = typeToPut;
                seed = seedToPut;
                forceGrowthSpeedVariationFactor = forceGrowthSpeedVariationFactorToPut;
                getTraitAndAddColorsAndFindMaxGrowth(motherPlantElement, childMaxGrowthVariation);
                fillStates = new Dictionary<(int x, int y), (int type, int subType)>();
                growthLevel = -1;
                isDeadAndShouldDisappear = init(isMainPlantElement, forceDirection, spawnStartBabies:spawnStartBabiesToPut) == 0;
                motherPlant.isDeadAndShouldDisappear = isMainPlantElement ? isDeadAndShouldDisappear : motherPlant.isDeadAndShouldDisappear;
            }
            public int getRandValue(int valueModifier, int modulo = -1)     // Modulo < 0 -> return random value, Modulo > 0 -> return modulo of random value 
            {
                if (modulo == 1 || modulo == 0) { return 0; }
                int randy = cashInt((valueModifier, 7, 13), seed);
                return modulo > 0 ? randy % modulo : randy;
            }
            public float getRandValueFloat(int valueModifier, float modulo = -1)     // Modulo < 0 -> return random value, Modulo > 0 -> return modulo of random value 
            {
                if (modulo == 0) { return 0; }
                int randy = cashInt((valueModifier, 7, 13), seed);
                return modulo > 0 ? randy % modulo : randy;
            }
            public void transitionToOtherPlantElement((int type, int subType, int subSubType) newType, bool spawnStartBabies = true)  // if new plant element doesn't contains a material that the old one did, it might cause bug on reload !
            {   // CAREFUL when transitioning, it will NOT be able to add the maxGrowthParentRelatedVariation related to MotherPlantElement cuz it's not passed in the function !!!
                seed = Abs((int)LCGyNeg(seed));

                currentFrameArrayIdx = 0;
                frameArrayOffset = 0;

                currentChildArrayIdx = -1;
                childArrayOffset = 1;
                currentDirectionArrayIdx = -1;
                directionArrayOffset = 1;
                currentModArrayIdx = -1;
                modArrayOffset = 1;
                currentElementWideningArrayIdx = -1;
                ElementWideningArrayOffset = 1;

                growthLevel = -1;    // not -1 cuz it's uhhh yeah !!! It's gotten init()ed before so it's 0 actually !!!!!!!!

                type = newType;
                getTraitAndAddColorsAndFindMaxGrowth();
                init(false, null, true, spawnStartBabies);
            }
            public void getTraitAndAddColors()
            {
                traits = getPlantElementTraits(type);
                
                (float baseValue, float variation)? growthSpeedVariationFactorToUse = traits.plantGrowthRules is null ? (1, 0) : traits.plantGrowthRules.growthSpeedVariationFactor;
                if (forceGrowthSpeedVariationFactor != null) { growthSpeedVariationFactorToUse = forceGrowthSpeedVariationFactor; }
                growthSpeedVariation = growthSpeedVariationFactorToUse is null ? 1 : growthSpeedVariationFactorToUse.Value.baseValue + (float)(rand.NextDouble()) * growthSpeedVariationFactorToUse.Value.variation;

                foreach ((int type, int subType) material in traits.materialsPresent) { motherPlant.tryAddMaterialColor(material); }
                if (traits.lightRadius > 0) { motherPlant.tryAddMaterialColor(traits.lightElement); }
                makeColorOverrideDict();
            }
            public void getTraitAndAddColorsAndFindMaxGrowth(PlantElement motherPlantElement = null, (float baseValue, float variation)? childMaxGrowthVariation = null)
            {
                traits = getPlantElementTraits(type);
                int maxGrowthLevelVariation = seed % (traits.maxGrowth.range + 1);
                maxGrowthLevel = traits.maxGrowth.maxLevel + maxGrowthLevelVariation;
                if (motherPlantElement != null && traits.maxGrowthParentRelatedVariation != null)
                {
                    if (traits.maxGrowthParentRelatedVariation.Value.fromEnd) { maxGrowthLevel += traits.maxGrowthParentRelatedVariation.Value.step * (motherPlantElement.maxGrowthLevel - motherPlantElement.growthLevel); }
                    else { maxGrowthLevel += traits.maxGrowthParentRelatedVariation.Value.step * motherPlantElement.growthLevel; }
                }
                if (childMaxGrowthVariation != null) { maxGrowthLevel += childMaxGrowthVariation.Value.baseValue + (childMaxGrowthVariation.Value.variation == 0 ? 0 : Sign(childMaxGrowthVariation.Value.variation) * (LCGxNeg(seed + 1432) % Abs(childMaxGrowthVariation.Value.variation))); }
                
                (float baseValue, float variation)? growthSpeedVariationFactorToUse = traits.plantGrowthRules is null ? (1, 0) : traits.plantGrowthRules.growthSpeedVariationFactor;
                if (forceGrowthSpeedVariationFactor != null) { growthSpeedVariationFactorToUse = forceGrowthSpeedVariationFactor; }
                growthSpeedVariation = growthSpeedVariationFactorToUse is null ? 1 : growthSpeedVariationFactorToUse.Value.baseValue + (float)(rand.NextDouble()) * growthSpeedVariationFactorToUse.Value.variation;
                
                if (traits.plantGrowthRules != null && traits.plantGrowthRules.offsetMaxGrowthVariation)
                {
                    directionArrayOffset += (int)(growthSpeedVariation * maxGrowthLevelVariation);
                    childArrayOffset += (int)(growthSpeedVariation * maxGrowthLevelVariation);
                    modArrayOffset += (int)(growthSpeedVariation * maxGrowthLevelVariation);
                    frameArrayOffset += (int)(growthSpeedVariation * maxGrowthLevelVariation);
                }
                foreach ((int type, int subType) material in traits.materialsPresent) { motherPlant.tryAddMaterialColor(material); }
                if (traits.lightRadius > 0) { motherPlant.tryAddMaterialColor(traits.lightElement); }
                makeColorOverrideDict();
            }
            public void makeColorOverrideDict()
            {
                if (traits.colorOverrideArray is null && (motherPlantElement is null || motherPlantElement.colorOverrideDict is null)) { return; }
                colorOverrideDict = new Dictionary<(int type, int subType), Color>();
                if (motherPlantElement != null && motherPlantElement.colorOverrideDict != null) // If motherPlantElement has color overrides, copy them (priority for motherPlantElement over motherPlant so it looks better lol)
                {
                    foreach ((int type, int subType) type in motherPlantElement.colorOverrideDict.Keys) { colorOverrideDict[type] = motherPlantElement.colorOverrideDict[type]; }
                }
                if (traits.colorOverrideArray is null) { return; }
                foreach (((int type, int subType) type, ColorRange colorRange) tuple in traits.colorOverrideArray)
                {
                    ColorRange c = tuple.colorRange ?? colorOverrideOfTypeIfPresentInMotherPlant(tuple.type) ?? getMaterialTraits(tuple.type).colorRange;
                    float hueVar = (float)((seed % 11) * 0.2f - 1);
                    float shadeVar = (float)((LCGz(seed) % 11) * 0.2f - 1);
                    colorOverrideDict[tuple.type] = Color.FromArgb(
                    ColorClamp(c.r.v + (traits.ignoreFPH ? 0 : motherPlant.fullPlantHue.r) + (motherPlant.traits.doesFPHOverride && !traits.ignoreFPH ? 0 : (int)(hueVar * c.r.h)) + (traits.ignoreFPS ? 0 : motherPlant.fullPlantShade.r) + (motherPlant.traits.doesFPSOverride && !traits.ignoreFPS ? 0 : (int)(shadeVar * c.r.s))),
                    ColorClamp(c.g.v + (traits.ignoreFPH ? 0 : motherPlant.fullPlantHue.g) + (motherPlant.traits.doesFPHOverride && !traits.ignoreFPH ? 0 : (int)(hueVar * c.g.h)) + (traits.ignoreFPS ? 0 : motherPlant.fullPlantShade.g) + (motherPlant.traits.doesFPSOverride && !traits.ignoreFPS ? 0 : (int)(shadeVar * c.g.s))),
                    ColorClamp(c.b.v + (traits.ignoreFPH ? 0 : motherPlant.fullPlantHue.b) + (motherPlant.traits.doesFPHOverride && !traits.ignoreFPH ? 0 : (int)(hueVar * c.b.h)) + (traits.ignoreFPS ? 0 : motherPlant.fullPlantShade.b) + (motherPlant.traits.doesFPSOverride && !traits.ignoreFPS ? 0 : (int)(shadeVar * c.b.s)))
                    );
                }
            }
            public ColorRange colorOverrideOfTypeIfPresentInMotherPlant((int type, int subType) type)
            {
                if (motherPlant.traits.colorOverrideArray is null) { return null; }
                foreach (((int type, int subType) type, ColorRange colorRange) tuple in motherPlant.traits.colorOverrideArray)
                {
                    if (tuple.type == type) { return tuple.colorRange; }
                }
                return null;
            }
            public (int x, int y) absolutePos((int x, int y) position)
            {
                return (pos.x + position.x, pos.y + position.y);
            }
            public (int x, int y) getWorldPos((int x, int y) position)
            {
                return (pos.x + position.x + motherPlant.posX, pos.y + position.y + motherPlant.posY);
            }
            public TileTraits getTileFromRelPos((int x, int y) testPos)
            {
                return motherPlant.screen.getTileContent(getWorldPos(testPos));
            }
            public bool testPositionEmpty((int x, int y) testPos)
            {
                if (motherPlant.testIfPositionEmpty(absolutePos(testPos))) { return true; }
                return false;
            }
            public bool tryFill((int x, int y) testPos, (int type, int subType) typeToFill)
            {
                if (motherPlant.testIfPositionEmpty(absolutePos(testPos))) { fillStates[testPos] = typeToFill; return true; }
                return false;
            }
            public void forceFill((int x, int y) testPos, (int type, int subType) typeToFill) { fillStates[testPos] = typeToFill; }
            public bool makeBabyEnd(((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance) item, (int x, int y) currentGrowPos, int seedMod, int offset, bool spawnStartBabies)
            {
                return makeBaby((item.child, item.dirType, item.mod, item.failMGIncrease, null, null), currentGrowPos, seedMod, offset, spawnStartBabies);
            }
            public bool makeBabyEndSpecial(((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (float baseValue, float variation)? childMaxGrowthVariation, (float baseValue, float variation)? forceGrowthSpeedVariationFactor, int chance) item, (int x, int y) currentGrowPos, int seedMod, int offset, bool spawnStartBabies)
            {
                return makeBaby((item.child, item.dirType, item.mod, item.failMGIncrease, item.childMaxGrowthVariation, item.forceGrowthSpeedVariationFactor), currentGrowPos, seedMod, offset);
            }
            public bool makeBabyEndAbortive(((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, int chance) item, (int x, int y) currentGrowPos, int seedMod, int offset, bool spawnStartBabies)
            {
                return makeBaby((item.child, item.dirType, item.mod, 0, null, null), currentGrowPos, seedMod, offset, spawnStartBabies);
            }
            public bool makeBabyStart(((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance) item, (int x, int y) currentGrowPos, int seedMod, int offset)
            {
                return makeBaby((item.child, item.dirType, item.mod, item.failMGIncrease, null, null), currentGrowPos, seedMod, offset);
            }
            public bool makeBabyNormal(((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance) item, (int x, int y) currentGrowPos, int seedMod)
            {
                return makeBaby((item.child, item.dirType, item.mod, item.failMGIncrease, null, null), currentGrowPos, seedMod, offset:853);
            }
            public bool makeBaby(((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (float baseValue, float variation)? childMaxGrowthVariation, (float baseValue, float variation)? forceGrowthSpeedVariationFactor) item, (int x, int y) currentGrowPos, int seedMod, int offset, bool spawnStartBabies = true)
            {
                (int x, int y) posToUse = motherPlant.traits.isOldBuggySystem ? lastDrawPos : currentGrowPos;   // Before BlueBell Forest update, the plants used lastDrawPos to spawn children (which is a bug). Now that the bug is fixed, the plants use currentGrowPos as they should, but the plants made before looked ugly since they were made to use lastGrowPos. This allows them to use it and makes them pretty again. Please make me pretty again. Pl3ase make m3 pR3tty ag@in. P|_3@53 M@K3 M3 pR3++1 @G@1N. P|_333@@@@@@@@@55533
                (int x, int y) babyPos = (item.dirType == 0 || item.dirType == 5 || item.dirType == 6) ? (posToUse.x + item.mod.x * Sign(baseDirection.x), posToUse.y + item.mod.y) : posToUse;
                if (traits.plantGrowthRules != null && traits.plantGrowthRules.preventGapsOnChildSpawn > 0)
                {
                    int allowDiag = traits.plantGrowthRules.preventGapsOnChildSpawn == 1 ? 1 : 0;
                    if (currentElementWidening is null)
                    {
                        if (babyPos.x < currentGrowPos.x - allowDiag) { babyPos = (currentGrowPos.x - allowDiag, currentGrowPos.y); }
                        else if (babyPos.x > currentGrowPos.x + allowDiag) { babyPos = (currentGrowPos.x + allowDiag, currentGrowPos.y); }
                        if (babyPos.y < currentGrowPos.y - allowDiag) { babyPos = (currentGrowPos.x, currentGrowPos.y - allowDiag); }
                        else if (babyPos.y > currentGrowPos.y + allowDiag) { babyPos = (currentGrowPos.x, currentGrowPos.y + allowDiag); }
                    }
                    else
                    {
                        int EWrealLeft = Sign(baseDirection.x) >= 0 ? currentElementWidening.Value.width.left : currentElementWidening.Value.width.right;
                        int EWrealRight = Sign(baseDirection.x) >= 0 ? currentElementWidening.Value.width.right : currentElementWidening.Value.width.left;
                        if (babyPos.x < currentGrowPos.x - EWrealLeft - allowDiag) { babyPos = (currentGrowPos.x - EWrealLeft - allowDiag, currentGrowPos.y); }
                        else if (babyPos.x > currentGrowPos.x + EWrealRight + allowDiag) { babyPos = (currentGrowPos.x + EWrealRight + allowDiag, currentGrowPos.y); }
                        if (babyPos.y < currentGrowPos.y - currentElementWidening.Value.width.down - allowDiag) { babyPos = (currentGrowPos.x, currentGrowPos.y - currentElementWidening.Value.width.down - allowDiag); }
                        else if (babyPos.y > currentGrowPos.y + currentElementWidening.Value.width.up + allowDiag) { babyPos = (currentGrowPos.x, currentGrowPos.y + currentElementWidening.Value.width.up + allowDiag); }
                    }
                }
                babyPos = absolutePos(babyPos);

                ((int x, int y) dir, bool isApplyAfter)? babyDirection = null;
                if (item.dirType == 1) { babyDirection = (item.mod, false); }
                else if (item.dirType == 2) { babyDirection = (baseDirection, false); }
                else if (item.dirType == 3) { babyDirection = (directionPositionArray[PosMod(directionPositionDictionary[growthDirection] + item.mod.x, 8)], false); }
                else if (item.dirType == 4) { babyDirection = (directionPositionArray[PosMod(directionPositionDictionary[growthDirection] + item.mod.x * baseDirection.x, 8)], false); }
                else if (item.dirType == 5) { babyDirection = ((SignZero(item.mod.x), SignZero(item.mod.y)), true); }
                else if (item.dirType == 6) { babyDirection = ((SignZero(item.mod.x), SignZero(item.mod.y)), false); }
                else if (item.dirType == 7) { babyDirection = (item.mod, true); }

                if (item.dirType != 2 && babyDirection != null) { babyDirection = ((babyDirection.Value.dir.x * Sign(baseDirection.x), babyDirection.Value.dir.y), babyDirection.Value.isApplyAfter); }    // To flip it depending on mother plantelement orientation : MIGHT BREAK EVERYTHING

                PlantElement baby = new PlantElement(motherPlant, babyPos, item.child, getRandValue(seed + 923147 * seedMod + offset * 10000), this, false, babyDirection, item.childMaxGrowthVariation, item.forceGrowthSpeedVariationFactor, spawnStartBabies);
                if (baby.isDeadAndShouldDisappear)
                {
                    maxGrowthLevel += item.failMGIncrease;
                    return false;
                }
                childPlantElements.Add(baby);
                return true;
            }

            public int findBaseDirection(((int x, int y) dir, bool isApplyAfter)? forceDirection)
            {
                (int x, int y)? baseDirectionToApplyAfter = null;
                if (traits.plantGrowthRules != null && traits.plantGrowthRules.startDirection != null)
                {
                    if (forceDirection is null || forceDirection.Value.isApplyAfter)
                    {
                        ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped) dir = traits.plantGrowthRules.startDirection.Value;
                        baseDirection = (dir.direction.x * (dir.canBeFlipped.x ? (rand.Next(2) * 2 - 1) : 1), dir.direction.y * (dir.canBeFlipped.y ? (rand.Next(2) * 2 - 1) : 1));
                    }
                    if (forceDirection != null)
                    {
                        if (forceDirection.Value.isApplyAfter) { baseDirectionToApplyAfter = (baseDirection.x == 0 ? forceDirection.Value.dir.x : baseDirection.x, baseDirection.y == 0 ? forceDirection.Value.dir.y : baseDirection.y); }
                        else { baseDirection = (baseDirection.x == 0 ? forceDirection.Value.dir.x : baseDirection.x, baseDirection.y == 0 ? forceDirection.Value.dir.y : baseDirection.y); }
                    }
                }
                else if (forceDirection != null)
                {
                    if (forceDirection.Value.isApplyAfter) { baseDirectionToApplyAfter = forceDirection.Value.dir; }
                    else { baseDirection = forceDirection.Value.dir; }
                }
                else if (motherPlant.traits.isEveryAttach)
                {
                    if (!testPositionEmpty((0, -1))) { baseDirection = (baseDirection.x, 1); }
                    else if (!testPositionEmpty((0, 1))) { baseDirection = (baseDirection.x, -1); }
                    if (!testPositionEmpty((-1, 0))) { baseDirection = (1, baseDirection.y); }
                    else if (!testPositionEmpty((1, 0))) { baseDirection = (-1, baseDirection.y); }
                    if (baseDirection == (0, 0)) { return 0; }  // Plant was floating. Wadafak.
                }
                else if (traits.plantGrowthRules != null && traits.plantGrowthRules.isPropagativeGrowth) { baseDirection = (0, 0); }  // temp, so mold doesn't get moved lol
                else if (motherPlant.traits.isCeiling) { baseDirection = (0, -1); }
                else if (motherPlant.traits.isSide)
                {
                    if (testPositionEmpty((-1, 0)))
                    {
                        if (testPositionEmpty((1, 0))) { return 0; }    // Both sides were empty, should not happen but in case plant die
                        baseDirection = (-1, 0);
                    }
                    else if (testPositionEmpty((1, 0))) { baseDirection = (1, 0); }
                    else { return 0; }  // Both sides were not empty, plant sandwiched lol, for now plant die but later might change idk
                }
                else { baseDirection = (0, 1); }

                growthDirection = baseDirection;
                baseDirection = (baseDirection.x == 0 ? getRandValue(seed + 7, 2) * 2 - 1 : baseDirection.x, baseDirection.y == 0 ? getRandValue(seed + 13, 2) * 2 - 1 : baseDirection.y);
                if (baseDirectionToApplyAfter != null) { baseDirection = baseDirectionToApplyAfter.Value; }

                return -1;  // Return -1 to say everything went good lol
            }
            public int init(bool isMainPlantElement = false, ((int x, int y) dir, bool isApplyAfter)? forceDirection = null, bool isTransition = false, bool spawnStartBabies = true)
            {
                if (!isTransition) { fillStates = new Dictionary<(int x, int y), (int type, int subType)>(); }
                if (!isTransition || forceDirection != null) { if (findBaseDirection(forceDirection) == 0) { return 0; } }
                if (traits.plantGrowthRules != null)
                {
                    childArrayOffset += (int)(traits.plantGrowthRules.childOffset.baseValue + getRandValueFloat(seed + 143243, traits.plantGrowthRules.childOffset.variation + 1) + (traits.plantGrowthRules.childOffset.maxGrowthScaling * maxGrowthLevel));
                    directionArrayOffset += (int)(traits.plantGrowthRules.dGOffset.baseValue + getRandValueFloat(seed + 183941, traits.plantGrowthRules.dGOffset.variation + 1) + (traits.plantGrowthRules.dGOffset.maxGrowthScaling * maxGrowthLevel));
                    modArrayOffset += (int)(traits.plantGrowthRules.pMOffset.baseValue + getRandValueFloat(seed + 147392, traits.plantGrowthRules.pMOffset.variation + 1) + (traits.plantGrowthRules.pMOffset.maxGrowthScaling * maxGrowthLevel));
                    ElementWideningArrayOffset += (int)(traits.plantGrowthRules.eWoffset.baseValue + getRandValueFloat(seed + 165843, traits.plantGrowthRules.eWoffset.variation + 1) + (traits.plantGrowthRules.eWoffset.maxGrowthScaling * maxGrowthLevel));
                    currentElementWidening = traits.plantGrowthRules.startElementWidening;

                    if (!isTransition)
                    {
                        if (!isMainPlantElement) { updatePos(growthDirection); } // if the first plantElement created by the plant (like the trunk of a tree, stem of a flower...)
                        lastDrawPos = (-growthDirection.x, -growthDirection.y);
                    }
                }

                if (traits.requiredEmptyTiles != null)
                {
                    if (traits.plantGrowthRules is null || traits.plantGrowthRules.tileContentNeededToGrow is null)
                    {
                        foreach (((int x, int y) pos, (bool x, bool y) baseDirectionFlip) item in traits.requiredEmptyTiles)
                        {
                            if (!testPositionEmpty((item.pos.x * (item.baseDirectionFlip.x && baseDirection.x < 0 ? -1 : 1), item.pos.y * (item.baseDirectionFlip.y && baseDirection.y < 0 ? -1 : 1))))
                            {
                                growthLevel = -1;
                                return 0;
                            }
                        }
                    }
                    else
                    {
                        foreach (((int x, int y) pos, (bool x, bool y) baseDirectionFlip) item in traits.requiredEmptyTiles)
                        {
                            if (!traits.plantGrowthRules.tileContentNeededToGrow.Contains(getTileFromRelPos((item.pos.x * (item.baseDirectionFlip.x && baseDirection.x < 0 ? -1 : 1), item.pos.y * (item.baseDirectionFlip.y && baseDirection.y < 0 ? -1 : 1))).type))
                            {
                                growthLevel = -1;
                                return 0;
                            }
                        }
                    }
                }
                if (traits.specificRequiredEmptyTiles != null)
                {
                    foreach (((int x, int y) pos, (int type, int subType) type, (bool x, bool y) baseDirectionFlip) item in traits.specificRequiredEmptyTiles)
                    {
                        if (getTileFromRelPos((item.pos.x * (item.baseDirectionFlip.x && baseDirection.x < 0 ? -1 : 1), item.pos.y * (item.baseDirectionFlip.y && baseDirection.y < 0 ? -1 : 1))).type != item.type)
                        {
                            growthLevel = -1;
                            return 0;
                        }
                    }
                }

                if (spawnStartBabies) { birthStartChildren(); }

                growthLevel = 0;
                return 2;
            }
            public void birthStartChildren(bool childrenPassed = false)
            {
                HashSet<(int type, int subType, int subSubType)> passedChildren = new HashSet<(int type, int subType, int subSubType)>();
                if (childrenPassed && childPlantElements.Count > 0)
                {
                    foreach (PlantElement childPlantElement in childPlantElements) { passedChildren.Add(childPlantElement.type); }
                }
                else { childrenPassed = false; }
                if (traits.plantGrowthRules != null && traits.plantGrowthRules.childrenOnGrowthStart != null && traits.plantGrowthRules.childrenOnGrowthStart.Length > 0)
                {
                    int offset = 0;
                    foreach (((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance) item in traits.plantGrowthRules.childrenOnGrowthStart)
                    {
                        if (childrenPassed && passedChildren.Contains(item.child)) { continue; }
                        if (item.chance != 100 && getRandValue((int)maxGrowthLevel + (int)childArrayOffset + 20000, 100) > item.chance) { continue; }
                        makeBabyStart(item, lastDrawPos, 0, traits.plantGrowthRules.mirrorTwinChildren ? 0 : offset);
                        offset += 1;
                    }
                }
            }
            public int tryGrowth()  // 0 -> Growth Failed and ABORT, 1 -> Final growth, won't grow anymore after but SUCCESS, 2 -> Normal growth, SUCCESS and continue after
            {
                if (growthFinished) { return 0; }

                if (growthLevel == -1)
                {
                    growthLevel = 0;
                    return 2;  // should NEVER happen ??
                }

                if (traits.frames != null && traits.frames.Length != 0)  // for traits, first growth level at which the plantElement start to develop is at 0. for plantGrowthRules, it is at 1. Be careful
                {
                    if (growthLevel > maxGrowthLevel) { return 0; }    // Fail if already at max growth
                    growthLevel++;
                    if (currentFrameArrayIdx < traits.frames.Length)
                    {
                        ((int frame, int range) changeFrame, PlantStructureFrame frame) frame = traits.frames[(currentFrameArrayIdx) % traits.frames.Length];

                        int cost = (int)(growthSpeedVariation * (frame.changeFrame.frame + (Abs((int)LCGxPos(seed + currentFrameArrayIdx)) % (frame.changeFrame.range + 1))));
                        if (growthLevel - frameArrayOffset >= cost)
                        {
                            frameArrayOffset += cost;
                            currentFrameArrayIdx++;

                            fillStates = new Dictionary<(int x, int y), (int type, int subType)>();
                            foreach ((int x, int y) pos in frame.frame.elementDict.Keys) { tryFill((pos.x * (frame.frame.directionalFlip.x ? baseDirection.x : 1), pos.y * (frame.frame.directionalFlip.y ? baseDirection.y : 1)), frame.frame.elementDict[pos]); }
                            // maybe make it so the growth only succceeds if > half of the newly filled fillStates have been successfully filled ? If not it cancels the growth, keep old fillStates, and doesn't increase growthLevel. No fuck off don't do that dumbass. Idk.
                        }
                    }
                    if (growthLevel > maxGrowthLevel)   // If was final growth
                    {
                        if (traits.deathChild != null && (traits.deathChild.Value.chance == 100 || getRandValue((int)maxGrowthLevel + (int)childArrayOffset + 20000, 100) <= traits.deathChild.Value.chance)) { makeBabyEnd((traits.deathChild.Value.plantElement, 0, traits.deathChild.Value.offset, 0, 100), lastDrawPos, growthLevel, 1, true); }
                        if (traits.transitionToOtherPlantElementOnGrowthEnd != null)
                        {
                            transitionToOtherPlantElement(traits.transitionToOtherPlantElementOnGrowthEnd.Value);
                            return 2;
                        }
                        return 1;
                    }
                    return 2;
                }
                else if (traits.plantGrowthRules != null)
                {
                    (int x, int y) drawPos = lastDrawPos;
                    int growthLevelToTest = growthLevel + 1;
                    if (growthLevelToTest > maxGrowthLevel) // Test if plant growth finished and would overgrow. If it has endChildren spawn them before stopping plant growth forever
                    {
                        if (traits.plantGrowthRules.childrenOnGrowthEnd != null || traits.plantGrowthRules.childrenOnGrowthEndSpecial != null)
                        {
                            int sameChance = getRandValue((int)maxGrowthLevel + (int)childArrayOffset + 582012, 100);
                            int successfulEndChildren = 0;
                            if (traits.plantGrowthRules.childrenOnGrowthEnd != null)
                            {
                                drawPos = lastDrawPos;
                                int offset = 0;
                                foreach (((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance) item in traits.plantGrowthRules.childrenOnGrowthEnd)
                                {
                                    offset += 1;
                                    if (item.chance != 100 && (traits.plantGrowthRules.sameChanceForEndChildren ? sameChance : getRandValue((int)maxGrowthLevel + (int)childArrayOffset + 20000 + offset, 100)) > item.chance) { continue; }
                                    if (makeBabyEnd(item, drawPos, 1, traits.plantGrowthRules.mirrorTwinChildren ? 0 : offset, !traits.plantGrowthRules.transmitStickyChildrenOnGrowthEnd)) { successfulEndChildren++; }
                                }
                            }
                            if (traits.plantGrowthRules.childrenOnGrowthEndSpecial != null)
                            {
                                drawPos = lastDrawPos;
                                int offset = 0;
                                foreach (((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (float baseValue, float variation)? childMaxGrowthVariation, (float baseValue, float variation)? forceGrowthSpeedVariationFactor, int chance) item in traits.plantGrowthRules.childrenOnGrowthEndSpecial)
                                {
                                    offset += 1;
                                    if (item.chance != 100 && (traits.plantGrowthRules.sameChanceForEndChildren ? sameChance : getRandValue((int)maxGrowthLevel + (int)childArrayOffset + 284392 + offset, 100)) > item.chance) { continue; }
                                    if (makeBabyEndSpecial(item, drawPos, 1, traits.plantGrowthRules.mirrorTwinChildren ? 0 : offset, !traits.plantGrowthRules.transmitStickyChildrenOnGrowthEnd)) { successfulEndChildren++; }
                                }
                            }
                            if (traits.transitionToOtherPlantElementOnGrowthEnd != null)    // wait according to the comment on top it should not happen if plantElement doesn't have children on growth end ??? yet it does ??? Who coded this shit i am confused
                            {
                                lastDrawPos = drawPos;
                                transitionToOtherPlantElement(traits.transitionToOtherPlantElementOnGrowthEnd.Value);
                                return 2;   // return not goto !! improtant ig ?
                            }
                            else if (traits.plantGrowthRules.transmitStickyChildrenOnGrowthEnd && successfulEndChildren > 0)  // It's in the else because if there's a transition it's NOT YET the time to transmit the children because the plant isn't really fully grown
                            {
                                transmitStickyChildren(successfulEndChildren);
                            }
                        }
                        goto SuccessButStop;    // Stop the growth forever.
                    }

                    if (traits.plantGrowthRules.directionGrowthArray != null && traits.plantGrowthRules.directionGrowthArray.Length > 0)
                    {
                        while (traits.plantGrowthRules.loopDG || currentDirectionArrayIdx + 1 < traits.plantGrowthRules.directionGrowthArray.Length)
                        {
                            ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance) item = traits.plantGrowthRules.directionGrowthArray[(currentDirectionArrayIdx + 1) % traits.plantGrowthRules.directionGrowthArray.Length];

                            float cost = growthSpeedVariation * (item.changeFrame.frame + getRandValue((int)directionArrayOffset + 10000, item.changeFrame.range + 1));
                            if (growthLevelToTest - directionArrayOffset < cost) { break; }

                            directionArrayOffset += cost;
                            currentDirectionArrayIdx++;

                            if (item.chance == 100 || getRandValue(growthLevelToTest + (int)directionArrayOffset + 20000, 100) <= item.chance)
                            {
                                if (traits.plantGrowthRules.rotationalDG) { growthDirection = directionPositionArray[PosMod(directionPositionDictionary[growthDirection] + item.direction.x * (item.canBeFlipped.x ? baseDirection.x : 1), 8)]; }
                                else { growthDirection = (item.direction.x * (item.canBeFlipped.x ? (item.canBeFlipped.independant ? (rand.Next(2) * 2 - 1) : baseDirection.x) : 1), item.direction.y * (item.canBeFlipped.y ? (item.canBeFlipped.independant ? (rand.Next(2) * 2 - 1) : baseDirection.y) : 1)); }
                            }
                        }
                    }   

                    drawPos = (lastDrawPos.x + growthDirection.x, lastDrawPos.y + growthDirection.y);

                    if (traits.plantGrowthRules.growthPosModArray != null && traits.plantGrowthRules.growthPosModArray.Length > 0 && (traits.plantGrowthRules.loopPM || currentModArrayIdx + 1 < traits.plantGrowthRules.growthPosModArray.Length))
                    {
                        ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance) item = traits.plantGrowthRules.growthPosModArray[(currentModArrayIdx + 1) % traits.plantGrowthRules.growthPosModArray.Length];

                        float cost = growthSpeedVariation * (item.changeFrame.frame + getRandValue((int)modArrayOffset + 20000, item.changeFrame.range + 1));
                        if (growthLevelToTest - modArrayOffset >= cost)
                        {
                            modArrayOffset += cost;
                            currentModArrayIdx++;

                            if (item.chance == 100 || getRandValue(growthLevelToTest + (int)modArrayOffset + 20000, 100) <= item.chance) { drawPos = (drawPos.x + item.mod.x * (item.canBeFlipped.x ? (item.canBeFlipped.independant ? (rand.Next(2) * 2 - 1) : baseDirection.x) : 1), drawPos.y + item.mod.y * (item.canBeFlipped.y ? (item.canBeFlipped.independant ? (rand.Next(2) * 2 - 1) : baseDirection.y) : 1)); }
                        }
                    }

                    if (traits.plantGrowthRules.preventGaps)
                    {
                        if (Abs(drawPos.x - lastDrawPos.x) > 1) { drawPos = (lastDrawPos.x + Sign(drawPos.x - lastDrawPos.x), drawPos.y); }
                        if (Abs(drawPos.y - lastDrawPos.y) > 1) { drawPos = (drawPos.x, lastDrawPos.y + Sign(drawPos.y - lastDrawPos.y)); }
                    }

                    if (traits.plantGrowthRules.hindrancePreventionPositions != null)
                    {
                        HashSet<(int x, int y)> posToRemove = new HashSet<(int x, int y)>();
                        (int x, int y) worldPos = getWorldPos(drawPos);
                        motherPlant.screen.game.miscDebugList.Add((worldPos, Color.PeachPuff));
                        if (drawPos.x < lastDrawPos.x && traits.plantGrowthRules.hindrancePreventionPositions.Value.left != null)
                        {
                            foreach ((int x, int y, bool stopGrowth) poso in traits.plantGrowthRules.hindrancePreventionPositions.Value.left)
                            {
                                motherPlant.screen.game.miscDebugList.Add(((worldPos.x + poso.x, worldPos.y + poso.y), Color.Red));
                                if (motherPlant.screen.getTileContent((worldPos.x + poso.x, worldPos.y + poso.y)).isSolid)
                                {
                                    if (poso.stopGrowth) { goto Fail; }
                                    else { posToRemove.Add((poso.x, poso.y)); }
                                }
                            }
                        }
                        else if (drawPos.x > lastDrawPos.x && traits.plantGrowthRules.hindrancePreventionPositions.Value.right != null)
                        {
                            foreach ((int x, int y, bool stopGrowth) poso in traits.plantGrowthRules.hindrancePreventionPositions.Value.right)
                            {
                                motherPlant.screen.game.miscDebugList.Add(((worldPos.x + poso.x, worldPos.y + poso.y), Color.Red));
                                if (motherPlant.screen.getTileContent((worldPos.x + poso.x, worldPos.y + poso.y)).isSolid)
                                {
                                    if (poso.stopGrowth) { goto Fail; }
                                    else { posToRemove.Add((poso.x, poso.y)); }
                                }
                            }
                        }
                        if (drawPos.y < lastDrawPos.y && traits.plantGrowthRules.hindrancePreventionPositions.Value.down != null)
                        {
                            foreach ((int x, int y, bool stopGrowth) poso in traits.plantGrowthRules.hindrancePreventionPositions.Value.down)
                            {
                                motherPlant.screen.game.miscDebugList.Add(((worldPos.x + poso.x, worldPos.y + poso.y), Color.Red));
                                if (motherPlant.screen.getTileContent((worldPos.x + poso.x, worldPos.y + poso.y)).isSolid)
                                {
                                    if (poso.stopGrowth) { goto Fail; }
                                    else { posToRemove.Add((poso.x, poso.y)); }
                                }
                            }
                        }
                        else if (drawPos.y > lastDrawPos.y && traits.plantGrowthRules.hindrancePreventionPositions.Value.up != null)
                        {
                            foreach ((int x, int y, bool stopGrowth) poso in traits.plantGrowthRules.hindrancePreventionPositions.Value.up)
                            {
                                motherPlant.screen.game.miscDebugList.Add(((worldPos.x + poso.x, worldPos.y + poso.y), Color.Red));
                                if (motherPlant.screen.getTileContent((worldPos.x + poso.x, worldPos.y + poso.y)).isSolid)
                                {
                                    if (poso.stopGrowth) { goto Fail; }
                                    else { posToRemove.Add((poso.x, poso.y)); }
                                }
                            }
                        }
                        foreach ((int x, int y) pos in posToRemove) { foreach (PlantElement child in childPlantElements) { if (child.traits.isSticky != null) { child.fillStates.Remove(pos); } } } // Crucial
                    }

                    while (traits.plantGrowthRules.elementWideningArray != null && traits.plantGrowthRules.elementWideningArray.Length > 0 && (traits.plantGrowthRules.loopEW || currentElementWideningArrayIdx + 1 < traits.plantGrowthRules.elementWideningArray.Length))
                    {
                        (((int left, int right, int up, int down) width, (bool x, bool y, bool independant) canBeFlipped)?, (int frame, int range) changeFrame) item = traits.plantGrowthRules.elementWideningArray[(currentElementWideningArrayIdx + 1) % traits.plantGrowthRules.elementWideningArray.Length];

                        float cost = growthSpeedVariation * (item.changeFrame.frame + getRandValue((int)ElementWideningArrayOffset + 60000, item.changeFrame.range + 1));
                        if (growthLevelToTest - ElementWideningArrayOffset >= cost)
                        {
                            currentElementWidening = item.Item1;
                            currentElementWideningArrayIdx++;
                            ElementWideningArrayOffset += cost;
                        }
                        else { break; }
                    }


                    if (traits.plantGrowthRules.growthAbortiveChild != null)
                    {
                        if (traits.plantGrowthRules.growthAbortiveChild.Value.chance == 100 || getRandValue(seed + 6085234, 100) <= traits.plantGrowthRules.growthAbortiveChild.Value.chance)
                        {
                            if (growthLevelToTest == traits.plantGrowthRules.growthAbortiveChild.Value.growthLevel.baseValue + getRandValue(seed + 35893, traits.plantGrowthRules.growthAbortiveChild.Value.growthLevel.variation + 1))
                            {
                                int sameChance = getRandValue((int)maxGrowthLevel + (int)childArrayOffset + 8539213, 100);
                                int successfulAbortiveChildren = 0;
                                drawPos = lastDrawPos;
                                int offset = 0;
                                foreach (((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, int chance) item in traits.plantGrowthRules.growthAbortiveChild.Value.array)
                                {
                                    offset += 1;
                                    if (item.chance != 100 && (traits.plantGrowthRules.sameChanceForEndChildren ? sameChance : getRandValue((int)maxGrowthLevel + (int)childArrayOffset + 20000 + offset, 100)) > item.chance) { continue; }
                                    if (makeBabyEndAbortive(item, drawPos, 1, traits.plantGrowthRules.mirrorTwinChildren ? 0 : offset, !traits.plantGrowthRules.transmitStickyChildrenOnGrowthEnd)) { successfulAbortiveChildren++; }
                                }
                                if (traits.plantGrowthRules.transmitStickyChildrenOnGrowthEnd && successfulAbortiveChildren > 0) { transmitStickyChildren(successfulAbortiveChildren); }
                                goto SuccessButStop;
                            }
                        }
                    }

                    while (traits.plantGrowthRules.childArray != null && traits.plantGrowthRules.childArray.Length > 0 && (traits.plantGrowthRules.loopChild || currentChildArrayIdx + 1 < traits.plantGrowthRules.childArray.Length))
                    {
                        ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance) item = traits.plantGrowthRules.childArray[(currentChildArrayIdx + 1) % traits.plantGrowthRules.childArray.Length];

                        float cost = (traits.plantGrowthRules.doNotApplyGrowthSpeedVariationToChildren ? 1 : growthSpeedVariation) * (item.birthFrame.frame + getRandValue((int)childArrayOffset + 30000, item.birthFrame.range + 1));
                        if (growthLevelToTest - childArrayOffset >= cost)
                        {   // This part here will make it so it the baby chance is not 100 AND fails it still proceeds in the array even without spawning the bebe
                            if ((item.chance < 100 && getRandValue(growthLevelToTest + (int)childArrayOffset + 20000, 100) > item.chance) || makeBabyNormal(item, drawPos, growthLevelToTest))  // Only increase cost and position when the growth of the child succeeds. Might add that as a parameter idk to make some kids skippable
                            {
                                currentChildArrayIdx++;
                                childArrayOffset += cost;
                            }
                            else { break; }
                        }
                        else { break; }
                    }

                    if (traits.plantGrowthRules.isPropagativeGrowth)
                    {
                        if (growthLevel >= maxGrowthLevel) { goto Fail; }    // If overgrown

                        for (int i = 0; i < 1 + (int)(fillStates.Count * 0.2f); i++)
                        {
                            if (fillStates.Count == 0) { drawPos = (0, 0); }
                            else
                            {
                                drawPos = getRandomKey(fillStates);
                                Chunk chunko = motherPlant.screen.getChunkFromPixelPos(motherPlant.getRealPos(drawPos));
                                if (chunko.fireDict != null && chunko.fireDict.ContainsKey(motherPlant.getRealPos(drawPos))) { goto FailButContinue; }  // Abort if tile to propagate from is one fire lol
                                
                                if (traits.plantGrowthRules.canPropagateDiagonally)
                                {
                                    int rando = rand.Next(8);
                                    drawPos = (drawPos.x + directionPositionArray[rando].x, drawPos.y + directionPositionArray[rando].y);
                                }
                                else
                                {
                                    int rando = rand.Next(4);
                                    drawPos = (drawPos.x + neighbourArray[rando].Item1, drawPos.y + neighbourArray[rando].Item2);
                                }

                                if (traits.plantGrowthRules.requiredTileStateToPropagate != null)
                                {
                                    TileTraits tileTraits = getTileFromRelPos((drawPos.x + traits.plantGrowthRules.requiredTileStateToPropagate.Value.pos.x, drawPos.y + traits.plantGrowthRules.requiredTileStateToPropagate.Value.pos.y));
                                    if ((traits.plantGrowthRules.requiredTileStateToPropagate.Value.state == 0 && !tileTraits.isAir) || (traits.plantGrowthRules.requiredTileStateToPropagate.Value.state == 1 && !tileTraits.isLiquid) || (traits.plantGrowthRules.requiredTileStateToPropagate.Value.state == 2 && !tileTraits.isSolid)) { goto FailButContinue; }
                                }
                            }
                            if (traits.plantGrowthRules.tileToConvertToPropagative != null && fillStates.Count > 0) { tryPropagativeTileConversion(getRandomKey(fillStates), traits.plantGrowthRules.tileToConvertToPropagative.Value); }
                            if (!fillStates.ContainsKey(drawPos) && tryFill(drawPos, traits.plantGrowthRules.materalToFillWith)) { goto Success; }
                        }
                        goto FailButContinue;
                    }

                    TileTraits currentTile = getTileFromRelPos(drawPos);
                    if (traits.plantGrowthRules.tileContentNeededToGrow != null && !traits.plantGrowthRules.tileContentNeededToGrow.Contains(currentTile.type)) { goto Fail; }
                    (int type, int subType) materialToFillTileWith = traits.plantGrowthRules.materalToFillWith;
                    if (traits.plantGrowthRules.fillWithOtherMaterial != null)
                    {
                        foreach (((int type, int subType) material, int threshold, int variation, bool fromEnd) item in traits.plantGrowthRules.fillWithOtherMaterial)
                        {
                            int growthLevelRequired = item.threshold + getRandValue(6853932, item.variation + 1);
                            if (item.fromEnd ? (maxGrowthLevel - growthLevelToTest) < growthLevelRequired : growthLevelToTest >= growthLevelRequired) { materialToFillTileWith = item.material; }
                        }
                    }
                    if (traits.plantGrowthRules.fillWithOtherMaterialPeriodic != null) { materialToFillTileWith = traits.plantGrowthRules.fillWithOtherMaterialPeriodic.Value.materials[PosMod(growthLevelToTest + getRandValue(58392903, traits.plantGrowthRules.fillWithOtherMaterialPeriodic.Value.variation + 1), Max(1, traits.plantGrowthRules.fillWithOtherMaterialPeriodic.Value.materials.Length))];}
                    
                    if (currentElementWidening is null) { if (!tryFill(drawPos, materialToFillTileWith)) { goto Fail; } }
                    else
                    {
                        bool success = tryFill(drawPos, materialToFillTileWith);
                        for (int i = 1; i < currentElementWidening.Value.width.left + 1; i++)
                        {
                            if (!tryFill((drawPos.x - i * (currentElementWidening.Value.canBeFlipped.x && baseDirection.x < 0 ? -1 : 1), drawPos.y), materialToFillTileWith)) { break; }
                            success = true;
                        }
                        for (int i = 1; i < currentElementWidening.Value.width.right + 1; i++)
                        {
                            if (!tryFill((drawPos.x + i * (currentElementWidening.Value.canBeFlipped.x && baseDirection.x < 0 ? -1 : 1), drawPos.y), materialToFillTileWith)) { break; }
                            success = true;
                        }
                        for (int i = 1; i < currentElementWidening.Value.width.down + 1; i++)
                        {
                            if (!tryFill((drawPos.x, drawPos.y - i * (currentElementWidening.Value.canBeFlipped.y && baseDirection.y < 0 ? -1 : 1)), materialToFillTileWith)) { break; }
                            success = true;
                        }
                        for (int i = 1; i < currentElementWidening.Value.width.up + 1; i++)
                        {
                            if (!tryFill((drawPos.x, drawPos.y + i * (currentElementWidening.Value.canBeFlipped.y && baseDirection.y < 0 ? -1 : 1)), materialToFillTileWith)) { break; }
                            success = true;
                        }
                        if (!success) { goto Fail; }

                        if (growthLevelToTest == 1 && motherPlant.plantElement == this) // Make trees hanging over jagged terrain have a downwards extension so they don't float weirdly
                        {
                            for (int i = 1; i < currentElementWidening.Value.width.left + 1; i++)
                            {
                                if (!testPositionEmpty((drawPos.x - i * (currentElementWidening.Value.canBeFlipped.x && baseDirection.x < 0 ? -1 : 1), drawPos.y))) { break; }
                                for (int k = 1; k <= currentElementWidening.Value.width.left * 2 + 2 - i * 2; k++)
                                {
                                    if (!tryFill((drawPos.x - i * (currentElementWidening.Value.canBeFlipped.x && baseDirection.x < 0 ? -1 : 1), drawPos.y - k), materialToFillTileWith)) { break; }
                                }
                            }
                            for (int i = 1; i < currentElementWidening.Value.width.right + 1; i++)
                            {
                                if (!testPositionEmpty((drawPos.x + i * (currentElementWidening.Value.canBeFlipped.x && baseDirection.x < 0 ? -1 : 1), drawPos.y))) { break; }
                                for (int k = 1; k <= currentElementWidening.Value.width.right * 2 + 2 - i * 2; k++)
                                {
                                    if (!tryFill((drawPos.x + i * (currentElementWidening.Value.canBeFlipped.x && baseDirection.x < 0 ? -1 : 1), drawPos.y - k), materialToFillTileWith)) { break; }
                                }
                            }
                        }
                    }
                    

                    if (currentTile.isLiquid)
                    {
                        if (traits.plantGrowthRules.liquidIncreasesMaxGrowth != null) { maxGrowthLevel += traits.plantGrowthRules.liquidIncreasesMaxGrowth.Value; }
                        if (traits.plantGrowthRules.liquidIncreasesChildOffset != null) { childArrayOffset += traits.plantGrowthRules.liquidIncreasesChildOffset.Value; }
                        if (traits.plantGrowthRules.liquidIncreasesDGOffset != null) { directionArrayOffset += traits.plantGrowthRules.liquidIncreasesDGOffset.Value; }
                        if (traits.plantGrowthRules.liquidIncreasesPMOffset != null) { modArrayOffset += traits.plantGrowthRules.liquidIncreasesPMOffset.Value; }
                        if (traits.plantGrowthRules.liquidIncreasesEWOffset != null) { ElementWideningArrayOffset += traits.plantGrowthRules.liquidIncreasesEWOffset.Value; }
                    }
                    updateStickyChildren(drawPos);
                    if (growthLevelToTest >= maxGrowthLevel + (traits.plantGrowthRules.childrenOnGrowthEnd != null || traits.plantGrowthRules.childrenOnGrowthEndSpecial != null ? 1 : 0))
                    {
                        if (traits.transitionToOtherPlantElementOnGrowthEnd != null)
                        {
                            lastDrawPos = drawPos;
                            transitionToOtherPlantElement(traits.transitionToOtherPlantElementOnGrowthEnd.Value);
                            return 2;   // return not goto !! improtant ig ?
                        }
                        goto SuccessButStop;
                    }
                    goto Success;

                Fail:;
                    return 0;

                SuccessButStop:;
                    lastDrawPos = drawPos;
                    growthLevel = growthLevelToTest;
                    growthFinished = true;
                    return 1;

                Success:;
                    lastDrawPos = drawPos;
                    growthLevel = growthLevelToTest;
                FailButContinue:;
                    return 2;
                }
                return 0;
            }
            public void transmitStickyChildren(int successfulEndChildren)
            {
                PlantElement currentChild;
                List<PlantElement> endChildren = new List<PlantElement>();
                int endChildrenIdx = childPlantElements.Count - successfulEndChildren;
                for (int i = 0; i < successfulEndChildren; i++) // Get all end children (that were spawned just before) that can spawn start children
                {
                    currentChild = childPlantElements[endChildrenIdx + i];
                    if (currentChild.traits.plantGrowthRules is null || currentChild.traits.plantGrowthRules.childrenOnGrowthStart is null) { continue; }
                    endChildren.Add(currentChild);
                }
                for (int i = 0; i < endChildrenIdx; i++)    // Loop through sticky children to transmit them to end children if they were gonna spawn a start child of the same type
                {
                    currentChild = childPlantElements[i];
                    if (currentChild.traits.isSticky is null) { continue; }
                    foreach (PlantElement endChild in endChildren)
                    {
                        foreach (var item in endChild.traits.plantGrowthRules.childrenOnGrowthStart)
                        {
                            if (item.child == currentChild.traits.type)
                            {
                                endChildrenIdx--;
                                endChild.childPlantElements.Add(currentChild);
                                childPlantElements.RemoveAt(i);
                                if (i >= endChildrenIdx) { goto exitLoop; }
                                currentChild = childPlantElements[i];
                            }
                        }
                    }
                }
            exitLoop:;
                foreach (PlantElement endChild in endChildren) { endChild.birthStartChildren(true); }
            }
            public void updateStickyChildren((int x, int y) newPos)
            {
                foreach (PlantElement child in childPlantElements)
                {
                    if (child.traits.isSticky != null)
                    {
                        child.pos = absolutePos(newPos);
                        child.pos = (child.pos.x + child.traits.isSticky.Value.pos.x * (child.traits.isSticky.Value.flip.x && baseDirection.x < 0 ? -1 : 1), child.pos.y + child.traits.isSticky.Value.pos.y * (child.traits.isSticky.Value.flip.y && baseDirection.y < 0 ? -1 : 1));
                        child.updateStickyChildren(child.lastDrawPos);
                    }
                }
            }
            public bool tryPropagativeTileConversion((int x, int y) pos, (int type, int subType) tileToConvertTo)
            {
                if (!fillStates.ContainsKey(pos)) { return false; }
                int moldyTiles = 0;
                int fullTiles = 0;
                (int x, int y) posToTest;
                foreach ((int x, int y) mod in neighbourArray)
                {
                    posToTest = (pos.x + mod.x, pos.y + mod.y);
                    if (motherPlant.screen.getTileContent(motherPlant.getRealPos(posToTest)).isSolid) { fullTiles += 1; }
                    if (fillStates.ContainsKey(posToTest)) { moldyTiles += 1; }
                }
                if (moldyTiles + fullTiles >= 4)
                {
                    (int x, int y) realPos = motherPlant.getRealPos(pos);
                    motherPlant.screen.setTileContent(realPos, (5, 0));
                    motherPlant.screen.plantFullDestructionsToDo.Add(realPos);  // This will also remove the mold tile in the mold plant element so no need to remove it before
                    return true;
                }
                return false;
            }
            public bool tryToMakeParticle()
            {
                if (traits.plantGrowthRules != null && traits.plantGrowthRules.isPropagativeGrowth && fillStates.Count > 0)
                {
                    if (rand.Next(10) == 0)
                    {
                        (int x, int y) pos = motherPlant.getRealPos(fillStates.Keys.ToArray()[rand.Next(fillStates.Count)]);
                        new Particle(motherPlant.screen, pos, pos, (5, 3, 2), motherPlant.id);  // mold particle
                        return true;
                    }
                }
                return false;
            }
            public void updatePos((int x, int y) mod)
            {
                foreach (PlantElement plantElement in childPlantElements)
                {
                    plantElement.pos = (plantElement.pos.x + mod.x, plantElement.pos.y + mod.y);
                    plantElement.updatePos(mod);
                }
                pos = (pos.x + mod.x, pos.y + mod.y);
            }
            public void updatePosSet((int x, int y) posToSet)
            {
                (int x, int y) mod = (posToSet.x - pos.x, posToSet.y - pos.y);
                foreach (PlantElement plantElement in childPlantElements)
                {
                    plantElement.pos = (plantElement.pos.x + mod.x, plantElement.pos.y + mod.y);
                    plantElement.updatePos(mod);
                }
                pos = posToSet;
            }
        }
    }
}
