using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using SecondSpring.Application.Interfaces;
using SecondSpring.Domain.Minigames;
using SecondSpring.Domain.Time;

namespace SecondSpring.Application.Services
{
    // Đồng hồ nông trại quyết định giờ mời. Lượt chơi nhận giây thực từ bộ điều khiển.
    public sealed class MinigameManager : IGameTimeListener, IDisposable
    {
        private readonly GameClock _clock;
        private readonly IMinigameInventory _inventory;
        private readonly Random _random;
        private readonly Dictionary<MinigameReward, int> _pending = new Dictionary<MinigameReward, int>();
        private bool _ended;
        private int _lastDay;
        private int _lastHour;

        public MinigameType? CurrentInvitation { get; private set; }
        public Minigame ActiveMinigame { get; private set; }
        public MinigameResult LastResult { get; private set; }
        public IReadOnlyDictionary<MinigameReward, int> PendingRewards { get; }
        private bool FarmActive => !_ended && !_clock.IsStopped && _clock.Day <= 365;
        public bool CanSave => FarmActive && ActiveMinigame == null;

        public MinigameManager(GameClock clock, IMinigameInventory inventory, Random random = null)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _random = random ?? new Random();
            PendingRewards = new ReadOnlyDictionary<MinigameReward, int>(_pending);
            _clock.Subscribe(this);
        }

        internal static MinigameType? InvitationAt(int hour) => hour switch
        {
            6 => MinigameType.GrassCutting,
            18 => MinigameType.WhackAMole,
            _ => null
        };

        public void OnHourChanged(int day, int hour)
        {
            // Không mời lại trong cùng giờ sau khi người chơi đã từ chối hoặc dừng lượt.
            if (!FarmActive || day < _lastDay || (day == _lastDay && hour <= _lastHour)) return;
            _lastDay = day;
            _lastHour = hour;

            // Qua giờ kế tiếp, lời mời cũ hết hạn. Bỏ qua giờ mời nếu đang chơi.
            CurrentInvitation = ActiveMinigame == null ? InvitationAt(hour) : null;
        }

        public void OnDayChanged(int day)
        {
            if (day > 365) EndFarm();
        }

        public void OnTimeElapsed(float elapsedGameHours) { }

        public void DeclineInvitation() => CurrentInvitation = null;

        public bool StartSelected(MinigameType type)
        {
            if (!FarmActive || ActiveMinigame != null || CurrentInvitation != type) return false;

            ActiveMinigame = type == MinigameType.GrassCutting
                ? (Minigame)new GrassCuttingMinigame(_random)
                : new WhackAMoleMinigame(_random);
            LastResult = null;
            CurrentInvitation = null;
            return true;
        }

        public void Step(double realSeconds, MinigameInput? input = null)
        {
            if (!FarmActive)
            {
                EndFarm();
                return;
            }
            var game = ActiveMinigame;
            if (game == null) return;

            game.Step(realSeconds, input);
            if (game.IsRunning) return;

            // Tách lượt đã kết thúc trước khi ghi thưởng để không cộng lại ở khung hình sau.
            ActiveMinigame = null;
            MinigameReward? reward = null;
            if (game.Status == MinigameStatus.Won) reward = RollReward(game.Type);
            LastResult = new MinigameResult(game, reward);
            if (!reward.HasValue) return;

            _pending.TryGetValue(reward.Value, out int quantity);
            _pending[reward.Value] = checked(quantity + LastResult.RewardQuantity);
        }

        private MinigameReward RollReward(MinigameType type)
        {
            // Chỉ rút một lần cho cả ba đơn vị. Hai loại phân có xác suất bằng nhau.
            if (type == MinigameType.WhackAMole)
                return _random.Next(2) == 0 ? MinigameReward.FertilizerYield : MinigameReward.FertilizerSpeed;

            return _random.Next(3) switch
            {
                0 => MinigameReward.PoultryFeed,
                1 => MinigameReward.LivestockFeed,
                _ => MinigameReward.FishFeed
            };
        }

        public int ClaimReward(MinigameReward item)
        {
            if (!FarmActive || !_pending.TryGetValue(item, out int pending)) return 0;

            // Chỉ trừ số kho đã nhận. Không xóa phần còn chờ khi kho thiếu chỗ.
            int received = _inventory.ReceiveReward(item, pending);
            if (received < 0 || received > pending)
                throw new InvalidOperationException("Số lượng kho nhận không hợp lệ.");
            if (received == pending) _pending.Remove(item);
            else if (received > 0) _pending[item] = pending - received;
            return received;
        }

        public void CancelActiveGame()
        {
            ActiveMinigame?.Cancel();
            ActiveMinigame = null;
            LastResult = null;
        }

        public void EndFarm()
        {
            _ended = true;
            CurrentInvitation = null;
            CancelActiveGame();
        }

        // Chỉ gọi sau khi đã kiểm tra toàn bộ bản lưu và khôi phục đồng hồ.
        // Đánh dấu giờ hiện tại đã xử lý để không mời hoặc phát thưởng trùng.
        internal void Restore(MinigameType? invitation, Dictionary<MinigameReward, int> pending)
        {
            _lastDay = _clock.Day;
            _lastHour = _clock.Hour;
            CurrentInvitation = invitation;
            LastResult = null;
            _pending.Clear();
            foreach (var pair in pending) _pending.Add(pair.Key, pair.Value);
        }

        public void Dispose()
        {
            _clock.Unsubscribe(this);
            EndFarm();
        }
    }
}
