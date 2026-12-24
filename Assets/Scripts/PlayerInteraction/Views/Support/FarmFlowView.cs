using SecondSpring.Domain.Inventory;
using SecondSpring.Application.Data;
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
        private readonly Texture2D _homeBackground, _homeButtons;
        private readonly MinigameView _minigame;
        private bool _won;
        private Vector2 _pointer;
        private readonly GameClockController _clock;
        private readonly FarmSessionController _sessions;
        private readonly System.Func<SaveResult> _load;
        private MinigameController Games => _sessions.Minigames;
        private string _loadError;
        private bool? _hasSave;
        private bool CanContinue => _hasSave ??= _sessions.Saves.HasSaveGame();
        private static readonly Rect Continue = new Rect(408, 356, 464, 78);
        private static readonly Rect Start = new Rect(408, 454, 464, 78);
        // Hai hàng của HomeButtons.png, tính theo tọa độ UV từ góc dưới trái.
        private static readonly Rect ContinueUv = new Rect(64f / 1774, 495f / 887, 1646f / 1774, 275f / 887);
        private static readonly Rect StartUv = new Rect(64f / 1774, 106f / 887, 1646f / 1774, 275f / 887);
        private static readonly Rect Accept = new Rect(984, 150, 130, 40);
        private static readonly Rect Reject = new Rect(1124, 150, 118, 40);
        private static readonly Rect Back = new Rect(491, 443, 298, 50);
        private float Scale => _camera.pixelRect.width / 1280;
        private Vector2 Origin => new Vector2(_camera.pixelRect.center.x, Screen.height - _camera.pixelRect.center.y)
                                  - new Vector2(640, 360) * Scale;
        public bool IsModal => _page != Page.Farm;

        public FarmFlowView(Camera camera, GameClockController clock, FarmSessionController sessions,
            System.Func<SaveResult> load, Texture2D homeBackground, Texture2D homeButtons,
            Texture2D grass, Texture2D rock, Texture2D mole, Texture2D hole)
        {
            _camera = camera;
            _clock = clock;
            _sessions = sessions;
            _load = load;
            _homeBackground = homeBackground;
            _homeButtons = homeButtons;
            _minigame = new MinigameView(grass, rock, mole, hole);
        }

        public void FinishFarm(bool won)
        {
            if (_page == Page.Round) _minigame.EndRound();
            _won = won;
            _page = Page.End;
            Games.Manager.EndFarm();
            _clock.Paused = true;
        }

        public bool Tick()
        {
            if (Scale <= 0) return true;
            var mouse = Mouse.current;
            var p = mouse == null ? Vector2.negativeInfinity : mouse.position.ReadValue();
            _pointer = (new Vector2(p.x, Screen.height - p.y) - Origin) / Scale;
            bool click = mouse != null && mouse.leftButton.wasPressedThisFrame;
            bool esc = Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
            var status = _sessions.Current.Conditions.Status;
            if (_page != Page.End && status != GameStatus.Playing)
                FinishFarm(status == GameStatus.Won);

            switch (_page)
            {
                case Page.Home:
                    bool enter = Keyboard.current != null && Keyboard.current.enterKey.wasPressedThisFrame;
                    if ((click || enter) && Continue.Contains(_pointer) && CanContinue)
                    {
                        var result = _load();
                        if (result != SaveResult.Success)
                        {
                            if (result == SaveResult.Missing) _hasSave = false;
                            _loadError = MainHouseView.StorageMessage(result);
                            break;
                        }
                        _clock.Paused = false;
                        _page = Page.Farm;
                    }
                    else if ((click && Start.Contains(_pointer)) || enter)
                    {
                        _clock.Paused = false;
                        _page = Page.Farm;
                    }
                    break;
                case Page.Farm:
                    if (!Games.Manager.CurrentInvitation.HasValue || !click
                        || !new Rect(966, 65, 294, 142).Contains(_pointer)) return false;
                    if (Accept.Contains(_pointer) && Games.AcceptInvitation())
                    {
                        _minigame.BeginRound(Games.Manager.ActiveMinigame);
                        _page = Page.Round;
                    }
                    else if (Reject.Contains(_pointer)) Games.Manager.DeclineInvitation();
                    break;
                case Page.Round:
                    if (Games.Manager.ActiveMinigame != null)
                    {
                        if (esc || click && _minigame.IsQuitButtonAt(_pointer))
                            Games.Manager.CancelActiveGame();
                        else
                        {
                            var position = _minigame.BoardPosition(_pointer);
                            Games.Step(Time.unscaledDeltaTime, position.x, position.y, click);
                        }
                    }
                    // Hiển thị hết hiệu ứng ô cuối trước khi mở kết quả. Dừng lượt thì thoát ngay.
                    if (Games.Manager.ActiveMinigame == null &&
                        (Games.Manager.LastResult == null || !_minigame.ShowingEffect))
                    {
                        _minigame.EndRound();
                        _page = Games.Manager.LastResult == null ? Page.Farm : Page.Result;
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
            GUI.DrawTexture(new Rect(-1, -1, 1282, 722), _homeBackground, ScaleMode.ScaleAndCrop);
            DrawHomeButton(Continue, ContinueUv, "Tiếp tục ván đã lưu trước", new Color32(33, 73, 40, 255), CanContinue);
            DrawHomeButton(Start, StartUv, "Chơi ván mới", new Color32(103, 46, 19, 255), true);

            if (!string.IsNullOrEmpty(_loadError))
            {
                var notice = new Rect(431, 570, 418, 44);
                Fill(notice, Red, 18);
                ColoredLabel(notice, _loadError, Cream, 18, true, TextAnchor.MiddleCenter);
            }
        }

        private void DrawHomeButton(Rect rect, Rect uv, string label, Color text, bool enabled)
        {
            if (enabled && rect.Contains(_pointer))
            {
                rect.xMin -= 6;
                rect.xMax += 6;
                rect.y -= 4;
                rect.height += 2;
            }
            GUI.DrawTextureWithTexCoords(rect, _homeButtons, uv);
            if (enabled)
                ColoredLabel(rect, label, text, 26, true, TextAnchor.MiddleCenter);
            else
            {
                DrawFlowText(rect.x, rect.y + 9, rect.width, label, 22, new Color32(73, 93, 62, 255));
                DrawFlowText(rect.x, rect.y + 36, rect.width, "Chưa có bản lưu", 15, text, false);
            }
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
                        _minigame.Draw(_pointer);
                        break;
                    case Page.Result:
                        var result = Games.Manager.LastResult;
                        if (result == null) break;
                        Result(result.IsWon, result.IsWon ? "Hoàn thành!" : "Chưa đạt mục tiêu",
                            (result.Type == MinigameType.GrassCutting ? "Cỏ đã cắt   " : "Chuột đã đập   ")
                            + result.Score + " / " + result.Goal, RewardText(result), "Về nông trại");
                        break;
                    case Page.End:
                        Result(_won, _won ? "Mùa vụ thành công!" : $"Hết {_sessions.Current.Conditions.GetMaxDay()} ngày",
                            _won ? "Bạn đã đạt mục tiêu vốn." : "Bạn chưa đạt mục tiêu vốn.",
                            "Số dư   " + _sessions.Current.Wallet.Balance.ToString("N0") + " $", "Về menu chính");
                        break;
                }
            }
            finally { GUI.matrix = old; GUI.depth = depth; }
            return IsModal;
        }

        private string RewardText(MinigameResult result)
        {
            if (!result.RewardItem.HasValue) return "Không nhận thưởng";
            var item = result.RewardItem.Value;
            string name = item switch
            {
                ItemType.PoultryFeed => "thức ăn gia cầm",
                ItemType.LivestockFeed => "thức ăn gia súc",
                ItemType.FishFeed => "thức ăn cá",
                ItemType.FertilizerYield => "phân tăng năng suất",
                ItemType.FertilizerSpeed => "phân chín nhanh",
                _ => throw new System.ArgumentOutOfRangeException(nameof(item))
            };
            string reward = $"Thưởng {result.RewardQuantity} {name}";
            return Games.Manager.PendingRewards.ContainsKey(item)
                ? reward + " - Nhận phần dư tại kho"
                : reward + " - Đã vào kho";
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
