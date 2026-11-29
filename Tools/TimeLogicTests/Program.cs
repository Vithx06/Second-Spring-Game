using System;
using System.Collections.Generic;
int checks=0;
void Check(bool ok,string label) {checks++;if(!ok)throw new Exception(label);}
void Reject(Action action,string label) {try {action();}catch(ArgumentOutOfRangeException){Check(true,label);return;}Check(false,label);}
var clock=new GameClock();var listener=new Listener();clock.Subscribe(listener);clock.Subscribe(listener);
Check(clock.Day==1 && clock.Hour==7 && clock.Minute==0 && clock.SpeedMultiplier==1,"start at 07:00 speed one");
clock.Advance(12.5);Check(clock.Hour==8 && clock.Minute==0,"12.5 seconds per game hour");
Check(listener.Elapsed==1 && listener.Hours.Count==1,"one hour notification and idempotent subscribe");
clock.Advance(200);Check(clock.Day==2 && clock.Hour==0 && clock.Minute==0,"midnight from 07:00");
Check(listener.Days.Count==1 && listener.Days[0]==2 && listener.Hours[^1]==(2,0),"day notification before midnight hour");
clock.Advance(600);Check(clock.Day==4 && clock.Hour==0 && listener.Days.Count==3,"large tick emits every day");
double before=listener.Elapsed;clock.Unsubscribe(listener);clock.Advance(1);Check(listener.Elapsed==before,"unsubscribe");
Reject(()=>clock.Advance(-1),"negative time rejected");Reject(()=>clock.Advance(double.NaN),"NaN rejected");Reject(()=>clock.Advance(double.PositiveInfinity),"infinite time rejected");
Check(GameClock.FormatDuration(1)=="1 giờ","one-hour tilling");
Check(GameClock.FormatDuration(24)=="1 ngày","day duration");
Check(GameClock.FormatDuration(25+1d/60)=="1 ngày 1 giờ 1 phút","hours formatted without decimal days");
var definitions=CropGameRules.CreateDefinitions();
int[] days={1,2,2,2,4,5,2,3},yields={3,3,3,3,4,4,2,2};
for(int i=0;i<8;i++)
{
 Check(definitions[i].Stage1Duration==days[i]*24 && definitions[i].Stage2Duration==days[i]*24,"crop duration "+i);
 Check(definitions[i].BaseYield==yields[i],"crop yield "+i);
 Check(definitions[i].DroughtPenaltyThreshold==12 && definitions[i].DroughtDeathThreshold==24 && definitions[i].RotThreshold==48,"water and rot thresholds "+i);
}
var rice=new SingleHarvestCrop(definitions[0]);var cropClock=new GameClock();cropClock.Subscribe(new CropListener(rice));
rice.Water();cropClock.Advance(300);Check(rice.State==CropState.Stage2 && rice.WateringCount==0,"one day completes first rice stage");
rice.Water();cropClock.Advance(300);Check(rice.State==CropState.Ripe,"two watered days ripen rice");
cropClock.Advance(599);Check(rice.State==CropState.Ripe,"ripe crop survives before two days");
cropClock.Advance(1);Check(rice.State==CropState.Dead,"ripe crop rots at two days");
var thirsty=new SingleHarvestCrop(definitions[0]);var dryClock=new GameClock();dryClock.Subscribe(new CropListener(thirsty));dryClock.Advance(150);
Check(thirsty.HasDroughtPenalty && thirsty.State==CropState.Stage1,"12-hour penalty");dryClock.Advance(150);Check(thirsty.State==CropState.Dead,"24-hour death");
var till=new FarmPlot(1,1);var tillClock=new GameClock();tillClock.Subscribe(new PlotListener(till));till.StartTilling();tillClock.Advance(12.5);
Check(till.Status==FarmPlotStatus.ReadyToSow,"one-hour tilling");
foreach(int speed in new[]{1,2,5}) {var fast=new GameClock();fast.SetSpeed(speed);fast.Advance(300d/speed);Check(fast.Day==2 && fast.Hour==7,"one day at speed "+speed);}
Check(!clock.SetSpeed(10) && clock.SpeedMultiplier==1,"invalid speed rejected");
var farm=new SecondSpring.Prototype.Farm();farm.Add(0,SecondSpring.Prototype.Species.Chicken);farm.FeedPen(0);farm.Advance(212.5);
Check(farm.Day==2 && farm.Pens[0].Animals[0].Growth==1,"prototype midnight growth preserved");
Console.WriteLine($"Passed {checks} clock and growth v3 checks.");
sealed class Listener:IGameTimeListener {public double Elapsed;public List<int> Days=new();public List<(int,int)> Hours=new();public void OnTimeElapsed(float dt){Elapsed+=dt;}public void OnDayChanged(int d){Days.Add(d);}public void OnHourChanged(int d,int h){Hours.Add((d,h));}}
sealed class CropListener:IGameTimeListener {readonly Crop crop;public CropListener(Crop c){crop=c;}public void OnTimeElapsed(float dt){crop.UpdateGrowth(dt);}public void OnDayChanged(int d){}public void OnHourChanged(int d,int h){}}
sealed class PlotListener:IGameTimeListener {readonly FarmPlot plot;public PlotListener(FarmPlot p){plot=p;}public void OnTimeElapsed(float dt){plot.UpdateTilling(dt);}public void OnDayChanged(int d){}public void OnHourChanged(int d,int h){}}
