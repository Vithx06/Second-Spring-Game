using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;

int checks=0;
void Check(bool ok,string label) {if(!ok)throw new Exception(label);checks++;}
void Reject(Action action,string label)
{
    bool rejected=false;
    try{action();}catch(ArgumentException){rejected=true;}
    Check(rejected,label);
}
var jsonOptions=new JsonSerializerOptions{IncludeFields=true};
T RoundTrip<T>(T data)=>JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(data,jsonOptions),jsonOptions);
var catalog=ItemCatalog.CreateDefault();
Check(Enum.GetValues(typeof(ItemType)).Length==29,"29 v3 item types");
Check(Enum.GetValues(typeof(ItemCategory)).Length==5,"five inventory categories");
var defaults=CropGameRules.CreateDefinitions();
foreach(var definition in defaults)Check(definition.RotThreshold==48,"two-day rot for "+definition.Type);

// A rounded five must stay five through retries, JSON and a fresh crop with another RNG.
var riceDef=defaults.Single(d=>d.Type==CropType.Rice);
var inventory=new Inventory(catalog);
inventory.TryAdd(ItemType.RiceSeed,1);inventory.TryAdd(ItemType.YieldBoostFertilizer,1);
inventory.TryAdd(ItemType.Rice,96);
var plot=new FarmPlot(1,1);int randomCalls=0;
var creator=new TestCreator(()=>{randomCalls++;return .9;});
var farming=new FarmingService(inventory,new[]{plot},catalog,new[]{creator},FertilizerDefinition.CreateDefaults(),new[]{riceDef});
Check(farming.GetTotalPlotCount()==1 && farming.GetPlantedCropCount()==0,"empty farm query");
Check(farming.Till(plot),"start tilling");farming.OnTimeElapsed(.5f);
Check(!farming.Plant(plot,riceDef) && inventory.GetQuantity(ItemType.RiceSeed)==1,"no planting while tilling");
farming.OnTimeElapsed(.5f);Check(farming.Plant(plot,riceDef),"plant after one hour");
Check(inventory.GetQuantity(ItemType.RiceSeed)==0,"plant consumes one seed");
Check(farming.Fertilize(plot,ItemType.YieldBoostFertilizer),"apply yield boost once");
Check(!farming.Fertilize(plot,ItemType.YieldBoostFertilizer),"reject duplicate fertilizer");
farming.Water(plot);farming.OnTimeElapsed(24);farming.Water(plot);farming.OnTimeElapsed(24);
Check(farming.GetMatureCropCount()==1 && farming.GetPlantedCropCount()==1,"ripe crop query");
Check(randomCalls==1 && plot.CurrentCrop.CommittedYield==5,"round exactly once at ripening");
for(int i=0;i<5;i++)Check(!farming.Harvest(plot) && plot.CurrentCrop.CanHarvest(),"whole yield required on retry "+i);
Check(randomCalls==1 && inventory.GetQuantity(ItemType.Rice)==96,"failed harvest preserves RNG and stock");
var savedFarm=RoundTrip(farming.CaptureState());var savedInventory=RoundTrip(inventory.CaptureState());
int restoredRolls=0;var restoredInventory=new Inventory(catalog);restoredInventory.RestoreState(savedInventory);
var restoredPlot=new FarmPlot(1,1);
var restored=new FarmingService(restoredInventory,new[]{restoredPlot},catalog,
    new[]{new TestCreator(()=>{restoredRolls++;return .1;})},FertilizerDefinition.CreateDefaults(),new[]{riceDef});
restored.RestoreState(savedFarm);
Check(restoredRolls==0 && restoredPlot.CurrentCrop.CommittedYield==5,"JSON restore does not reroll");
Check(!restored.Harvest(restoredPlot) && restoredInventory.GetQuantity(ItemType.Rice)==96,"four free spaces still reject five after load");
restoredInventory.TryRemove(ItemType.Rice,1);
Check(restored.Harvest(restoredPlot) && restoredInventory.GetQuantity(ItemType.Rice)==100,"five free spaces accept the full saved yield");
Check(restoredRolls==0 && restoredPlot.ResidueType==ResidueType.CropRemains,"harvest restores residue without reroll");
Check(!restored.Harvest(restoredPlot) && restoredInventory.GetQuantity(ItemType.Rice)==100,"no duplicate harvest after load");
Check(restored.GetMatureCropCount()==0 && restored.GetPlantedCropCount()==0,"query updates after harvest");
var residueSnapshot=RoundTrip(restored.CaptureState());restored.RestoreState(residueSnapshot);
Check(restoredPlot.CurrentCrop==null && restoredPlot.ResidueType==ResidueType.CropRemains,"residue snapshot survives load");

