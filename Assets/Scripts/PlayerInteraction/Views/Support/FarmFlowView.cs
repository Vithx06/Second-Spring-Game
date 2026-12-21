using SecondSpring.Application.Interfaces;
using SecondSpring.Domain.MainHouse;
using SecondSpring.Domain.Minigames;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine;
using static SecondSpring.UnityGame.FarmGuiTheme;

namespace SecondSpring.UnityGame
{
    internal sealed class FarmFlowView
    {
        private enum Page { Home, Farm, Round, Result, End }
        private Page _page;
        private readonly Camera _camera;
        private readonly Texture2D _farmDay, _gate;
        private readonly MinigameView _minigame;
        private bool _won;
        private Vector2 _pointer;
        private static MinigameController Games => FarmHud.Instance.Minigames;
        private string _loadError;
        private static readonly Rect Continue = new Rect(517, 490, 246, 48);
        private static readonly Rect Start = new Rect(517, 400, 246, 66);
        private static readonly Rect Accept = new Rect(984, 150, 130, 40);
        private static readonly Rect Reject = new Rect(1124, 150, 118, 40);
        private static readonly Rect Back = new Rect(491, 443, 298, 50);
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
            _minigame = new MinigameView(grass, rock, mole, hole);
        }

        public void FinishFarm(bool won)
        {
            _won = won;
            _page = Page.End;
            Games.Manager.EndFarm();
            FarmHud.Instance.Paused = true;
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
            var status = hud.Session.Conditions.Status;
            if (_page != Page.End && status != GameStatus.Playing)
                FinishFarm(status == GameStatus.Won);

            switch (_page)
            {
                case Page.Home:
                    if (click && Continue.Contains(_pointer) && hud.Session.House.HasSaveGame())
                    {
                        var result = hud.LoadGame();
                        if (result != SaveResult.Success)
                        {
                            _loadError = MainHouseView.StorageMessage(result);
                            break;
                        }
                        hud.Paused = false;
                        _page = Page.Farm;
                    }
                    else if ((click && Start.Contains(_pointer)) ||
                        (Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame))
                    {
                        hud.Paused = false;
                        _page = Page.Farm;
                    }
                    break;
                case Page.Farm:
                    if (!Games.Manager.CurrentInvitation.HasValue || !click
                        || !new Rect(966, 65, 294, 142).Contains(_pointer)) return false;
                    if (Accept.Contains(_pointer) && Games.AcceptInvitation()) _page = Page.Round;
                    else if (Reject.Contains(_pointer)) Games.Manager.DeclineInvitation();
                    break;
                case Page.Round:
                    if (esc || click && _minigame.IsQuitButtonAt(_pointer))
                    {
                        Games.Manager.CancelActiveGame();
                        ReturnFromRound();
                        break;
                    }
                    var position = _minigame.BoardPosition(_pointer);
                    Games.Step(Time.unscaledDeltaTime, position.x, position.y, click);
                    if (Games.Manager.ActiveMinigame == null)
                        _page = Games.Manager.LastResult == null ? Page.Farm : Page.Result;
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
            DrawFlowText(Start.x, y + 11, Start.width, "Bắt đầu ván mới", 24, Cream);
            if (FarmHud.Instance.Session.House.HasSaveGame())
                DrawButton(_pointer, Continue, "Tiếp tục ván đã lưu");
            if (!string.IsNullOrEmpty(_loadError))
            {
                Fill(new Rect(420, 546, 440, 42), Ink, 10);
                DrawFlowText(420, 548, 440, _loadError, 16, Cream);
            }
            Fill(new Rect(439, 598, 402, 50), new Color32(53, 36, 20, 235), 13);
            DrawFlowText(439, 605, 402, "Tích lũy 100.000 $ trong 365 ngày", 19, Cream);
        }

        public bool Draw()
        {
            if (Scale <= 0 || !IsModal && !Games.Manager.CurrentInvitation.HasValue) return false;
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
                        bool morning = Games.Manager.CurrentInvitation == MinigameType.GrassCutting;
                        DrawFlowText(966, 73, 294, morning ? "Cùng cắt cỏ!" : "Cùng đập chuột!", 21, Leaf);
                        DrawFlowText(966, 109, 294, morning ? "Tham gia trước 07:00" : "Tham gia trước 19:00", 15, Ink, false);
                        DrawButton(_pointer, Accept, "Tham gia", true);
                        DrawButton(_pointer, Reject, "Từ chối");
                        break;
                    case Page.Round:
                        if (Games.Manager.ActiveMinigame != null)
                            _minigame.Draw(_pointer, Games.Manager.ActiveMinigame);
                        break;
                    case Page.Result:
                        var result = Games.Manager.LastResult;
                        if (result == null) break;
                        Result(result.IsWon, result.IsWon ? "Hoàn thành!" : "Chưa đạt mục tiêu",
                            (result.Type == MinigameType.GrassCutting ? "Cỏ đã cắt   " : "Chuột đã đập   ")
                            + result.Score + " / " + result.Goal, RewardText(result), "Về nông trại");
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

        private static string RewardText(MinigameResult result)
        {
            if (!result.RewardItem.HasValue) return "Không nhận thưởng";
            var item = result.RewardItem.Value;
            string name = item switch
            {
                MinigameReward.PoultryFeed => "thức ăn gia cầm",
                MinigameReward.LivestockFeed => "thức ăn gia súc",
                MinigameReward.FishFeed => "thức ăn cá",
                MinigameReward.FertilizerYield => "phân tăng năng suất",
                MinigameReward.FertilizerSpeed => "phân chín nhanh",
                _ => throw new System.ArgumentOutOfRangeException(nameof(item))
            };
            string reward = $"Thưởng {result.RewardQuantity} {name}";
            return Games.Manager.PendingRewards.ContainsKey(item)
                ? reward + " · Nhận phần dư tại kho"
                : reward + " · Đã vào kho";
        }

        private void Result(bool win, string title, string detail, string reward, string button)
        {
            Card(new Rect(394, 195, 492, 331));
            DrawFlowText(394, 224, 492, title, 31, win ? Leaf : Red);
            DrawFlowText(394, 296, 492, detail, 20, Ink);
            DrawFlowText(394, 356, 492, reward, 17, Ink, false);
            DrawButton(_pointer, Back, button, true);
        }
    }
}
