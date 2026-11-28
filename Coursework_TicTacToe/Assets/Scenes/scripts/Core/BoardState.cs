public class BoardState
{
    private readonly Mark[] cells;

    public Mark[] Cells => cells;

    public BoardState(int size = 9)
    {
        cells = new Mark[size];
        Clear();
    }

    public Mark GetCell(int index)
    {
        if (index < 0 || index >= cells.Length)
            return Mark.Empty;

        return cells[index];
    }

    public bool IsCellEmpty(int index)
    {
        if (index < 0 || index >= cells.Length)
            return false;

        return cells[index] == Mark.Empty;
    }

    public void SetCell(int index, Mark mark)
    {
        if (index < 0 || index >= cells.Length)
            return;

        cells[index] = mark;
    }

    public void Clear()
    {
        for (int i = 0; i < cells.Length; i++)
        {
            cells[i] = Mark.Empty;
        }
    }
}