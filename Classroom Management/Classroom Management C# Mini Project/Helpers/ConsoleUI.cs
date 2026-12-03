using Spectre.Console;
using Spectre.Console.Rendering;
using System;
using System.Collections.Generic;
using System.Text;

namespace Classroom_Management_C__Mini_Project.Helpers
{
    public static class ConsoleUI
    {
        private static int _columnsStartTop = -1;
        private static int _columnsBottomRow = -1;
        private static int _lastCursorTop = -1;
        private static int _columnPatternStep = 0;

        // Поставь true, если Windows Terminal 1.22+ поддерживает Sixel, но ConPTY режет флаг DA1
        private const bool ForceSixel = false;
        private static bool _waveTerminalProbed;
        private static bool _waveSupportsSixel;
        private static int _waveCellPxW = 9;
        private static int _waveCellPxH = 19;

        static ConsoleUI()
        {
            try
            {
                Console.OutputEncoding = Encoding.UTF8;
                Console.InputEncoding = Encoding.UTF8;
            }
            catch { }
        }

        public static void ClearScreen()
        {
            try
            {
                Console.Clear();
                Console.Write("\x1b[2J\x1b[3J\x1b[H");
                Console.SetCursorPosition(0, 0);
            }
            catch
            {
                Console.Clear();
            }

            _columnsStartTop = -1;
            _columnsBottomRow = -1;
            _lastCursorTop = -1;
            _columnPatternStep = 0;
        }

        public static void WriteHeader(string title, bool showCancelHint = false)
        {
            AnsiConsole.Write(new Rule($"[bold cyan]{title}[/]").RuleStyle("grey").Centered());
            if (showCancelHint)
            {
                WriteLine("[grey](Press ESC at any time to return to menu)[/]");
            }
            Console.WriteLine();
        }

        public static void WriteWidget(IRenderable renderable)
        {
            var grid = BuildDecoratedGrid(renderable);
            WriteWidgetInPlace(grid);
            ExtendSideColumnsIfNeeded();
        }

        public static void WriteLine(string markupText = "")
        {
            if (string.IsNullOrEmpty(markupText))
            {
                Console.WriteLine();
                return;
            }

            WriteWidgetInPlace(new Markup(markupText));
        }

        public static string Ask(string promptMarkup, bool allowCancel = true)
        {
            ExtendSideColumnsIfNeeded();

            string plainText = RemoveMarkupTags(promptMarkup);
            int totalEstimatedWidth = plainText.Length + 6;
            int windowWidth = GetSafeWindowWidth();
            int leftPadding = Math.Max(12, (windowWidth - totalEstimatedWidth) / 2);

            Console.SetCursorPosition(leftPadding, Console.CursorTop);
            AnsiConsole.Markup(promptMarkup);

            var input = new StringBuilder();
            while (true)
            {
                var keyInfo = Console.ReadKey(intercept: true);

                if (allowCancel && keyInfo.Key == ConsoleKey.Escape)
                {
                    Console.WriteLine();
                    Console.WriteLine();
                    WriteLine("[yellow]Operation cancelled. Returning to menu...[/]");
                    throw new OperationCancelledException();
                }

                if (keyInfo.Key == ConsoleKey.Enter)
                {
                    Console.WriteLine();
                    ExtendSideColumnsIfNeeded();
                    return input.ToString().Trim();
                }

                if (keyInfo.Key == ConsoleKey.Backspace)
                {
                    if (input.Length > 0)
                    {
                        input.Remove(input.Length - 1, 1);
                        Console.Write("\b \b");
                    }
                    continue;
                }

                if (!char.IsControl(keyInfo.KeyChar))
                {
                    input.Append(keyInfo.KeyChar);
                    Console.Write(keyInfo.KeyChar);
                }
            }
        }

        public static void Pause(string message = "[grey]Press any key to continue...[/]")
        {
            ExtendSideColumnsIfNeeded();
            WriteLine(message);
            Console.ReadKey(true);
            ClearScreen();
        }

