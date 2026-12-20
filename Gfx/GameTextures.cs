using System;

namespace StalkerOutOfPrimitives.Gfx
{
    /// <summary>
    /// Каталог текстур проекта: какие файлы использует какой объект сцен.
    ///
    /// Чтобы заменить текстуру на текстуру из игры S.T.A.L.K.E.R.:
    ///   1. скопируйте файл (например, terrain\terr_dirt.dds из распакованной папки gamedata\textures)
    ///      в папку Textures проекта, сохранив подпапку;
    ///   2. измените имя ниже, например: public const string Floor = "terrain/terr_dirt";
    ///   3. в запущенной программе нажмите F5 (перезагрузка текстур), чтобы увидеть результат без перезапуска.
    /// Расширение в имени указывать не нужно.
    /// </summary>
    public static class GameTextures
    {
        // имена файлов относительно папки Textures
        public const string FloorName = "lab/crete_pol_t";               // пол зала "Лаборатория" и стенда
        public const string WallName = "lab/crete_plitka_qllab";   // задняя стена зала
        public const string StandBaseName = "lab/ston_beton_ch_15";      // основание стендов
        public const string StandTopName = "lab/ston_mramor_iov";        // рабочая поверхность стендов
        public const string BarrelName = "lab/mtl_bochka_01";             // бочка
        public const string BallName = "lab/mtl_pod_01";                 // шары
        public const string WallBlockName = "lab/wall_block";      // стена на стенде 3
        public const string GroundName = "lab/ground";             // земля в сцене "Зона"

        // сцена "Зона" (территория блокпоста); файлы лежат в Textures/zone, небо - в Textures/zone/sky
        public const string ZoneGrassName = "zone/grnd_grass5";            // трава
        public const string ZoneConcreteName = "zone/crete_beton_dirt_01"; // бетонная площадка и дорога
        public const string ZoneFenceName = "zone/wood_fence_01";          // деревянные панели забора
        public const string ZonePostName = "zone/ston_stena_07_c_j";       // бетонные столбы, плоская крыша
        public const string ZonePlasterName = "zone/ston_stena_05b";       // штукатурка над кирпичом (ангар)
        public const string ZoneStuccoName = "zone/wall_stucco_09";        // серая штукатурка
        public const string ZoneRoofSlateName = "zone/roof_schiffer_01";   // шифер
        public const string ZoneRoofMetalName = "zone/roof_metal_01";      // ржавая жесть
        public const string ZoneWoodName = "zone/wood_old";                // старое дерево
        public const string ZoneDoorName = "zone/door_white_01";           // дверь
        public const string ZoneGateName = "zone/door_white_03";           // ворота
        public const string ZoneGlassName = "zone/glas_dirt";              // грязное стекло (с прозрачностью)
        public const string ZoneBrickName = "zone/wall_brick";             // красный кирпич
        public const string ZonePaintName = "zone/wall_walls_paint_05";    // окрашенная штукатурка (внутри зданий)
        public const string ZoneParquetName = "zone/wood_parquet_iov";     // паркет
        public const string ZoneMetalName = "zone/mtl_floor03";            // рифленый металл (мачта)

        // кубическая карта неба: +X, -X, +Y, -Y, +Z, -Z
        public static readonly string[] ZoneSkyNames =
        {
            "zone/sky/sky_px", "zone/sky/sky_nx", "zone/sky/sky_py",
            "zone/sky/sky_ny", "zone/sky/sky_pz", "zone/sky/sky_nz"
        };

        public static Texture Floor { get { return TextureManager.Get(FloorName); } }
        public static Texture Wall { get { return TextureManager.Get(WallName); } }
        public static Texture StandBase { get { return TextureManager.Get(StandBaseName); } }
        public static Texture StandTop { get { return TextureManager.Get(StandTopName); } }
        public static Texture Barrel { get { return TextureManager.Get(BarrelName); } }
        public static Texture Ball { get { return TextureManager.Get(BallName); } }
        public static Texture WallBlock { get { return TextureManager.Get(WallBlockName); } }
        public static Texture Ground { get { return TextureManager.Get(GroundName); } }

        public static Texture ZoneGrass { get { return TextureManager.Get(ZoneGrassName); } }
        public static Texture ZoneConcrete { get { return TextureManager.Get(ZoneConcreteName); } }
        public static Texture ZoneFence { get { return TextureManager.Get(ZoneFenceName); } }
        public static Texture ZonePost { get { return TextureManager.Get(ZonePostName); } }
        public static Texture ZonePlaster { get { return TextureManager.Get(ZonePlasterName); } }
        public static Texture ZoneStucco { get { return TextureManager.Get(ZoneStuccoName); } }
        public static Texture ZoneRoofSlate { get { return TextureManager.Get(ZoneRoofSlateName); } }
        public static Texture ZoneRoofMetal { get { return TextureManager.Get(ZoneRoofMetalName); } }
        public static Texture ZoneWood { get { return TextureManager.Get(ZoneWoodName); } }
        public static Texture ZoneDoor { get { return TextureManager.Get(ZoneDoorName); } }
        public static Texture ZoneGate { get { return TextureManager.Get(ZoneGateName); } }
        public static Texture ZoneGlass { get { return TextureManager.Get(ZoneGlassName); } }
        public static Texture ZoneBrick { get { return TextureManager.Get(ZoneBrickName); } }
        public static Texture ZonePaint { get { return TextureManager.Get(ZonePaintName); } }
        public static Texture ZoneParquet { get { return TextureManager.Get(ZoneParquetName); } }
        public static Texture ZoneMetal { get { return TextureManager.Get(ZoneMetalName); } }

        /// <summary>Грань кубической карты неба (0..5 в порядке +X, -X, +Y, -Y, +Z, -Z); края не повторяются.</summary>
        public static Texture ZoneSky(int face) { return TextureManager.Get(ZoneSkyNames[face], true); }
    }
}
