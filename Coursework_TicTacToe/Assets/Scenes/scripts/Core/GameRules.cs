public static class GameRules
{
    public static bool CheckWin(Mark[] cells, Mark player, out int[] winLine)
    {
        winLine = new int[3];

        for (int i = 0; i < WinLines.Lines.GetLength(0); i++)
        {
            int a = WinLines.Lines[i, 0];
            int b = WinLines.Lines[i, 1];
            int c = WinLines.Lines[i, 2];
            if (player == cells[a] && player == cells[b] && player == cells[c])
            {
                winLine[0] = a;
                winLine[1] = b;
                winLine[2] = c;
                return true;
            }
        }
        return false;
    }

    public static bool IsDraw(Mark[] cells)
    {
        for (int i = 0; i < cells.Length; i++)
        {
            if (cells[i] == Mark.Empty) return false;
        }
        return true;
    }
}