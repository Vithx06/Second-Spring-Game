public interface IAnimalQuery
{
    // Đếm toàn bộ con non và con trưởng thành của một loài đang sở hữu.
    int GetOwnedCount(AnimalType type);
    // Đếm các con đã đủ tiến độ trưởng thành của một loài.
    int GetAdultCount(AnimalType type);
    // Trả về sức chứa tối đa của chuồng hoặc ao tương ứng.
    int GetCapacity(AnimalType type);
    // Đếm tổng số vật nuôi hiện có trong tất cả chuồng và ao.
    int GetTotalAnimalCount();
}
