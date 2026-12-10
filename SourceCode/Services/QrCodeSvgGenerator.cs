using System.Text;

namespace AgriTraceSystem.Services;

/// <summary>
/// Bộ sinh mã QR động (Dynamic QR Code) chuẩn quốc tế ISO/IEC 18004 bằng C# thuần (Byte mode, ECC Level L, Versions 1-8).
/// Không phụ thuộc dịch vụ mạng bên ngoài, tương thích mọi ứng dụng quét mã QR trên iOS/Android.
/// </summary>
public static class QrCodeSvgGenerator
{
    // Bảng cấu hình Version 1..8 (ECC Level L): (TotalCodewords, EccPerBlock, NumBlocks)
    private static readonly (int TotalCodewords, int EccPerBlock, int NumBlocks)[] VersionTable =
    {
        (0, 0, 0),       // placeholder index 0
        (26, 7, 1),      // v1: 17 bytes
        (44, 10, 1),     // v2: 32 bytes
        (70, 15, 1),     // v3: 53 bytes
        (100, 20, 1),    // v4: 78 bytes
        (134, 26, 1),    // v5: 106 bytes
        (172, 18, 2),    // v6: 134 bytes
        (196, 20, 2),    // v7: 154 bytes
        (242, 24, 2)     // v8: 192 bytes
    };

    private static readonly int[][] AlignmentCenters =
    {
        Array.Empty<int>(),
        Array.Empty<int>(),
        new[] { 6, 18 },
        new[] { 6, 22 },
        new[] { 6, 26 },
        new[] { 6, 30 },
        new[] { 6, 34 },
        new[] { 6, 22, 38 },
        new[] { 6, 24, 42 }
    };

