using UnityEngine;

namespace SecondSpring.UnityGame
{
    internal sealed class MiniRound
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

            // Each second starts with a visible target followed by an empty half-second.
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
            // Traverse crossed grid boundaries even if the cursor skips tiles between frames.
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
