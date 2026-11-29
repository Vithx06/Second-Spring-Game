using System;
using System.Collections.Generic;
using System.Linq;
int count=0;
void Check(bool ok,string name) { if(!ok)throw new Exception(name);count++; }
var catalog=ItemCatalog.CreateDefault();var inventory=new Inventory(catalog);
Check(inventory.GetItems().Count==0,"new warehouse is empty");
foreach(ItemType type in Enum.GetValues(typeof(ItemType)))
{
 int limit=catalog.FindItem(type).Category==ItemCategory.CropProduct || catalog.FindItem(type).Category==ItemCategory.AnimalProduct?100:50;
 Check(inventory.GetMaxQuantity(type)==limit,"category limit "+type);
 Check(inventory.TryAdd(type,limit),"fill type "+type);
 Check(!inventory.TryAdd(type,1) && inventory.GetQuantity(type)==limit,"reject overflow atomically "+type);
}
Check(inventory.GetItems().Count==29,"no separate type-slot limit");
Check(!inventory.TryAdd((ItemType)999,1) && inventory.GetMaxQuantity((ItemType)999)==0,"unknown type rejected");
Check(!inventory.TryAdd(ItemType.RiceSeed,0) && !inventory.TryRemove(ItemType.RiceSeed,-1),"nonpositive quantities rejected");
Check(!inventory.TryRemove(ItemType.RiceSeed,51) && inventory.GetQuantity(ItemType.RiceSeed)==50,"removal is atomic");
var snapshot=inventory.GetItems();Check(inventory.TryRemove(ItemType.RiceSeed,50),"remove all seeds");
Check(inventory.GetQuantity(ItemType.RiceSeed)==0 && snapshot.Count==29 && inventory.GetItems().Count==28,"snapshot and removal are independent");
Check(inventory.TryAdd(ItemType.RiceSeed,1),"freed type can be added again");
Check(!inventory.TryAdd(ItemType.RiceSeed,int.MaxValue),"large quantity cannot overflow");
var saved=inventory.CaptureState();saved[ItemType.RiceSeed]=20;
Check(inventory.GetQuantity(ItemType.RiceSeed)==1,"capture returns a copy");
inventory.RestoreState(saved);Check(inventory.GetQuantity(ItemType.RiceSeed)==20,"restore valid quantities");
saved[ItemType.RiceSeed]=51;bool rejected=false;try{inventory.RestoreState(saved);}catch(ArgumentException){rejected=true;}
Check(rejected && inventory.GetQuantity(ItemType.RiceSeed)==20,"invalid restore is atomic");
Check(ItemIdentifiers.Parse("animal.cowmilk")==ItemType.Milk,"legacy aliases still resolve");
Check(ItemIdentifiers.Parse("fish.carp")==ItemType.Fish,"prototype fish resolves to the common v3 item");
Console.WriteLine($"Passed {count} inventory v3 checks.");
