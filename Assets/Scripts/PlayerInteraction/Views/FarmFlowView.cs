using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using static SecondSpring.UnityGame.FarmGuiTheme;

namespace SecondSpring.UnityGame
{
    // Menu and playable previews. The farm clock only pauses outside the active game.
    internal sealed class FarmFlowView
    {
        private enum Page { Home, Farm, Round, Result, End }
        private Page _page;
        private readonly Camera _camera;
        private readonly Texture2D _farmDay, _gate, _grass, _rock, _mole, _hole;
        private readonly MiniRound _round = new MiniRound();
        private bool _won, _invite;
        private int _lastHour = -1;
        private string _reward;
        private Vector2 _pointer;
        private static readonly string[] Feed = { "thức ăn gia cầm", "thức ăn gia súc", "thức ăn cá" };
        private static readonly string[] Fertilizer = { "phân tăng năng suất", "phân chín nhanh" };
        private static readonly Color Ink = new Color32(83, 55, 32, 255);
        private static readonly Color Leaf = new Color32(57, 111, 65, 255);
        private static readonly Color Red = new Color32(167, 67, 42, 255);
        private static readonly Color Cream = new Color32(255, 247, 225, 255);
        private static readonly Color Sand = new Color32(240, 219, 184, 255);
        private static readonly Rect Start = new Rect(517, 400, 246, 66);
        private static readonly Rect Accept = new Rect(984, 150, 130, 40);
        private static readonly Rect Reject = new Rect(1124, 150, 118, 40);
        private static readonly Rect Back = new Rect(491, 443, 298, 50);
        private static readonly Rect QuitRound = new Rect(238, 524, 207, 44);
        private static readonly Rect Board = new Rect(502, 90, 540, 540);
        private float Scale => _camera.pixelRect.width / 1280;
        private Vector2 Origin => new Vector2(_camera.pixelRect.center.x, Screen.height - _camera.pixelRect.center.y)
                                  - new Vector2(640, 360) * Scale;
        public bool IsModal => _page != Page.Farm;

        public FarmFlowView(Camera camera, Texture2D farmDay, Texture2D gate,
            Texture2D grass, Texture2D rock, Texture2D mole, Texture2D hole)
        {
            _camera = camera;
            _farmDay = farmDay;
            _gate = gate;
            _grass = grass;
            _rock = rock;
            _mole = mole;
            _hole = hole;
        }

        public void FinishFarm(bool won)
        {
            _won = won;
            _page = Page.End;
            _invite = false;
            FarmHud.Instance.Paused = true;
        }

        private void Begin(bool grass)
        {
            _round.Start(grass);
            _page = Page.Round;
            _invite = false;
        }

        public bool Tick()
        {
            var hud = FarmHud.Instance;
            if (hud == null || Scale <= 0) return true;
            var mouse = Mouse.current;
            var p = mouse == null ? Vector2.negativeInfinity : mouse.position.ReadValue();
            _pointer = (new Vector2(p.x, Screen.height - p.y) - Origin) / Scale;
            bool click = mouse != null && mouse.leftButton.wasPressedThisFrame;
            bool esc = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            if (!hud.Paused)
            {
                if (hud.Day > 365 || hud.Balance >= 100000)
                    FinishFarm(hud.Day <= 365);
                int hour = hud.Day * 24 + hud.Hour;
                if (hour != _lastHour)
                {
                    _lastHour = hour;
                    _invite = _page == Page.Farm && (hud.Hour == 6 || hud.Hour == 18);
                }
            }

            switch (_page)
            {
                case Page.Home:
                    if ((click && Start.Contains(_pointer)) ||
                        (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame))
                    {
                        hud.Paused = false;
                        _page = Page.Farm;
                    }
                    break;
                case Page.Farm:
                    if (!_invite || !click || !new Rect(966, 65, 294, 142).Contains(_pointer)) return false;
                    if (Accept.Contains(_pointer)) Begin(hud.Hour == 6);
                    else if (Reject.Contains(_pointer)) _invite = false;
                    break;
                case Page.Round:
                    if (esc || click && QuitRound.Contains(_pointer))
                    {
                        ReturnFromRound();
                        break;
                    }
                    _round.Step(Time.unscaledDeltaTime, (_pointer - Board.position) / Board.width, click);
                    if (_round.Done)
                    {
                        _page = Page.Result;
                        var rewards = _round.Grass ? Feed : Fertilizer;
                        _reward = _round.Win ? "3 " + rewards[Random.Range(0, rewards.Length)] : "";
                    }
                    break;
                case Page.Result:
                    if (esc || click && Back.Contains(_pointer)) ReturnFromRound();
                    break;
                case Page.End:
                    if (click && Back.Contains(_pointer))
                        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
                    break;
            }
            return true;
        }

        private void ReturnFromRound() => _page = Page.Farm;

