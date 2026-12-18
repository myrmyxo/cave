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
    public class Traits
    {
        public class BaseTraits
        {
            public string name = "Undefined";
            public (int type, int subType) type;
            public int megaType = -1;
        }
        public class ColorRange
        {
            public int a;
            public (int v, int h, int s) r;
            public (int v, int h, int s) g;
            public (int v, int h, int s) b;
            public ColorRange((int v, int h, int s) red, (int v, int h, int s) green, (int v, int h, int s) blue) { a = 255; r = red; g = green; b = blue; }
            public ColorRange(int trans, (int v, int h, int s) red, (int v, int h, int s) green, (int v, int h, int s) blue) { a = trans; r = red; g = green; b = blue; }
            public Color getBaseColor() { return Color.FromArgb(r.v, g.v, b.v); }
            public Color getLightColor() { return Color.FromArgb(255, (int)((r.v + 255) * 0.5f), (int)((g.v + 255) * 0.5f), (int)((b.v + 255) * 0.5f)); }
        }
        public static Dictionary<string, ColorRange> famousColorRanges = new Dictionary<string, ColorRange>
        {
            { "CerealStem", new ColorRange((205, 20, 20), (185, 20, 20), (80, -20, 20)) },
            { "CerealGrain", new ColorRange((165, 20, 20), (135, 20, 20), (60, -20, 20)) },
            { "Obsidian", new ColorRange((30, 0, 0), (30, 0, 0), (40, 0, 10)) },
            { "ObsidianPollen", new ColorRange((220, 0, 0), (220, 0, 0), (230, 0, 10)) },
            { "IceStem", new ColorRange((175, 10, 15), (175, 10, 15), (215, -10, 15)) },
            { "IcePetal", new ColorRange((195, 10, 10), (195, 10, 10), (235, -10, 10)) },
            { "IcePollen", new ColorRange((235, 10, 10), (230, 0, 10), (255, 0, 0)) },
            { "Fire", new ColorRange((200, 0, 10), (120, 0, 10), (40, 0, 10)) },
        };
        public static Color fireColor = famousColorRanges["Fire"].getLightColor();
        public class TileTraits : BaseTraits
        {
            public bool isAir;
            public bool isLiquid;
            public bool isSolid;
            public bool isSandy;

            public bool isLava;         // H for hot
            public bool isAcidic;
            public bool isTransformant; // Fairy liquid
            public bool isSlippery;

            public bool isClimbable;    // Ladders
            public bool isBurrowable;
            public bool isSterile;
            public bool ignoreTileFeatures;

            public int hardness;
            public int viscosity = 0;
            public (int propagationThreshold, int destructionThreshold)? flammability;
            public ((int type, int subType) type, float chance)? burnTransformation;
            public bool isFireChoking;

            public ColorRange colorRange;
            public float biomeColorBlend;
            public (int x, int y, int z)? isTextured;
            public bool isTransparent;
            public bool forceDrawLikeSolidTile;
            public TileTraits(string namee, ColorRange cR = null, bool Air = false, bool Liq = false, bool San = false, bool L = false, bool A = false, bool T = false,
                bool S = false, (int propagationThreshold, int destructionThreshold)? F = null, ((int type, int subType) type, float chance)? bT = null, bool? iFC = null,
                bool C = false, bool B = false, bool St = false, bool iTF = false, float bCB = 0.1f, (int x, int y, int z)? Tex = null, bool Tr = false, bool? fDLST = null)
            {
                megaType = 0;
                name = namee;

                isAir = Air;
                isLiquid = Liq;
                isSolid = !(isAir || isLiquid);
                isSandy = San;

                isLava = L;
                isAcidic = A;
                isTransformant = T;
                isSlippery = S;

                isClimbable = C;
                isBurrowable = B;
                isSterile = St;
                ignoreTileFeatures = iTF;

                flammability = F;
                burnTransformation = bT;
                isFireChoking = iFC ?? !isAir && !isLava && flammability is null;   // By default only Lava, Air, and tiles that are flammable are non fire choking, but can be forced (for ash for example)

                colorRange = cR;
                biomeColorBlend = bCB;
                isTextured = Tex;
                isTransparent = Tr || isLiquid || isAir;
                forceDrawLikeSolidTile = fDLST ?? false;
            }
            public void setType((int type, int subType) typeToSet) { type = typeToSet; }
        }

        public static Dictionary<(int type, int subType), TileTraits> tileTraitsDict;
        public static TileTraits getTileTraits((int type, int subType) tileType) { return tileTraitsDict.ContainsKey(tileType) ? tileTraitsDict[tileType] : tileTraitsDict[(0, 0)]; }
        public static void makeTileTraitsDict()
        {
            tileTraitsDict = new Dictionary<(int type, int subType), TileTraits>()
            {
                { (-9, 0), new TileTraits("Liquid Caramel Tile", bCB:0.1f,
                cR:new ColorRange(200, (100, 0, 0), (30, 0, 0), (15, 0, 0)),           Liq:true, fDLST:true                 ) },

                { (-8, 0), new TileTraits("Slime", bCB:0.1f,
                cR:new ColorRange(200, (145, 0, 0), (175, 0, 0), (115, 0, 0)),         Liq:true                             ) },

                { (-7, 0), new TileTraits("Acid", bCB:0.1f,
                cR:new ColorRange(200, (120, 0, 0), (180, 0, 0), (60, 0, 0)),          Liq:true, A:true                     ) },

                { (-6, 0), new TileTraits("Blood", bCB:0.1f,
                cR:new ColorRange(200, (100, 0, 0), (15, 0, 0), (25, 0, 0)),           Liq:true, fDLST:true                 ) },
                { (-6, 1), new TileTraits("Deoxygenated Blood", bCB:0.1f,
                cR:new ColorRange(200, (65, 0, 0), (5, 0, 0), (35, 0, 0)),             Liq:true, fDLST:true                 ) },

                { (-5, 0), new TileTraits("Honey", bCB:0.1f,
                cR:new ColorRange(130, (210, 0, 0), (145, 0, 0), (35, 0, 0)),          Liq:true                             ) },

                { (-4, 0), new TileTraits("Lava", bCB:0.05f,
                cR:new ColorRange(200, (255, 0, 0), (90, 0, 0), (0, 0, 0)),            Liq:true, L:true                     ) },

                { (-3, 0), new TileTraits("Fairy Liquid", bCB:0.1f,
                cR:new ColorRange(150, (105, 0, 0), (80, 0, 0), (120, 0, 0)),          Liq:true, T:true                     ) },

                { (-2, -2), new TileTraits("Ice Ladder Tile", bCB:0.2f,
                cR:new ColorRange((190, 0, 0), (190, 0, 0), (230, 0, 0)), Tex:(0, 1, 1), C:true, Tr:true, S:true, St:true, iTF:true) },
                { (-2, -1), new TileTraits("Ice Tile", bCB:0.2f,
                cR:new ColorRange((160, 0, 0), (160, 0, 0), (200, 0, 0)),               Tr:true, S:true, St:true, iTF:true  ) },
                { (-2, 0), new TileTraits("Water", bCB:0.2f,
                cR:new ColorRange(130, (80, 0, 0), (80, 0, 0), (120, 0, 0)),           Liq:true                             ) },
                { (-2, 2), new TileTraits("SaltWater", bCB:0.2f,
                cR:new ColorRange(130, (100, 0, 0), (100, 0, 0), (110, 0, 0)),         Liq:true                             ) },

                { (-1, 0), new TileTraits("Piss", bCB:0.2f,
                cR:new ColorRange(130, (120, 0, 0), (120, 0, 0), (80, 0, 0)),          Liq:true                             ) },


                { (0, -3), new TileTraits("Airror", bCB:0,
                cR:new ColorRange((240, 0, 0), (140, 0, 0), (240, 0, 0)),         Tex:(-1, 0, 0), Air:true                  ) },
                { (0, -2), new TileTraits("Erroil", bCB:0,
                cR:new ColorRange(200, (200, 0, 0), (80, 0, 0), (200, 0, 0)),     Tex:(-1, 0, 0), Liq:true                  ) },
                { (0, -1), new TileTraits("Errore", bCB:0,
                cR:new ColorRange((160, 0, 0), (0, 0, 0), (160, 0, 0)),           Tex:(-1, 0, 0)                            ) },
                { (0, 0), new TileTraits("Air", bCB:1,  // 1 so that it is ALWAYS the color of the background !!!
                cR:new ColorRange((140, 0, 0), (140, 0, 0), (140, 0, 0)),         Air:true                                  ) },


                { (1, 0), new TileTraits("Rock", bCB:0.5f,
                cR:new ColorRange((30, 0, 0), (30, 0, 0), (30, 0, 0))                                                       ) },
                { (1, 1), new TileTraits("Dense Rock", bCB:0.2f,
                cR:new ColorRange((10, 0, 0), (10, 0, 0), (10, 0, 0))                                                       ) },
                { (1, 2), new TileTraits("Dense Rock Ladder Tile", bCB:0.2f,
                cR:new ColorRange((0, 0, 0), (0, 0, 0), (0, 0, 0)),               Tex:(0, 1, 1), C:true, St:true            ) },

                { (2, 0), new TileTraits("Dirt", bCB:0.3f,
                cR:new ColorRange((110, 0, 0), (55, 0, 0), (30, 0, 0))                                                      ) },
                { (2, 1), new TileTraits("Mud", bCB:0.3f,
                cR:new ColorRange((65, 0, 0), (45, 0, 0), (30, 0, 0))                                                       ) },
                { (2, 2), new TileTraits("Litter", bCB:0.2f, F:(45, 150), bT:((7, 0), 5),
                cR:new ColorRange((180, 0, 0), (75, 0, 0), (40, 0, 0)),           Tex:(1, 1, 0)                             ) },
                { (2, 3), new TileTraits("Peat", bCB:0.1f,
                cR:new ColorRange((55, 0, 0), (55, 0, 0), (60, 0, 0))                                                       ) },

                { (3, 0), new TileTraits("Plant Matter", bCB:0.35f, F:(75, 250), bT:((7, 0), 5),
                cR:new ColorRange((10, 0, 0), (60, 0, 0), (30, 0, 0))                                                       ) },
                { (3, 1), new TileTraits("Wood Tile", bCB:0.1f, F:(125, 600), bT:((3, 2), 100),
                cR:new ColorRange((145, 0, 0), (115, 0, 0), (90, 0, 0)),          Tex:(0, 1, 0), St:true                    ) },
                { (3, 2), new TileTraits("Charcoal Tile", bCB:0.1f,
                cR:new ColorRange((10, 0, 15), (10, 0, 15), (10, 0, 30)),         iFC:false                                 ) },
                { (3, 3), new TileTraits("Vertical Wood Tile", bCB:0.1f, F:(125, 600), bT:((3, 2), 100),
                cR:new ColorRange((85, 0, 0), (55, 0, 0), (30, 0, 0)),            Tex:(1, 0, 0), St:true                    ) },
                { (3, 4), new TileTraits("Ladder Tile", bCB:0.1f, F:(125, 600), bT:((3, 2), 100),
                cR:new ColorRange((60, 0, 0), (35, 0, 0), (20, 0, 0)),            Tex:(0, 1, 1), C:true, St:true            ) },

                { (4, 0), new TileTraits("Flesh Tile", bCB:0.2f,
                cR:new ColorRange((135, 0, 0), (55, 0, 0), (55, 0, 0))                                                      ) },
                { (4, 1), new TileTraits("Bone Tile", bCB:0.2f,
                cR:new ColorRange((240, 0, 0), (230, 0, 0), (245, 0, 0))                                                    ) },
                { (4, 2), new TileTraits("Skin Tile", bCB:0.2f, F:(75, 250), bT:((7, 0), 5),
                cR:new ColorRange((200, 0, 0), (150, 0, 0), (130, 0, 0))                                                    ) },
                { (4, 3), new TileTraits("Flesh Ladder Tile", bCB:0.2f,
                cR:new ColorRange((95, 0, 0), (10, 0, 0), (20, 0, 0)),            Tex:(0, 1, 1), C:true, St:true            ) },
                { (4, 4), new TileTraits("Bone Ladder Tile", bCB:0.2f,
                cR:new ColorRange((190, 0, 0), (195, 0, 0), (210, 0, 0)),         Tex:(0, 1, 1), C:true, St:true            ) },

                { (5, 0), new TileTraits("Mold Tile", bCB:0.1f, F:(15, 60), bT:((7, 0), 5),
                cR:new ColorRange((50, 0, 0), (50, 0, 0), (100, 0, 0)),           Tex:(1, 1, 0), B:true                     ) },

                { (6, 0), new TileTraits("Salt Tile", bCB:0.1f,
                cR:new ColorRange((210, 0, 0), (210, 0, 0), (210, 0, 0)),         Tex:(1, 1, 0), Tr:true, St:true           ) },
                { (6, 1), new TileTraits("Pink Salt Tile", bCB:0.1f,
                cR:new ColorRange((170, 0, 0), (120, 0, 0), (140, 0, 0)),         Tex:(1, 1, 0), Tr:true, St:true           ) },

                { (7, 0), new TileTraits("Ash Tile", bCB:0.1f,
                cR:new ColorRange((120, 0, 0), (120, 0, 0), (125, 0, 0)),         San:true, Tex:(1, 1, 0), iFC:false, B:true) },

                { (8, 0), new TileTraits("Yellow Sand Tile", bCB:0.1f,
                cR:new ColorRange((220, 0, 0), (180, 0, 0), (50, 0, 0)),          San:true, Tex:(4, 1, 0), B:true           ) },
                { (8, 1), new TileTraits("Orange Sand Tile", bCB:0.1f,
                cR:new ColorRange((225, 0, 0), (150, 0, 0), (50, 0, 0)),          San:true, Tex:(4, 1, 0), B:true           ) },
                { (8, 2), new TileTraits("Red Sand Tile", bCB:0.1f,
                cR:new ColorRange((230, 0, 0), (120, 0, 0), (50, 0, 0)),          San:true, Tex:(4, 1, 0), B:true           ) },
                { (8, 3), new TileTraits("Gray Sand Tile", bCB:0.1f,
                cR:new ColorRange((175, 0, 0), (160, 0, 0), (145, 0, 0)),         San:true, Tex:(4, 1, 0), B:true           ) },
                { (8, 4), new TileTraits("Brown Sand Tile", bCB:0.1f,
                cR:new ColorRange((200, 0, 0), (155, 0, 0), (100, 0, 0)),         San:true, Tex:(4, 1, 0), B:true           ) },

                { (9, 0), new TileTraits("Yellow Sandstone Tile", bCB:0.1f,
                cR:new ColorRange((185, 0, 0), (150, 0, 0), (75, 0, 0)),                    Tex:(2, 1, 0)                   ) },
                { (9, 1), new TileTraits("Orange Sandstone Tile", bCB:0.1f,
                cR:new ColorRange((190, 0, 0), (130, 0, 0), (75, 0, 0)),                    Tex:(2, 1, 0)                   ) },
                { (9, 2), new TileTraits("Red Sandstone Tile", bCB:0.1f,
                cR:new ColorRange((195, 0, 0), (110, 0, 0), (75, 0, 0)),                    Tex:(2, 1, 0)                   ) },
                { (9, 3), new TileTraits("Gray Sandstone Tile", bCB:0.1f,
                cR:new ColorRange((135, 0, 0), (125, 0, 0), (115, 0, 0)),                   Tex:(2, 1, 0)                   ) },
                { (9, 4), new TileTraits("Brown Sandstone Tile", bCB:0.1f,
                cR:new ColorRange((165, 0, 0), (130, 0, 0), (95, 0, 0)),                    Tex:(2, 1, 0)                   ) },

                { (10, 0), new TileTraits("White Hard Candy Tile", bCB:0.1f,
                cR:new ColorRange((245, 0, 0), (235, 0, 0), (240, 0, 0))                                                    ) },
                { (10, 1), new TileTraits("Icing Tile", bCB:0.1f,
                cR:new ColorRange((210, 0, 0), (210, 0, 0), (220, 0, 0))                                                    ) },
                { (10, 2), new TileTraits("Pink Sugar Tile", bCB:0.1f,
                cR:new ColorRange((205, 0, 0), (115, 0, 10), (140, 0, 0)),                  Tex:(5, 8, 15)                  ) },
                { (10, 3), new TileTraits("Caramel Tile", bCB:0.1f,
                cR:new ColorRange((160, 0, 0), (85, 0, 0), (10, 0, 0)),                     Tex:(6, 7, 0)                   ) },
                { (10, 4), new TileTraits("Pink Hard Candy Tile", bCB:0.1f,
                cR:new ColorRange((210, 0, 0), (155, 0, 0), (195, 0, 0))                                                    ) },

                { (11, 0), new TileTraits("Powdered Sugar Tile", bCB:0.1f,
                cR:new ColorRange((240, 0, 0), (240, 0, 0), (250, 0, 0)),         San:true, Tex:(3, 32, 0), B:true          ) },
                { (11, 1), new TileTraits("Pink Granulated Sugar Tile", bCB:0.1f,
                cR:new ColorRange((200, 0, 0), (90, 0, 10), (125, 0, 0)),         San:true, Tex:(4, 1, 0), B:true           ) },

                { (12, 0), new TileTraits("Gingerbread Tile", bCB:0.1f,
                cR:new ColorRange((130, 0, 0), (60, 0, 0), (30, 0, 0)),                     Tex:(3, 16, 0)                  ) },
                { (12, 1), new TileTraits("Gingerbread Crust Tile", bCB:0.1f,
                cR:new ColorRange((70, 0, 0), (40, 0, 0), (35, 0, 0)),                      Tex:(3, 64, 0)                  ) },
                { (12, 2), new TileTraits("Gingerbread Crust Ladder Tile", bCB:0.1f,
                cR:new ColorRange((35, 0, 0), (5, 0, 0), (0, 0, 0)),                        Tex:(0, 1, 1), C:true, St:true  ) },

                { (13, 0), new TileTraits("Honeycomb Tile", bCB:0.1f,
                cR:new ColorRange((230, 0, 0), (180, 0, 0), (65, 0, 0)),                    Tex:(7, 8, 5)                   ) },
            };

            foreach ((int type, int subType) typeToSet in tileTraitsDict.Keys) { tileTraitsDict[typeToSet].setType(typeToSet); }
        }





        public class MaterialTraits : BaseTraits
        {
            public (int type, int subType, int megaType)? toolGatheringRequirement;
            public (int propagationThreshold, int destructionThreshold)? flammability;
            public ((int type, int subType) type, bool isTile, float chance)? burnTransformation;
            public (int type, int subType, int megaType)? transformOnGathering;
            public ColorRange colorRange;
            //public float biomeColorBlend;
            public MaterialTraits(string namee, (int propagationThreshold, int destructionThreshold)? F = null, ((int type, int subType) type, bool isTile, float chance)? bT = null, (int type, int subType, int megaType)? tool = null, (int type, int subType, int megaType)? tOG = null, ColorRange col = null)
            {
                megaType = 3;
                name = namee;
                toolGatheringRequirement = tool;
                colorRange = col;
                flammability = F;
                burnTransformation = bT;
                transformOnGathering = tOG;
                // biomeColorBlend = biomeColorBlendToPut;
            }
        }

        public static Dictionary<(int type, int subType), MaterialTraits> materialTraitsDict;
        public static MaterialTraits getMaterialTraits((int type, int subType) materialType)
        {
            return materialTraitsDict.ContainsKey(materialType) ? materialTraitsDict[materialType] : materialTraitsDict[(0, 0)];
        }
        public static void makeMaterialTraitsDict()
        {
            materialTraitsDict = new Dictionary<(int type, int subType), MaterialTraits>()
            {
                { (0, 0), new MaterialTraits("Error/Air",
                col:new ColorRange((255, 0, 0), (0, 0, 0), (255, 0, 0))                                                 ) },

                { (1, -3), new MaterialTraits("Plant Matter 4 (for cool colors)", F:(75, 250), bT:((7, 0), true, 2), tOG:(1, 0, 3),
                col:new ColorRange((50, 0, 30), (170, 50, 30), (50, 0, 30))                                             ) },
                { (1, -2), new MaterialTraits("Plant Matter 3 (for cool colors)", F:(75, 250), bT:((7, 0), true, 2), tOG:(1, 0, 3),
                col:new ColorRange((50, 0, 30), (170, 50, 30), (50, 0, 30))                                             ) },
                { (1, -1), new MaterialTraits("Plant Matter 2 (for cool colors)", F:(75, 250), bT:((7, 0), true, 2), tOG:(1, 0, 3),
                col:new ColorRange((50, 0, 30), (170, 50, 30), (50, 0, 30))                                             ) },
                { (1, 0), new MaterialTraits("Plant Matter", F:(75, 250), bT:((7, 0), true, 2),
                col:new ColorRange((50, 0, 30), (170, 50, 30), (50, 0, 30))                                             ) },
                { (1, 1), new MaterialTraits("Wood", F:(100, 500), bT:((4, 0), false, 100), tool:(4, 0, 4),
                col:new ColorRange((140, 20, 30), (140, 20, 30), (50, 0, 30))                                           ) },
                { (1, 2), new MaterialTraits("Kelp", F:(75, 250), bT:((7, 0), true, 2),
                col:new ColorRange((30, 0, 30), (90, 50, 30), (140, -50, 30))                                           ) },
                { (1, 3), new MaterialTraits("Obsidian Plant Matter",
                col:famousColorRanges["Obsidian"]                                                                       ) },
                { (1, 4), new MaterialTraits("Grain", F:(75, 250), bT:((7, 0), true, 2),
                col:famousColorRanges["CerealGrain"]                                                                    ) },

                { (2, -1), new MaterialTraits("Petal 2 (for cool colors)", F:(75, 250), bT:((7, 0), true, 2), tOG:(2, 0, 3),
                col:new ColorRange((170, 20, 30), (120, 0, 30), (150, -20, 30))                                         ) },
                { (2, 0), new MaterialTraits("Petal", F:(75, 250), bT:((7, 0), true, 2),
                col:new ColorRange((170, 20, 30), (120, 0, 30), (150, -20, 30))                                         ) },
                { (2, 1), new MaterialTraits("Pollen", F:(75, 250), bT:((7, 0), true, 2),
                col:new ColorRange((170, -10, 30), (170, 10, 30), (50, 0, 30))                                          ) },

                { (3, 0), new MaterialTraits("Mushroom Stem", F:(35, 100), bT:((7, 0), true, 2),
                col:new ColorRange((180, 0, 30), (160, 0, 30), (165, 0, 30))                                            ) },
                { (3, 1), new MaterialTraits("Mushroom Cap", F:(25, 75), bT:((7, 0), true, 2),
                col:new ColorRange((140, 0, -30), (120, 50, 0), (170, -50, 0))                                          ) },
                { (3, 2), new MaterialTraits("Mold", F:(15, 60), bT:((7, 0), true, 2),
                col:new ColorRange((50, 0, 30), (50, 0, 30), (100, 0, 30))                                              ) },

                { (4, 0), new MaterialTraits("Charcoal",
                col:new ColorRange((10, 0, 15), (10, 0, 15), (10, 0, 30))                                               ) },

                { (8, 0), new MaterialTraits("Flesh",
                col:new ColorRange((135, 20, 20), (55, 0, 20), (55, 0, 20))                                             ) },
                { (8, 1), new MaterialTraits("Bone",
                col:new ColorRange((210, 0, 20), (210, 0, 20), (190, 20, 20))                                           ) },
                { (8, 2), new MaterialTraits("Hair", F:(100, 250),
                col:new ColorRange((65, 20, 20), (40, 0, 20), (25, -20, 20))                                            ) },
                { (8, 3), new MaterialTraits("Skin", F:(125, 250),
                col:new ColorRange((240, 0, 0), (210, 0, 0), (190, 0, 0))                                               ) },

                { (10, 0), new MaterialTraits("Magic Rock",
                col:new ColorRange((140, 0, 0), (140, 0, 0), (140, 0, 0))                                               ) },

                { (11, 0), new MaterialTraits("Metal",                      tool:(4, 0, 4),
                col:new ColorRange((40, 0, 10), (40, 0, 10), (60, 0, 10))                                               ) },
                { (11, 1), new MaterialTraits("Lightbulb",
                col:new ColorRange((230, 0, 10), (230, 0, 10), (120, 0, 10))                                            ) },

                { (12, 0), new MaterialTraits("Wax",
                col:new ColorRange((210, 0, 10), (210, 0, 10), (200, 0, 10))                                            ) },

                { (13, -2), new MaterialTraits("I'm just like Candy I can be sweet (Candy 3)", tOG:(13, 0, 3),
                col:new ColorRange((225, 0, 0), (230, 0, 10), (230, 0, 0))                                            ) },
                { (13, -1), new MaterialTraits("Candy 2", tOG:(13, 0, 3),
                col:new ColorRange((225, 0, 0), (230, 0, 10), (230, 0, 0))                                            ) },
                { (13, 0), new MaterialTraits("Candy",
                col:new ColorRange((225, 0, 0), (230, 0, 10), (230, 0, 0))                                            ) },
                { (13, 1), new MaterialTraits("Cotton Candy",
                col:new ColorRange((240, 0, 0), (160, 0, 10), (180, 0, 0))                                            ) },
            };
        }


        public static string[] fairyNameArray = new string[] { "ka", "ko", "ku", "ki", "ke", "ro", "ra", "re", "ru", "ri", "do", "da", "de", "du", "di", "va", "vo", "ve", "vu", "vi", "sa", "so", "se", "su", "si", "in", "on", "an", "en", "un" };
        public static string[] goblinNameArray = new string[] { "go", "bo", "gob", "en", "bog", "zo", "oz" };
        public static string[] gingerbreadManNameArray = new string[] { "gin", "gy", "gi", "ingi" };
        public static string[] carnalNameArray = new string[] { "og", "ag", "ug", "go", "ga", "gu", "ar", "ra", "or", "ro", "ma", "am", "mo", "om", "um", "mu", "wa", "aw", "wo", "ow", "wi", "iw" };
        public static string[] skeletalNameArray = new string[] { "kla", "kli", "klo", "klu", "ka", "ki", "ko", "ku", "kal", "kil", "kol", "kul", "kra", "kri", "kro", "kru" };


        public class EntityTraits : BaseTraits
        {
            public int startingHp;
            public ((int type, int subType, int megaType) element, int count) drops;

            // Personality related
            public string[] nameArray;
            public string[] characteristics;

            // Cosmetic stuff
            public ColorRange colorRange;
            public Dictionary<(int type, int subType), ColorRange> biomeDependantColorRanges;
            public int? lightRadius;
            public (int baseLength, int variation)? length;
            public float? tailAxisRigidity;
            public bool transparentTail;
            public (int segment, bool fromEnd, bool oriented, int angleMod, (int x, int y) pos, (bool isVariation, int? lightRadius, (int a, int r, int g, int b) value)? color)[] tailMap;
            public (int type, (int x, int y) pos, float period, float turningSpeed, (bool isVariation, (int a, int r, int g, int b) value) color)? wingTraits;

            // Collisions shit
            public ((int x, int y)[] up, (int x, int y)[] side, (int x, int y)[] down) collisionPoints;

            // Behavior Characteristics (automatically derived from Behaviors)
            public bool isFlying;
            public bool isSwimming;
            public bool isDigging;
            public bool isJesus;
            public bool isCliming;

            // Spawn conditions
            public bool spawnsInAir;
            public bool spawnsInLiquid;
            public bool spawnsInSolid;
            public bool forceSpawnOnSolid;
            public bool spawnsInMultipleStates;
            public HashSet<(int type, int subType)> tilesItCanSpawnOn;

            // Resistances
            public bool acidResistant;
            public bool fireResistant;

            // Behaviors
            public int inWaterBehavior;     // -> 0: nothing, 1: float upwards, 2: move randomly in water, 3:drift towards land
            public int onWaterBehavior;     // -> 0: nothing, 1: skip, 2: drift towards land
            public int inAirBehavior;       // -> 0: nothing, 1: fly randomly, 2: random drift
            public int onGroundBehavior;    // -> 0: nothing, 1: random jump, 2: move around, 3: dig down
            public int inGroundBehavior;    // -> 0: nothing, 1: random jump, 2: dig around, 3: teleport, 4: dig tile
            public int onPlantBehavior;     // -> 0: fallOut, 1: random movement

            // Characteristics
            public float swimSpeed;
            public float swimMaxSpeed;
            public float movementChance;
            public (float x, float y) jumpStrength;
            public float jumpChance;
            public int goHomeDistance;
            public HashSet<(int type, int subType)> diggableTiles;
            public EntityTraits(string namee, int hp, ((int type, int subType, int megaType) element, int count) drps,
                ColorRange colRange, string[] C = null, Dictionary<(int type, int subType), ColorRange> biomeCR = null, int? lR = null, (int baseLength, int variation)? L = null, float? tAR = null, bool tT = false,
                (int segment, bool fromEnd, bool oriented, int angleMod, (int x, int y) pos, (bool isVariation, int? lightRadius, (int a, int r, int g, int b) value)? color)[] tM = null,
                ((bool isVariation, int? lightRadius, (int a, int r, int g, int b) value)? color, (int segment, bool fromEnd, (int x, int y) pos)[] array)[] tM2 = null,
                (int type, (int x, int y) pos, float period, float turningSpeed, (bool isVariation, (int a, int r, int g, int b) value) color)? wT = null,
                ((int x, int y)[] up, (int x, int y)[] side, (int x, int y)[] down)? cP = null, HashSet<(int type, int subType)> tICSO = null,
                bool RsA = false, bool RsF = false, int iW = 0, int oW = 0, int iA = 0, int oG = 0, int iG = 0, int oP = 0,
                bool fIF = false, bool fIS = false, bool fID = false, bool fIJ = false, bool fIC = false,
                float sS = 0.1f, float sMS = 0.5f, (float x, float y)? jS = null, float jC = 0, float mC = 0, int gHD = 50,
                HashSet<(int type, int subType)> dT = null)
            {
                megaType = 1;
                name = namee;
                startingHp = hp;
                drops = drps;

                characteristics = C ?? new string[0];
                if (name == "Goblin") { nameArray = goblinNameArray; }
                else if (characteristics.Contains("Fairy")) { nameArray = fairyNameArray; }
                else if (name == "Carnal") { nameArray = carnalNameArray; }
                else if (name == "Skeletal") { nameArray = skeletalNameArray; }
                else if (name == "Gingerbread Man") { nameArray = gingerbreadManNameArray; }

                colorRange = colRange;
                biomeDependantColorRanges = biomeCR;
                lightRadius = lR;
                length = L;
                tailAxisRigidity = tAR;
                transparentTail = tT;
                tailMap = tM;
                if (tM2 != null)
                {
                    List<(int segment, bool fromEnd, bool oriented, int angleMod, (int x, int y) pos, (bool isVariation, int? lightRadius, (int a, int r, int g, int b) value)? color)> newTailMap = new List<(int segment, bool fromEnd, bool oriented, int angleMod, (int x, int y) pos, (bool isVariation, int? lightRadius, (int a, int r, int g, int b) value)? color)>();
                    foreach (((bool isVariation, int? lightRadius, (int a, int r, int g, int b) value)? color, (int segment, bool fromEnd, (int x, int y) pos)[] array) subArray in tM2)
                    {
                        foreach ((int segment, bool fromEnd, (int x, int y) pos) element in subArray.array) { newTailMap.Add((element.segment, element.fromEnd, false, 0, element.pos, subArray.color)); }
                    }
                    if (tailMap != null) { foreach ((int segment, bool fromEnd, bool oriented, int angleMod, (int x, int y) pos, (bool isVariation, int? lightRadius, (int a, int r, int g, int b) value)? color) element in tailMap) { newTailMap.Add(element); } }
                    tailMap = newTailMap.ToArray();
                }
                wingTraits = wT;

                if (cP is null) { collisionPoints = (doubleZeroArray, doubleZeroArray, doubleZeroArray); }
                else { collisionPoints = cP.Value; }

                isFlying = fIF || iA > 0;
                isSwimming = fIS || iW == 2;
                isDigging = fID || iG == 2;
                isJesus = fIJ || oW == 1;
                isCliming = fIC || oP != 0;

                spawnsInAir = isFlying;
                spawnsInLiquid = isSwimming;
                spawnsInSolid = isDigging;
                if (!(spawnsInLiquid || spawnsInSolid)) { spawnsInAir = true; }
                if (!isFlying && spawnsInAir && !isJesus && !isCliming) { forceSpawnOnSolid = true; }
                if ((spawnsInAir ? 1 : 0) + (spawnsInLiquid ? 1 : 0) + (spawnsInSolid ? 1 : 0) >= 2) { spawnsInMultipleStates = true; }
                tilesItCanSpawnOn = tICSO;

                acidResistant = RsA;
                fireResistant = RsF;

                inWaterBehavior = iW;
                onWaterBehavior = oW;
                inAirBehavior = iA;
                inGroundBehavior = iG;
                onGroundBehavior = oG;
                onPlantBehavior = oP;

                swimSpeed = sS;
                swimMaxSpeed = sMS;

                movementChance = mC;

                jumpStrength = jS ?? (1, 1);
                jumpChance = jC;

                goHomeDistance = gHD;
                diggableTiles = dT ?? new HashSet<(int type, int subType)>();
            }
            public void setType((int type, int subType) typeToSet) { type = typeToSet; }
        }
        public static Dictionary<(int type, int subType), EntityTraits> entityTraitsDict;
        public static void makeEntityTraitsDict()
        {
            entityTraitsDict = new Dictionary<(int type, int subType), EntityTraits>()
            {  // R              G               B     ->     (Color, hue, shade)
                { (-1, 0), new EntityTraits("Error",       69420, ((11, 1, 3), 1),      //  --> Light Bulb          ERROR ! This is the missing type value. Not Fairy.
                new ColorRange((130, 50, 30), (130, -50, 30), (210, 50, 30)), C:new string[]{ "Sapient" },
                iW:1, oG:1, iG:2) },

                { (0, 0), new EntityTraits("Fairy",           4,  ((-3, 0, 0), 1),      //  --> Fairy Liquid
                new ColorRange((130, 50, 30), (130, -50, 30), (210, 0, 30)), C:new string[]{ "Sapient", "Fairy" }, lR:7, wT:(0, (0, 0), 0.02165f, 0.75f, (false, (50, 220, 220, 200))),
                iW:1, iA:1, iG:3) },
                { (0, 1), new EntityTraits("Obsidian Fairy",   10, ((-3, 0, 0), 1),      //  --> Fairy Liquid
                new ColorRange((30, 0, 30), (30, 0, 30), (30, 0, 30)), C:new string[]{ "Sapient", "Fairy" }, lR:7, wT:(0, (0, 0), 0.02165f, 0.75f, (false, (50, 0, 0, 0))),
                iW:1, iA:1, iG:3) },
                { (0, 2), new EntityTraits("Frost Fairy",      4 , ((-3, 0, 0), 1),      //  --> Fairy Liquid
                new ColorRange((200, 25, 30), (200, 25, 30), (225, 0, 30)), C:new string[]{ "Sapient", "Frost", "Fairy" }, lR:7, wT:(0, (0, 0), 0.02165f, 0.75f, (false, (50, 255, 255, 255))),
                iW:1, iA:1, iG:3) },
                { (0, 3), new EntityTraits("Skeleton Fairy",   15, ((8, 1, 3), 1),       //  --> Bone
                new ColorRange((210, 0, 20), (210, 0, 20), (190, 20, 20)), C:new string[]{ "Sapient", "Fairy" }, lR:7, wT:(0, (0, 0), 0.02165f, 0.75f, (false, (50, 230, 230, 230))),
                iW:1, iA:1, iG:3, RsA:true, RsF:true) },

                { (1, 0), new EntityTraits("Frog",            2,  ((8, 0, 3), 1),       //  --> Flesh
                new ColorRange((90, 50, 30), (210, 50, 30), (110, -50, 30)), C:new string[]{ "Animal", "Amphibious" },
                iW:1, oW:2, iA:0, oG:1, iG:1, jS:(2, 2.5f), jC:0.1f) },

                { (2, 0), new EntityTraits("Fish",            2,  ((8, 0, 3), 1),       //  --> Flesh
                new ColorRange((190, 0, 30), (80, -50, 30), (80, 50, 30)), C:new string[]{ "Animal", "Aquatic", "Fish" }, wT:(1, (0, 0), 0.01865f, 0.05f, (true, (-205, 50, 50, 50))),
                iW:2, oG:1, iG:1, jC:0.01f, RsA:true, RsF:true) },
                { (2, 1), new EntityTraits("Skeleton Fish",    2,  ((8, 1, 3), 1),       //  --> Bone
                new ColorRange((210, 0, 20), (210, 0, 20), (190, 20, 20)), C:new string[]{ "Animal", "Aquatic", "Undead", "Fish" },
                iW:2, oG:1, iG:1, jC:0.01f, RsA:true, RsF:true) },
                { (2, 2), new EntityTraits("Pufferfish",      2,  ((8, 0, 3), 1),       //  --> Flesh
                new ColorRange((190, 0, 30), (80, -50, 30), (80, 50, 30)), C:new string[]{ "Animal", "Aquatic", "Fish" },
                iW:2, oG:1, iG:1, jC:0.01f, RsA:true, RsF:true) },

                { (3, 0), new EntityTraits("Hornet Egg",       2,  ((8, 0, 3), 1),       //  --> Flesh
                new ColorRange((205, 10, 30), (205, 10, 30), (235, 0, 30)), C:new string[]{ "Animal", "Egg", "Bug", "Insect" },
                iW:1) },
                { (3, 1), new EntityTraits("Hornet Larva",     3,  ((8, 0, 3), 1),       //  --> Flesh   
                new ColorRange((180, 10, 30), (180, 10, 30), (160, 0, 30)), C:new string[]{ "Animal", "Larva", "Bug", "Insect" },
                iW:1, oW:2, iA:0, oG:1, iG:1, jC:0.01f) },
                { (3, 2), new EntityTraits("Hornet Cocoon",    20, ((8, 0, 3), 1),       //  --> Flesh   
                new ColorRange((120, 10, 30), (120, 10, 30), (20, 0, 20)), C:new string[]{ "Animal", "Cocoon", "Bug", "Insect" },
                iW:1) },
                { (3, 3), new EntityTraits("Hornet",          6,  ((8, 0, 3), 1),       //  --> Flesh
                new ColorRange((190, 10, 30), (190, 10, 30), (80, 0, 30)), C:new string[]{ "Animal", "Bug", "Insect" }, wT:(0, (0, 0), 0.02165f, 0.75f, (false, (50, 220, 220, 200))),
                iW:1, iA:1, iG:4) },

                { (4, 0), new EntityTraits("Worm",            7,  ((8, 0, 3), 1),       //  --> Flesh
                new ColorRange((210, 0, 30), (140, 20, 30), (140, 20, 30)), C:new string[]{ "Animal", "Bug", "Worm" }, L:(2, 4),
                dT:new HashSet<(int type, int subType)>{ (1, 0), (2, 0), (2, 1), (2, 2), (2, 3), (3, 2) },
                iW:3, oW:2, iA:0, oG:3, iG:2) },
                { (4, 2), new EntityTraits("Salt Worm",       10, ((8, 0, 3), 1),       //  --> Flesh
                new ColorRange((170, -5, 5), (120, 5, 5), (140, 5, 5)), C:new string[]{ "Animal", "Aquatic", "Bug", "Worm" }, L:(3, 3),
                tM:new (int segment, bool fromEnd, bool oriented, int angleMod, (int x, int y) pos, (bool isVariation, int? lightRadius, (int a, int r, int g, int b) value)? color)[]
                {
                    (0, false, true, 3,  (1, 0), (true, null, (0, -15, -15, -20))), (0, false, true, 3,  (2, 0), (true, null, (-128, -30, -30, -35))),
                    (0, false, true, 5, (1, 0), (true, null, (0, -15, -15, -20))), (0, false, true, 5, (2, 0), (true, null, (-128, -30, -30, -35)))
                },
                dT:new HashSet<(int type, int subType)>{ (6, 0), (6, 1) },
                iW:2, oW:2, iA:0, oG:3, iG:2) },
                { (4, 3), new EntityTraits("Ice Worm",        7,  ((8, 0, 3), 1),       //  --> Flesh
                famousColorRanges["IceStem"], C:new string[]{ "Animal", "Frost", "Bug", "Worm" }, L:(4, 8),
                tM:new (int segment, bool fromEnd, bool oriented, int angleMod, (int x, int y) pos, (bool isVariation, int? lightRadius, (int a, int r, int g, int b) value)? color)[]
                {
                    (1, false, true, 1,  (1, 0), (true, null, (0, 25, 25, 15))), (1, false, true, 1,  (2, 0), (true, null, (-64, 35, 35, 25))),
                    (1, false, true, -1, (1, 0), (true, null, (0, 25, 25, 15))), (1, false, true, -1, (2, 0), (true, null, (-64, 35, 35, 25))),
                    (1, false, true, 2,  (1, 0), (true, null, (0, 25, 25, 15))), (1, false, true, 2,  (2, 0), (true, null, (-64, 35, 35, 25))),
                    (1, false, true, -2, (1, 0), (true, null, (0, 25, 25, 15))), (1, false, true, -2, (2, 0), (true, null, (-64, 35, 35, 25)))
                },
                dT:new HashSet<(int type, int subType)>{ (-2, -1) },
                iW:2, oW:2, iA:0, oG:3, iG:2) },
                { (4, 4), new EntityTraits("Icealt Worm",     15, ((8, 0, 3), 1),       //  --> Flesh
                new ColorRange((145, 20, 15), (120, 0, 15), (190, -20, 15)), C:new string[]{ "Animal", "Frost", "Aquatic", "Bug", "Worm" }, L:(8, 16),
                tM:new (int segment, bool fromEnd, bool oriented, int angleMod, (int x, int y) pos, (bool isVariation, int? lightRadius, (int a, int r, int g, int b) value)? color)[]
                {
                    (1,  false, true, 1,  (1, 0), (true, null, (0, 35, 25, 25))), (1,  false, true, 1,  (2, 0), (true, null, (0, 70, 50, 50))),
                    (2,  false, true, -1, (1, 0), (true, null, (0, 35, 25, 25))), (2,  false, true, -1, (2, 0), (true, null, (0, 70, 50, 50))),
                    (3,  false, true, 1,  (1, 0), (true, null, (0, 35, 25, 25))), (3,  false, true, 1,  (2, 0), (true, null, (0, 70, 50, 50))),
                    (5,  false, true, -1, (1, 0), (true, null, (0, 35, 25, 25))), (5,  false, true, -1, (2, 0), (true, null, (0, 70, 50, 50))),
                    (7,  false, true, 1,  (1, 0), (true, null, (0, 35, 25, 25))), (7,  false, true, 1,  (2, 0), (true, null, (0, 70, 50, 50))),
                    (9,  false, true, -1, (1, 0), (true, null, (0, 35, 25, 25))), (9,  false, true, -1, (2, 0), (true, null, (0, 70, 50, 50))),
                    (11, false, true, 1,  (1, 0), (true, null, (0, 35, 25, 25))), (11, false, true, 1,  (2, 0), (true, null, (0, 70, 50, 50))),
                    (13, false, true, -1, (1, 0), (true, null, (0, 35, 25, 25))), (13, false, true, -1, (2, 0), (true, null, (0, 70, 50, 50))),
                    (15, false, true, 1,  (1, 0), (true, null, (0, 35, 25, 25))), (15, false, true, 1,  (2, 0), (true, null, (0, 70, 50, 50))),
                    (17, false, true, -1, (1, 0), (true, null, (0, 35, 25, 25))), (17, false, true, -1, (2, 0), (true, null, (0, 70, 50, 50))),
                    (19, false, true, 1,  (1, 0), (true, null, (0, 35, 25, 25))), (19, false, true, 1,  (2, 0), (true, null, (0, 70, 50, 50))),
                    (21, false, true, -1, (1, 0), (true, null, (0, 35, 25, 25))), (21, false, true, -1, (2, 0), (true, null, (0, 70, 50, 50))),
                    (23, false, true, 1,  (1, 0), (true, null, (0, 35, 25, 25))), (23, false, true, 1,  (2, 0), (true, null, (0, 70, 50, 50))),
                    (0,  true,  true, 0,  (1, 0), (true, null, (0, 35, 25, 25))), (0,  true,  true, 0,  (2, 0), (true, null, (0, 70, 50, 50))),
                },
                dT:new HashSet<(int type, int subType)>{ (6, 0), (6, 1), (-2, -1) },
                iW:2, oW:2, iA:0, oG:3, iG:2) },
                { (4, 5), new EntityTraits("Desert Worm",       5,  ((8, 0, 3), 1),       //  --> Flesh
                new ColorRange((190, 0, 15), (155, 0, 15), (100, 15, 15)), C:new string[]{ "Animal", "Desert", "Bug", "Worm" }, L:(6, 4),
                biomeCR:new Dictionary<(int type, int subType), ColorRange>()
                {
                    { (2, 3), new ColorRange((200, 0, 15), (115, 0, 15), (80, 15, 15)) },       // Red desert
                    { (2, 5), new ColorRange((170, 0, 15), (135, 0, 15), (110, 15, 15)) },      // Brown desert
                    { (2, 6), new ColorRange((195, 0, 15), (135, 0, 15), (90, 15, 15)) },       // Orange desert
                    { (2, 7), new ColorRange((140, -10, 15), (130, -10, 15), (125, 10, 15)) },  // Gray desert
                },
                tM:new (int segment, bool fromEnd, bool oriented, int angleMod, (int x, int y) pos, (bool isVariation, int? lightRadius, (int a, int r, int g, int b) value)? color)[]
                {
                    (0, true, true, 1,  (1, 0), (true, null, (0, 25, 25, 15))),
                    (0, true, true, -1, (1, 0), (true, null, (0, 25, 25, 15))),
                    (1, true, true, 2,  (1, 0), (true, null, (0, 25, 25, 15))),
                    (2, true, true, -2, (1, 0), (true, null, (0, 25, 25, 15))),
                },
                dT:new HashSet<(int type, int subType)>{ (8, 0), (8, 1), (8, 2), (8, 3), (8, 4), (9, 0), (9, 1), (9, 2), (9, 3), (9, 4), },
                iW:3, oW:2, iA:0, oG:3, iG:2) },

                { (5, 0), new EntityTraits("Water Skipper",    3,  ((8, 0, 3), 1),       //  --> Flesh
                new ColorRange((110, 0, 30), (110, 0, 30), (140, 20, 30)), C:new string[]{ "Animal", "Aquatic", "Bug", "Insect" },
                iW:1, oW:1, iA:0, oG:1, iG:1, jC:0.05f, tICSO:new HashSet<(int type, int subType)>{ (-2, 0) }) },

                { (6, 0), new EntityTraits("Goblin",          3,  ((8, 0, 3), 1),       //  --> Flesh
                new ColorRange((80, 50, 30), (175, 50, 30), (80, 50, 30)), C:new string[]{ "Sapient" },
                iW:1, oW:2, iA:0, oG:1, iG:1, jS:(1, 4), jC:0.05f) },

                { (8, 0), new EntityTraits("Shark",           5,  ((8, 0, 3), 1),       //  --> Flesh
                new ColorRange((110, 0, 30), (110, 0, 30), (140, 20, 30)), C:new string[]{ "Animal", "Aquatic", "Fish" }, L:(4, 1),
                tM:new (int segment, bool fromEnd, bool oriented, int angleMod, (int x, int y) pos, (bool isVariation, int? lightRadius, (int a, int r, int g, int b) value)? color)[]
                {
                    (2, false, false, 0, (0, 1), (true, null, (0, -15, -15, -20))), (2, false, false, 0, (0, 2), (true, null, (0, -15, -15, -20))),
                    (0, true, true, 1, (1, 0), (true, null, (0, -8, -8, -13))),
                    (0, true, true, 7, (1, 0), (true, null, (0, -8, -8, -13)))
                },
                iW:2, oG:1, iG:1, jC:0.01f, tAR:2.5f) },

                { (9, 0), new EntityTraits("WaterDog",       15,  ((8, 0, 3), 1),       //  --> Flesh
                new ColorRange((150, 0, 30), (120, 10, 30), (90, 20, 30)), C:new string[]{ "Animal", "Aquatic", "Fish" }, L:(13, 7),
                tM:new (int segment, bool fromEnd, bool oriented, int angleMod, (int x, int y) pos, (bool isVariation, int? lightRadius, (int a, int r, int g, int b) value)? color)[]
                {
                    (2, false, false, 0, (0, 1),  (true, null, (0, -20, -20, -15))), (2, false, false, 0, (0, 2), (true, null, (0, -20, -20, -15))),
                    (3, false, false, 0, (0, -1), (true, null, (0, -20, -20, -15))),
                    (5, false, false, 0, (0, 1),  (true, null, (0, -20, -20, -15))), (5, false, false, 0, (0, 2), (true, null, (0, -20, -20, -15))),
                    (6, false, false, 0, (0, -1), (true, null, (0, -20, -20, -15))),
                    (8, false, false, 0, (0, 1),  (true, null, (0, -20, -20, -15))),
                    (11, false, false, 0, (0, 1), (true, null, (0, -20, -20, -15)))
                },
                iW:2, oG:1, iG:1, jC:0.01f) },

                { (10, 0), new EntityTraits("Dragonfly",      2,  ((8, 0, 3), 1),       //  --> Flesh
                new ColorRange((50, -30, 20), (70, 30, 25), (110, 15, 30)), C:new string[]{ "Animal", "Bug", "Insect" }, L:(2, 0), wT:(0, (0, 0), 0.007132f, 1.5f, (false, (50, 220, 220, 200))),
                iW:1, iA:2, iG:3, tAR:2, mC:0.02f, fIJ:true, tICSO:new HashSet<(int type, int subType)>{ (-2, 0), (-2, 2) }) },




                { (100, 0), new EntityTraits("Anglerfish",      5,  ((8, 0, 3), 1),       //  --> Flesh
                new ColorRange((80, 20, 20), (55, 0, 20), (35, -10, 20)), C:new string[]{ "Animal", "Aquatic", "Fish", "Bioluminescent" }, L:(9, 0),
                tM: new (int segment, bool fromEnd, bool oriented, int angleMod, (int x, int y) pos, (bool isVariation, int? lightRadius, (int a, int r, int g, int b) value)? color)[]
                {   // light part, then eye
                    (2, false, false, 0, (5, 3), (false, 4, (255, 255, 255, 255))), (2, false, false, 0, (0, 2), (false, null, (255, 230, 230, 230)))
                },
                tM2:new ((bool isVariation, int? lightRadius, (int a, int r, int g, int b) value)? color, (int segment, bool fromEnd, (int x, int y) pos)[] array)[]
                {
                    ((true, null, (0, 0, 0, 0)), new (int segment, bool fromEnd, (int x, int y) pos)[]
                    {
                        (0, false, (1, -2)),
                        (0, false, (0, -3)), (0, false, (0, -2)), (0, false, (0, 2)),
                        (1, false, (0, -3)), (1, false, (0, -2)), (1, false, (0, 1)), (1, false, (0, 2)), (1, false, (0, 3)),
                        (2, false, (0, -3)), (2, false, (0, -2)), (2, false, (0, -1)), (2, false, (0, 0)), (2, false, (0, 1)), (2, false, (0, 2)), (2, false, (0, 3)),
                        (3, false, (0, -3)), (3, false, (0, -2)), (3, false, (0, -1)), (3, false, (0, 0)), (3, false, (0, 1)), (3, false, (0, 2)), (3, false, (0, 3)),
                        (4, false, (0, -3)), (4, false, (0, -2)), (4, false, (0, -1)), (4, false, (0, 0)), (4, false, (0, 1)), (4, false, (0, 2)), (4, false, (0, 3)),
                        (5, false, (0, -2)), (5, false, (0, -1)), (5, false, (0, 0)), (5, false, (0, 1)), (5, false, (0, 2)),
                        (6, false, (0, -1)), (6, false, (0, 0)), (6, false, (0, 1)),

                        (2, false, (0, 4)), (2, false, (-1, 5)), (2, false, (-2, 5)), (2, false, (-2, 6)), (2, false, (-1, 7)), (2, false, (0, 7)), (2, false, (1, 7)), (2, false, (2, 7)), (2, false, (3, 6)), (2, false, (4, 5)), (2, false, (5, 4))
                    }),

                    ((true, null, (0, 70, 75, 80)), new (int segment, bool fromEnd, (int x, int y) pos)[]
                    {
                        (0, false, (-1, 0)), (0, false, (0, -1)), (0, false, (1, 1)), (0, false, (2, -1)), // Teeth

                        (5, false, (-1, 3)), (5, false, (0, 3)),
                        (5, false, (-1, -3)), (5, false, (0, -3)),

                        (7, false, (0, 1)), (7, false, (0, 0)), (7, false, (0, -1)),
                        (7, false, (-1, 1)), (7, false, (-1, 2)), (7, false, (-1, 0)), (7, false, (-1, -1)), (7, false, (-1, -2)),
                    })
                },
                tAR:3.1f, tT:true,
                cP:(new (int x, int y)[] { (-6, 5), (-5, 6), (-4, 7), (-3, 7), (-2, 7), (-1, 7), (0, 7), (1, 6), (2, 5), (3, 4) },
                    new (int x, int y)[] { (0, -3), (1, -2), (2, -1), (2, 0), (2, 1), (2, 2), (3, 3), (3, 4), (2, 5), (1, 6), (0, 7) },
                    new (int x, int y)[] { (-6, -1), (-5, -2), (-4, -3), (-3, -3), (-2, -3), (-1, -3), (0, -3), (1, -2), (2, -1) }),
                iW:2, oG:1, iG:1, jC:0.01f) },




                { (200, 0), new EntityTraits("Carnal",          7,  ((8, 0, 3), 1),       //  --> Flesh
                new ColorRange((135, 0, 30), (55, 30, 30), (55, 30, 30)), C:new string[]{ "Sapient", "Undead" },
                iW:1, oW:2, iA:0, oG:1, iG:1, jS:(2, 2.5f), jC:0.1f, RsA:true) },
                { (200, 1), new EntityTraits("Skeletal",        7,  ((8, 1, 3), 1),       //  --> Bone
                new ColorRange((210, 0, 20), (210, 0, 20), (190, 20, 20)), C:new string[]{ "Sapient", "Undead" },
                iW:1, oW:2, iA:0, oG:1, iG:1, jS:(2, 2.5f), jC:0.1f, RsA:true) },

                { (201, 0), new EntityTraits("Nematode",        3,  ((8, 0, 3), 1),       //  --> Flesh
                new ColorRange((210, -20, 30), (210, 20, 30), (235, 0, 30)), C:new string[]{ "Animal", "Amphibious", "Bug", "Worm" }, L:(2, 8),
                dT:new HashSet<(int type, int subType)>{ (4, 0), (4, 1), (4, 2) },
                iW:2, oW:2, iA:0, oG:3, iG:2, RsA:true) },

                { (202, 0), new EntityTraits("Louse",           2,  ((8, 0, 3), 1),       //  --> Flesh
                new ColorRange((160, -10, 30), (180, 10, 30), (200, 10, 30)), C:new string[]{ "Animal", "Bug", "Insect" },
                iW:1, oW:2, iA:0, oG:4, iG:1, oP:1, jS:(1, 1.5f), jC:0.1f) },



                { (300, 0), new EntityTraits("Gingerbread Man", 5,  ((12, 0, 0), 1),      //  --> Gingerbread Tile
                new ColorRange((130, 20, 20), (60, -10, 15), (30, -10, 10)), C:new string[]{ "Sapient", "Sweet" },
                iW:1, oW:2, iA:0, oG:1, iG:1, jS:(2, 2.5f), jC:0.1f, RsA:true) },

                { (301, 0), new EntityTraits("Fluffer",         2,  ((13, 1, 3), 1),      //  --> Cotton candy
                new ColorRange((220, -20, 20), (170, 25, 15), (190, 15, 15)), C:new string[]{ "Animal", "Sweet" }, L:(2, 0), wT:(1, (0, 0), 0.03f, 0.75f, (true, (-150, 40, -20, 15))),
                tM:new (int segment, bool fromEnd, bool oriented, int angleMod, (int x, int y) pos, (bool isVariation, int? lightRadius, (int a, int r, int g, int b) value)? color)[]
                {
                    (0, false, true, 0, (0, 0), (true, null, (0, 0, 0, 0))),
                    (0, false, true, 1, (1, 0), (true, null, (-200, 20, -10, 7))),
                    (0, false, true, 3, (1, 0), (true, null, (-150, 10, -10, 5))),
                    (0, false, true, 4, (1, 0), (true, null, (-200, 40, -20, 15))),
                    (0, false, true, 5, (1, 0), (true, null, (-200, 30, -20, 10))),
                    (0, false, true, 7, (1, 0), (true, null, (-120, 20, -10, 7))),
                    (0, false, true, 0, (1, 0), (true, null, (-170, 40, -20, 15)))
                }, tT:true,
                iW:1, iA:1, iG:3) },
            };

            foreach ((int type, int subType) typeToSet in entityTraitsDict.Keys) { entityTraitsDict[typeToSet].setType(typeToSet); }
        }











        public class PlantStructureFrame
        {
            public (bool x, bool y) directionalFlip;
            public Dictionary<(int x, int y), (int type, int subType)> elementDict;
            public PlantStructureFrame(Dictionary<(int type, int subType), (int x, int y)[]> dict, (bool x, bool y)? dF = null)
            {
                elementDict = new Dictionary<(int type, int subType), (int x, int y)>();
                if (dict is null) { return; }
                foreach ((int type, int subType) key in dict.Keys)
                {
                    foreach ((int x, int y) pos in dict[key]) { elementDict[pos] = key; }
                }
                directionalFlip = dF ?? (true, false);
            }
        }

        public class PlantGrowthRules
        {
            public (int maxLevel, int range) maxGrowth;
            public (float step, bool fromEnd)? maxGrowthParentRelatedVariation;
            public bool offsetMaxGrowthVariation;
            public (float baseValue, float variation) growthSpeedVariationFactor;
            public float? liquidIncreasesMaxGrowth;

            public (int type, int subType) materalToFillWith;
            public ((int type, int subType) material, int threshold, int variation, bool fromEnd)[] fillWithOtherMaterial;
            public ((int type, int subType)[] materials, int variation)? fillWithOtherMaterialPeriodic;
            public (int type, int subType)[] tileContentNeededToGrow;
            public ((int x, int y, bool stopGrowth)[] left, (int x, int y, bool stopGrowth)[] right, (int x, int y, bool stopGrowth)[] down, (int x, int y, bool stopGrowth)[] up)? hindrancePreventionPositions;

            public ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] childrenOnGrowthStart;
            public ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] childrenOnGrowthEnd;
            public ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (float baseValue, float variation)? childMaxGrowthVariation, (float baseValue, float variation)? forceGrowthSpeedVariationFactor, int chance)[] childrenOnGrowthEndSpecial;
            public (((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, int chance)[] array, (int baseValue, int variation) growthLevel, int chance)? growthAbortiveChild;  // LMFAOOOOO
            public ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] childArray;
            public (float baseValue, float variation, float maxGrowthScaling) childOffset;
            public bool mirrorTwinChildren;
            public bool sameChanceForEndChildren;
            public int preventGapsOnChildSpawn;
            public bool loopChild;
            public float? liquidIncreasesChildOffset;
            public bool transmitStickyChildrenOnGrowthEnd;
            public bool doNotApplyGrowthSpeedVariationToChildren;

            public ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped)? startDirection;
            public ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] directionGrowthArray;
            public (float baseValue, float variation, float maxGrowthScaling) dGOffset;
            public bool rotationalDG;
            public bool loopDG;
            public float? liquidIncreasesDGOffset;

            public ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] growthPosModArray;
            public (float baseValue, float variation, float maxGrowthScaling) pMOffset;
            public bool loopPM;
            public float? liquidIncreasesPMOffset;

            public ((int left, int right, int up, int down) width, (bool x, bool y, bool independant) canBeFlipped)? startElementWidening;
            public (((int left, int right, int up, int down) width, (bool x, bool y, bool independant) canBeFlipped)?, (int frame, int range) changeFrame)[] elementWideningArray;
            public (float baseValue, float variation, float maxGrowthScaling) eWoffset;
            public bool loopEW;
            public float? liquidIncreasesEWOffset;

            public bool preventGaps;

            // Stuff for plantElements that are propagative (like Mold and Moss)
            public bool isPropagativeGrowth;
            public bool canPropagateDiagonally;
            public (int type, int subType)? tileToConvertToPropagative;
            public ((int x, int y) pos, int state)? requiredTileStateToPropagate;   // 0 air, 1 liquid, 2 solid
            public ((int x, int y) pos, (int type, int subType) tile)[] requiredTilesToPropagate;   // Not yet implemented !

            public PlantGrowthRules((int type, int subType) t, ((int type, int subType) material, int threshold, int variation, bool fromEnd)[] fWOM = null,
                ((int type, int subType)[] materials, int variation)? fWOMP = null, (int type, int subType)[] tCNTG = null,
                (int frame, int range)? mG = null, (float step, bool fromEnd)? mGPRV = null, bool oMGV = false, (float baseValue, float variation)? gSVF = null, float? lIMG = null,
                ((int x, int y, bool stopGrowth)[] left, (int x, int y, bool stopGrowth)[] right, (int x, int y, bool stopGrowth)[] down, (int x, int y, bool stopGrowth)[] up)? hPP = null,
                ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] cOGS = null,
                ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] cOGE = null,                                                                               //   pGOCS 0 -> not prevent, 1 -> prevent gaps but allow diagonal, 2 -> prevent gaps including diagonal linkage
                ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (float baseValue, float variation)? childMaxGrowthVariation, (float baseValue, float variation)? forceGrowthSpeedVariationFactor, int chance)[] cOGESp = null,
                (((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, int chance)[] array, (int baseValue, int variation) growthLevel, int chance)? gAC = null,
                ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] C = null, (float baseValue, float variation, float maxGrowthScaling)? cO = null, bool lC = false, float? lICO = null, int pGOCS = 0, bool tSCOGE = false, bool dNAGSVTC = false, bool sCFEC = false, bool mTC = false,    // O O OOOO I. WANT A HEN-
                ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped)? sD = null,
                ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] DG = null, (float baseValue, float variation, float maxGrowthScaling)? dGO = null, bool rDG = false, bool lDG = false, float? lIDGO = null,
                ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] PM = null, (float baseValue, float variation, float maxGrowthScaling)? pMO = null, bool lPM = false, float? lIPMO = null,
                ((int left, int right, int up, int down) width, (bool x, bool y, bool independant) canBeFlipped)? sEW = null,
                (((int left, int right, int up, int down) width, (bool x, bool y, bool independant) canBeFlipped)?, (int frame, int range) changeFrame)[] EW = null, (float baseValue, float variation, float maxGrowthScaling)? eWO = null, bool lEW = false, float? lIEWO = null,
                bool pG = true, bool iPG = false, bool cPD = false, (int type, int subType)? tTCTP = null, ((int x, int y) pos, int state)? rTSTP = null, ((int x, int y) pos, (int type, int subType) tile)[] rTTP = null)
            {
                maxGrowth = mG ?? (5, 0);
                maxGrowthParentRelatedVariation = mGPRV;
                offsetMaxGrowthVariation = oMGV;
                growthSpeedVariationFactor = gSVF ?? (1, 0);
                liquidIncreasesMaxGrowth = lIMG;

                materalToFillWith = t;
                fillWithOtherMaterial = fWOM;
                fillWithOtherMaterialPeriodic = fWOMP;
                tileContentNeededToGrow = tCNTG;
                hindrancePreventionPositions = hPP;

                childrenOnGrowthStart = cOGS;
                childrenOnGrowthEnd = cOGE;
                childrenOnGrowthEndSpecial = cOGESp;
                growthAbortiveChild = gAC;
                childArray = C;
                childOffset = cO ?? (0, 0, 0);
                mirrorTwinChildren = mTC;
                sameChanceForEndChildren = sCFEC;
                preventGapsOnChildSpawn = pGOCS;
                loopChild = lC;
                liquidIncreasesChildOffset = lICO;
                transmitStickyChildrenOnGrowthEnd = tSCOGE;
                doNotApplyGrowthSpeedVariationToChildren = dNAGSVTC;

                startDirection = sD;
                directionGrowthArray = DG;
                dGOffset = dGO ?? (0, 0, 0);
                rotationalDG = rDG;
                loopDG = lDG;
                liquidIncreasesDGOffset = lIDGO;

                growthPosModArray = PM;
                pMOffset = pMO ?? (0, 0, 0);
                loopPM = lPM;
                liquidIncreasesPMOffset = lIPMO;

                startElementWidening = sEW;
                elementWideningArray = EW;
                eWoffset = eWO ?? (0, 0, 0);
                loopEW = lEW;
                liquidIncreasesEWOffset = lIEWO;

                preventGaps = pG;

                isPropagativeGrowth = iPG;
                canPropagateDiagonally = cPD;
                tileToConvertToPropagative = tTCTP;
                requiredTileStateToPropagate = rTSTP;
                requiredTilesToPropagate = rTTP;
            }
        }
        public static Dictionary<string, ((int x, int y, bool stopGrowth)[] left, (int x, int y, bool stopGrowth)[] right, (int x, int y, bool stopGrowth)[] down, (int x, int y, bool stopGrowth)[] up)> fHPP = new Dictionary<string, ((int x, int y, bool stopGrowth)[] left, (int x, int y, bool stopGrowth)[] right, (int x, int y, bool stopGrowth)[] down, (int x, int y, bool stopGrowth)[] up)>
        {
            { "Leaves", (new (int x, int y, bool stopGrowth)[]{ (-1, -2, false), (-2, -1, true), (-2, 0, true), (-2, 1, true), (-1, 2, false) }, new (int x, int y, bool stopGrowth)[]{ (1, -2, false), (2, -1, true), (2, 0, true), (2, 1, true), (1, 2, false) }, new (int x, int y, bool stopGrowth)[]{ (-2, -1, false), (-1, -2, true), (0, -2, true), (1, -2, true), (2, -1, false) }, new (int x, int y, bool stopGrowth)[]{ (-2, 1, false), (-1, 2, true), (0, 2, true), (1, 2, true), (2, 1, false) }) },
            { "LeavesMangrove", (new (int x, int y, bool stopGrowth)[]{ (-1, 0, true), (-3, 1, true), (-3, 2, true), (-2, 3, true) }, new (int x, int y, bool stopGrowth)[]{ (1, 0, true), (3, 1, true), (3, 2, true), (2, 3, true) }, new (int x, int y, bool stopGrowth)[]{ (-3, 1, false), (-2, 1, true), (-1, 0, true), (0, 0, true), (1, 0, true), (2, 1, true), (3, 1, false) }, new (int x, int y, bool stopGrowth)[]{ (-3, 2, false), (-2, 3, true), (-1, 3, true), (0, 3, true), (1, 3, true), (2, 3, true), (3, 2, false) }) },
            { "Fire", (new (int x, int y, bool stopGrowth)[]{ (-1, 1, true), (-1, 2, true), (-1, 3, true), (-1, 4, true) }, new (int x, int y, bool stopGrowth)[]{ (1, 1, true), (1, 2, true), (1, 3, true), (1, 4, true) }, new (int x, int y, bool stopGrowth)[]{ (-1, 0, true), (0, 0, true), (1, 0, true) }, new (int x, int y, bool stopGrowth)[]{ (-1, 4, true), (0, 4, true), (1, 4, true) }) },

            { "Side1Gap", (new (int x, int y, bool stopGrowth)[]{ (-1, 0, true) }, new (int x, int y, bool stopGrowth)[]{ (1, 0, true) }, null, null) },

            { "Up1Gap", (null, null, null, new (int x, int y, bool stopGrowth)[]{ (0, 1, true) }) },
            { "Up2Gap", (null, null, null, new (int x, int y, bool stopGrowth)[]{ (0, 2, true) }) },
            { "Up3Gap", (null, null, null, new (int x, int y, bool stopGrowth)[]{ (0, 3, true) }) },
            { "Up3GapX3Gap", (null, null, null, new (int x, int y, bool stopGrowth)[]{ (-1, 3, true), (0, 3, true), (1, 3, true) }) },
            { "Up4Gap", (null, null, null, new (int x, int y, bool stopGrowth)[]{ (0, 4, true) }) },
            { "Up5Gap", (null, null, null, new (int x, int y, bool stopGrowth)[]{ (0, 5, true) }) },
            { "Up6Gap", (null, null, null, new (int x, int y, bool stopGrowth)[]{ (0, 6, true) }) },
            { "Up7Gap", (null, null, null, new (int x, int y, bool stopGrowth)[]{ (0, 7, true) }) },
            { "Up8Gap", (null, null, null, new (int x, int y, bool stopGrowth)[]{ (0, 8, true) }) },
            { "Up9Gap", (null, null, null, new (int x, int y, bool stopGrowth)[]{ (0, 9, true) }) },
            { "Up10Gap", (null, null, null, new (int x, int y, bool stopGrowth)[]{ (0, 10, true) }) },
            { "Up10GapX7Gap", (null, null, null, new (int x, int y, bool stopGrowth)[]{ (-3, 10, true), (-2, 10, true), (-1, 10, true), (0, 10, true), (1, 10, true), (2, 10, true), (3, 10, true) }) },
            { "Up11Gap", (null, null, null, new (int x, int y, bool stopGrowth)[]{ (0, 11, true) }) },
            { "Up12Gap", (null, null, null, new (int x, int y, bool stopGrowth)[]{ (0, 12, true) }) },

            { "Y12GapX7Gap", (new (int x, int y, bool stopGrowth)[]{ (-8, 0, true) }, new (int x, int y, bool stopGrowth)[]{ (8, 0, true) }, new (int x, int y, bool stopGrowth)[]{ (0, -12, true) }, new (int x, int y, bool stopGrowth)[]{ (0, 12, true) }) },

            { "Down1Gap", (null, null, new (int x, int y, bool stopGrowth)[]{ (0, -1, true) }, null) },
            { "Down2Gap", (null, null, new (int x, int y, bool stopGrowth)[]{ (0, -2, true) }, null) },
            { "Down3Gap", (null, null, new (int x, int y, bool stopGrowth)[]{ (0, -3, true) }, null) },
            { "Down4Gap", (null, null, new (int x, int y, bool stopGrowth)[]{ (0, -4, true) }, null) },
        };
        public class PlantElementTraits : BaseTraits
        {
            new public (int type, int subType, int subSubType) type;
            public bool isRegenerative;
            public (int maxLevel, int range) maxGrowth;
            public (float step, bool fromEnd)? maxGrowthParentRelatedVariation;
            public ((int x, int y) pos, (bool x, bool y) flip)? isSticky;

            public bool isClimbable;

            public OneAnimation animation;
            public ((int frame, int range) changeFrame, PlantStructureFrame frame)[] frames;
            public ((int type, int subType, int subSubType) plantElement, (int x, int y) offset, int chance)? deathChild;
            public PlantGrowthRules plantGrowthRules;
            public (int type, int subType, int subSubType)? transitionToOtherPlantElementOnGrowthEnd;

            public ((int x, int y) pos, (bool x, bool y) baseDirectionFlip)[] requiredEmptyTiles;
            public ((int x, int y) pos, (int type, int subType) type, (bool x, bool y) baseDirectionFlip)[] specificRequiredEmptyTiles;

            public bool forceLightAtPos;
            public int lightRadius;
            public (int type, int subType) lightElement;
            public ((int type, int subType) type, ColorRange colorRange)[] colorOverrideArray;  // If specific PlantElement has different color from the one in the whole Plant. If colorRange is null, it will take the colorRange of the motherPlant, but with a different range due to see (so variations of color in different leaves for example)
            public bool ignoreFPH;
            public bool ignoreFPS;

            public HashSet<(int type, int subType)> materialsPresent;
            public PlantElementTraits(string namee, ((int x, int y) pos, (bool x, bool y) flip)? stick = null, (int maxLevel, int range)? fMG = null, (float step, bool fromEnd)? mGPRV = null, OneAnimation anm = null,
                ((int frame, int range) changeFrame, PlantStructureFrame frame)[] framez = null, ((int type, int subType, int subSubType) plantElement,
                (int x, int y) offset, int chance)? dC = null, PlantGrowthRules pGR = null, ((int x, int y) pos, (bool x, bool y) baseDirectionFlip)[] rET = null,
                ((int x, int y) pos, (int type, int subType) type, (bool x, bool y) baseDirectionFlip)[] sRET = null, ((int type, int subType) type, ColorRange colorRange)[] cOverride = null, bool iFPH = false, bool iFPS = false,
                bool isReg = false, bool fLAP = false, int lR = 0, (int type, int subType)? lE = null, bool iC = false, (int type, int subType, int subSubType)? tTOPEOGE = null)
            {
                name = namee;
                isRegenerative = isReg;
                isSticky = stick;

                isClimbable = iC;

                animation = anm;
                frames = framez;
                deathChild = dC;
                plantGrowthRules = pGR;
                transitionToOtherPlantElementOnGrowthEnd = tTOPEOGE;

                requiredEmptyTiles = rET;
                specificRequiredEmptyTiles = sRET;

                forceLightAtPos = fLAP;
                lightRadius = lR;
                lightElement = lE ?? (0, 0);
                colorOverrideArray = cOverride;
                ignoreFPH = iFPH;
                ignoreFPS = iFPS;

                materialsPresent = new HashSet<(int type, int subType)>();

                if (plantGrowthRules != null)
                {
                    maxGrowth = fMG ?? plantGrowthRules.maxGrowth;  // fMG is forceMaxGrowth
                    maxGrowthParentRelatedVariation = mGPRV ?? plantGrowthRules.maxGrowthParentRelatedVariation;
                    materialsPresent.Add(plantGrowthRules.materalToFillWith);
                    if (plantGrowthRules.fillWithOtherMaterial != null) { foreach (((int type, int subType) material, int threshold, int variation, bool fromEnd) item in plantGrowthRules.fillWithOtherMaterial) { materialsPresent.Add(item.material); } }
                }
                else if (frames != null)
                {
                    maxGrowth = fMG ?? (framez.Length, 0);  // fMG is forceMaxGrowth
                    maxGrowthParentRelatedVariation = mGPRV;
                    foreach (((int frame, int range) changeFrame, PlantStructureFrame frame) frame in frames)
                    {
                        foreach ((int type, int subType) material in frame.frame.elementDict.Values) { materialsPresent.Add(material); }
                    }
                }
                else { maxGrowth = fMG ?? (5, 0); }     // fMG is forceMaxGrowth
            }
            public void setType((int type, int subType, int subSubType) typeToSet) { type = typeToSet; }
        }
        public static ((int frame, int range) changeFrame, PlantStructureFrame frame)[] makeStructureFrameArray((int type, int subType)[] types, string fileName, int amountOfFrames, (int frame, int range)[] frameChange = null)
        {
            fileName = findSpritesPath(true) + $"\\{fileName}";
            turnPngIntoStringFromFilepath(fileName);
            fileName += ".txt";
            using (StreamReader f = new StreamReader(fileName)) { fileName = f.ReadToEnd(); }

            if (amountOfFrames < 1 || types == null || types.Length == 0) { return null; }    // ERROR ERROR ! ! ! ! !!
            Bitmap motherBitmap = makeBitmapFromContentString(fileName);
            Bitmap[] frames = slice(motherBitmap, amountOfFrames, 1);
            foreach (Bitmap bitmap in frames) { bitmap.RotateFlip(RotateFlipType.RotateNoneFlipY); }
            PlantStructureFrame[] plantStructureFrames = new PlantStructureFrame[amountOfFrames];
            Dictionary<Color, (int type, int subType)> typesDict = new Dictionary<Color, (int type, int subType)>();
            int typesIdx = 0;
            int width = frames[0].Width;
            int height = frames[0].Height;
            if (width % 2 == 0 || height % 2 == 0) { return null; }
            int offsetX = -((width - 1) / 2);
            int offsetY = -((height - 1) / 2);
            Color currentColor;
            for (int k = 0; k < frames.Length; k++)
            {
                Bitmap currentBitmap = frames[k];
                Dictionary<(int type, int subType), List<(int x, int y)>> dictoListo = new Dictionary<(int type, int subType), List<(int x, int y)>>();
                for (int i = 0; i < width; i++)
                {
                    for (int j = 0; j < height; j++)
                    {
                        currentColor = getPixelButFaster(currentBitmap, (i, j));
                        if (currentColor.A == 0) { continue; }
                        if (!typesDict.ContainsKey(currentColor))
                        {
                            if (typesIdx >= types.Length) { typesDict.Add(currentColor, (0, 0)); }
                            else { typesDict.Add(currentColor, types[typesIdx]); }
                            typesIdx++;
                        }
                        addToDictOfLists(dictoListo, (typesDict[currentColor], (i + offsetX, j + offsetY)));
                    }
                }
                Dictionary<(int type, int subType), (int x, int y)[]> dictoArrayo = new Dictionary<(int type, int subType), (int x, int y)[]>();
                foreach ((int type, int subType) key in dictoListo.Keys) { dictoArrayo[key] = dictoListo[key].ToArray(); }
                plantStructureFrames[k] = new PlantStructureFrame(dictoArrayo);
            }

            ((int frame, int range) changeFrame, PlantStructureFrame frame)[] arrayo = new ((int frame, int range) changeFrame, PlantStructureFrame frame)[amountOfFrames];
            if (frameChange is null) { for (int i = 0; i < amountOfFrames; i++) { arrayo[i] = ((1, 0), plantStructureFrames[i]); } }
            else if (frameChange.Length != amountOfFrames) { throw new Exception("Error in creation of StructureFrameArray ! Frame array and frameChange array had different lengths !"); }
            else { for (int i = 0; i < amountOfFrames; i++) { arrayo[i] = (frameChange[i], plantStructureFrames[i]); } }
            return arrayo;
        }
        public static PlantElementTraits getPlantElementTraits((int type, int subType, int subSubType) plantType) { return plantElementTraitsDict.ContainsKey(plantType) ? plantElementTraitsDict[plantType] : plantElementTraitsDict[(-1, 0, 0)]; }

        public static Dictionary<(int type, int subType, int subSubType), PlantElementTraits> plantElementTraitsDict;
        public static void makePlantElementTraitsDict()
        {
            plantElementTraitsDict = new Dictionary<(int type, int subType, int subSubType), PlantElementTraits>()
            {
                { (-1, 0, 0), new PlantElementTraits("Error",
                pGR:new PlantGrowthRules(t:(0, 0), mG:(8, 4),
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[]{ ((1, 0), (true, false, false), (3, 3), 66) }
                )) },

                
                //(0, 0, x) are elements shared between many plants. Since (0, 0, 0) is just normal grass it has no flowers and branches

                { (0, 0, 1), new PlantElementTraits("PlusFlower",
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0), (2, 1) }, "PlusFlower", 4)
                ) },
                { (0, 0, 2), new PlantElementTraits("PlusFlowerSticky", stick:((0, 0), (false, false)),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0), (2, 1) }, "PlusFlower", 4)
                ) },
                { (0, 0, 3), new PlantElementTraits("CrossFlower",
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0), (2, 1) }, "CrossFlower", 4)
                ) },
                { (0, 0, 4), new PlantElementTraits("CrossFlowerSticky", stick:((0, 0), (false, false)),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0), (2, 1) }, "CrossFlower", 4)
                ) },

                
                // NAMING CONVENTIONS :
                // (t, st, 0) Stem/Base thing
                // (t, st, -x) branches
                // (t, st, x) fruits/leaves/ending parts

                { (0, 0, 0), new PlantElementTraits("GrassStem",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(2, 4), hPP:fHPP["Up1Gap"],
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, true), (2, 1), 100) },
                    lPM:true
                )) },

                { (0, 1, 0), new PlantElementTraits("WheatStem",  rET:(from number in Enumerable.Range(0, 6) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(4, 2), hPP:fHPP["Up2Gap"],
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[]{ ((0, 1, 1), 0, (0, 0), 0, 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (2, 1), 50), ((1, 0), (true, false, false), (2, 0), 75) }
                )) },
                { (0, 1, 1), new PlantElementTraits("WheatGrain",
                pGR:new PlantGrowthRules(t:(1, 4), mG:(2, 0))) },

                { (0, 2, 0), new PlantElementTraits("CortaderiaStem", rET:(from number in Enumerable.Range(0, 14) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(11, 5), hPP:fHPP["Up7Gap"],
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((0, 2, 1), 2, (0, 0), 0, (1, 1), 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (5, 2), 60) }
                )) },
                { (0, 2, 1), new PlantElementTraits("CortaderiaFlower", stick:((0, 1), (false, false)), fMG:(5, 2),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0), (2, 1) }, "CortaderiaFlower", 8)
                ) },

                { (0, 3, 0), new PlantElementTraits("RedGlasswortStem",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(1, 2), hPP:fHPP["Up1Gap"] )) },

                { (0, 4, 0), new PlantElementTraits("FeatherGrassStem",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(4, 2), hPP:fHPP["Up1Gap"],
                    fWOM:new ((int type, int subType) material, int threshold, int variation, bool fromEnd)[]{ ((1, -3), 3, 0, true), ((1, -2), 2, 0, true), ((1, -1), 1, 0, true) },
                    DG:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 1), (false, false, false), (3, 1), 100), ((1, 0), (false, false, false), (1, 1), 100) }
                )) },

                { (0, 5, 0), new PlantElementTraits("BigBluestemBase", rET:(from number in Enumerable.Range(0, 12) select ((0, number), (true, false))).ToArray(), sRET:new ((int x, int y) pos, (int type, int subType) type, (bool x, bool y) baseDirectionFlip)[] { ((0, 1), (0, 0), (true, false)) },
                pGR:new PlantGrowthRules(t:(1, 1), mG:(0, 0), hPP:fHPP["Up1Gap"],
                    cOGESp:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (float baseValue, float variation)? childMaxGrowthVariation, (float baseValue, float variation)? forceGrowthSpeedVariationFactor, int chance)[] { ((0, 5, -1), 0, (0, 0), 0, null, (10, 0), 90), ((0, 5, -1), 5, (-1, 0), 0, (-1, 0), (10, 0), 75), ((0, 5, -1), 5, (1, 0), 0, (-1, 0), (10, 0), 65), ((0, 5, -1), 5, (-1, 0), 0, (-2, 0), null, 45), ((0, 5, -1), 5, (1, 0), 0, (-2, 0), null, 35),    ((0, 5, -2), 0, (0, 0), 0, null, (3, 7), 100), ((0, 5, -2), 7, (-1, 0), 0, (-1, 0), null, 90), ((0, 5, -2), 7, (1, 0), 0, (-1, 0), null, 90), ((0, 5, -2), 5, (-1, 0), 0, (-2, 0), null, 75), ((0, 5, -2), 5, (1, 0), 0, (-2, 0), null, 75) }
                )) },
                { (0, 5, -1), new PlantElementTraits("BigBluestemStem",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(7, 2), sD:((0, 1), (true, false, true)), hPP:fHPP["Up1Gap"],
                    fWOM:new ((int type, int subType) material, int threshold, int variation, bool fromEnd)[]{ ((1, -1), 2, 1, true) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (2, 1), 90) }
                ), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((65, 5, 15), (90, -5, 15), (77, 0, 15))) }) },
                { (0, 5, -2), new PlantElementTraits("BigBluestemLeaf",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(4, 2), sD:((0, 1), (true, false, true)), hPP:fHPP["Up1Gap"],
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, true, false), (1, 2), 100), ((1, 0), (true, true, false), (1, 0), 100), ((1, 0), (true, true, false), (1, 1), 75) },
                    rDG:true,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 1), 75) }
                ), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), null) }) },

                { (0, 6, 0), new PlantElementTraits("SwitchgrassBase", rET:(from number in Enumerable.Range(0, 12) select ((0, number), (true, false))).ToArray(), sRET:new ((int x, int y) pos, (int type, int subType) type, (bool x, bool y) baseDirectionFlip)[] { ((0, 1), (0, 0), (true, false)) },
                pGR:new PlantGrowthRules(t:(1, 1), mG:(0, 0), hPP:fHPP["Up1Gap"],
                    cOGESp:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (float baseValue, float variation)? childMaxGrowthVariation, (float baseValue, float variation)? forceGrowthSpeedVariationFactor, int chance)[] { ((0, 6, -1), 0, (0, 0), 0, null, (10, 0), 25), ((0, 6, -1), 5, (-1, 0), 0, (-1, 0), (10, 0), 90), ((0, 6, -1), 5, (1, 0), 0, (-1, 0), (10, 0), 75), ((0, 6, -1), 5, (-1, 0), 0, (-2, 0), null, 35), ((0, 6, -1), 5, (1, 0), 0, (-2, 0), null, 15),    ((0, 6, -2), 0, (0, 0), 0, null, (3, 7), 100), ((0, 6, -2), 5, (-1, 0), 0, null, (1, 2), 90), ((0, 6, -2), 5, (1, 0), 0, null, (1, 2), 90), ((0, 6, -2), 5, (-1, 0), 0, null, null, 70), ((0, 6, -2), 5, (1, 0), 0, null, null, 50) }
                )) },
                { (0, 6, -1), new PlantElementTraits("SwitchgrassStem",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(5, 2), sD:((0, 1), (true, false, true)), hPP:fHPP["Up1Gap"],
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((0, 6, 1), 0, (0, 1), 0, 100 ) }
                ), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((65, 0, 15), (95, 0, 15), (50, -10, 10))) }) },
                { (0, 6, -2), new PlantElementTraits("SwitchgrassLeaf",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(3, 2), sD:((0, 1), (true, false, true)), hPP:fHPP["Up1Gap"],
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 1), 100) }
                ), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), null) }) },
                { (0, 6, 1), new PlantElementTraits("SwitchgrassFlower", stick:((0, 1), (false, false)), fMG:(1, 3),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0), (1, -1) }, "SwitchgrassFlower", 5),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((170, -5, 15), (150, 0, 15), (130, 10, 15))), ((1, -1), new ColorRange((140, -5, 15), (120, 0, 15), (105, 10, 15))) }
                ) },

                { (0, 7, 0), new PlantElementTraits("WoodgrassBase", rET:(from number in Enumerable.Range(0, 12) select ((0, number), (true, false))).ToArray(), sRET:new ((int x, int y) pos, (int type, int subType) type, (bool x, bool y) baseDirectionFlip)[] { ((0, 1), (0, 0), (true, false)) },
                pGR:new PlantGrowthRules(t:(1, 1), mG:(0, 0), hPP:fHPP["Up1Gap"],
                    cOGESp:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (float baseValue, float variation)? childMaxGrowthVariation, (float baseValue, float variation)? forceGrowthSpeedVariationFactor, int chance)[] { ((0, 7, -1), 0, (0, 0), 0, null, null, 100), ((0, 7, -1), 5, (-1, 0), 0, null, null, 95), ((0, 7, -1), 5, (1, 0), 0, null, null, 90), ((0, 7, -1), 5, (-2, 0), 0, null, null, 80), ((0, 7, -1), 5, (2, 0), 0, null, null, 70), ((0, 7, -1), 5, (-3, 0), 0, (-1, 0), null, 35), ((0, 7, -1), 5, (3, 0), 0, (-1, 0), null, 10),    ((0, 7, -2), 0, (0, 0), 0, null, (3, 7), 50), ((0, 7, -2), 5, (-1, 0), 0, null, (1, 2), 40), ((0, 7, -2), 5, (1, 0), 0, null, (1, 2), 40), ((0, 7, -2), 5, (-2, 0), 0, null, null, 80), ((0, 7, -2), 5, (2, 0), 0, null, null, 80), ((0, 7, -2), 5, (-3, 0), 0, null, null, 20), ((0, 7, -2), 5, (3, 0), 0, null, null, 20) }
                )) },
                { (0, 7, -1), new PlantElementTraits("WoodgrassStem",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(5, 2), sD:((0, 1), (true, false, true)), hPP:fHPP["Up1Gap"],
                    fWOM:new ((int type, int subType) material, int threshold, int variation, bool fromEnd)[]{ ((1, -1), 2, 0, true) }
                ), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), null), ((1, -1), null) }) },
                { (0, 7, -2), new PlantElementTraits("WoodgrassLeaf",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(2, 2), sD:((0, 1), (true, false, true)), hPP:fHPP["Up1Gap"],
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 1), 100) }
                ), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((40, 0, 15), (70, 5, 15), (55, -5, 15))) }) },

                { (0, 8, 0), new PlantElementTraits("VetiverBase", rET:(from number in Enumerable.Range(0, 12) select ((0, number), (true, false))).ToArray(), sRET:new ((int x, int y) pos, (int type, int subType) type, (bool x, bool y) baseDirectionFlip)[] { ((0, 1), (0, 0), (true, false)) },
                pGR:new PlantGrowthRules(t:(1, 1), mG:(0, 0), hPP:fHPP["Up1Gap"],
                    cOGESp:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (float baseValue, float variation)? childMaxGrowthVariation, (float baseValue, float variation)? forceGrowthSpeedVariationFactor, int chance)[] { ((0, 8, -1), 0, (0, 0), 0, null, (10, 0), 100), ((0, 8, -1), 7, (-1, 0), 0, null, (2, 0), 65), ((0, 8, -1), 7, (1, 0), 0, null, (2, 0), 55), ((0, 8, -1), 7, (-1, 0), 0, null, null, 75), ((0, 8, -1), 7, (1, 0), 0, null, null, 85),    ((0, 8, -2), 0, (0, 0), 0, null, (3, 7), 75), ((0, 8, -2), 7, (-1, 0), 0, null, (1, 2), 75), ((0, 8, -2), 7, (1, 0), 0, null, (1, 2), 75), ((0, 8, -2), 5, (-1, 0), 0, null, null, 75), ((0, 8, -2), 5, (1, 0), 0, null, null, 75) }
                )) },
                { (0, 8, -1), new PlantElementTraits("VetiverStem",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(6, 2), sD:((0, 1), (true, false, true)), hPP:fHPP["Up1Gap"],
                    fWOM:new ((int type, int subType) material, int threshold, int variation, bool fromEnd)[]{ ((1, -1), 2, 0, true) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 0), 100), ((1, 0), (true, false, false), (2, 0), 100) }
                ), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), null), ((1, -1), null) }) },
                { (0, 8, -2), new PlantElementTraits("VetiverLeaf",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(3, 1), sD:((0, 1), (true, false, true)), hPP:fHPP["Up1Gap"],
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 1), 100) }
                ), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((65, 0, 15), (90, 10, 15), (50, -10, 15))) }) },


                { (1, 0, 0), new PlantElementTraits("TulipSuaveStem", rET:(from number in Enumerable.Range(0, 6) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(2, 1), hPP:fHPP["Up3GapX3Gap"],
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((1, 0, 1), 0, (0, 0), 0, (1, 0), 100) }
                )) },
                { (1, 0, 1), new PlantElementTraits("TulipSuaveFlower", stick:((0, 1), (false, false)),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0), (2, 1) }, "TulipSuaveFlower", 5)
                ) },

                { (1, 1, 0), new PlantElementTraits("AlliumStem", rET:(from number in Enumerable.Range(0, 7) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(3, 2), hPP:fHPP["Up4Gap"],
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((1, 1, 1), 0, (0, 0), 0, (1, 1), 100) }
                )) },
                { (1, 1, 1), new PlantElementTraits("AlliumFlower", stick:((0, 1), (false, false)),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0), (2, 1) }, "AlliumFlower", 8)
                ) },

                { (1, 2, 0), new PlantElementTraits("BigFlowerStem", rET:(from number in Enumerable.Range(0, 12) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(8, 4), hPP:fHPP["Up4Gap"],
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((1, 2, 1), 0, (0, 0), 0, (1, 1), 100) }
                )) },
                { (1, 2, 1), new PlantElementTraits("BigFlower", stick:((0, 1), (false, false)),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0), (2, 1) }, "BigFlower", 7)
                ) },

                { (1, 3, 0), new PlantElementTraits("BluebellStem", rET:(from number in Enumerable.Range(0, 12) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(3, 3), hPP:fHPP["Up1Gap"],
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((1, 3, 1), 0, (1, 0), 0, 35) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((1, 3, 1), 0, (0, -1), 0, (1, 0), 100), ((1, 3, 1), 0, (0, 0), 0, (0, 0), 50) },
                    cO:(2, 0, 0), lC:true,
                    DG:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 1), (true, false, false), (2, 1), 100), ((1, 0), (true, false, false), (1, 2), 100) },
                    dGO:(-1.5f, 0, 0.5f)
                )) },
                { (1, 3, 1), new PlantElementTraits("BluebellFlower",
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0) }, "SinglePixel", 1),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((2, 0), null) }) },

                { (1, 4, 0), new PlantElementTraits("DragonsMouthOrchidStem", rET:(from number in Enumerable.Range(0, 3) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(1, 1), hPP:fHPP["Up2Gap"],
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((1, 4, 1), 0, (0, 1), 0, 100) }
                )) },
                { (1, 4, 1), new PlantElementTraits("DragonsMouthOrchidFlower",
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0) }, "SinglePixel", 1)
                ) },

                { (1, 5, 0), new PlantElementTraits("RosePogoniaStem", rET:(from number in Enumerable.Range(0, 4) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(2, 1), hPP:fHPP["Up2Gap"],
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((1, 5, 1), 0, (0, 1), 0, 100) }
                )) },
                { (1, 5, 1), new PlantElementTraits("RosePogoniaFlower",
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0) }, "SinglePixel", 1)
                ) },

                { (1, 6, 0), new PlantElementTraits("SmallWhiteLadysSlipperStem", rET:(from number in Enumerable.Range(0, 3) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(0, 1), hPP:fHPP["Up2Gap"],
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((1, 6, 1), 0, (0, 1), 0, 100) }
                )) },
                { (1, 6, 1), new PlantElementTraits("SmallWhiteLadysSlipperFlower",
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0) }, "SinglePixel", 1)
                ) },

                { (1, 7, 0), new PlantElementTraits("PoisonFlagStem", rET:(from number in Enumerable.Range(0, 6) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(3, 2), hPP:fHPP["Up2Gap"],
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[]{ ((1, 7, 1), 0, (0, 1), 0, 100) },
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((1, 7, -1), 5, (-1, 0), 0, 65 ), ((1, 7, -1), 5, (1, 0), 0, 35 ) },
                    lC:true, lICO:1,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (2, 1), 10), ((1, 0), (true, false, false), (3, 2), 60) }
                )) },
                { (1, 7, -1), new PlantElementTraits("PoisonFlagLeaf",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(2, 1), sD:((0, 1), (true, false, false)), hPP:fHPP["Up1Gap"],
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 1), 100), }
                ), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), null) }) },
                { (1, 7, 1), new PlantElementTraits("PoisonFlagFlower",
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0) }, "SinglePixel", 1)
                ) },

                { (1, 8, 0), new PlantElementTraits("GoldenrodStem", rET:(from number in Enumerable.Range(0, 12) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(5, 3), hPP:fHPP["Up4Gap"],
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((1, 8, 3), 0, (0, 1), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((1, 8, 1), 5, (-1, 0), 0, (0, 0), 100), ((1, 8, 1), 5, (1, 0), 0, (0, 0), 100),     ((1, 8, 2), 5, (-1, 0), 0, (1, 0), 100), ((1, 8, 2), 5, (1, 0), 0, (1, 0), 50),   ((1, 8, -1), 5, (-1, 1), 0, (0, 0), 100), ((1, 8, -1), 5, (1, 1), 0, (1, 0), 75),   ((1, 8, 4), 5, (-1, 1), 0, (1, 0), 100), ((1, 8, 4), 5, (1, 1), 0, (1, 0), 100), ((1, 8, 4), 5, (-1, 1), 0, (1, 0), 100), ((1, 8, 4), 5, (1, 1), 0, (1, 0), 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (2, 1), 35) }
                )) },
                { (1, 8, -1), new PlantElementTraits("GoldenrodBranch",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(1, 0),
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((1, 8, 4), 5, (1, 1), 0, 100) }
                )) },
                { (1, 8, 1), new PlantElementTraits("GoldenrodLeaf", fMG:(1, 0),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0) }, "LongHorizontalBar", 10),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((110, -5, 15), (135, -5, 15), (55, 10, 10))) }) },
                { (1, 8, 2), new PlantElementTraits("GoldenrodLeafShort",
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0) }, "SinglePixel", 1),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((110, -5, 15), (135, -5, 15), (55, 10, 10))) }) },
                { (1, 8, 3), new PlantElementTraits("GoldenrodFlowerVertical", fMG:(1, 1),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0) }, "LongVerticalBar", 10),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((2, 0), null) }) },
                { (1, 8, 4), new PlantElementTraits("GoldenrodFlowerShort",
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0) }, "SinglePixel", 1),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((2, 0), null) }) },

                { (1, 9, 0), new PlantElementTraits("WildSageStem",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(5, 2), hPP:fHPP["Up1Gap"],
                    fWOM:new ((int type, int subType) material, int threshold, int variation, bool fromEnd)[]{ ((2, 0), 3, 1, true) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (2, 1), 45), }
                )) },

                { (1, 10, 0), new PlantElementTraits("NoddingSageStem",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(4, 2), hPP:fHPP["Up1Gap"],
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[]{ ((1, 10, 1), 1, (1, 0), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((1, 10, 1), 1, (1, 0), 0, (2, 0), 50), ((1, 10, 1), 1, (-1, 0), 0, (1, 1), 90) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (2, 1), 35), }
                )) },
                { (1, 10, 1), new PlantElementTraits("NoddingSageFlower", fMG:(1, 2),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0) }, "NoddingSageFlower", 4)
                ) },

                { (1, 11, 0), new PlantElementTraits("TulipWildStem", rET:(from number in Enumerable.Range(0, 6) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(2, 1), hPP:fHPP["Up3GapX3Gap"],
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((1, 11, 1), 0, (0, 1), 0, (1, 0), 100) }
                )) },
                { (1, 11, 1), new PlantElementTraits("TulipWildFlower", stick:((0, 1), (false, false)),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0) }, "TulipWildFlower", 3)
                ) },

                { (1, 12, 0), new PlantElementTraits("NoddingThistleBase", rET:(from number in Enumerable.Range(0, 12) select ((0, number), (true, false))).ToArray(), sRET:new ((int x, int y) pos, (int type, int subType) type, (bool x, bool y) baseDirectionFlip)[] { ((0, 1), (0, 0), (true, false)) },
                pGR:new PlantGrowthRules(t:(1, 1), mG:(0, 0), hPP:fHPP["Up1Gap"],
                    cOGESp:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (float baseValue, float variation)? childMaxGrowthVariation, (float baseValue, float variation)? forceGrowthSpeedVariationFactor, int chance)[] { ((1, 12, -1), 0, (0, 0), 0, null, (2.5f, 5), 100), ((1, 12, -1), 7, (-1, 0), 0, (-2, 1), (0.75f, 0.5f), 65), ((1, 12, -1), 7, (1, 0), 0, (-2, 0), (0.75f, 0.5f), 35) },
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((1, 12, 2), 6, (1, 1), 0, 100), ((1, 12, 2), 6, (-1, 1), 0, 100) }
                )) },
                { (1, 12, -1), new PlantElementTraits("NoddingThistleStem", sRET:new ((int x, int y) pos, (int type, int subType) type, (bool x, bool y) baseDirectionFlip)[] { ((0, 1), (0, 0), (true, false)) },
                pGR:new PlantGrowthRules(t:(1, 0), mG:(4, 3), sD:((0, 1), (true, false, true)), hPP:fHPP["Up1Gap"],
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((1, 12, 1), 1, (1, 0), 0, 100 ) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((1, 12, 3), 0, (-1, 0), 0, (1, 1), 90), ((1, 12, 3), 0, (1, 0), 0, (1, 1), 90) },
                    lC:true, dNAGSVTC:true,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 0), 100), ((1, 0), (true, false, false), (2, 0), 100), ((1, 0), (true, false, false), (3, 0), 100), ((1, 0), (true, false, false), (4, 0), 100), }
                ), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), null) }) },
                { (1, 12, 1), new PlantElementTraits("NoddingThistleFlower", stick:((0, 1), (false, false)), fMG:(1, 3),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0), (1, 0) }, "NoddingThistleFlower", 5),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((2, 0), null), ((1, 0), new ColorRange((120, 0, 15), (125, 10, 15), (115, -5, 15))) }
                ) },
                { (1, 12, 2), new PlantElementTraits("NoddingThistleLeaves", fMG:(1, 0),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0) }, "LongHorizontalBar", 10),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), null) }
                ) },
                { (1, 12, 3), new PlantElementTraits("NoddingThistleLeavesSmall",
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0) }, "SinglePixel", 1)
                ) },


                { (2, 0, 0), new PlantElementTraits("CattailStem", rET:(from number in Enumerable.Range(0, 5) select ((0, number), (true, false))).ToArray(), sRET:new ((int x, int y) pos, (int type, int subType) type, (bool x, bool y) baseDirectionFlip)[] { ((0, 3), (0, 0), (true, false)) },
                pGR:new PlantGrowthRules(t:(1, 0), mG:(4, 4), hPP:fHPP["Up3Gap"],
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((2, 0, 1), 0, (0, 0), 0, (1, 1), 100) }
                )) },
                { (2, 0, 1), new PlantElementTraits("CattailFlower", stick:((0, 1), (false, false)),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0), (2, 1) }, "CattailFlower", 3)
                ) },
                { (2, 1, 0), new PlantElementTraits("RiceStem", rET:(from number in Enumerable.Range(0, 8) select ((0, number), (true, false))).ToArray(), sRET:new ((int x, int y) pos, (int type, int subType) type, (bool x, bool y) baseDirectionFlip)[] { ((0, 8), (0, 0), (true, false)) },
                pGR:new PlantGrowthRules(t:(1, 0), mG:(1, 2), lIMG:1, hPP:fHPP["Up3Gap"],
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[]{ ((2, 1, 1), 0, (0, 0), 0, 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (2, 2), 50) },
                    lPM:true
                )) },
                { (2, 1, 1), new PlantElementTraits("RiceGrain",
                pGR:new PlantGrowthRules(t:(1, 4), mG:(2, 1),
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 1), (true, false, false), (0, 2), 75), ((1, 0), (true, false, false), (1, 1), 50), ((1, -1), (true, false, false), (1, 1), 50) }
                )) },

                { (2, 2, 0), new PlantElementTraits("ReedStem", rET:(from number in Enumerable.Range(0, 20) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(6, 4), lIMG:1, hPP:fHPP["Up1Gap"],
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[]{ ((2, 2, 1), 0, (0, 1), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((2, 2, -1), 1, (-1, 0), 0, (1, 1), 75 ), ((2, 2, -1), 1, (1, 0), 0, (1, 1), 75 ) },
                    lC:true, lICO:1,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (2, 1), 10), ((1, 0), (true, false, false), (3, 2), 60) }
                )) },
                { (2, 2, -1), new PlantElementTraits("ReedLeaf",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(2, 1), sD:((0, 1), (false, false, false)), hPP:fHPP["Up1Gap"],
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 1), 75), }
                )) },
                { (2, 2, 1), new PlantElementTraits("ReedFlower", stick:((0, 1), (false, false)), fMG:(5, 2),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0), (2, 1) }, "CortaderiaFlower", 8)
                ) },

                { (2, 3, 0), new PlantElementTraits("PapyrusStem", rET:(from number in Enumerable.Range(0, 12) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(4, 4), lIMG:1, hPP:fHPP["Up1Gap"],
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (3, 4), 66) }
                ), tTOPEOGE:(2, 3, -1), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((140, 10, 15), (180, -15, 20), (80, 20, 15))) }) },
                { (2, 3, -1), new PlantElementTraits("PapyrusJoint",
                pGR:new PlantGrowthRules(t:(1, 1), mG:(1, 0), hPP:fHPP["Up1Gap"],
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[]{ ((2, 3, -3), 1, (-1, 1), 0, 100), ((2, 3, -3), 1, (1, 1), 0, 100),     ((2, 3, -4), 5, (-1, 1), 0, 100), ((2, 3, -4), 5, (1, 1), 0, 100),     ((2, 3, -2), 1, (-1, 0), 0, 100), ((2, 3, -2), 1, (-1, 1), 0, 100), ((2, 3, -2), 1, (0, 1), 0, 100), ((2, 3, -2), 1, (1, 1), 0, 100), ((2, 3, -2), 1, (1, 0), 0, 100),      }
                )) },
                { (2, 3, -2), new PlantElementTraits("PapyrusLeaf1",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(4, 0), hPP:fHPP["Up1Gap"],
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, true, false), (2, 1), 100), },
                    lDG:false, rDG:true
                ), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), null) }) },
                { (2, 3, -3), new PlantElementTraits("PapyrusLeaf2",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(4, 1), hPP:fHPP["Up1Gap"],
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, true, false), (1, 0), 100), ((1, 0), (true, true, false), (2, 1), 100), },
                    lDG:false, rDG:true
                ), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), null) }) },
                { (2, 3, -4), new PlantElementTraits("PapyrusLeaf3",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(4, 1), hPP:fHPP["Up1Gap"],
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, true, false), (1, 0), 100), ((1, 0), (true, true, false), (2, 1), 100), },
                    lDG:false, rDG:true
                ), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), null) }) },

                { (2, 4, 0), new PlantElementTraits("BladderwortStem", rET:(from number in Enumerable.Range(0, 5) select ((0, number), (true, false))).ToArray().Concat(from number in Enumerable.Range(0, 1) select ((0, -1), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(2, 2), hPP:fHPP["Up1Gap"],
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((2, 4, 1), 0, (0, 1), 0, 100), ((2, 4, -1), 0, (0, 1), 0, 100) },
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((2, 4, 2), 0, (0, 1), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((2, 4, 2), 0, (1, 0), 0, (2, 1), 35) }
                )) },
                { (2, 4, -1), new PlantElementTraits("BladderwortUnderwaterStem",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(2, 1), sD:((0, -1), (true, false, true)), hPP:fHPP["Up1Gap"],
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, -1), (true, false, false), (0, 1), 100), ((1, 0), (true, false, false), (1, 0), 100), }
                ), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((130, -5, 15), (145, -10, 15), (30, 5, 5))) }) },
                { (2, 4, 1), new PlantElementTraits("BladderwortLeaves", fMG:(0, 2),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0) }, "CandleHolder", 3),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((150, 0, 15), (145, 0, 15), (110, 10, 10))) }) },
                { (2, 4, 2), new PlantElementTraits("BladderwortFlower",
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0) }, "SinglePixel", 1),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((2, 0), null) }) },

                { (3, 0, 0), new PlantElementTraits("RushBase", rET:(from number in Enumerable.Range(0, 12) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 1), mG:(0, 0), hPP:fHPP["Up1Gap"],
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[]{ ((3, 0, -1), 0, (0, 0), 0, 100), ((3, 0, -1), 0, (0, 0), 0, 90), ((3, 0, -1), 0, (0, 0), 0, 80), ((3, 0, -1), 0, (0, 0), 0, 65),   ((3, 0, -1), 5, (-1, 0), 0, 50), ((3, 0, -1), 5, (1, 0), 0, 50),   ((3, 0, -1), 5, (-1, 0), 0, 35), ((3, 0, -1), 5, (1, 0), 0, 35) }
                )) },
                { (3, 0, -1), new PlantElementTraits("RushStem", sRET:new ((int x, int y) pos, (int type, int subType) type, (bool x, bool y) baseDirectionFlip)[] { ((0, 1), (0, 0), (true, false)) },
                pGR:new PlantGrowthRules(t:(1, 0), mG:(3, 3), sD:((0, 1), (true, false, true)), hPP:fHPP["Up1Gap"],
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((3, 0, 1), 0, (0, 0), 0, (1, 0), 100 ) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 1), 65), ((1, 0), (true, false, false), (1, 1), 35) }
                ), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), null) }) },
                { (3, 0, 1), new PlantElementTraits("RushFlower", stick:((0, 1), (false, false)),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0) }, "SinglePixel", 1),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((2, 0), null) }
                ) },

                { (3, 1, 0), new PlantElementTraits("ButomusBase", rET:(from number in Enumerable.Range(0, 12) select ((0, number), (true, false))).ToArray(), sRET:new ((int x, int y) pos, (int type, int subType) type, (bool x, bool y) baseDirectionFlip)[] { ((0, 1), (0, 0), (true, false)) },
                pGR:new PlantGrowthRules(t:(1, 1), mG:(0, 0), hPP:fHPP["Up1Gap"],
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[]{ ((3, 1, -1), 0, (0, 0), 0, 100), ((3, 1, -2), 5, (-1, 0), 0, 40), ((3, 1, -2), 5, (1, 0), 0, 40),    ((3, 1, -3), 0, (0, 0), 0, 100), ((3, 1, -3), 0, (0, 0), 0, 100), ((3, 1, -3), 0, (0, 0), 0, 80),   ((3, 1, -3), 5, (-1, 0), 0, 40), ((3, 1, -3), 5, (1, 0), 0, 40),   ((3, 1, -3), 5, (-1, 0), 0, 25), ((3, 1, -3), 5, (1, 0), 0, 25)  }
                )) },
                { (3, 1, -1), new PlantElementTraits("ButomusStemStraight",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(10, 3), sD:((0, 1), (true, false, true)), hPP:fHPP["Up1Gap"],
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((3, 1, 1), 0, (0, 0), 0, (1, 0), 100 ) }
                ), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), null) }
                ) },
                { (3, 1, -2), new PlantElementTraits("ButomusStem",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(6, 2), sD:((0, 1), (true, false, true)), hPP:fHPP["Up1Gap"],
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((3, 1, 1), 0, (0, 1), 0, (1, 0), 100 ) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 1), 95), ((1, 0), (true, false, false), (1, 1), 75), ((1, 0), (true, false, false), (2, 1), 55) }
                ), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), null) }
                ) },
                { (3, 1, -3), new PlantElementTraits("ButomusLeaf",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(3, 2), sD:((0, 1), (true, false, true)), hPP:fHPP["Up1Gap"],PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 0), 65), ((1, 0), (true, false, false), (1, 1), 45), ((1, 0), (true, false, false), (1, 1), 35) }
                ), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), null) }
                ) },
                { (3, 1, 1), new PlantElementTraits("ButomusFlower", stick:((0, 1), (false, false)), fMG:(2, 1),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0), (2, 1) }, "ButomusFlower", 4),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((2, 0), null), ((2, 1), null) }
                ) },

                { (3, 2, 0), new PlantElementTraits("MarshPeaStem", rET:(from number in Enumerable.Range(0, 6) select ((0, number), (true, false))).ToArray(), sRET:new ((int x, int y) pos, (int type, int subType) type, (bool x, bool y) baseDirectionFlip)[] { ((0, 1), (0, 0), (true, false)) },
                pGR:new PlantGrowthRules(t:(1, 0), mG:(3, 1), hPP:fHPP["Up1Gap"],
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((3, 2, 1), 0, (1, 1), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((3, 2, 1), 0, (1, 0), 0, (2, 1), 35) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (2, 1), 35) }
                )) },
                { (3, 2, 1), new PlantElementTraits("MarshPeaFlower",
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0) }, "SinglePixel", 1),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((2, 0), null) }) },

                { (3, 3, 0), new PlantElementTraits("CardinalFlowerStem", rET:(from number in Enumerable.Range(0, 6) select ((0, number), (true, false))).ToArray(), sRET:new ((int x, int y) pos, (int type, int subType) type, (bool x, bool y) baseDirectionFlip)[] { ((0, 1), (0, 0), (true, false)) },
                pGR:new PlantGrowthRules(t:(1, 0), mG:(4, 2), hPP:fHPP["Up3Gap"],
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((3, 3, 2), 0, (0, 1), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((3, 3, 1), 0, (-1, 0), 0, (1, 0), 100), ((3, 3, 1), 0, (1, 0), 0, (1, 0), 100), ((3, 3, 1), 0, (-1, 0), 0, (1, 0), 100), ((3, 3, 1), 0, (1, 0), 0, (1, 0), 50) }
                    // PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (2, 1), 35) }
                )) },
                { (3, 3, 1), new PlantElementTraits("CardinalFlowerLeaf",
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0) }, "SinglePixel", 1)
                ) },
                { (3, 3, 2), new PlantElementTraits("CardinalFlowerFlower", fMG:(1, 1),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0) }, "LongVerticalBar", 10)
                ) },

                { (3, 4, 0), new PlantElementTraits("WhorlGrassBase", rET:(from number in Enumerable.Range(0, 12) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(0, 0), hPP:fHPP["Up1Gap"],
                    cOGESp:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (float baseValue, float variation)? childMaxGrowthVariation, (float baseValue, float variation)? forceGrowthSpeedVariationFactor, int chance)[] { ((3, 4, -1), 1, (-1, 1), 0, null, null, 100), ((3, 4, -1), 1, (1, 1), 0, null, null, 100),   ((3, 4, -2), 5, (1, 0), 0, null, (15, 0), 35) }
                )) },
                { (3, 4, -1), new PlantElementTraits("WhorlGrassBase2", rET:(from number in Enumerable.Range(0, 12) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(0, 0), hPP:fHPP["Up1Gap"],
                    cOGESp:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (float baseValue, float variation)? childMaxGrowthVariation, (float baseValue, float variation)? forceGrowthSpeedVariationFactor, int chance)[] { ((3, 4, -2), 5, (2, 0), 0, (-2, 0), (0.9f, 0.2f), 20), ((3, 4, -2), 5, (2, 0), 0, null, (1.15f, 0.2f), 20),    ((3, 4, -2), 5, (2, 0), 0, (-2, 0), (1.4f, 0.2f), 55), ((3, 4, -2), 5, (2, 0), 0, null, (1.65f, 0.2f), 55),   ((3, 4, -2), 5, (1, 0), 0, (-2, 0), (1.9f, 0.2f), 75), ((3, 4, -2), 5, (1, 0), 0, null, (2.15f, 0.25f), 75),    ((3, 4, -2), 5, (1, 0), 0, (-2, 0), (2.5f, 0.25f), 90), ((3, 4, -2), 5, (1, 0), 0, null, (2.8f, 0.3f), 90),    ((3, 4, -2), 7, (1, 0), 0, (-2, 0), (3.25f, 0.5f), 100), ((3, 4, -2), 7, (1, 0), 0, null, (4, 1), 100) },
                    sCFEC:true
                )) },
                { (3, 4, -2), new PlantElementTraits("WhorlGrassStem", sRET:new ((int x, int y) pos, (int type, int subType) type, (bool x, bool y) baseDirectionFlip)[] { ((0, 1), (0, 0), (true, false)) },
                pGR:new PlantGrowthRules(t:(1, 0), mG:(2, 3), sD:((0, 1), (true, false, true)), hPP:fHPP["Up1Gap"],
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 0), 100), ((1, 0), (true, false, false), (2, 0), 35) }
                ), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), null) }) },

                { (3, 5, 0), new PlantElementTraits("GlaucousParnassiaBase", rET:(from number in Enumerable.Range(0, 12) select ((0, number), (true, false))).ToArray(), sRET:new ((int x, int y) pos, (int type, int subType) type, (bool x, bool y) baseDirectionFlip)[] { ((0, 1), (0, 0), (true, false)) },
                pGR:new PlantGrowthRules(t:(1, 1), mG:(0, 0), hPP:fHPP["Up1Gap"],
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[]{ ((3, 5, -1), 0, (0, 0), 0, 100), ((3, 5, -1), 5, (-1, 0), 0, 65), ((3, 5, -1), 5, (1, 0), 0, 25) }
                )) },
                { (3, 5, -1), new PlantElementTraits("GlaucousParnassiaStem", sRET:new ((int x, int y) pos, (int type, int subType) type, (bool x, bool y) baseDirectionFlip)[] { ((0, 1), (0, 0), (true, false)) },
                pGR:new PlantGrowthRules(t:(1, 0), mG:(1, 2), sD:((0, 1), (true, false, true)), hPP:fHPP["Up1Gap"],
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((3, 5, 1), 0, (0, 1), 0, 100 ), ((3, 5, 2), 0, (1, 1), 0, 75), ((3, 5, 2), 0, (-1, 1), 0, 35) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 1), 35), }
                ), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), null) }) },
                { (3, 5, 1), new PlantElementTraits("GlaucousParnassiaFlower", stick:((0, 1), (false, false)),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0) }, "SinglePixel", 1),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((2, 0), null) }
                ) },
                { (3, 5, 2), new PlantElementTraits("GlaucousParnassiaLeaves",
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0) }, "SinglePixel", 1),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), null) }
                ) },

                { (3, 6, 0), new PlantElementTraits("MarshCinquefoilStem", rET:(from number in Enumerable.Range(0, 12) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(4, 2), hPP:fHPP["Up4Gap"],
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((3, 6, 3), 0, (0, 1), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((3, 6, 1), 5, (-1, 0), 0, (0, 0), 100), ((3, 6, 1), 5, (1, 0), 0, (1, 0), 100),     ((3, 6, 2), 5, (-1, 0), 0, (1, 0), 100), ((3, 6, 2), 5, (1, 0), 0, (1, 0), 90), ((3, 6, 2), 5, (-1, 0), 0, (1, 1), 50) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (2, 1), 25) }
                )) },
                { (3, 6, 1), new PlantElementTraits("MarshCinquefoilLeaf", fMG:(1, 0),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0) }, "LongHorizontalBar", 10),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((110, -5, 15), (135, -5, 15), (55, 10, 10))) }) },
                { (3, 6, 2), new PlantElementTraits("MarshCinquefoilLeafShort",
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0) }, "SinglePixel", 1),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((110, -5, 15), (135, -5, 15), (55, 10, 10))) }) },
                { (3, 6, 3), new PlantElementTraits("MarshCinquefoilFlower",
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0), (2, -1), (2, 1) }, "MarshCinquefoilFlower", 5),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((2, 0), null) }) },


                { (4, 0, 0), new PlantElementTraits("CactusStem", rET:(from number in Enumerable.Range(0, 5) select ((number % 2, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(8, 12), sEW:((1, 0, 0, 0), (true, false, false)),
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((4, 0, -1), 1, (-1, 0), 0, (3, 20), 90), ((4, 0, -1), 1, (1, 0), 0, (1, 1), 90) },
                    lC:true
                )) },
                { (4, 0, -1), new PlantElementTraits("CactusBranch",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(4, 4), sEW:((1, 0, 0, 0), (true, false, false)), hPP:fHPP["Up1Gap"],
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((3, 1), (true, false, false), (1, 1), 100), ((0, 1), (false, false, false), (1, 1), 100) }
                )) },


                { (4, 10, 0), new PlantElementTraits("YuccaFilamentosaStem", rET:(from number in Enumerable.Range(0, 12) select ((0, number), (true, false))).ToArray().Concat(from number in Enumerable.Range(-10, 21) select ((number, 15), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, -1), mG:(11, 3), lIMG:1,
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((4, 10, 1), 0, (0, 0), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((4, 10, 2), 0, (0, 0), 0, (3, 2), 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (4, 2), 35) }
                )) },
                { (4, 10, 1), new PlantElementTraits("YuccaFilamentosaLeaves", fMG:(5, 4),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0), (1, -1) }, "YuccaFilamentosaLeaves", 9)
                ) },
                { (4, 10, 2), new PlantElementTraits("YuccaFilamentosaFlowers", stick:((0, 0), (false, false)),  fMG:(5, 6),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0) }, "YuccaFilamentosaFlowers", 11)
                ) },

                { (4, 11, 0), new PlantElementTraits("YuccaFlaccidaStem", rET:(from number in Enumerable.Range(0, 12) select ((0, number), (true, false))).ToArray().Concat(from number in Enumerable.Range(-10, 21) select ((number, 15), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, -1), mG:(9, 2), lIMG:1,
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((4, 11, 1), 0, (0, 0), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((4, 11, 2), 0, (0, 0), 0, (3, 2), 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (4, 2), 35) }
                )) },
                { (4, 11, 1), new PlantElementTraits("YuccaFlaccidaLeaves", fMG:(7, 4),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0), (1, -1) }, "YuccaFlaccidaLeaves", 11)
                ) },
                { (4, 11, 2), new PlantElementTraits("YuccaFlaccidaFlowers", stick:((0, 0), (false, false)), fMG:(4, 5),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0) }, "YuccaFlaccidaFlowers", 9)
                ) },

                { (4, 20, 0), new PlantElementTraits("DesertThumbStem", rET:(from number in Enumerable.Range(0, 6) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(1, 0), hPP:fHPP["Up5Gap"],
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((4, 20, 1), 0, (0, 1), 0, 100) }
                )) },
                { (4, 20, 1), new PlantElementTraits("DesertThumbFlower", stick:((0, 1), (false, false)), fMG:(0, 2),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0) }, "DesertThumbFlower", 3)
                ) },

                { (4, 30, 0), new PlantElementTraits("CistancheDeserticolaStem", rET:(from number in Enumerable.Range(0, 6) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(1, 1), hPP:fHPP["Up5Gap"],
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((4, 30, 1), 0, (0, 1), 0, 100) }
                )) },
                { (4, 30, 1), new PlantElementTraits("CistancheDeserticolaFlower", stick:((0, 1), (false, false)), fMG:(6, 5),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0), (2, 1) }, "CistancheDeserticolaFlower", 12)
                ) },

                { (4, 40, 0), new PlantElementTraits("SaltbushBase", rET:(from number in Enumerable.Range(0, 12) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(0, 0), hPP:fHPP["Up1Gap"],
                    cOGESp:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (float baseValue, float variation)? childMaxGrowthVariation, (float baseValue, float variation)? forceGrowthSpeedVariationFactor, int chance)[] { ((4, 40, -1), 1, (-1, 1), 0, null, null, 100), ((4, 40, -1), 1, (1, 1), 0, null, null, 100),   ((4, 40, -2), 5, (1, 0), 0, null, (15, 0), 35) }
                )) },
                { (4, 40, -1), new PlantElementTraits("SaltbushBase2", rET:(from number in Enumerable.Range(0, 12) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(0, 0), hPP:fHPP["Up1Gap"],
                    cOGESp:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (float baseValue, float variation)? childMaxGrowthVariation, (float baseValue, float variation)? forceGrowthSpeedVariationFactor, int chance)[] { ((4, 40, -2), 5, (2, 0), 0, (-2, 0), (0.9f, 0.2f), 20), ((4, 40, -2), 5, (2, 0), 0, null, (1.15f, 0.2f), 20),    ((4, 40, -2), 5, (2, 0), 0, (-2, 0), (1.4f, 0.2f), 55), ((4, 40, -2), 5, (2, 0), 0, null, (1.65f, 0.2f), 55),   ((4, 40, -2), 5, (1, 0), 0, (-2, 0), (1.9f, 0.2f), 75), ((4, 40, -2), 5, (1, 0), 0, null, (2.15f, 0.25f), 75),    ((4, 40, -2), 5, (1, 0), 0, (-2, 0), (2.5f, 0.25f), 90), ((4, 40, -2), 5, (1, 0), 0, null, (2.8f, 0.3f), 90),    ((4, 40, -2), 7, (1, 0), 0, (-2, 0), (3.25f, 0.5f), 100), ((4, 40, -2), 7, (1, 0), 0, null, (4, 1), 100) },
                    sCFEC:true
                )) },
                { (4, 40, -2), new PlantElementTraits("SaltbushStem", sRET:new ((int x, int y) pos, (int type, int subType) type, (bool x, bool y) baseDirectionFlip)[] { ((0, 1), (0, 0), (true, false)) },
                pGR:new PlantGrowthRules(t:(1, 0), mG:(5, 3), sD:((0, 1), (true, false, true)), hPP:fHPP["Up1Gap"],
                    fWOM:new ((int type, int subType) material, int threshold, int variation, bool fromEnd)[]{ ((1, -1), 2, 0, true) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 0), 100), ((1, 0), (true, false, false), (1, 0), 100), ((1, 0), (true, false, false), (2, 0), 100), ((1, 0), (true, false, false), (3, 0), 100), ((1, 0), (true, false, false), (4, 0), 100) }
                ), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, -1), null), ((1, 0), null) }) },


                { (5, 0, 0), new PlantElementTraits("SphagnumMoss",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(8, 13), iPG:true, cPD:true, rTSTP:((0, -1), 2)
                )) },
                { (5, 1, 0), new PlantElementTraits("RedSphagnumMoss",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(3, 5), iPG:true, cPD:true, rTSTP:((0, -1), 2)
                )) },



                { (10, 0, 0), new PlantElementTraits("BaseTrunk", rET:(from number in Enumerable.Range(0, 20) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 1), mG:(15, 35), hPP:fHPP["Leaves"],
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((10, 0, 1), 0, (0, 0), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((10, 0, -1), 0, (0, 0), 0, (3, 6), 100) },
                    lC:true,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, true), (4, 8), 100) },
                    lPM:true
                )) },
                { (10, 0, -1), new PlantElementTraits("BaseBranch",
                pGR:new PlantGrowthRules(t:(1, 1), mG:(7, 12), sD:((1, 1), (true, false, true)), hPP:fHPP["Leaves"],
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((10, 0, 1), 0, (0, 0), 0, (1, 1), 100) },
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((0, 1), (true, false, true), (2, 2), 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, true), (4, 4), 100) },
                    lPM:true
                )) },
                { (10, 0, 1), new PlantElementTraits("BaseLeaves", stick:((0, 0), (false, false)),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0) }, "BaseLeaves", 7)
                ) },

                { (10, 1, 0), new PlantElementTraits("JungleTrunk", rET:(from number in Enumerable.Range(0, 20) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 1), mG:(14, 11), hPP:fHPP["Leaves"],
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((10, 1, 1), 0, (0, 0), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((10, 1, -1), 1, (-1, 0), 0, (3, 2), 85), ((10, 1, -1), 1, (1, 0), 0, (3, 2), 85) },
                    cO:(10, 0, 0), lC:true,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, true), (4, 8), 100) },
                    lPM:true
                )) },
                { (10, 1, -1), new PlantElementTraits("JungleBranch",
                pGR:new PlantGrowthRules(t:(1, 1), mG:(6, 2), sD:((1, 0), (true, false, true)), hPP:fHPP["Leaves"],
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((10, 1, 1), 0, (0, 0), 0, (1, 1), 100) },
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 1), (true, false, false), (2, 2), 100), ((0, 1), (true, false, false), (2, 0), 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((0, 1), (true, false, true), (2, 0), 45) }
                )) },
                { (10, 1, 1), new PlantElementTraits("JungleLeaves", stick:((0, 0), (false, false)),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0) }, "JungleLeaves", 6)
                ) },

                { (10, 2, 0), new PlantElementTraits("WeepingWillowTrunk", rET:(from number in Enumerable.Range(0, 20) select ((0, number), (true, false))).Concat(from number in Enumerable.Range(7, 12) select ((4, number), (true, false))).Concat(from number in Enumerable.Range(7, 12) select ((-4, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 1), mG:(16, 3), sEW:((1, 0, 0, 0), (true, false, false)),
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((10, 2, -2), 1, (1, 0), 0, (3, 2), 85), ((10, 2, -2), 1, (-1, 0), 0, (2, 1), 85) },
                    cO:(7, 0, 0),
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 1), (true, false, false), (6, 3), 100), ((0, 1), (true, false, false), (4, 2), 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (3, 2), 100), ((1, 0), (true, false, false), (2, 0), 100), ((1, 0), (true, false, false), (2, 0), 100) }
                ), tTOPEOGE:(10, 2, -1)) },
                { (10, 2, -1), new PlantElementTraits("WeepingWillowTrunkSecondPart",
                pGR:new PlantGrowthRules(t:(1, 1), mG:(16, 4),
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((10, 2, -3), 1, (1, 1), 0, 100)  },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((10, 2, -3), 1, (1, 1), 0, (1, 1), 90), ((10, 2, -3), 1, (-1, 1), 0, (1, 1), 90)  },
                    lC:true, cO:(5, 0, 0),
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((-1, 1), (true, false, false), (9, 4), 100), ((-1, 0), (true, false, false), (2, 1), 100) }
                )) },
                { (10, 2, -2), new PlantElementTraits("WeepingWillowBranch",
                pGR:new PlantGrowthRules(t:(1, 1), mG:(14, 4),
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((10, 2, -3), 1, (1, 1), 0, 100)  },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((10, 2, -3), 1, (1, 1), 0, (1, 1), 90), ((10, 2, -3), 1, (-1, 1), 0, (1, 1), 90)  },
                    lC:true, cO:(3, 0, 0),
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 1), (true, false, false), (3, 2), 100), ((0, 1), (true, false, false), (2, 1), 100), ((1, 1), (true, false, false), (5, 1), 100), ((1, 0), (true, false, false), (2, 1), 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((0, 1), (true, false, true), (3, 0), 45) }
                )) },
                { (10, 2, -3), new PlantElementTraits("WeepingWillowBranchWeeping",
                pGR:new PlantGrowthRules(t:(1, 1), mG:(8, 4),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((10, 2, 1), 0, (0, 1), 0, 100) },
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((10, 2, 1), 0, (0, 1), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((10, 2, 1), 0, (0, 1), 0, (1, 0), 90) },
                    lC:true,
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (0, 2), 100), ((1, -1), (true, false, false), (5, 2), 100) }
                )) },
                { (10, 2, 1), new PlantElementTraits("WeepingWillowLeaves",
                pGR:new PlantGrowthRules(t:(1, 0), sD:((0, -1), (true, false, false)), mG:(1, 5), mGPRV:(0.35f, true)),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), null) }
                ) },

                { (10, 3, 0), new PlantElementTraits("AlderTrunk", rET:(from number in Enumerable.Range(0, 30) select ((0, number), (true, false))).ToArray(), sRET:new ((int x, int y) pos, (int type, int subType) type, (bool x, bool y) baseDirectionFlip)[] { ((0, 5), (0, 0), (true, false)) },
                pGR:new PlantGrowthRules(t:(1, 1), mG:(35, 15), hPP:fHPP["Leaves"], sEW:((2, 1, 0, 0), (true, false, false)),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((10, 3, 3), 0, (0, 0), 0, 100) },
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((10, 3, -1), 0, (0, 0), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((10, 3, -2), 1, (-1, 0), 0, (1, 1), 90), ((10, 3, -2), 1, (1, 0), 0, (1, 1), 90), ((10, 3, -3), 1, (-1, 1), 0, (1, 1), 80), ((10, 3, -3), 1, (1, 1), 0, (1, 1), 80) },
                    lC:true, cO:(3, 0, 0.1f), tSCOGE:true,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, true), (5, 10), 50) },
                    EW:new (((int left, int right, int up, int down) width, (bool x, bool y, bool independant) canBeFlipped)?, (int frame, int range) changeFrame)[] { (((1, 1, 0, 0), (true, false, false)), (0, 6)), (((1, 0, 0, 0), (true, false, false)), (3, 6)) },
                    eWO:(-10, 6, 0.1f)
                )) },
                { (10, 3, -1), new PlantElementTraits("AlderBranchTerminal",
                pGR:new PlantGrowthRules(t:(1, 1), mG:(5, 2), sD:((0, 1), (true, false, false)), hPP:fHPP["Leaves"],
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((10, 3, 3), 0, (0, 0), 0, 100) }
                )) },
                { (10, 3, -2), new PlantElementTraits("AlderBranchLow",
                pGR:new PlantGrowthRules(t:(1, 1), mG:(6, 3), mGPRV:(0.2f, true), sD:((1, 0), (true, false, false)), hPP:fHPP["Leaves"],
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((10, 3, 1), 2, (0, 0), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((10, 3, 2), 2, (0, 0), 0, (3, 4), 85) },
                    lC:true, cO:(-4, 4, 0),
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((0, 1), (true, false, false), (1, 1), 80), ((0, 1), (true, false, false), (2, 1), 80), ((0, 1), (true, false, false), (3, 2), 65), ((0, 1), (true, false, false), (4, 2), 50) }
                )) },
                { (10, 3, -3), new PlantElementTraits("AlderBranchDiag",
                pGR:new PlantGrowthRules(t:(1, 1), mG:(3, 2), mGPRV:(0.3f, true), sD:((1, 1), (true, false, false)), hPP:fHPP["Leaves"],
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((10, 3, 1), 2, (0, 0), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((10, 3, 2), 2, (0, 0), 0, (3, 4), 85) },
                    lC:true, cO:(-4, 4, 0),
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((0, 1), (true, false, true), (2, 2), 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 0), 100), ((1, 0), (true, false, false), (1, 1), 100), ((1, 0), (true, false, false), (1, 1), 100), ((1, 0), (true, false, false), (2, 1), 100), ((1, 0), (true, false, false), (2, 2), 100), ((1, 0), (true, false, false), (3, 1), 90), ((1, 0), (true, false, false), (3, 2), 80) },
                    pMO:(3, 0, 0)
                )) },
                { (10, 3, 1), new PlantElementTraits("AlderLeavesSticky", stick:((0, 0), (false, false)), fMG:(1, 3),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0) }, "AlderLeaves", 5)
                ) },
                { (10, 3, 2), new PlantElementTraits("AlderLeaves", fMG:(1, 3),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0) }, "AlderLeaves", 5)
                ) },
                { (10, 3, 3), new PlantElementTraits("AlderLeavesTop", fMG:(1, 3), stick:((0, 0), (false, false)),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0) }, "AlderLeavesTerminal", 5)
                ) },

                { (11, 0, 0), new PlantElementTraits("FirTrunk", rET:(from number in Enumerable.Range(0, 20) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 1), mG:(25, 15), hPP:fHPP["Leaves"], sEW:((1, 0, 0, 0), (true, false, false)),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((11, 0, 3), 0, (0, 0), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((11, 0, -1), 1, (-1, 0), 0, (2, 0), 100), ((11, 0, -1), 1, (1, 0), 0, (1, 0), 100) },
                    cO:(4, 0, 0), lC:true,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, true), (4, 8), 100) },
                    lPM:true
                )) },
                { (11, 0, -1), new PlantElementTraits("FirBranch",
                pGR:new PlantGrowthRules(t:(1, 1), mG:(1, 1), mGPRV:(0.2f, true), hPP:fHPP["Leaves"],
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((11, 0, 1), 2, (0, 0), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((11, 0, 2), 2, (0, 0), 0, (3, 2), 100) },
                    cO:(-2, 0, 0), lC:true,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((0, -1), (true, false, true), (2, 3), 75) },
                    lPM:true
                )) },
                { (11, 0, 1), new PlantElementTraits("FirLeavesSticky", stick:((0, 0), (false, false)),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0) }, "FirLeaves", 7)
                ) },
                { (11, 0, 2), new PlantElementTraits("FirLeaves",
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0) }, "FirLeaves", 7)
                ) },
                { (11, 0, 3), new PlantElementTraits("FirLeavesTop", stick:((0, 0), (false, false)),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0) }, "FirLeavesTop", 6)
                ) },

                { (11, 1, 0), new PlantElementTraits("UpFirTrunk", rET:(from number in Enumerable.Range(0, 20) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 1), mG:(30, 15), hPP:fHPP["Leaves"], sEW:((1, 0, 0, 0), (true, false, false)),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((11, 1, 3), 0, (0, 0), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((11, 1, -1), 1, (-1, 0), 0, (2, 0), 100), ((11, 1, 4), 1, (-1, 0), 0, (0, 0), 100), ((11, 1, -1), 1, (1, 0), 0, (2, 0), 100), ((11, 1, 4), 1, (1, 0), 0, (0, 0), 100) },
                    cO:(6, 0, 0), lC:true,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, true), (4, 8), 100) },
                    lPM:true
                )) },
                { (11, 1, -1), new PlantElementTraits("UpFirBranch",
                pGR:new PlantGrowthRules(t:(1, 1), mG:(1, 1), mGPRV:(0.3f, true), hPP:fHPP["Leaves"],
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((11, 1, 1), 2, (0, 0), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((11, 1, 2), 2, (0, 0), 0, (3, 2), 100) },
                    cO:(-3, 0, 0), lC:true,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((0, -1), (true, false, true), (2, 1), 90) },
                    lPM:true
                )) },
                { (11, 1, 1), new PlantElementTraits("UpFirLeavesSticky", stick:((0, 0), (false, false)),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0) }, "UpFirLeaves", 7)
                ) },
                { (11, 1, 2), new PlantElementTraits("UpFirLeaves",
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0) }, "UpFirLeaves", 7)
                ) },
                { (11, 1, 3), new PlantElementTraits("UpFirLeavesTop", stick:((0, 0), (false, false)),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0) }, "UpFirLeavesTop", 5)
                ) },
                { (11, 1, 4), new PlantElementTraits("UpFirLeavesTrunk",
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0) }, "UpFirLeavesTrunk", 7)
                ) },

                { (12, 0, 0), new PlantElementTraits("MangroveTrunk", rET:(from number in Enumerable.Range(0, 20) select ((0, number), (true, false))).ToArray(), sRET:new ((int x, int y) pos, (int type, int subType) type, (bool x, bool y) baseDirectionFlip)[] { ((0, 15), (0, 0), (true, false)) },
                pGR:new PlantGrowthRules(t:(1, 1), mG:(10, 5), hPP:fHPP["LeavesMangrove"],
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((12, 0, 1), 0, (0, 0), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((12, 0, -2), 1, (-1, 0), 0, (1, 1), 90), ((12, 0, -2), 1, (1, 0), 0, (1, 0), 90) },
                    lC:true,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, true), (4, 8), 50) },
                    lPM:true
                ), tTOPEOGE:(12, 0, -1)) },
                { (12, 0, -1), new PlantElementTraits("MangroveTrunkSecondPart",
                pGR:new PlantGrowthRules(t:(1, 1), mG:(12, 8), hPP:fHPP["LeavesMangrove"],
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((12, 0, -4), 1, (-1, 0), 0, (1, 2), 66), ((12, 0, -4), 1, (1, 0), 0, (1, 2), 66) },
                    cO:(3, 0, 0), lC:true
                )) },
                { (12, 0, -2), new PlantElementTraits("MangroveRoot",
                pGR:new PlantGrowthRules(t:(1, 1), mG:(20, 10), gSVF:(0.65f, 1.35f),
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, -1), (true, false, false), (2, 2), 100), ((0, -1), (true, false, false), (2, 0), 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((0, -1), (true, false, true), (2, 0), 45) }
                )) },
                { (12, 0, -3), new PlantElementTraits("MangroveRoot2",   // might not be used idk, the spiky ones coming out the ground
                pGR:new PlantGrowthRules(t:(1, 1), mG:(7, 12),
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((12, 0, 1), 0, (0, 0), 0, (1, 1), 100) },
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((0, 1), (true, false, true), (2, 2), 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, true), (4, 4), 100) },
                    lPM:true
                )) },
                { (12, 0, -4), new PlantElementTraits("MangroveBranch",
                pGR:new PlantGrowthRules(t:(1, 1), mG:(6, 6), hPP:fHPP["LeavesMangrove"],
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((12, 0, 1), 0, (0, 0), 0, (1, 1), 100) },
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 1), (true, false, false), (3, 3), 100), ((0, 1), (true, false, false), (2, 1), 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((0, 1), (true, false, true), (3, 0), 45) }
                )) },
                { (12, 0, 1), new PlantElementTraits("MangroveLeaves", stick:((0, 0), (false, false)),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0) }, "MangroveLeaves", 7)
                ) },

                { (12, 1, 0), new PlantElementTraits("BaldCypressTrunk", rET:(from number in Enumerable.Range(0, 30) select ((0, number), (true, false))).ToArray(), sRET:new ((int x, int y) pos, (int type, int subType) type, (bool x, bool y) baseDirectionFlip)[] { ((0, 20), (0, 0), (true, false)) },
                pGR:new PlantGrowthRules(t:(1, 1), mG:(25, 15), lIMG:1, sEW:((4, 4, 0, 0), (true, false, false)), hPP:fHPP["LeavesMangrove"],
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((12, 1, 1), 0, (0, 0), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((12, 1, -2), 1, (-1, 0), 0, (1, 2), 66), ((12, 1, -2), 1, (1, 0), 0, (1, 2), 66) },
                    lC:true, lICO:1,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, true), (2, 4), 50) },
                    lPM:true, lIPMO:1,
                    EW:new (((int left, int right, int up, int down) width, (bool x, bool y, bool independant) canBeFlipped)?, (int frame, int range) changeFrame)[] { (((4, 3, 0, 0), (true, false, false)), (1, 1)), (((3, 3, 0, 0), (true, false, false)), (1, 1)), (((3, 2, 0, 0), (true, false, false)), (1, 1)), (((2, 2, 0, 0), (true, false, false)), (1, 1)), (((2, 1, 0, 0), (true, false, false)), (1, 1)), (((1, 1, 0, 0), (true, false, false)), (2, 3)), (((1, 0, 0, 0), (true, false, false)), (3, 4)) },
                    eWO:(-8, 4, 0.1f), lIEWO:0.5f
                )) },
                { (12, 1, -2), new PlantElementTraits("BaldCypressBranch",
                pGR:new PlantGrowthRules(t:(1, 1), mG:(6, 6), hPP:fHPP["LeavesMangrove"],
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((12, 1, 1), 0, (0, 0), 0, (1, 1), 100) },
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 1), (true, false, false), (3, 3), 100), ((0, 1), (true, false, false), (2, 1), 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((0, 1), (true, false, true), (3, 0), 45) }
                )) },
                { (12, 1, 1), new PlantElementTraits("BaldCypressLeaves", stick:((0, 0), (false, false)),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0) }, "BaldCypressLeaves", 2)
                ) },

                { (13, 0, 0), new PlantElementTraits("CheeringWillowTrunk", rET:(from number in Enumerable.Range(0, 20) select ((0, number), (true, false))).Concat(from number in Enumerable.Range(7, 12) select ((4, number), (true, false))).Concat(from number in Enumerable.Range(7, 12) select ((-4, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 1), mG:(16, 3), sEW:((1, 0, 0, 0), (true, false, false)),
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((13, 0, -2), 1, (1, 0), 0, (3, 2), 85), ((13, 0, -2), 1, (-1, 0), 0, (2, 1), 85) },
                    cO:(7, 0, 0),
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 1), (true, false, false), (6, 3), 100), ((0, 1), (true, false, false), (4, 2), 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (3, 2), 100), ((1, 0), (true, false, false), (2, 0), 100), ((1, 0), (true, false, false), (2, 0), 100) }
                    ), tTOPEOGE:(13, 0, -1)) },
                { (13, 0, -1), new PlantElementTraits("CheeringWillowTrunkSecondPart",
                pGR:new PlantGrowthRules(t:(1, 1), mG:(16, 4),
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((13, 0, -3), 1, (1, 1), 0, 100)  },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((13, 0, -3), 1, (1, 1), 0, (1, 1), 90), ((13, 0, -3), 1, (-1, 1), 0, (1, 1), 90)  },
                    lC:true, cO:(5, 0, 0),
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((-1, 1), (true, false, false), (9, 4), 100), ((-1, 0), (true, false, false), (2, 1), 100) }
                )) },
                { (13, 0, -2), new PlantElementTraits("CheeringWillowBranch",
                pGR:new PlantGrowthRules(t:(1, 1), mG:(14, 4),
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((13, 0, -3), 1, (1, 1), 0, 100)  },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((13, 0, -3), 1, (1, 1), 0, (1, 1), 90), ((13, 0, -3), 1, (-1, 1), 0, (1, 1), 90)  },
                    lC:true, cO:(3, 0, 0),
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 1), (true, false, false), (3, 2), 100), ((0, 1), (true, false, false), (2, 1), 100), ((1, 1), (true, false, false), (5, 1), 100), ((1, 0), (true, false, false), (2, 1), 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((0, 1), (true, false, true), (3, 0), 45) }
                )) },
                { (13, 0, -3), new PlantElementTraits("CheeringWillowBranchCheering",
                pGR:new PlantGrowthRules(t:(1, 1), mG:(8, 4),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((13, 0, 1), 0, (0, -1), 0, 100) },
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((13, 0, 1), 0, (0, -1), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((13, 0, 1), 0, (0, -1), 0, (1, 0), 90) },
                    lC:true,
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (0, 2), 100), ((1, 1), (true, false, false), (3, 3), 100) }
                )) },
                { (13, 0, 1), new PlantElementTraits("CheeringWillowLeaves",
                pGR:new PlantGrowthRules(t:(1, 0), sD:((0, 1), (true, false, false)), mG:(1, 5), mGPRV:(0.35f, true)),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), null) }
                ) },

                { (14, 0, 0), new PlantElementTraits("GiantBaobabTrunk", rET:(from number in Enumerable.Range(0, 55) select ((0, number), (true, false))).ToArray().Concat(from number in Enumerable.Range(-15, 31) select ((number, 38), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 1), mG:(32, 13), lIMG:1, sEW:((3, 3, 0, 0), (true, false, false)),
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 0, -1), 5, (-1, 0), 0, 50), ((14, 0, -1), 5, (1, 0), 0, 100),   ((14, 0, -2), 6, (-1, 0), 0, 50), ((14, 0, -2), 6, (1, 0), 0, 50),   ((14, 0, -3), 6, (-3, 0), 0, 100), ((14, 0, -3), 6, (3, 0), 0, 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (8, 12), 45) }
                )) },
                { (14, 0, -1), new PlantElementTraits("GiantBaobabBranchVertical",
                pGR:new PlantGrowthRules(t:(1, 1), sD:((0, 1), (true, false, false)), mG:(4, 4), sEW:((1, 0, 0, 0), (true, false, false)),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 0, 1), 0, (0, 0), 0, 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, true), (0, 0), 50), ((1, 0), (true, false, false), (1, 0), 45), ((1, 0), (true, false, false), (1, 1), 65) },
                    EW:new (((int left, int right, int up, int down) width, (bool x, bool y, bool independant) canBeFlipped)?, (int frame, int range) changeFrame)[] { (((0, 0, 0, 0), (true, false, false)), (2, 4)),  }
                )) },
                { (14, 0, -2), new PlantElementTraits("GiantBaobabBranchDiag",
                pGR:new PlantGrowthRules(t:(1, 1), mG:(4, 4), sEW:((0, 0, 0, 1), (true, false, false)),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 0, 1), 0, (0, 0), 0, 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((0, 1), (true, false, true), (1, 1), 100) },
                    lPM:true,
                    EW:new (((int left, int right, int up, int down) width, (bool x, bool y, bool independant) canBeFlipped)?, (int frame, int range) changeFrame)[] { (((0, 0, 0, 0), (true, false, false)), (2, 4)),  }
                )) },
                { (14, 0, -3), new PlantElementTraits("GiantBaobabBranchSide",
                pGR:new PlantGrowthRules(t:(1, 1), mG:(6, 6), sEW:((0, 0, 0, 1), (true, false, false)),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 0, 1), 0, (0, 0), 0, 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((0, -1), (true, false, true), (0, 0), 50), ((0, 1), (true, false, true), (1, 1), 35), ((0, 1), (true, false, true), (3, 0), 65) },
                    EW:new (((int left, int right, int up, int down) width, (bool x, bool y, bool independant) canBeFlipped)?, (int frame, int range) changeFrame)[] { (((0, 0, 0, 0), (true, false, false)), (2, 4)),  }
                )) },
                { (14, 0, 1), new PlantElementTraits("GiantBaobabLeaves", stick:((0, 0), (false, false)), fMG:(4, 8),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0) }, "BaobabLeaves", 12)
                ) },

                { (14, 1, 0), new PlantElementTraits("SuarezBaobabTrunk", rET:(from number in Enumerable.Range(0, 35) select ((0, number), (true, false))).ToArray().Concat(from number in Enumerable.Range(-20, 41) select ((number, 25), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 1), mG:(20, 10), lIMG:1, sEW:((2, 2, 0, 0), (true, false, false)),
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 1, -1), 6, (-2, 0), 0, 100), ((14, 1, -1), 6, (2, 0), 0, 100),   ((14, 1, -2), 0, (0, 0), 0, 50) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (4, 4), 65) }
                )) },
                { (14, 1, -1), new PlantElementTraits("SuarezBaobabBranchHorizontal",
                pGR:new PlantGrowthRules(t:(1, 1), mG:(8, 6), sEW:((0, 0, 0, 3), (true, false, false)),
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((14, 1, -2), 0, (0, 0), 0, (2, 1), 45), ((14, 1, -3), 0, (0, 0), 0, (2, 1), 45), ((14, 1, -3), 0, (0, 0), 0, (2, 1), 45) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((0, 1), (true, false, true), (1, 1), 35), ((0, 1), (true, false, true), (2, 1), 55), ((0, 1), (true, false, true), (3, 0), 65) },
                    EW:new (((int left, int right, int up, int down) width, (bool x, bool y, bool independant) canBeFlipped)?, (int frame, int range) changeFrame)[] { (((0, 0, 0, 2), (true, false, false)), (0, 3)), (((0, 0, 0, 1), (true, false, false)), (3, 3)), }
                ), tTOPEOGE:(14, 1, -4)) },
                { (14, 1, -2), new PlantElementTraits("SuarezBaobabBranchVertical",
                pGR:new PlantGrowthRules(t:(1, 1), sD:((0, 1), (true, false, false)), mG:(5, 3), sEW:((1, 0, 0, 0), (true, false, false)),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 1, 1), 0, (0, 0), 0, 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 0), 45), ((1, 0), (true, false, false), (1, 1), 65) },
                    EW:new (((int left, int right, int up, int down) width, (bool x, bool y, bool independant) canBeFlipped)?, (int frame, int range) changeFrame)[] { (((0, 0, 0, 0), (true, false, false)), (2, 4)),  }
                )) },
                { (14, 1, -3), new PlantElementTraits("SuarezBaobabBranchDiag",
                pGR:new PlantGrowthRules(t:(1, 1), sD:((1, 1), (true, false, false)), mG:(3, 2), sEW:((0, 0, 0, 1), (true, false, false)),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 1, 1), 0, (0, 0), 0, 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((0, 1), (true, false, true), (1, 1), 100) },
                    lPM:true,
                    EW:new (((int left, int right, int up, int down) width, (bool x, bool y, bool independant) canBeFlipped)?, (int frame, int range) changeFrame)[] { (((0, 0, 0, 0), (true, false, false)), (2, 4)),  }
                )) },
                { (14, 1, -4), new PlantElementTraits("SuarezBaobabBranchHorizontal-2",
                pGR:new PlantGrowthRules(t:(1, 1), mG:(3, 1), sEW:((0, 0, 0, 1), (true, false, false)),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 1, 1), 0, (0, 0), 0, 100) },
                    EW:new (((int left, int right, int up, int down) width, (bool x, bool y, bool independant) canBeFlipped)?, (int frame, int range) changeFrame)[] { (((0, 0, 0, 0), (true, false, false)), (1, 1)) }
                )) },
                { (14, 1, 1), new PlantElementTraits("SuarezBaobabLeaves", stick:((0, 0), (false, false)), fMG:(6, 7),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0) }, "BaobabSuarezLeaves", 13)
                ) },

                { (14, 10, 0), new PlantElementTraits("YuccaTreeTrunk", rET:(from number in Enumerable.Range(0, 41) select ((0, number), (true, false))).ToArray().Concat(from number in Enumerable.Range(-15, 31) select ((number, 35), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 1), mG:(8, 8), lIMG:1, sEW:((1, 0, 0, 0), (true, false, false)),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 10, 1), 0, (0, 0), 0, 100) },
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 10, -1), 5, (-1, 0), 0, 80), ((14, 10, -1), 5, (1, 0), 0, 100) },
                    tSCOGE:true,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (4, 2), 45) },
                    lPM:true
                )) },
                { (14, 10, -1), new PlantElementTraits("YuccaTreeBranch1",
                pGR:new PlantGrowthRules(t:(1, 1), sD:((0, 1), (true, false, false)), mG:(4, 5), sEW:((1, 0, 0, 0), (true, false, false)),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 10, 1), 0, (0, 0), 0, 100) },
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 10, -2), 5, (-1, 0), 0, 80), ((14, 10, -2), 5, (1, 0), 0, 100) },
                    tSCOGE:true,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 0), 100), ((1, 0), (true, false, false), (1, 1), 80), ((1, 0), (true, false, false), (1, 2), 60), ((1, 0), (true, false, false), (2, 2), 40) }
                )) },
                { (14, 10, -2), new PlantElementTraits("YuccaTreeBranch2",
                pGR:new PlantGrowthRules(t:(1, 1), sD:((0, 1), (true, false, false)), mG:(3, 4), sEW:((1, 0, 0, 0), (true, false, false)),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 10, 1), 0, (0, 0), 0, 100) },
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 10, -3), 5, (-1, 0), 0, 80), ((14, 10, -3), 5, (1, 0), 0, 100) },
                    tSCOGE:true,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 0), 100), ((1, 0), (true, false, false), (1, 1), 80), ((1, 0), (true, false, false), (1, 2), 60) }
                )) },
                { (14, 10, -3), new PlantElementTraits("YuccaTreeBranch3",
                pGR:new PlantGrowthRules(t:(1, 1), sD:((0, 1), (true, false, false)), mG:(2, 2), sEW:((1, 0, 0, 0), (true, false, false)),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 10, 1), 0, (0, 0), 0, 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 0), 100), ((1, 0), (true, false, false), (1, 1), 80), ((1, 0), (true, false, false), (1, 2), 60) }
                )) },
                { (14, 10, 1), new PlantElementTraits("YuccaTreeLeaves", stick:((0, 0), (false, false)), fMG:(6, 4),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0), (1, -1) }, "YuccaTreeLeaves", 11),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, -1), null), ((1, 0), null) }
                ) },

                { (14, 11, 0), new PlantElementTraits("YuccaBeakedTrunk", rET:(from number in Enumerable.Range(0, 25) select ((0, number), (true, false))).ToArray().Concat(from number in Enumerable.Range(-10, 21) select ((number, 15), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 1), mG:(6, 8), lIMG:1, sEW:((1, 1, 0, 0), (true, false, false)),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 11, 1), 0, (0, 0), 0, 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (2, 2), 45) },
                    lPM:true
                )) },
                { (14, 11, 1), new PlantElementTraits("YuccaBeakedLeaves", stick:((0, 0), (false, false)), fMG:(7, 7),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0), (1, -1) }, "YuccaBeakedLeaves", 14)
                ) },


                { (14, 20, 0), new PlantElementTraits("DesertRoseTrunk", rET:(from number in Enumerable.Range(0, 20) select ((0, number), (true, false))).ToArray().Concat(from number in Enumerable.Range(-7, 15) select ((number, 10), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 1), mG:(2, 10), pGOCS:2, lIMG:1, sEW:((3, 3, 0, 0), (true, false, false)),
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 20, -1), 5, (-3, 0), 0, 90), ((14, 20, -1), 5, (3, 0), 0, 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (8, 12), 45) },
                    EW:new (((int left, int right, int up, int down) width, (bool x, bool y, bool independant) canBeFlipped)?, (int frame, int range) changeFrame)[] { (((3, 2, 0, 0), (true, false, false)), (1, 1)), (((2, 2, 0, 0), (true, false, false)), (1, 1)), (((2, 1, 0, 0), (true, false, false)), (1, 1)), (((1, 1, 0, 0), (true, false, false)), (1, 1)) },
                    eWO:(-5, 4, 0.65f)
                )) },
                { (14, 20, -1), new PlantElementTraits("DesertRoseBranch1",
                pGR:new PlantGrowthRules(t:(1, 1), sD:((0, 1), (true, false, false)), mG:(5, 5), sEW:((1, 0, 0, 0), (true, false, false)),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 20, 1), 0, (0, 0), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((14, 20, -2), 1, (1, 0), 0, (1, 0), 80), ((14, 20, -2), 1, (-1, 0), 0, (1, 0), 80) },
                    lC:true, cO:(3, 0, 0),
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, true), (0, 0), 15), ((1, 1), (true, false, false), (1, 0), 30), ((1, 1), (true, false, false), (1, 1), 45) },
                    EW:new (((int left, int right, int up, int down) width, (bool x, bool y, bool independant) canBeFlipped)?, (int frame, int range) changeFrame)[] { (((0, 0, 0, 0), (true, false, false)), (2, 6)),  }
                )) },
                { (14, 20, -2), new PlantElementTraits("DesertRoseBranch2",
                pGR:new PlantGrowthRules(t:(1, 1), mG:(3, 3),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 20, 1), 0, (0, 0), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((14, 20, 2), 0, (0, 0), 0, (1, 2), 35) },
                    DG:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 1), (true, false, true), (1, 3), 100), ((0, 1), (true, false, true), (1, 1), 50) }
                )) },
                { (14, 20, 1), new PlantElementTraits("DesertRoseFlowerSticky", stick:((0, 1), (false, false)), fMG:(1, 2),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0), (2, 1) }, "DesertRoseFlower", 4)
                ) },
                { (14, 20, 2), new PlantElementTraits("DesertRoseFlower", fMG:(1, 2),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0), (2, 1) }, "DesertRoseFlower", 4)
                ) },

                { (14, 30, 0), new PlantElementTraits("BlackSaxaulTrunk", rET:(from number in Enumerable.Range(0, 35) select ((0, number), (true, false))).ToArray().Concat(from number in Enumerable.Range(-4, 9) select ((number, 3), (true, false))).ToArray().Concat(from number in Enumerable.Range(-5, 11) select ((number, 20), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 1), mG:(25, 15), pGOCS:2, lIMG:1, sEW:((1, 0, 0, 1), (true, false, false)),
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 30, -2), 1, (1, 0), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((14, 30, -1), 1, (-1, 0), 0, (6, 2), 75), ((14, 30, -1), 1, (1, 0), 0, (2, 2), 35),    ((14, 30, -2), 1, (1, 0), 0, (5, 2), 30), ((14, 30, -2), 1, (-1, 0), 0, (2, 2), 50), ((14, 30, -2), 1, (1, 0), 0, (5, 2), 80), ((14, 30, -2), 1, (-1, 0), 0, (2, 2), 95)  },
                    cO:(-5, 2, 0.25f),
                    DG:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 1), (true, false, false), (2, 3), 100),    ((0, 1), (true, false, false), (1, 0), 100), ((1, 0), (true, false, false), (0, 0), 50),    ((1, 1), (true, false, false), (4, 3), 65), ((0, 1), (true, false, false), (1, 2), 100),    ((1, 1), (true, false, false), (4, 3), 40),    ((0, 1), (true, false, false), (1, 0), 100), ((1, 0), (true, false, false), (0, 0), 30) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 2), 55), ((1, 0), (true, false, false), (1, 0), 25), ((1, 0), (true, false, false), (0, 1), 25) },
                    lPM:true,
                    EW:new (((int left, int right, int up, int down) width, (bool x, bool y, bool independant) canBeFlipped)?, (int frame, int range) changeFrame)[] { (null, (12, 4)), },
                    eWO:(-10, 1, 0.5f)
                )) },
                { (14, 30, -1), new PlantElementTraits("BlackSaxaulBranchSide",
                pGR:new PlantGrowthRules(t:(1, 1), sD:((1, 0), (true, false, false)), mG:(8, 5), sEW:((1, 0, 0, 1), (true, false, false)),
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 30, -2), 1, (1, 0), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((14, 30, -2), 1, (1, 0), 0, (4, 2), 60), ((14, 30, -2), 1, (-1, 0), 0, (2, 2), 90) },
                    DG:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 1), (true, false, false), (2, 3), 100), ((0, 1), (true, false, false), (1, 2), 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 2), 55), ((1, 0), (true, false, false), (1, 0), 25) },
                    lPM:true,
                    EW:new (((int left, int right, int up, int down) width, (bool x, bool y, bool independant) canBeFlipped)?, (int frame, int range) changeFrame)[] { (null, (0, 4)), }
                )) },
                { (14, 30, -2), new PlantElementTraits("BlackSaxaulBranchFinal",
                pGR:new PlantGrowthRules(t:(1, 1), sD:((1, 0), (true, false, false)), mG:(3, 3), mGPRV:(0.5f, true),
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 30, 1), 2, (0, 0), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((14, 30, 1), 0, (0, 0), 0, (1, 0), 95), },
                    lC:true,
                    DG:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 1), (true, false, false), (0, 1), 100), ((0, 1), (true, false, false), (1, 2), 100), ((1, 1), (true, false, false), (1, 2), 75), ((0, 1), (true, false, false), (1, 2), 60) },
                    dGO:(-1, 0, 0.25f),
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (2, 1), 85) },
                    lPM:true
                )) },
                { (14, 30, 1), new PlantElementTraits("BlackSaxaulLeaves",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(3, 3), mGPRV:(0.5f, true),
                    DG:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((0, 1), (true, false, false), (0, 0), 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (2, 1), 55) },
                    lPM:true
                ), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), null) }) },

                { (14, 31, 0), new PlantElementTraits("WhiteSaxaulTrunk", rET:(from number in Enumerable.Range(0, 15) select ((0, number), (true, false))).ToArray().Concat(from number in Enumerable.Range(-3, 7) select ((number, 3), (true, false))).ToArray().Concat(from number in Enumerable.Range(-3, 7) select ((number, 10), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 1), mG:(12, 8), pGOCS:2, lIMG:1,
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 31, -2), 1, (1, 0), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((14, 31, -1), 1, (-1, 0), 0, (1, 2), 65), ((14, 31, -1), 1, (1, 0), 0, (1, 1), 45),    ((14, 31, -2), 1, (1, 0), 0, (3, 2), 50), ((14, 31, -2), 1, (-1, 0), 0, (2, 2), 85), },
                    DG:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 1), (true, false, false), (1, 2), 100),    ((0, 1), (true, false, false), (1, 0), 100), ((1, 0), (true, false, false), (0, 0), 25),    ((1, 1), (true, false, false), (1, 2), 100),   ((0, 1), (true, false, false), (1, 0), 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 2), 55), ((1, 0), (true, false, false), (1, 0), 25), ((1, 0), (true, false, false), (0, 1), 25) },
                    lPM:true
                )) },
                { (14, 31, -1), new PlantElementTraits("WhiteSaxaulBranchSide",
                pGR:new PlantGrowthRules(t:(1, 1), sD:((1, 0), (true, false, false)), mG:(5, 3),
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 31, -2), 1, (1, 0), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((14, 31, -2), 1, (1, 0), 0, (3, 2), 60), ((14, 31, -2), 1, (-1, 0), 0, (2, 1), 90) },
                    DG:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 1), (true, false, false), (0, 2), 100), ((0, 1), (true, false, false), (1, 2), 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 2), 55), ((1, 0), (true, false, false), (1, 0), 25) },
                    lPM:true
                )) },
                { (14, 31, -2), new PlantElementTraits("WhiteSaxaulBranchFinal",
                pGR:new PlantGrowthRules(t:(1, 1), sD:((1, 0), (true, false, false)), mG:(4, 3), mGPRV:(0.25f, true),
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 31, 1), 2, (0, 0), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((14, 31, 1), 0, (0, 0), 0, (1, 0), 95), },
                    lC:true,
                    DG:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 1), (true, false, false), (0, 1), 100), ((0, 1), (true, false, false), (2, 1), 100) },
                    dGO:(-1, 0, 0.25f),
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (2, 1), 85) },
                    lPM:true
                )) },
                { (14, 31, 1), new PlantElementTraits("WhiteSaxaulLeaves",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(3, 3), mGPRV:(0.5f, true),
                    DG:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((0, 1), (true, false, false), (0, 0), 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (2, 1), 55) },
                    lPM:true
                ), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), null) }) },


                { (14, 40, 0), new PlantElementTraits("QuiverTreeTrunk", rET:(from number in Enumerable.Range(0, 30) select ((0, number), (true, false))).ToArray().Concat(from number in Enumerable.Range(-10, 21) select ((number, 25), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 1), mG:(8, 8), pGOCS:2, sEW:((2, 2, 0, 0), (true, false, false)),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 40, 1), 0, (0, 0), 0, 100) },
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 40, -2), 0, (0, 0), 0, 100), ((14, 40, -1), 5, (3, 0), 0, 100), ((14, 40, -1), 5, (-3, 0), 0, 100) },
                    tSCOGE:true,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (4, 8), 35) },
                    EW:new (((int left, int right, int up, int down) width, (bool x, bool y, bool independant) canBeFlipped)?, (int frame, int range) changeFrame)[] { (((1, 2, 0, 0), (true, false, false)), (1, 1)), (((1, 1, 0, 0), (true, false, false)), (1, 4)) },
                    eWO:(-10, 5, 0.65f)
                )) },
                { (14, 40, -1), new PlantElementTraits("QuiverTreeFatBranchSide",
                pGR:new PlantGrowthRules(t:(1, 1), sD:((0, 1), (true, false, false)), mG:(1, 1), pGOCS:1, sEW:((0, 1, 0, 0), (true, false, false)),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 40, 1), 0, (0, 0), 0, 100) },
                    cOGESp:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (float baseValue, float variation)? childMaxGrowthVariation, (float baseValue, float variation)? forceGrowthSpeedVariationFactor, int chance)[] { ((14, 40, -3), 5, (3, 0), 0, (-2, 0), (1, 0.1f), 100),    ((14, 40, -3), 5, (2, 0), 0, (-1, 0), (2.5f, 0.1f), 100),    ((14, 40, -3), 5, (1, 0), 0, null, (4.5f, 0.1f), 100),    ((14, 40, -3), 5, (1, 0), 0, null, (8, 0.1f), 100),    ((14, 40, -3), 5, (1, 0), 0, (-9, 7), (1, 2.5f), 35), ((14, 40, -3), 5, (1, 0), 0, (-9, 7), (4, 3), 75) },
                    tSCOGE:true,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 0), 100), ((1, 0), (true, false, false), (1, 0), 100), ((1, 0), (true, false, false), (1, 0), 100) }
                    )) },
                { (14, 40, -2), new PlantElementTraits("QuiverTreeFatBranchMiddle",
                pGR:new PlantGrowthRules(t:(1, 1), sD:((0, 1), (true, false, false)), mG:(2, 1), sEW:((1, 1, 0, 0), (true, false, false)),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 40, 1), 0, (0, 0), 0, 100) },
                    cOGESp:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (float baseValue, float variation)? childMaxGrowthVariation, (float baseValue, float variation)? forceGrowthSpeedVariationFactor, int chance)[] { ((14, 40, -3), 5, (-1, 0), 0, null, (4.5f, 0.1f), 100),    ((14, 40, -3), 5, (1, 0), 0, null, (4.5f, 0.1f), 100),    ((14, 40, -3), 5, (-1, 0), 0, null, (8, 0.1f), 100),    ((14, 40, -3), 5, (1, 0), 0, null, (8, 0.1f), 100),    ((14, 40, -3), 5, (0, 0), 0, null, (10000, 0.1f), 100),    ((14, 40, -3), 5, (1, 0), 0, (-9, 5), (2.5f, 3.5f), 75) },
                    tSCOGE:true
                )) },
                { (14, 40, -3), new PlantElementTraits("QuiverTreeTerminalBranch",
                pGR:new PlantGrowthRules(t:(1, 1), mG:(10, 1), sD:((0, 1), (true, false, false)),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 40, 1), 0, (0, 0), 0, 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 0), 100), ((1, 0), (true, false, false), (1, 0), 100), ((1, 0), (true, false, false), (2, 0), 100), ((1, 0), (true, false, false), (3, 0), 100), ((1, 0), (true, false, false), (4, 0), 100) }
                ), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 1), null) }) },
                { (14, 40, 1), new PlantElementTraits("QuiverTreeLeaves", stick:((0, 1), (false, false)), fMG:(4, 6),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0), (1, -1) }, "QuiverTreeLeaves", 11),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), null), ((1, -1), null) }) },

                { (14, 41, 0), new PlantElementTraits("GiantQuiverTreeTrunk", rET:(from number in Enumerable.Range(0, 45) select ((0, number), (true, false))).ToArray().Concat(from number in Enumerable.Range(-16, 33) select ((number, 42), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 1), mG:(16, 8), pGOCS:2, sEW:((3, 3, 0, 0), (true, false, false)),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 41, 1), 0, (0, 0), 0, 100) },
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 41, -1), 0, (0, 0), 0, 50), ((14, 41, -2), 5, (3, 0), 0, 100), ((14, 41, -2), 5, (-3, 0), 0, 100) },
                    tSCOGE:true,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (8, 4), 35) },
                    EW:new (((int left, int right, int up, int down) width, (bool x, bool y, bool independant) canBeFlipped)?, (int frame, int range) changeFrame)[] { (((2, 3, 0, 0), (true, false, false)), (2, 1)), (((2, 2, 0, 0), (true, false, false)), (2, 2)), (((1, 2, 0, 0), (true, false, false)), (3, 2)), (((1, 1, 0, 0), (true, false, false)), (4, 2)) },
                    eWO:(-16, 8, 0.65f)
                )) },
                { (14, 41, -1), new PlantElementTraits("GiantQuiverTreeBranchMiddle",
                pGR:new PlantGrowthRules(t:(1, 1), sD:((0, 1), (true, false, false)), mG:(12, 8), pGOCS:2, sEW:((0, 1, 0, 0), (true, false, false)),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 41, 1), 0, (0, 0), 0, 100) },
                    gAC:(new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, int chance)[] { ((14, 41, -3), 5, (-3, 0), 100), ((14, 41, -3), 5, (3, 0), 100) }, (8, 4), 50),
                    tSCOGE:true
                )) },
                { (14, 41, -2), new PlantElementTraits("GiantQuiverTreeBranchSide",
                pGR:new PlantGrowthRules(t:(1, 1), sD:((0, 1), (true, false, false)), mG:(12, 8), gSVF:(0.7f, 0.3f), pGOCS:2, sEW:((0, 1, 0, 2), (true, false, false)),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 41, 1), 0, (0, 0), 0, 100) },
                    gAC:(new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, int chance)[] { ((14, 41, -3), 5, (-3, 0), 100), ((14, 41, -3), 5, (3, 0), 100) }, (8, 4), 50),
                    tSCOGE:true,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 0), 100), ((1, 0), (true, false, false), (1, 0), 100), ((1, 0), (true, false, false), (2, 0), 100), ((1, 0), (true, false, false), (2, 0), 100), ((1, 0), (true, false, false), (3, 0), 100), ((1, 0), (true, false, false), (4, 0), 100), ((1, 0), (true, false, false), (5, 0), 100), ((1, 0), (true, false, false), (6, 0), 100) }
                    )) },
                { (14, 41, -3), new PlantElementTraits("GiantQuiverTreeTerminalBranch",
                pGR:new PlantGrowthRules(t:(1, 1), sD:((0, 1), (true, false, false)), mG:(6, 6), gSVF:(1.5f, 1), sEW:((0, 1, 0, 2), (true, false, false)),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((14, 41, 1), 0, (0, 0), 0, 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 0), 100), ((1, 0), (true, false, false), (1, 1), 100), ((1, 0), (true, false, false), (2, 1), 100), ((1, 0), (true, false, false), (4, 0), 100), ((1, 0), (true, false, false), (7, 0), 100), ((1, 0), (true, false, false), (10, 0), 100) }
                    )) },
                { (14, 41, 1), new PlantElementTraits("GiantQuiverTreeLeaves", stick:((0, 1), (false, false)), fMG:(6, 11),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0), (1, -1) }, "QuiverTreeGiantLeaves", 18),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), null), ((1, -1), null) }) },



                { (20, 0, 0), new PlantElementTraits("Vine", rET:(from number in Enumerable.Range(0, 15) select ((0, -number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(10, 50),
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((0, 0, 1), 0, (0, 0), 0, (3, 4), 100) },
                    lC:true,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (2, 0), 100), ((-1, 0), (true, false, false), (2, 0), 100) },
                    lPM:true
                )) },
                { (20, 1, 0), new PlantElementTraits("ObsidianVine", rET:(from number in Enumerable.Range(0, 8) select ((0, -number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 3), mG:(6, 14),
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((0, 0, 1), 0, (0, 0), 0, (3, 3), 100) },
                    lC:true,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (2, 0), 100), ((-1, 0), (true, false, false), (2, 0), 100) },
                    lPM:true
                )) },
                { (20, 2, 0), new PlantElementTraits("IceVine", rET:(from number in Enumerable.Range(0, 20) select ((0, -number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(15, 85),
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((0, 0, 1), 0, (0, 0), 0, (3, 4), 100) },
                    lC:true,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (2, 0), 100), ((-1, 0), (true, false, false), (2, 0), 100) },
                    lPM:true
                )) },
                { (20, 3, 0), new PlantElementTraits("BluebellVine", rET:(from number in Enumerable.Range(0, 20) select ((0, -number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(15, 25),
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((20, 3, 1), 0, (0, 0), 0, (3, 4), 100) },
                    lC:true,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (2, 0), 100), ((-1, 0), (true, false, false), (2, 0), 100) },
                    lPM:true
                )) },
                { (20, 3, 1), new PlantElementTraits("BluebellVinesFlower",
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0) }, "BluebellVinesFlower", 4)
                ) },



                { (30, 0, 0), new PlantElementTraits("Kelp", rET:(from number in Enumerable.Range(0, 5) select ((number % 2, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 2), mG:(3, 8), tCNTG:new (int type, int subType)[]{ (-2, 0), (-2, 2) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 0), 100), ((-1, 0), (true, false, false), (1, 0), 100) },
                    lPM:true
                )) },
                { (30, 1, 0), new PlantElementTraits("KelpCeiling", rET:(from number in Enumerable.Range(0, 5) select ((number % 2, -number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 2), mG:(3, 8), tCNTG:new (int type, int subType)[]{ (-2, 0), (-2, 2) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 0), 100), ((-1, 0), (true, false, false), (1, 0), 100) },
                    lPM:true
                )) },

                { (31, 0, 0), new PlantElementTraits("Algae 1 Stem", rET:(from number in Enumerable.Range(0, 5) select ((number % 2, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(4, 3), tCNTG:new (int type, int subType)[]{ (-2, 2) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 1), 65) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((31, 0, -1), 1, (-1, 0), 0, (1, 1), 90), ((31, 0, -1), 1, (1, 0), 0, (1, 1), 90) },
                    lC:true
                )) },
                { (31, 0, -1), new PlantElementTraits("Algae 1 branch",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(4, 2), hPP:fHPP["Up1Gap"],
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 1), (true, false, false), (1, 1), 100), ((0, 1), (false, false, false), (1, 1), 100) }
                )) },

                { (31, 1, 0), new PlantElementTraits("Algae Bulbous", rET:(from number in Enumerable.Range(0, 5) select ((number % 2, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(10, 32), hPP:fHPP["Up12Gap"], tCNTG:new (int type, int subType)[]{ (-2, 2) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (2, 4), 65), ((-1, 0), (true, false, false), (2, 4), 35) },
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((31, 1, -1), 0, (0, 0), 0, 100) }
                )) },
                { (31, 1, -1), new PlantElementTraits("Algae Bulbous mother branch",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(6, 6), hPP:fHPP["Up6Gap"],
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((31, 1, 1), 0, (0, 0), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((31, 1, -2), 1, (-1, 1), 0, (1, 0), 100), ((31, 1, -2), 1, (1, 1), 0, (1, 0), 100) },
                    lC:true
                )) },
                { (31, 1, -2), new PlantElementTraits("Algae Bulbous child branch",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(1, 3), hPP:fHPP["Up4Gap"],
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((31, 1, 1), 0, (0, 0), 0, 100) }
                )) },
                { (31, 1, 1), new PlantElementTraits("BulbousAlgaeLeaves", stick:((0, 0), (false, false)),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (1, 0) }, "BulbousAlgaeLeaves", 8),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), null) }
                ) },

                { (31, 2, 0), new PlantElementTraits("Algae Ceiling 1", rET:(from number in Enumerable.Range(0, 5) select ((number % 2, -number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(3, 8), tCNTG:new(int type, int subType)[] {(-2, 2) }
                )) },



                { (40, 0, 0), new PlantElementTraits("MushroomStem", rET:(from number in Enumerable.Range(0, 4) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(3, 0), mG:(2, 4), hPP:fHPP["Up2Gap"],
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((40, 0, 1), 0, (0, 0), 0, (1, 1), 100) }
                )) },
                { (40, 0, 1), new PlantElementTraits("MushroomCap", stick:((0, 1), (false, false)), fMG:(2, 4),
                framez:makeStructureFrameArray(new (int value, int range)[]{ (3, 1) }, "MushroomCap", 4, new (int value, int range)[]{ (1, 0), (1, 0), (1, 4), (1, 3) })
                ) },

                { (41, 0, 0), new PlantElementTraits("Mold",
                pGR:new PlantGrowthRules(t:(3, 2), mG:(50, 950), iPG:true, tTCTP:(5, 0)
                )) },



                { (50, 0, 0), new PlantElementTraits("ObsidianStem", rET:(from number in Enumerable.Range(0, 3) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 3), mG:(1, 3), hPP:fHPP["Up1Gap"],
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((50, 0, -1), 0, (-1, 0), 0, 100), ((50, 0, -1), 0, (1, 0), 0, 100) }
                )) },
                { (50, 0, -1), new PlantElementTraits("ObsidianBranch",
                pGR:new PlantGrowthRules(t:(1, 3), mG:(2, 1), hPP:fHPP["Up1Gap"]
                )) },



                { (60, 0, 0), new PlantElementTraits("IceGrass", rET:(from number in Enumerable.Range(0, 12) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(1, 5), hPP:fHPP["Up1Gap"],
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, true), (2, 1), 25) }
                )) },
                { (60, 1, 0), new PlantElementTraits("IceBruticStem", rET:(from number in Enumerable.Range(0, 6) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(4, 5), hPP:fHPP["Up1Gap"],
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((0, 0, 4), 0, (0, 0), 0, (0, 0), 100), ((60, 1, -1), 1, (-1, 0), 0, (3, 1), 100), ((60, 1, -1), 1, (1, 0), 0, (1, 1), 75), ((60, 1, -1), 1, (-1, 0), 0, (1, 1), 50) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, true), (2, 2), 33) }
                )) },
                { (60, 1, -1), new PlantElementTraits("IceBruticBranch",
                pGR:new PlantGrowthRules(t:(1, 0), mG:(1, 1), hPP:fHPP["Side1Gap"],
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((0, 0, 4), 0, (0, 0), 0, (0, 0), 100) }
                )) },

                { (61, 0, 0), new PlantElementTraits("IceTromelStem", rET:(from number in Enumerable.Range(0, 12) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(9, 4), hPP:fHPP["Up5Gap"],
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((61, 0, 1), 0, (0, 1), 0, (1, 1), 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (2, 0), 100) },
                    lPM:true, pMO:(4, 0, 0)
                )) },
                { (61, 0, 1), new PlantElementTraits("IceTromelFlower", stick:((0, 1), (false, false)),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0), (2, 1) }, "IceTromelFlower", 7)
                ) },

                { (61, 1, 0), new PlantElementTraits("IceKitalStem", rET:(from number in Enumerable.Range(0, 12) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(6, 3), hPP:fHPP["Up4Gap"],
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((61, 1, 1), 0, (0, 1), 0, (1, 1), 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (3, 1), 100) },
                    lPM:true, pMO:(2, 0, 0)
                )) },
                { (61, 1, 1), new PlantElementTraits("IceKitalFlower", stick:((0, 1), (false, false)),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0), (2, 1) }, "IceKitalFlower", 7)
                ) },

                { (62, 0, 0), new PlantElementTraits("IceFlokanStem", rET:(from number in Enumerable.Range(0, 20) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(16, 4), hPP:fHPP["Up4Gap"],
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((62, 0, 1), 0, (0, 1), 0, (1, 1), 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (4, 0), 100) },
                    lPM:true, pMO:(4, 0, 0)
                )) },
                { (62, 0, 1), new PlantElementTraits("IceFlokanFlower", stick:((0, 1), (false, false)),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0), (2, 1) }, "IceFlokanFlower", 13)
                ) },

                { (62, 1, 0), new PlantElementTraits("IceOctamStem", rET:(from number in Enumerable.Range(0, 20) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 0), mG:(26, 12), hPP:fHPP["Y12GapX7Gap"],
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((62, 1, 1), 0, (0, 1), 0, (1, 1), 100) },
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, true, false), (19, 0), 100), ((1, 0), (true, true, false), (3, 1), 100), ((1, 0), (true, true, false), (2, 1), 100), ((1, 0), (true, true, false), (2, 1), 100) },
                    rDG:true,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (6, 0), 100) },
                    lPM:true, pMO:(3, 0, 0)
                )) },
                { (62, 1, 1), new PlantElementTraits("IceOctamFlower", stick:((0, 1), (false, false)),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (2, 0), (2, 1) }, "IceOctamFlower", 12)
                ) },





                { (100, 0, 0), new PlantElementTraits("LanternTreeTrunk", rET:(from number in Enumerable.Range(0, 25) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(11, 0), mG:(20, 30), hPP:fHPP["Leaves"],
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((100, 0, 1), 0, (0, 0), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((100, 0, -1), 0, (0, 0), 0, (2, 5), 100) },
                    lC:true
                )) },
                { (100, 0, -1), new PlantElementTraits("LanternTreeBranch",
                pGR:new PlantGrowthRules(t:(11, 0), mG:(8, 8), sD:((1, 0), (true, false, true)), hPP:fHPP["Leaves"],
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((100, 0, 1), 0, (0, 0), 0, (1, 1), 100) },
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 1), (true, false, false), (3, 7), 100), ((0, 1), (false, false, false), (1, 1), 100) }
                )) },
                { (100, 0, 1), new PlantElementTraits("Lantern", stick:((0, 0), (false, false)), lE:(11, 1), lR:13,
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (11, 1), (11, 0) }, "Lantern", 8)
                ) },

                { (100, 1, 0), new PlantElementTraits("LanternVine", rET:(from number in Enumerable.Range(0, 10) select ((0, -number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(11, 0), mG:(3, 5), mTC:true,
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((100, 1, -1), 1, (-1, -1), 0, 100), ((100, 1, -1), 1, (1, -1), 0, 100) }
                )) },
                { (100, 1, -1), new PlantElementTraits("LanternVineBranch",
                pGR:new PlantGrowthRules(t:(11, 0), mG:(10, 3), hPP:fHPP["Leaves"],
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((100, 0, 1), 2, (0, 0), 0, 100) },
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (2, 1), 100), ((1, 0), (true, false, false), (1, 0), 100), ((1, 1), (true, false, false), (1, 0), 100), ((1, 0), (true, false, false), (1, 0), 100), ((1, -1), (true, false, false), (1, 1), 100), ((0, -1), (true, false, false), (2, 0), 100) }
                )) },

                { (100, 2, 0), new PlantElementTraits("SideLantern", rET:(from number in Enumerable.Range(0, 5) select ((0, number - 2), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(11, 0), mG:(8, 10), oMGV:true,
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((100, 0, 1), 1, (-1, -1), 0, 100) },
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 1), (true, true, false), (2, 2), 100), ((0, 1), (true, true, false), (1, 1), 100) }
                )) },



                { (101, 0, 0), new PlantElementTraits("WaxStem", rET:(from number in Enumerable.Range(0, 6) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(12, 0), mG:(2, 4), hPP:fHPP["Fire"],
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((101, 0, 1), 0, (0, 0), 0, (1, 0), 100) }
                )) },
                { (101, 0, -1), new PlantElementTraits("WaxFruitShit", stick:((0, 1), (false, false)),    // Same as WaxStem except that it sticks (so acts as a fruit/branch ??)
                pGR:new PlantGrowthRules(t:(12, 0), mG:(2, 4),
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((101, 0, 1), 0, (0, 0), 0, (1, 0), 100) }
                )) },
                { (101, 0, 1), new PlantElementTraits("CandleFlower", stick:((0, 1), (false, false)), fLAP:true, anm:fireAnimation, lE:(11, 1), lR:9) },
                { (101, 1, 1), new PlantElementTraits("CandleHolder", stick:((0, 1), (false, false)), dC:((101, 0, -1), (0, 0), 100),  // dC is WaxFruitShit
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (11, 0) }, "CandleHolder", 3)
                ) },

                { (101, 1, 0), new PlantElementTraits("ChandelierStem", rET:(from number in Enumerable.Range(0, 10) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(11, 0), mG:(2, 2), hPP:fHPP["Fire"],
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((101, 1, 1), 0, (0, 0), 0, 100) },
                    lC:true
                )) },

                { (101, 2, 0), new PlantElementTraits("CandelabrumTrunk", rET:(from number in Enumerable.Range(0, 25) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(11, 0), mG:(20, 30), hPP:fHPP["Fire"],
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((101, 1, 1), 0, (0, 0), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((101, 2, -1), 0, (0, 0), 0, (2, 5), 100) },
                    lC:true
                )) },
                { (101, 2, -1), new PlantElementTraits("CandelabrumBranch",
                pGR:new PlantGrowthRules(t:(11, 0), mG:(8, 8), sD:((1, 0), (true, false, true)), hPP:fHPP["Fire"],
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((101, 1, 1), 0, (0, 0), 0, (1, 1), 100) },
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 1), (true, false, false), (3, 7), 100), ((0, 1), (false, false, false), (1, 1), 100) }
                )) },





                { (200, 0, 0), new PlantElementTraits("FleshVine", rET:(from number in Enumerable.Range(0, 5) select ((0, -number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(8, 0), mG:(4, 6),
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (2, 0), 100), ((-1, 0), (true, false, false), (2, 0), 100) },
                    lPM:true
                )) },
                { (200, 1, 0), new PlantElementTraits("FleshTendril", rET:(from number in Enumerable.Range(0, 5) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(8, 0), mG:(4, 6),
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (2, 0), 100), ((-1, 0), (true, false, false), (2, 0), 100) },
                    lPM:true
                )) },

                { (200, 2, 0), new PlantElementTraits("FleshTrunk1", rET:(from number in Enumerable.Range(0, 5) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(8, 0), mG:(2, 3),
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((200, 2, -1), 1, (-1, 1), 0, 100), ((200, 2, -1), 1, (1, 1), 0, 100) }
                )) },
                { (200, 2, -1), new PlantElementTraits("FleshBranch1-1",
                pGR:new PlantGrowthRules(t:(8, 0), mG:(7, 10),
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((200, 2, -2), 2, (0, 0), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((200, 2, -2), 2, (0, 0), 0.5f, (2, 1), 100) },
                    lC:true,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((0, 1), (false, false, false), (2, 4), 100) },
                    lPM:true,
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 1), 100) }
                )) },
                { (200, 2, -2), new PlantElementTraits("FleshBranch1-2", rET:new ((int x, int y) pos, (bool x, bool y) baseDirectionFlip)[]{ ((1, 1), (true, false)), ((1, 2), (true, false)), ((1, 3), (true, false)), ((1, 4), (true, false)), ((1, 5), (true, false)), ((1, 6), (true, false)), ((1, 7), (true, false)), ((1, 8), (true, false)), ((1, 9), (true, false)), },
                pGR:new PlantGrowthRules(t:(8, 0), mG:(6, 4), sD:((0, 1), (false, false, false)), hPP:fHPP["Up1Gap"],
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((0, 1), (true, false, false), (2, 0), 100) }
                )) },

                { (200, 3, 0), new PlantElementTraits("FleshTrunk2", rET:(from number in Enumerable.Range(0, 5) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(8, 0), mG:(2, 3),
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((200, 3, -1), 1, (-1, 1), 0, 100), ((200, 3, -1), 1, (1, 1), 0, 100) }
                )) },
                { (200, 3, -1), new PlantElementTraits("FleshBranch2-1",
                pGR:new PlantGrowthRules(t:(8, 0), mG:(11, 10),
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((200, 3, -2), 1, (1, -1), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((200, 3, -2), 1, (1, -1), 0, (2, 1), 100) },
                    cO:(8, 0, 0), lC:true,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (3, 2), 100),       ((0, 1), (true, false, false), (5, 2), 100),   ((0, -1), (true, false, false), (4, 2), 100), ((0, -1), (true, false, false), (2, 2), 100) },
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((0, 1), (true, false, false), (1, 0), 100), ((1, 1), (true, false, false), (5, 2), 100), ((1, 0), (true, false, false), (1, 1), 100) }
                )) },
                { (200, 3, -2), new PlantElementTraits("FleshBranch2-2", rET:new ((int x, int y) pos, (bool x, bool y) baseDirectionFlip)[]{ ((1, -1), (true, false)), ((1, -2), (true, false)) },
                pGR:new PlantGrowthRules(t:(8, 0), mG:(5, 3), hPP:fHPP["Down1Gap"],
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((0, -1), (true, false, false), (2, 0), 100) }
                )) },



                { (201, 0, 0), new PlantElementTraits("BoneStalactite", rET:(from number in Enumerable.Range(0, 4) select ((0, -number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(8, 1), mG:(2, 4), hPP:fHPP["Down2Gap"],
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((201, 0, -1), 0, (-1, 0), 0, 100), ((201, 0, -1), 0, (1, 0), 0, 100) }
                )) },
                { (201, 0, -1), new PlantElementTraits("BoneBranch",
                pGR:new PlantGrowthRules(t:(8, 1), mG:(1, 0)
                )) },
                { (201, 1, 0), new PlantElementTraits("BoneStalagmite", rET:(from number in Enumerable.Range(0, 4) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(8, 1), mG:(2, 4), hPP:fHPP["Up2Gap"],
                    cOGE:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((201, 0, -1), 0,(-1, 0), 0, 100), ((201, 0, -1), 0, (1, 0), 0, 100) }
                )) },



                { (202, 0, 0), new PlantElementTraits("HairBody", iC:true,
                pGR:new PlantGrowthRules(t:(8, 2), mG:(8, 22),
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, true, false), (1, 0), 66), ((-1, 0), (true, true, false), (1, 0), 34) },
                    lDG:true, rDG:true, dGO:(1, 0, 0)
                )) },

                { (202, 1, 0), new PlantElementTraits("HairLong", iC:true,
                pGR:new PlantGrowthRules(t:(8, 2), mG:(12, 88), gSVF:(0.75f, 2),
                    PM:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (1, 1), 100), ((-1, 0), (true, false, false), (3, 2), 100), ((-1, 0), (true, false, false), (1, 1), 100), ((1, 0), (true, false, false), (3, 2), 100) },
                    lPM:true
                )) },




                { (300, 0, 0), new PlantElementTraits("LollipopSpiralTrunk", rET:(from number in Enumerable.Range(0, 32) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 1), mG:(18, 10), hPP:fHPP["Leaves"],// sEW:((1, 0, 0, 0), (true, false, false)),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((300, 0, 1), 0, (0, 1), 0, 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, true), (4, 8), 65) }
                )) },
                { (300, 0, 1), new PlantElementTraits("LollipopSpiralFlower", stick:((0, 1), (true, false)), fMG:(4, 1),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (13, 0), (13, -1), (13, -2) }, "LollipopSpiralFlower", 6)
                ) },

                { (300, 1, 0), new PlantElementTraits("LollipopRayTrunk", rET:(from number in Enumerable.Range(0, 26) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 1), mG:(12, 10), hPP:fHPP["Leaves"],// sEW:((1, 0, 0, 0), (true, false, false)),
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((300, 1, 1), 0, (0, 1), 0, 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, true), (4, 6), 65) }
                )) },
                { (300, 1, 1), new PlantElementTraits("LollipopRayFlower", stick:((0, 1), (true, false)), fMG:(4, 1),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (13, 0), (13, -1) }, "LollipopRayFlower", 6)
                ) },

                { (300, 10, 0), new PlantElementTraits("LollipopRoundTrunk", rET:(from number in Enumerable.Range(0, 26) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 1), mG:(5, 4), hPP:fHPP["Leaves"],
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((300, 10, 1), 0, (0, 1), 0, 100) },
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, true), (2, 1), 35) }
                )) },
                { (300, 10, 1), new PlantElementTraits("LollipopRoundFlower", stick:((0, 1), (true, false)), fMG:(2, 3),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (13, 0), (13, -1) }, "LollipopRoundFlower", 6)
                ) },

                { (301, 0, 0), new PlantElementTraits("CandyCaneSmall", rET:(from number in Enumerable.Range(0, 6) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(13, 0), mG:(4, 4),
                    fWOMP:(new (int type, int subType)[]{ (13, 0), (13, -1), (13, -1), (13, 0), (13, 0), (13, -1) }, 6),
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, true, false), (1, 0), 100), ((2, 0), (true, true, false), (1, 0), 100) },
                    rDG:true, dGO:(-3, 1, 1),
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, true), (1, 1), 20) }
                )) },

                { (301, 1, 0), new PlantElementTraits("CandyCaneMedium", rET:(from number in Enumerable.Range(0, 15) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(13, 0), mG:(14, 6),
                    fWOMP:(new (int type, int subType)[]{ (13, 0), (13, -1), (13, -1), (13, 0), (13, 0), (13, -1) }, 6),
                    DG:new ((int x, int y) direction, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, true, false), (1, 0), 100) },
                    lDG:true, rDG:true, dGO:(-6, 2, 1),
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, true), (3, 3), 35) }
                )) },

                { (302, 0, 0), new PlantElementTraits("CottonCandyTreeTrunk", rET:(from number in Enumerable.Range(0, 26) select ((0, number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(1, 1), mG:(15, 20), hPP:fHPP["Leaves"],
                    cOGS:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, int chance)[] { ((302, 0, 1), 0, (0, 1), 0, 100) },
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((302, 0, 2), 0, (-2, 0), 0, (2, 1), 75), ((302, 0, 2), 0, (2, 0), 0, (0, 1), 100), ((302, 0, 2), 0, (0, 0), 0, (1, 0), 75) },
                    cO:(3, 1, 0.3f), lC:true,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, true), (4, 4), 35) }
                )) },
                { (302, 0, 1), new PlantElementTraits("CottonCandyTreeFlowerSticky", stick:((0, 1), (true, false)), fMG:(6, 3),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (13, 1), }, "CottonCandyFlower", 10)
                ) },
                { (302, 0, 2), new PlantElementTraits("CottonCandyTreeFlower", fMG:(6, 3),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (13, 1), }, "CottonCandyFlower", 10)
                ) },

                { (302, 1, 0), new PlantElementTraits("CottonCandyBush", fMG:(6, 6), rET:(from number in Enumerable.Range(0, 8) select ((0, number), (true, false))).ToArray(),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (13, 1), }, "CottonCandyBushFlower", 13)
                ) },


                { (302, 2, 0), new PlantElementTraits("CottonCandyVine", rET:(from number in Enumerable.Range(0, 20) select ((0, -number), (true, false))).ToArray(),
                pGR:new PlantGrowthRules(t:(13, 1), mG:(10, 25),
                    C:new ((int type, int subType, int subSubType) child, int dirType, (int x, int y) mod, float failMGIncrease, (int frame, int range) birthFrame, int chance)[] { ((302, 2, 1), 0, (0, 0), 0, (4, 3), 90) },
                    lC:true,
                    PM:new ((int x, int y) mod, (bool x, bool y, bool independant) canBeFlipped, (int frame, int range) changeFrame, int chance)[] { ((1, 0), (true, false, false), (2, 0), 100), ((-1, 0), (true, false, false), (2, 0), 100) },
                    lPM:true
                )) },
                { (302, 2, 1), new PlantElementTraits("CottonCandyTreeFlower", fMG:(4, 4),
                framez:makeStructureFrameArray(new (int type, int subType)[]{ (13, 1), }, "CottonCandyFlower", 10)
                ) },
            };

            foreach ((int type, int subType, int subSubType) typeToSet in plantElementTraitsDict.Keys) { plantElementTraitsDict[typeToSet].setType(typeToSet); }
        }














        public class PlantTraits : BaseTraits
        {
            public string scientificName;

            public (int type, int subType, int subSubType) plantElementType;
            public (int type, int subType)? initFailType;
            public int minGrowthForValidity;

            public HashSet<(int type, int subType)> soilType;
            public ((int type, int subType) tile, (int x, int y) range)? tileNeededClose;
            public (HashSet<(int type, int subType)> plantType, (int x, int y) range)? plantNeededClose;

            public (int r, int g, int b)? fullPlantHue;
            public bool doesFPHOverride;
            public (int r, int g, int b)? fullPlantShade;
            public bool doesFPSOverride;
            public ((int type, int subType) type, ColorRange colorRange)[] colorOverrideArray;
            public float renderingPriority;

            public bool isGround;
            public bool isCeiling;
            public bool isSide;
            public bool isEveryAttach;
            public bool isJesus;

            public bool isWater;
            public bool isAmphibious;

            public bool isLuminous;
            public bool isClimbable;

            public (int x, int y)? forbiddenSpawnRange;
            public ((int baseValue, int variation) chance, (int x, int y) range)? propagateOnSuccess;

            public bool isOldBuggySystem;

            public PlantTraits(string n, string sName = "", float rP = 0, (int type, int subType)? iFT = null, int mGFV = 1,
                HashSet<(int type, int subType)> sT = null, ((int type, int subType) tile, (int x, int y) range)? tNC = null, (HashSet<(int type, int subType)> plantType, (int x, int y) range)? pNC = null,
                ((int type, int subType) type, ColorRange colorRange)[] cOverride = null, ((int r, int g, int b) shade, bool overridePlantElementShade)? fPS = null, ((int r, int g, int b) hue, bool overridePlantElementHue)? fPH = null,
                bool C = false, bool S = false, bool EA = false, bool J = false, bool W = false, bool A = false, bool lum = false, bool cl = false, (int x, int y)? fSR = null, ((int baseValue, int variation) chance, (int x, int y) range)? pOS = null, bool iOBS = false)
            {
                megaType = 2;
                name = n;
                scientificName = sName;

                initFailType = iFT;
                minGrowthForValidity = mGFV;

                soilType = sT;
                tileNeededClose = tNC;
                plantNeededClose = pNC;

                fullPlantHue = fPH != null ? fPH.Value.hue : globalNullTuple3;
                doesFPHOverride = fPH != null && fPH.Value.overridePlantElementHue;
                fullPlantShade = fPS != null ? fPS.Value.shade : globalNullTuple3;
                doesFPSOverride = fPS != null && fPS.Value.overridePlantElementShade;
                colorOverrideArray = cOverride;
                renderingPriority = rP;

                isCeiling = C;
                isSide = S;
                isEveryAttach = EA;
                isJesus = J;
                isGround = !isCeiling && !isSide && !isEveryAttach && !isJesus;

                isWater = W;
                isAmphibious = A;

                isLuminous = lum;
                isClimbable = cl;

                forbiddenSpawnRange = fSR;
                propagateOnSuccess = pOS;

                isOldBuggySystem = iOBS;
            }
        }

        public static Dictionary<(int type, int subType), PlantTraits> plantTraitsDict;
        public static void makePlantTraitsDict()
        {
            plantTraitsDict = new Dictionary<(int type, int subType), PlantTraits>()
            {
                { (-1, 0), new PlantTraits("Error Plant") },

                { (0, 0), new PlantTraits("Grass", rP:0, pOS:((1, 5), (7, 5))) },
                { (0, 1), new PlantTraits("Wheat", rP:4, pOS:((5, 7), (7, 5)),
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), famousColorRanges["CerealStem"]) }) },
                { (0, 2), new PlantTraits("Cortaderia", rP:-1, sName:"Cortaderia selloana", pOS:((0, 4), (3, 2)),
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((50, 0, 20), (120, 20, 30), (50, 0, 20))), ((2, 0), new ColorRange((255, 0, 10), (210, 20, 15), (160, -10, 20))) }) },
                { (0, 3), new PlantTraits("Red Glasswort", rP:200, pOS:((1, 6), (5, 2)),
                sT:new HashSet<(int type, int subType)> { (1, 0), (6, 0), (6, 1) }, tNC:((-2, 2), (6, 3)), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((150, -15, 20), (60, 10, 15), (65, 15, 15))) }) },
                { (0, 4), new PlantTraits("Feather Grass", sName:"Stipa pennata", rP:1.1f, pOS:((1, 5), (7, 5)),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, -3), new ColorRange((140, 10, 20), (150, 10, 20), (100, -10, 20))), ((1, -2), new ColorRange((160, 10, 20), (170, 10, 20), (130, -10, 20))), ((1, -1), new ColorRange((180, 10, 20), (190, 10, 20), (160, -10, 20))), ((1, 0), new ColorRange((50, 5, 10), (95, 10, 15), (20, -10, 5))) }) },
                { (0, 5), new PlantTraits("Big Bluestem", sName:"Andropogon gerardi", rP:1.05f, fSR:(1, 1), pOS:((0, 3), (9, 4)),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, -1), new ColorRange((60, 5, 20), (40, -5, 15), (60, 5, 20))), ((1, 0), new ColorRange((40, 5, 10), (85, 10, 15), (45, -10, 5))) }) },
                { (0, 6), new PlantTraits("Switchgrass", sName:"Panicum virgatum", rP:1.06f, fSR:(1, 1), pOS:((0, 3), (9, 4)),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((90, 0, 15), (135, 10, 15), (60, -10, 10))) }) },
                { (0, 7), new PlantTraits("Woodgrass", sName:"Sorghastrum nutans", rP:1.08f, fSR:(1, 1), pOS:((0, 3), (9, 4)),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, -1), new ColorRange((200, 15, 20), (150, -5, 15), (90, -5, 10))), ((1, 0), new ColorRange((70, 0, 15), (100, 10, 15), (80, -10, 15))) }) },
                { (0, 8), new PlantTraits("Vetiver", sName:"Chrysopogon zizanioides", rP:1.07f, fSR:(1, 1), pOS:((0, 3), (9, 4)),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, -1), new ColorRange((170, 15, 20), (130, 0, 15), (130, -5, 15))), ((1, 0), new ColorRange((85, 0, 15), (110, 10, 15), (60, -10, 15))) }) },

                { (1, 0), new PlantTraits("Suave Tulip", sName:"Tulipa suaveolens", rP:10, pOS:((2, 3), (14, 5)),
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((2, 0), new ColorRange((230, 10, 25), (0, 0, 0), (0, -20, 10))) }) },
                { (1, 1), new PlantTraits("Allium", rP:5,
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((2, 0), new ColorRange((140, 0, 30), (80, 50, 30), (220, 0, 30))) }) },
                { (1, 2), new PlantTraits("Big Flower", rP:-1,
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((2, 0), new ColorRange((170, 0, 30), (80, 50, 30), (190, 0, 30))) }) },
                { (1, 3), new PlantTraits("Bluebell", rP:1, pOS:((2, 6), (12, 5)),
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((2, 0), new ColorRange((120, -10, 10), (100, 0, 10), (230, 10, 15))) }) },
                { (1, 4), new PlantTraits("Dragon's mouth orchid", rP:80, pOS:((0, 3), (8, 2)),
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1), (2, 3) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((2, 0), new ColorRange((205, -10, 15), (105, 0, 15), (235, 10, 15))) }) },
                { (1, 5), new PlantTraits("Rose Pogonia", rP:60, pOS:((0, 3), (8, 2)),
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1), (2, 3) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((2, 0), new ColorRange((235, -10, 15), (190, 0, 15), (235, 10, 15))) }) },
                { (1, 6), new PlantTraits("Small White Lady's Slipper", rP:100, pOS:((2, 4), (6, 2)),
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1), (2, 3) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((2, 0), new ColorRange((235, 10, 10), (240, 5, 10), (245, 0, 10))) }) },
                { (1, 7), new PlantTraits("Poison Flag", rP:20, pOS:((2, 4), (6, 2)),
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1), (2, 3) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((2, 0), new ColorRange((75, 15, 15), (20, 10, 10), (160, -15, 20))) }) },
                { (1, 8), new PlantTraits("Goldenrod", sName:"Solidago patula", rP:4, pOS:((0, 2), (14, 3)),
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1), (2, 3) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((50, 5, 15), (55, -5, 15), (15, 0, 5))), ((2, 0), new ColorRange((245, 5, 15), (215, -5, 15), (25, 0, 5))) }) },
                { (1, 9), new PlantTraits("Wild sage", sName:"Salvia nemorosa", rP:0.5f, pOS:((3, 4), (8, 3)),
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((50, 5, 10), (95, 10, 15), (20, -10, 5))), ((2, 0), new ColorRange((100, 20, 15), (60, 0, 10), (135, -20, 20))) }) },
                { (1, 10), new PlantTraits("Nodding sage", sName:"Salvia nutans", rP:0.45f, pOS:((1, 3), (8, 3)),
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((50, 5, 10), (95, 10, 15), (20, -10, 5))), ((2, 0), new ColorRange((100, 20, 15), (60, 0, 10), (135, -20, 20))) }) },
                { (1, 11), new PlantTraits("Wild Tulip", sName:"Tulipa sylvestris", rP:11, pOS:((2, 3), (14, 5)),
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((2, 0), new ColorRange((250, 10, 20), (210, -10, 15), (70, 5, 5))) }) },
                { (1, 12), new PlantTraits("Nodding Thistle", sName:"Carduus nutans", rP:-1, fSR:(2, 1), pOS:((0, 2), (12, 5)), A:true,
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((85, 0, 10), (115, 15, 15), (90, -10, 15))), ((2, 0), new ColorRange((205, 0, 15), (45, 0, 15), (205, 10, 15))) }) },

                { (2, 0), new PlantTraits("Cattail", rP:3, pOS:((0, 4), (5, 2)), W:true,
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1), (2, 3) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((2, 0), new ColorRange((120, 30, 30), (40, 0, 20), (20, -10, 10))), ((2, 1), new ColorRange((235, 0, 10), (225, 5, 10), (190, 15, 10))) }) },
                { (2, 1), new PlantTraits("Rice", rP:4, pOS:((4, 8), (9, 3)), W:true,
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1), (2, 3) }) },
                { (2, 2), new PlantTraits("Reed", rP:-10, pOS:((3, 7), (11, 4)), W:true,
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1), (2, 3) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((25, 0, 15), (80, -10, 20), (45, 10, 20))), ((2, 0), new ColorRange((70, 10, 10), (30, 0, 5), (40, -10, 5))) }) },
                { (2, 3), new PlantTraits("Papyrus", rP:-8, pOS:((1, 2), (15, 4)), fPS:((30, 40, 25), false), W:true,
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1), (2, 3) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((165, 20, 15), (230, -15, 20), (120, 10, 10))), ((2, 0), new ColorRange((255, 0, 10), (210, 20, 15), (160, -10, 20))) }) },
                { (2, 4), new PlantTraits("Bladderwort", rP:50, sName:"Utricularia vulgaris", pOS:((1, 3), (11, 0)), J:true,
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((100, 5, 10), (60, -5, 10), (75, -10, 10))), ((2, 0), new ColorRange((220, 10, 20), (220, -10, 20), (25, 0, 5))) }) },

                { (3, 0), new PlantTraits("Rush", rP:2, sName:"Juncus effusus", pOS:((0, 2), (5, 2)), A:true,
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1), (2, 3) }, fPS:((15, 15, 15), false), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((75, 10, 10), (140, -15, 15), (10, 5, 5))), ((2, 0), new ColorRange((90, -15, 15), (45, 10, 10), (10, 5, 5))) }) },
                { (3, 1), new PlantTraits("Butomus", rP:1, sName:"Butomus umbellatus", pOS:((0, 2), (5, 2)), A:true,
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1), (2, 3) }, fPS:((20, 20, 20), false), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((75, 10, 10), (140, -15, 15), (10, 5, 5))), ((2, 0), new ColorRange((255, -15, 15), (255, 10, 10), (255, 5, 5))), ((2, 1), new ColorRange((255, -15, 15), (180, 10, 10), (180, 5, 5))) }) },
                { (3, 2), new PlantTraits("Marsh Pea", rP:8, pOS:((1, 3), (5, 2)), A:true,
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1), (2, 3) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((35, 0, 15), (100, -10, 20), (55, 10, 20))), ((2, 0), new ColorRange((175, 20, 20), (60, -10, 10), (295, -20, 20))) }) },
                { (3, 3), new PlantTraits("Cardinal Flower", rP:5, pOS:((3, 5), (7, 2)), A:true,
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1), (2, 3) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((45, 0, 15), (125, -10, 20), (75, 10, 20))), ((2, 0), new ColorRange((175, 10, 20), (40, -10, 10), (50, -10, 10))) }) },
                { (3, 4), new PlantTraits("Whorl Grass", rP:2, pOS:((0, 2), (12, 3)), A:true,
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((120, 5, 15), (165, -10, 30), (110, 15, 20))) }) },
                { (3, 5), new PlantTraits("Glaucous Parnassia", rP:7, pOS:((0, 2), (9, 2)), A:true,
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1), (2, 3) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((35, 5, 10), (55, 15, 15), (10, 0, 5))), ((2, 0), new ColorRange((225, 0, 15), (225, 0, 15), (225, 10, 15))) }) },
                { (3, 6), new PlantTraits("Marsh Cinquefoil", rP:5, pOS:((3, 5), (11, 3)), A:true,
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1), (2, 3) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((90, -10, 20), (60, 10, 15), (30, 0, 10))), ((2, -1), new ColorRange((90, 15, 20), (15, 0, 10), (65, -10, 15))), ((2, 0), new ColorRange((130, 15, 20), (30, 0, 10), (60, -10, 15))), ((2, 1), new ColorRange((40, 10, 10), (10, 0, 5), (10, -5, 5))) }) },

                { (4, 0), new PlantTraits("Cactus", rP:-10,
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((150, 0, 10), (175, 15, 15), (80, -10, 10))) }) },

                { (4, 10), new PlantTraits("Filamentous Yucca", rP:-8, pOS:((0, 2), (25, 16)),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, -1), new ColorRange((65, 10, 15), (85, -15, 20), (30, 5, 10))), ((1, 0), new ColorRange((90, 10, 15), (110, -15, 20), (50, 10, 10))), ((2, 0), new ColorRange((250, 10, 15), (250, 10, 15), (220, -10, 15))) }) },
                { (4, 11), new PlantTraits("Flaccid Yucca", rP:-8, pOS:((0, 2), (25, 16)),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, -1), new ColorRange((65, 10, 15), (85, -15, 20), (30, 5, 10))), ((1, 0), new ColorRange((90, 10, 15), (110, -15, 20), (50, 10, 10))), ((2, 0), new ColorRange((250, 10, 15), (250, 10, 15), (220, -10, 15))) }) },

                { (4, 20), new PlantTraits("Desert Thumb", sName:"Cynomorium coccineum", rP:1000, pOS:((0, 2), (4, 2)),
                pNC:(new HashSet<(int type, int subType)> { (14, 30), (14, 31) }, (6, 3)), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((105, -5, 10), (55, 0, 5), (15, 5, 5))), ((2, 0), new ColorRange((60, -5, 10), (25, 0, 5), (30, 5, 5))) }) },

                { (4, 30), new PlantTraits("Yellow Cistanche", sName:"Cistanche deserticola", rP:200, pOS:((0, 3), (8, 2)),
                pNC:(new HashSet<(int type, int subType)> { (14, 30), (14, 31) }, (8, 4)), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((140, 10, 15), (115, 10, 15), (30, -10, 10))), ((2, 0), new ColorRange((225, 5, 15), (215, 5, 15), (80, -10, 10))), ((2, 1), new ColorRange((190, 5, 15), (180, 5, 15), (65, -10, 10))) }) },

                { (4, 40), new PlantTraits("Saltbush", sName:"Atriplex polycarpa", rP:0.5f,
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, -1), new ColorRange((140, 5, 10), (145, 0, 10), (125, 10, 15))), ((1, 0), new ColorRange((95, 5, 10), (115, 0, 10), (80, 10, 15))) }) },

                { (5, 0), new PlantTraits("Sphagnum Moss", rP:-2, A:true,
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((140, 20, 20), (175, -20, 25), (0, 5, -15))) }) },
                { (5, 1), new PlantTraits("Red Sphagnum Moss", rP:-1, A:true,
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((160, 15, 20), (70, -10, 10), (100, -10, 10))) }) },



                { (10, 0), new PlantTraits("Tree", rP:-35, iOBS:true,
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1) }) },
                { (10, 1), new PlantTraits("Jungle Tree", rP:-40, iOBS:true,
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1) }) },
                { (10, 2), new PlantTraits("Weeping Willow", rP:-65, iOBS:true,
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1) }, tNC:((-2, 0), (3, 3)), fPS:((35, 35, 35), false), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((60, -10, 20), (145, 20, 20), (80, -15, 20))), ((1, 1), new ColorRange((100, -10, 15), (85, 5, 15), (80, 10, 15))) }) },
                { (10, 3), new PlantTraits("Alder", rP:-130, A:true,
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((40, 10, 15), (80, -15, 15), (20, 5, 10))), ((1, 1), new ColorRange((85, -5, 10), (75, 5, 10), (60, -10, 10))) }) },

                { (11, 0), new PlantTraits("Fir", rP:-100, iOBS:true,
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1), (2, 2) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((5, 0, 20), (65, -15, 20), (45, 15, 20))), ((1, 1), new ColorRange((80, -10, 20), (55, 10, 20), (35, -10, 20))) }) },
                { (11, 1), new PlantTraits("Up Fir", rP:-120, iOBS:true,
                sT:new HashSet<(int type, int subType)> { (2, 0), (2, 1), (2, 2) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((5, 0, 20), (65, -15, 20), (45, 15, 20))), ((1, 1), new ColorRange((80, -10, 20), (55, 10, 20), (35, -10, 20))) }) },

                { (12, 0), new PlantTraits("Mangrove Tree", rP:-50, W:true, iOBS:true,
                sT:new HashSet<(int type, int subType)> { (2, 1) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 1), new ColorRange((115, -10, 20), (85, 10, 20), (65, -10, 20))) }) },
                { (12, 1), new PlantTraits("Bald Cypress", rP:-200, W:true, iOBS:true,
                sT:new HashSet<(int type, int subType)> { (2, 1) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((180, -25, 15), (90, 15, 10), (15, 5, 5))), ((1, 1), new ColorRange((165, -10, 20), (145, 10, 20), (125, -10, 20))) }) },

                { (13, 0), new PlantTraits("Cheering Willow", rP:-60, iOBS:true,
                tNC:((-3, 0), (3, 3)), fPS:((50, 50, 50), false), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((220, -10, 20), (140, 20, 20), (180, -15, 20))), ((1, 1), new ColorRange((100, -10, 15), (85, 5, 15), (80, 10, 15))) }) },

                { (14, 0), new PlantTraits("Giant Baobab", rP:-400, iOBS:true,
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((90, -5, 20), (80, 15, 15), (35, -10, 10))), ((1, 1), new ColorRange((215, 10, 15), (155, 0, 10), (105, -20, 10))) }) },
                { (14, 1), new PlantTraits("Suarez Baobab", rP:-300, iOBS:true,
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((90, -5, 20), (80, 15, 15), (35, -10, 10))), ((1, 1), new ColorRange((160, 10, 0), (135, 5, 0), (105, -10, 0))) }) },

                { (14, 10), new PlantTraits("Yucca Tree", rP:-25,
                fPS:((25, 25, 15), false), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, -1), new ColorRange((65, 10, 15), (85, -15, 20), (30, 5, 10))), ((1, 0), new ColorRange((90, 10, 15), (110, -15, 20), (50, 10, 10))), ((1, 1), new ColorRange((135, 10, 0), (125, 5, 0), (110, -10, 0))) }) },
                { (14, 11), new PlantTraits("Beaked Yucca", rP:-20, pOS:((0, 2), (25, 16)),
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, -1), new ColorRange((65, 10, 15), (85, -15, 20), (30, 5, 10))), ((1, 0), new ColorRange((90, 10, 15), (110, -15, 20), (50, 10, 10))), ((1, 1), new ColorRange((135, 10, 15), (125, 5, 20), (110, -10, 10))) }) },

                { (14, 20), new PlantTraits("Desert Rose", sName:"Adenium obesum", rP:-15, iOBS:true,
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((90, -5, 20), (80, 15, 15), (35, -10, 10))), ((1, 1), new ColorRange((160, 10, 0), (135, 5, 0), (105, -10, 0))), ((2, 0), new ColorRange((255, 10, 30), (110, -20, 15), (165, 10, 20))), ((2, 1), new ColorRange((255, 10, 20), (190, -10, 15), (225, 5, 15))) }) },

                { (14, 30), new PlantTraits("Black Saxaul", sName:"Haloxylon ammodendron", rP:-30, iOBS:true,
                fPS:((10, 15, 5), false), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((35, 5, 15), (85, 0, 20), (25, -5, 10))), ((1, 1), new ColorRange((115, 5, 20), (95, 0, 15), (80, -5, 10))) }) },
                { (14, 31), new PlantTraits("White Saxaul", sName:"Haloxylon persicum", rP:-10, iOBS:true,
                fPS:((10, 15, 5), false), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((70, 5, 15), (115, 0, 20), (60, -5, 10))), ((1, 1), new ColorRange((165, 5, 20), (145, 0, 15), (130, -5, 10))) }) },

                { (14, 40), new PlantTraits("Quiver tree", sName:"Aloidendron dichotomum", rP:-27,
                fPH:((10, 0, -10), false), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, -1), new ColorRange((140, -15, 15), (125, 15, 15), (25, 0, 10))), ((1, 0), new ColorRange((185, -15, 15), (160, 15, 15), (25, 0, 10))), ((1, 1), new ColorRange((150, 0, 15), (135, 0, 15), (120, 0, 10))) }) },
                { (14, 41), new PlantTraits("Giant Quiver tree", sName:"Aloidendron pillansii", rP:-123,
                fPH:((10, 0, -10), false), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, -1), new ColorRange((140, -15, 15), (125, 15, 15), (25, 0, 10))), ((1, 0), new ColorRange((185, -15, 15), (160, 15, 15), (25, 0, 10))), ((1, 1), new ColorRange((150, 0, 15), (135, 0, 15), (120, 0, 10))) }) },



                { (20, 0), new PlantTraits("Vine", rP:-120, C:true,
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((50, 0, 30), (120, 50, 30), (50, 0, 30))) }) },
                { (20, 1), new PlantTraits("Obsidian Vine", rP:-100, C:true,
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((2, 0), famousColorRanges["Obsidian"]), ((2, 1), famousColorRanges["ObsidianPollen"]) }) },
                { (20, 2), new PlantTraits("Ice Vine", rP:-110, C:true,
                sT:new HashSet<(int type, int subType)> { (-2, -1) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), famousColorRanges["IceStem"]), ((2, 0), famousColorRanges["IcePetal"]), ((2, 1), famousColorRanges["IcePollen"]) }) },
                { (20, 3), new PlantTraits("Bluebell Vine", rP:-130, C:true,
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((50, 0, 30), (120, 50, 30), (50, 0, 30))), ((2, 0), new ColorRange((100, -10, 10), (80, 0, 10), (220, 10, 15))), ((2, 1), new ColorRange((160, -10, 10), (140, 0, 10), (240, 5, 10))) }) },


                { (30, 0), new PlantTraits("Upwards Kelp", rP:0.01f, W:true,
                iFT:(2, 0)) },
                { (30, 1), new PlantTraits("Downwards Kelp", rP:0.01f, C:true, W:true ) },

                { (31, 0), new PlantTraits("Algae 1", rP:11, W:true, iOBS:true,
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((65, 0, 20), (110, -10, 20), (50, 30, 20))) }) },
                { (31, 1), new PlantTraits("Algae Bulbous", rP:-16, W:true,
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((45, 0, 10), (80, 10, 10), (30, 20, 10))) }) },
                { (31, 2), new PlantTraits("Algae Ceiling 1", rP:10, C:true, W:true,
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), new ColorRange((65, 0, 20), (110, -10, 20), (50, 30, 20))) }) },



                { (40, 0), new PlantTraits("Mushroom", rP:50) },
                { (41, 0), new PlantTraits("Mold", rP:10000, EA:true) },


                { (50, 0), new PlantTraits("Obsidian Plant", rP:100) },


                { (60, 0), new PlantTraits("Ice Grass", rP:0.1f,
                sT:new HashSet<(int type, int subType)> { (-2, -1) }, pOS:((7, 17), (15, 10)), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), famousColorRanges["IceStem"]), ((2, 0), famousColorRanges["IcePetal"]), ((2, 1), famousColorRanges["IcePollen"]) }) },
                { (60, 1), new PlantTraits("Ice Brutic", rP:15, iOBS:true,
                sT:new HashSet<(int type, int subType)> { (-2, -1) }, pOS:((0, 4), (8, 5)), cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), famousColorRanges["IceStem"]), ((2, 0), famousColorRanges["IcePetal"]), ((2, 1), famousColorRanges["IcePollen"]) }) },

                { (61, 0), new PlantTraits("Ice Tromel", rP:14,
                sT:new HashSet<(int type, int subType)> { (-2, -1) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), famousColorRanges["IceStem"]), ((2, 0), famousColorRanges["IcePetal"]), ((2, 1), famousColorRanges["IcePollen"]) }) },
                { (61, 1), new PlantTraits("Ice Kital", rP:13,
                sT:new HashSet<(int type, int subType)> { (-2, -1) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), famousColorRanges["IceStem"]), ((2, 0), famousColorRanges["IcePetal"]), ((2, 1), famousColorRanges["IcePollen"]) }) },

                { (62, 0), new PlantTraits("Ice Flokan", rP:12,
                sT:new HashSet<(int type, int subType)> { (-2, -1) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), famousColorRanges["IceStem"]), ((2, 0), famousColorRanges["IcePetal"]), ((2, 1), famousColorRanges["IcePollen"]) }) },
                { (62, 1), new PlantTraits("Ice Octam", rP:11,
                sT:new HashSet<(int type, int subType)> { (-2, -1) }, cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 0), famousColorRanges["IceStem"]), ((2, 0), famousColorRanges["IcePetal"]), ((2, 1), famousColorRanges["IcePollen"]) }) },



                { (100, 0), new PlantTraits("Lantern Tree", rP:-100, lum:true, iOBS:true) },
                { (100, 1), new PlantTraits("Lantern Vine", rP:-20, C:true, lum:true) },
                { (100, 2), new PlantTraits("Side Lantern", rP:10, S:true, lum:true) },


                { (101, 0), new PlantTraits("Candle", rP:100, lum:true,
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((11, 1), famousColorRanges["Fire"]) }) },
                { (101, 1), new PlantTraits("Chandelier", rP:-1, lum:true,
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((11, 1), famousColorRanges["Fire"]) }) },
                { (101, 2), new PlantTraits("Candelabrum", rP:-100, lum:true, iOBS:true,
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((11, 1), famousColorRanges["Fire"]) }) },




                { (200, 0), new PlantTraits("Flesh Vine", rP:10, C:true,
                mGFV:4, sT:new HashSet<(int type, int subType)> { (4, 0), (4, 2) }) },
                { (200, 1), new PlantTraits("Flesh Tendril", rP:10,
                mGFV:4, sT:new HashSet<(int type, int subType)> { (4, 0), (4, 2) }) },
                { (200, 2), new PlantTraits("Flesh Tree 1", rP:-100, iOBS:true,
                mGFV:1, sT:new HashSet<(int type, int subType)> { (4, 0), (4, 2) }) },
                { (200, 3), new PlantTraits("Flesh Tree 2", rP:-90, iOBS:true,
                mGFV:1, sT:new HashSet<(int type, int subType)> { (4, 0), (4, 2) }) },


                { (201, 0), new PlantTraits("Bone Stalactite", rP:9, C:true,
                mGFV:4, sT:new HashSet<(int type, int subType)> { (4, 1) }) },
                { (201, 1), new PlantTraits("Bone Stalagmite", rP:9,
                mGFV:4, sT:new HashSet<(int type, int subType)> { (4, 1) }) },


                { (202, 0), new PlantTraits("Body Hair", rP:5, EA:true, cl:true,
                mGFV:4, sT:new HashSet<(int type, int subType)> { (4, 0), (4, 2) }) },
                { (202, 1), new PlantTraits("Long Hair", rP:4, C:true, cl:true,
                mGFV:4, sT:new HashSet<(int type, int subType)> { (4, 0), (4, 2) }) },




                { (300, 0), new PlantTraits("Spiral Lollipop", rP:-110,
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 1), new ColorRange((165, -10, 20), (145, 0, 20), (125, 10, 20))), ((13, 0), new ColorRange((230, 0, 20), (235, 0, 20), (235, 0, 20))), ((13, -1), new ColorRange((155, -20, 15), (110, 0, 15), (180, 30, 20))), ((13, -2), new ColorRange((115, -20, 15), (70, 0, 15), (140, 30, 20))) }) },
                { (300, 1), new PlantTraits("Ray Lollipop", rP:-100,
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 1), new ColorRange((165, -10, 20), (145, 0, 20), (125, 10, 20))), ((13, 0), new ColorRange((230, 0, 20), (235, 0, 20), (235, 0, 20))), ((13, -1), new ColorRange((175, 10, 20), (70, -25, 20), (85, 25, 20))) }) },
                { (300, 10), new PlantTraits("Round Lollipop", rP:-20,
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 1), new ColorRange((190, -10, 20), (150, 0, 20), (130, 10, 20))), ((13, 0), new ColorRange((210, -25, 20), (110, -10, 20), (165, 25, 20))) }) },

                { (301, 0), new PlantTraits("Small Candy Cane", rP:-0.4325f,
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((13, 1), new ColorRange((220, -20, 20), (170, 25, 15), (190, 15, 15))), ((13, -1), new ColorRange((200, 35, 20), (35, -5, 20), (55, -10, 20))) }) },
                { (301, 1), new PlantTraits("Medium Candy Cane", rP:-10,
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((13, 1), new ColorRange((220, -20, 20), (170, 25, 15), (190, 15, 15))), ((13, -1), new ColorRange((200, 35, 20), (35, -5, 20), (55, -10, 20))) }) },

                { (302, 0), new PlantTraits("Cotton Candy Tree", rP:-120,
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((1, 1), new ColorRange((165, -10, 20), (145, 0, 20), (125, 10, 20))), ((13, 1), new ColorRange((220, -20, 20), (170, 25, 15), (190, 15, 15))) }) },
                { (302, 1), new PlantTraits("Cotton Candy Bush", rP:-15,
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((13, 1), new ColorRange((220, -20, 20), (170, 25, 15), (190, 15, 15))) }) },
                { (302, 2), new PlantTraits("Cotton Candy Vine", rP:-100, C:true,
                cOverride:new ((int type, int subType) type, ColorRange colorRange)[]{ ((13, 1), new ColorRange((220, -20, 20), (170, 25, 15), (190, 15, 15))) }) },
            };

            foreach ((int type, int subType) key in plantTraitsDict.Keys) { plantTraitsDict[key].plantElementType = (key.type, key.subType, 0); }
            foreach ((int type, int subType) key in plantTraitsDict.Keys) { plantTraitsDict[key].type = key; }
        }






        public class TerrainFeaturesTraits : BaseTraits
        {
            public (int type, int subType) tileType;
            public int layer;
            public int priority;

            public int transitionRules;
            public int maturationLevel;
            public bool meanBasedValueRequired;

            public bool inSoil;
            public bool inLiquid;
            public bool inAir;
            public bool needsQuartileFilled;
            public bool ignoreIgnore;

            public int baseThreshold;
            public (int one, int two) noiseModulos;
            public (bool one, bool two) makeNoiseMaps;
            public (int one, int two) noiseValueRanges;

            public bool isBiomeSystem;
            public (int threshold, bool reverse)? temperature;
            public (int threshold, bool reverse)? humidity;
            public (int threshold, bool reverse)? acidity;
            public (int threshold, bool reverse)? toxicity;
            public (int threshold, bool reverse)? salinity;
            public (int threshold, bool reverse)? illumination;
            public (int threshold, bool reverse)? oceanity;
            public int biomeValuesScale;
            public (int strength, int threshold)? biomeEdgeReduction;

            public Dictionary<(int type, int subType), (int type, int subType)> biomeDependantTiles;
            public bool sandStoneTransition;

            public TerrainFeaturesTraits((int type, int subType) tT, int p, int tR, int mL = 0, bool mBVR = false, int bT = 512, (int? one, int? two)? nM = null, (int? one, int? two)? nVR = null,
                (int threshold, bool reverse)? T = null, (int threshold, bool reverse)? H = null, (int threshold, bool reverse)? A = null,
                (int threshold, bool reverse)? TX = null, (int threshold, bool reverse)? S = null, (int threshold, bool reverse)? I = null,
                (int threshold, bool reverse)? O = null, int bVS = 512, (int strength, int threshold)? bER = null, bool fBS = false, bool iS = false, bool iL = false, bool iA = false, bool nQF = false, bool iI = false,
                Dictionary<(int type, int subType), (int type, int subType)> bDT = null, bool sST = false)
            {
                tileType = tT;
                priority = p;

                transitionRules = tR;
                maturationLevel = mL;
                meanBasedValueRequired = mBVR;

                inSoil = iS;
                inLiquid = iL;
                inAir = iA;
                needsQuartileFilled = nQF;
                ignoreIgnore = iI;

                baseThreshold = bT;
                noiseModulos = nM is null ? (16, 16) : (nM.Value.one ?? 16, nM.Value.two ?? 16);
                makeNoiseMaps = nM is null ? (true, true) : (nM.Value.one != null, nM.Value.two != null);
                noiseValueRanges = nVR is null ? (2048, 2048) : (nVR.Value.one ?? 2048, nVR.Value.two ?? 2048);

                if (fBS || T != null || H != null || A != null || TX != null || S != null || I != null || O != null) { isBiomeSystem = true; }
                else { isBiomeSystem = false; }
                temperature = T;
                humidity = H;
                acidity = A;
                toxicity = TX;
                salinity = S;
                illumination = I;
                oceanity = O;
                biomeValuesScale = bVS;
                biomeEdgeReduction = bER;

                biomeDependantTiles = bDT;
                sandStoneTransition = sST;
            }
        }
        public static Dictionary<string, TerrainFeaturesTraits> famousTFT;
        public static void makeFamousTerrainFeaturesTraitsDict()
        {
            famousTFT = new Dictionary<string, TerrainFeaturesTraits>
            {
                { "FILLEVERYTHING", new TerrainFeaturesTraits((1, 0), 0, -1, mL:2, iS:true, iL:true, iA:true, bT:-100000) }, // This is for debug

                { "HardRock", new TerrainFeaturesTraits((1, 1), 0, 0, iS:true, mBVR:true, bT:0) },
                { "Mold", new TerrainFeaturesTraits((5, 0), 0, 2, iS:true, bT:1024, bER:(2000, 0), bVS:1024, nM:(64, 16)) },

                { "Salt Terrain", new TerrainFeaturesTraits((6, 1), 0, 3, iS:true, bT:0, bER:(10000, 700), S:(650, true), nM:(256, 64)) },
                { "Salt Filling", new TerrainFeaturesTraits((6, 1), 0, 4, iL:true, bT:0, fBS:true, bER:(10000, 700), nM:(null, null)) },
                { "Salt Spikes", new TerrainFeaturesTraits((6, 1), 0, 5, iL:true, bT:0, bER:(10000, 700), nQF:true) },

                { "Frost Carving", new TerrainFeaturesTraits((0, 0), 0, 6, iS:true, bT:0, bER:(100, 0), nM:(null, null), iI:true) },

                { "Dirt/Mud", new TerrainFeaturesTraits((2, 0), 0, 8, mL:2, iS:true, bT:1250, bER:(2000, 250), nM:(32, null), nVR:(1500, null)) },
                { "Litter", new TerrainFeaturesTraits((2, 2), -1, 9, mL:2, iS:true, bT:1100, bER:(2000, 200), nM:(16, null), nVR:(1000, null)) },
                { "Mud/Peat", new TerrainFeaturesTraits((2, 0), 0, 13, mL:2, iS:true, bT:1250, bER:(2000, 250), nM:(32, null), nVR:(1500, null)) },

                { "DesertSand", new TerrainFeaturesTraits((8, 0), 0, 10, mL:2, iS:true, bT:1250, bER:(3000, 0), nM:(32, null), nVR:(1500, null),
                bDT:new Dictionary<(int type, int subType), (int type, int subType)>() { { (2, 2), (8, 0) }, { (2, 3), (8, 2)}, {(2, 5), (8, 4)}, {(2, 6), (8, 1)}, {(2, 7), (8, 3)} }) },
                { "DesertSandstone", new TerrainFeaturesTraits((9, 0), 0, 12, mL:0, iS:true, bT:1250, bER:(1200, 100), nM:(32, null), nVR:(1000, null), sST:true,
                bDT:new Dictionary<(int type, int subType), (int type, int subType)>() { { (2, 2), (9, 0) }, { (2, 3), (9, 2)}, {(2, 5), (9, 4)}, {(2, 6), (9, 1)}, {(2, 7), (9, 3)} }) },

                { "Salt Ground", new TerrainFeaturesTraits((6, 0), 0, 11, mL:2, iS:true, bT:1250, bER:(1000, 350), nM:(32, null), nVR:(1500, null)) },

                { "Bone", new TerrainFeaturesTraits((4, 1), 0, 1, iS:true, bT:512, H:(450, false), bVS:1024) },

                { "Skin90", new TerrainFeaturesTraits((4, 2), 0, 7, mL:1, iS:true, bT:205, nM:(32, null)) },
                { "Skin75", new TerrainFeaturesTraits((4, 2), 0, 7, mL:1, iS:true, bT:512, nM:(32, null)) },
                { "Skin40", new TerrainFeaturesTraits((4, 2), 0, 7, mL:1, iS:true, bT:1229, nM:(32, null)) },

                { "PowderedSugar", new TerrainFeaturesTraits((11, 0), 0, 10, mL:1, iS:true, bT:1250, bER:(3000, 0), nM:(32, null), nVR:(1500, null)) },
                { "PinkGranulatedSugar", new TerrainFeaturesTraits((11, 1), 0, 10, mL:1, iS:true, bT:1250, bER:(3000, 0), nM:(32, null), nVR:(1500, null)) },
                { "GingerbreadBoulders", new TerrainFeaturesTraits((12, 0), 0, 14, mL:1, iA:true, iL:true, iS:true, bT:900, nM:(16, 8), nVR:(1000, 200), bER:(1000, 0)) },
                { "GingerbreadCrust", new TerrainFeaturesTraits((12, 1), 0, 15, mL:2, iS:true, nM:(null, null)) },
                { "HardCandy", new TerrainFeaturesTraits((10, 0), 0, 16, mL:1, iS:true, bT:0, bER:(100, 500), nM:(96, 64), nVR:(800, 400)) },
            };
            int counto = 0;
            foreach (string TFTname in famousTFT.Keys) { famousTFT[TFTname].layer = counto * 2; counto++; famousTFT[TFTname].name = TFTname; }
        }







        public class BiomeTraits : BaseTraits   // -> Additional spawn attempts ? Like for modding idfk, on top of existing ones... idk uirehqdmsoijq
        {
            public int difficulty = 1;
            public (int r, int g, int b) color;
            public (int r, int g, int b) backgroundColor;
            public (Color main, Color? second, int pattern) displayColor;

            public string[] characteristics;

            public (int type, int subType) fillType;
            public (int type, int subType) tileType;
            public (int type, int subType) realTileTypeForStructures;

            public (int type, int subType) lakeType;
            public (int minHeight, int minTiles, int maxTiles) lakeSize;
            public bool invertedLakes;

            public (int one, int two) caveType;
            public bool scoreIsAdditive;
            public bool isVoronoiCave;
            public float voronoiDepth;
            public float voronoiNoisePonderation;
            public (int one, int two) textureType;
            public int connectionLayer;
            public int separatorType;
            public int antiSeparatorType;
            public float caveWidth;

            public TerrainFeaturesTraits[][] TFTArrays;

            public bool isDark;
            public bool isSlimy;
            public bool isDegraded;

            public ((int type, int subType) type, float percentage)[] entitySpawnTypes;
            public ((int type, int subType) type, float percentage)[] plantSpawnTypes;

            public BiomeTraits(string namee, (int r, int g, int b) colorToPut, ((int r, int g, int b) color, bool isVariation)? backgroundColorToPut, (Color main, Color? second, int pattern) displayColorToPut,
                ((int type, int subType) type, float percentage)[] entityTypes, ((int type, int subType) type, float percentage)[] plantTypes, string[] C = null, ((int type, int subType) type, int percentage)[] ePS = null,
                (int one, int two)? cT = null, bool sIA = false, int vD = 0, float vNP = 0.15f, (int one, int two)? txT = null, int cL = 0, int sT = 0, int aST = 0, float cW = 1, TerrainFeaturesTraits[] tFT = null,
                (int type, int subType)? fT = null, (int type, int subType)? tT = null, (int type, int subType)? rTTFS = null, (int type, int subType)? lT = null, (int minHeight, int minTiles, int maxTiles)? lS = null,
                bool S = false, bool Dg = false, bool Da = false)
            {
                megaType = 2;
                name = namee;
                color = colorToPut;
                backgroundColor = backgroundColorToPut is null ? (colorToPut.r / 2 + 266, colorToPut.g / 2 + 266, colorToPut.b / 2 + 266) : (backgroundColorToPut.Value.isVariation ? (colorToPut.r / 2 + 266 + backgroundColorToPut.Value.color.r, colorToPut.g / 2 + 266 + backgroundColorToPut.Value.color.g, colorToPut.b / 2 + 266 + backgroundColorToPut.Value.color.b) : backgroundColorToPut.Value.color);
                displayColor = displayColorToPut;

                characteristics = C ?? new string[0];

                isDark = Da;
                isSlimy = S;
                isDegraded = Dg;

                fillType = fT ?? (0, 0);
                tileType = tT ?? (1, 0);
                realTileTypeForStructures = rTTFS ?? tileType;

                lakeType = lT ?? (-2, 0);
                lakeSize = lS ?? (2, 6, 1234);
                invertedLakes = lakeType == (0, 0);

                caveType = cT ?? (1, 2);
                scoreIsAdditive = sIA;
                isVoronoiCave = caveType.one == 7 || caveType.two == 7;
                voronoiDepth = vD;
                voronoiNoisePonderation = vNP;
                textureType = txT ?? (0, 1);
                connectionLayer = cL;
                separatorType = sT;
                antiSeparatorType = aST;
                caveWidth = cW;

                if (tFT is null) { TFTArrays = new TerrainFeaturesTraits[][] { null, null, null }; }
                else
                {
                    List<TerrainFeaturesTraits> normalTFT = new List<TerrainFeaturesTraits>();
                    List<TerrainFeaturesTraits> maturationTFT = new List<TerrainFeaturesTraits>();
                    List<TerrainFeaturesTraits> postStructureMaturationTFT = new List<TerrainFeaturesTraits>();
                    foreach (TerrainFeaturesTraits TFT in tFT)
                    {
                        if (TFT.maturationLevel == 2) { postStructureMaturationTFT.Add(TFT); }
                        else if (TFT.maturationLevel == 1) { maturationTFT.Add(TFT); }
                        else { normalTFT.Add(TFT); }
                    }
                    if (normalTFT.Count == 0) { normalTFT = null; }
                    if (maturationTFT.Count == 0) { maturationTFT = null; }
                    if (postStructureMaturationTFT.Count == 0) { postStructureMaturationTFT = null; }
                    TFTArrays = new TerrainFeaturesTraits[][] { normalTFT is null ? null : normalTFT.ToArray(), maturationTFT is null ? null : maturationTFT.ToArray(), postStructureMaturationTFT is null ? null : postStructureMaturationTFT.ToArray() };
                }

                entitySpawnTypes = entityTypes;
                plantSpawnTypes = plantTypes;
            }
            public void setType((int type, int subType) typeToSet) { type = typeToSet; }
        }
        public static BiomeTraits getBiomeTraits((int type, int subType) biomeType) { return biomeTraitsDict.ContainsKey(biomeType) ? biomeTraitsDict[biomeType] : biomeTraitsDict[(-1, 0)]; }

        public static Dictionary<string, (int type, int subType)> biomeNamesToTypesDict;
        public static Dictionary<(int type, int subType), BiomeTraits> biomeTraitsDict;
        public static void makeBiomeTraitsDict()
        {
            biomeTraitsDict = new Dictionary<(int type, int subType), BiomeTraits>()
            {
                { (-1, 0), new BiomeTraits("Error",           (1200, -100, 1200), null, (Color.Fuchsia, Color.Black, 0),
                new ((int type, int subType) type, float percentage)[]{ },
                new ((int type, int subType) type, float percentage)[]{ ((-1, 0), 400) },
                C:new string[]{ "Error" },                           // Error Plant
                tT:(0, -1), lT:(0, -2), fT:(0, -3)) },

                { (0, 0),  new BiomeTraits("Cold",                  (Color.Blue.R, Color.Blue.G, Color.Blue.B), null, (Color.Blue, null, 0),
                                                                     // Frog          Worm          Fish          WaterSkipper  Dragonfly
                new ((int type, int subType) type, float percentage)[]{ ((1, 0), 20), ((4, 0), 10), ((2, 0), 50), ((5, 0), 25), ((10, 0), 5), },
                new ((int type, int subType) type, float percentage)[]{ ((0, 0), 400), ((20, 0), 200), ((2, 0), 100), ((30, 0), 400), ((30, 1), 400), },
                C:new string[]{ "Cold" }                             // Grass          Vine            Cattail        Kelp            CeilingKelp
                ) },
                { (0, 1),  new BiomeTraits("Frost",                 (Color.LightBlue.R, Color.LightBlue.G, Color.LightBlue.B), null, (Color.LightBlue, null, 0),
                                                                     // Frost Fairy
                new ((int type, int subType) type, float percentage)[]{ ((0, 2), 100), },
                new ((int type, int subType) type, float percentage)[]{ },
                C:new string[]{ "Cold", "Frozen" },                  // Nothing lol
                lT:(-2, -1)) },
                { (0, 2),  new BiomeTraits("Acid",                  (Color.Fuchsia.R, Color.Fuchsia.G, Color.Fuchsia.B), null, (Color.FromArgb(205, 0, 205), Color.FromArgb(170, 10, 170), 0),
                                                                     // Worm          Fish           WaterSkipper   Dragonfly
                new ((int type, int subType) type, float percentage)[]{ ((4, 0), 25), ((2, 0), 200), ((5, 0), 150), ((10, 0), 50), },
                new ((int type, int subType) type, float percentage)[]{ ((0, 0), 400), ((20, 0), 200), ((2, 0), 100), ((30, 0), 400), ((30, 1), 400), },
                C:new string[]{ "Cold", "Acid" },                    // Grass          Vine            Cattail        Kelp            CeilingKelp
                Dg:true) },

                { (1, 0),  new BiomeTraits("Hot",                   (Color.OrangeRed.R, Color.OrangeRed.G, Color.OrangeRed.B), null, (Color.FromArgb(190, 80, 40), null, 0),
                                                                     // Frog           Fish           WaterSkipper   Dragonfly
                new ((int type, int subType) type, float percentage)[]{ ((1, 0), 100), ((2, 0), 200), ((5, 0), 150), ((10, 0), 50), },
                new ((int type, int subType) type, float percentage)[]{ ((0, 0), 400), ((20, 0), 200), ((2, 0), 100), ((30, 0), 400), ((30, 1), 400), },
                C:new string[]{ "Hot" },                             // Grass          Vine            Cattail        Kelp            CeilingKelp
                lT:(-4, 0)) },
                { (1, 1),  new BiomeTraits("Lava Ocean",            (Color.OrangeRed.R + 90, Color.OrangeRed.G + 30, Color.OrangeRed.B), null, (Color.FromArgb(255, 130, 0), null, 0),
                                                                     // Fish
                new ((int type, int subType) type, float percentage)[]{ ((2, 0), 200), },
                new ((int type, int subType) type, float percentage)[]{ },
                C:new string[]{ "Hot", "Lava" },                     // Nothing DUH
                lT:(0, 0), lS:(3, 50, 1500),
                cT:(0, 3), txT:(0, 0), sT:1, fT:(-4, 0)) },
                { (1, 2),  new BiomeTraits("Obsidian",              (-100, -100, -100), null, (Color.Black, Color.FromArgb(30, 30, 35), 0),
                                                                     // Obsidian Fairy
                new ((int type, int subType) type, float percentage)[]{ ((0, 1), 100), },
                new ((int type, int subType) type, float percentage)[]{ ((50, 0), 400), ((20, 1), 200), ((2, 0), 100), ((30, 0), 400), ((30, 1), 400), },
                C:new string[]{ "Hot", "Obsidian" },                 // ObsidianPlant   ObsidianVine    Cattail        Kelp            CeilingKelp
                cT:(1, 4), txT:(0, 0), cW:0.3f) },

                { (2, 0),  new BiomeTraits("Flower Forest",         (Color.Green.R, Color.Green.G + 40, Color.Green.B + 80), null, (Color.MediumSeaGreen, null, 0),
                                                                     // Frog           Worm          Fish           WaterSkipper   Dragonfly
                new ((int type, int subType) type, float percentage)[]{ ((1, 0), 100), ((4, 0), 25), ((2, 0), 200), ((5, 0), 150), ((10, 0), 50), },
                new ((int type, int subType) type, float percentage)[]{ ((0, 0), 480), ((1, 0), 560), ((1, 1), 560), ((10, 2), 100), ((20, 0), 300), ((2, 0), 100), ((30, 0), 400), ((30, 1), 400), },
                C:new string[]{ "Forest" },                          // Grass          Suave Tulip    Allium         WeepingWillow   Vine            Cattail        Kelp            CeilingKelp
                txT:(0, 0),
                tFT:new TerrainFeaturesTraits[]{ famousTFT["Dirt/Mud"] }) },
                { (2, 1),  new BiomeTraits("Marsh",                 (Color.Green.R + 15, Color.Green.G + 30, Color.Green.B + 60), null, (Color.FromArgb(60, 190, 150), Color.FromArgb(40, 160, 120), 2),
                                                                     // Frog           Worm          Fish           WaterSkipper   Dragonfly
                new ((int type, int subType) type, float percentage)[]{ ((1, 0), 400), ((4, 0), 25), ((2, 0), 150), ((5, 0), 200), ((10, 0), 100), },
                new ((int type, int subType) type, float percentage)[]{ ((0, 0), 35), ((0, 2), 25), ((2, 3), 5), ((2, 2), 75), ((3, 0), 200), ((3, 1), 50), ((2, 1), 5), ((20, 0), 200), ((2, 0), 100), ((30, 0), 400), ((30, 1), 400), },
                C:new string[]{ "Grassland", "Wetland" },            // Grass         Cortaderia    Papyrus      Reed          Rush           Butomus       Rice         Vine            Cattail        Kelp            CeilingKelp
                cT:(7, 7), vD:5, lT:(-2, 0), txT:(0, 0),
                tFT:new TerrainFeaturesTraits[]{ famousTFT["Dirt/Mud"] }) },
                { (2, 2),  new BiomeTraits("Hot Desert",                (Color.LightYellow.R + 120, Color.LightYellow.G + 100, Color.LightYellow.B - 40), ((210, 150, 50), true), (Color.FromArgb(245, 230, 130), null, 0),
                                                                     // Desert Worm
                new ((int type, int subType) type, float percentage)[]{ ((4, 5), 10), },
                new ((int type, int subType) type, float percentage)[]{ ((4, 0), 25), ((4, 10), 5), ((4, 11), 5), ((14, 10), 10), ((14, 11), 5) },
                C:new string[]{ "Hot", "Desert" },                   // Cactus        Yucca filament Yucca flaccid Yucca Tree      Beaked Yucca 
                cT:(1, 5), lT:(0, 0), rTTFS:(9, 0), txT:(0, 0),
                tFT:new TerrainFeaturesTraits[]{ famousTFT["DesertSandstone"], famousTFT["DesertSand"] }) },
                { (2, 3),  new BiomeTraits("Baobab Desert",         (Color.LightYellow.R + 160, Color.LightYellow.G + 80, Color.LightYellow.B - 80), ((250, 120, 70), true), (Color.FromArgb(245, 155, 130), null, 0),
                                                                     // Desert Worm
                new ((int type, int subType) type, float percentage)[]{ ((4, 5), 10), },
                new ((int type, int subType) type, float percentage)[]{ ((14, 0), 15), ((14, 1), 20), ((14, 20), 10) },
                C:new string[]{ "Hot", "Desert" },                 // Giant Baobab   Suarez Baobab   Desert Rose
                cT:(1, 5), lT:(0, 0), rTTFS:(9, 2), txT:(0, 0),
                tFT:new TerrainFeaturesTraits[]{ famousTFT["DesertSandstone"], famousTFT["DesertSand"] }) },
                { (2, 4),  new BiomeTraits("Salt Desert",           (Color.White.R, Color.White.G, Color.White.B), null, (Color.FromArgb(255, 255, 255), Color.FromArgb(220, 220, 220), 0),

                new ((int type, int subType) type, float percentage)[]{ },
                new ((int type, int subType) type, float percentage)[]{ ((0, 3), 80) },
                C:new string[]{ "Desert", "Salty" },                  // Red Glasswort
                cT:(1, 5), lT:(-2, 2), txT:(0, 0),
                tFT:new TerrainFeaturesTraits[]{ famousTFT["Salt Ground"] }) },
                { (2, 5),  new BiomeTraits("Temperate Desert",      (Color.LightYellow.R + 80, Color.LightYellow.G + 20, Color.LightYellow.B - 20), ((180, 140, 100), true), (Color.FromArgb(220, 190, 150), null, 0),
                                                                     // Desert Worm
                new ((int type, int subType) type, float percentage)[]{ ((4, 5), 10), },
                new ((int type, int subType) type, float percentage)[]{ ((14, 40), 40), ((14, 41), 15) },
                C:new string[]{ "Desert" },                          // Quiver Tree     Giant Quiver Tree
                cT:(1, 5), lT:(0, 0), rTTFS:(9, 4), txT:(0, 0),
                tFT:new TerrainFeaturesTraits[]{ famousTFT["DesertSandstone"], famousTFT["DesertSand"] }) },
                { (2, 6),  new BiomeTraits("Cold Desert",           (Color.LightYellow.R + 140, Color.LightYellow.G + 90, Color.LightYellow.B - 60), ((230, 135, 60), true), (Color.FromArgb(245, 170, 75), null, 0),
                                                                     // Desert Worm
                new ((int type, int subType) type, float percentage)[]{ ((4, 5), 10), },
                new ((int type, int subType) type, float percentage)[]{ ((14, 30), 25), ((14, 31), 35), ((4, 20), 15), ((4, 30), 5), },
                C:new string[]{ "Cold", "Desert" },                  // Black Saxaul     White Saxaul   Desert Thumb   Yellow Cistanche
                cT:(1, 5), lT:(0, 0), rTTFS:(9, 1), txT:(0, 0),
                tFT:new TerrainFeaturesTraits[]{ famousTFT["DesertSandstone"], famousTFT["DesertSand"] }) },
                { (2, 7),  new BiomeTraits("Gray Desert",           (Color.LightGray.R, Color.LightGray.G, Color.LightGray.B), ((160, 150, 140), true), (Color.FromArgb(215, 200, 185), null, 0),
                                                                     // Desert Worm
                new ((int type, int subType) type, float percentage)[]{ ((4, 5), 10), },
                new ((int type, int subType) type, float percentage)[]{ ((4, 40), 75), },
                C:new string[]{ "Desert" },                          // Saltbush
                cT:(1, 5), lT:(0, 0), rTTFS:(9, 3), txT:(0, 0),
                tFT:new TerrainFeaturesTraits[]{ famousTFT["DesertSandstone"], famousTFT["DesertSand"] }) },
                { (2, 8),  new BiomeTraits("Bog",                   (Color.Green.R + 20, Color.Green.G - 10, Color.Green.B - 40), null, (Color.FromArgb(30, 140, 110), Color.FromArgb(70, 130, 60), 2),
                                                                     // Frog           Worm          Fish           WaterSkipper   Dragonfly
                new ((int type, int subType) type, float percentage)[]{ ((1, 0), 400), ((4, 0), 25), ((2, 0), 150), ((5, 0), 200), ((10, 0), 100), },
                new ((int type, int subType) type, float percentage)[]{ ((0, 0), 35), ((3, 2), 15), ((2, 4), 15), ((3, 3), 10), ((5, 0), 350), ((5, 1), 50), ((3, 4), 100), ((2, 2), 10), ((3, 0), 100), ((3, 1), 30), ((2, 1), 1), ((20, 0), 100), ((2, 0), 15) },
                C:new string[]{ "Wetland", "Peatland" },             // Grass         Marsh Pea     Bladderwort   Cardinal Flow Sphagnum Moss  Red Sph Moss  Whorl Grass   Reed          Rush           Butomus       Rice         Vine            Cattail
                cT:(7, 7), vD:3, vNP:0.25f, lT:(-2, 0), txT:(0, 0),
                tFT:new TerrainFeaturesTraits[]{ famousTFT["Mud/Peat"] }) },
                { (2, 9),  new BiomeTraits("Fen",                   (Color.Green.R - 20, Color.Green.G + 30, Color.Green.B + 80), null, (Color.FromArgb(20, 150, 130), Color.FromArgb(40, 120, 100), 2),
                                                                     // Frog           Worm          Fish           WaterSkipper   Dragonfly
                new ((int type, int subType) type, float percentage)[]{ ((1, 0), 400), ((4, 0), 25), ((2, 0), 150), ((5, 0), 200), ((10, 0), 100), },
                new ((int type, int subType) type, float percentage)[]{ ((0, 0), 65), ((1, 4), 15), ((1, 5), 15), ((1, 6), 10), ((1, 7), 10), ((3, 5), 10), ((3, 6), 10), ((1, 8), 10), ((3, 2), 5), ((2, 4), 5), ((5, 0), 150), ((3, 4), 200), ((2, 2), 15), ((3, 0), 100), ((3, 1), 30), ((2, 1), 1), ((20, 0), 100), ((2, 0), 15) },
                C:new string[]{ "Wetland", "Peatland" },             // Grass         DragMouthOrch Rose Pogonia  SmlWhtLdySlip Poison Flag   Glauc Parnass MrshCinqufoil Goldenrod     Marsh Pea    Bladderwort  Sphagnum Moss  Whorl Grass    Reed          Rush           Butomus       Rice         Vine            Cattail
                cT:(7, 7), vD:2, vNP:0.2f, lT:(-2, 0), txT:(0, 0),
                tFT:new TerrainFeaturesTraits[]{ famousTFT["Mud/Peat"] }) },
                { (2, 10),  new BiomeTraits("Prairie",              (Color.Green.R, Color.Green.G, Color.Green.B), null, (Color.FromArgb(70, 200, 80), null, 0),
                                                                     // Frog           Worm          Fish           WaterSkipper   Dragonfly
                new ((int type, int subType) type, float percentage)[]{ ((1, 0), 100), ((4, 0), 25), ((2, 0), 200), ((5, 0), 150), ((10, 0), 50), },
                new ((int type, int subType) type, float percentage)[]{ ((0, 5), 150), ((0, 6), 150), ((0, 7), 150), ((0, 8), 250), ((0, 1), 10), ((20, 0), 100), ((2, 0), 100), ((30, 0), 400), ((30, 1), 400), },
                C:new string[]{ "Grassland" },                       // Big Bluestem   Switchgrass    Woodgrass      Vetiver        Wheat         Vine            Cattail        Kelp            CeilingKelp
                cT:(1, 5), txT:(0, 0),
                tFT:new TerrainFeaturesTraits[]{ famousTFT["Dirt/Mud"] }) },
                { (2, 11),  new BiomeTraits("Steppe",              (Color.Green.R + 60, Color.Green.G + 20, Color.Green.B - 60), null, (Color.FromArgb(170, 190, 130), null, 0),
                                                                     // Frog           Worm          Fish           WaterSkipper   Dragonfly
                new ((int type, int subType) type, float percentage)[]{ ((1, 0), 100), ((4, 0), 25), ((2, 0), 200), ((5, 0), 150), ((10, 0), 50), },
                new ((int type, int subType) type, float percentage)[]{ ((1, 12), 7), ((1, 10), 10), ((1, 9), 25), ((1, 0), 3), ((1, 11), 5), ((0, 1), 10), ((0, 4), 600), ((20, 0), 200), ((2, 0), 100), ((30, 0), 400), ((30, 1), 400), },
                C:new string[]{ "Grassland", "Arid" },               // Noddin Thistl Nodding Sage   Wild Sage     Suave TUlip  Wild Tulip    Wheat         Feather Grass  Vine            Cattail        Kelp            CeilingKelp
                cT:(1, 5), txT:(0, 0),
                tFT:new TerrainFeaturesTraits[]{ famousTFT["Dirt/Mud"] }) },

                { (3, 0),  new BiomeTraits("Forest",                (Color.Green.R, Color.Green.G, Color.Green.B), null, (Color.FromArgb(20, 130, 40), Color.FromArgb(10, 100, 20), 1),
                                                                     // Frog           Worm          Fish           WaterSkipper   Dragonfly
                new ((int type, int subType) type, float percentage)[]{ ((1, 0), 100), ((4, 0), 25), ((2, 0), 200), ((5, 0), 150), ((10, 0), 50), },
                new ((int type, int subType) type, float percentage)[]{ ((0, 0), 600), ((0, 1), 10), ((10, 0), 200), ((10, 2), 100), ((20, 0), 200), ((2, 0), 100), ((30, 0), 400), ((30, 1), 400), },
                C:new string[]{ "Forest", "Deciduous" },             // Grass          Wheat         Tree            WeepingWillow   Vine            Cattail        Kelp            CeilingKelp
                cT:(1, 5), txT:(0, 0),
                tFT:new TerrainFeaturesTraits[]{ famousTFT["Dirt/Mud"] }) },
                { (3, 1),  new BiomeTraits("Conifer Forest",        (Color.Green.R - 120, Color.Green.G - 40, Color.Green.B + 40), null, (Color.FromArgb(30, 90, 60), Color.FromArgb(10, 60, 35), 1),
                                                                     // Frog           Worm          Fish           WaterSkipper   Dragonfly
                new ((int type, int subType) type, float percentage)[]{ ((1, 0), 100), ((4, 0), 25), ((2, 0), 200), ((5, 0), 150), ((10, 0), 50), },
                new ((int type, int subType) type, float percentage)[]{ ((0, 0), 600), ((11, 0), 200), ((11, 1), 100), ((10, 2), 100), ((20, 0), 200), ((2, 0), 100), ((30, 0), 400), ((30, 1), 400), },
                C:new string[]{ "Forest", "Coniferous" },            // Grass          Fir             UpFir           WeepingWillow   Vine            Cattail        Kelp            CeilingKelp
                cT:(1, 5), txT:(0, 0),
                tFT:new TerrainFeaturesTraits[]{ famousTFT["Dirt/Mud"], famousTFT["Litter"]/*, famousTFT["FILLEVERYTHING"]*/ }) },
                { (3, 2),  new BiomeTraits("Jungle",                (Color.Green.R + 80, Color.Green.G + 160, Color.Green.B + 40), null, (Color.FromArgb(50, 200, 40), Color.FromArgb(25, 170, 20), 1),
                                                                     // Frog           Worm          Fish           WaterSkipper   Dragonfly
                new ((int type, int subType) type, float percentage)[]{ ((1, 0), 100), ((4, 0), 25), ((2, 0), 200), ((5, 0), 150), ((10, 0), 50), },
                new ((int type, int subType) type, float percentage)[]{ ((0, 0), 600), ((10, 1), 400), ((10, 2), 100), ((20, 0), 200), ((2, 0), 100), ((30, 0), 400), ((30, 1), 400), },
                C:new string[]{ "Forest", "Deciduous" },             // Grass          JungleTree      WeepingWillow   Vine            Cattail        Kelp            CeilingKelp
                cT:(1, 5), txT:(0, 0),
                tFT:new TerrainFeaturesTraits[]{ famousTFT["Dirt/Mud"] }) },
                { (3, 3),  new BiomeTraits("Swamp",                 (Color.Green.R - 40, Color.Green.G + 40, Color.Green.B + 140), null, (Color.FromArgb(20, 130, 40), Color.FromArgb(20, 70, 90), 1),
                                                                     // Frog           Worm          Fish           WaterSkipper   Dragonfly
                new ((int type, int subType) type, float percentage)[]{ ((1, 0), 300), ((4, 0), 25), ((2, 0), 200), ((5, 0), 150), ((10, 0), 75), },
                new ((int type, int subType) type, float percentage)[]{ ((0, 0), 35), ((10, 3), 100), ((10, 2), 50), ((2, 3), 2), ((2, 2), 10), ((3, 0), 200), ((3, 1), 25), ((2, 1), 5), ((20, 0), 200), ((2, 0), 100), ((30, 0), 400), ((30, 1), 400), },
                C:new string[]{ "Forest", "Deciduous", "Wetland" },  // Grass         Alder           WeepingWillow  Papyrus      Reed          Rush           Butomus       Rice         Vine            Cattail        Kelp            CeilingKelp
                cT:(7, 7), vD:7, lT:(-2, 0), txT:(0, 0),
                tFT:new TerrainFeaturesTraits[]{ famousTFT["Dirt/Mud"] }) },
                { (3, 4),  new BiomeTraits("Mangrove",              (Color.DarkSeaGreen.R + 20, Color.DarkSeaGreen.G + 60, Color.DarkSeaGreen.B + 30), null, (Color.FromArgb(20, 130, 40), Color.FromArgb(130, 160, 145), 1),
                                                                     // Frog           Worm          Fish           Dragonfly
                new ((int type, int subType) type, float percentage)[]{ ((1, 0), 100), ((4, 0), 25), ((2, 0), 300), ((10, 0), 50), },
                new ((int type, int subType) type, float percentage)[]{ ((0, 0), 600), ((12, 0), 125), ((20, 0), 200), ((2, 0), 100), ((30, 0), 400), ((30, 1), 400), },
                C:new string[]{ "Forest", "Deciduous", "Wetland", "Salty" }, // Grass   MangroveTree    Vine            Cattail        Kelp            CeilingKelp
                cT:(7, 7), vD:12, lT:(-2, 2), txT:(0, 0),
                tFT:new TerrainFeaturesTraits[]{ famousTFT["Dirt/Mud"] }) },
                { (3, 5),  new BiomeTraits("Bluebell Forest",       (Color.Green.R - 30, Color.Green.G + 10, Color.Green.B + 50), null, (Color.FromArgb(40, 150, 80), Color.CornflowerBlue, 1),
                                                                     // Frog           Worm          Fish           WaterSkipper   Dragonfly
                new ((int type, int subType) type, float percentage)[]{ ((1, 0), 100), ((4, 0), 25), ((2, 0), 200), ((5, 0), 150), ((10, 0), 50), },
                new ((int type, int subType) type, float percentage)[]{ ((0, 0), 100), ((1, 3), 300), ((10, 0), 200), ((10, 2), 100), ((20, 3), 200), ((2, 0), 100), ((30, 0), 400), ((30, 1), 400), },
                C:new string[]{ "Forest", "Deciduous" },             // Grass          Bluebell      Tree            WeepingWillow    Bluebell Vine   Cattail        Kelp            CeilingKelp
                cT:(1, 5), txT:(0, 0),
                tFT:new TerrainFeaturesTraits[]{ famousTFT["Dirt/Mud"] }) },
                { (3, 6),  new BiomeTraits("Bayou",                 (Color.Green.R + 60, Color.Green.G + 40, Color.Green.B + 80), null, (Color.SeaGreen, Color.DarkOrange, 1),
                                                                     // Frog           Worm          Fish           WaterSkipper   Dragonfly
                new ((int type, int subType) type, float percentage)[]{ ((1, 0), 300), ((4, 0), 25), ((2, 0), 200), ((5, 0), 150), ((10, 0), 75), },
                new ((int type, int subType) type, float percentage)[]{ ((0, 0), 35), ((12, 1), 75), ((2, 3), 2), ((2, 2), 10), ((3, 0), 200), ((3, 1), 25), ((2, 1), 5), ((20, 0), 200), ((2, 0), 100), ((30, 0), 400), ((30, 1), 400), },
                C:new string[]{ "Forest", "Coniferous", "Wetland" }, // Grass         BaldCypress    Papyrus       Reed         Rush           Butomus       Rice         Vine            Cattail        Kelp            CeilingKelp
                cT:(7, 7), vD:15, lT:(-2, 0), txT:(0, 0),
                tFT:new TerrainFeaturesTraits[]{ famousTFT["Dirt/Mud"] }) },

                { (4, 0),  new BiomeTraits("Toxic",                 (Color.GreenYellow.R, Color.GreenYellow.G, Color.GreenYellow.B), null, (Color.FromArgb(185, 210, 60), Color.FromArgb(150, 175, 30), 0),
                                                                     // Frog           Worm          Fish           WaterSkipper   Dragonfly
                new ((int type, int subType) type, float percentage)[]{ ((1, 0), 100), ((4, 0), 25), ((2, 0), 200), ((5, 0), 150), ((10, 0), 50), },
                new ((int type, int subType) type, float percentage)[]{ ((0, 0), 400), ((10, 2), 100), ((20, 0), 200), ((2, 0), 100), ((30, 0), 400), ((30, 1), 400), },
                C:new string[]{ "Toxic" },                           // Grass          WeepingWillow   Vine            Cattail        Kelp            CeilingKelp
                lT:(-8, 0), txT:(0, 0), S:true ) },
                { (5, 0),  new BiomeTraits("Fairy",                 (Color.LightPink.R, Color.LightPink.G, Color.LightPink.B), null, (Color.Pink, null, 0),
                                                                     // Fairy          Worm          Fish           WaterSkipper   Dragonfly
                new ((int type, int subType) type, float percentage)[]{ ((0, 0), 100), ((4, 0), 25), ((2, 0), 200), ((5, 0), 150), ((10, 0), 50), },
                new ((int type, int subType) type, float percentage)[]{ ((40, 0), 400), ((13, 0), 100), ((20, 0), 200), ((2, 0), 100), ((30, 0), 400), ((30, 1), 400), },
                C:new string[]{ "Cold", "Magic" },                   // Mushroom        CheeringWillow  Vine            Cattail        Kelp            CeilingKelp
                lT:(-3, 0), lS:(2, 6, 100)) },
                { (6, 0),  new BiomeTraits("Mold",                  (Color.DarkBlue.R, Color.DarkBlue.G + 20, Color.DarkBlue.B + 40), null, (Color.DarkBlue, Color.DarkSlateBlue, 0),
                                                                     // Worm
                new ((int type, int subType) type, float percentage)[]{ ((4, 0), 25), },
                new ((int type, int subType) type, float percentage)[]{ ((41, 0), 100), },
                C:new string[]{ "Cold", "Moldy" },                   // Mold
                txT:(0, 0), tFT:new TerrainFeaturesTraits[]{ famousTFT["Mold"] }) },

                { (8, 0),  new BiomeTraits("Ocean",                 (Color.LightBlue.R, Color.LightBlue.G + 60, Color.LightBlue.B + 130), null, (Color.FromArgb(80, 90, 220), Color.FromArgb(50, 60, 195), 3),
                                                                     // Fish           Shark         Waterdog     WaterSkipper   Dragonfly
                new ((int type, int subType) type, float percentage)[]{ ((2, 0), 300), ((8, 0), 10), ((9, 0), 1), ((5, 0), 150), ((10, 0), 50), },
                new ((int type, int subType) type, float percentage)[]{ ((2, 0), 100), ((30, 0), 800), ((30, 1), 800), },
                C:new string[]{ "Ocean" },                           // Cattail        Kelp            CeilingKelp
                lT:(0, 0), lS:(3, 50, 1500),
                cT:(0, 3), txT:(0, 0), fT:(-2, 0), sT:1) },
                { (8, 1),  new BiomeTraits("Frozen Ocean",          (Color.LightBlue.R + 60, Color.LightBlue.G + 90, Color.LightBlue.B + 150), null, (Color.FromArgb(150, 165, 225), Color.FromArgb(190, 205, 255), 3),
                                                                     // Frost Fairy    Ice Worm      Icealt Worm
                new ((int type, int subType) type, float percentage)[]{ ((0, 2), 100), ((4, 3), 25), ((4, 4), 0.25f) },
                new ((int type, int subType) type, float percentage)[]{ ((60, 0), 120), ((60, 1), 30), ((61, 0), 15), ((61, 1), 20), ((62, 0), 10), ((62, 1), 4), ((20, 2), 200) },
                C:new string[]{ "Ocean", "Frozen" },                 // IceGrass        IceBrutic      IceTromel      IceKital       IceFlokan      IceOctam      IceVines
                lT:(0, 0), lS:(3, 50, 1500),
                cT:(3, 3), txT:(0, 0), fT:(-2, -1), aST:1, tFT:new TerrainFeaturesTraits[]{ famousTFT["Frost Carving"] }) },
                { (8, 2),  new BiomeTraits("Algae Ocean",           (Color.DarkSeaGreen.R, Color.DarkSeaGreen.G, Color.DarkSeaGreen.B), null, (Color.FromArgb(60, 110, 180), Color.FromArgb(20, 135, 50), 3),
                                                                     // Fish            Shark          Waterdog     WaterSkipper   Dragonfly
                new ((int type, int subType) type, float percentage)[]{ ((2, 0), 1000), ((8, 0), 10),  ((9, 0), 1), ((5, 0), 150), ((10, 0), 50), },
                new ((int type, int subType) type, float percentage)[]{ ((31, 0), 700), ((31, 1), 100), ((31, 2), 800), },
                C:new string[]{ "Ocean", "Salty" },                  // Algae 1         Algae Bulbous   Algae Ceiling 1
                lT:(0, 0), lS:(3, 50, 1500),
                cT:(0, 3), txT:(0, 0), fT:(-2, 2), sT:1, cL:1) },
                { (8, 3),  new BiomeTraits("Salt Ocean",            (Color.DeepPink.R, Color.DeepPink.G, Color.DeepPink.B), null, (Color.FromArgb(120, 65, 210), Color.FromArgb(240, 65, 200), 3),
                                                                     // Salt Worm     Icealt Worm
                new ((int type, int subType) type, float percentage)[]{ ((4, 2), 25), ((4, 4), 0.25f)},
                new ((int type, int subType) type, float percentage)[]{ },
                C:new string[]{ "Ocean", "Salty" },
                lT:(-2, 2), lS:(3, 50, 1500), tFT:new TerrainFeaturesTraits[]{ famousTFT["Salt Terrain"], famousTFT["Salt Filling"], famousTFT["Salt Spikes"] },
                cT:(1, 3), txT:(0, 0), fT:(-2, 2), sT:1, cL:1) },



                { (100, 0), new BiomeTraits("Lanterns",             (Color.Gray.R - 50, Color.Gray.G - 10, Color.Gray.B + 40), null, (Color.FromArgb(120, 70, 20), null, 0),
                                                                     // Frost Fairy
                new ((int type, int subType) type, float percentage)[]{ ((0, 2), 100), },
                new ((int type, int subType) type, float percentage)[]{ ((100, 0), 100), ((100, 1), 200), ((100, 2), 200) },
                C:new string[]{ "Dark", "Lantern" },                 // LanternTree      LanternVine      LanternSide
                cT:(1, 5), txT:(0, 0), Da:true) },
                { (100, 1), new BiomeTraits("MixedLuminous",        (Color.Gray.R, Color.Gray.G, Color.Gray.B), null, (Color.FromArgb(70, 50, 70), null, 0),
                                                                     // Frost Fairy
                new ((int type, int subType) type, float percentage)[]{ ((0, 2), 100), },
                new ((int type, int subType) type, float percentage)[]{ ((101, 0), 150), ((101, 1), 50), ((100, 1), 100), ((100, 2), 100) },
                C:new string[]{ "Dark", "Lantern", "Candle" },       // Candle           Chandelier      LanternVine      LanternSide
                Da:true) },
                { (100, 2), new BiomeTraits("Chandeliers",          (Color.Gray.R + 50, Color.Gray.G + 10, Color.Gray.B - 40), null, (Color.FromArgb(55, 70, 90), null, 0),
                                                                     // Frost Fairy
                new ((int type, int subType) type, float percentage)[]{ ((0, 2), 100), },
                new ((int type, int subType) type, float percentage)[]{ ((101, 0), 200), ((101, 1), 200), ((101, 2), 100), },
                C:new string[]{ "Dark", "Candle" },                  // Candle           Chandelier       Candelabrum 
                cT:(1, 5), txT:(0, 0), Da:true) },
                { (101, 0), new BiomeTraits("Dark Ocean",           (Color.DarkSlateBlue.R, Color.DarkSlateBlue.G, Color.DarkSlateBlue.B), null, (Color.FromArgb(40, 50, 120), Color.FromArgb(10, 20, 90), 3),
                                                                     // Fish           Shark        Anglerfish     Waterdog        WaterSkipper   Dragonfly
                new ((int type, int subType) type, float percentage)[]{ ((2, 0), 300), ((8, 0), 5), ((100, 0), 3), ((9, 0), 0.5f), ((5, 0), 150), ((10, 0), 50), },
                new ((int type, int subType) type, float percentage)[]{ ((2, 0), 100), ((2, 0), 800), ((2, 1), 800), },
                C:new string[]{ "Dark", "Ocean" },                   // Cattail        Kelp           CeilingKelp
                cT:(0, 3), txT:(0, 0), fT:(-2, 0), sT:1, Da:true) },



                { (200, 0), new BiomeTraits("Flesh",                (Color.Red.R, Color.Red.G, Color.Red.B), null, (Color.FromArgb(175, 15, 30), null, 0),
                                                                     // Carnal           Nematode
                new ((int type, int subType) type, float percentage)[]{ ((200, 0), 100), ((201, 0), 100), },
                new ((int type, int subType) type, float percentage)[]{ ((200, 0), 400), ((200, 1), 400) },
                C:new string[]{ "Flesh" },                           // Flesh Vine       Flesh Tendril
                lT:(-7, 0), tT:(4, 0),
                tFT:new TerrainFeaturesTraits[]{ famousTFT["Skin40"] }) },
                { (200, 1), new BiomeTraits("Flesh Forest",         (Color.DarkRed.R + 20, Color.DarkRed.G - 20, Color.DarkRed.B - 20), null, (Color.FromArgb(175, 15, 30), Color.FromArgb(140, 5, 30), 1),
                                                                     // Carnal           Nematode
                new ((int type, int subType) type, float percentage)[]{ ((200, 0), 100), ((201, 0), 100), },
                new ((int type, int subType) type, float percentage)[]{ ((200, 0), 300), ((200, 1), 300), ((200, 2), 50), ((200, 3), 50) },
                C:new string[]{ "Flesh", "Forest" },                 // Flesh Vine       Flesh Tendril    Flesh Tree 1    Flesh Tree 2
                cT:(1, 5), txT:(0, 0), lT:(-7, 0), tT:(4, 0)) },
                { (200, 2), new BiomeTraits("Flesh and Bone",       (Color.Pink.R, Color.Pink.G, Color.Pink.B), null, (Color.FromArgb(175, 35, 70), Color.FromArgb(205, 190, 180), 0),
                                                                     // Carnal           Skeletal         Nematode
                new ((int type, int subType) type, float percentage)[]{ ((200, 0), 50),  ((200, 1), 50),  ((201, 0), 100), },
                new ((int type, int subType) type, float percentage)[]{ ((200, 0), 300), ((200, 1), 300), ((201, 0), 100), ((201, 1), 100) },
                C:new string[]{ "Flesh", "Bone" },                   // Flesh Vine       Flesh Tendril    Bone Stalagmite  Bone Stalactite
                lT:(-6, 0), tT:(4, 0),
                tFT:new TerrainFeaturesTraits[] { famousTFT["Bone"] }) },
                { (200, 3), new BiomeTraits("Body Hair Forest",     (Color.DarkRed.R - 20, Color.DarkRed.G - 50, Color.DarkRed.B - 70), null, (Color.FromArgb(150, 15, 20), Color.FromArgb(55, 40, 30), 0),
                                                                     // Louse             Nematode
                new ((int type, int subType) type, float percentage)[]{ ((202, 0), 100),  ((201, 0), 100), },
                new ((int type, int subType) type, float percentage)[]{ ((202, 0), 1000) },
                C:new string[]{ "Flesh", "Forest", "Hair" },         // Body Hair
                cT:(1, 0), txT:(0, 0), lT:(-6, 0), tT:(4, 0), cW:2.5f,
                tFT:new TerrainFeaturesTraits[]{ famousTFT["Skin90"] }) },
                { (200, 4), new BiomeTraits("Long Hair Forest",     (Color.DarkRed.R - 20, Color.DarkRed.G - 50, Color.DarkRed.B - 70), null, (Color.FromArgb(150, 15, 20), Color.FromArgb(55, 40, 30), 4),
                                                                     // Louse             Nematode
                new ((int type, int subType) type, float percentage)[]{ ((202, 0), 100),  ((201, 0), 100), },
                new ((int type, int subType) type, float percentage)[]{ ((202, 1), 1000) },
                C:new string[]{ "Flesh", "Forest", "Hair" },         // Long Hair
                cT:(1, 0), txT:(0, 0), lT:(-6, 0), tT:(4, 0), cW:2.5f,
                tFT:new TerrainFeaturesTraits[]{ famousTFT["Skin75"] }) },

                { (201, 0), new BiomeTraits("Bone",                 (Color.White.R, Color.White.G, Color.White.B), null, (Color.FromArgb(195, 200, 205), null, 0),
                                                                     // Skeletal         Nematode
                new ((int type, int subType) type, float percentage)[]{ ((200, 1), 100), ((201, 0), 100), },
                new ((int type, int subType) type, float percentage)[]{ ((201, 0), 100), ((201, 1), 100) },
                C:new string[]{ "Bone" },                            // Bone Stalagmite  Bone Stalactite
                lT:(-6, 0), tT:(4, 1)) },

                { (202, 0), new BiomeTraits("Blood Ocean",          (Color.DarkRed.R, Color.DarkRed.G, Color.DarkRed.B), null, (Color.FromArgb(130, 10, 35), Color.FromArgb(105, 0, 10), 3),
                                                                     // Nematode
                new ((int type, int subType) type, float percentage)[]{ ((201, 0), 200), },
                new ((int type, int subType) type, float percentage)[]{ },
                C:new string[]{ "Flesh", "Ocean", "Blood" },
                cT:(0, 3), txT:(0, 0), sT:1, tT:(4, 0), fT:(-6, 0),
                tFT:new TerrainFeaturesTraits[]{ famousTFT["Bone"] }) },
                { (202, 1), new BiomeTraits("Acid Ocean",           (Color.YellowGreen.R, Color.YellowGreen.G, Color.YellowGreen.B), null, (Color.FromArgb(130, 190, 30), Color.FromArgb(100, 155, 10), 3),
                                                                     // Nematode
                new ((int type, int subType) type, float percentage)[]{ ((201, 0), 100), },
                new ((int type, int subType) type, float percentage)[]{ },
                C:new string[]{ "Flesh", "Ocean", "Acid" },
                cT:(0, 3), txT:(0, 0), sT:1, tT:(4, 0), fT:(-7, 0), cL:1,
                tFT:new TerrainFeaturesTraits[] { famousTFT["Bone"] }) },


                { (300, 0), new BiomeTraits("Lollipop Forest",      (Color.Gray.R - 50, Color.Gray.G - 10, Color.Gray.B + 40), ((550, 490, 525), false), (Color.FromArgb(245, 235, 240), Color.FromArgb(210, 155, 195), 1),
                                                                     // 
                new ((int type, int subType) type, float percentage)[]{  },
                new ((int type, int subType) type, float percentage)[]{ ((300, 0), 100), ((300, 1), 100), ((300, 10), 200) },
                C:new string[]{ "Sweet", "Forest" },                 // Spiral Lollipop  Ray Lollipop     Round Lollipop
                cT:(1, 5), lT:(0, 0), tT:(10, 0), txT:(0, 0),
                tFT:new TerrainFeaturesTraits[]{ famousTFT["HardCandy"] }) },
                { (300, 1), new BiomeTraits("Candy Cane Forest",    (Color.Gray.R, Color.Gray.G, Color.Gray.B), ((420, 440, 490), false), (Color.FromArgb(220, 210, 215), Color.FromArgb(200, 35, 55), 1),
                                                                     // 
                new ((int type, int subType) type, float percentage)[]{ ((300, 0), 20) },
                new ((int type, int subType) type, float percentage)[]{ ((301, 0), 250), ((301, 1), 125) },
                C:new string[]{ "Sweet", "Forest", "Cold" },         // Small Candy Cane Medium CandCane
                cT:(1, 5), lT:(0, 0), tT:(10, 1), txT:(0, 0),
                tFT:new TerrainFeaturesTraits[]{ famousTFT["PowderedSugar"], famousTFT["GingerbreadBoulders"], famousTFT["GingerbreadCrust"] }) },
                { (300, 2), new BiomeTraits("Cotton Candy Forest",  (255, 190, 210), ((510, 380, 410), false), (Color.FromArgb(205, 105, 140), Color.FromArgb(175, 80, 130), 1),
                                                                     // 
                new ((int type, int subType) type, float percentage)[]{ ((301, 0), 25) },
                new ((int type, int subType) type, float percentage)[]{ ((302, 0), 175), ((302, 1), 300), ((302, 2), 200), },
                C:new string[]{ "Sweet", "Forest", "Hot" },          // CottonCandy Tree CottonCandy Bush CottonCandy Vine
                cT:(1, 5), lT:(0, 0), tT:(10, 2), txT:(0, 0),
                tFT:new TerrainFeaturesTraits[]{ famousTFT["PinkGranulatedSugar"] }) },
                { (301, 0), new BiomeTraits("Caramel Desert",       (Color.Gray.R + 50, Color.Gray.G + 10, Color.Gray.B - 40), ((520, 360, 235), false), (Color.FromArgb(160, 85, 10), Color.FromArgb(130, 60, 15), 2),
                                                                     // 
                new ((int type, int subType) type, float percentage)[]{  },
                new ((int type, int subType) type, float percentage)[]{  },
                C:new string[]{ "Sweet", "Desert" },
                cT:(1, 5), lT:(-9, 0), tT:(10, 3), txT:(0, 0)) },
                { (302, 0), new BiomeTraits("Honey Ocean",          (Color.Honeydew.R, Color.DarkSlateBlue.G, Color.DarkSlateBlue.B), null, (Color.FromArgb(210, 145, 35), Color.FromArgb(230, 180, 65), 3),
                                                                     // 
                new ((int type, int subType) type, float percentage)[]{  },
                new ((int type, int subType) type, float percentage)[]{  },
                C:new string[]{ "Sweet", "Ocean" },
                cT:(8, 3), sIA:true, lT:(-5, 0), tT:(13, 0), txT:(0, 0), fT:(-5, 0), sT:1) }, // 
            };

            foreach ((int type, int subType) typeToSet in biomeTraitsDict.Keys) { biomeTraitsDict[typeToSet].setType(typeToSet); }

            foreach ((int type, int subType) key in biomeTraitsDict.Keys)
            {
                BiomeTraits bT = biomeTraitsDict[key];
                if (bT.tileType == (1, 0))
                {
                    if (bT.TFTArrays[0] is null) { bT.TFTArrays[0] = new TerrainFeaturesTraits[] { famousTFT["HardRock"] }; }
                    else
                    {
                        TerrainFeaturesTraits[] tFTA = new TerrainFeaturesTraits[bT.TFTArrays[0].Length + 1];
                        for (int i = 0; i < bT.TFTArrays[0].Length; i++) { tFTA[i + 1] = bT.TFTArrays[0][i]; }
                        tFTA[0] = famousTFT["HardRock"];
                        bT.TFTArrays[0] = tFTA;
                    }
                }
            }

            biomeNamesToTypesDict = new Dictionary<string, (int type, int subType)>();
            List<string> biomeTypeChoicesList = new List<string>();
            HashSet<string> biomeCharacteristicChoicesSet = new HashSet<string>();
            foreach ((int type, int subType) key in biomeTraitsDict.Keys)
            {
                biomeNamesToTypesDict[biomeTraitsDict[key].name] = key;
                biomeTypeChoicesList.Add(biomeTraitsDict[key].name);
                foreach (string characteristic in biomeTraitsDict[key].characteristics) { biomeCharacteristicChoicesSet.Add(characteristic); }
            }
            List<string> biomeCharacteristicChoicesList = biomeCharacteristicChoicesSet.ToList();
            biomeTypeChoicesList.Sort();
            biomeCharacteristicChoicesList.Sort();
            biomeTypeChoices = new (string text, string nextSentenceType)[biomeTypeChoicesList.Count];
            biomeCharacteristicChoices = new (string text, string nextSentenceType)[biomeCharacteristicChoicesList.Count];
            for (int i = 0; i < biomeTypeChoices.Length; i++) { biomeTypeChoices[i] = (biomeTypeChoicesList[i], "BiomeSeeking"); }
            for (int i = 0; i < biomeCharacteristicChoices.Length; i++) { biomeCharacteristicChoices[i] = (biomeCharacteristicChoicesList[i], "BiomeSeeking"); }
        }






        public class DimensionTraits : BaseTraits
        {
            public bool containsDarkBiomes;

            public DimensionTraits(string namee, bool cDB = false)
            {
                name = namee;
                containsDarkBiomes = cDB;
            }
            public void setType((int type, int subType) typeToSet) { type = typeToSet; }
        }
        public static DimensionTraits getDimensionTraits((int type, int subType) dimensionType) { return dimensionTraitsDict.ContainsKey(dimensionType) ? dimensionTraitsDict[dimensionType] : dimensionTraitsDict[(-1, 0)]; }

        public static Dictionary<(int type, int subType), DimensionTraits> dimensionTraitsDict;
        public static void makeDimensionTraitsDict()
        {
            dimensionTraitsDict = new Dictionary<(int type, int subType), DimensionTraits>()
            {
                { (0, -1), new DimensionTraits("Error Dimension") },

                { (-1, 0), new DimensionTraits("Test Dimension") },
                { (0, 0), new DimensionTraits("Normal Dimension") },
                { (1, 0), new DimensionTraits("Chandelier Dimension", true) },
                { (2, 0), new DimensionTraits("Living Dimension") },
                { (3, 0), new DimensionTraits("Sweet Dimension") },
            };

            foreach ((int type, int subType) typeToSet in dimensionTraitsDict.Keys) { dimensionTraitsDict[typeToSet].setType(typeToSet); }
        }




        public class AttackTraits : BaseTraits
        {
            public float damage;
            public float manaCost;
            public bool isHitting;
            public bool isTerrainDigging;
            public bool isTerrainPlacing;
            public bool isPlantDigging;
            public bool isBurning;
            public bool isFireStarting;
            public bool isAbortable;
            public bool isEntityBound;
            public bool isMultiHit;
            public (int type, int subType)? targetMaterial;

            public AttackTraits(string namee, float d = 0, float m = 0, bool H = false, bool T = false, bool tP = false, bool P = false, bool Bu = false, bool fS = false, bool A = false, bool B = false, bool mH = false, (int type, int subType)? tM = null)
            {
                megaType = 4;
                name = namee;
                damage = d;
                manaCost = m;
                isHitting = H;
                isTerrainDigging = T;
                isTerrainPlacing = tP;
                isPlantDigging = P;
                isBurning = Bu;
                isFireStarting = fS;
                isAbortable = A;
                isEntityBound = B;
                isMultiHit = mH;
                targetMaterial = tM;
            }
        }

        public static Dictionary<(int type, int subType, int subSubType, int megaType), AttackTraits> attackTraitsDict;
        public static void makeAttackTraitsDict()
        {
            attackTraitsDict = new Dictionary<(int type, int subType, int subSubType, int megaType), AttackTraits>()
            {
                { (-1, 0, 0, 0), new AttackTraits("Error"                                                                               ) },

                { (0, 0, 0, 0), new AttackTraits("Fire",                d:0.1f, mH:true,H:true, Bu:true                                 ) },

                { (0, 0, 0, 4), new AttackTraits("Sword",               d:1,            H:true, B:true                                  ) },
                { (1, 0, 0, 4), new AttackTraits("Pickaxe",             d:0.5f,         H:true, B:true, T:true,         A:true          ) },
                { (2, 0, 0, 4), new AttackTraits("Scythe",              d:0.75f,        H:true, B:true,         P:true                  ) },

                { (3, 0, 0, 4), new AttackTraits("Magic Wand",                  m:5,            B:true                                  ) },
                { (3, 0, 1, 4), new AttackTraits("Magic Bullet"                                                                         ) },
                { (3, 1, 0, 4), new AttackTraits("Carnal Wand",                 m:25,           B:true                                  ) },
                { (3, 1, 1, 4), new AttackTraits("Carnal Bullet",                       H:true                                          ) },
                { (3, 2, 0, 4), new AttackTraits("Floral Wand",                 m:100,          B:true                                  ) },
                { (3, 2, 1, 4), new AttackTraits("Floral Bullet"                                                                        ) },
                { (3, 2, 2, 4), new AttackTraits("Floral Bullet 2"                                                                      ) },
                { (3, 3, 0, 4), new AttackTraits("Teleport Wand",               m:10,           B:true                                  ) },
                { (3, 3, 1, 4), new AttackTraits("Teleport bullet"                                                                      ) },
                { (3, 4, 0, 4), new AttackTraits("Dig Wand",                    m:15,           B:true                                  ) },
                { (3, 4, 1, 4), new AttackTraits("Dig bullet",                                          T:true                          ) },
                { (3, 4, 2, 4), new AttackTraits("Dig bullet 2",                                        T:true                          ) },
                { (3, 4, 3, 4), new AttackTraits("Dig bullet 3",                                        T:true                          ) },
                { (3, 5, 0, 4), new AttackTraits("Place Wand",                  m:15,           B:true                                  ) },
                { (3, 5, 1, 4), new AttackTraits("Place bullet",                                       tP:true                          ) },
                { (3, 5, 2, 4), new AttackTraits("Place bullet 2",                                     tP:true                          ) },
                { (3, 5, 3, 4), new AttackTraits("Place bullet 3",                                     tP:true                          ) },
                { (3, 6, 0, 4), new AttackTraits("Plant Dig Wand",              m:15,           B:true                                  ) },
                { (3, 6, 1, 4), new AttackTraits("Plant Dig bullet",                                    P:true                          ) },
                { (3, 6, 2, 4), new AttackTraits("Plant Dig bullet 2",                                  P:true                          ) },
                { (3, 6, 3, 4), new AttackTraits("Plant Dig bullet 3",                                  P:true                          ) },
                { (3, 7, 0, 4), new AttackTraits("Fire Wand",              m:15,                B:true                                  ) },
                { (3, 7, 1, 4), new AttackTraits("Fire bullet",                                         fS:true, Bu:true                ) },

                { (4, 0, 0, 4), new AttackTraits("Axe",                 d:0.5f,         H:true, B:true,         P:true, A:true          ) },



                { (6, 0, 0, 5), new AttackTraits("Goblin Hand",         d:0.25f,        H:true, B:true, T:true, P:true, A:true          ) },

                { (3, 0, 0, 5), new AttackTraits("Hornet Warning",      d:0.05f,        H:true, B:true                                  ) },
                { (3, 1, 0, 5), new AttackTraits("Hornet Mandibles",    d:1,            H:true, B:true, T:true, P:true,        tM:(2, 1)) },
                { (3, 2, 0, 5), new AttackTraits("Hornet Sting",        d:0.65f,        H:true, B:true                                  ) },
            };
        }





        public class StructureTraits : BaseTraits
        {
            new public (int type, int subType, int subSubType) type;

            public bool isDynamic;
            public bool isHouse;
            public bool isVillage;
            public bool isNest;

            public Dictionary<(int x, int y), (int type, int subType, int subSubType)> biomeVariationByType;
            public Dictionary<string, (int type, int subType, int subSubType)> biomeVariationByCharacteristic;

            public bool takeBiomeTileTypeAsFillType;
            public (int type, int subType) baseFillType;
            public Dictionary<(int type, int subType), (int type, int subType)> biomeDependantFillType;
            public Dictionary<(int type, int subType), (int type, int subType)> dimensionDependantFillType;

            public HashSet<(int type, int subType)> tileNeededToSpawn;

            // Village only shit
            public (int type, int subType, int subSubType)? houseType;
            public (int baseValue, int variation)? amountOfHouses;

            // House only shit
            public bool isWaterHouse;
            public (int type, int subType) ladderType;
            public (int type, int subType) pilotiType;
            public ((int type, int subType) type, (int baseValue, int variation) amount)[] entitiesToSpawn;

            // Name shit
            public (string pre, string post)? nameAdditions;

            public StructureTraits(string namee, bool iD = false, bool iH = false, bool iV = false, bool iN = false, (int type, int subType)? bFT = null, bool tBTTAFT = false,
                Dictionary<(int x, int y), (int type, int subType, int subSubType)> bVBT = null, Dictionary<string, (int type, int subType, int subSubType)> bVBC = null,
                Dictionary<(int type, int subType), (int type, int subType)> bDFT = null, Dictionary<(int type, int subType), (int type, int subType)> dDFT = null, HashSet<(int type, int subType)> tNTS = null,
                (int type, int subType, int subSubType)? hT = null, (int baseValue, int variation)? aOH = null, bool iWH = false, (int type, int subType)? lT = null, (int type, int subType)? pT = null,
                ((int type, int subType) type, (int baseValue, int variation) amount)[] eTS = null, (string pre, string post)? nA = null)
            {
                name = namee;
                isHouse = iH;
                isVillage = iV;
                isNest = iN;
                isDynamic = iD || isHouse || isVillage || isNest;

                biomeVariationByType = bVBT;
                biomeVariationByCharacteristic = bVBC;

                takeBiomeTileTypeAsFillType = tBTTAFT;
                baseFillType = bFT ?? (1, 0);
                biomeDependantFillType = bDFT;
                dimensionDependantFillType = dDFT;

                tileNeededToSpawn = tNTS;

                houseType = hT;
                amountOfHouses = aOH;

                isWaterHouse = iWH;
                ladderType = lT ?? (3, 4);
                pilotiType = pT ?? (3, 3);
                entitiesToSpawn = eTS;

                nameAdditions = nA;
            }
        }

        public static StructureTraits getStructureTraits((int type, int subType, int subSubType) structureType) { return structureTraitsDict.ContainsKey(structureType) ? structureTraitsDict[structureType] : structureTraitsDict[(-1, 0, 0)]; }
        public static Dictionary<(int type, int subType, int subSubType), StructureTraits> structureTraitsDict;
        public static void makeStructureTraitsDict()
        {
            Dictionary<(int type, int subType), (int type, int subType)> baseBDFT = new Dictionary<(int type, int subType), (int type, int subType)>() { { (8, 1), (-2, -1) }, { (8, 3), (6, 1) }, { (300, 1), (12, 1) } };
            Dictionary<(int type, int subType), (int type, int subType)> baseDDFT = new Dictionary<(int type, int subType), (int type, int subType)>() {  };
            // Dictionary<(int type, int subType), (int type, int subType)> lakeBDFT = new Dictionary<(int type, int subType), (int type, int subType)>() { { };
            // Dictionary<(int type, int subType), (int type, int subType)> lakeDDFT = new Dictionary<(int type, int subType), (int type, int subType)>() { { (2, 0), (-5, 0) }, { (3, 0), (-6, 0) } };

            structureTraitsDict = new Dictionary<(int type, int subType, int subSubType), StructureTraits>
            {
                { (-1, 0, 0), new StructureTraits("Error Structure") },
                { (0, 0, 0), new StructureTraits("Lake") },
                { (1, 0, 0), new StructureTraits("Cube Amalgam", tBTTAFT:true, bDFT:baseBDFT, dDFT:baseDDFT) },
                { (2, 0, 0), new StructureTraits("Circular Blade", tBTTAFT:true, bDFT:baseBDFT, dDFT:baseDDFT) },
                { (2, 1, 0), new StructureTraits("Star", tBTTAFT:true, bDFT:baseBDFT, dDFT:baseDDFT) },
                { (3, 0, 0), new StructureTraits("Living Dimension Entry Portal", iD:true) },
                { (3, 0, 1), new StructureTraits("Living Dimension Exit Portal", iD:true) },
                { (4, 0, 0), new StructureTraits("Hornet Nest", iN:true) },

                { (5, 0, 0), new StructureTraits("Fairy Village", iV:true, hT:(6, 0, 0), aOH:(2, 8), nA:("", " Village"),
                bVBC: new Dictionary<string, (int type, int subType, int subSubType)> { { "Wetland", (5, 1, 0) }, { "Frozen", (5, 2, 0) }, { "Obsidian", (5, 3, 0) }, { "Desert", (5, 4, 0) }, { "Flesh", (5, 200, 0) }, { "Bone", (5, 201, 0) } },
                bVBT: new Dictionary<(int x, int y), (int type, int subType, int subSubType)> { { (300, 1), (5, 300, 0) } } )},
                { (5, 1, 0), new StructureTraits("Bog Fairy Village", iV:true, hT:(6, 1, 0), aOH:(2, 6), nA:("", " Village")) },
                { (5, 2, 0), new StructureTraits("Frost Fairy Village", iV:true, tNTS:new HashSet<(int type, int subType)> { (-2, -1) }, hT:(6, 2, 0), aOH:(2, 3), nA:("", " Village")) },
                { (5, 3, 0), new StructureTraits("Obsidian Fairy Village", iV:true, hT:(6, 3, 0), aOH:(2, 3), nA:("", " Village")) },
                { (5, 4, 0), new StructureTraits("Desert Fairy Village", iV:true, hT:(6, 4, 0), aOH:(2, 5), nA:("", " Village")) },
                { (5, 200, 0), new StructureTraits("Carnal Village", iV:true, hT:(6, 200, 0), aOH:(2, 13), nA:("", " Village")) },
                { (5, 201, 0), new StructureTraits("Skeletal Village", iV:true, hT:(6, 201, 0), aOH:(4, 4), nA:("", " Village")) },
                { (5, 300, 0), new StructureTraits("Gingerbread Village", iV:true, tNTS:new HashSet<(int type, int subType)> { (12, 0), (12, 1) }, hT:(6, 300, 0), aOH:(2, 3), nA:("", " Village")) },

                { (6, 0, 0), new StructureTraits("Fairy House", iH:true, bFT:(3, 1), eTS:new ((int type, int subType) type, (int baseValue, int variation) amount)[]{ ((0, 0), (1, 2)) },
                bVBC: new Dictionary<string, (int type, int subType, int subSubType)> { { "Wetland", (6, 1, 0) }, { "Frozen", (6, 2, 0) }, { "Obsidian", (6, 3, 0) }, { "Desert", (6, 4, 0) }, { "Flesh", (6, 200, 0) }, { "Bone", (6, 201, 0) } },
                bVBT: new Dictionary<(int x, int y), (int type, int subType, int subSubType)> { { (300, 1), (6, 300, 0) } } )},
                { (6, 1, 0), new StructureTraits("Bog Fairy House", iH:true, bFT:(3, 1), iWH:true, eTS:new ((int type, int subType) type, (int baseValue, int variation) amount)[]{ ((0, 0), (1, 1)) }) },
                { (6, 2, 0), new StructureTraits("Frost Fairy House", iH:true, bFT:(-2, -1), lT:(-2, -2), tNTS:new HashSet<(int type, int subType)> { (-2, -1) }, eTS:new ((int type, int subType) type, (int baseValue, int variation) amount)[]{ ((0, 2), (1, 1)) }) },
                { (6, 3, 0), new StructureTraits("Obsidian Fairy House", iH:true, bFT:(1, 1), lT:(1, 2), eTS:new ((int type, int subType) type, (int baseValue, int variation) amount)[]{ ((0, 1), (1, 1)) }) },
                { (6, 4, 0), new StructureTraits("Desert Fairy House", iH:true, tBTTAFT:true, lT:(1, 2), eTS:new ((int type, int subType) type, (int baseValue, int variation) amount)[]{ ((0, 1), (1, 1)) }) },
                { (6, 200, 0), new StructureTraits("Carnal House", iH:true, bFT:(4, 0), lT:(4, 3), eTS:new ((int type, int subType) type, (int baseValue, int variation) amount)[]{ ((200, 0), (2, 3)) }) },
                { (6, 201, 0), new StructureTraits("Skeletal House", iH:true, bFT:(4, 1), lT:(4, 4), eTS:new ((int type, int subType) type, (int baseValue, int variation) amount)[]{ ((200, 1), (2, 3)) }) },
                { (6, 300, 0), new StructureTraits("Gingerbread House", iH:true, bFT:(12, 1), lT:(12, 2), tNTS:new HashSet<(int type, int subType)> { (12, 0), (12, 1) }, eTS:new ((int type, int subType) type, (int baseValue, int variation) amount)[]{ ((300, 0), (1, 1)) }) },
            };

            foreach ((int type, int subType, int subSubType) key in structureTraitsDict.Keys) { structureTraitsDict[key].type = key; }
        }
    }
}