        public static void WriteSuccess(string message) => WriteLine($"[green]{Markup.Escape(message)}[/]");

        public static void WriteError(string message) => WriteLine($"[red]{Markup.Escape(message)}[/]");

        public static T SelectFromTable<T>(List<(T Value, string Key, string Description)> items, bool allowCancel = false, bool showWave = false) where T : notnull
        {
            int selectedIndex = 0;
            int tableTop = Console.CursorTop;
            var keyBuffer = new StringBuilder();
            DateTime lastKeyTime = DateTime.MinValue;
            bool waveDrawn = false;

            int trackedWinW = GetSafeWindowWidth();
            int trackedWinH = GetSafeWindowHeight();

            Console.CursorVisible = false;
            try
            {
                if (_columnsStartTop < 0)
                {
                    _columnsBottomRow = -1;
                    _lastCursorTop = -1;
                    _columnPatternStep = 0;
                    DrawSideColumns();
                }
                else
                {
                    ExtendSideColumnsIfNeeded();
                }

                while (true)
                {
                    Console.SetCursorPosition(0, tableTop);

                    var menuTable = new Table()
                        .Border(TableBorder.Rounded)
                        .BorderColor(Color.Grey)
                        .HideHeaders();

                    menuTable.AddColumn("Option");
                    menuTable.AddColumn("Description");

                    for (int i = 0; i < items.Count; i++)
                    {
                        bool isSelected = i == selectedIndex;
                        var item = items[i];

                        string keyColor = item.Key == "0" ? "red" : "yellow";
                        string descColor = item.Key == "0" ? "white" : "cyan";

                        if (isSelected)
                        {
                            menuTable.AddRow(
                                $"[black on cyan] > {item.Key,2} [/]",
                                $"[bold cyan]{item.Description}[/]"
                            );
                        }
                        else
                        {
                            menuTable.AddRow(
                                $"[{keyColor}]   {item.Key,2} [/]",
                                $"[{descColor}]{item.Description}[/]"
                            );
                        }
                    }

                    var grid = BuildDecoratedGrid(menuTable);
                    int expectedEndRow = tableTop + EstimateHeight(grid) + 2; // +1 пустая строка и +1 строка подсказки

                    WriteWidgetInPlace(grid);
                    Console.WriteLine();
                    WriteWidgetInPlace(new Markup("[grey]Use ↑/↓ arrows to navigate and press Enter (or number key)[/]"));

                    // Если вывод упёрся в низ буфера и прокрутил консоль вверх, сдвигаем tableTop на величину скролла
                    int actualEndRow = Console.CursorTop;
                    if (actualEndRow < expectedEndRow)
                    {
                        tableTop = Math.Max(0, tableTop - (expectedEndRow - actualEndRow));
                    }

                    ExtendSideColumnsIfNeeded();

                    if (showWave && !waveDrawn)
                    {
                        DrawKanagawaWave(Console.CursorTop + 1);
                        Console.CursorVisible = false;
                        waveDrawn = true;
                    }

                    if (keyBuffer.Length > 0)
                    {
                        int waitMs = 800;
                        bool secondKeyPressed = false;
                        var deadline = DateTime.UtcNow.AddMilliseconds(waitMs);

                        while (DateTime.UtcNow < deadline)
                        {
                            if (Console.KeyAvailable)
                            {
                                secondKeyPressed = true;
                                break;
                            }
                            System.Threading.Thread.Sleep(15);
                        }

                        if (!secondKeyPressed)
                        {
                            string bufferedKey = keyBuffer.ToString();
                            keyBuffer.Clear();
                            int exactIndex = items.FindIndex(x => x.Key.Equals(bufferedKey, StringComparison.OrdinalIgnoreCase));
                            if (exactIndex != -1)
                            {
                                Console.WriteLine();
                                return items[exactIndex].Value;
                            }
                        }
                    }

                    // Отслеживаем разворачивание окна в полноэкранный режим в реальном времени
                    while (!Console.KeyAvailable)
                    {
                        int curW = GetSafeWindowWidth();
                        int curH = GetSafeWindowHeight();
                        if (curW != trackedWinW || curH != trackedWinH)
                        {
                            System.Threading.Thread.Sleep(70);
                            trackedWinW = GetSafeWindowWidth();
                            trackedWinH = GetSafeWindowHeight();

                            ClearScreen();
                            WriteHeader("CLASSROOM MANAGEMENT SYSTEM");
                            tableTop = Console.CursorTop;
                            DrawSideColumns();
                            waveDrawn = false;
                            break;
                        }
                        System.Threading.Thread.Sleep(35);
                    }

                    if (!Console.KeyAvailable)
                        continue;

                    var keyInfo = Console.ReadKey(intercept: true);

                    if (allowCancel && keyInfo.Key == ConsoleKey.Escape)
                    {
                        keyBuffer.Clear();
                        Console.WriteLine();
                        Console.WriteLine();
                        WriteLine("[yellow]Operation cancelled. Returning to menu...[/]");
                        throw new OperationCancelledException();
                    }
                    else if (keyInfo.Key == ConsoleKey.UpArrow)
                    {
                        keyBuffer.Clear();
                        selectedIndex = (selectedIndex - 1 + items.Count) % items.Count;
                    }
                    else if (keyInfo.Key == ConsoleKey.DownArrow)
                    {
                        keyBuffer.Clear();
                        selectedIndex = (selectedIndex + 1) % items.Count;
                    }
                    else if (keyInfo.Key == ConsoleKey.Enter)
                    {
                        keyBuffer.Clear();
                        Console.WriteLine();
                        return items[selectedIndex].Value;
                    }
                    else if (!char.IsControl(keyInfo.KeyChar))
                    {
                        if ((DateTime.UtcNow - lastKeyTime).TotalMilliseconds > 600)
                        {
                            keyBuffer.Clear();
                        }

                        keyBuffer.Append(keyInfo.KeyChar);
                        lastKeyTime = DateTime.UtcNow;

                        string currentInput = keyBuffer.ToString();
                        int exactMatchIndex = items.FindIndex(x => x.Key.Equals(currentInput, StringComparison.OrdinalIgnoreCase));
                        bool hasLongerPrefixMatch = items.Exists(x =>
                            x.Key.Length > currentInput.Length &&
                            x.Key.StartsWith(currentInput, StringComparison.OrdinalIgnoreCase));

                        if (exactMatchIndex != -1)
                        {
                            selectedIndex = exactMatchIndex;

                            if (!hasLongerPrefixMatch)
                            {
                                keyBuffer.Clear();
                                Console.WriteLine();
                                return items[exactMatchIndex].Value;
                            }
                        }
                        else if (!hasLongerPrefixMatch)
                        {
                            keyBuffer.Clear();
                        }
                    }
                }
            }
            finally
            {
                Console.CursorVisible = true;
            }
        }

