using System.Collections.Generic;
using System.Collections.ObjectModel;
using System;
using SecondSpring.Domain.Inventory;
using SecondSpring.Domain.Minigames;
using SecondSpring.Domain.Time;

namespace SecondSpring.Application.Services
{
    // Đồng hồ nông trại quyết định giờ mời. Lượt chơi nhận giây thực từ bộ điều khiển.
    public sealed class MinigameManager : IGameTimeListener, IDisposable
    {
        private readonly GameClock _clock;
        private readonly IInventory _inventory;
        private readonly Random _random;
        private readonly Dictionary<ItemType, int> _pending = new Dictionary<ItemType, int>();
        private bool _ended;
        private int _lastDay;
        private int _lastHour;

        public MinigameType? CurrentInvitation { get; private set; }
        public Minigame ActiveMinigame { get; private set; }
        public MinigameResult LastResult { get; private set; }
        public IReadOnlyDictionary<ItemType, int> PendingRewards { get; }
        private bool FarmActive => !_ended && !_clock.IsStopped && _clock.IsPlayableDay(_clock.Day);
        public bool CanSave => FarmActive && ActiveMinigame == null;

        public MinigameManager(GameClock clock, IInventory inventory, Random random = null)
        {
            _clock = clock ?? throw new ArgumentNullException(nameof(clock));
            _inventory = inventory ?? throw new ArgumentNullException(nameof(inventory));
            _random = random ?? new Random();
            PendingRewards = new ReadOnlyDictionary<ItemType, int>(_pending);
            _clock.Subscribe(this);
            OnHourChanged(clock.Day, clock.Hour);
        }

        private const int GrassHour = 6;
        private const int MoleHour = 18;

        private static MinigameType? InvitationAt(int hour) => hour switch
        {
            GrassHour => MinigameType.GrassCutting,
            MoleHour => MinigameType.WhackAMole,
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
            if (!_clock.IsPlayableDay(day)) EndFarm();
        }

        public void OnTimeElapsed(float elapsedGameHours) { }

        public void DeclineInvitation() => CurrentInvitation = null;

        public bool StartSelected(MinigameType type)
        {
            if (!FarmActive || ActiveMinigame != null || CurrentInvitation != type) return false;

            ActiveMinigame = type == MinigameType.GrassCutting
                ? (Minigame)new GrassCuttingMinigame(_random)
                : new WhackAMoleMinigame(_random);
            ActiveMinigame.StartGame();
            LastResult = null;
            CurrentInvitation = null;
            return true;
        }

        public void Tick(float realDeltaSeconds)
        {
            if (!FarmActive) { EndFarm(); return; }
            ActiveMinigame?.Tick(realDeltaSeconds);
            CompleteRound();
        }

        public void HandleInput(MinigameInput input)
        {
            if (!FarmActive) { EndFarm(); return; }
            ActiveMinigame?.HandleInput(input);
            CompleteRound();
        }

        public void Step(double realSeconds, MinigameInput? input = null)
        {
            Tick((float)realSeconds);
            if (input.HasValue) HandleInput(input.Value);
        }

        private void CompleteRound()
        {
            var game = ActiveMinigame;
            if (game == null || game.IsRunning) return;
            // Tách lượt trước khi cộng thưởng để không xử lý kết quả hai lần.
            ActiveMinigame = null;
            if (game.Result != null) ApplyResult(game.Result);
        }

        private void ApplyResult(MinigameResult result)
        {
            LastResult = result;
            if (!result.IsWon || !result.RewardItem.HasValue) return;
            var item = result.RewardItem.Value;
            _pending.TryGetValue(item, out int quantity);
            _pending[item] = checked(quantity + result.RewardQuantity);
        }

        public bool ClaimReward(ItemType item) => ClaimQuantity(item) > 0;

        internal int ClaimQuantity(ItemType item)
        {
            if (!FarmActive || !_pending.TryGetValue(item, out int pending)) return 0;

            // Chỉ trừ số kho đã nhận. Không xóa phần còn chờ khi kho thiếu chỗ.
            int received = Math.Min(pending, _inventory.GetRemainingCapacity(item));
            if (received <= 0 || !_inventory.TryAdd(item, received)) return 0;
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

        public MinigameSaveData CaptureState()
        {
            if (!CanSave)
                throw new InvalidOperationException("Không thể lưu giữa lượt chơi hoặc khi ván đã dừng.");

            return new MinigameSaveData
            {
                Day = _clock.Day,
                Hour = _clock.Hour,
                CurrentInvitation = CurrentInvitation,
                PendingRewards = new Dictionary<ItemType, int>(_pending)
            };
        }

        public void RestoreState(MinigameSaveData data)
        {
            if (!TryRestoreState(data))
                throw new ArgumentException("Trạng thái minigame không hợp lệ.");
        }

        internal bool TryRestoreState(MinigameSaveData data)
        {
            if (!CanSave || data == null || data.Day != _clock.Day || data.Hour != _clock.Hour
                || data.PendingRewards == null
                || (data.CurrentInvitation.HasValue && InvitationAt(data.Hour) != data.CurrentInvitation))
                return false;

            // Ngày đầu bắt đầu sau giờ cắt cỏ. Lời mời còn hiện chưa thể tạo thưởng.
            int AvailableRounds(int hour)
            {
                int rounds = data.Day - (hour < _clock.Settings.StartHour ? 1 : 0);
                if (data.Hour < hour || (data.Hour == hour && data.CurrentInvitation.HasValue))
                    rounds--;
                return Math.Max(0, rounds);
            }

            int grassRounds = AvailableRounds(GrassHour);
            int moleRounds = AvailableRounds(MoleHour);
            foreach (var entry in data.PendingRewards)
            {
                if (entry.Value <= 0) return false;
                // Mỗi lượt chỉ cho một loại vật phẩm, kể cả khi kho đã nhận một phần.
                int rounds = 1 + (entry.Value - 1) / Minigame.RewardQuantity;
                if (GrassCuttingMinigame.CanReward(entry.Key)) grassRounds -= rounds;
                else if (WhackAMoleMinigame.CanReward(entry.Key)) moleRounds -= rounds;
                else return false;
                if (grassRounds < 0 || moleRounds < 0) return false;
            }

            // Chỉ thay trạng thái sau khi kiểm tra xong. Không phát lại lời mời hay phần thưởng.
            _lastDay = _clock.Day;
            _lastHour = _clock.Hour;
            CurrentInvitation = data.CurrentInvitation;
            LastResult = null;
            _pending.Clear();
            foreach (var pair in data.PendingRewards) _pending.Add(pair.Key, pair.Value);
            return true;
        }

        public void Dispose()
        {
            _clock.Unsubscribe(this);
            EndFarm();
        }
    }
}
