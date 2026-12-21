using UnityEngine;
using static SecondSpring.UnityGame.FarmGuiTheme;

namespace SecondSpring.UnityGame
{
    internal sealed class MinigameView
    {
        private readonly MiniRound _round = new MiniRound();
        public bool Done => _round.Done;
        public bool Win => _round.Win;
        public bool Grass => _round.Grass;
        public int Score => _round.Score;
        public int Goal => _round.Goal;

        private readonly Texture2D _grass, _rock, _mole, _hole;
        private static readonly Rect QuitRound = new Rect(238, 524, 207, 44);
        private static readonly Rect Board = new Rect(502, 90, 540, 540);

        public MinigameView(Texture2D grass, Texture2D rock, Texture2D mole, Texture2D hole)
        {
            _grass = grass;
            _rock = rock;
            _mole = mole;
            _hole = hole;
        }

        public bool IsQuitButtonAt(Vector2 pointer) => QuitRound.Contains(pointer);

        public void Start(bool grass) => _round.Start(grass);

        public void Step(float seconds, Vector2 pointer, bool click)
            => _round.Step(seconds, (pointer - Board.position) / Board.width, click);

        public void Draw(Vector2 pointer)
        {
            Card(new Rect(201, 70, 861, 580));
            bool grass = _round.Grass;
            DrawFlowText(205, 126, 278, grass ? "Cắt cỏ" : "Đập chuột", 33, Leaf);
            DrawFlowText(205, 195, 278, grass ? "Rê chuột qua cỏ." : "Bấm vào chuột", 17, Ink, false);
            DrawFlowText(205, 222, 278, grass ? "Tránh các ô đá." : "khi nó nhô lên.", 17, Ink, false);
            DrawFlowText(205, 293, 278, _round.Score + " / " + _round.Goal, 32, Leaf);
            DrawFlowText(205, 359, 278, "Còn " + _round.Lives + " mạng", 20, Red);
            DrawFlowText(205, 421, 278, Mathf.CeilToInt(_round.Remaining) + " giây", 18, Ink);
            Fill(new Rect(238, 464, 207, 9), Sand, 4);
            Fill(new Rect(238, 464, 207 * _round.Remaining / 30, 9), Leaf, 4);
            DrawButton(pointer, QuitRound, "Dừng lượt");
            int n = grass ? 10 : 3;
            float size = Board.width / n;
            Fill(Board, Leaf, 10);
            for (int i = 0; i < n * n; i++)
            {
                Rect r = new Rect(Board.x + i % n * size + 2, Board.y + i / n * size + 2, size - 4, size - 4);
                bool cut = grass && _round.Cut[i];
                Fill(r, cut ? new Color32(189, 172, 110, 255) : new Color32(180, 209, 106, 255), 6);
                if (cut) continue;
                Texture2D icon = grass ? (_round.Rocks[i] ? _rock : _grass) : (_round.Target == i ? _mole : _hole);
                GUI.DrawTexture(r, icon, ScaleMode.ScaleToFit);
            }
        }

        private sealed class MiniRound
        {
            public readonly bool[] Rocks = new bool[100];
            public readonly bool[] Cut = new bool[100];
            public bool Grass { get; private set; }
            public int Score { get; private set; }
            public int Lives { get; private set; }
            public int Target { get; private set; }
            public int Goal => Grass ? 72 : 20;
            public bool Win => Score >= Goal;
            public bool Done => Win || Lives == 0 || Remaining <= 0;
            public float Remaining => Mathf.Max(0, 30 - _elapsed);
            private float _elapsed;
            private Vector2 _previous;
            private int _lastCell;

            public void Start(bool grass)
            {
                Grass = grass;
                Lives = 3;
                Score = 0;
                _elapsed = 0;
                _lastCell = -1;
                Target = grass ? -1 : Random.Range(0, 9);
                if (!grass) return;
                System.Array.Clear(Cut, 0, Cut.Length);
                System.Array.Clear(Rocks, 0, Rocks.Length);
                for (int i = 0; i < 10; i++)
                {
                    int index;
                    do index = Random.Range(0, Rocks.Length); while (Rocks[index]);
                    Rocks[index] = true;
                }
            }

            public void Step(float seconds, Vector2 point, bool click)
            {
                if (Done) return;
                int before = Mathf.FloorToInt(2 * _elapsed);
                _elapsed += seconds;
                if (Grass)
                {
                    if (!Done) Sweep(point * 10);
                    return;
                }

                // Trong mỗi giây, mục tiêu hiện ở nửa giây đầu và ẩn ở nửa giây sau.
                for (int tick = before + 1; tick <= _elapsed * 2 && tick < 60 && Lives > 0; tick++)
                {
                    if (tick % 2 == 0) Target = Random.Range(0, 9);
                    else if (Target >= 0) { Lives--; Target = -1; }
                }
                if (!Done && click && Target >= 0 && Cell(point * 3, 3) == Target)
                {
                    Score++;
                    Target = -1;
                }
            }

            private static int Cell(Vector2 p, int width) =>
                p.x >= 0 && p.y >= 0 && p.x < width && p.y < width ? (int)p.y * width + (int)p.x : -1;

            private void Sweep(Vector2 end)
            {
                // Duyệt từng đường biên mà con trỏ đi qua, kể cả khi con trỏ vượt nhiều ô giữa hai khung hình.
                if (_lastCell >= 0)
                {
                    Vector2 d = end - _previous;
                    int x = (int)_previous.x, y = (int)_previous.y;
                    float tx = d.x == 0 ? float.PositiveInfinity : (x + (d.x > 0 ? 1 : 0) - _previous.x) / d.x;
                    float ty = d.y == 0 ? float.PositiveInfinity : (y + (d.y > 0 ? 1 : 0) - _previous.y) / d.y;
                    while (Mathf.Min(tx, ty) < 1 && !Done)
                    {
                        bool stepX = tx <= ty, stepY = ty <= tx;
                        if (stepX) { x += d.x > 0 ? 1 : -1; tx += 1 / Mathf.Abs(d.x); }
                        if (stepY) { y += d.y > 0 ? 1 : -1; ty += 1 / Mathf.Abs(d.y); }
                        if (x < 0 || y < 0 || x >= 10 || y >= 10) break;
                        Touch(y * 10 + x);
                    }
                }
                if (!Done) Touch(Cell(end, 10));
                _previous = end;
            }

            private void Touch(int cell)
            {
                if (_lastCell == cell) return;
                _lastCell = cell;
                if (cell < 0 || Cut[cell]) return;
                if (Rocks[cell]) Lives--;
                else { Cut[cell] = true; Score++; }
            }
        }
    }
}