    public static string GenerateSvg(string content, string darkColor = "#0B3B24", string lightColor = "#FFFFFF", int borderModules = 3)
    {
        var dataBytes = Encoding.UTF8.GetBytes(content);
        int version = SelectVersion(dataBytes.Length);
        var (totalCodewords, eccPerBlock, numBlocks) = VersionTable[version];
        int dataCodewordsTotal = totalCodewords - eccPerBlock * numBlocks;

        // 1. Đóng gói bit dữ liệu Byte Mode (0100)
        var bitBuffer = new List<bool>(dataCodewordsTotal * 8);
        AppendBits(bitBuffer, 0b0100, 4);
        AppendBits(bitBuffer, dataBytes.Length, 8);
        foreach (var b in dataBytes)
            AppendBits(bitBuffer, b, 8);

        int capacityBits = dataCodewordsTotal * 8;
        AppendBits(bitBuffer, 0, Math.Min(4, capacityBits - bitBuffer.Count));
        while (bitBuffer.Count % 8 != 0)
            bitBuffer.Add(false);

        byte[] padBytes = { 0xEC, 0x11 };
        int padIdx = 0;
        while (bitBuffer.Count < capacityBits)
        {
            AppendBits(bitBuffer, padBytes[padIdx % 2], 8);
            padIdx++;
        }

        byte[] rawData = new byte[dataCodewordsTotal];
        for (int i = 0; i < dataCodewordsTotal; i++)
        {
            int val = 0;
            for (int bit = 0; bit < 8; bit++)
                val = (val << 1) | (bitBuffer[i * 8 + bit] ? 1 : 0);
            rawData[i] = (byte)val;
        }

        // 2. Chia block và tính mã sửa sai Reed-Solomon GF(256)
        byte[] finalCodewords = BuildInterleavedCodewords(rawData, version, eccPerBlock, numBlocks);

        // 3. Khởi tạo ma trận module
        int size = version * 4 + 17;
        bool[,] modules = new bool[size, size];
        bool[,] isFunction = new bool[size, size];

        DrawFunctionPatterns(version, size, modules, isFunction);
        DrawCodewords(finalCodewords, size, modules, isFunction);

        // 4. Chọn mask tối ưu (0..7) và ghi Format Info
        int bestMask = 0;
        int bestPenalty = int.MaxValue;
        for (int mask = 0; mask < 8; mask++)
        {
            bool[,] candidate = (bool[,])modules.Clone();
            ApplyMask(mask, size, candidate, isFunction);
            DrawFormatBits(mask, size, candidate, isFunction);
            int penalty = ComputePenalty(size, candidate);
            if (penalty < bestPenalty)
            {
                bestPenalty = penalty;
                bestMask = mask;
            }
        }

        ApplyMask(bestMask, size, modules, isFunction);
        DrawFormatBits(bestMask, size, modules, isFunction);

        // 5. Kết xuất SVG sắc nét
        int fullSize = size + borderModules * 2;
        var sb = new StringBuilder();
        sb.Append($"<svg xmlns=\"http://www.w3.org/2000/svg\" viewBox=\"0 0 {fullSize} {fullSize}\" shape-rendering=\"crispEdges\" role=\"img\" aria-label=\"QR Code\">");
        sb.Append($"<rect width=\"100%\" height=\"100%\" fill=\"{lightColor}\" rx=\"2\"/>");
        sb.Append($"<path fill=\"{darkColor}\" d=\"");
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (modules[x, y])
                    sb.Append($"M{x + borderModules},{y + borderModules}h1v1h-1z");
            }
        }
        sb.Append("\"/></svg>");
        return sb.ToString();
    }

    private static int SelectVersion(int byteLen)
    {
        for (int v = 1; v <= 8; v++)
        {
            var (total, ecc, blocks) = VersionTable[v];
            int maxBytes = (total - ecc * blocks) - 2; // 4-bit mode + 8-bit count + terminator
            if (byteLen <= maxBytes) return v;
        }
        throw new ArgumentException("Chuỗi dữ liệu mã QR vượt quá dung lượng hỗ trợ (tối đa 190 bytes).");
    }

    private static byte[] BuildInterleavedCodewords(byte[] rawData, int version, int eccPerBlock, int numBlocks)
    {
        int dataPerBlock = rawData.Length / numBlocks;
        byte[][] dataBlocks = new byte[numBlocks][];
        byte[][] eccBlocks = new byte[numBlocks][];
        byte[] rsDivisor = ComputeReedSolomonDivisor(eccPerBlock);

        int offset = 0;
        for (int b = 0; b < numBlocks; b++)
        {
            dataBlocks[b] = new byte[dataPerBlock];
            Array.Copy(rawData, offset, dataBlocks[b], 0, dataPerBlock);
            offset += dataPerBlock;
            eccBlocks[b] = ComputeReedSolomonRemainder(dataBlocks[b], rsDivisor);
        }

        var result = new List<byte>(VersionTable[version].TotalCodewords);
        for (int i = 0; i < dataPerBlock; i++)
            for (int b = 0; b < numBlocks; b++)
                result.Add(dataBlocks[b][i]);

        for (int i = 0; i < eccPerBlock; i++)
            for (int b = 0; b < numBlocks; b++)
                result.Add(eccBlocks[b][i]);

        return result.ToArray();
    }

    private static void DrawFunctionPatterns(int version, int size, bool[,] modules, bool[,] isFunction)
    {
        // Timing patterns
        for (int i = 0; i < size; i++)
        {
            SetFunctionModule(6, i, i % 2 == 0, modules, isFunction);
            SetFunctionModule(i, 6, i % 2 == 0, modules, isFunction);
        }

        // 3 Finder patterns + separators
        DrawFinderPattern(3, 3, size, modules, isFunction);
        DrawFinderPattern(size - 4, 3, size, modules, isFunction);
        DrawFinderPattern(3, size - 4, size, modules, isFunction);

        // Alignment patterns
        int[] align = AlignmentCenters[version];
        for (int i = 0; i < align.Length; i++)
        {
            for (int j = 0; j < align.Length; j++)
            {
                if ((i == 0 && j == 0) || (i == 0 && j == align.Length - 1) || (i == align.Length - 1 && j == 0))
                    continue;
                DrawAlignmentPattern(align[i], align[j], modules, isFunction);
            }
        }

        // Reserve Format bits areas + Dark module
        DrawFormatBits(0, size, modules, isFunction);
    }

    private static void DrawFinderPattern(int cx, int cy, int size, bool[,] modules, bool[,] isFunction)
    {
        for (int dy = -4; dy <= 4; dy++)
        {
            for (int dx = -4; dx <= 4; dx++)
            {
                int xx = cx + dx, yy = cy + dy;
                if (xx >= 0 && xx < size && yy >= 0 && yy < size)
                {
                    int dist = Math.Max(Math.Abs(dx), Math.Abs(dy));
                    SetFunctionModule(xx, yy, dist != 2 && dist != 4, modules, isFunction);
                }
            }
        }
    }

    private static void DrawAlignmentPattern(int cx, int cy, bool[,] modules, bool[,] isFunction)
    {
        for (int dy = -2; dy <= 2; dy++)
        {
            for (int dx = -2; dx <= 2; dx++)
            {
                int dist = Math.Max(Math.Abs(dx), Math.Abs(dy));
                SetFunctionModule(cx + dx, cy + dy, dist != 1, modules, isFunction);
            }
        }
    }

    private static void DrawFormatBits(int mask, int size, bool[,] modules, bool[,] isFunction)
    {
        // ECC Level L = 01 (1)
        int data = (1 << 3) | mask;
        int rem = data;
        for (int i = 0; i < 10; i++)
            rem = (rem << 1) ^ (((rem >> 9) & 1) * 0x537);
        int bits = ((data << 10) | rem) ^ 0x5412;

        for (int i = 0; i <= 5; i++)
            SetFunctionModule(8, i, GetBit(bits, i), modules, isFunction);
        SetFunctionModule(8, 7, GetBit(bits, 6), modules, isFunction);
        SetFunctionModule(8, 8, GetBit(bits, 7), modules, isFunction);
        SetFunctionModule(7, 8, GetBit(bits, 8), modules, isFunction);
        for (int i = 9; i < 15; i++)
            SetFunctionModule(14 - i, 8, GetBit(bits, i), modules, isFunction);

        for (int i = 0; i < 8; i++)
            SetFunctionModule(size - 1 - i, 8, GetBit(bits, i), modules, isFunction);
        for (int i = 8; i < 15; i++)
            SetFunctionModule(8, size - 15 + i, GetBit(bits, i), modules, isFunction);

        SetFunctionModule(8, size - 8, true, modules, isFunction);
    }

    private static void DrawCodewords(byte[] data, int size, bool[,] modules, bool[,] isFunction)
    {
        int i = 0;
        for (int right = size - 1; right >= 1; right -= 2)
        {
            if (right == 6) right = 5;
            for (int vert = 0; vert < size; vert++)
            {
                for (int j = 0; j < 2; j++)
                {
                    int x = right - j;
                    bool upward = ((right + 1) & 2) == 0;
                    int y = upward ? size - 1 - vert : vert;
                    if (!isFunction[x, y] && i < data.Length * 8)
                    {
                        modules[x, y] = GetBit(data[i >> 3], 7 - (i & 7));
                        i++;
                    }
                }
            }
        }
    }

    private static void ApplyMask(int mask, int size, bool[,] modules, bool[,] isFunction)
    {
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                if (isFunction[x, y]) continue;
                bool invert = mask switch
                {
                    0 => (x + y) % 2 == 0,
                    1 => y % 2 == 0,
                    2 => x % 3 == 0,
                    3 => (x + y) % 3 == 0,
                    4 => (y / 2 + x / 3) % 2 == 0,
                    5 => (x * y) % 2 + (x * y) % 3 == 0,
                    6 => ((x * y) % 2 + (x * y) % 3) % 2 == 0,
                    7 => ((x + y) % 2 + (x * y) % 3) % 2 == 0,
                    _ => false
                };
                if (invert) modules[x, y] = !modules[x, y];
            }
        }
    }

    private static int ComputePenalty(int size, bool[,] modules)
    {
        int penalty = 0;
        for (int y = 0; y < size; y++)
        {
            int run = 1;
            for (int x = 1; x < size; x++)
            {
                if (modules[x, y] == modules[x - 1, y]) run++;
                else { if (run >= 5) penalty += 3 + (run - 5); run = 1; }
            }
            if (run >= 5) penalty += 3 + (run - 5);
        }
        for (int x = 0; x < size; x++)
        {
            int run = 1;
            for (int y = 1; y < size; y++)
            {
                if (modules[x, y] == modules[x, y - 1]) run++;
                else { if (run >= 5) penalty += 3 + (run - 5); run = 1; }
            }
            if (run >= 5) penalty += 3 + (run - 5);
        }
        return penalty;
    }

    private static void SetFunctionModule(int x, int y, bool isDark, bool[,] modules, bool[,] isFunction)
    {
        modules[x, y] = isDark;
        isFunction[x, y] = true;
    }

    private static void AppendBits(List<bool> list, int val, int len)
    {
        for (int i = len - 1; i >= 0; i--)
            list.Add(((val >> i) & 1) != 0);
    }

    private static bool GetBit(int val, int idx) => ((val >> idx) & 1) != 0;

    private static byte[] ComputeReedSolomonDivisor(int degree)
    {
        byte[] result = new byte[degree];
        result[degree - 1] = 1;
        byte root = 1;
        for (int i = 0; i < degree; i++)
        {
            for (int j = 0; j < degree; j++)
            {
                result[j] = GfMultiply(result[j], root);
                if (j + 1 < degree)
                    result[j] ^= result[j + 1];
            }
            root = GfMultiply(root, 0x02);
        }
        return result;
    }

    private static byte[] ComputeReedSolomonRemainder(byte[] data, byte[] divisor)
    {
        byte[] result = new byte[divisor.Length];
        foreach (byte b in data)
        {
            byte factor = (byte)(b ^ result[0]);
            Array.Copy(result, 1, result, 0, result.Length - 1);
            result[^1] = 0;
            for (int i = 0; i < result.Length; i++)
                result[i] ^= GfMultiply(divisor[i], factor);
        }
        return result;
    }

    private static byte GfMultiply(byte x, byte y)
    {
        int z = 0;
        for (int i = 7; i >= 0; i--)
        {
            z = (z << 1) ^ ((z >> 7) * 0x11D);
            z ^= ((y >> i) & 1) * x;
        }
        return (byte)z;
    }
}
