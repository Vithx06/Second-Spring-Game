using System.Collections.Generic;
using System;
using SecondSpring.Application.Interfaces;

namespace SecondSpring.Domain.Animals
{
    public sealed class AnimalPenRegistry : IAnimalQuery
    {
        private Dictionary<AnimalType, AnimalPen> _pens = new Dictionary<AnimalType, AnimalPen>();
        private readonly IAnimalCreator[] _creators =
        {
            new PeriodicProductAnimalCreator(), new HarvestOnlyAnimalCreator()
        };

        public int NextId { get; private set; } = 1;
        public IEnumerable<AnimalPen> Pens => _pens.Values;

        public AnimalPenRegistry(int day = 1)
        {
            if (day < 1) throw new ArgumentOutOfRangeException(nameof(day));
            foreach (AnimalType type in Enum.GetValues(typeof(AnimalType)))
                _pens.Add(type, new AnimalPen(AnimalDefinition.Get(type), day));
        }

        public AnimalPen GetPen(AnimalType type) => _pens[type];
        public bool TryGetPen(AnimalType type, out AnimalPen pen) => _pens.TryGetValue(type, out pen);
        public int GetOwnedCount(AnimalType type) => GetPen(type).Animals.Count;
        public int GetAdultCount(AnimalType type) => GetPen(type).AdultCount;
        public int GetCapacity(AnimalType type) => _pens.ContainsKey(type) ? AnimalPen.Capacity : 0;

        public IReadOnlyList<int> GetAdultIds(AnimalType type)
        {
            var ids = new List<int>();
            foreach (var animal in GetPen(type).GetAllAdults()) ids.Add(animal.Id);
            return ids.AsReadOnly();
        }

        public int GetTotalAnimalCount()
        {
            int count = 0;
            foreach (var pen in Pens) count += pen.Animals.Count;
            return count;
        }

        public List<AnimalPenSaveData> CaptureState()
        {
            var result = new List<AnimalPenSaveData>();
            foreach (var pen in Pens) result.Add(pen.CaptureState());
            return result;
        }

        public void RestoreState(List<AnimalPenSaveData> data, int nextId, int day, int hour)
        {
            var herd = new AnimalHerdSaveData { Pens = data?.ToArray(), NextId = nextId };
            if (!herd.TryRestore(this, day, hour)) throw new ArgumentException("Dữ liệu đàn không hợp lệ.");
        }

        internal IReadOnlyList<IAnimalCreator> Creators => _creators;

        internal Animal CreateAnimal(int id, AnimalDefinition definition)
        {
            foreach (var creator in _creators)
                if (creator.CanCreate(definition)) return creator.CreateAnimal(id, definition);

            throw new InvalidOperationException("Chưa hỗ trợ loài vật nuôi này.");
        }

        internal AnimalPurchaseResult AddNewborns(AnimalPen pen, int quantity, IAnimalCreator creator, Func<bool> pay)
        {
            var animals = new List<Animal>(quantity);
            for (int i = 0; i < quantity; i++)
                animals.Add(creator.CreateAnimal(NextId + i, pen.Definition));
            // Kiểm tra cả lô trước khi trừ tiền để giao dịch thất bại không làm mất vàng.
            if (!pen.CanAddAnimals(animals)) return AnimalPurchaseResult.TransactionFailed;
            if (!pay()) return AnimalPurchaseResult.NotEnoughMoney;
            foreach (var animal in animals) pen.Add(animal);
            NextId += quantity;
            return AnimalPurchaseResult.Success;
        }

        // Chỉ thay đàn hiện tại sau khi kiểm tra xong toàn bộ bản lưu.
        internal void ReplacePens(Dictionary<AnimalType, AnimalPen> pens, int nextId)
        {
            EnsureNextId(pens.Values, nextId);
            _pens = pens;
        }

        // Mã kế tiếp thuộc từng ván, phải lớn hơn mọi mã đã cấp trong đàn.
        private void EnsureNextId(IEnumerable<AnimalPen> pens, int nextId)
        {
            if (nextId < 1) throw new ArgumentOutOfRangeException(nameof(nextId));
            foreach (var pen in pens)
                foreach (var animal in pen.Animals)
                    if (animal.Id >= nextId) throw new ArgumentException("Mã kế tiếp không hợp lệ.");
            NextId = nextId;
        }
    }
}