        public static void DrawKanagawaWave(int startRow)
        {
            int savedLeft = Console.CursorLeft;
            int savedTop = Console.CursorTop;

            ProbeTerminalForSixel();

            int targetRow = Math.Clamp(startRow, 0, Math.Max(0, Console.BufferHeight - 1));
            Console.SetCursorPosition(0, targetRow);

            KanagawaWaveRenderer.DrawKanagawaWave(
                ForceSixel || _waveSupportsSixel,
                _waveCellPxW,
                _waveCellPxH
            );

            Console.SetCursorPosition(savedLeft, savedTop);
        }

        [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Explicit, Size = 20)]
        private struct WinInputRecord
        {
            [System.Runtime.InteropServices.FieldOffset(0)] public ushort EventType;
            [System.Runtime.InteropServices.FieldOffset(4)] public int KeyDown;
            [System.Runtime.InteropServices.FieldOffset(8)] public ushort RepeatCount;
            [System.Runtime.InteropServices.FieldOffset(10)] public ushort VirtualKeyCode;
            [System.Runtime.InteropServices.FieldOffset(12)] public ushort VirtualScanCode;
            [System.Runtime.InteropServices.FieldOffset(14)] public char UnicodeChar;
            [System.Runtime.InteropServices.FieldOffset(16)] public uint ControlKeyState;
        }

        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr GetStdHandle(int nStdHandle);

        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetConsoleMode(IntPtr hConsoleHandle, out uint lpMode);

        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool SetConsoleMode(IntPtr hConsoleHandle, uint dwMode);

        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool FlushConsoleInputBuffer(IntPtr hConsoleInput);

        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool GetNumberOfConsoleInputEvents(IntPtr hConsoleInput, out uint lpcNumberOfEvents);

