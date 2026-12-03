using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;

namespace Classroom_Management_C__Mini_Project.Helpers
{
    public static class KanagawaWaveRenderer
    {
        // Левая колонна занимает [3..10] -> 11 пустой разделитель, 12 = ровный старт как в WriteWidgetInPlace/Ask.
        private const int SidePadding = 12;

        // Референсное векторное пространство гравюры (соотношение 360 : 145 ≈ 2.48 : 1)
        private const double RefW = 360.0;
        private const double RefH = 145.0;
        private const double TargetPrintAspect = RefW / RefH;

        // 16 символов квадрантов: бит 0 = TL, бит 1 = TR, бит 2 = BL, бит 3 = BR
        private static readonly char[] QuadrantChars =
        {
            ' ', '▘', '▝', '▀',
            '▖', '▌', '▞', '▛',
            '▗', '▚', '▐', '▜',
            '▄', '▙', '▟', '█'
        };

        // Матрица Байера 4x4 для сверхтонкого микродизеринга Sixel
        private static readonly int[,] Bayer4x4 =
        {
            {  0,  8,  2, 10 },
            { 12,  4, 14,  6 },
            {  3, 11,  1,  9 },
            { 15,  7, 13,  5 }
        };

        // 240-цветная палитра Хокусая (индекс 0 = полная прозрачность в Sixel) + O(1) LUT
        private static readonly Rgb[] SixelPalette = BuildSixelPalette240();
        private static readonly byte[] SixelLut32 = BuildSixelLut32(SixelPalette);

        // Предрасчитанные таблицы экспоненты для ксилографической пены (убирают миллионы вызовов Math.Exp)
        private const double ExpLutMaxD2 = 2.2;
        private const int ExpLutSize = 2048;
        private const double ExpLutScale = (ExpLutSize - 1) / ExpLutMaxD2;
        private static readonly float[] ExpLut165 = BuildExpLut(1.65);
        private static readonly float[] ExpLut175 = BuildExpLut(1.75);

        // Потокобезопасный scratch-буфер для сканлайн-заливки без аллокаций в куче
        [ThreadStatic]
        private static double[]? t_scanNodes;

        // Кэш последнего отрендеренного кадра для мгновенной перерисовки без ресайза
        private static readonly object s_cacheLock = new();
        private static RenderCacheKey s_cachedKey;
        private static string? s_cachedFrame;

        private readonly record struct RenderCacheKey(
            int LeftPadding, int StartRow, int DrawWidth, int RenderRows, bool UseSixel, int CellW, int CellH);

        public static void DrawKanagawaWave(bool useSixel, int sixelCellWidthPx = 8, int sixelCellHeightPx = 16)
        {
            int windowWidth = Console.WindowWidth;
            int windowHeight = Console.WindowHeight;
            int relativeRow = Math.Max(0, Console.CursorTop - Console.WindowTop);
            int availableRows = windowHeight - relativeRow - 1; // -1 гарантирует отсутствие скролла

            int leftPadding = Math.Min(SidePadding, Math.Max(0, (windowWidth - 20) / 2));
            int drawWidth = windowWidth - leftPadding * 2;

            if (drawWidth < 24 || availableRows < 8)
                return;

            int cellW = Math.Max(1, sixelCellWidthPx);
            int cellH = Math.Max(1, sixelCellHeightPx);

            // Сохраняем естественные пропорции гравюры (~2.48:1) и прижимаем волну к нижнему краю окна,
            // оставляя фон консоли полностью нетронутым
            double totalWidthPx = drawWidth * (double)cellW;
            double idealHeightPx = totalWidthPx / TargetPrintAspect;
            int idealRows = (int)Math.Round(idealHeightPx / cellH);

            int renderRows = Math.Clamp(idealRows, Math.Min(8, availableRows), availableRows);
            int bottomAlignedStartRow = relativeRow + (availableRows - renderRows);

            var key = new RenderCacheKey(
                leftPadding, bottomAlignedStartRow, drawWidth, renderRows, useSixel, cellW, cellH);

            lock (s_cacheLock)
            {
                if (s_cachedFrame != null && s_cachedKey == key)
                {
                    Console.Write(s_cachedFrame);
                    return;
                }
            }

            string frame = useSixel
                ? BuildSixelFrame(leftPadding, bottomAlignedStartRow, drawWidth, renderRows, cellW, cellH)
                : BuildTrueColorQuadrantsFrame(leftPadding, bottomAlignedStartRow, drawWidth, renderRows, cellW, cellH);

            lock (s_cacheLock)
            {
                s_cachedKey = key;
                s_cachedFrame = frame;
            }

            Console.Write(frame);
        }

        // =========================================================================
        // 1. ВЫВОД: TRUECOLOR 2x2 КВАДРАНТЫ + ПОЛУТОНА НА ПРОЗРАЧНОМ ФОНЕ (\x1b[49m)
        // =========================================================================

