using System;
using System.Collections.Generic;

// Dữ liệu lưu riêng của một chuồng, không giữ tham chiếu tới đối tượng đang chơi.
[Serializable]
public sealed class AnimalPenSaveData
{
    public AnimalType AnimalType;
    // Ngày đã cho ăn gần nhất; 0 nghĩa là chưa từng ăn, chuồng trống vẫn có thể giữ ngày đã ăn.
    public int FedDay;
    // Sản phẩm tồn độc lập với đàn, nên vẫn phải lưu khi chuồng đã hết vật nuôi.
    public Dictionary<ItemType, int> StoredProducts = new Dictionary<ItemType, int>();
    public List<AnimalSaveData> Animals = new List<AnimalSaveData>();
}
