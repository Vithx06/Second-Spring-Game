using SecondSpring.Domain.Minigames;
using Outcome = SecondSpring.Domain.Minigames.WhackAMoleMinigame.Outcome;
using UnityEngine;
using static SecondSpring.UnityGame.FarmGuiTheme;

namespace SecondSpring.UnityGame
{
    internal sealed class MinigameView
    {
        private readonly Texture2D _grass, _rock, _mole, _hole;
        private static readonly Rect QuitRound = new Rect(238, 524, 207, 44);
        private static readonly Rect Board = new Rect(502, 90, 540, 540);
        private const float EffectDuration = 0.4f;
        private enum Effect { Hit, Miss, LifeLost, Rock }
        private (Effect kind, float until)[] _effects;
        private Minigame _round;
        private float _effectsUntil;
        public bool ShowingEffect => Time.unscaledTime < _effectsUntil;

        public MinigameView(Texture2D grass, Texture2D rock, Texture2D mole, Texture2D hole)
        {
            _grass = grass;
            _rock = rock;
            _mole = mole;
            _hole = hole;
        }

        public bool IsQuitButtonAt(Vector2 pointer) => QuitRound.Contains(pointer);

        public Vector2 BoardPosition(Vector2 pointer) => (pointer - Board.position) / Board.width;

        public void BeginRound(Minigame game)
        {
            _round = game;
            _effects = new (Effect, float)[game.BoardSize * game.BoardSize];
            if (game is WhackAMoleMinigame mole) mole.CellResolved += ShowMoleEffect;
            if (game is GrassCuttingMinigame grass) grass.RockTouched += ShowRockEffect;
        }

        public void EndRound()
        {
            if (_round is WhackAMoleMinigame mole) mole.CellResolved -= ShowMoleEffect;
            if (_round is GrassCuttingMinigame grass) grass.RockTouched -= ShowRockEffect;
            _round = null;
            _effects = null;
            _effectsUntil = 0;
        }

        private void ShowRockEffect(int cell) => ShowEffect(cell, Effect.Rock);

        private void ShowMoleEffect(int cell, Outcome outcome)
        {
            // Giữ thông báo mất mạng nếu người chơi bấm đúng lúc chuột vừa lặn.
            var previous = _effects[cell];
            if (outcome == Outcome.Miss && previous.kind == Effect.LifeLost
                && previous.until > Time.unscaledTime) return;
            ShowEffect(cell, outcome == Outcome.Hit ? Effect.Hit :
                outcome == Outcome.Miss ? Effect.Miss : Effect.LifeLost);
        }

        private void ShowEffect(int cell, Effect kind)
        {
            _effectsUntil = Time.unscaledTime + EffectDuration;
            _effects[cell] = (kind, _effectsUntil);
        }

        public void Draw(Vector2 pointer)
        {
            var game = _round;
            Card(new Rect(201, 70, 861, 580));
            var cutting = game as GrassCuttingMinigame;
            var mole = game as WhackAMoleMinigame;
            bool grass = cutting != null;
            DrawFlowText(205, 126, 278, grass ? "Cắt cỏ" : "Đập chuột", 33, Leaf);
            DrawFlowText(205, 195, 278, grass ? "Rê chuột qua cỏ." : "Bấm vào chuột", 17, Ink, false);
            DrawFlowText(205, 222, 278, grass ? "Tránh các ô đá." : "khi nó nhô lên.", 17, Ink, false);
            DrawFlowText(205, 293, 278, game.Score + " / " + game.Goal, 32, Leaf);
            DrawFlowText(205, 359, 278, "Còn " + game.Lives + " mạng", 20, Red);
            int seconds = Mathf.CeilToInt(game.RemainingSeconds);
            DrawFlowText(205, 421, 278, seconds + " giây", 26, seconds <= 5 ? Red : Ink);
            if (game.IsRunning) DrawButton(pointer, QuitRound, "Dừng lượt");
            int n = game.BoardSize;
            float size = Board.width / n;
            Fill(Board, Leaf, 10);
            for (int i = 0; i < n * n; i++)
            {
                Rect r = new Rect(Board.x + i % n * size + 2, Board.y + i / n * size + 2, size - 4, size - 4);
                bool cut = grass && cutting.IsCut(i);
                Fill(r, cut ? new Color32(189, 172, 110, 255) : new Color32(180, 209, 106, 255), 6);
                if (cut) continue;
                Texture2D icon = grass ? (cutting.IsRock(i) ? _rock : _grass) : (mole.Target == i ? _mole : _hole);
                GUI.DrawTexture(r, icon, ScaleMode.ScaleToFit);
                if (_effects[i].until > Time.unscaledTime)
                    DrawEffect(r, _effects[i].kind, (_effects[i].until - Time.unscaledTime) / EffectDuration);
            }
        }

        private static void DrawEffect(Rect cell, Effect kind, float remaining)
        {
            bool hit = kind == Effect.Hit;
            bool rock = kind == Effect.Rock;
            string label = kind switch
            {
                Effect.Hit => "+1",
                Effect.Miss => "Trượt",
                Effect.Rock => "-1",
                _ => "-1 mạng"
            };
            Color accent = hit ? new Color32(31, 136, 66, 255) : new Color32(190, 51, 42, 255);
            Color previous = GUI.color;
            try
            {
                GUI.color = new Color(previous.r, previous.g, previous.b, previous.a * Mathf.Min(1, remaining * 2));
                Fill(cell, new Color(accent.r, accent.g, accent.b, .38f * remaining), 6);
                GUI.DrawTexture(cell, Texture2D.whiteTexture, ScaleMode.StretchToFill, true, 0, accent, 6, 6);

                float t = 1 - remaining;
                float shake = hit ? 0 : Mathf.Sin(t * Mathf.PI * 6) * (rock ? 4 : 8) * remaining;
                float width = rock ? 36 : hit ? 66 : 122;
                float height = rock ? 32 : 46;
                var badge = new Rect(cell.center.x + shake - width / 2,
                    cell.center.y - height / 2 - (hit ? 36 * t : 0), width, height);
                Fill(badge, accent, 15);
                ColoredLabel(badge, label, Color.white, hit ? 28 : 22, true, TextAnchor.MiddleCenter);
            }
            finally { GUI.color = previous; }
        }
    }
}