        [System.Runtime.InteropServices.DllImport("kernel32.dll", EntryPoint = "ReadConsoleInputW", CharSet = System.Runtime.InteropServices.CharSet.Unicode, SetLastError = true)]
        private static extern bool ReadConsoleInputW(
            IntPtr hConsoleInput,
            [System.Runtime.InteropServices.Out] WinInputRecord[] lpBuffer,
            uint nLength,
            out uint lpNumberOfEventsRead);

        private static void ProbeTerminalForSixel()
        {
            if (_waveTerminalProbed) return;
            _waveTerminalProbed = true;

            if (Console.IsInputRedirected || Console.IsOutputRedirected)
                return;

            const int STD_INPUT_HANDLE = -10;
            const int STD_OUTPUT_HANDLE = -11;
            const uint ENABLE_PROCESSED_INPUT = 0x0001;
            const uint ENABLE_LINE_INPUT = 0x0002;
            const uint ENABLE_ECHO_INPUT = 0x0004;
            const uint ENABLE_VIRTUAL_TERMINAL_INPUT = 0x0200;
            const uint ENABLE_VIRTUAL_TERMINAL_PROCESSING = 0x0004;

            bool isWindows = System.Runtime.InteropServices.RuntimeInformation.IsOSPlatform(
                System.Runtime.InteropServices.OSPlatform.Windows);

            IntPtr inHandle = IntPtr.Zero;
            IntPtr outHandle = IntPtr.Zero;
            uint origInMode = 0, origOutMode = 0;
            bool inModeChanged = false, outModeChanged = false;

            try
            {
                if (isWindows)
                {
                    inHandle = GetStdHandle(STD_INPUT_HANDLE);
                    outHandle = GetStdHandle(STD_OUTPUT_HANDLE);

                    if (outHandle != IntPtr.Zero && outHandle != new IntPtr(-1) && GetConsoleMode(outHandle, out origOutMode))
                    {
                        if ((origOutMode & ENABLE_VIRTUAL_TERMINAL_PROCESSING) == 0)
                            outModeChanged = SetConsoleMode(outHandle, origOutMode | ENABLE_VIRTUAL_TERMINAL_PROCESSING);
                    }

                    if (inHandle != IntPtr.Zero && inHandle != new IntPtr(-1) && GetConsoleMode(inHandle, out origInMode))
                    {
                        uint rawInMode = (origInMode | ENABLE_VIRTUAL_TERMINAL_INPUT) &
                                         ~(ENABLE_LINE_INPUT | ENABLE_ECHO_INPUT | ENABLE_PROCESSED_INPUT);
                        if (rawInMode != origInMode)
                            inModeChanged = SetConsoleMode(inHandle, rawInMode);

                        FlushConsoleInputBuffer(inHandle);
                    }
                }

                Console.Write("\x1b[16t\x1b[c");
                Console.Out.Flush();

                var sw = System.Diagnostics.Stopwatch.StartNew();
                var resp = new StringBuilder(128);

                if (isWindows && inHandle != IntPtr.Zero && inHandle != new IntPtr(-1))
                {
                    var buf = new WinInputRecord[64];
                    while (sw.ElapsedMilliseconds < 320)
                    {
                        if (GetNumberOfConsoleInputEvents(inHandle, out uint pending) && pending > 0)
                        {
                            uint toRead = Math.Min(pending, (uint)buf.Length);
                            if (ReadConsoleInputW(inHandle, buf, toRead, out uint readCount))
                            {
                                for (int i = 0; i < readCount; i++)
                                {
                                    if (buf[i].EventType == 1 && buf[i].KeyDown != 0 && buf[i].UnicodeChar != '\0')
                                    {
                                        char ch = buf[i].UnicodeChar;
                                        resp.Append(ch);
                                        if (ch == 'c' && resp.ToString().IndexOf("\x1b[?", StringComparison.Ordinal) >= 0)
                                            goto ParseResponse;
                                    }
                                }
                            }
                        }
                        else
                        {
                            System.Threading.Thread.Sleep(5);
                        }
                    }
                }
                else
                {
                    while (sw.ElapsedMilliseconds < 250)
                    {
                        while (Console.KeyAvailable)
                        {
                            char ch = Console.ReadKey(intercept: true).KeyChar;
                            if (ch != '\0') resp.Append(ch);
                            if (ch == 'c' && resp.ToString().IndexOf("\x1b[?", StringComparison.Ordinal) >= 0)
                                goto ParseResponse;
                        }
                        System.Threading.Thread.Sleep(5);
                    }
                }

            ParseResponse:
                string text = resp.ToString();

                int idx16 = text.IndexOf("\x1b[6;", StringComparison.Ordinal);
                if (idx16 >= 0)
                {
                    int end16 = text.IndexOf('t', idx16 + 4);
                    if (end16 > idx16 + 4)
                    {
                        string[] parts = text.Substring(idx16 + 4, end16 - (idx16 + 4)).Split(';');
                        if (parts.Length >= 2 &&
                            int.TryParse(parts[0], out int h) &&
                            int.TryParse(parts[1], out int w) &&
                            w >= 4 && w <= 48 && h >= 8 && h <= 96)
                        {
                            _waveCellPxW = w;
                            _waveCellPxH = h;
                        }
                    }
                }

                int idxDa = text.IndexOf("\x1b[?", StringComparison.Ordinal);
                if (idxDa >= 0)
                {
                    int endDa = text.IndexOf('c', idxDa + 3);
                    if (endDa > idxDa + 3)
                    {
                        string[] attrs = text.Substring(idxDa + 3, endDa - (idxDa + 3)).Split(';');
                        foreach (string a in attrs)
                        {
                            if (a == "4")
                            {
                                _waveSupportsSixel = true;
                                break;
                            }
                        }
                    }
                }
            }
            catch
            {
                _waveSupportsSixel = false;
            }
            finally
            {
                if (isWindows)
                {
                    if (inModeChanged && inHandle != IntPtr.Zero)
                        SetConsoleMode(inHandle, origInMode);
                    if (outModeChanged && outHandle != IntPtr.Zero)
                        SetConsoleMode(outHandle, origOutMode);
                }
            }
        }

