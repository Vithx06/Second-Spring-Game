using System;

public sealed class HarvestOnlyAnimal : Animal
{
    // Tạo vật nuôi chỉ cho thịt/cá, đồng thời từ chối cấu hình có sản phẩm định kỳ.
    public HarvestOnlyAnimal(AnimalDefinition definition) : base(RequireHarvestOnly(definition)) { }
    // Nhóm này không tạo sản phẩm hằng ngày; sản lượng chỉ nhận khi thu cá thể trưởng thành.
    protected override int ProduceOneDay(bool penFed) => 0;

    // Kiểm tra đúng nhóm trước khi hàm khởi tạo lớp cha cấp ID cho cá thể mới.
    private static AnimalDefinition RequireHarvestOnly(AnimalDefinition definition)
    {
        if (definition == null) throw new ArgumentNullException(nameof(definition));
        if (definition.IsPeriodicProducer) throw new ArgumentException("Animal requires periodic production.");
        return definition;
    }
}
