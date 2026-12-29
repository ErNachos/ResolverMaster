using System;
using System.Text;

namespace ResolverMaster.Games.Chameleon
{
    /// <summary>
    /// The start position of a Cami level: a grid of colored squares (palette index) and stones. Cell = y * Width + x, y = 0 the top
    /// row; Cami starts on cell 0 (top left). Text form: rows separated by '/', a digit per color, '#' a stone.
    /// </summary>
    public sealed class ChameleonLayout
    {
        public const int Stone = -1;
        public const int PaletteSize = 6;
        /// <summary>Largest grid: the solver packs one bit per region in two 64 bit words.</summary>
        public const int MaxCells = 128;

        readonly sbyte[] _cells;

        public int Width { get; }
        public int Height { get; }
        public int CellCount => Width * Height;

        public ChameleonLayout(int width, int height, sbyte[] cells)
        {
            if (width <= 0 || height <= 0 || width * height > MaxCells || cells == null || cells.Length != width * height)
                throw new FormatException("bad Cami grid size");
            Width = width;
            Height = height;
            _cells = (sbyte[])cells.Clone();
            for (int i = 0; i < _cells.Length; i++)
                if (_cells[i] < Stone || _cells[i] >= PaletteSize) throw new FormatException("bad Cami color");
            if (_cells[0] == Stone) throw new FormatException("Cami cannot start on a stone");
        }

        public int Color(int cell) => _cells[cell];
        public bool IsStone(int cell) => _cells[cell] == Stone;

        /// <summary>The neighbor of a cell (0 up, 1 right, 2 down, 3 left), or -1 outside the grid.</summary>
        public int Neighbor(int cell, int direction)
        {
            int x = cell % Width, y = cell / Width;
            switch (direction)
            {
                case 0: return y > 0 ? cell - Width : -1;
                case 1: return x < Width - 1 ? cell + 1 : -1;
                case 2: return y < Height - 1 ? cell + Width : -1;
                default: return x > 0 ? cell - 1 : -1;
            }
        }

        public int StoneCount
        {
            get
            {
                int n = 0;
                foreach (var c in _cells) if (c == Stone) n++;
                return n;
            }
        }

        /// <summary>Bit i set = palette color i is used.</summary>
        public int ColorMask
        {
            get
            {
                int m = 0;
                foreach (var c in _cells) if (c >= 0) m |= 1 << c;
                return m;
            }
        }

        public int ColorCount
        {
            get
            {
                int n = 0;
                for (int m = ColorMask; m != 0; m &= m - 1) n++;
                return n;
            }
        }

        public static ChameleonLayout Parse(string text)
        {
            if (string.IsNullOrEmpty(text)) throw new FormatException("empty Cami level");
            var rows = text.Split('/');
            int w = rows[0].Length, h = rows.Length;
            if (w == 0 || w * h > MaxCells) throw new FormatException("bad Cami grid size");
            var cells = new sbyte[w * h];
            for (int y = 0; y < h; y++)
            {
                if (rows[y].Length != w) throw new FormatException("Cami rows of different length");
                for (int x = 0; x < w; x++)
                {
                    char c = rows[y][x];
                    if (c == '#') cells[y * w + x] = Stone;
                    else if (c >= '0' && c < '0' + PaletteSize) cells[y * w + x] = (sbyte)(c - '0');
                    else throw new FormatException("unknown Cami cell '" + c + "'");
                }
            }
            return new ChameleonLayout(w, h, cells);
        }

        public override string ToString()
        {
            var sb = new StringBuilder(CellCount + Height);
            for (int i = 0; i < CellCount; i++)
            {
                if (i > 0 && i % Width == 0) sb.Append('/');
                sb.Append(_cells[i] == Stone ? '#' : (char)('0' + _cells[i]));
            }
            return sb.ToString();
        }
    }
}
