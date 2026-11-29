using System;

// Shared by VuPrototype and IntegratedPrototype; the main scene supplies its own catalog.
public partial class Inventory
{
    // Constructor/Register chỉ phục vụ các prototype cũ đang khai báo danh mục từng bước.
    public Inventory(int capacity=100):this(new ItemCatalog(new ItemDefinition[0]),capacity) { }
    public void Register(ItemDefinition item)
    {
        if(!(_catalog is ItemCatalog catalog))throw new InvalidOperationException("Catalog is not mutable.");
        catalog.Register(item);
    }
}