        private static Grid BuildDecoratedGrid(IRenderable renderable)
        {
            int height = EstimateHeight(renderable);
            var leftPattern = new List<string>();
            var rightPattern = new List<string>();

            for (int i = 0; i < height; i++)
            {
                if (i == 0)
                {
                    leftPattern.Add("[grey]╔═╡[/] [yellow]❖[/]");
                    rightPattern.Add("[yellow]❖[/] [grey]╞═╗[/]");
                }
                else if (i == height - 1)
                {
                    leftPattern.Add("[grey]╚═╡[/] [yellow]❖[/]");
                    rightPattern.Add("[yellow]❖[/] [grey]╞═╝[/]");
                }
                else
                {
                    leftPattern.Add("[grey]║ │[/] [cyan]◈[/]");
                    rightPattern.Add("[cyan]◈[/] [grey]│ ║[/]");
                }
            }

            var grid = new Grid()
                .AddColumn(new GridColumn().NoWrap().PadRight(1))
                .AddColumn(new GridColumn().NoWrap())
                .AddColumn(new GridColumn().NoWrap().PadLeft(1));

            grid.AddRow(
                new Markup(string.Join("\n", leftPattern)),
                renderable,
                new Markup(string.Join("\n", rightPattern))
            );

            return grid;
        }

