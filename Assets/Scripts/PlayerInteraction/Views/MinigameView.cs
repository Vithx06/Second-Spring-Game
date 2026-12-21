using SecondSpring.Domain.Minigames;
using UnityEngine;
using static SecondSpring.UnityGame.FarmGuiTheme;

namespace SecondSpring.UnityGame
{
    internal sealed class MinigameView
    {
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

        public Vector2 BoardPosition(Vector2 pointer) => (pointer - Board.position) / Board.width;

        public void Draw(Vector2 pointer, Minigame game)
        {
            Card(new Rect(201, 70, 861, 580));
            var cutting = game as GrassCuttingMinigame;
            var mole = game as WhackAMoleMinigame;
            bool grass = cutting != null;
            DrawFlowText(205, 126, 278, grass ? "Cắt cỏ" : "Đập chuột", 33, Leaf);
            DrawFlowText(205, 195, 278, grass ? "Rê chuột qua cỏ." : "Bấm vào chuột", 17, Ink, false);
            DrawFlowText(205, 222, 278, grass ? "Tránh các ô đá." : "khi nó nhô lên.", 17, Ink, false);
            DrawFlowText(205, 293, 278, game.Score + " / " + game.Goal, 32, Leaf);
            DrawFlowText(205, 359, 278, "Còn " + game.Lives + " mạng", 20, Red);
            DrawFlowText(205, 421, 278, Mathf.CeilToInt((float)game.Remaining) + " giây", 18, Ink);
            Fill(new Rect(238, 464, 207, 9), Sand, 4);
            Fill(new Rect(238, 464, 207 * (float)game.Remaining / Minigame.DurationSeconds, 9), Leaf, 4);
            DrawButton(pointer, QuitRound, "Dừng lượt");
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
            }
        }
    }
}
