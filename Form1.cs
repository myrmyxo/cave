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


namespace Cave
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }
        private void Form1_Load(object sender, EventArgs e)
        {
            Cursor.Hide();
            currentDirectory = System.IO.Directory.GetCurrentDirectory();

            makeBlackBitmap();
            makeLightBitmaps();

            loadSpriteDictionaries();

            makeTileTraitsDict();
            makeMaterialTraitsDict();
            makeAttackTraitsDict();
            makeEntityTraitsDict();
            makePlantElementTraitsDict();
            makePlantTraitsDict();
            makeFamousTerrainFeaturesTraitsDict();
            makeBiomeTraitsDict();
            makeDimensionTraitsDict();
            makeStructureTraitsDict();

            makeTheFilledChunk();

            //     ---- - - CURRENTLY DOING - - ----
            //
            // Whipped Cream biome, Chocolate Biome, bubblegum biome ? Bubblegum bubble baloons floating mongolfiere ??
            // Sour candy biomes when acidity high ???, Salty caramel and Salty licorice biomes when salinity high ? Mints when its COLD ??? Sugar desert/plains ?
            // Syrup oceans with sugar crystals growing ? AND SYRUP SWAMPS ??? Sounds cool lol ICE CREAM BIOME
            //
            // Echinacea, Cornflower ?, Ratibida pinnata, Rudbeckia, Sunflowers (Helianthus), Blazing star
            //
            // heathlands and shrublands and stuff HEATHHH
            // Biomes with low light and with fungi when illumination is low ? And if it gets under 0 it gets very dangerous, like deep dark in minefart or idk ?

            //          --- - TO DO LIST - ---
            //
            // Make nests not appear in certain biomes.
            // Fix plants spawning. Make megaChunks priority loading (to stop overlaps and weird generation).
            // Player fairy transfo when in fairy liquid. Craft tools. Auto sorting in inventory. Blood breathing ? Extract o2 from blood.
            // Optimize/functionalize lake maker function
            // EntityCemetary and PlantCemetary folders, putting the files of dead Entities/Plants there
            // Hornet nests -> search for point of interests in plants should take place with SPIRAL function
            // Hornets : 3 types of attack. Warning sting (first attack, to tell to fuk off, scares creatures off the den, second attack, actual stings that deal poison, third attack, mandible slash that can cause bleeding)
            // Message from player character portrait (LMFAO LIKE IF THERE WAS ONE) : "I feel like i'm very much not wanted here..." to tell player that hornet did a warning attack. "I should really get out before they get angry" on the second one.
            // They a loud BUZZ and every hornet aggroes on the player
            // GoHome function for hornets. They go to main room/random room in the nest
            // Upside down trees ! And other plants like that ! A WHOLE Upside down forest ?? That would be hella cool actually
            // Fix the fucking mold... or make it interesting. Make that, on mold conversion, it Digs ALL tiles in plants present. As an ATTACK like all diggings will be made.
            // The uh... menu... and uh text... and uh dialogues... and uh villages... and uhhhhhhh make an actual fucking game uhhh
            // nornet nests disappear when they empty, FIX THE OUTSIDE ENTITY SHIT FFS
            // Hornet larvae climbing up to the ceiling to go pupate ?
            // Bubble effects in water ?
            // Fishing rod
            // PlantElement side ponderation factor -> prevent all branches of a tree from spawning on the same size (like a left facing decrease directionScore by 1, if < -2 if will force right facing for next child, same for the opposite. Allows to have more equilibrated trees and shite).
            // Traits behaviors of entities ? idk.
            // A luminous liquid ocean in the chandelier dimension ? idk.
            // -> Inverted lakes (floating luminescent lily pads spawn there and in lakes also)
            // -> Make light sources have varying High intensity/Low intensity circles, so player can have a BIG low intensity light in some cases. Maye have a different size for if in water or not ? Like in water bigger low intensity but smaller high intensity (or the opposite, or just lower in general since water.)).
            // -> Add pufferfish UUUUUUUURRRRRRRRRGHHHHHHHHHHHHHHHHHHHHIHHHHHHHHHHHHHHHHHLHHHHHHHHHHHHHHHHHHHHHYHHHHHHHHHHHHHHHH <33333333333333333333
            // Oysters that grow on the side of mangrove tree roots when in water ? food source ?
            // Find a way to have the effect of stuff being immerged in liquid be DARKER IN COLOR instead of just being an alpha effect (when plant in water, it's not just closer to water color BUT also darker)
            // -> Super hard to do bc if the effect is aready darker it will just make the water darker too and thus make change water color and have no effect on the color of the stuff in them... fak
            // MAKE THE CACHE DICTS GET REINITIALIZED WHEN THEY GET TOO BIG !!! MEMORY LEAK !!!!!!!
            // Turn the individual findBiome() LISTS of (traits, ponderation) into a big (traits, ponderation)[32,32,4 or 5] ARRAY. Might actually reduce computation time by a LOT. idk.
            // guuuys i've got such a cool idea it's like a FLOATING ISLANDS fucking biome (or dimension) surely this has NEVER BEEN DONE ever before so ILL PUT IT AS A FUCKING LUDUM DARE THEME FFS
            // Wait what the fuck ??? Ludum Dare is like cancelled forever ???????? i'm actually shocked what the actual fuck this fucking sucks. Mike i love you pleas come back
            // Breathability noise ???
            // Backrooms dimension ???
            // Salty Frozen Ocean biome !!! With different plants. More ANGULAR, like cristals ?? salt cristals ?? Idk --> No actually due to BRINE REJECTION it's not the case ! Salt water freezing expells the salt out ! So Frozen ocean with pockets of brine ?
            // --> Danger/Breathability noise, that makes dangerous biome spawn like. SLIME. MOLD.
            // Have VORONOI OCEANS ??????????? would be fucking nice no ???????
            // Make it so the fireEffects dict gets SAVED when closing screens ! In like dimensionJson (if it exists i forgot) or whatever the fuck. Important because it can spread fire so not purely cosmetic
            // Reorganise plants and entity spawns. Now before spawning everything, make it so when loading the chunks, it spawns a list of plants to try to spawn. So if it propagates plants next to it, the second chunk with just have that list updated. yay.
            // When growing plants, make the new tile always be plant material for trees ? THEN on next growth or last growth replace it with wood. So it looks like a bud.
            // Add the option to prevent spawn of new children in plants when too close to max growth level. Would be useful if children of growth end to prevent overlaps.
            // FIX ALL THE PLANTS AS THEY HAD THEIR CHILD SPAWNING decalé DUE TO uh the lastDrawPos being used instead of drawPos (bug fixed but made lots of shit).

            // - - - Le Evil Bugz... - - -
            // Raycast : In diagonal can bypass if 2*2 oxxo, and when faraway sometimes even passes through 1 line thick full 1D walls... wtf
            // 30/01/2025 Once, a broken honey storage room was made, as the tunnel that lead to it made it have a leak mid height (tunnel dug in the bordel...)
            // -> Waterskippers fly 1 tile above ground also ???????????? They don't fall (bug with jesus)
            // When worms are on solid ground, like in air on top of a solid... they stop moving lol
            // An ocean biome was leaking out in a slime biome ??? the fuck
            // When making portal, it FUCKING EATS THE PLANTS AROUND IT ????????? LIKE DUDE ??? STOP ???
            // Entities exiting chunks seems to disappear still... Fuuuckkk. Not sure tho !
            // Sometimes leakage between ice ocean and ocean, due to antiborder idk thing
            // Vines when arriving on terrain that forces them to move left or right become MONSTRUOUS
            // Portals... bug again... the dimension doesn't get unloaded anymore when going far from portal... fuuuck
            // Transition between Mangrove, Algae Ocean + Salt Ocean is buggy. The individual mangrove/salt and magrove algae work but when it's in the middle of algae/salt transition they get chopped up ??
            // Prevent Entities and Plants from spawning in Nests/Structures (depending on the type of structure). With a "forbiddenLocations" HashSet that's applied to ChunkJson when the Structure/Nest is applied to Chunks.
            // Downwards Flesh Tree looks WEIRD now. Due to changes in plant system (need to fix and maybe other plants are buggy now).
            // Entities don't die in acid anymore. Even when negative health.
            // When spawning in an Algae Ocean it's clear that all fish spawned in the same chunk are the same color -> no real random shit bleh blah
            // ENTITIES KEEP OF FUCKING DESPAWNING
            // Dynamic structure loading is buggy as and does not load nests in succession anymore ???
            // Rarely nonReplacableTiles doesn't work and a house has sand instead for some reason
            // When a dynamic structure does not contain any chunk in chunkPresence it cannot get unloaded ?? Memory leak wtf (idk what it means)
            // Leakage between normal ocean/ice ocean, when intermixed with other biomes (like just normal cold)

            // - - - Cool Ideas For Later ! - - -
            // make global using thing because it's RAD... IT DOES NOT FUCKING WORK because not right version guhhh
            // add a dimension that is made ouf of pockets inside unbreakable terrain, a bit like an obsidian biome but scaled up.
            // make it possible to visit entities/players inventories lmfao
            // looping dimensions ???? Could be cool. And serve as TELEPORT HUBS ???
            // maybe depending on a parameter of the dimension, some living world dimensions would be more dead or not dead at all.
            // -> rotten biomes in living dimension ?? Like the corpse in isaac LMFAO. Like dead bone, dead flesh and bone, dead flesh, pus/dead ocean...
            // Lolitadimension ?? ? ? yeah and uh idk a lolita biome and a super rare variant being a gothic lolita biome ??? idk wtf i'm on ngl
            // Add a portal that is inside lava oceans; in a structure (obsidian city ?), that needs to be turned on with maybe liquid obsidian or oil, and teleports to like hell, or an obsidian dimension made ouf of only obsidian shit ?.
            // Amnesia spell that makes u forget parts of the map lol
            // Make it so lakes that are big enough (megaLakes) have stuff similar to ocean in them. Like idk mermaids or other shite ? Since they're huge and are like mini oceans.
            // Make player die ! Amulet that when in inventory protects player from lava, and acid. And breathing ! And hp and food ! And the rest !!
            // Idea : affuter blades ? Maybe they can get rusty ? Multiple species of mushroom (move mold to 0 ? or its whole thing prolly better).
            // When multiple players, movePlayer them in random order. So no player gets a real advantage sorta ig.
            // Different fonts for different personalities ? Or tones of speaking ?
            // Unidirectional teleporters. Some abilities can temporarly open a unidirectional one both ways ?
            // Have living dimension plants flower in specific seasons (don't happen often). All flesh plants flower at the same time, and all bone plants flower at the same time, but these 2 flowering seasons are separate (bone and flesh don't flower at the same time).
            // sweat/salt glands structures in living dimension, that spawn more and more as salinity increases.
            // Params in the findBiome functions ? To make them serializable yes yes
            // Teratoma and Cysts structures in living dimension. Hair forest, eyes ? nails teeth. ADD SKIN ALSO !!! Blood coagulation when exposed to air ???
            // Living dimensions have hair color ??? Like the WHOLE dimension has black hair, or brown hair... idk
            // swarms of locusts that uhhhh go and uh. eat plants idk.
            // Have some plants be background plants, darker and closer to background color ? Since Stijn (love of my live fr) saw the dark shade trees as background ones for some reason !!! Could be a cool idea to implement a shade/layer system for plants ! to add more depth
            // Add fossil structures ??
            // Make it so seasons have a variation. In the same dimension, the season could be at +40 days somewhere, but -10 days somewhere else (like a noise that makes it lag)
            // Hair in living dimension become gray then white/transparent as they age before dying
            // Shave ice worms for wool lol
            // Lorax and lorax trees. Lorax dimension. With oncelers cutting them lmfao.
            // When visiting Candimension, it starts a decaying of it with mold ? Or when exiting, everything sweet starts decaying back ?
            // After being picked up in living dimension, flesh becomes deadFlesh after some time ? Can build out of it, does not rot ? Or maybe carnals can do smth in particular, keep it alive, idk.
            // Sometimes, SALIVA lakes spawn in living dimension, with TEETH growing (?) inside the lake. Or maybe they grow around it too idk (tile needed close)
            // Have players draw maps ???
            // When night and day are added, have different shit happening depending on dimensions. And each one has a unique period where it becomes uniquely pretty with a unique phenomenon ? Maybe some have 3-4 different periods instead of day/night

            // Biome shit
            // Sometimes Lava lakes in obsidian biomes, but rare -> player can still die if not careful
            // Ocean biome -> in some patches, have the normal cave system thing get added on top, so that there are kinds of small caves and shit in the ocean biome too (but only in some parts)
            // Bone marrow biome in living dimension ? With voronoi
            // Sequoia forest !!! Rare variant of conifer
            // Soap biome. And uhhh soap dimension ?? idk ??
            // Jungle with ferns. And a special rare variant called the Fern Jungle with Fern Trees (fougères arborescentes) and no other type of tree ?
            // A forest biome with a CACA D OIE color ??? With CACA D OIE trees ??? Like for real not caca d'oie but the shit i ate in vietnamese restaut color. I have trop la vision genre
            // Oasis biome in deserts ? like mushroom in MC idk ?
            // A biome that has the same colors as the drawing of bathtub mermaid by Mili cuz it's fucking awesome saucy baka
            // Cloud forest/Mossy forest !!
            // Guirelandes biome in changelier dimenison
            // Vellus hair biome ! That transitions from flesh to real hair forest

            // Entities ideas !
            // add kobolds. Add urchins in ocean biomes that can damage player (maybe) and eat the kelp. And add LITHOPEDIONS
            // Make it so fairies and other creatures have songs. Like maybe in a fairy village there's a village theme song that's procedurally generated. Idk. ANd they can teach u the song and u can sing it with instrument or voice idk.
            // Add winged waterSkipper : when the population in a lake is too high, or food is too scarse, some old enough waterSkippers can become winged, and fly around to lakes with none or few waterSkippers/lots of food. Migration patterns ? idk
            // add tribes of snowmen ! lmao
            // ADD SPIDERS !! That can put strings and you can get stuck into them ? Webs ? And you get eARTER ? ?
            // Civilisations of undead. That are not necessarly evil or eat the player (maybe multiple kinds of zombies ? civilisations of cannibalistic zombies that eat those whose brain deteriorates too much ? Like a second death ?)
            // Bat/Pterosaur like creatures that can dive in lake to catch fish (or just surface and they catch water skippers) like they glide and shit. But like they're big.
            // Special worms that pollinate obsidian plants in obsidian biomes
            // Vulture bees ??
            // Add rats with a tail ? Rat swarms ?
            // Jellyfish
            // TERMINTES ??? Making exploratory tubes and shit ?
            // Tunicates in oceans
            // Squirrels that climb trees and have a tail ?
            // flying fish ?
            // embrios in living dim
            // mermaids (i forgor) spawn only in normal ocean ??
            // add tamanoirs ?? tamanoir people ??
            // Ants that grow fungi ?????????????????????????????????????????

            // Plants ideas !
            // bone trees and shrubs... like ribs.
            // Orchidée like plants ?
            // Ephemerophytes
            // Roots for trees, that can grow out the soil under the plant and be exposed if there's a cave under them
            // Branching wax plants ?
            // Glycine
            // Douce-Amère/Bittersweet/Solanum Dulcamara (my beloved)                                                                                               ^  ^  ^
            // --> maybe for plants who change direction rotationally, make a list of forbidden orientations ? or like a "moves upwards" thing, so that it can go <- \ | / -> upwards but not downards idk. Could be cool for hair.
            // WIND TURBINE PLANTS LMAOOOOOOOOOOOOo
            // Have poppy and other plants growing in wheat fields. Like before.
            // Colored guirelandes in chandeliers dimension !!!
            // Shit dimension weeping willow called the WIPING WILLOW and it has toilet paper leaves LMFAOOOOOOOOOOOOOOOOOOOO i am a comedic genius
            // Cotton-grass in cold biomes
            // oyat on SAND ???
            // Wapato/Sagittaria
            // Mimosa
            // Poplar/Aspen
            // Lupin !!!
            // lily of the valleys
            // Frankinsence
            // Kapok tree (the cool amazon one)
            // Water Tupelo in Bayous
            // Wild onion and Bindweed in cold desert
            // Elms !
            // Yareta
            // Ghost Gum,
            // Colocynths (wild desert gourd)
            // Camel Thorn in desert
            // Panicum Turgidum in desert
            // Pachypodium mikea and Pachypodium namaquanum in desert
            // Giant Hogweed
            // Heart trees. Like their leaves their heart
            // Mongongo nuts in namibia inspired desert !!

            // Lore ideas shit !
            // Carnals and Skeletals in the living dimension are at war. However, due to being made of flesh, only carnals can reproduce. So they end up killing all skeletals.
            // However they need to be at war to live, so they periodically decide, when there's not enough skeletals alive, to put like half of the tribe in ACID,
            // Which turns them into skeletals, these skeletals migrate to the bone biome, and then the war can start again lol. Periodic even that can be witnessed by the player maybe ?
            // Supah powerful wizards can create dimensions. Maybe dimensions that are super weird and shit can be justified this was LOL
            // Star people who have left star structures such as : "star" "big star" "bigbigstar" "bi gbigbigbi g star". Like maybe nests and shite made out of starz.
            // Day and night cycle (that... doesn't exist yet lmfao) due to huge influx of light from another dimension. Like in all points of the dimension photons just happen to be transferred during the day, but it stops during the nigh
            // Same reason for the seasons(?) and shit, but over a long period of time
            // In living dimension, bone plants are acutally bone tumors ? And flesh plants parasitic ?? idk
            // Salt worms are chemotrophic and take energy from the salt ! Stfu istg it makes sense
            // Icealt worms are sterile. Because they're a hybrid. Wow this is insane lore fr fr
            // Gingerbread Men make clothes with frosting and uh idk liquids they get from ??? from granulated sugar

            //
            // cool seeds !!!! DO NOT DELETE      yeah actually since world gen keeps on changing they're fucking useless LMFAO
            // 		
            // 527503228 : spawn inside a giant obsidian biome !
            // 1115706211 : very cool spawn, with all the 7 current biomes types near and visitable and amazing looking caves (hahaha 7 different biomes... i'm old)
            // 947024425 : the biggest fucking obsidian biome i've ever seen. Not near the spawn, go FULL RIGHT, at around 130-140 chunks far right. What the actual fuck it's so big (that's what she said)
            // 2483676441 : what the ACTUAL fuck this obsidian biome is like 4 screens high ???????? holy fuck. Forest at the bottom.
            // 3496528327 : deep cold biome spawn
            // 3253271960 : another deep cold biome spawn
            // 1349831907 : enormous deep cold biome spawn
            // 3776667052 : yet again deep cold biome spawn
            // 1561562999 : onion san head... amazing
            // 1809684240 : go down, very very big water lake normally (don't forget to DELETE THE SAVE)
            // 2807443684 : the most FUCKING enormous OCEAN biome it is so fucking big... wtf
            // 3548078961 : giant fish in oceaon omggggg also banger terrain like wtf
            // 3452270044 : chill start frost inside ocean

            GameManager gameManager = new GameManager();
            timer1.Tag = gameManager;
            timeAtLauch = DateTime.Now;
        }
        private void timer1_Tick(object sender, EventArgs e)
        {
            GameManager gameManager = (GameManager)timer1.Tag;
            gameManager.runGameManager(gamePictureBox, overlayPictureBox);
        }
        private void KeyIsDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left) { arrowKeysState[0] = true; }
            if (e.KeyCode == Keys.Right) { arrowKeysState[1] = true; }
            if (e.KeyCode == Keys.Down) { arrowKeysState[2] = true; }
            if (e.KeyCode == Keys.Up) { arrowKeysState[3] = true; }
            if (e.KeyCode == Keys.X) { digPress = true; }
            if (e.KeyCode == Keys.Z) { placePress[0] = true; }
            if (e.KeyCode == Keys.W) { placePress[1] = true; }
            if (e.KeyCode == Keys.S) { zoomPress[0] = true; }
            if (e.KeyCode == Keys.D) { zoomPress[1] = true; }
            if (e.KeyCode == Keys.C) { inventoryChangePress[0] = true; }
            if (e.KeyCode == Keys.V) { inventoryChangePress[1] = true; }
            if (e.KeyCode == Keys.P) { pausePress = !pausePress; }
            if (e.KeyCode == Keys.F) { fastForward = true; }
            if (e.KeyCode == Keys.Space) { jumpPress = true; }
            if (e.KeyCode == Keys.K && !dimensionChangePress) { craftPress = true; }
            if (e.KeyCode == Keys.M) { debugMode = !debugMode; }
            if (e.KeyCode == Keys.L && !craftPress) { dimensionChangePress = true; }
            if (e.KeyCode == Keys.O) { specificDebugTestPress = !specificDebugTestPress; }
            if (e.KeyCode == Keys.I) { specificDebugTestPress2 = !specificDebugTestPress2; }
            if (e.KeyCode == Keys.U) { specificDebugTestPress3 = !specificDebugTestPress3; }
            if (e.KeyCode == Keys.T) { talkPress = true; }
            if (e.KeyCode == Keys.Enter) { enterPress = true; }
            if (e.KeyCode == Keys.Back) { backPress = true; }
            if (e.KeyCode == Keys.Escape) { escapePress = true; }
            if ((Control.ModifierKeys & Keys.Shift) != 0) { shiftPress = true; }
        }
        private void KeyIsUp(object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Left) { arrowKeysState[0] = false; }
            if (e.KeyCode == Keys.Right) { arrowKeysState[1] = false; }
            if (e.KeyCode == Keys.Down) { arrowKeysState[2] = false; }
            if (e.KeyCode == Keys.Up) { arrowKeysState[3] = false; }
            if (e.KeyCode == Keys.X) { digPress = false; }
            if (e.KeyCode == Keys.Z) { placePress[0] = false; }
            if (e.KeyCode == Keys.W) { placePress[1] = false; }
            if (e.KeyCode == Keys.S) { zoomPress[0] = false; }
            if (e.KeyCode == Keys.D) { zoomPress[1] = false; }
            if (e.KeyCode == Keys.C) { inventoryChangePress[0] = false; }
            if (e.KeyCode == Keys.V) { inventoryChangePress[1] = false; }
            if (e.KeyCode == Keys.P) { }
            if (e.KeyCode == Keys.F) { fastForward = false; }
            if (e.KeyCode == Keys.Space) { jumpPress = false; }
            if (e.KeyCode == Keys.K) { }
            if (e.KeyCode == Keys.M) { }
            if (e.KeyCode == Keys.L) { }
            if (e.KeyCode == Keys.O) { }
            if ((Control.ModifierKeys & Keys.Shift) == 0) { shiftPress = false; }
        }
        private void gamePictureBox_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { leftMouseClick = true; }
            if (e.Button == MouseButtons.Right) { rightMouseClick = true; }
        }
        private void overlayPictureBox_MouseDown(object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left) { leftMouseClick = true; }
            if (e.Button == MouseButtons.Right) { rightMouseClick = true; }
        }
        private void Form1_FormClosing(object sender, FormClosingEventArgs e)
        {
            GameManager gameManager = (GameManager)timer1.Tag;
            if (gameManager.currentGame is null) { return; }

            foreach (Screens.Screen screen in gameManager.currentGame.loadedScreens.Values)
            {
                screen.putEntitiesAndPlantsInChunks();
                saveAllChunks(screen);
            }
        }
        public static void makeBiomeDiagram((int, int) dimensionType, (int, int) variablesToTest, int[] fixedValues, string name)
        {
            Dictionary<int, string> dicto = new Dictionary<int, string>
            {
                { 0, "temperature" },
                { 1, "humidity" },
                { 2, "acidity" },
                { 3, "toxicity" },
                { 4, "salinity" },
                { 5, "illumination" },
                { 6, "oceanness" }
            };
            List<int> fixedValuesIdx = new List<int>();

            int[] values = new int[9];
            values[7] = 0;
            values[8] = 0;
            values[variablesToTest.Item1] = -1;
            values[variablesToTest.Item2] = -1;

            int idx = 0;
            for (int i = 0; i < 5; i++)
            {
                if (variablesToTest.Item1 == idx) { idx++; }
                if (variablesToTest.Item2 == idx) { idx++; }
                values[idx] = fixedValues[i];
                fixedValuesIdx.Add(idx);
                idx++;
            }

            Bitmap bitmap = new Bitmap(256, 256);
            Color colorToPut;
            for (int i = -64; i < 192; i++)
            {
                values[variablesToTest.Item1] = i*8;
                for (int j = -64; j < 192; j++)
                {
                    values[variablesToTest.Item2] = j*8;
                    (BiomeTraits traits, int percentage)[] biomeArray = findBiome(dimensionType, values);
                    //(int temp, int humi, int acid, int toxi) tileValues = makeTileBiomeValueArray(values, i, j);
                    if (biomeArray[0].traits.name == "Error" && ((i/4)+(j/4))%2 == 1){ bitmap.SetPixel(i, 255 - j, Color.Black); continue; }
                    int[] colorArray = findBiomeColor(biomeArray);
                    colorToPut = Color.FromArgb(ColorClamp(colorArray[0]), ColorClamp(colorArray[1]), ColorClamp(colorArray[2]));
                    bitmap.SetPixel(i + 64, 191 - j, colorToPut);
                }
            }

            for (int i = 0; i < 128; i+=2)
            {
                values[variablesToTest.Item1] = i * 8;
                for (int j = 0; j < 128; j+=2)
                {
                    if (!(Abs(i - 64) == 64 || Abs(j - 64) == 64)) { continue; }
                    bitmap.SetPixel(i + 64, 191 - j, Color.Black);
                    bitmap.SetPixel(191 - j, i + 64, Color.Black);
                }
            }

            bitmap.Save($"{currentDirectory}\\BiomeDiagrams\\biomeDiagram   -{name}-   {dicto[fixedValuesIdx[0]]}={fixedValues[0]}, {dicto[fixedValuesIdx[1]]}={fixedValues[1]}, {dicto[fixedValuesIdx[2]]}={fixedValues[2]}, {dicto[fixedValuesIdx[3]]}={fixedValues[3]}, {dicto[fixedValuesIdx[4]]}={fixedValues[4]}, .png");
        }
        public static void makeSTATS(Screens.Screen screen, int chunksToSample)
        {
            Dictionary<string, float> biomePercentageStats = new Dictionary<string, float>();
            for (int i = 0; i < chunksToSample; i++)
            {
                Chunk chunk = new Chunk(screen, (rand.Next(-1000000, 1000000), rand.Next(-1000000, 1000000)), true);

                addOrIncrementDict(biomePercentageStats, (chunk.bottomLeftTileBiomeForStatsOnly[0].traits.name, 1));
            }

            foreach (string key in biomePercentageStats.Keys.ToList()) { biomePercentageStats[key] = biomePercentageStats[key] * 100 / chunksToSample; }

            List<(string biome, float percentage)> percentageList = new List<(string biome, float percentage)>();
            foreach (string key in biomePercentageStats.Keys) { percentageList.Add((key, biomePercentageStats[key])); }
            SortByItem2(percentageList);

            biomePercentageStats = new Dictionary<string, float>();
            foreach ((string biome, float percentage) tuple in percentageList) { biomePercentageStats[tuple.biome] = tuple.percentage; }

            int a = 3;
        }
        public static void makeBiomeMap(Screens.Screen screen, int chunkRadius)
        {
            Bitmap biomeBitmap = new Bitmap(chunkRadius * 2 + 1, chunkRadius * 2 + 1);
            for (int i = -chunkRadius; i <= chunkRadius; i++)
            {
                for (int j = -chunkRadius; j <= chunkRadius; j++)
                {
                    (Color main, Color? second, int pattern) displayColor = new Chunk(screen, (i, j), true).bottomLeftTileBiomeForStatsOnly[0].traits.displayColor;
                    if (displayColor.second is null) { biomeBitmap.SetPixel(i + chunkRadius, j + chunkRadius, displayColor.main); }
                    else
                    {
                        int score;
                        if (displayColor.pattern == 1) { score = PosMod(i, 2); }
                        else if (displayColor.pattern == 2) { score = PosMod(j, 2); }
                        else if (displayColor.pattern == 3) { score = PosMod((i / 2) % 2 + j, 3); }
                        else if (displayColor.pattern == 4) { score = PosMod(i + (j / 2) % 2, 3); }
                        else { score = PosMod(i + j, 2); }

                        if (score == 0) { biomeBitmap.SetPixel(i + chunkRadius, j + chunkRadius, displayColor.second.Value); }
                        else { biomeBitmap.SetPixel(i + chunkRadius, j + chunkRadius, displayColor.main); }
                    }
                }
            }

            biomeBitmap.RotateFlip(RotateFlipType.RotateNoneFlipY);
            Bitmap upscaledBiomeBitmap = new Bitmap(biomeBitmap.Width * 4, biomeBitmap.Height * 4);
            screen.pasteImage(upscaledBiomeBitmap, biomeBitmap, (0, 0), (0, 0), 4);
            upscaledBiomeBitmap.Save($"{currentDirectory}\\BiomeMaps\\BiomeMap of seed {screen.game.seed}.png");
        }
    }
    public class MathF
    {
        public static long cash((long x, long y, long z) pos, long seed)  // cash stands for chaos hash :D. Thank you soooo much bakkaa on stackoverflow
        {
            long h = seed + pos.x * 374761393 + pos.y * 668265263 + pos.z * 39079; // all constants are prime
            h = (h ^ (h >> 13)) * 1274126177;
            return Abs(h ^ (h >> 16));
        }
        public static long cash((int x, int y, int z) pos, long seed)  // cash stands for chaos hash :D. Thank you soooo much bakkaa on stackoverflow
        {
            long h = seed + pos.x * 374761393 + pos.y * 668265263 + pos.z * 39079; // all constants are prime
            h = (h ^ (h >> 13)) * 1274126177;
            return Abs(h ^ (h >> 16));
        }
        public static int cashInt((int x, int y, int z) pos, long seed)  // cash stands for chaos hash :D. Thank you soooo much bakkaa on stackoverflow
        {
            long h = seed + pos.x * 374761393 + pos.y * 668265263 + pos.z * 39079; // all constants are prime
            h = (h ^ (h >> 13)) * 1274126177;
            return Abs((int)(h ^ (h >> 16)));
        }
        public static long XorShift(long seed)      // Doesn't work...
        {
            ulong seedo = (ulong)seed;
            seedo ^= (seedo << 21);
            seedo ^= (seedo >> 35);
            seedo ^= (seedo << 4);
            return (long)seedo;
        }
        public static long LCGxy(((long x, long y) pos, long layer) pos, long seed)
        {
            return cash((pos.pos.x, pos.pos.y, pos.layer), seed);
        }
        public static long LCGxy(((int x, int y) pos, int layer) pos, long seed)
        {
            return cash((pos.pos.x, pos.pos.y, pos.layer), seed);

            // This thing here is to test random number generators
            /*
            Dictionary<long, long> numbersPassed = new Dictionary<long, long>();
            long current = 0;
            long i = 0;
            int rep = 0;
            while (true)
            {
                current = cash((i, pos.pos.y, pos.layer), seed);
                if (numbersPassed.ContainsKey(current) || rep > 1280)
                {
                    Dictionary<int, int> dicto = new Dictionary<int, int>();
                    for (int j = 0; j < 256; j++) { dicto[j] = 0; }
                    foreach (int num in numbersPassed.Values) { dicto[num]++; }
                    dicto = dicto;
                    int a = 0;
                }
                numbersPassed[current] = current % 256;
                i++;
                rep++;
            }
            */
        }
        public static long LCGxPos(long seed) // WARNING the 1073741824 is not 2^32 but it's 2^30 cause... lol
        {
            return Abs((758267 * seed + 281641) % 4294967291);
        }
        public static long LCGxNeg(long seed)
        {
            return Abs((337651 * seed + 502553) % 4294967291);
        }
        public static long LCGyPos(long seed)
        {
            return Abs((834959 * seed + 545437) % 4294967291);
        }
        public static long LCGyNeg(long seed)
        {
            return Abs((921677 * seed + 766177) % 4294967291);
        }
        public static long LCGz(long seed)
        {
            return Abs((152953 * seed + 845003) % 4294967291);
        }
        public static int LCGint1(int seed)
        {
            return Abs((91 * seed + 6763) % 999983); // VERY SMALL HAVE TO REDO IT
        }
        public static int LCGint2(int seed)
        {
            return Abs((126161 * seed + 8837) % 998947); // For some reason it DOES NOT WORK ??? The RANDOM is NOT wroking
        }

        public static void Sort(List<(int, int)> listo, bool sortByFirstInt)
        {
            if (sortByFirstInt)
            {
                int idx = 0;
                while (idx < listo.Count - 1)
                {
                    if (listo[idx + 1].Item1 > listo[idx].Item1 || (listo[idx + 1].Item1 == listo[idx].Item1 && listo[idx + 1].Item2 > listo[idx].Item2))
                    {
                        listo.Insert(idx, listo[idx + 1]);
                        listo.RemoveAt(idx + 2);
                        idx -= 2;
                    }
                    idx += 1;
                }
            }
            else
            {
                int idx = 0;
                while (idx < listo.Count - 1)
                {
                    if (listo[idx + 1].Item2 > listo[idx].Item2 || (listo[idx + 1].Item2 == listo[idx].Item2 && listo[idx + 1].Item1 > listo[idx].Item1))
                    {
                        listo.Insert(idx, listo[idx + 1]);
                        listo.RemoveAt(idx + 2);
                        idx -= 2;
                    }
                    idx = Max(0, idx + 1);
                }
            }
        }

        public static void SortByItem2(List<((int biome, int subBiome), int)> listo)
        {
            int idx = 0;
            while (idx < listo.Count - 1)
            {
                if (listo[idx + 1].Item2 > listo[idx].Item2 || (listo[idx + 1].Item2 == listo[idx].Item2 && listo[idx + 1].Item1.biome > listo[idx].Item1.biome))
                {
                    listo.Insert(idx, listo[idx + 1]);
                    listo.RemoveAt(idx + 2);
                    idx -= 2;
                }
                idx = Max(0, idx + 1);
            }
        }
        public static List<(T, float)> SortByItem2<T>(List<(T, float)> listo)
        {
            int idx = 0;
            while (idx < listo.Count - 1)
            {
                if (listo[idx + 1].Item2 > listo[idx].Item2)
                {
                    listo.Insert(idx, listo[idx + 1]);
                    listo.RemoveAt(idx + 2);
                    idx -= 2;
                }
                idx = Max(0, idx + 1);
            }
            return listo;
        }

        public static void SortTerrainFeatureTraitsListByPriority(List<TerrainFeaturesTraits> listo)
        {
            if (listo.Count <= 1) { return; }
            int idx = 0;
            while (idx < listo.Count - 1)
            {
                if (listo[idx + 1].priority > listo[idx].priority)
                {
                    listo.Insert(idx, listo[idx + 1]);
                    listo.RemoveAt(idx + 2);
                    idx -= 2;
                }
                idx = Max(0, idx + 1);
            }
        }

        public static Plant[] MergeSortByPlantRenderingPriority(Plant[] plantArray)
        {
            if (plantArray.Length <= 1) { return plantArray; }
            int separationIdx = (int)(plantArray.Length * 0.5f);
            Plant[] leftArray = new Plant[separationIdx];
            Plant[] rightArray = new Plant[plantArray.Length - separationIdx];
            for (int i = 0; i < separationIdx; i++) { leftArray[i] = plantArray[i]; }
            int x = 0;
            for (int i = separationIdx; i < plantArray.Length; i++) { rightArray[x] = plantArray[i]; x++; }
            leftArray = MergeSortByPlantRenderingPriority(leftArray);
            rightArray = MergeSortByPlantRenderingPriority(rightArray);
            return MergeSortByPlantRenderingPriorityMergeArrays(leftArray, rightArray);
        }

        public static Plant[] MergeSortByPlantRenderingPriorityMergeArrays(Plant[] leftArray, Plant[] rightArray)
        {
            Plant[] mergedArray = new Plant[leftArray.Length + rightArray.Length];
            int leftIdx = 0;
            int rightIdx = 0;
            int mergedIdx = 0;
            while (leftIdx < leftArray.Length && rightIdx < rightArray.Length)
            {
                if (leftArray[leftIdx].traits.renderingPriority <= rightArray[rightIdx].traits.renderingPriority) { mergedArray[mergedIdx] = leftArray[leftIdx]; leftIdx++; }
                else { mergedArray[mergedIdx] = rightArray[rightIdx]; rightIdx++; }
                mergedIdx++;
            }
            while (leftIdx < leftArray.Length) { mergedArray[mergedIdx] = leftArray[leftIdx]; leftIdx++; mergedIdx++; }
            while (rightIdx < rightArray.Length) { mergedArray[mergedIdx] = rightArray[rightIdx]; rightIdx++; mergedIdx++; }
            return mergedArray;
        }

        // In the future there MIGHT be bugs if a TFT in in a biome but that TFT doesn't have the biome in its biomeDependantTiles
        public static (BiomeTraits traits, int percentage)[] returnBiomeIndexCopySortedByBiomeWithBiomesNotInTFTremoved((BiomeTraits traits, int percentage)[] arrayo, Dictionary<(int type, int subType), (int type, int subType)> biomeDependantTiles)
        {
            List<(BiomeTraits traits, int percentage)> listo = arrayo.ToList();
            for (int i = listo.Count - 1; i >= 0; i--)
            {
                if (!biomeDependantTiles.ContainsKey(listo[i].traits.type)) { listo.RemoveAt(i); }
            }

            int idx = 0;
            while (idx < listo.Count - 1)
            {
                if (listo[idx + 1].traits.type.type < listo[idx].traits.type.type || (listo[idx + 1].traits.type.type == listo[idx].traits.type.type && listo[idx + 1].traits.type.subType < listo[idx].traits.type.subType))
                {
                    listo.Insert(idx, listo[idx + 1]);
                    listo.RemoveAt(idx + 2);
                    idx -= 2;
                }
                idx = Max(0, idx + 1);
            }

            return listo.ToArray();
        }

        public static T getItemByValueNeeded<T>((T baseValue, (int valueNeeded, T returnValue)[] array) bigTuple, int valueToTest)    // The array has tuples sorted by valueNeeded, ascending !!!
        {
            T returnValue = bigTuple.baseValue;
            foreach ((int valueNeeded, T returnValue) tupelo in bigTuple.array)
            {
                if (valueToTest < tupelo.valueNeeded) { return returnValue; }
                returnValue = tupelo.returnValue;
            }
            return returnValue;
        }


        // Will throw an error when the collection is empty
        public static T getRandomItem<T>(List<T> collection) { return collection[rand.Next(collection.Count)]; }
        public static T getRandomItem<T>(T[] collection) { return collection[rand.Next(collection.Length)]; }
        public static T getRandomItem<T>(HashSet<T> collection) { return collection.ToArray()[rand.Next(collection.Count)]; }
        public static T getRandomKey<T, V>(Dictionary<T, V> collection) { return collection.Keys.ToArray()[rand.Next(collection.Count)]; }
        public static V getRandomValue<T, V>(Dictionary<T, V> collection) { return collection.Values.ToArray()[rand.Next(collection.Count)]; }
        public static void insertIntoListSorted<T>(List<(T t, int cost)> l, (T t, int cost) e, bool priorityToSmallerValues = true)
        {
            for (int i = 0; i < l.Count; i++) { if (priorityToSmallerValues ? (e.cost < l[i].cost) : (e.cost > l[i].cost)) { l.Insert(i, e); return; } }
            l.Add(e);
        }



        public static double Max(double a, double b)
        {
            if (a > b) { return a; }
            return b;
        }
        public static float Max(float a, float b)
        {
            if (a > b) { return a; }
            return b;
        }
        public static int Max(int a, int b)
        {
            if (a > b) { return a; }
            return b;
        }
        public static int Max(params int[] values)
        {
            int maxi = values[0];
            foreach (int value in values) { if (value > maxi) { maxi = value; } }
            return maxi;
        }
        public static byte Max(byte a, byte b)
        {
            if (a > b) { return a; }
            return b;
        }
        public static float Min(float a, float b)
        {
            if (a < b) { return a; }
            return b;
        }
        public static int Min(int a, int b)
        {
            if (a < b) { return a; }
            return b;
        }
        public static int Min(params int[] values)
        {
            int mini = values[0];
            foreach (int value in values) { if (value < mini) { mini = value; } }
            return mini;
        }
        public static byte Min(byte a, byte b)
        {
            if (a < b) { return a; }
            return b;
        }
        public static int MaxAbs(int a, int b)
        {
            if (Abs(a) > Abs(b)) { return a; }
            return b;
        }
        public static float MaxAbs(float a, float b)
        {
            if (Abs(a) > Abs(b)) { return a; }
            return b;
        }
        public static double Clamp(double min, double value, double max)
        {
            if (value > max) { return max; }
            if (value < min) { return min; }
            return value;
        }
        public static float Clamp(float min, float value, float max)
        {
            if (value > max) { return max; }
            if (value < min) { return min; }
            return value;
        }
        public static int Clamp(int min, int value, int max)
        {
            if (value > max) { return max; }
            if (value < min) { return min; }
            return value;
        }
        public static int ColorClamp(float value)
        {
            if (value > 255) { return 255; }
            if (value < 0) { return 0; }
            return (int)value;
        }
        public static int ColorClamp(int value)
        {
            if (value > 255) { return 255; }
            if (value < 0) { return 0; }
            return value;
        }
        public static (int r, int g, int b) ColorClamp(int r, int g, int b)
        {
            return (r < 0 ? 0 : (r > 255 ? 255 : r), g < 0 ? 0 : (g > 255 ? 255 : g), b < 0 ? 0 : (b > 255 ? 255 : b));
        }
        public static (int r, int g, int b) ColorClamp((int r, int g, int b) tup)
        {
            return (tup.r < 0 ? 0 : (tup.r > 255 ? 255 : tup.r), tup.g < 0 ? 0 : (tup.g > 255 ? 255 : tup.g), tup.b < 0 ? 0 : (tup.b > 255 ? 255 : tup.b));
        }
        public static int AbsFloor(int value, int modulo)
        {
            int sign = Sign(value);
            value = Abs(value);
            return sign * (value - (((value % modulo) + modulo) % modulo));
        }
        public static int Floor(int value, int modulo)
        {
            return value - (((value % modulo) + modulo) % modulo);
        }
        public static float Floor(float value, float modulo)
        {
            return value - (((value % modulo) + modulo) % modulo);
        }
        public static long Floor(long value, long modulo)
        {
            return value - (((value % modulo) + modulo) % modulo);
        }
        public static int RoundUp(int value, int modulo)
        {
            if (value % modulo == 0) { return value; }
            return Floor(value, modulo) + modulo;
        }
        public static float RoundUp(float value, float modulo)
        {
            if (value % modulo == 0) { return value; }
            return Floor(value, modulo) + modulo;
        }
        public static long RoundUp(long value, long modulo)
        {
            if (value % modulo == 0) { return value; }
            return Floor(value, modulo) + modulo;
        }
        public static int PosDiv(int pos, int mod)  // Like ChunkIdx but with a choosable modulo
        {
            return Floor(pos, mod) / mod;
        }
        public static (int x, int y) ChunkIdx(int pixelPosX, int pixelPosY)
        {
            int chunkPosX = Floor(pixelPosX, 32) / 32;
            int chunkPosY = Floor(pixelPosY, 32) / 32;
            return (chunkPosX, chunkPosY);
        }
        public static (int x, int y) ChunkIdx((int x, int y) pos)
        {
            int chunkPosX = Floor(pos.x, 32) / 32;
            int chunkPosY = Floor(pos.y, 32) / 32;
            return (chunkPosX, chunkPosY);
        }
        public static int ChunkIdx(int pos)
        {
            return Floor(pos, 32) / 32;
        }
        public static (int x, int y) MegaChunkIdxFromChunkPos((int x, int y) pos)
        {
            int chunkPosX = Floor(pos.x, 16) / 16;
            int chunkPosY = Floor(pos.y, 16) / 16;
            return (chunkPosX, chunkPosY);
        }
        public static (int x, int y) MegaChunkIdxFromPixelPos((int x, int y) pos)
        {
            int chunkPosX = Floor(pos.x, 512) / 512;
            int chunkPosY = Floor(pos.y, 512) / 512;
            return (chunkPosX, chunkPosY);
        }
        public static int Sign(int a)
        {
            if (a >= 0) { return 1; }
            return -1;
        }
        public static int Sign(float a)
        {
            if (a >= 0) { return 1; }
            return -1;
        }
        public static int Sign(double a)
        {
            if (a >= 0) { return 1; }
            return -1;
        }
        public static int SignZero(int a)
        {
            if (a == 0) { return 0; }
            if (a > 0) { return 1; }
            return -1;
        }
        public static int SignZero(float a)
        {
            if (a == 0) { return 0; }
            if (a > 0) { return 1; }
            return -1;
        }
        public static double Abs(double a)
        {
            if (a >= 0) { return a; }
            return -a;
        }
        public static float Abs(float a)
        {
            if (a >= 0) { return a; }
            return -a;
        }
        public static int Abs(int a)
        {
            if (a >= 0) { return a; }
            return -a;
        }
        public static long Abs(long a)
        {
            if (a >= 0) { return a; }
            return -a;
        }

        //star see saw is the function used to make the*... circular blades
        public static int sawBladeSeesaw(int n, int mod)
        {
            n = ((n % mod) + n) % mod; // additional "+ n" that has falsifies the seesaw (frequency*2) but we'll leave it for sawblades for now lol
            int n2 = n % (mod / 2);
            if (n == n2) { return n; }
            return n - n2;
        }
        public static int PosModSeesaw(int n, int mod)
        {
            n = PosMod(n, mod);
            n %= mod;
            int n2 = n % (mod / 2);
            if (n == n2) { return n; }
            return n - n2 * 2;
        }
        public static int Seesaw(int n, int mod)
        {
            n %= mod;
            int n2 = n % (mod / 2);
            if (n == n2) { return n; }
            return n - n2*2;
        }
        public static float Seesaw(float n, float mod)
        {
            n %= mod;
            float n2 = n % (mod*0.5f);
            if (n == n2) { return n; }
            return n - n2 * 2;
        }
        public static float sawBladeSeesaw(float n, float mod)
        {
            n = ((n % mod) + n) % mod; // additional "+ n" that has falsifies the seesaw (frequency*2) but we'll leave it for sawblades for now lol
            float n2 = n % (mod / 2);
            if (n == n2) { return n; }
            return n - n2*2;
        }
        public static float Obseesaw(float n, float mod)
        {
            n = ((n % mod) + n) % mod;
            float n2 = n % (mod / 2);
            if (n * 3 > mod && n * 3 < mod * 2) { return mod * 0.33f; }
            if (n == n2) { return n; }
            return n - n2 * 2;
        }
        public static float Sin(float n, float period)
        {
            n = sawBladeSeesaw(n, period);
            return (n * n) / (period * period * 0.25f);
        }
        public static float Obs(float n, float period)
        {
            n = Obseesaw(n, period);
            return (n * n) / (period * period * 0.25f);
        }
        public static (int x, int y) PosMod((int x, int y) poso, int mod = 32)
        {
            int posX = poso.x % mod;
            int posY = poso.y % mod;
            if (posX < 0) { posX += mod; }
            if (posY < 0) { posY += mod; }
            return (posX, posY);
        }
        public static int PosMod(int poso, int modulo = 32)
        {
            int pos = poso % modulo;
            if (pos < 0) { return pos + modulo; }
            return pos;
        }
        public static float PosMod(float poso, float modulo = 32)
        {
            float pos = poso % modulo;
            if (pos < 0) { return pos + modulo; }
            return pos;
        }
        public static int getBound(HashSet<(int x, int y)> listo, bool testY, bool testMax)
        {
            if (listo.Count == 0) { return 0; }
            int result;
            if (testY)
            {
                result = getRandomItem(listo).y;
                foreach ((int x, int y) pos in listo)
                {
                    if ((testMax && pos.y > result) || (!testMax && pos.y < result)) { result = pos.y; }
                }
            }
            else
            {
                result = getRandomItem(listo).x;
                foreach ((int x, int y) pos in listo)
                {
                    if ((testMax && pos.x > result) || (!testMax && pos.x < result)) { result = pos.x; }
                }
            }
            return result;
        }
        public static int manhattanDistance((int x, int y) pos1, (int x, int y) pos2)
        {
            return Abs(pos1.x - pos2.x) + Abs(pos1.y - pos2.y);
        }
        public static float ChebyshevDistance((int x, int y) pos1, (int x, int y) pos2)
        {
            return Max(Abs(pos1.x - pos2.x), Abs(pos1.y - pos2.y));
        }
        public static float Distance((int x, int y) pos1, (int x, int y) pos2)
        {
            int x = (pos1.x - pos2.x);
            int y = (pos1.y - pos2.y);
            return (float)Math.Sqrt(x * x + y * y);
        }
        public static float Distance((int x, int y) pos1, (int x, int y) pos2, (float x, float y) ponderation)
        {
            int x = (pos1.x - pos2.x);
            int y = (pos1.y - pos2.y);
            return (float)Math.Sqrt(x * x * ponderation.x + y * y * ponderation.y);
        }
        public static float DistanceNotSqrted((int x, int y) pos1, (int x, int y) pos2)
        {
            int x = (pos1.x - pos2.x);
            int y = (pos1.y - pos2.y);
            return x * x + y * y;
        }
        public static float DistanceNotSqrted((int x, int y) pos1, (int x, int y) pos2, (float x, float y) ponderation)
        {
            int x = (pos1.x - pos2.x);
            int y = (pos1.y - pos2.y);
            return x * x * ponderation.x + y * y * ponderation.y;
        }

        // Coordinate manipulation stuff
        public static (int x, int y) spiralProgression((int x, int y) pos, int rotation = 0, int flipNum = 0)  // From a pos tuple, returns the next one in a clockwise spiral progression centered on (0, 0)
        {
            flip(pos, flipNum);
            rotate(pos, rotation);
            if (pos.y > Abs(pos.x)) { pos = (pos.x + 1, pos.y); }
            else if (pos.x <= 0 && Abs(pos.x) >= Abs(pos.y)) { pos = (pos.x, pos.y + 1); }
            else if (pos.y < 0 && Abs(pos.y) >= Abs(pos.x)) { pos = (pos.x - 1, pos.y); }
            else { pos = (pos.x, pos.y - 1); }
            rotate(pos, -rotation);
            flip(pos, flipNum);
            return pos;
        }
        public static (int x, int y) rotate((int x, int y) pos, int rotation) // 0 : nothing, +1 -> + 90‹ (so -1/3, -2/2, -3,1 do the same)
        {
            rotation = PosMod(rotation, 4);
            return ((rotation % 2 == 0 ? pos.x : pos.y) * (rotation >= 2 ? -1 : 1), (rotation % 2 == 0 ? pos.y : pos.x) * (rotation == 1 || rotation == 2 ? -1 : 1));
        }
        public static (int x, int y) rotate8((int x, int y) pos, int rotation) // 0 : nothing, +1 -> + 45‹ (so -1/7, -2/6, -3,5 do the same)
        {
            rotation = PosMod(rotation, 8);
            if (rotation > 1) { pos = rotate(pos, rotation / 2); }  // Do a rotate4 to rotate by the 90
            if (rotation % 2 == 1) { pos = (pos.x + pos.y, pos.y - pos.x); }    // Do the remaining rotate by 45 (not scaled correctly but octogonal)
            return pos;
        }
        public static (int x, int y) flip((int x, int y) pos, int flip) // 0 : nothing, 1 : vertical, 2 : horizontal, 3 : both
        {
            return (pos.x * (flip >= 2 ? -1 : 1), pos.y * (flip % 2 == 1 ? -1 : 1));
        }


        // functions to randomize shit
        public static List<T> shuffleList<T>(List<T> listo)
        {
            int posToSwitch;
            for (int i = listo.Count-1; i >= 0; i--)
            {
                posToSwitch = rand.Next(i+1);
                var elementHeld = listo[i];
                listo[i] = listo[posToSwitch];
                listo[posToSwitch] = elementHeld;
            }
            for (int i = listo.Count - 1; i >= 0; i--)
            {
                posToSwitch = rand.Next(i + 1);
                var elementHeld = listo[i];
                listo[i] = listo[posToSwitch];
                listo[posToSwitch] = elementHeld;
            } // do it twice because yes ! So element can be at its original position maybe ?
            return listo;
        }
        public static Dictionary<T, List<K>> addToDictOfLists<T, K>(Dictionary<T, List<K>> dicto, (T key, K value) tupel)
        {
            if ( dicto.ContainsKey(tupel.key)) { dicto[tupel.key].Add(tupel.value); }
            else { dicto[tupel.key] = new List<K> { tupel.value }; }

            return dicto;
        }
        public static Dictionary<T, HashSet<K>> addToDictOfHashSets<T, K>(Dictionary<T, HashSet<K>> dicto, (T key, K value) tupel)
        {
            if (dicto.ContainsKey(tupel.key)) { dicto[tupel.key].Add(tupel.value); }
            else { dicto[tupel.key] = new HashSet<K> { tupel.value }; }

            return dicto;
        }
        public static Dictionary<T, int> addOrIncrementDict<T>(Dictionary<T, int> dicto, (T key, int value) tupel)
        {
            if ( dicto.ContainsKey(tupel.key)) { dicto[tupel.key] += tupel.value; }
            else { dicto[tupel.key] = tupel.value; }

            return dicto;
        }
        public static Dictionary<T, float> addOrIncrementDict<T>(Dictionary<T, float> dicto, (T key, float value) tupel)
        {
            if ( dicto.ContainsKey(tupel.key)) { dicto[tupel.key] += tupel.value; }
            else { dicto[tupel.key] = tupel.value; }

            return dicto;
        }
        public static T findMaxInDict<T>(Dictionary<T, float> dicto)
        {
            float maxValue = -1;
            T keyToReturn = dicto.Keys.First();
            foreach (T key in dicto.Keys) { if (dicto[key] > maxValue) { maxValue = dicto[key]; keyToReturn = key; } }
            return keyToReturn;
        }
        public static T findMaxInDict<T>(Dictionary<T, int> dicto)
        {
            int maxValue = -1;
            T keyToReturn = dicto.Keys.First();
            foreach (T key in dicto.Keys) { if (dicto[key] > maxValue) { maxValue = dicto[key]; keyToReturn = key; } }
            return keyToReturn;
        }
    }
}