        private static void WriteWidgetInPlace(IRenderable renderable)
        {
            int windowWidth = GetSafeWindowWidth();
            var options = RenderOptions.Create(AnsiConsole.Console, AnsiConsole.Profile.Capabilities);
            var lines = renderable.Render(options, Math.Max(20, windowWidth - 28));

            int widgetWidth = 0;
            int currentLineWidth = 0;
            foreach (var segment in lines)
            {
                if (segment.IsLineBreak)
                {
                    if (currentLineWidth > widgetWidth) widgetWidth = currentLineWidth;
                    currentLineWidth = 0;
                }
                else
                {
                    currentLineWidth += segment.CellCount();
                }
            }
            if (currentLineWidth > widgetWidth) widgetWidth = currentLineWidth;

            int leftPadding = Math.Max(12, Math.Min(windowWidth - 1, (windowWidth - widgetWidth) / 2));

            Console.SetCursorPosition(leftPadding, Console.CursorTop);
            foreach (var segment in lines)
            {
                if (segment.IsLineBreak)
                {
                    Console.WriteLine();
                    Console.SetCursorPosition(leftPadding, Console.CursorTop);
                }
                else
                {
                    AnsiConsole.Write(new Text(segment.Text, segment.Style));
                }
            }
            Console.WriteLine();
        }

        private static void DrawSideColumns()
        {
            int width = GetSafeWindowWidth();
            int height = GetSafeWindowHeight();

            if (width < 75 || height < 14) return;

            int savedLeft = Console.CursorLeft;
            int savedTop = Console.CursorTop;

            int startTop = 2;
            int totalHeight = height - 4;
            if (totalHeight < 8) return;

            var columnLines = new List<string>
            {
                "[grey]╔══════╗[/]",
                "[grey]║[/] [cyan]▀▄▄▀[/] [grey]║[/]",
                "[grey]╠══════╣[/]"
            };

            int middleHeight = totalHeight - 6;
            for (int i = 0; i < middleHeight; i++)
            {
                columnLines.Add(GetColumnMiddleSegment(_columnPatternStep++));
            }

            columnLines.Add("[grey]╠══════╣[/]");
            columnLines.Add("[grey]║[/] [cyan]▄▀▀▄[/] [grey]║[/]");
            columnLines.Add("[grey]╚══════╝[/]");

            int leftMargin = 3;
            int rightMargin = width - 11;

            for (int i = 0; i < columnLines.Count; i++)
            {
                int targetRow = startTop + i;
                if (targetRow >= Console.BufferHeight) break;

                Console.SetCursorPosition(leftMargin, targetRow);
                AnsiConsole.Markup(columnLines[i]);

                Console.SetCursorPosition(rightMargin, targetRow);
                AnsiConsole.Markup(columnLines[i]);
            }

            _columnsStartTop = startTop;
            _columnsBottomRow = startTop + columnLines.Count - 1;

            Console.SetCursorPosition(savedLeft, savedTop);
        }