        private void DrawHome()
        {
            GUI.DrawTexture(new Rect(-1, -1, 1282, 722), _farmDay, ScaleMode.ScaleAndCrop);
            Fill(new Rect(-1, -1, 1282, 722), new Color(.05f, .13f, .06f, .22f));
            GUI.DrawTexture(new Rect(210, 100, 860, 485), _gate, ScaleMode.ScaleToFit);

            bool hover = Start.Contains(_pointer);
            float y = Start.y - (hover ? 3 : 0);
            Fill(new Rect(Start.x, Start.y + 5, Start.width, Start.height), Ink, 16);
            Fill(new Rect(Start.x, y, Start.width, Start.height), Ink, 16);
            Fill(new Rect(Start.x + 3, y + 3, Start.width - 6, Start.height - 6), new Color32(255, 206, 91, 255), 13);
            Fill(new Rect(Start.x + 6, y + 6, Start.width - 12, Start.height - 12),
                hover ? new Color32(68, 140, 52, 255) : Leaf, 10);
            Text(Start.x, y + 11, Start.width, "Bắt đầu ván mới", 24, Cream);
            Fill(new Rect(439, 598, 402, 50), new Color32(53, 36, 20, 235), 13);
            Text(439, 605, 402, "Tích lũy 100.000 $ trong 365 ngày", 19, Cream);
        }

        private static void Card(Rect r)
        {
            Fill(new Rect(r.x, r.y + 6, r.width, r.height), new Color(0, 0, 0, .23f), 19);
            Fill(r, Ink, 19);
            Fill(new Rect(r.x + 3, r.y + 3, r.width - 6, r.height - 6), Cream, 16);
        }

        private static void Text(float x, float y, float width, string s, int size, Color color, bool bold = true)
            => ColoredLabel(new Rect(x, y, width, size + 16), s, color, size, bold, TextAnchor.MiddleCenter);

        private void Button(Rect r, string title, bool primary = false)
        {
            Color c = primary ? Leaf : Sand;
            Fill(r, r.Contains(_pointer) ? Color.Lerp(c, Color.white, .18f) : c, 11);
            ColoredLabel(r, title, primary ? Color.white : Ink, 18, true, TextAnchor.MiddleCenter);
        }

        public bool Draw()
        {
            if (Scale <= 0 || !IsModal && !_invite) return false;
            var old = GUI.matrix;
            int depth = GUI.depth;
            try
            {
                GUI.depth = -100;
                GUI.matrix = Matrix4x4.TRS(Origin, Quaternion.identity, new Vector3(Scale, Scale, 1));
                if (IsModal && _page != Page.Home) Fill(new Rect(-1, -1, 1282, 722), new Color(.08f, .12f, .05f, .52f));
                switch (_page)
                {
                    case Page.Home:
                        DrawHome();
                        break;
                    case Page.Farm:
                        Card(new Rect(966, 65, 294, 142));
                        bool morning = FarmHud.Instance.Hour == 6;
                        Text(966, 73, 294, morning ? "Cùng cắt cỏ!" : "Cùng đập chuột!", 21, Leaf);
                        Text(966, 109, 294, morning ? "Tham gia trước 07:00" : "Tham gia trước 19:00", 15, Ink, false);
                        Button(Accept, "Tham gia", true);
                        Button(Reject, "Từ chối");
                        break;
                    case Page.Round: DrawRound(); break;
                    case Page.Result:
                        Result(_round.Win, _round.Win ? "Hoàn thành!" : "Chưa đạt mục tiêu",
                            (_round.Grass ? "Cỏ đã cắt   " : "Chuột đã đập   ") + _round.Score + " / " + _round.Goal,
                            _round.Win ? "Thưởng minh họa · " + _reward : "Không nhận thưởng",
                            "Về nông trại");
                        break;
                    case Page.End:
                        Result(_won, _won ? "Mùa vụ thành công!" : "Hết 365 ngày",
                            _won ? "Bạn đã đạt mục tiêu vốn." : "Bạn chưa đạt mục tiêu vốn.",
                            "Số dư   " + FarmHud.Instance.Balance.ToString("N0") + " $", "Về menu chính");
                        break;
                }
            }
            finally { GUI.matrix = old; GUI.depth = depth; }
            return IsModal;
        }

        private void Result(bool win, string title, string detail, string reward, string button)
        {
            Card(new Rect(394, 195, 492, 331));
            Text(394, 224, 492, title, 31, win ? Leaf : Red);
            Text(394, 296, 492, detail, 20, Ink);
            Text(394, 356, 492, reward, 17, Ink, false);
            Button(Back, button, true);
        }

        private void DrawRound()
        {
            Card(new Rect(201, 70, 861, 580));
            bool grass = _round.Grass;
            Text(205, 126, 278, grass ? "Cắt cỏ" : "Đập chuột", 33, Leaf);
            Text(205, 195, 278, grass ? "Rê chuột qua cỏ." : "Bấm vào chuột", 17, Ink, false);
            Text(205, 222, 278, grass ? "Tránh các ô đá." : "khi nó nhô lên.", 17, Ink, false);
            Text(205, 293, 278, _round.Score + " / " + _round.Goal, 32, Leaf);
            Text(205, 359, 278, "Còn " + _round.Lives + " mạng", 20, Red);
            Text(205, 421, 278, Mathf.CeilToInt(_round.Remaining) + " giây", 18, Ink);
            Fill(new Rect(238, 464, 207, 9), Sand, 4);
            Fill(new Rect(238, 464, 207 * _round.Remaining / 30, 9), Leaf, 4);
            Button(QuitRound, "Dừng lượt");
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
    }
}