        private static string BuildTrueColorQuadrantsFrame(
            int leftPadding, int relativeStartRow, int cols, int rows, int cellW, int cellH)
        {
            int subW = cols * 2;
            int subH = rows * 2;

            // 4x4 суперсемплинг (64 семпла на символ) для обычных окон и 3x3 (36 семплов) для сверхбольших
            int ssFactor = (cols * rows <= 3200) ? 4 : 3;
            int ssW = subW * ssFactor;
            int ssH = subH * ssFactor;
            int alphaThreshold = (ssFactor == 4) ? 1980 : 1110;

            double physicalAspect = (cols * (double)cellW) / Math.Max(1.0, rows * (double)cellH);

            var canvas = new ArtCanvas(ssW, ssH, physicalAspect);
            RenderArtwork(canvas);

            var subPixels = new SubPixel[subW * subH];
            Pixel[] rawPixels = canvas.Pixels;

            Parallel.For(0, subH, sy =>
            {
                int y0 = sy * ssFactor;
                int rowOff = sy * subW;

                if (ssFactor == 4)
                {
                    for (int sx = 0; sx < subW; sx++)
                    {
                        int x0 = sx * 4;
                        int sumA = 0, sumR = 0, sumG = 0, sumB = 0;

                        for (int dy = 0; dy < 4; dy++)
                        {
                            int py = (y0 + dy) * ssW + x0;
                            AccumulateSample(rawPixels[py], ref sumA, ref sumR, ref sumG, ref sumB);
                            AccumulateSample(rawPixels[py + 1], ref sumA, ref sumR, ref sumG, ref sumB);
                            AccumulateSample(rawPixels[py + 2], ref sumA, ref sumR, ref sumG, ref sumB);
                            AccumulateSample(rawPixels[py + 3], ref sumA, ref sumR, ref sumG, ref sumB);
                        }

                        if (sumA >= alphaThreshold)
                        {
                            subPixels[rowOff + sx] = new SubPixel(
                                true,
                                new Rgb(
                                    (byte)ClampByte(sumR / sumA),
                                    (byte)ClampByte(sumG / sumA),
                                    (byte)ClampByte(sumB / sumA)
                                ));
                        }
                    }
                }
                else
                {
                    for (int sx = 0; sx < subW; sx++)
                    {
                        int x0 = sx * 3;
                        int sumA = 0, sumR = 0, sumG = 0, sumB = 0;

                        for (int dy = 0; dy < 3; dy++)
                        {
                            int py = (y0 + dy) * ssW + x0;
                            AccumulateSample(rawPixels[py], ref sumA, ref sumR, ref sumG, ref sumB);
                            AccumulateSample(rawPixels[py + 1], ref sumA, ref sumR, ref sumG, ref sumB);
                            AccumulateSample(rawPixels[py + 2], ref sumA, ref sumR, ref sumG, ref sumB);
                        }

                        if (sumA >= alphaThreshold)
                        {
                            subPixels[rowOff + sx] = new SubPixel(
                                true,
                                new Rgb(
                                    (byte)ClampByte(sumR / sumA),
                                    (byte)ClampByte(sumG / sumA),
                                    (byte)ClampByte(sumB / sumA)
                                ));
                        }
                    }
                }
            });

            string[] rowBuffers = new string[rows];
            Parallel.For(0, rows, r =>
            {
                var rowSb = new StringBuilder(cols * 24 + 16);
                rowSb.Append("\x1b[").Append(relativeStartRow + r + 1).Append(';').Append(leftPadding + 1).Append('H');

                int sy = r * 2;
                int lastFg = -2;
                int lastBg = -2;

                for (int c = 0; c < cols; c++)
                {
                    int sx = c * 2;
                    SubPixel c0 = subPixels[sy * subW + sx];
                    SubPixel c1 = subPixels[sy * subW + sx + 1];
                    SubPixel c2 = subPixels[(sy + 1) * subW + sx];
                    SubPixel c3 = subPixels[(sy + 1) * subW + sx + 1];

                    SolveTransparentQuadrant(
                        c0, c1, c2, c3, (r + c) & 1,
                        out char glyph, out Rgb fg, out Rgb bg, out bool transparentBg);

                    int bgKey = transparentBg ? -1 : bg.Pack();
                    if (bgKey != lastBg)
                    {
                        if (transparentBg)
                            rowSb.Append("\x1b[49m");
                        else
                            rowSb.Append("\x1b[48;2;").Append(bg.R).Append(';').Append(bg.G).Append(';').Append(bg.B).Append('m');
                        lastBg = bgKey;
                    }

                    if (glyph != ' ')
                    {
                        int fgKey = fg.Pack();
                        if (fgKey != lastFg)
                        {
                            rowSb.Append("\x1b[38;2;").Append(fg.R).Append(';').Append(fg.G).Append(';').Append(fg.B).Append('m');
                            lastFg = fgKey;
                        }
                    }

                    rowSb.Append(glyph);
                }

                rowBuffers[r] = rowSb.ToString();
            });

            int totalLen = 8;
            for (int r = 0; r < rows; r++)
                totalLen += rowBuffers[r].Length;

            var sb = new StringBuilder(totalLen);
            for (int r = 0; r < rows; r++)
                sb.Append(rowBuffers[r]);
            sb.Append("\x1b[0m");
            return sb.ToString();
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void AccumulateSample(Pixel p, ref int sumA, ref int sumR, ref int sumG, ref int sumB)
        {
            if (p.A == 0) return;
            sumA += p.A;
            sumR += p.R * p.A;
            sumG += p.G * p.A;
            sumB += p.B * p.A;
        }

        private static void SolveTransparentQuadrant(
            SubPixel c0, SubPixel c1, SubPixel c2, SubPixel c3, int parity,
            out char glyph, out Rgb bestFg, out Rgb bestBg, out bool transparentBg)
        {
            int coveredMask = (c0.Covered ? 1 : 0)
                            | (c1.Covered ? 2 : 0)
                            | (c2.Covered ? 4 : 0)
                            | (c3.Covered ? 8 : 0);

            if (coveredMask == 0)
            {
                glyph = ' ';
                bestFg = default;
                bestBg = default;
                transparentBg = true;
                return;
            }

            // Частично заполненная ячейка: фон остаётся полностью прозрачным (\x1b[49m)
            if (coveredMask != 15)
            {
                int r = 0, g = 0, b = 0, cnt = 0;
                if (c0.Covered) { r += c0.Color.R; g += c0.Color.G; b += c0.Color.B; cnt++; }
                if (c1.Covered) { r += c1.Color.R; g += c1.Color.G; b += c1.Color.B; cnt++; }
                if (c2.Covered) { r += c2.Color.R; g += c2.Color.G; b += c2.Color.B; cnt++; }
                if (c3.Covered) { r += c3.Color.R; g += c3.Color.G; b += c3.Color.B; cnt++; }

                glyph = QuadrantChars[coveredMask];
                bestFg = new Rgb((byte)(r / cnt), (byte)(g / cnt), (byte)(b / cnt));
                bestBg = default;
                transparentBg = true;
                return;
            }

            transparentBg = false;
            int avgR = (c0.Color.R + c1.Color.R + c2.Color.R + c3.Color.R + 2) >> 2;
            int avgG = (c0.Color.G + c1.Color.G + c2.Color.G + c3.Color.G + 2) >> 2;
            int avgB = (c0.Color.B + c1.Color.B + c2.Color.B + c3.Color.B + 2) >> 2;

            long bestErr = ColorDistSq(c0.Color, avgR, avgG, avgB)
                         + ColorDistSq(c1.Color, avgR, avgG, avgB)
                         + ColorDistSq(c2.Color, avgR, avgG, avgB)
                         + ColorDistSq(c3.Color, avgR, avgG, avgB);

            int bestMask = 0;
            bestBg = new Rgb((byte)avgR, (byte)avgG, (byte)avgB);
            bestFg = bestBg;
            glyph = ' ';

            if (bestErr < 48)
                return;

            for (int mask = 1; mask <= 7; mask++)
            {
                int fgR = 0, fgG = 0, fgB = 0, fgCnt = 0;
                int bgR = 0, bgG = 0, bgB = 0, bgCnt = 0;

                if ((mask & 1) != 0) { fgR += c0.Color.R; fgG += c0.Color.G; fgB += c0.Color.B; fgCnt++; }
                else { bgR += c0.Color.R; bgG += c0.Color.G; bgB += c0.Color.B; bgCnt++; }

                if ((mask & 2) != 0) { fgR += c1.Color.R; fgG += c1.Color.G; fgB += c1.Color.B; fgCnt++; }
                else { bgR += c1.Color.R; bgG += c1.Color.G; bgB += c1.Color.B; bgCnt++; }

                if ((mask & 4) != 0) { fgR += c2.Color.R; fgG += c2.Color.G; fgB += c2.Color.B; fgCnt++; }
                else { bgR += c2.Color.R; bgG += c2.Color.G; bgB += c2.Color.B; bgCnt++; }

                bgR += c3.Color.R; bgG += c3.Color.G; bgB += c3.Color.B; bgCnt++;

                fgR /= fgCnt; fgG /= fgCnt; fgB /= fgCnt;
                bgR /= bgCnt; bgG /= bgCnt; bgB /= bgCnt;

                long err = ((mask & 1) != 0 ? ColorDistSq(c0.Color, fgR, fgG, fgB) : ColorDistSq(c0.Color, bgR, bgG, bgB))
                         + ((mask & 2) != 0 ? ColorDistSq(c1.Color, fgR, fgG, fgB) : ColorDistSq(c1.Color, bgR, bgG, bgB))
                         + ((mask & 4) != 0 ? ColorDistSq(c2.Color, fgR, fgG, fgB) : ColorDistSq(c2.Color, bgR, bgG, bgB))
                         + ColorDistSq(c3.Color, bgR, bgG, bgB);

                if (err < bestErr)
                {
                    bestErr = err;
                    bestMask = mask;
                    bestFg = new Rgb((byte)fgR, (byte)fgG, (byte)fgB);
                    bestBg = new Rgb((byte)bgR, (byte)bgG, (byte)bgB);
                }
            }

            // Для плавных градиентов без резкой геометрической границы используем полутон ▒
            if (bestMask == 3 || bestMask == 5 || bestMask == 6)
            {
                long diagDiff = ColorDistSq(c0.Color, c3.Color.R, c3.Color.G, c3.Color.B)
                              + ColorDistSq(c1.Color, c2.Color.R, c2.Color.G, c2.Color.B);
                long edgeDiff = ColorDistSq(c0.Color, c1.Color.R, c1.Color.G, c1.Color.B)
                              + ColorDistSq(c2.Color, c3.Color.R, c3.Color.G, c3.Color.B);
                if (diagDiff < edgeDiff * 0.65 && parity == 1)
                {
                    glyph = '▒';
                    return;
                }
            }

            glyph = QuadrantChars[bestMask];
        }

        // =========================================================================
        // 2. ВЫВОД: НАТИВНЫЙ SIXEL (240 ЦВЕТОВ + МИКРОДИЗЕРИНГ + СУБПИКСЕЛЬНОЕ СГЛАЖИВАНИЕ)
        // =========================================================================

        private static string BuildSixelFrame(int leftPadding, int relativeStartRow, int cols, int rows, int cellW, int cellH)
        {
            int width = cols * cellW;
            int height = rows * cellH;
            double physicalAspect = (double)width / Math.Max(1, height);

            var canvas = new ArtCanvas(width, height, physicalAspect);
            RenderArtwork(canvas);

            var indexed = new byte[width * height];
            Pixel[] rawPixels = canvas.Pixels;

            Parallel.For(0, height, y =>
            {
                int rowOff = y * width;
                int by = y & 3;
                for (int x = 0; x < width; x++)
                {
                    Pixel p = rawPixels[rowOff + x];
                    if (p.A < 118)
                    {
                        indexed[rowOff + x] = 0; // Полная прозрачность — фон консоли остаётся нетронутым
                        continue;
                    }

                    int d = (Bayer4x4[by, x & 3] - 8) >> 2;
                    int r = ClampByte(p.R + d);
                    int g = ClampByte(p.G + d);
                    int b = ClampByte(p.B + d);
                    indexed[rowOff + x] = FindNearestSixelColorFast(r, g, b);
                }
            });

            int paletteCount = SixelPalette.Length;
            int bandCount = (height + 5) / 6;
            string[] bandStrings = new string[bandCount];

            Parallel.For(0, bandCount, b =>
            {
                int y = b * 6;
                int bandH = Math.Min(6, height - y);
                bool[] usedInBand = new bool[paletteCount];
                byte[] sixelRow = new byte[width];
                var bandSb = new StringBuilder(width * 2);

                for (int dy = 0; dy < bandH; dy++)
                {
                    int rowOff = (y + dy) * width;
                    for (int x = 0; x < width; x++)
                    {
                        byte idx = indexed[rowOff + x];
                        if (idx != 0) usedInBand[idx] = true;
                    }
                }

                bool firstColor = true;
                for (int colorIdx = 1; colorIdx < paletteCount; colorIdx++)
                {
                    if (!usedInBand[colorIdx]) continue;

                    if (!firstColor) bandSb.Append('$');
                    firstColor = false;
                    bandSb.Append('#').Append(colorIdx);

                    for (int x = 0; x < width; x++)
                    {
                        int bits = 0;
                        for (int dy = 0; dy < bandH; dy++)
                        {
                            if (indexed[(y + dy) * width + x] == colorIdx)
                                bits |= 1 << dy;
                        }
                        sixelRow[x] = (byte)(bits + 63);
                    }

                    AppendSixelRle(bandSb, sixelRow, width);
                }

                bandStrings[b] = bandSb.ToString();
            });

            var sb = new StringBuilder(width * height / 3 + 4096);
            sb.Append("\x1b[").Append(relativeStartRow + 1).Append(';').Append(leftPadding + 1).Append('H');
            sb.Append("\x1bP0;1q\"1;1;").Append(width).Append(';').Append(height);

            for (int i = 1; i < paletteCount; i++)
            {
                Rgb c = SixelPalette[i];
                sb.Append('#').Append(i).Append(";2;")
                  .Append(c.R * 100 / 255).Append(';')
                  .Append(c.G * 100 / 255).Append(';')
                  .Append(c.B * 100 / 255);
            }

            for (int b = 0; b < bandCount; b++)
            {
                sb.Append(bandStrings[b]);
                if (b + 1 < bandCount) sb.Append('-');
            }

            sb.Append("\x1b\\");
            return sb.ToString();
        }

        private static void AppendSixelRle(StringBuilder sb, byte[] row, int width)
        {
            int end = width;
            while (end > 0 && row[end - 1] == 63) end--;

            int i = 0;
            while (i < end)
            {
                byte val = row[i];
                int run = 1;
                while (i + run < end && row[i + run] == val) run++;

                if (run >= 4)
                    sb.Append('!').Append(run).Append((char)val);
                else
                    for (int k = 0; k < run; k++) sb.Append((char)val);

                i += run;
            }
        }

        // =========================================================================
        // 3. ХУДОЖЕСТВЕННАЯ КОМПОЗИЦИЯ «БОЛЬШАЯ ВОЛНА В КАНАГАВЕ» (360 x 145)
        // =========================================================================

        private static void RenderArtwork(ArtCanvas c)
        {
            // 1. Дальний горизонт моря слева
            DrawFarLeftHorizonWave(c);

            // 2. Гора Фудзи (заснеженный конус с 4 острыми ледниковыми хребтами в просвете волны)
            DrawMountFuji(c);

            // 3. Дальняя тёмно-синяя впадина под Фудзи
            DrawFarTroughWave(c);

            // 4. Дальний правый вздымающийся вал с пеной и гребнем когтей
            DrawFarRightBreaker(c);

            // 5. Лодка №3 (проходит вдоль тёмного подножия Фудзи вправо-вверх, оставляя вершину открытой)
            DrawOshiokuriBoat(c,
                200, 99, 266, 107, 326, 62,
                hullHalfH: 3.7, rowerCount: 8, prowAtEnd: false, rowerStartT: 0.45, rowerEndT: 0.88, drawOars: true);

            // 6. Средняя правая волна с криволинейными полосами и пенным шлейфом
            DrawMidRightWave(c);

            // 7. Главная Большая волна + криволинейные полосы сио-судзи + 2 яруса пены + 38 когтей
            DrawGreatWave(c);

            // 8. Лодка №1 (слева, врезается в крутую стену Большой волны)
            DrawOshiokuriBoat(c,
                12, 52, 56, 85, 108, 97,
                hullHalfH: 4.1, rowerCount: 8, prowAtEnd: false, rowerStartT: 0.42, rowerEndT: 0.85, drawOars: true);

            // 9. Передняя левая волна («Малая Фудзи») с ксилографическим каскадом пены
            DrawForegroundLeftWave(c);

            // 10. Бурлящий пенный котёл и закрученные волны в левом нижнем углу
            DrawBottomLeftChurningFoam(c);

            // 11. Лодка №2 (передний план, в глубокой ложбине) + носовой всплеск
            DrawOshiokuriBoat(c,
                142, 97, 210, 126, 304, 105,
                hullHalfH: 4.7, rowerCount: 10, prowAtEnd: false, rowerStartT: 0.48, rowerEndT: 0.88, drawOars: true);
            DrawBowSplash(c);

            // 12. Передняя правая волна внизу с пенными языками
            DrawBottomForegroundWave(c);

            // 13. Снежные брызги пены в воздухе вокруг арки и Фудзи (без закраски фона)
            DrawSeaSprayArcs(c);
        }

        // =========================================================================
        // 4. ДЕТАЛЬНЫЕ РЕНДЕРЕРЫ СЛОЁВ (КРИВОЛИНЕЙНЫЕ ПОТОКИ + КСИЛОГРАФИЧЕСКАЯ ПЕНА)
        // =========================================================================

        private static void DrawFarLeftHorizonWave(ArtCanvas c)
        {
            var outer = SampleQuad(0, 52, 26, 48, 56, 53, 30);
            var inner = SampleQuad(0, 74, 28, 74, 56, 74, 20);

            var poly = new List<Pt>(outer);
            poly.Add(new Pt(56, 74));
            poly.Add(new Pt(0, 74));

            var style = new CurvilinearWaveParams
            {
                StripeCycles = 4.2,
                DeepCol = new Rgb(6, 18, 46),
                MidCol = new Rgb(19, 52, 98),
                LightCol = new Rgb(58, 106, 146),
                VeinCol = new Rgb(122, 164, 192),
                CrestGlow = new Rgb(94, 142, 174),
                CrestGlowDepth = 4.2,
                OutlineThickness = 1.05,
                RibSharpness = 0.72,
                AddSprayDots = false
            };

            FillCurvilinearWave(c, poly, inner, outer, style);

            var foam = new WoodblockFoamCompositor(c);
            foam.AddWoodblockCrest(foam.Front, outer, 0.0, 0.94, lobeRadius: 1.5, dripLength: 0.8, scallopFreq: 18, seed: 5);
            foam.Composite();
        }

        private static void DrawMountFuji(ArtCanvas c)
        {
            const double cx = 238.0;
            const double peakY = 76.5;
            const double baseY = 109.0;

            var poly = new List<Pt>(120);
            AppendQuad(poly, 195, baseY, 222, 97.0, 235.2, peakY, 48);
            poly.Add(new Pt(237.0, peakY + 0.55));
            poly.Add(new Pt(239.2, peakY + 0.55));
            poly.Add(new Pt(241.0, peakY));
            AppendQuad(poly, 241.0, peakY, 253, 97.0, 281, baseY, 48);

            Rgb sumiInk = new(5, 11, 22);
            Rgb fujiDeep = new(6, 15, 38);
            Rgb fujiMid = new(15, 36, 72);
            Rgb fujiRim = new(92, 134, 168);
            Rgb snowLit = new(244, 238, 224);
            Rgb snowMid = new(212, 218, 222);
            Rgb snowShade = new(128, 160, 184);

            c.FillPolygon(poly, (rx, ry) =>
            {
                double relH = Clamp01((baseY - ry) / (baseY - peakY));
                double dx = rx - cx;
                double absDx = Math.Abs(dx);

                double halfWidthAtY = 2.9 + 40.0 * Math.Pow(1.0 - relH, 1.50);
                double edgeDist = Math.Max(0.0, halfWidthAtY - absDx);

                double normX = dx / Math.Max(2.9, halfWidthAtY);

                // Острые ледниковые хребты (*яма-хида*), врезающиеся в снежную шапку Фудзи
                double finger1 = Math.Exp(-Math.Pow((normX + 0.44) / 0.13, 2.0)) * 0.25;
                double finger2 = Math.Exp(-Math.Pow((normX + 0.08) / 0.10, 2.0)) * 0.29;
                double finger3 = Math.Exp(-Math.Pow((normX - 0.26) / 0.12, 2.0)) * 0.26;
                double finger4 = Math.Exp(-Math.Pow((normX - 0.56) / 0.11, 2.0)) * 0.19;
                double snowLine = 0.42 + (finger1 + finger2 + finger3 + finger4) * SmoothStep(0.95, 0.30, relH);

                double ridge = Math.Sin(normX * 28.0 + 0.4) * 0.5 + 0.5;
                Rgb body = Rgb.Lerp(fujiDeep, fujiMid, SmoothStep(0.0, 0.78, relH) * 0.72 + ridge * 0.28);

                // Деликатный световой контур склонов Фудзи на фоне тёмного терминала
                double rimMask = SmoothStep(2.2, 0.25, edgeDist) * SmoothStep(0.05, 0.46, relH);
                body = Rgb.Lerp(body, fujiRim, rimMask * 0.82);

                double gullyShade = SmoothStep(-0.35, 0.85, Math.Sin(normX * 30.0 + 0.7));
                Rgb snow = dx < 0
                    ? Rgb.Lerp(snowLit, snowMid, gullyShade * 0.36)
                    : Rgb.Lerp(snowMid, snowShade, 0.34 + gullyShade * 0.48);

                double snowMask = SmoothStep(snowLine - 0.016, snowLine + 0.016, relH);
                Rgb col = Rgb.Lerp(body, snow, snowMask);

                if (Math.Abs(relH - snowLine) < 0.018 && relH < 0.90)
                    col = Rgb.Lerp(col, sumiInk, 0.74);

                if (edgeDist < 0.52)
                    col = Rgb.Lerp(sumiInk, col, edgeDist / 0.52);

                return Pixel.Opaque(col);
            });
        }

        private static void DrawFarTroughWave(ArtCanvas c)
        {
            var outer = SampleQuad(148, 113, 206, 102, 270, 110, 40);
            var inner = SampleQuad(148, RefH, 209, RefH, 270, RefH, 20);

            var poly = new List<Pt>(outer);
            poly.Add(new Pt(270, RefH));
            poly.Add(new Pt(148, RefH));

            var style = new CurvilinearWaveParams
            {
                StripeCycles = 5.5,
                DeepCol = new Rgb(6, 16, 42),
                MidCol = new Rgb(16, 44, 86),
                LightCol = new Rgb(52, 96, 136),
                VeinCol = new Rgb(112, 154, 184),
                CrestGlow = new Rgb(84, 130, 164),
                CrestGlowDepth = 4.5,
                OutlineThickness = 1.05,
                RibSharpness = 0.76,
                AddSprayDots = false
            };

            FillCurvilinearWave(c, poly, inner, outer, style);

            var foam = new WoodblockFoamCompositor(c);
            foam.AddWoodblockCrest(foam.Front, outer, 0.14, 0.86, lobeRadius: 1.4, dripLength: 0.7, scallopFreq: 16, seed: 11);
            foam.Composite();
        }

        private static void DrawFarRightBreaker(ArtCanvas c)
        {
            var outer = new List<Pt>(75);
            AppendQuad(outer, 194, 120, 278, 107, 336, 58, 45);
            AppendQuad(outer, 336, 58, 349, 48, 360, 40, 24);

            var inner = SampleQuad(194, RefH, 280, RefH, RefW, RefH, 24);

            var poly = new List<Pt>(outer);
            poly.Add(new Pt(RefW, RefH));
            poly.Add(new Pt(194, RefH));

            var style = new CurvilinearWaveParams
            {
                StripeCycles = 7.5,
                DeepCol = new Rgb(6, 18, 46),
                MidCol = new Rgb(18, 50, 96),
                LightCol = new Rgb(56, 104, 144),
                VeinCol = new Rgb(122, 164, 192),
                CrestGlow = new Rgb(88, 134, 168),
                CrestGlowDepth = 8.5,
                OutlineThickness = 1.15,
                RibSharpness = 0.84,
                AddSprayDots = false
            };

            var mask = FillCurvilinearWave(c, poly, inner, outer, style);

            DrawClippedWaterRibbon(c, mask, 224, 122, 292, 108, 354, 55, 1.9, new Rgb(112, 154, 184));
            DrawClippedWaterRibbon(c, mask, 248, 126, 310, 110, 358, 66, 1.7, new Rgb(6, 17, 44));

            var foam = new WoodblockFoamCompositor(c);
            foam.AddWoodblockCrest(foam.Back, outer, 0.42, 1.0, lobeRadius: 4.8, dripLength: 4.2, scallopFreq: 20, seed: 21);
            foam.AddWoodblockCrest(foam.Front, outer, 0.48, 1.0, lobeRadius: 3.1, dripLength: 2.8, scallopFreq: 22, seed: 25);

            foam.AddHookedTalon(foam.Front, 358, 42, 343, 43, 330, 51, 2.1, 0.16, hookX: 3.2, hookY: 2.5, droplets: 2);
            foam.AddHookedTalon(foam.Front, 352, 48, 338, 51, 326, 59, 1.9, 0.15, hookX: 2.8, hookY: 2.2, droplets: 2);
            foam.AddHookedTalon(foam.Front, 344, 55, 331, 59, 320, 67, 1.7, 0.14, hookX: 2.4, hookY: 1.9, droplets: 1);
            foam.AddHookedTalon(foam.Front, 334, 62, 322, 67, 312, 75, 1.5, 0.13, hookX: 2.1, hookY: 1.6, droplets: 1);
            foam.Composite();
        }

        private static void DrawMidRightWave(ArtCanvas c)
        {
            var outer = new List<Pt>(70);
            AppendQuad(outer, 196, 130, 256, 118, 304, 95, 38);
            AppendQuad(outer, 304, 95, 333, 81, 360, 66, 30);

            var inner = SampleQuad(196, RefH, 282, RefH, RefW, RefH, 22);

            var poly = new List<Pt>(outer);
            poly.Add(new Pt(RefW, RefH));
            poly.Add(new Pt(196, RefH));

            var style = new CurvilinearWaveParams
            {
                StripeCycles = 6.8,
                DeepCol = new Rgb(6, 17, 44),
                MidCol = new Rgb(18, 48, 92),
                LightCol = new Rgb(54, 100, 140),
                VeinCol = new Rgb(118, 160, 188),
                CrestGlow = new Rgb(84, 130, 164),
                CrestGlowDepth = 7.5,
                OutlineThickness = 1.15,
                RibSharpness = 0.82,
                AddSprayDots = false
            };

            var mask = FillCurvilinearWave(c, poly, inner, outer, style);

            DrawClippedWaterRibbon(c, mask, 220, 132, 284, 116, 356, 80, 1.9, new Rgb(108, 150, 180));
            DrawClippedWaterRibbon(c, mask, 254, 136, 309, 119, 359, 94, 1.7, new Rgb(6, 17, 44));

            var foam = new WoodblockFoamCompositor(c);
            foam.AddWoodblockCrest(foam.Back, outer, 0.40, 1.0, lobeRadius: 4.1, dripLength: 3.4, scallopFreq: 18, seed: 33);
            foam.AddWoodblockCrest(foam.Front, outer, 0.45, 1.0, lobeRadius: 2.6, dripLength: 2.2, scallopFreq: 20, seed: 39);
            foam.AddHookedTalon(foam.Front, 306, 93, 294, 89, 284, 94, 1.6, 0.14, hookX: 2.2, hookY: 1.8, droplets: 1);
            foam.AddHookedTalon(foam.Front, 324, 84, 312, 79, 302, 84, 1.6, 0.14, hookX: 2.2, hookY: 1.8, droplets: 1);
            foam.AddHookedTalon(foam.Front, 342, 75, 330, 70, 320, 75, 1.6, 0.14, hookX: 2.2, hookY: 1.8, droplets: 1);
            foam.Composite();
        }

        private static void DrawGreatWave(ArtCanvas c)
        {
            // Внешний спинной свод Большой волны
            var outerCrest = new List<Pt>(105);
            AppendQuad(outerCrest, 12, 64, 58, 3.5, 138, 4.0, 58);
            AppendQuad(outerCrest, 138, 4.0, 190, 7.0, 224, 38.0, 46);

            // Внутренняя C-образная арка Большой волны
            var innerArch = new List<Pt>(95);
            AppendQuad(innerArch, 224, 38.0, 152, 24.5, 125, 67.0, 50);
            AppendQuad(innerArch, 125, 67.0, 118, 104.0, 184, 136.0, 44);

            // Криволинейная опорная кривая для линий тока (от нижнего основания вдоль внутренней арки к своду)
            var streamlineInner = new List<Pt>(90);
            AppendQuad(streamlineInner, 184, 138.0, 118, 104.0, 125, 67.0, 42);
            AppendQuad(streamlineInner, 125, 67.0, 152, 24.5, 224, 38.0, 46);

            var streamlineOuter = new List<Pt>(90);
            AppendQuad(streamlineOuter, 12, 138.0, 12, 92.0, 14, 62.0, 24);
            AppendQuad(streamlineOuter, 14, 62.0, 58, 3.5, 138, 4.0, 36);
            AppendQuad(streamlineOuter, 138, 4.0, 190, 7.0, 224, 38.0, 30);

            var poly = new List<Pt>(outerCrest.Count + innerArch.Count + 2);
            poly.AddRange(outerCrest);
            poly.AddRange(innerArch);
            poly.Add(new Pt(12, RefH));

            // Настоящие криволинейные полосы сио-судзи в глубокой берлинской лазури оригинала
            var style = new CurvilinearWaveParams
            {
                StripeCycles = 9.2,
                DeepCol = new Rgb(6, 17, 46),
                MidCol = new Rgb(18, 50, 98),
                LightCol = new Rgb(56, 104, 146),
                VeinCol = new Rgb(126, 168, 196),
                CrestGlow = new Rgb(88, 136, 172),
                CrestGlowDepth = 10.5,
                OutlineThickness = 1.35,
                RibSharpness = 0.90,
                AddSprayDots = true
            };

            var mask = FillCurvilinearWave(c, poly, streamlineInner, streamlineOuter, style);

            // Дополнительные светотеневые гравированные ленты вдоль изгиба спины Большой волны
            DrawClippedWaterRibbon(c, mask, 20, 72, 66, 17, 156, 14, 2.3, new Rgb(118, 160, 190));
            DrawClippedWaterRibbon(c, mask, 26, 86, 76, 26, 169, 20, 2.0, new Rgb(6, 16, 42));
            DrawClippedWaterRibbon(c, mask, 32, 100, 86, 36, 180, 26, 2.2, new Rgb(108, 150, 182));
            DrawClippedWaterRibbon(c, mask, 40, 114, 95, 47, 186, 32, 2.0, new Rgb(5, 15, 38));
            DrawClippedWaterRibbon(c, mask, 48, 128, 104, 58, 182, 39, 2.0, new Rgb(102, 144, 176));

            // Резкий контур тушью *суми* под сводом Большой волны
            DrawQuadStroke(c, 220, 37.5, 152, 24.5, 125, 67, 1.50, 1.05, new Rgb(5, 11, 24));
            DrawQuadStroke(c, 125, 67, 118, 104, 182, 135, 1.30, 0.95, new Rgb(5, 11, 24));

            // =================================================================
            // МНОГОЯРУСНАЯ КСИЛОГРАФИЧЕСКАЯ ПЕНА, СРЕДНИЙ КАСКАД И 38 КОГТЕЙ
            // =================================================================
            var foam = new WoodblockFoamCompositor(c);

            // 1. Основная гребенчатая шапка пены вдоль свода Большой волны
            foam.AddWoodblockCrest(foam.Back, outerCrest, 0.16, 0.99, lobeRadius: 5.8, dripLength: 5.2, scallopFreq: 26, seed: 41);
            foam.AddWoodblockCrest(foam.Front, outerCrest, 0.20, 0.97, lobeRadius: 3.9, dripLength: 3.4, scallopFreq: 28, seed: 47);

            // 2. Второй диагональный каскад пены на левом склоне Большой волны (над лодкой №1)
            var midFlankShelf = SampleQuad(16, 46, 68, 44, 130, 56, 60);
            foam.AddWoodblockCrest(foam.Back, midFlankShelf, 0.04, 0.96, lobeRadius: 4.3, dripLength: 3.8, scallopFreq: 22, seed: 53);
            foam.AddWoodblockCrest(foam.Front, midFlankShelf, 0.08, 0.92, lobeRadius: 2.8, dripLength: 2.4, scallopFreq: 24, seed: 59);

            // Когти среднего каскада (взмывают вверх-влево над лодкой №1)
            foam.AddHookedTalon(foam.Front, 24, 48, 36, 37, 48, 40, 1.85, 0.14, hookX: -2.2, hookY: 1.8, droplets: 2);
            foam.AddHookedTalon(foam.Front, 42, 47, 56, 35, 69, 39, 2.00, 0.14, hookX: -2.4, hookY: 1.9, droplets: 2);
            foam.AddHookedTalon(foam.Front, 62, 48, 77, 37, 90, 42, 2.05, 0.14, hookX: -2.5, hookY: 2.0, droplets: 2);
            foam.AddHookedTalon(foam.Front, 82, 50, 97, 41, 109, 47, 1.95, 0.14, hookX: -2.4, hookY: 1.9, droplets: 2);
            foam.AddHookedTalon(foam.Front, 102, 53, 116, 46, 127, 53, 1.75, 0.13, hookX: -2.2, hookY: 1.8, droplets: 1);

            // 3. Теневой ярус когтей в Back-слое (двухцветный рельеф нисики-э)
            foam.AddHookedTalon(foam.Back, 118, 12.0, 144, 7.5, 162, 16.0, 2.5, 0.18, hookX: -3.2, hookY: 1.8, droplets: 1);
            foam.AddHookedTalon(foam.Back, 138, 10.5, 166, 8.2, 185, 18.5, 2.8, 0.18, hookX: -3.6, hookY: 1.8, droplets: 1);
            foam.AddHookedTalon(foam.Back, 158, 13.5, 188, 14.2, 206, 26.0, 2.9, 0.18, hookX: -4.2, hookY: 1.4, droplets: 1);
            foam.AddHookedTalon(foam.Back, 178, 20.5, 206, 25.5, 222, 38.5, 2.8, 0.16, hookX: -5.0, hookY: -1.4, droplets: 1);
            foam.AddHookedTalon(foam.Back, 192, 28.5, 214, 37.5, 214, 50.5, 2.4, 0.16, hookX: -5.4, hookY: -2.2, droplets: 1);
            foam.AddHookedTalon(foam.Back, 172, 30.0, 186, 40.0, 181, 52.5, 2.2, 0.16, hookX: -4.8, hookY: -2.0, droplets: 1);

            // 4. Передний слой: верхние ветровые перья и когти вдоль всего гребня
            foam.AddHookedTalon(foam.Front, 76, 18.5, 96, 9.5, 112, 13.0, 2.0, 0.14, hookX: -1.8, hookY: 1.5, droplets: 1);
            foam.AddHookedTalon(foam.Front, 92, 13.5, 113, 6.2, 130, 10.5, 2.3, 0.15, hookX: -2.0, hookY: 1.7, droplets: 2);
            foam.AddHookedTalon(foam.Front, 108, 8.8, 132, 2.8, 151, 8.2, 2.6, 0.16, hookX: -2.4, hookY: 2.0, droplets: 2);
            foam.AddHookedTalon(foam.Front, 126, 6.2, 154, 2.0, 175, 9.2, 2.9, 0.16, hookX: -2.7, hookY: 2.3, droplets: 2);
            foam.AddHookedTalon(foam.Front, 144, 7.2, 175, 5.2, 196, 15.5, 3.0, 0.16, hookX: -3.2, hookY: 2.5, droplets: 2);
            foam.AddHookedTalon(foam.Front, 162, 10.5, 194, 11.2, 215, 23.0, 3.0, 0.16, hookX: -3.6, hookY: 2.5, droplets: 3);

            // Пучок А: Главный правый кулак орлиных когтей (крупные + острые вторичные ответвления)
            foam.AddHookedTalon(foam.Front, 184, 18.5, 215, 23.5, 232, 37.5, 2.9, 0.15, hookX: -5.0, hookY: 1.8, droplets: 3);
            foam.AddHookedTalon(foam.Front, 196, 22.5, 224, 29.5, 238, 43.5, 2.0, 0.13, hookX: -4.2, hookY: 1.5, droplets: 2);
            foam.AddHookedTalon(foam.Front, 199, 25.0, 225, 33.0, 231, 48.0, 2.7, 0.15, hookX: -6.8, hookY: -0.9, droplets: 3);
            foam.AddHookedTalon(foam.Front, 194, 29.0, 215, 38.2, 214, 52.0, 2.5, 0.14, hookX: -6.5, hookY: -2.3, droplets: 3);
            foam.AddHookedTalon(foam.Front, 207, 31.5, 230, 39.8, 239, 51.0, 1.85, 0.13, hookX: -4.0, hookY: 1.5, droplets: 2);
            foam.AddHookedTalon(foam.Front, 187, 33.0, 205, 42.5, 203, 53.5, 1.85, 0.13, hookX: -5.2, hookY: -2.2, droplets: 2);

            // Пучок Б: Центральный ветвящийся пучок над сводом
            foam.AddHookedTalon(foam.Front, 169, 26.8, 186, 38.8, 181, 52.5, 2.4, 0.14, hookX: -5.8, hookY: -1.9, droplets: 3);
            foam.AddHookedTalon(foam.Front, 176, 31.2, 194, 41.0, 194, 50.8, 1.75, 0.13, hookX: -4.2, hookY: -2.0, droplets: 2);
            foam.AddHookedTalon(foam.Front, 158, 29.2, 168, 39.8, 162, 49.5, 2.05, 0.14, hookX: -4.8, hookY: -2.0, droplets: 2);
            foam.AddHookedTalon(foam.Front, 164, 34.0, 175, 43.5, 171, 52.0, 1.60, 0.12, hookX: -3.8, hookY: -1.8, droplets: 1);

            // Пучок В: Левый внутренний пучок закрученных когтей
            foam.AddHookedTalon(foam.Front, 144, 32.0, 153, 44.0, 146, 54.5, 2.05, 0.14, hookX: -4.8, hookY: -1.9, droplets: 2);
            foam.AddHookedTalon(foam.Front, 134, 38.5, 142, 48.8, 135, 57.2, 1.75, 0.13, hookX: -4.0, hookY: -1.8, droplets: 2);
            foam.AddHookedTalon(foam.Front, 127, 45.5, 134, 54.0, 128, 61.0, 1.50, 0.12, hookX: -3.0, hookY: -1.5, droplets: 1);

            // Кружевные просветы тёмной воды внутри толстой шапки пены
            foam.CarveEye(foam.Front, 122, 13.5, 2.2, 1.3);
            foam.CarveEye(foam.Front, 140, 11.2, 2.7, 1.5);
            foam.CarveEye(foam.Front, 163, 13.8, 2.9, 1.5);
            foam.CarveEye(foam.Front, 183, 20.4, 2.4, 1.3);
            foam.CarveEye(foam.Front, 74, 48.5, 2.3, 1.2);

            foam.Composite();
        }

        private static void DrawForegroundLeftWave(ArtCanvas c)
        {
            var leftSlope = new List<Pt>(70);
            AppendQuad(leftSlope, 0, 81, 61, 89, 115, 64, 48);
            AppendQuad(leftSlope, 115, 64, 128, 63.5, 138, 75, 22);

            var rightSlope = new List<Pt>(60);
            AppendQuad(rightSlope, 138, 75, 162, 105, 207, RefH, 45);

            var innerBase = SampleQuad(0, RefH, 104, RefH, 207, RefH, 24);

            var poly = new List<Pt>(leftSlope.Count + rightSlope.Count + 2);
            poly.AddRange(leftSlope);
            poly.AddRange(rightSlope);
            poly.Add(new Pt(0, RefH));

            var style = new CurvilinearWaveParams
            {
                StripeCycles = 8.4,
                DeepCol = new Rgb(6, 16, 42),
                MidCol = new Rgb(18, 48, 94),
                LightCol = new Rgb(54, 102, 142),
                VeinCol = new Rgb(118, 160, 188),
                CrestGlow = new Rgb(84, 130, 164),
                CrestGlowDepth = 8.2,
                OutlineThickness = 1.20,
                RibSharpness = 0.85,
                AddSprayDots = true
            };

            var mask = FillCurvilinearWave(c, poly, innerBase, leftSlope, style);

            DrawClippedWaterRibbon(c, mask, 2, 113, 41, 105, 83, 129, 2.1, new Rgb(108, 150, 180));
            DrawClippedWaterRibbon(c, mask, 7, 130, 50, 121, 99, 142, 1.9, new Rgb(6, 16, 42));
            DrawClippedWaterRibbon(c, mask, 138, 121, 165, 129, 196, 144, 1.9, new Rgb(102, 144, 174));

            var foam = new WoodblockFoamCompositor(c);

            var peakCap = new List<Pt>(80);
            AppendQuad(peakCap, 34, 98, 83, 81, 117, 64, 42);
            AppendQuad(peakCap, 117, 64, 144, 86, 173, 115, 42);

            foam.AddWoodblockCrest(foam.Back, peakCap, 0.03, 0.97, lobeRadius: 6.4, dripLength: 6.2, scallopFreq: 24, seed: 71);
            foam.AddWoodblockCrest(foam.Front, peakCap, 0.07, 0.93, lobeRadius: 4.3, dripLength: 4.1, scallopFreq: 26, seed: 79);

            var lowerCascade = SampleQuad(2, 82, 52, 86, 106, 99, 50);
            foam.AddWoodblockCrest(foam.Back, lowerCascade, 0.04, 0.96, lobeRadius: 4.6, dripLength: 4.2, scallopFreq: 20, seed: 83);
            foam.AddWoodblockCrest(foam.Front, lowerCascade, 0.08, 0.92, lobeRadius: 3.0, dripLength: 2.6, scallopFreq: 22, seed: 89);

            // Загнутые когти пены на гребне и левом склоне «Малой Фудзи»
            foam.AddHookedTalon(foam.Front, 104, 73, 118, 60, 132, 64, 2.2, 0.15, hookX: -2.6, hookY: 1.9, droplets: 2);
            foam.AddHookedTalon(foam.Front, 115, 66, 131, 62, 143, 71, 2.3, 0.15, hookX: -2.8, hookY: 2.2, droplets: 2);
            foam.AddHookedTalon(foam.Front, 124, 70, 139, 71, 149, 80, 2.0, 0.14, hookX: -2.5, hookY: 1.9, droplets: 1);
            foam.AddHookedTalon(foam.Front, 86, 85, 99, 74, 110, 75, 1.85, 0.14, hookX: -2.2, hookY: 1.8, droplets: 1);
            foam.AddHookedTalon(foam.Front, 63, 89, 78, 80, 89, 84, 1.75, 0.13, hookX: -2.0, hookY: 1.8, droplets: 1);
            foam.AddHookedTalon(foam.Front, 38, 88, 54, 82, 65, 88, 1.75, 0.13, hookX: -2.0, hookY: 1.8, droplets: 1);
            foam.AddHookedTalon(foam.Front, 16, 85, 32, 80, 43, 88, 1.65, 0.13, hookX: -1.9, hookY: 1.7, droplets: 1);
            foam.AddHookedTalon(foam.Front, 59, 101, 74, 98, 86, 108, 1.65, 0.13, hookX: -2.5, hookY: 1.9, droplets: 1);
            foam.AddHookedTalon(foam.Front, 81, 109, 97, 108, 108, 118, 1.65, 0.13, hookX: -2.5, hookY: 1.9, droplets: 1);

            foam.Composite();
        }

        // Бурлящий пенный котёл и закрученные волны в левом нижнем углу
        private static void DrawBottomLeftChurningFoam(ArtCanvas c)
        {
            var outer = new List<Pt>(65);
            AppendQuad(outer, 0, 116, 46, 106, 92, 122, 36);
            AppendQuad(outer, 92, 122, 124, 132, 152, RefH, 28);

            var inner = SampleQuad(0, RefH, 76, RefH, 152, RefH, 20);

            var poly = new List<Pt>(outer);
            poly.Add(new Pt(0, RefH));

            var style = new CurvilinearWaveParams
            {
                StripeCycles = 6.2,
                DeepCol = new Rgb(6, 15, 40),
                MidCol = new Rgb(16, 46, 90),
                LightCol = new Rgb(54, 100, 140),
                VeinCol = new Rgb(118, 160, 188),
                CrestGlow = new Rgb(84, 130, 164),
                CrestGlowDepth = 6.2,
                OutlineThickness = 1.15,
                RibSharpness = 0.86,
                AddSprayDots = true
            };

            FillCurvilinearWave(c, poly, inner, outer, style);

            var foam = new WoodblockFoamCompositor(c);
            foam.AddWoodblockCrest(foam.Back, outer, 0.04, 0.92, lobeRadius: 3.8, dripLength: 3.2, scallopFreq: 20, seed: 91);
            foam.AddWoodblockCrest(foam.Front, outer, 0.08, 0.88, lobeRadius: 2.5, dripLength: 2.1, scallopFreq: 22, seed: 97);

            foam.AddHookedTalon(foam.Front, 12, 114, 28, 106, 42, 112, 1.75, 0.14, hookX: -2.2, hookY: 1.7, droplets: 2);
            foam.AddHookedTalon(foam.Front, 42, 112, 58, 107, 72, 115, 1.85, 0.14, hookX: -2.4, hookY: 1.8, droplets: 2);
            foam.AddHookedTalon(foam.Front, 70, 116, 86, 114, 98, 124, 1.75, 0.14, hookX: -2.4, hookY: 1.8, droplets: 2);
            foam.AddHookedTalon(foam.Front, 96, 124, 112, 124, 124, 134, 1.65, 0.13, hookX: -2.2, hookY: 1.7, droplets: 1);
            foam.Composite();
        }

        private static void DrawBottomForegroundWave(ArtCanvas c)
        {
            var outer = new List<Pt>(105);
            AppendQuad(outer, 126, RefH, 189, 127, 241, 113, 38);
            AppendQuad(outer, 241, 113, 261, 112.5, 272, 122, 22);
            AppendQuad(outer, 272, 122, 302, 113, 331, 93, 30);
            AppendQuad(outer, 331, 93, 347, 85, 360, 80, 18);

            var inner = SampleQuad(126, RefH, 243, RefH, RefW, RefH, 24);

            var poly = new List<Pt>(outer);
            poly.Add(new Pt(RefW, RefH));

            var style = new CurvilinearWaveParams
            {
                StripeCycles = 7.4,
                DeepCol = new Rgb(6, 16, 42),
                MidCol = new Rgb(18, 48, 92),
                LightCol = new Rgb(56, 102, 142),
                VeinCol = new Rgb(118, 160, 188),
                CrestGlow = new Rgb(84, 130, 162),
                CrestGlowDepth = 8.0,
                OutlineThickness = 1.15,
                RibSharpness = 0.84,
                AddSprayDots = false
            };

            var mask = FillCurvilinearWave(c, poly, inner, outer, style);

            DrawClippedWaterRibbon(c, mask, 155, 144, 223, 129, 288, 121, 2.0, new Rgb(108, 150, 180));
            DrawClippedWaterRibbon(c, mask, 196, 144, 266, 130, 356, 97, 1.8, new Rgb(7, 19, 46));
            DrawClippedWaterRibbon(c, mask, 245, 144, 308, 126, 359, 108, 2.0, new Rgb(102, 144, 174));

            var foam = new WoodblockFoamCompositor(c);
            foam.AddWoodblockCrest(foam.Front, outer, 0.24, 0.60, lobeRadius: 2.6, dripLength: 2.1, scallopFreq: 18, seed: 103);
            foam.AddWoodblockCrest(foam.Back, outer, 0.66, 1.00, lobeRadius: 3.7, dripLength: 3.0, scallopFreq: 18, seed: 109);
            foam.AddWoodblockCrest(foam.Front, outer, 0.70, 1.00, lobeRadius: 2.4, dripLength: 1.9, scallopFreq: 20, seed: 115);

            foam.AddHookedTalon(foam.Front, 230, 116, 244, 110, 258, 114, 1.55, 0.13, hookX: -2.2, hookY: 1.8, droplets: 1);
            foam.AddHookedTalon(foam.Front, 245, 113, 260, 111, 271, 118, 1.55, 0.13, hookX: -2.4, hookY: 1.8, droplets: 1);
            foam.AddHookedTalon(foam.Front, 315, 103, 331, 92, 344, 92, 1.65, 0.14, hookX: -2.2, hookY: 1.8, droplets: 1);
            foam.AddHookedTalon(foam.Front, 331, 93, 346, 84, 358, 85, 1.65, 0.14, hookX: -2.2, hookY: 1.8, droplets: 1);
            foam.Composite();
        }

        private static void DrawBowSplash(ArtCanvas c)
        {
            var foam = new WoodblockFoamCompositor(c);
            foam.AddHookedTalon(foam.Front, 146, 99, 136, 91, 129, 94.5, 1.60, 0.13, hookX: 1.9, hookY: 1.8, droplets: 1);
            foam.AddHookedTalon(foam.Front, 143, 102, 132, 97, 126, 103.0, 1.45, 0.12, hookX: 1.7, hookY: 1.6, droplets: 1);
            foam.Composite();
        }

        // Отрисовка традиционной деревянной лодки осиокури-бунэ + команда гребцов + вёсла в воде
        private static void DrawOshiokuriBoat(
            ArtCanvas c,
            double x0, double y0,
            double x1, double y1,
            double x2, double y2,
            double hullHalfH, int rowerCount, bool prowAtEnd,
            double rowerStartT, double rowerEndT, bool drawOars)
        {
            // Приглушённые соломенно-кедровые тона лодок как на оригинальной гравюре
            Rgb ink = new(9, 10, 14);
            Rgb lacquer = new(18, 19, 25);
            Rgb keelDark = new(88, 66, 38);
            Rgb cedarMid = new(156, 128, 76);
            Rgb ochreLight = new(188, 162, 102);
            Rgb gunwale = new(212, 188, 128);
            Rgb oarWood = new(176, 148, 92);
            Rgb happiBlue = new(24, 56, 102);
            Rgb happiDark = new(14, 34, 68);
            Rgb skinTone = new(216, 184, 148);
            Rgb headband = new(242, 236, 220);

            double leanDir = prowAtEnd ? 1.0 : -1.0;

            // 1. Длинные деревянные вёсла (рисуются перед корпусом, уходя в воду по борту)
            if (drawOars)
            {
                for (int i = 0; i < rowerCount; i++)
                {
                    double t = rowerStartT + ((rowerEndT - rowerStartT) * i / Math.Max(1, rowerCount - 1));
                    EvalQuad(x0, y0, x1, y1, x2, y2, t, out double bx, out double by, out double tx, out double ty);

                    double len = Math.Max(1e-5, Math.Sqrt(tx * tx + ty * ty));
                    double ux = tx / len;
                    double uy = ty / len;
                    double nx = uy;
                    double ny = -ux;
                    if (ny > 0) { nx = -nx; ny = -ny; }

                    double profile = Math.Pow(Math.Sin(t * Math.PI), 0.56);
                    double startX = bx + nx * (hullHalfH * profile * 0.35);
                    double startY = by + ny * (hullHalfH * profile * 0.35);
                    double endX = startX - nx * (hullHalfH * 1.65) - ux * (4.2 * leanDir);
                    double endY = startY - ny * (hullHalfH * 1.65) - uy * (4.2 * leanDir);

                    DrawQuadStroke(c, startX, startY, (startX + endX) * 0.5, (startY + endY) * 0.5, endX, endY, 0.32, 0.44, ink);
                    DrawQuadStroke(c, startX, startY, (startX + endX) * 0.5, (startY + endY) * 0.5, endX, endY, 0.17, 0.26, oarWood);
                }
            }

            // 2. Изогнутый кедровый корпус с поясами обшивки, шпангоутами и лакированным носом
            int steps = 120;
            for (int i = 0; i <= steps; i++)
            {
                double t = (double)i / steps;
                EvalQuad(x0, y0, x1, y1, x2, y2, t, out double bx, out double by, out double tx, out double ty);
                double len = Math.Sqrt(tx * tx + ty * ty);
                double nx = ty / Math.Max(1e-5, len);
                double ny = -tx / Math.Max(1e-5, len);
                if (ny > 0) { nx = -nx; ny = -ny; }

                double prowFactor = prowAtEnd ? t : (1.0 - t);
                double profile = Math.Pow(Math.Sin(t * Math.PI), 0.56);
                double prowLift = Math.Pow(prowFactor, 3.2) * hullHalfH * 1.42;
                double halfH = Math.Max(0.50, hullHalfH * profile);

                double cx = bx + nx * prowLift;
                double cy = by + ny * prowLift;

                bool isLacquerTip = prowFactor > 0.87;
                bool isRib = (i % 10 == 0) && t > 0.14 && t < 0.86;

                int slices = 13;
                for (int s = -slices; s <= slices; s++)
                {
                    double v = (double)s / slices;
                    double px = cx - nx * (v * halfH);
                    double py = cy - ny * (v * halfH);

                    Rgb col;
                    if (isLacquerTip)
                        col = Math.Abs(v) > 0.72 ? ink : lacquer;
                    else if (Math.Abs(v) > 0.85)
                        col = ink;
                    else if (v < -0.52)
                        col = gunwale;
                    else if (Math.Abs(v + 0.50) < 0.10 || Math.Abs(v - 0.15) < 0.08)
                        col = ink;
                    else if (v < 0.15)
                        col = ochreLight;
                    else if (v < 0.55)
                        col = cedarMid;
                    else
                        col = keelDark;

                    if (isRib && v < -0.15 && !isLacquerTip)
                        col = Rgb.Lerp(col, ink, 0.52);

                    c.FillEllipseRef(px, py, 0.90, 0.72, Pixel.Opaque(col));
                }
            }

            // 3. Плотная команда гребцов в синих хаппи и белых повязках хатимаки
            for (int i = 0; i < rowerCount; i++)
            {
                double t = rowerStartT + ((rowerEndT - rowerStartT) * i / Math.Max(1, rowerCount - 1));
                EvalQuad(x0, y0, x1, y1, x2, y2, t, out double bx, out double by, out double tx, out double ty);

                double len = Math.Sqrt(tx * tx + ty * ty);
                double ux = tx / Math.Max(1e-5, len);
                double uy = ty / Math.Max(1e-5, len);
                double nx = uy;
                double ny = -ux;
                if (ny > 0) { nx = -nx; ny = -ny; }

                double profile = Math.Pow(Math.Sin(t * Math.PI), 0.56);
                double deckLift = hullHalfH * profile * 0.78;
                double stagger = (i % 2 == 0) ? 0.28 : -0.16;

                double torsoX = bx + nx * (deckLift + 0.65 + stagger);
                double torsoY = by + ny * (deckLift + 0.65 + stagger);
                double headX = torsoX + nx * 1.00 + ux * (0.75 * leanDir);
                double headY = torsoY + ny * 1.00 + uy * (0.75 * leanDir);

                c.FillEllipseRef(torsoX, torsoY, 2.05, 1.65, Pixel.Opaque(ink));
                c.FillEllipseRef(torsoX, torsoY, 1.62, 1.25, Pixel.Opaque(i % 2 == 0 ? happiBlue : happiDark));

                c.FillEllipseRef(headX, headY, 1.32, 1.15, Pixel.Opaque(ink));
                c.FillEllipseRef(headX, headY, 1.00, 0.88, Pixel.Opaque(skinTone));
                c.FillEllipseRef(headX, headY - 0.34, 1.04, 0.38, Pixel.Opaque(headband));
            }
        }

        // Снежные брызги пены в воздухе вокруг арки и Фудзи (фон консоли не затрагивается!)
        private static void DrawSeaSprayArcs(ArtCanvas c)
        {
            Rgb ink = new(7, 14, 28);
            Rgb brightFoam = new(244, 238, 222);
            Rgb mistFoam = new(192, 206, 214);
            Rgb paleSpray = new(118, 156, 184);

            EmitDirectionalSpray(c, 174, 16, 224, 31, 252, 70, count: 115, spread: 15.0, seed: 101, ink, brightFoam, mistFoam, paleSpray);
            EmitDirectionalSpray(c, 114, 5, 171, 4, 221, 21, count: 60, spread: 8.8, seed: 217, ink, brightFoam, mistFoam, paleSpray);
            EmitDirectionalSpray(c, 151, 44, 183, 57, 208, 80, count: 55, spread: 10.8, seed: 331, ink, brightFoam, mistFoam, paleSpray);
            EmitDirectionalSpray(c, 348, 42, 321, 52, 297, 70, count: 40, spread: 8.8, seed: 449, ink, brightFoam, mistFoam, paleSpray);
        }

        private static void EmitDirectionalSpray(
            ArtCanvas c,
            double x0, double y0, double x1, double y1, double x2, double y2,
            int count, double spread, int seed,
            Rgb ink, Rgb brightFoam, Rgb mistFoam, Rgb paleSpray)
        {
            for (int i = 0; i < count; i++)
            {
                double t = Hash2(i, seed);
                EvalQuad(x0, y0, x1, y1, x2, y2, t, out double bx, out double by, out _, out _);

                double cone = 0.40 + 0.70 * t;
                double jx = (Hash2(i + 17, seed + 3) - 0.5) * 2.0 * spread * cone;
                double jy = (Hash2(i + 41, seed + 9) - 0.5) * 2.0 * spread * 0.68 * cone;
                double rx = bx + jx;
                double ry = by + jy;

                if (rx < 1 || rx > RefW - 1 || ry < 1 || ry > RefH - 1) continue;

                double sizePick = Hash2(i + 73, seed + 19);
                double rad = (0.32 + Math.Pow(sizePick, 2.7) * 0.80) * (1.05 - 0.25 * t);

                Rgb col = sizePick > 0.60 ? brightFoam : (sizePick > 0.28 ? mistFoam : paleSpray);
                if (rad > 0.52)
                    c.FillCircleRef(rx, ry, rad + 0.20, Pixel.Opaque(ink));
                c.FillCircleRef(rx, ry, rad, Pixel.Opaque(col));
            }
        }

        // =========================================================================
        // 5. КСИЛОГРАФИЧЕСКИЙ КОМПОЗИТОР ПЕНЫ (ГРЕБНИ С ВЫЕМКАМИ + ОСТРЫЕ КОГТИ)
        // =========================================================================

        private sealed class FoamScalarField
        {
            public readonly float[] Density;
            public readonly float[] ShadeBias;

            public FoamScalarField(int size)
            {
                Density = new float[size];
                ShadeBias = new float[size];
            }
        }

        private sealed class WoodblockFoamCompositor
        {
            private readonly ArtCanvas _canvas;
            private readonly int _w;
            private readonly int _h;

            public readonly FoamScalarField Back;
            public readonly FoamScalarField Front;

            public WoodblockFoamCompositor(ArtCanvas canvas)
            {
                _canvas = canvas;
                _w = canvas.Width;
                _h = canvas.Height;
                Back = new FoamScalarField(_w * _h);
                Front = new FoamScalarField(_w * _h);
            }

            // Гребень пены в стиле укиё-э: направленные доли + стекающие языки + вырезанные выемки между ними
            public void AddWoodblockCrest(
                FoamScalarField field, List<Pt> curve,
                double tStart, double tEnd, double lobeRadius, double dripLength, double scallopFreq, int seed)
            {
                if (curve.Count < 2) return;

                int i0 = Math.Clamp((int)(tStart * (curve.Count - 1)), 0, curve.Count - 1);
                int i1 = Math.Clamp((int)(tEnd * (curve.Count - 1)), 0, curve.Count - 1);
                int span = Math.Max(1, i1 - i0);
                int samples = Math.Max(span * 3, 95);

                for (int s = 0; s <= samples; s++)
                {
                    double u = (double)s / samples;
                    double fIdx = i0 + u * span;
                    int idxA = Math.Clamp((int)fIdx, 0, curve.Count - 1);
                    int idxB = Math.Clamp(idxA + 1, 0, curve.Count - 1);
                    double frac = fIdx - idxA;

                    double px = curve[idxA].X + (curve[idxB].X - curve[idxA].X) * frac;
                    double py = curve[idxA].Y + (curve[idxB].Y - curve[idxA].Y) * frac;

                    double tx = curve[idxB].X - curve[idxA].X;
                    double ty = curve[idxB].Y - curve[idxA].Y;
                    double tLen = Math.Max(1e-4, Math.Sqrt(tx * tx + ty * ty));
                    double nx = -ty / tLen;
                    double ny = tx / tLen;
                    if (ny < 0) { nx = -nx; ny = -ny; }

                    double env = Math.Pow(Math.Sin(u * Math.PI), 0.42);
                    double wave1 = Math.Abs(Math.Sin(u * scallopFreq + seed * 0.41));
                    double wave2 = 0.5 + 0.5 * Math.Cos(u * scallopFreq * 2.1 + seed * 0.73);
                    double lobeScale = env * (0.58 + 0.42 * wave1 + 0.16 * wave2);

                    double rx = Math.Max(0.45, lobeRadius * lobeScale);
                    double ry = Math.Max(0.45, (lobeRadius * 0.78 + dripLength * 0.45 * wave1) * env);

                    double cx = px + nx * (ry * 0.48);
                    double cy = py + ny * (ry * 0.48);
                    StampBlob(field, cx, cy, rx, ry, strength: 1.06f);

                    // Вырезаем острые тёмные выемки между соседними гребешками пены
                    if (wave1 < 0.16 && u > 0.06 && u < 0.94 && lobeRadius >= 2.2)
                    {
                        double notchX = px + nx * (ry * 1.15);
                        double notchY = py + ny * (ry * 1.15);
                        CarveEye(field, notchX, notchY, lobeRadius * 0.34, lobeRadius * 0.46, strength: 0.75f);
                    }
                }
            }

            public void AddHookedTalon(
                FoamScalarField field,
                double x0, double y0, double x1, double y1, double x2, double y2,
                double rStart, double rEnd, double hookX, double hookY, int droplets)
            {
                double dx1 = x1 - x0, dy1 = y1 - y0;
                double dx2 = x2 - x1, dy2 = y2 - y1;
                double approxLen = Math.Sqrt(dx1 * dx1 + dy1 * dy1) + Math.Sqrt(dx2 * dx2 + dy2 * dy2);
                int steps = Math.Clamp((int)(approxLen * 2.4), 32, 105);

                double lastX = x2, lastY = y2, prevX = x1, prevY = y1;

                for (int i = 0; i <= steps; i++)
                {
                    double t = (double)i / steps;
                    EvalQuad(x0, y0, x1, y1, x2, y2, t, out double rx, out double ry, out double tx, out double ty);

                    if (t > 0.56)
                    {
                        double ht = (t - 0.56) / 0.44;
                        double h2 = ht * ht;
                        rx += hookX * h2;
                        ry += hookY * h2;
                    }

                    // Плавное сужение к бритвенно-острому кончику когтя
                    double taper = Math.Pow(1.0 - t, 1.55);
                    double serr = 1.0 + 0.12 * Math.Sin(t * 16.0) * (1.0 - t);
                    double r = (rStart * taper + rEnd * t) * serr;

                    double tLen = Math.Max(1e-4, Math.Sqrt(tx * tx + ty * ty));
                    double nx = ty / tLen;
                    double ny = -tx / tLen;
                    double tooth = Math.Max(0.0, Math.Sin(t * 18.0)) * r * 0.20;

                    double fx = rx + nx * tooth;
                    double fy = ry + ny * tooth;

                    if (i == steps - 1) { prevX = fx; prevY = fy; }
                    if (i == steps) { lastX = fx; lastY = fy; }

                    StampBlob(field, fx, fy, r, r, (float)(1.04 - 0.08 * t));
                }

                double tipDx = lastX - prevX;
                double tipDy = lastY - prevY;
                double tipLen = Math.Max(1e-4, Math.Sqrt(tipDx * tipDx + tipDy * tipDy));
                double ux = tipDx / tipLen;
                double uy = tipDy / tipLen;

                for (int d = 1; d <= droplets; d++)
                {
                    double dist = d * 1.95;
                    double dropR = Math.Max(0.32, 0.58 - d * 0.12);
                    StampBlob(field, lastX + ux * dist, lastY + uy * dist + d * 0.25, dropR, dropR, 0.94f);
                }
            }

            public void CarveEye(FoamScalarField field, double rx, double ry, double radXRef, double radYRef, float strength = 0.95f)
            {
                double cx = rx * _canvas.ScaleX;
                double cy = ry * _canvas.ScaleY;
                double radX = Math.Max(0.75, (radXRef / _canvas.CircleScaleX) * _canvas.ScaleX);
                double radY = Math.Max(0.75, radYRef * _canvas.ScaleY);

                int x0 = Math.Max(0, (int)Math.Floor(cx - radX * 1.38));
                int x1 = Math.Min(_w - 1, (int)Math.Ceiling(cx + radX * 1.38));
                int y0 = Math.Max(0, (int)Math.Floor(cy - radY * 1.38));
                int y1 = Math.Min(_h - 1, (int)Math.Ceiling(cy + radY * 1.38));

                double invRx2 = 1.0 / (radX * radX);
                double invRy2 = 1.0 / (radY * radY);
                float[] density = field.Density;
                float[] lut = ExpLut175;

                for (int y = y0; y <= y1; y++)
                {
                    double dy = (y + 0.5) - cy;
                    double dy2 = dy * dy * invRy2;
                    if (dy2 > 1.9) continue;

                    int rowOff = y * _w;
                    for (int x = x0; x <= x1; x++)
                    {
                        double dx = (x + 0.5) - cx;
                        double d2 = dx * dx * invRx2 + dy2;
                        if (d2 < 1.9)
                        {
                            float sub = strength * lut[(int)(d2 * ExpLutScale)];
                            int idx = rowOff + x;
                            float cur = density[idx];
                            density[idx] = cur > sub ? cur - sub : 0f;
                        }
                    }
                }
            }

            private void StampBlob(
                FoamScalarField field, double rx, double ry, double radXRef, double radYRef, float strength)
            {
                double cx = rx * _canvas.ScaleX;
                double cy = ry * _canvas.ScaleY;
                double radX = Math.Max(0.55, (radXRef / _canvas.CircleScaleX) * _canvas.ScaleX);
                double radY = Math.Max(0.55, radYRef * _canvas.ScaleY);

                int x0 = Math.Max(0, (int)Math.Floor(cx - radX * 1.45));
                int x1 = Math.Min(_w - 1, (int)Math.Ceiling(cx + radX * 1.45));
                int y0 = Math.Max(0, (int)Math.Floor(cy - radY * 1.45));
                int y1 = Math.Min(_h - 1, (int)Math.Ceiling(cy + radY * 1.45));

                double invRx2 = 1.0 / (radX * radX);
                double invRy2 = 1.0 / (radY * radY);
                float[] density = field.Density;
                float[] shadeBias = field.ShadeBias;
                float[] lut = ExpLut165;

                for (int y = y0; y <= y1; y++)
                {
                    double dy = (y + 0.5) - cy;
                    double normY = dy / radY;
                    double dy2 = normY * normY;
                    if (dy2 > 2.1) continue;

                    float biasVal = (float)(-normY * 0.74);
                    int rowOff = y * _w;
                    for (int x = x0; x <= x1; x++)
                    {
                        double dx = (x + 0.5) - cx;
                        double d2 = dx * dx * invRx2 + dy2;
                        if (d2 < 2.1)
                        {
                            float val = strength * lut[(int)(d2 * ExpLutScale)];
                            int idx = rowOff + x;
                            float cur = density[idx];

                            float next = val > cur
                                ? val + cur * 0.10f
                                : cur + val * 0.10f;
                            if (next > 1.25f) next = 1.25f;

                            if (val >= cur * 0.80f)
                                shadeBias[idx] = biasVal;

                            density[idx] = next;
                        }
                    }
                }
            }

            public void Composite()
            {
                // Приглушённая сизо-голубая тень пены и тёплый оттенок старинной бумаги васи как на оригинале
                CompositeLayer(
                    Back,
                    inkCol: new Rgb(6, 13, 26),
                    shadowCol: new Rgb(106, 142, 168),
                    midCol: new Rgb(138, 168, 188),
                    litCol: new Rgb(174, 194, 204),
                    curlIntensity: 0.65);

                CompositeLayer(
                    Front,
                    inkCol: new Rgb(6, 13, 26),
                    shadowCol: new Rgb(148, 176, 194),
                    midCol: new Rgb(224, 216, 198),
                    litCol: new Rgb(244, 238, 222),
                    curlIntensity: 0.82);
            }

            private void CompositeLayer(
                FoamScalarField field, Rgb inkCol, Rgb shadowCol, Rgb midCol, Rgb litCol, double curlIntensity)
            {
                Rgb curlLine = new(20, 44, 78);
                double invSx = _canvas.InvScaleX;
                double invSy = _canvas.InvScaleY;
                float[] density = field.Density;
                float[] shadeBias = field.ShadeBias;
                Pixel[] pixels = _canvas.Pixels;
                int w = _w;

                Parallel.For(0, _h, y =>
                {
                    int rowOff = y * w;
                    double ry = (y + 0.5) * invSy;

                    for (int x = 0; x < w; x++)
                    {
                        int idx = rowOff + x;
                        float d = density[idx];
                        if (d < 0.27f) continue;

                        double rx = (x + 0.5) * invSx;
                        double edgeRipple = (ValueNoise(rx * 0.78, ry * 0.78) - 0.5) * 0.032;
                        float effD = d + (float)edgeRipple;
                        if (effD < 0.32f) continue;

                        // Внешний антиалиасинг туши
                        if (effD < 0.355f)
                        {
                            double alpha = (effD - 0.32) / 0.035;
                            _canvas.BlendPixel(idx, inkCol, alpha);
                            continue;
                        }

                        // Тонкий, чёткий ксилографический контур тушью *суми*
                        if (effD < 0.415f)
                        {
                            double tEdge = (effD - 0.355) / 0.060;
                            pixels[idx] = Pixel.Opaque(Rgb.Lerp(inkCol, shadowCol, tEdge * 0.25));
                            continue;
                        }

                        // Двухтоновая гравюрная светотень (сизо-голубая подложка vs тёплая бумага васи)
                        float bias = shadeBias[idx];
                        double lightFactor = Clamp01((effD - 0.415) / 0.44 + bias * 0.34);

                        Rgb col;
                        if (lightFactor < 0.42)
                            col = Rgb.Lerp(shadowCol, midCol, SmoothStep(0.05, 0.42, lightFactor) * 0.62);
                        else
                            col = Rgb.Lerp(midCol, litCol, SmoothStep(0.42, 0.80, lightFactor));

                        // Внутренние завитки туши в толще пены
                        if (curlIntensity > 0.05 && effD > 0.66f)
                        {
                            double swirl = Math.Sin(rx * 0.48 + ry * 0.32 + Fbm(rx * 0.16, ry * 0.16) * 4.5);
                            double lineDist = Math.Abs(swirl);
                            if (lineDist < 0.072)
                            {
                                double lineAlpha = (1.0 - lineDist / 0.072) * 0.52 * curlIntensity;
                                col = Rgb.Lerp(col, curlLine, lineAlpha);
                            }
                        }

                        pixels[idx] = Pixel.Opaque(col);
                    }
                });
            }
        }

        // =========================================================================
        // 6. КРИВОЛИНЕЙНЫЙ ДВИЖОК СКУЛЬПТУРНЫХ ВОЛН (ПОЛОСЫ *СИО-СУДЗИ* + БРЫЗГИ)
        // =========================================================================

        private struct CurvilinearWaveParams
        {
            public double StripeCycles;
            public Rgb DeepCol, MidCol, LightCol, VeinCol, CrestGlow;
            public double CrestGlowDepth;
            public double OutlineThickness;
            public double RibSharpness;
            public bool AddSprayDots;
        }

        private readonly struct PolylineSegment
        {
            public readonly double Ax, Ay, Vx, Vy, InvLen2, MinX, MaxX, MinY, MaxY;

            public PolylineSegment(double ax, double ay, double bx, double by)
            {
                Ax = ax;
                Ay = ay;
                Vx = bx - ax;
                Vy = by - ay;
                double len2 = Vx * Vx + Vy * Vy;
                InvLen2 = len2 > 1e-9 ? 1.0 / len2 : 0.0;
                if (ax < bx) { MinX = ax; MaxX = bx; } else { MinX = bx; MaxX = ax; }
                if (ay < by) { MinY = ay; MaxY = by; } else { MinY = by; MaxY = ay; }
            }
        }

        private static PolylineSegment[] BuildSegments(List<Pt> curve)
        {
            int count = Math.Max(0, curve.Count - 1);
            var segs = new PolylineSegment[count];
            for (int i = 0; i < count; i++)
                segs[i] = new PolylineSegment(curve[i].X, curve[i].Y, curve[i + 1].X, curve[i + 1].Y);
            return segs;
        }

        private static bool[] FillCurvilinearWave(
            ArtCanvas c, List<Pt> poly, List<Pt> innerCurve, List<Pt> outerCurve, CurvilinearWaveParams p)
        {
            Rgb sumiInk = new(6, 12, 24);
            Rgb sprayDot = new(242, 236, 222);
            Rgb sprayMid = new(136, 170, 194);
            bool[] mask = new bool[c.Width * c.Height];

            PolylineSegment[] innerSegs = BuildSegments(innerCurve);
            PolylineSegment[] outerSegs = BuildSegments(outerCurve);

            c.FillPolygonWithMask(poly, mask, (rx, ry) =>
            {
                double dInner = DistToPolylineFast(rx, ry, innerSegs);
                double dOuter = DistToPolylineFast(rx, ry, outerSegs);

                // Криволинейная координата потока v ∈ [0..1] от основания волны до её гребня
                double v = dInner / Math.Max(1e-4, dInner + dOuter);

                double gentleWarp = (Fbm(rx * 0.022, ry * 0.022) - 0.5) * 0.065;
                double flowPhase = (v + gentleWarp) * p.StripeCycles * Math.PI * 2.0;

                double rawSin = Math.Sin(flowPhase);
                double shapedRib = Math.Sign(rawSin) * Math.Pow(Math.Abs(rawSin), 1.0 - p.RibSharpness * 0.56);
                double bandFine = Math.Sin(flowPhase * 2.0 + 0.95);

                double topGlow = SmoothStep(p.CrestGlowDepth, 0.0, dOuter);
                double verticalGrad = SmoothStep(RefH, 10.0, ry);

                Rgb col = Rgb.Lerp(p.DeepCol, p.MidCol, 0.18 + 0.42 * verticalGrad);
                col = Rgb.Lerp(col, p.CrestGlow, topGlow * 0.56);

                if (shapedRib > 0.14)
                    col = Rgb.Lerp(col, p.LightCol, SmoothStep(0.14, 0.86, shapedRib) * 0.86);
                else if (shapedRib < -0.14)
                    col = Rgb.Lerp(col, p.DeepCol, SmoothStep(-0.14, -0.86, shapedRib) * 0.90);

                if (bandFine > 0.72)
                    col = Rgb.Lerp(col, p.VeinCol, SmoothStep(0.72, 0.98, bandFine) * 0.76);

                // Тонкие гравированные бороздки туши между полосами воды
                double inkGroove = Math.Abs(Math.Sin(flowPhase * 0.5 + 0.35));
                if (inkGroove < 0.068 && dOuter > 2.0)
                    col = Rgb.Lerp(sumiInk, col, inkGroove / 0.068);

                // Мелкие белые брызги вдоль тёмных желобов берлинской лазури (фирменная деталь Хокусая)
                if (p.AddSprayDots && shapedRib < -0.22 && dOuter > 5.0)
                {
                    int cellX = FastFloor(rx * 0.56);
                    int cellY = FastFloor(ry * 0.56);
                    double pick = Hash2(cellX, cellY);
                    if (pick > 0.85)
                    {
                        double dotCx = (cellX + 0.25 + Hash2(cellX + 19, cellY + 7) * 0.50) / 0.56;
                        double dotCy = (cellY + 0.25 + Hash2(cellX + 31, cellY + 13) * 0.50) / 0.56;
                        double d2 = (rx - dotCx) * (rx - dotCx) + (ry - dotCy) * (ry - dotCy);
                        double maxR = 0.25 + (pick - 0.85) * 2.1;
                        if (d2 < maxR * maxR)
                        {
                            double dotAlpha = 1.0 - Math.Sqrt(d2) / maxR;
                            Rgb dotCol = pick > 0.91 ? sprayDot : sprayMid;
                            col = Rgb.Lerp(col, dotCol, SmoothStep(0.0, 0.65, dotAlpha));
                        }
                    }
                }

                double grain = (ValueNoise(rx * 0.12, ry * 0.45) - 0.5) * 4.5;
                col = col.AdjustBrightness(grain);

                // Истинный перпендикулярный контур тушью *суми* вдоль гребня
                if (dOuter < p.OutlineThickness)
                    col = Rgb.Lerp(sumiInk, col, dOuter / p.OutlineThickness);

                return Pixel.Opaque(col);
            });

            return mask;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static double DistToPolylineFast(double px, double py, PolylineSegment[] segs)
        {
            double bestD2 = double.MaxValue;
            for (int i = 0; i < segs.Length; i++)
            {
                ref readonly PolylineSegment s = ref segs[i];

                // Быстрое отсечение по ограничивающему прямоугольнику сегмента (математически точное)
                double dxBox = px < s.MinX ? s.MinX - px : (px > s.MaxX ? px - s.MaxX : 0.0);
                double dyBox = py < s.MinY ? s.MinY - py : (py > s.MaxY ? py - s.MaxY : 0.0);
                if (dxBox * dxBox + dyBox * dyBox >= bestD2)
                    continue;

                double wx = px - s.Ax;
                double wy = py - s.Ay;
                double t = Clamp01((wx * s.Vx + wy * s.Vy) * s.InvLen2);

                double dx = px - (s.Ax + t * s.Vx);
                double dy = py - (s.Ay + t * s.Vy);
                double d2 = dx * dx + dy * dy;
                if (d2 < bestD2) bestD2 = d2;
            }
            return Math.Sqrt(bestD2);
        }

        private static void DrawClippedWaterRibbon(
            ArtCanvas c, bool[] mask,
            double x0, double y0, double x1, double y1, double x2, double y2,
            double radiusRef, Rgb color)
        {
            int steps = 80;
            for (int i = 0; i <= steps; i++)
            {
                double t = (double)i / steps;
                EvalQuad(x0, y0, x1, y1, x2, y2, t, out double rx, out double ry, out _, out _);
                double taper = Math.Sin(t * Math.PI);
                double r = radiusRef * (0.28 + 0.72 * taper);
                c.BlendCircleRefMasked(mask, rx, ry, r, color, 0.58);
            }
        }

        private static void DrawQuadStroke(
            ArtCanvas c,
            double x0, double y0, double x1, double y1, double x2, double y2,
            double rStart, double rEnd, Rgb color)
        {
            double dx1 = x1 - x0, dy1 = y1 - y0;
            double dx2 = x2 - x1, dy2 = y2 - y1;
            double approxLen = Math.Sqrt(dx1 * dx1 + dy1 * dy1) + Math.Sqrt(dx2 * dx2 + dy2 * dy2);
            int steps = Math.Clamp((int)(approxLen * 1.5), 18, 95);

            Pixel px = Pixel.Opaque(color);
            for (int i = 0; i <= steps; i++)
            {
                double t = (double)i / steps;
                EvalQuad(x0, y0, x1, y1, x2, y2, t, out double rx, out double ry, out _, out _);
                double rad = rStart + (rEnd - rStart) * t;
                c.FillCircleRef(rx, ry, rad, px);
            }
        }

        // =========================================================================
        // 7. ХОЛСТ РАСТЕРИЗАЦИИ С СУБПИКСЕЛЬНЫМ СГЛАЖИВАНИЕМ И ГЕОМЕТРИЕЙ БЕЗЬЕ
        // =========================================================================

        private sealed class ArtCanvas
        {
            public readonly int Width;
            public readonly int Height;
            public readonly Pixel[] Pixels;
            public readonly double ScaleX;
            public readonly double ScaleY;
            public readonly double InvScaleX;
            public readonly double InvScaleY;
            public readonly double CircleScaleX;

            public ArtCanvas(int width, int height, double physicalAspect)
            {
                Width = width;
                Height = height;
                Pixels = new Pixel[width * height];
                ScaleX = width / RefW;
                ScaleY = height / RefH;
                InvScaleX = RefW / width;
                InvScaleY = RefH / height;

                CircleScaleX = Math.Clamp(physicalAspect / TargetPrintAspect, 0.65, 1.55);
            }

            public void FillPolygon(List<Pt> polyRef, Func<double, double, Pixel> shader)
            {
                FillPolygonInternal(polyRef, null, shader);
            }

            public void FillPolygonWithMask(List<Pt> polyRef, bool[] mask, Func<double, double, Pixel> shader)
            {
                FillPolygonInternal(polyRef, mask, shader);
            }

            private void FillPolygonInternal(List<Pt> polyRef, bool[]? mask, Func<double, double, Pixel> shader)
            {
                int n = polyRef.Count;
                if (n < 3) return;

                double[] px = new double[n];
                double[] py = new double[n];
                double minY = double.MaxValue, maxY = double.MinValue;

                for (int i = 0; i < n; i++)
                {
                    px[i] = polyRef[i].X * ScaleX;
                    py[i] = polyRef[i].Y * ScaleY;
                    if (py[i] < minY) minY = py[i];
                    if (py[i] > maxY) maxY = py[i];
                }

                int yStart = Math.Max(0, (int)Math.Floor(minY));
                int yEnd = Math.Min(Height - 1, (int)Math.Ceiling(maxY));
                if (yStart > yEnd) return;

                int width = Width;
                double invScaleX = InvScaleX;
                double invScaleY = InvScaleY;
                Pixel[] pixels = Pixels;

                Parallel.For(yStart, yEnd + 1, y =>
                {
                    double[] nodes = t_scanNodes ??= new double[32];
                    if (nodes.Length < n)
                        t_scanNodes = nodes = new double[n];

                    double scanY = y + 0.5;
                    int nodeCount = 0;

                    int j = n - 1;
                    for (int i = 0; i < n; i++)
                    {
                        double yi = py[i], yj = py[j];
                        if ((yi < scanY && yj >= scanY) || (yj < scanY && yi >= scanY))
                        {
                            nodes[nodeCount++] = px[i] + (scanY - yi) / (yj - yi) * (px[j] - px[i]);
                        }
                        j = i;
                    }

                    if (nodeCount < 2) return;

                    // Сортировка вставками (обычно 2..4 пересечения на сканлайн)
                    for (int a = 1; a < nodeCount; a++)
                    {
                        double key = nodes[a];
                        int b = a - 1;
                        while (b >= 0 && nodes[b] > key)
                        {
                            nodes[b + 1] = nodes[b];
                            b--;
                        }
                        nodes[b + 1] = key;
                    }

                    double ry = scanY * invScaleY;
                    int rowOff = y * width;

                    for (int k = 0; k + 1 < nodeCount; k += 2)
                    {
                        int xStart = Math.Max(0, (int)Math.Floor(nodes[k]));
                        int xEnd = Math.Min(width - 1, (int)Math.Ceiling(nodes[k + 1]));

                        for (int x = xStart; x <= xEnd; x++)
                        {
                            double rx = (x + 0.5) * invScaleX;
                            pixels[rowOff + x] = shader(rx, ry);
                            if (mask != null) mask[rowOff + x] = true;
                        }
                    }
                });
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public void BlendPixel(int idx, Rgb col, double alpha)
            {
                alpha = Clamp01(alpha);
                if (alpha <= 0.0) return;
                Pixel dst = Pixels[idx];
                if (dst.A == 0)
                {
                    Pixels[idx] = new Pixel(col.R, col.G, col.B, (byte)ClampByte((int)(alpha * 255.0)));
                }
                else
                {
                    Rgb blended = Rgb.Lerp(new Rgb(dst.R, dst.G, dst.B), col, alpha);
                    Pixels[idx] = Pixel.Opaque(blended);
                }
            }

            public void FillCircleRef(double rx, double ry, double radRef, Pixel col)
            {
                FillEllipseRef(rx, ry, radRef / CircleScaleX, radRef, col);
            }

            public void FillEllipseRef(double rx, double ry, double radXRef, double radYRef, Pixel col)
            {
                double cx = rx * ScaleX;
                double cy = ry * ScaleY;
                double radX = Math.Max(0.45, radXRef * ScaleX);
                double radY = Math.Max(0.45, radYRef * ScaleY);

                double outerX = radX + 0.75;
                double outerY = radY + 0.75;

                int x0 = Math.Max(0, (int)Math.Floor(cx - outerX));
                int x1 = Math.Min(Width - 1, (int)Math.Ceiling(cx + outerX));
                int y0 = Math.Max(0, (int)Math.Floor(cy - outerY));
                int y1 = Math.Min(Height - 1, (int)Math.Ceiling(cy + outerY));

                double invRx = 1.0 / radX;
                double invRy = 1.0 / radY;
                double feather = 0.75 / Math.Min(radX, radY);
                Rgb srcRgb = new(col.R, col.G, col.B);

                for (int y = y0; y <= y1; y++)
                {
                    double dy = ((y + 0.5) - cy) * invRy;
                    double dy2 = dy * dy;
                    if (dy2 > (1.0 + feather) * (1.0 + feather)) continue;

                    int rowOff = y * Width;
                    for (int x = x0; x <= x1; x++)
                    {
                        double dx = ((x + 0.5) - cx) * invRx;
                        double d = Math.Sqrt(dx * dx + dy2);
                        if (d <= 1.0)
                        {
                            Pixels[rowOff + x] = col;
                        }
                        else if (d < 1.0 + feather)
                        {
                            double a = 1.0 - (d - 1.0) / feather;
                            BlendPixel(rowOff + x, srcRgb, a);
                        }
                    }
                }
            }

            public void BlendCircleRefMasked(bool[] mask, double rx, double ry, double radRef, Rgb col, double alpha)
            {
                double cx = rx * ScaleX;
                double cy = ry * ScaleY;
                double radX = Math.Max(0.5, (radRef / CircleScaleX) * ScaleX);
                double radY = Math.Max(0.5, radRef * ScaleY);

                int x0 = Math.Max(0, (int)Math.Floor(cx - radX));
                int x1 = Math.Min(Width - 1, (int)Math.Ceiling(cx + radX));
                int y0 = Math.Max(0, (int)Math.Floor(cy - radY));
                int y1 = Math.Min(Height - 1, (int)Math.Ceiling(cy + radY));

                double invRx2 = 1.0 / (radX * radX);
                double invRy2 = 1.0 / (radY * radY);

                for (int y = y0; y <= y1; y++)
                {
                    double dy = (y + 0.5) - cy;
                    double dy2 = dy * dy * invRy2;
                    if (dy2 > 1.0) continue;

                    int rowOff = y * Width;
                    for (int x = x0; x <= x1; x++)
                    {
                        int idx = rowOff + x;
                        if (!mask[idx]) continue;

                        double dx = (x + 0.5) - cx;
                        double d2 = dx * dx * invRx2 + dy2;
                        if (d2 <= 1.0)
                        {
                            double w = alpha * (1.0 - d2 * 0.75);
                            Pixel dst = Pixels[idx];
                            Pixels[idx] = Pixel.Opaque(Rgb.Lerp(new Rgb(dst.R, dst.G, dst.B), col, w));
                        }
                    }
                }
            }
        }

        private readonly struct Pt
        {
            public readonly double X, Y;
            public Pt(double x, double y) { X = x; Y = y; }
        }

        private readonly struct Pixel
        {
            public readonly byte R, G, B, A;
            public Pixel(byte r, byte g, byte b, byte a) { R = r; G = g; B = b; A = a; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static Pixel Opaque(Rgb c) => new(c.R, c.G, c.B, 255);
        }

        private readonly struct SubPixel
        {
            public readonly bool Covered;
            public readonly Rgb Color;
            public SubPixel(bool covered, Rgb color) { Covered = covered; Color = color; }
        }

        private readonly struct Rgb
        {
            public readonly byte R, G, B;
            public Rgb(byte r, byte g, byte b) { R = r; G = g; B = b; }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public int Pack() => (R << 16) | (G << 8) | B;

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public static Rgb Lerp(Rgb a, Rgb b, double t)
            {
                t = Clamp01(t);
                return new Rgb(
                    (byte)(a.R + (b.R - a.R) * t),
                    (byte)(a.G + (b.G - a.G) * t),
                    (byte)(a.B + (b.B - a.B) * t)
                );
            }

            [MethodImpl(MethodImplOptions.AggressiveInlining)]
            public Rgb AdjustBrightness(double delta) => new(
                (byte)ClampByte((int)(R + delta)),
                (byte)ClampByte((int)(G + delta)),
                (byte)ClampByte((int)(B + delta))
            );
        }

        // =========================================================================
        // 8. ВСПОМОГАТЕЛЬНЫЕ ФУНКЦИИ, ШУМ И 240-ЦВЕТНАЯ SIXEL-ПАЛИТРА + O(1) LUT
        // =========================================================================

        private static float[] BuildExpLut(double factor)
        {
            var lut = new float[ExpLutSize];
            for (int i = 0; i < ExpLutSize; i++)
            {
                double d2 = i / ExpLutScale;
                lut[i] = (float)Math.Exp(-d2 * factor);
            }
            return lut;
        }

        private static List<Pt> SampleQuad(double x0, double y0, double x1, double y1, double x2, double y2, int steps)
        {
            var list = new List<Pt>(steps + 1);
            AppendQuad(list, x0, y0, x1, y1, x2, y2, steps);
            return list;
        }

        private static void AppendQuad(List<Pt> dst, double x0, double y0, double x1, double y1, double x2, double y2, int steps)
        {
            int start = dst.Count > 0 ? 1 : 0;
            for (int i = start; i <= steps; i++)
            {
                double t = (double)i / steps;
                double u = 1.0 - t;
                dst.Add(new Pt(
                    u * u * x0 + 2.0 * u * t * x1 + t * t * x2,
                    u * u * y0 + 2.0 * u * t * y1 + t * t * y2));
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static void EvalQuad(
            double x0, double y0, double x1, double y1, double x2, double y2, double t,
            out double x, out double y, out double tx, out double ty)
        {
            double u = 1.0 - t;
            x = u * u * x0 + 2.0 * u * t * x1 + t * t * x2;
            y = u * u * y0 + 2.0 * u * t * y1 + t * t * y2;
            tx = 2.0 * u * (x1 - x0) + 2.0 * t * (x2 - x1);
            ty = 2.0 * u * (y1 - y0) + 2.0 * t * (y2 - y1);
        }

        private static Rgb[] BuildSixelPalette240()
        {
            var list = new List<Rgb>(241)
            {
                new(0, 0, 0) // 0 = полная прозрачность (фон консоли остаётся нетронутым)
            };

            // 1. Глубокая берлинская лазурь *бэро-ай* и приглушённый серо-лазурный (96 оттенков)
            AddRamp(list, new Rgb(5, 11, 22), new Rgb(6, 17, 46), 24);
            AddRamp(list, new Rgb(6, 17, 46), new Rgb(18, 50, 98), 24);
            AddRamp(list, new Rgb(18, 50, 98), new Rgb(56, 104, 146), 24);
            AddRamp(list, new Rgb(56, 104, 146), new Rgb(126, 168, 196), 24);

            // 2. Сизо-голубые тени пены и тёплая необработанная бумага васи (64 оттенка)
            AddRamp(list, new Rgb(106, 142, 168), new Rgb(148, 176, 194), 24);
            AddRamp(list, new Rgb(148, 176, 194), new Rgb(224, 216, 198), 24);
            AddRamp(list, new Rgb(224, 216, 198), new Rgb(244, 238, 222), 16);

            // 3. Полутона антиалиасинга тушь <-> пена и тушь <-> индиго (24 оттенка)
            AddRamp(list, new Rgb(6, 13, 26), new Rgb(106, 142, 168), 16);
            AddRamp(list, new Rgb(6, 13, 26), new Rgb(216, 214, 204), 8);

            // 4. Соломенно-кедровое дерево лодок, тёмный лак, одежда и лица гребцов (55 оттенков)
            AddRamp(list, new Rgb(9, 10, 14), new Rgb(88, 66, 38), 16);
            AddRamp(list, new Rgb(88, 66, 38), new Rgb(156, 128, 76), 16);
            AddRamp(list, new Rgb(156, 128, 76), new Rgb(212, 188, 128), 15);
            AddRamp(list, new Rgb(14, 34, 68), new Rgb(26, 60, 108), 4);
            AddRamp(list, new Rgb(188, 156, 124), new Rgb(222, 190, 154), 4);

            return list.ToArray();
        }

        private static byte[] BuildSixelLut32(Rgb[] palette)
        {
            byte[] lut = new byte[32 * 32 * 32];
            for (int r5 = 0; r5 < 32; r5++)
            {
                int r = (r5 * 255 + 15) / 31;
                for (int g5 = 0; g5 < 32; g5++)
                {
                    int g = (g5 * 255 + 15) / 31;
                    int baseOff = (r5 << 10) | (g5 << 5);
                    for (int b5 = 0; b5 < 32; b5++)
                    {
                        int b = (b5 * 255 + 15) / 31;
                        int bestIdx = 1;
                        long bestDist = long.MaxValue;
                        for (int i = 1; i < palette.Length; i++)
                        {
                            long d = ColorDistSq(palette[i], r, g, b);
                            if (d < bestDist)
                            {
                                bestDist = d;
                                bestIdx = i;
                            }
                        }
                        lut[baseOff | b5] = (byte)bestIdx;
                    }
                }
            }
            return lut;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static byte FindNearestSixelColorFast(int r, int g, int b)
            => SixelLut32[((r >> 3) << 10) | ((g >> 3) << 5) | (b >> 3)];

        private static void AddRamp(List<Rgb> list, Rgb start, Rgb end, int steps)
        {
            for (int i = 0; i < steps; i++)
            {
                double t = steps <= 1 ? 0.0 : (double)i / (steps - 1);
                list.Add(Rgb.Lerp(start, end, t));
            }
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static long ColorDistSq(Rgb c, int r, int g, int b)
        {
            long dr = c.R - r, dg = c.G - g, db = c.B - b;
            return dr * dr * 2 + dg * dg * 4 + db * db;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int ClampByte(int v) => v < 0 ? 0 : (v > 255 ? 255 : v);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static double Clamp01(double v) => v < 0.0 ? 0.0 : (v > 1.0 ? 1.0 : v);

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static double SmoothStep(double e0, double e1, double x)
        {
            double t = Clamp01((x - e0) / (e1 - e0));
            return t * t * (3.0 - 2.0 * t);
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static int FastFloor(double x)
        {
            int ix = (int)x;
            return x < ix ? ix - 1 : ix;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static double Hash2(int x, int y)
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0x00FFFFFF) / 16777215.0;
        }

        [MethodImpl(MethodImplOptions.AggressiveInlining)]
        private static double ValueNoise(double x, double y)
        {
            int ix = FastFloor(x);
            int iy = FastFloor(y);
            double fx = x - ix;
            double fy = y - iy;
            fx = fx * fx * (3.0 - 2.0 * fx);
            fy = fy * fy * (3.0 - 2.0 * fy);

            double v00 = Hash2(ix, iy);
            double v10 = Hash2(ix + 1, iy);
            double v01 = Hash2(ix, iy + 1);
            double v11 = Hash2(ix + 1, iy + 1);

            double vx0 = v00 + (v10 - v00) * fx;
            double vx1 = v01 + (v11 - v01) * fx;
            return vx0 + (vx1 - vx0) * fy;
        }

        private static double Fbm(double x, double y)
        {
            double val = 0.0;
            double amp = 0.55;
            for (int i = 0; i < 3; i++)
            {
                val += amp * ValueNoise(x, y);
                x = x * 2.07 + 13.1;
                y = y * 2.03 + 7.7;
                amp *= 0.48;
            }
            return val;
        }
    }
}