// Subsequent regrowth is not shortened by the already-spent fertilizer.
var appleDef=defaults.Single(d=>d.Type==CropType.Apple);
var apple=new RegrowingCrop(appleDef,()=>.1);
apple.Water();apple.UpdateGrowth(48);apple.Fertilize(FertilizerDefinition.CreateDefaults()[1]);
Check(apple.GrowthTimeRemaining==36,"halve stage one then apply 25 percent acceleration");
apple.UpdateGrowth(36);Check(apple.State==CropState.Stage2 && apple.GrowthTimeRemaining==72,"accelerate future stage");
apple.UpdateGrowth(11);Check(apple.GrowthTimeRemaining==72,"waiting for water never advances growth");
apple.Water();apple.UpdateGrowth(72);Check(apple.CanHarvest(),"accelerated apple ripens");
var acceleratedSave=RoundTrip(apple.CaptureState());var loadedApple=new RegrowingCrop(appleDef,()=>.9);loadedApple.RestoreState(acceleratedSave);
loadedApple.Harvest();Check(loadedApple.GrowthTimeRemaining==48 && !loadedApple.CanFertilize(),"base two-day regrowth after loading fertilized crop");
Check(loadedApple.CommittedYield==null,"new crop cycle clears committed yield");
loadedApple.Water();loadedApple.UpdateGrowth(48);Check(loadedApple.CanHarvest(),"base regrowth reaches ripe");
loadedApple.UpdateGrowth(47.99f);Check(loadedApple.CanHarvest(),"survive before 48 ripe hours");
loadedApple.UpdateGrowth(.02f);Check(loadedApple.State==CropState.Dead,"rot at two days for regrowing crop");

// Restore validates the whole farm before mutating even its first plot.
var first=new FarmPlot(10,1);var second=new FarmPlot(11,1);
var atomicFarm=new FarmingService(new Inventory(catalog),new[]{first,second},catalog,new[]{creator},FertilizerDefinition.CreateDefaults());
var invalid=atomicFarm.CaptureState();invalid[0].Status=FarmPlotStatus.ReadyToSow;invalid[1].TillingTimeRemaining=-1;
Reject(()=>atomicFarm.RestoreState(invalid),"invalid second plot rejected");
Check(first.Status==FarmPlotStatus.Untilled && second.Status==FarmPlotStatus.Untilled,"invalid restore changes no plot");
var byId=atomicFarm.CaptureState();byId[0].Status=FarmPlotStatus.ReadyToSow;byId.Reverse();atomicFarm.RestoreState(byId);
Check(first.Status==FarmPlotStatus.ReadyToSow && second.Status==FarmPlotStatus.Untilled,"restore matches IDs rather than list order");
var invalidYield=RoundTrip(savedFarm);invalidYield[0].CurrentCrop.CommittedYield=100;
Reject(()=>farming.RestoreState(invalidYield),"reject tampered committed yield");
Check(plot.CurrentCrop.CommittedYield==5,"invalid crop restore preserves live crop");

// Clock snapshots preserve fractions and speed without replaying hour/day callbacks.
var clock=new GameClock();var listener=new CountingListener();clock.Subscribe(listener);
clock.SetSpeed(2);clock.Advance(.125);
var time=RoundTrip(clock.CaptureState());var clockCopy=new GameClock();var silent=new CountingListener();clockCopy.Subscribe(silent);clockCopy.RestoreState(time);
Check(silent.Elapsed==0 && silent.Hours==0 && silent.Days==0,"clock load is silent");
Check(clockCopy.SpeedMultiplier==2 && Math.Abs(clockCopy.CaptureState().ElapsedSeconds-72)<.0001,"fractional clock state and speed preserved");
clockCopy.Advance(.125);Check(Math.Abs(clockCopy.CaptureState().ElapsedSeconds-144)<.0001,"loaded clock continues from its fraction");
time.CurrentHour=24;Reject(()=>clockCopy.RestoreState(time),"invalid clock rejected");
Check(clockCopy.Hour==7,"invalid clock load changes nothing");
var deadline=new GameClock();deadline.RestoreState(new GameClockSaveData{CurrentDay=365,CurrentHour=23,SpeedMultiplier=5});
var stop=new StopAtDay366(deadline);var later=new CountingListener();deadline.Subscribe(stop);deadline.Subscribe(later);deadline.Advance(100);
Check(deadline.Day==366 && deadline.Hour==0 && deadline.IsStopped,"stop at deadline during fast tick");
Check(later.Days==0 && later.Hours==0,"stop prevents later new-day work");
deadline.Advance(100);Check(deadline.Day==366 && deadline.Hour==0,"stopped clock cannot advance");
Console.WriteLine($"Passed {checks} v3 acceptance and state checks.");

sealed class TestCreator:ICropCreator
{
    readonly Func<double> random;
    public TestCreator(Func<double> random){this.random=random;}
    public bool CanCreate(CropDefinition definition)=>definition.HarvestType==HarvestType.SingleHarvest;
    public Crop CreateCrop(CropDefinition definition)=>new SingleHarvestCrop(definition,random);
}
sealed class CountingListener:IGameTimeListener
{
    public double Elapsed;public int Hours,Days;
    public void OnTimeElapsed(float hours){Elapsed+=hours;}
    public void OnHourChanged(int day,int hour){Hours++;}
    public void OnDayChanged(int day){Days++;}
}
sealed class StopAtDay366:IGameTimeListener
{
    readonly GameClock clock;
    public StopAtDay366(GameClock clock){this.clock=clock;}
    public void OnTimeElapsed(float hours){}
    public void OnHourChanged(int day,int hour){}
    public void OnDayChanged(int day){if(day==366)clock.Stop();}
}