        private static void ExtendSideColumnsIfNeeded()
        {
            if (_columnsStartTop < 0 || _columnsBottomRow < 0) return;

            int width = GetSafeWindowWidth();
            int height = GetSafeWindowHeight();
            if (width < 75 || height < 14) return;

            int windowTop = 0;
            try { windowTop = Console.WindowTop; } catch { }

            int viewportBottomCapRow = Math.Min(Console.BufferHeight - 1, windowTop + height - 2);
            int currentCursorTop = Console.CursorTop;

            bool scrolledAtBottom = (currentCursorTop >= Console.BufferHeight - 2 && _lastCursorTop >= Console.BufferHeight - 2);
            _lastCursorTop = currentCursorTop;

            if (!scrolledAtBottom && viewportBottomCapRow <= _columnsBottomRow)
                return;

            int savedLeft = Console.CursorLeft;
            int savedTop = Console.CursorTop;

            int leftMargin = 3;
            int rightMargin = width - 11;

            int newMiddleEndRow = viewportBottomCapRow - 3;
            int rewriteFromRow = newMiddleEndRow - 2;

            for (int row = rewriteFromRow; row <= newMiddleEndRow; row++)
            {
                if (row < _columnsStartTop + 3) continue;

                string segment = GetColumnMiddleSegment(_columnPatternStep++);

                Console.SetCursorPosition(leftMargin, row);
                AnsiConsole.Markup(segment);

                Console.SetCursorPosition(rightMargin, row);
                AnsiConsole.Markup(segment);
            }

            string[] bottomCap =
            {
                "[grey]╠══════╣[/]",
                "[grey]║[/] [cyan]▄▀▀▄[/] [grey]║[/]",
                "[grey]╚══════╝[/]"
            };

            for (int i = 0; i < bottomCap.Length; i++)
            {
                int row = newMiddleEndRow + 1 + i;
                if (row >= Console.BufferHeight) break;

                Console.SetCursorPosition(leftMargin, row);
                AnsiConsole.Markup(bottomCap[i]);

                Console.SetCursorPosition(rightMargin, row);
                AnsiConsole.Markup(bottomCap[i]);
            }

            _columnsBottomRow = viewportBottomCapRow;
            Console.SetCursorPosition(savedLeft, savedTop);
        }

        private static string GetColumnMiddleSegment(int index)
        {
            if (index % 8 == 4)
                return "[grey]║[/] [yellow]❖  ❖[/] [grey]║[/]";
            if (index % 4 == 1)
                return "[grey]║[/] [cyan]◄[/][yellow]╬╬[/][cyan]►[/] [grey]║[/]";
            return "[grey]║[/]  [yellow]║║[/]  [grey]║[/]";
        }

        private static int EstimateHeight(IRenderable renderable)
        {
            var options = RenderOptions.Create(AnsiConsole.Console, AnsiConsole.Profile.Capabilities);
            var segments = renderable.Render(options, Math.Max(20, GetSafeWindowWidth() - 30));
            int lines = 1;
            foreach (var segment in segments)
            {
                if (segment.IsLineBreak) lines++;
            }
            return Math.Max(2, lines);
        }

        private static string RemoveMarkupTags(string text)
        {
            var sb = new StringBuilder(text.Length);
            bool insideTag = false;
            for (int i = 0; i < text.Length; i++)
            {
                char c = text[i];
                if (c == '[')
                {
                    if (i + 1 < text.Length && text[i + 1] == '[') { sb.Append('['); i++; continue; }
                    insideTag = true;
                    continue;
                }
                if (c == ']' && insideTag) { insideTag = false; continue; }
                if (!insideTag) sb.Append(c);
            }
            return sb.ToString();
        }

        private static int GetSafeWindowWidth()
        {
            try { return Console.WindowWidth > 0 ? Console.WindowWidth : 80; }
            catch { return 80; }
        }

        private static int GetSafeWindowHeight()
        {
            try { return Console.WindowHeight > 0 ? Console.WindowHeight : 25; }
            catch { return 25; }
        }

        public class OperationCancelledException : Exception { }
    }
}