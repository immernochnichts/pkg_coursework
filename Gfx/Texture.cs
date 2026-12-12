using System;

namespace StalkerOutOfPrimitives.Gfx
{
    /// <summary>
    /// Текстура, загруженная в память видеоадаптера. Объекты создает только TextureManager.
    /// </summary>
    public class Texture
    {
        /// <summary>Имя, по которому текстура запрашивалась (относительно папки Textures).</summary>
        public string Name;

        /// <summary>Полный путь к файлу (null для заглушки).</summary>
        public string Path;

        /// <summary>Идентификатор текстурного объекта OpenGL.</summary>
        public int Id;

        public int Width;
        public int Height;

        /// <summary>У изображения есть пикселы с неполной непрозрачностью.</summary>
        public bool HasAlpha;

        /// <summary>true для заглушки "текстура не найдена" (шахматное поле).</summary>
        public bool IsMissing;

        /// <summary>true - текстура не повторяется, края растягиваются (для спрайтов и интерфейса).</summary>
        public bool Clamp;
    }
}
